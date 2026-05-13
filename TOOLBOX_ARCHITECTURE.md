# 工具箱架构与实施方案

## 目标

- 构建前后端分离的本地工具箱
- 支持长时间运行任务的实时进度展示
- 支持多个任务同时执行
- 提供基于服务端配置密码的登录能力
- 仅保留当天任务记录

## 当前约束

- 前端：`Vue 3 + TypeScript + Vite + antdv-next`
- 后端：`C# / ASP.NET Core`
- 部署方式：本地部署
- 任务恢复：不需要
- 任务历史：仅保留当天
- 默认并发：无限制
- 登录方式：服务端配置密码

## 推荐方案

### 实时通信

使用 `SignalR`。

原因：

- 与 ASP.NET Core 集成直接
- 前端接入成本低
- 自动重连能力成熟
- 支持按任务分组推送

### 任务执行模型

- API 接收任务创建请求
- 任务写入 SQLite 并进入任务管理器
- 每个任务独立后台执行
- 执行中通过 `IHubContext` 向对应任务组推送进度
- 完成后更新任务状态和结果

### 鉴权模型

- 服务端从 SQLite 配置表读取登录密码
- 登录成功后签发 JWT
- 前端使用 JWT 调用 API 和建立 SignalR 连接

### 存储策略

- `SQLite` 保存配置和当天任务记录
- 定时清理非当天数据

## 第一阶段落地范围

### 后端

- 登录接口
- JWT 鉴权
- SignalR Hub
- SQLite 持久化任务管理器
- 示例长任务接口
- 当天任务列表接口
- 设置接口与密码修改接口

### 前端

- 登录接入后端
- token 持久化
- 任务工作台页面
- 创建示例任务
- 实时显示任务进度

## 后端结构

第一阶段采用单项目最小实现：

```text
tool-core/ToolBox.Api
├── Controllers
├── Data
├── Hubs
├── Models
├── Services
├── Infrastructure
└── Program.cs
```

这样可以先跑通链路，再按需要拆分为多层项目。

## API 设计

### `POST /api/auth/login`

请求：

```json
{
  "password": "your-password"
}
```

响应：

```json
{
  "success": true,
  "message": "登录成功",
  "data": {
    "token": "jwt-token",
    "expiresIn": 86400
  }
}
```

### `GET /api/auth/verify`

校验 token 是否有效。

### `GET /api/tasks`

获取当天任务列表。

### `POST /api/tasks/demo`

创建一个示例长任务，用于验证实时进度链路。

### `DELETE /api/tasks/{taskId}`

取消任务。

### `GET /api/settings`

获取公开配置。

### `PUT /api/settings/password`

更新系统登录密码。

## SignalR 协议

Hub 地址：`/hubs/tasks`

客户端调用：

- `SubscribeTask(taskId)`
- `UnsubscribeTask(taskId)`
- `SubscribeDashboard()`

服务端事件：

- `TaskCreated`
- `TaskUpdated`
- `TaskCompleted`
- `TaskFailed`
- `TaskCancelled`

## 前端页面规划

- `/` 登录页
- `/dashboard` 任务工作台

工作台第一阶段能力：

- 查看当天任务
- 启动示例任务
- 查看实时进度
- 查看任务完成状态
- 取消运行中任务

## 下一步

当前代码已经完成：

1. 后端可运行骨架
2. 前端登录与工作台打通
3. SignalR 实时任务链路验证
4. SQLite 持久化任务与密码配置

下一步建议：

1. 接入真实文件、图像、视频工具执行器
2. 增加任务详情、日志和结果文件管理
3. 增加设置页，支持前端修改密码
4. 将前端产物并入后端静态目录做单体部署
