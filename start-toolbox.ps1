param(
    [switch]$SkipRestore
)

$ErrorActionPreference = 'Stop'

$workspaceRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$frontendRoot = Join-Path $workspaceRoot 'tool-ui'
$backendProject = Join-Path $workspaceRoot 'tool-core\ToolBox.Api\ToolBox.Api.csproj'

function Assert-CommandExists {
    param([string]$Name)

    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "未找到命令: $Name"
    }
}

Assert-CommandExists 'dotnet'
Assert-CommandExists 'pnpm'

if (-not (Test-Path -LiteralPath $backendProject)) {
    throw "未找到后端项目: $backendProject"
}

if (-not (Test-Path -LiteralPath (Join-Path $frontendRoot 'node_modules'))) {
    Write-Host '检测到前端依赖未安装，开始执行 pnpm install...'
    & pnpm install --dir $frontendRoot
}

$runArguments = @('run', '--project', $backendProject)

if ($SkipRestore) {
    $runArguments += '--no-restore'
}

Write-Host '正在启动工具箱服务...'
Write-Host '访问地址: http://localhost:5190/'
& dotnet @runArguments
