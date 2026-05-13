using System.Collections.Concurrent;
using System.Data;
using System.Text;
using System.Xml.Linq;
using Dapper;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ToolBox.Api.Data;
using ToolBox.Api.Data.Entities;
using ToolBox.Api.Hubs;
using ToolBox.Api.Models;

namespace ToolBox.Api.Services;

public sealed class DbTaskManager : ITaskManager
{
    private sealed class FileRenamePlanItem
    {
        public string SourcePath { get; init; } = string.Empty;

        public string TempPath { get; init; } = string.Empty;

        public string TargetPath { get; init; } = string.Empty;

        public string SourceName => Path.GetFileName(SourcePath);

        public string TargetName => Path.GetFileName(TargetPath);
    }

    private readonly ConcurrentDictionary<string, CancellationTokenSource> _cancellations = new();
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<TaskHub> _hubContext;
    private readonly IFileSystemBrowserService _fileSystemBrowserService;
    private readonly ILogger<DbTaskManager> _logger;

    public DbTaskManager(
        IServiceScopeFactory scopeFactory,
        IHubContext<TaskHub> hubContext,
        IFileSystemBrowserService fileSystemBrowserService,
        ILogger<DbTaskManager> logger
    )
    {
        _scopeFactory = scopeFactory;
        _hubContext = hubContext;
        _fileSystemBrowserService = fileSystemBrowserService;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<ToolboxTaskItem>> GetTodayTasksAsync(
        CancellationToken cancellationToken = default
    )
    {
        await CleanupOldTasksAsync(cancellationToken);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var tasks = await dbContext
            .TaskRecords.Where(task => task.CreatedAt >= DateTime.Now.Date)
            .OrderByDescending(task => task.CreatedAt)
            .ToListAsync(cancellationToken);

        return tasks.Select(MapToModel).ToArray();
    }

    public async Task<ToolboxTaskItem> CreateDemoTaskAsync(
        string name,
        int durationSeconds,
        CancellationToken cancellationToken = default
    )
    {
        await CleanupOldTasksAsync(cancellationToken);

        var entity = new TaskRecordEntity
        {
            Name = string.IsNullOrWhiteSpace(name) ? "示例长任务" : name,
            Type = "Demo",
            Status = ToolboxTaskStatus.Pending,
            Progress = 0,
            CurrentStep = "等待执行",
            CreatedAt = DateTime.Now,
        };

        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            dbContext.TaskRecords.Add(entity);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var cts = new CancellationTokenSource();
        _cancellations[entity.Id] = cts;

        _ = RunDemoTaskAsync(entity.Id, Math.Max(durationSeconds, 3), cts.Token);

        return MapToModel(entity);
    }

    public async Task<ToolboxTaskItem> CreateFileRenameTaskAsync(
        CreateFileRenameTaskRequest request,
        CancellationToken cancellationToken = default
    )
    {
        await CleanupOldTasksAsync(cancellationToken);

        var directoryPath = request.DirectoryPath?.Trim() ?? string.Empty;
        var searchPattern = string.IsNullOrWhiteSpace(request.SearchPattern)
            ? "*"
            : request.SearchPattern.Trim();
        var prefix = string.IsNullOrWhiteSpace(request.Prefix) ? "renamed" : request.Prefix.Trim();
        var startIndex = request.StartIndex <= 0 ? 1 : request.StartIndex;

        var entity = new TaskRecordEntity
        {
            Name = $"批量重命名 - {prefix}",
            Type = "FileRename",
            Status = ToolboxTaskStatus.Pending,
            Progress = 0,
            CurrentStep = "等待执行",
            CreatedAt = DateTime.Now,
        };

        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            dbContext.TaskRecords.Add(entity);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var cts = new CancellationTokenSource();
        _cancellations[entity.Id] = cts;

        _ = RunFileRenameTaskAsync(
            entity.Id,
            directoryPath,
            searchPattern,
            prefix,
            startIndex,
            cts.Token
        );

        return MapToModel(entity);
    }

    public async Task<ToolboxTaskItem> CreateYwTaskAsync(
        CreateYwTaskRequest request,
        CancellationToken cancellationToken = default
    )
    {
        await CleanupOldTasksAsync(cancellationToken);

        var entity = new TaskRecordEntity
        {
            Name = $"业务任务 - {request.YwName}",
            Type = "YwTask",
            Status = ToolboxTaskStatus.Pending,
            Progress = 0,
            CurrentStep = "等待执行",
            CreatedAt = DateTime.Now,
        };

        await using (var scope = _scopeFactory.CreateAsyncScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            dbContext.TaskRecords.Add(entity);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var cts = new CancellationTokenSource();
        _cancellations[entity.Id] = cts;

        _ = RunYwTaskAsync(entity.Id, request, cts.Token);

        return MapToModel(entity);
    }

    public Task<bool> CancelTaskAsync(string taskId, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;

        if (!_cancellations.TryGetValue(taskId, out var cts))
        {
            return Task.FromResult(false);
        }

        cts.Cancel();
        return Task.FromResult(true);
    }

    private async Task RunDemoTaskAsync(
        string taskId,
        int durationSeconds,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Running;
                    entity.StartedAt = DateTime.Now;
                    entity.CurrentStep = "初始化任务";
                },
                cancellationToken
            );

            await BroadcastTaskCreatedAsync(task);

            var totalSteps = Math.Max(durationSeconds, 3);

            for (var step = 1; step <= totalSteps; step++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                task = await UpdateTaskAsync(
                    taskId,
                    entity =>
                    {
                        entity.Progress = (int)Math.Round(step * 100d / totalSteps);
                        entity.CurrentStep = $"正在执行第 {step}/{totalSteps} 步";
                    },
                    cancellationToken
                );

                await BroadcastTaskUpdatedAsync(task, $"任务正在运行，已完成 {task.Progress}%");
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            }

            task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Completed;
                    entity.Progress = 100;
                    entity.CurrentStep = "处理完成";
                    entity.Result = "示例任务执行成功";
                    entity.CompletedAt = DateTime.Now;
                },
                cancellationToken
            );

            await BroadcastTaskCompletedAsync(task);
        }
        catch (OperationCanceledException)
        {
            var task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Cancelled;
                    entity.CurrentStep = "任务已取消";
                    entity.CompletedAt = DateTime.Now;
                },
                CancellationToken.None
            );

            await BroadcastTaskCancelledAsync(task);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Task {TaskId} failed", taskId);

            var task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Failed;
                    entity.CurrentStep = "任务失败";
                    entity.ErrorMessage = ex.Message;
                    entity.CompletedAt = DateTime.Now;
                },
                CancellationToken.None
            );

            await BroadcastTaskFailedAsync(task, ex.Message);
        }
        finally
        {
            if (_cancellations.TryRemove(taskId, out var cts))
            {
                cts.Dispose();
            }
        }
    }

    private async Task RunFileRenameTaskAsync(
        string taskId,
        string directoryPath,
        string searchPattern,
        string prefix,
        int startIndex,
        CancellationToken cancellationToken
    )
    {
        var renamePlan = new List<FileRenamePlanItem>();

        try
        {
            var task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Running;
                    entity.StartedAt = DateTime.Now;
                    entity.CurrentStep = "扫描目标目录";
                },
                cancellationToken
            );

            await BroadcastTaskCreatedAsync(task);

            directoryPath = _fileSystemBrowserService.NormalizeAndEnsureAllowedPath(directoryPath);

            if (!Directory.Exists(directoryPath))
            {
                throw new DirectoryNotFoundException("目标目录不存在");
            }

            var files = Directory
                .GetFiles(directoryPath, searchPattern, SearchOption.TopDirectoryOnly)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (files.Length == 0)
            {
                throw new InvalidOperationException("没有找到符合条件的文件");
            }

            renamePlan = BuildRenamePlan(directoryPath, files, prefix, startIndex);

            task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Progress = 5;
                    entity.CurrentStep = $"已生成 {renamePlan.Count} 个重命名计划";
                },
                cancellationToken
            );

            await BroadcastTaskUpdatedAsync(task, $"已扫描到 {renamePlan.Count} 个文件");

            for (var index = 0; index < renamePlan.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var plan = renamePlan[index];
                File.Move(plan.SourcePath, plan.TempPath);

                var progress = 5 + (int)Math.Round((index + 1) * 40d / renamePlan.Count);
                task = await UpdateTaskAsync(
                    taskId,
                    entity =>
                    {
                        entity.Progress = progress;
                        entity.CurrentStep = $"预处理中：{plan.SourceName}";
                    },
                    cancellationToken
                );

                await BroadcastTaskUpdatedAsync(task, $"正在准备重命名 {plan.SourceName}");
            }

            for (var index = 0; index < renamePlan.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var plan = renamePlan[index];
                File.Move(plan.TempPath, plan.TargetPath);

                var progress = 45 + (int)Math.Round((index + 1) * 55d / renamePlan.Count);
                task = await UpdateTaskAsync(
                    taskId,
                    entity =>
                    {
                        entity.Progress = progress;
                        entity.CurrentStep = $"已重命名：{plan.TargetName}";
                    },
                    cancellationToken
                );

                await BroadcastTaskUpdatedAsync(
                    task,
                    $"已完成 {index + 1}/{renamePlan.Count} 个文件"
                );
            }

            task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Completed;
                    entity.Progress = 100;
                    entity.CurrentStep = "批量重命名完成";
                    entity.Result = $"已重命名 {renamePlan.Count} 个文件，目录：{directoryPath}";
                    entity.CompletedAt = DateTime.Now;
                },
                CancellationToken.None
            );

            await BroadcastTaskCompletedAsync(task);
        }
        catch (OperationCanceledException)
        {
            await RollbackRenamePlanAsync(renamePlan);

            var task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Cancelled;
                    entity.CurrentStep = "任务已取消，已回滚文件改动";
                    entity.CompletedAt = DateTime.Now;
                },
                CancellationToken.None
            );

            await BroadcastTaskCancelledAsync(task);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "File rename task {TaskId} failed", taskId);
            await RollbackRenamePlanAsync(renamePlan);

            var task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Failed;
                    entity.CurrentStep = "批量重命名失败";
                    entity.ErrorMessage = ex.Message;
                    entity.CompletedAt = DateTime.Now;
                },
                CancellationToken.None
            );

            await BroadcastTaskFailedAsync(task, ex.Message);
        }
        finally
        {
            if (_cancellations.TryRemove(taskId, out var cts))
            {
                cts.Dispose();
            }
        }
    }

    private async Task RunYwTaskAsync(
        string taskId,
        CreateYwTaskRequest request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Running;
                    entity.StartedAt = DateTime.Now;
                    entity.CurrentStep = "初始化业务任务";
                },
                cancellationToken
            );

            await BroadcastTaskCreatedAsync(task);

            // 在这里实现你的业务逻辑
            var src = new NpgsqlConnection(request.FromConnection);
            var dst = new NpgsqlConnection(request.ToConnection);
            await src.OpenAsync();
            await dst.OpenAsync();
            int step = 1,
                totalSteps = 5,
                taskid;

            if (dst.Query<int>($"").FirstOrDefault() < 1)
            {
                // 1. 根据 request 参数生成语句
                var ddls = new StringBuilder();

                await foreach (
                    string ddl in GetSequenceDdls(
                        src,
                        request.FromYwlx.ToLower(),
                        request.ToYwlx.ToLower()
                    )
                )
                    ddls.AppendLine(ddl.Replace(Environment.NewLine, ""));
                await foreach (
                    var ddl in GetTableDdls(
                        src,
                        request.FromYwlx.ToLower(),
                        request.ToYwlx.ToLower()
                    )
                )
                    ddls.AppendLine(ddl.Replace(Environment.NewLine, ""));
                await foreach (
                    var ddl in GetIndexDdls(
                        src,
                        request.FromYwlx.ToLower(),
                        request.ToYwlx.ToLower()
                    )
                )
                    ddls.AppendLine(ddl.Replace(Environment.NewLine, ""));
                await foreach (
                    var ddl in GetViewDdls(
                        src,
                        request.FromYwlx.ToLower(),
                        request.ToYwlx.ToLower()
                    )
                )
                    ddls.AppendLine(ddl.Replace(Environment.NewLine, ""));

                task = await UpdateTaskAsync(
                    taskId,
                    entity =>
                    {
                        entity.Progress = (int)Math.Round(step * 100d / totalSteps);
                        entity.CurrentStep = $"正在执行第 {step}/{totalSteps} 步";
                    },
                    cancellationToken
                );
                await BroadcastTaskUpdatedAsync(task, $"任务正在运行，已完成 {task.Progress}%");
                // 2. 开始执行语句

                await using var tx = await dst.BeginTransactionAsync();

                // 添加任务图层相关表数据
                using var cmd = new NpgsqlCommand(ddls.ToString(), dst, tx);
                try
                {
                    await cmd.ExecuteNonQueryAsync();
                }
                catch (NpgsqlException ex)
                {
                    _logger.LogError(ex, "执行DDL失败: {Ddl}", ddls.ToString());
                    throw ex;
                }

                await cmd.ExecuteNonQueryAsync();

                await tx.CommitAsync();
            }
            else
            {
                step = 1;
                task = await UpdateTaskAsync(
                    taskId,
                    entity =>
                    {
                        entity.Progress = (int)Math.Round(step * 100d / totalSteps);
                        entity.CurrentStep = $"正在执行第 {step}/{totalSteps} 步";
                    },
                    cancellationToken
                );
                taskid = dst.Query<int>($"").FirstOrDefault();
            }

            step = 2;
            task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Progress = (int)Math.Round(step * 100d / totalSteps);
                    entity.CurrentStep = $"正在执行第 {step}/{totalSteps} 步";
                },
                cancellationToken
            );

            await BroadcastTaskUpdatedAsync(task, $"任务正在运行，已完成 {task.Progress}%");
            // 3. 保存压缩包路径到 Result 字段
            // 示例：创建临时目录存储配置文件

            var tempDir = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "DownloadData",
                $"yw_task_{taskId}"
            );

            step = 3;
            task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Progress = (int)Math.Round(step * 100d / totalSteps);
                    entity.CurrentStep = $"正在执行第 {step}/{totalSteps} 步";
                },
                cancellationToken
            );

            await BroadcastTaskUpdatedAsync(task, $"任务正在运行，已完成 {task.Progress}%");

            task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Progress = 60;
                    entity.CurrentStep = "创建压缩包";
                },
                cancellationToken
            );

            await BroadcastTaskUpdatedAsync(task, "正在创建压缩包");

            // 创建压缩包
            var zipPath = Path.Combine(Path.GetTempPath(), $"yw_task_{taskId}.zip");
            System.IO.Compression.ZipFile.CreateFromDirectory(tempDir, zipPath);

            step = 4;
            task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Progress = (int)Math.Round(step * 100d / totalSteps);
                    entity.CurrentStep = $"正在执行第 {step}/{totalSteps} 步";
                },
                cancellationToken
            );
            await BroadcastTaskUpdatedAsync(task, "正在清理临时文件");

            // 清理临时目录
            Directory.Delete(tempDir, true);

            // 完成任务，将压缩包路径保存到 Result
            task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Completed;
                    entity.Progress = 100;
                    entity.CurrentStep = "业务任务完成";
                    entity.Result = zipPath;
                    entity.CompletedAt = DateTime.Now;
                },
                CancellationToken.None
            );

            await BroadcastTaskCompletedAsync(task);
        }
        catch (OperationCanceledException)
        {
            var task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Cancelled;
                    entity.CurrentStep = "任务已取消";
                    entity.CompletedAt = DateTime.Now;
                },
                CancellationToken.None
            );

            await BroadcastTaskCancelledAsync(task);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "YwTask {TaskId} failed", taskId);

            var task = await UpdateTaskAsync(
                taskId,
                entity =>
                {
                    entity.Status = ToolboxTaskStatus.Failed;
                    entity.CurrentStep = "业务任务失败";
                    entity.ErrorMessage = ex.Message;
                    entity.CompletedAt = DateTime.Now;
                },
                CancellationToken.None
            );

            await BroadcastTaskFailedAsync(task, ex.Message);
        }
        finally
        {
            if (_cancellations.TryRemove(taskId, out var cts))
            {
                cts.Dispose();
            }
        }
    }

    /* ---------- 序列 ---------- */
    private static async IAsyncEnumerable<string> GetSequenceDdls(
        NpgsqlConnection src,
        string keyword,
        string toKeyword
    )
    {
        var sql =
            $@"
                SELECT 'CREATE SEQUENCE IF NOT EXISTS '||quote_ident(c.relname)||' '||
                       'START '     || s.seqstart    || ' '||
                       'INCREMENT ' || s.seqincrement|| ' '||
                       'MINVALUE '  || s.seqmin      || ' '||
                       'MAXVALUE '  || s.seqmax      || ' '||
                       'CACHE '     || s.seqcache    || ';' AS ddl
                  FROM pg_class c
                  JOIN pg_namespace n ON n.oid = c.relnamespace
                  JOIN pg_sequence s  ON s.seqrelid = c.oid
                 WHERE n.nspname NOT LIKE 'pg_%'
                   AND n.nspname <> 'information_schema'
                   AND c.relname ILIKE '%{keyword}%';";
        await using var cmd = new NpgsqlCommand(sql, src);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            yield return r.GetString("ddl").Replace(keyword, toKeyword);
    }

    /* ---------- 表（含列、默认值、PK、注释） ---------- */
    private static async IAsyncEnumerable<string> GetTableDdls(
        NpgsqlConnection src,
        string keyword,
        string toKeyword
    )
    {
        // 一次性把所有需要的元数据拉出来
        var metaSql =
            $@"
                        WITH tabs AS (SELECT c.oid,
                                 quote_ident(c.relname) AS fqname
                          FROM pg_class c
                                   JOIN pg_namespace n ON n.oid = c.relnamespace
                          WHERE c.relkind = 'r'
                            AND n.nspname NOT LIKE 'pg_%'
                            AND n.nspname <> 'information_schema'
                            AND c.relname ILIKE '%{keyword}%' -- ← 替换关键字
            ),
                 cols AS (SELECT t.oid,
                                 t.fqname,
                                 a.attnum, -- 物理顺序
                                 a.attname,
                                 quote_ident(a.attname) || ' ' ||
                                 format_type(a.atttypid, a.atttypmod) ||
                                 CASE WHEN a.attnotnull THEN ' NOT NULL' ELSE '' END ||
                                 CASE
                                     WHEN a.atthasdef THEN ' DEFAULT ' ||
                                                           pg_get_expr(ad.adbin, ad.adrelid)
                                     WHEN a.attidentity = 'a' THEN ' GENERATED ALWAYS AS IDENTITY'
                                     WHEN a.attidentity = 'd' THEN ' GENERATED BY DEFAULT AS IDENTITY'
                                     ELSE ''
                                     END                               AS definition,
                                 col_description(a.attrelid, a.attnum) AS col_comment
                          FROM tabs t
                                   JOIN pg_attribute a ON a.attrelid = t.oid
                                   LEFT JOIN pg_attrdef ad ON ad.adrelid = a.attrelid AND ad.adnum = a.attnum
                          WHERE a.attnum > 0
                            AND NOT a.attisdropped),
                 pk AS (SELECT con.conrelid                                                   AS oid,
                               string_agg(quote_ident(a.attname), ', ' ORDER BY k.ordinality) AS pk_cols
                        FROM pg_constraint con
                                 JOIN pg_attribute a ON a.attrelid = con.conrelid AND a.attnum = ANY (con.conkey)
                                 JOIN LATERAL unnest(con.conkey) WITH ORDINALITY k(attnum, ordinality) ON k.attnum = a.attnum
                        WHERE con.contype = 'p'
                        GROUP BY con.conrelid),
                 tblCom AS (SELECT oid, obj_description(oid, 'pg_class') AS tbl_comment
                            FROM tabs)
            SELECT t.fqname,
                   c.attname,
                   c.definition,
                   c.col_comment,
                   CASE WHEN pk.pk_cols IS NULL THEN '' ELSE 'PRIMARY KEY (' || pk.pk_cols || ')' END AS pk,
                   COALESCE(tc.tbl_comment, '')                                                       AS tbl_comment
            FROM tabs t
                     JOIN cols c ON c.oid = t.oid
                     LEFT JOIN pk ON pk.oid = t.oid
                     LEFT JOIN tblCom tc ON tc.oid = t.oid
            ORDER BY t.fqname, c.attnum;";

        await using var cmd = new NpgsqlCommand(metaSql, src);
        await using var rdr = await cmd.ExecuteReaderAsync();

        string curFq = null;
        var colDefs = new List<string>();
        var colComments = new List<string>();
        string curPk = null;
        string curTblComment = null;

        while (await rdr.ReadAsync())
        {
            var fqname = rdr.GetString("fqname").Replace(keyword, toKeyword);
            if (curFq != fqname)
            {
                if (curFq != null)
                {
                    // 结束上一张表
                    yield return BuildCreateTable(curFq, colDefs, curPk, colComments);
                    colDefs.Clear();
                    colComments.Clear();
                }
                curFq = fqname;
            }
            var colName = rdr.IsDBNull("attname") ? null : rdr.GetString("attname");
            var def = rdr.IsDBNull("definition")
                ? null
                : rdr.GetString("definition").Replace(keyword, toKeyword);
            var colComment = rdr.IsDBNull("col_comment") ? null : rdr.GetString("col_comment");
            curPk = rdr.IsDBNull("pk") ? null : rdr.GetString("pk");
            curTblComment = rdr.IsDBNull("tbl_comment") ? null : rdr.GetString("tbl_comment");

            if (colName != null && def != null)
            {
                colDefs.Add(def);
                if (!string.IsNullOrEmpty(colComment))
                    colComments.Add(
                        $"COMMENT ON COLUMN {fqname}.{colName} IS '{colComment.Replace("'", "''")}';"
                    );
            }
        }
        if (curFq != null)
            yield return BuildCreateTable(curFq, colDefs, curPk, colComments);
    }

    private static string BuildCreateTable(
        string fq,
        List<string> colDefPkList,
        string pk,
        List<string> tblComment
    )
    {
        var sb = new StringBuilder();
        sb.Append("CREATE TABLE IF NOT EXISTS ").Append(fq).Append(" (");
        sb.Append(string.Join(", ", colDefPkList));
        if (!string.IsNullOrEmpty(pk))
            sb.Append(", ").Append(pk);
        sb.Append(");");
        if (tblComment.Count > 0)
        {
            for (var i = 0; i < tblComment.Count; i++)
            {
                sb.Append(tblComment[i]);
            }
        }

        return sb.ToString();
    }

    /* ---------- 索引（除 PK 外） ---------- */
    private static async IAsyncEnumerable<string> GetIndexDdls(
        NpgsqlConnection src,
        string keyword,
        string toKeyword
    )
    {
        var sql =
            $@"
                SELECT pg_get_indexdef(i.indexrelid)||';' AS ddl
                  FROM pg_index i
                  JOIN pg_class ci ON ci.oid = i.indexrelid
                  JOIN pg_class tc ON tc.oid = i.indrelid
                  JOIN pg_namespace ns ON ns.oid = tc.relnamespace
                 WHERE ns.nspname NOT LIKE 'pg_%'
                   AND ns.nspname <> 'information_schema'
                   AND ci.relname ILIKE '%{keyword}%'
                   AND NOT i.indisprimary;";
        await using var cmd = new NpgsqlCommand(sql, src);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            yield return r.GetString("ddl").Replace(keyword, toKeyword).Replace("public.", "");
    }

    /* ---------- 视图 ---------- */
    private static async IAsyncEnumerable<string> GetViewDdls(
        NpgsqlConnection src,
        string keyword,
        string toKeyword
    )
    {
        var sql =
            $@"
                SELECT 'CREATE OR REPLACE VIEW '||
                       quote_ident(c.relname)||' AS '||
                       pg_get_viewdef(c.oid,true)||';' AS ddl
                  FROM pg_class c
                  JOIN pg_namespace n ON n.oid = c.relnamespace
                 WHERE c.relkind='v'
                   AND n.nspname NOT LIKE 'pg_%'
                   AND n.nspname <> 'information_schema'
                   AND c.relname ILIKE '%{keyword}%'
                    ORDER BY c.oid;";
        await using var cmd = new NpgsqlCommand(sql, src);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            yield return r.GetString("ddl").Replace(keyword, toKeyword);
    }

    private async Task CleanupOldTasksAsync(CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var today = DateTime.Now.Date;

        var expiredTasks = await dbContext
            .TaskRecords.Where(x => x.CreatedAt < today)
            .ToListAsync(cancellationToken);

        if (expiredTasks.Count == 0)
        {
            return;
        }

        dbContext.TaskRecords.RemoveRange(expiredTasks);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private List<FileRenamePlanItem> BuildRenamePlan(
        string directoryPath,
        IReadOnlyList<string> files,
        string prefix,
        int startIndex
    )
    {
        var plan = new List<FileRenamePlanItem>(files.Count);
        var sourceSet = files.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var targetSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < files.Count; index++)
        {
            var sourcePath = files[index];
            var extension = Path.GetExtension(sourcePath);
            var targetName = $"{prefix}_{startIndex + index:D3}{extension}";
            var targetPath = Path.Combine(directoryPath, targetName);
            var tempPath = Path.Combine(
                directoryPath,
                $".toolbox_tmp_{Guid.NewGuid():N}{extension}"
            );

            if (!targetSet.Add(targetPath))
            {
                throw new InvalidOperationException($"目标文件名冲突：{targetName}");
            }

            if (File.Exists(targetPath) && !sourceSet.Contains(targetPath))
            {
                throw new InvalidOperationException($"目标文件已存在：{targetName}");
            }

            plan.Add(
                new FileRenamePlanItem
                {
                    SourcePath = sourcePath,
                    TempPath = tempPath,
                    TargetPath = targetPath,
                }
            );
        }

        return plan;
    }

    private Task RollbackRenamePlanAsync(IEnumerable<FileRenamePlanItem> renamePlan)
    {
        foreach (var plan in renamePlan.Reverse())
        {
            try
            {
                if (File.Exists(plan.TargetPath) && !File.Exists(plan.SourcePath))
                {
                    File.Move(plan.TargetPath, plan.SourcePath);
                    continue;
                }

                if (File.Exists(plan.TempPath) && !File.Exists(plan.SourcePath))
                {
                    File.Move(plan.TempPath, plan.SourcePath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Rollback failed for file {SourcePath}", plan.SourcePath);
            }
        }

        return Task.CompletedTask;
    }

    private async Task<ToolboxTaskItem> UpdateTaskAsync(
        string taskId,
        Action<TaskRecordEntity> updateAction,
        CancellationToken cancellationToken
    )
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var entity = await dbContext.TaskRecords.FirstAsync(x => x.Id == taskId, cancellationToken);
        updateAction(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return MapToModel(entity);
    }

    private static ToolboxTaskItem MapToModel(TaskRecordEntity entity)
    {
        return new ToolboxTaskItem
        {
            Id = entity.Id,
            Name = entity.Name,
            Type = entity.Type,
            Status = entity.Status,
            Progress = entity.Progress,
            CurrentStep = entity.CurrentStep,
            Result = entity.Result,
            ErrorMessage = entity.ErrorMessage,
            CreatedAt = entity.CreatedAt,
            StartedAt = entity.StartedAt,
            CompletedAt = entity.CompletedAt,
        };
    }

    private Task BroadcastTaskCreatedAsync(ToolboxTaskItem task)
    {
        return _hubContext
            .Clients.Groups(task.Id, TaskHub.DashboardGroup)
            .SendAsync("TaskCreated", task);
    }

    private Task BroadcastTaskUpdatedAsync(ToolboxTaskItem task, string message)
    {
        var payload = new TaskProgressMessage
        {
            TaskId = task.Id,
            TaskName = task.Name,
            Status = task.Status,
            Percentage = task.Progress,
            CurrentStep = task.CurrentStep,
            Message = message,
            Timestamp = DateTime.Now,
        };

        return _hubContext
            .Clients.Groups(task.Id, TaskHub.DashboardGroup)
            .SendAsync("TaskUpdated", payload);
    }

    private Task BroadcastTaskCompletedAsync(ToolboxTaskItem task)
    {
        return _hubContext
            .Clients.Groups(task.Id, TaskHub.DashboardGroup)
            .SendAsync("TaskCompleted", task);
    }

    private Task BroadcastTaskCancelledAsync(ToolboxTaskItem task)
    {
        return _hubContext
            .Clients.Groups(task.Id, TaskHub.DashboardGroup)
            .SendAsync("TaskCancelled", task);
    }

    private Task BroadcastTaskFailedAsync(ToolboxTaskItem task, string errorMessage)
    {
        return _hubContext
            .Clients.Groups(task.Id, TaskHub.DashboardGroup)
            .SendAsync(
                "TaskFailed",
                new
                {
                    task.Id,
                    task.Name,
                    ErrorMessage = errorMessage,
                    task.CompletedAt,
                }
            );
    }
}
