<p align="center">
  <img src="src/TodoList.App/Assets/Square150x150Logo.scale-200.png" width="120" alt="Todo List 图标" />
</p>

<h1 align="center">Todo List</h1>

<p align="center">基于 C#、WinUI 3 和 SQLite 的 Windows 本地个人任务管理工具。</p>

## 项目简介

Todo List 面向个人工作场景，所有任务、分类、便签和设置均保存在本机，不依赖账号或云端服务。界面遵循 Fluent UI，支持主窗口、系统托盘和可拖动桌面小组件。

## 主要功能

- 今日待办、重要任务、全部任务、已完成、已过期和回收站视图
- 新建、编辑、完成、取消完成、删除、恢复及永久删除任务
- P1、P2、P3 优先级，开始时间、截止时间和预计工时
- 独立分类管理、无分类任务、标签和子任务
- 重复任务、到期提醒和 Windows Toast 通知
- 列表与轻量甘特图视图
- 最多 20 个便签及便签桌面小组件
- 待办桌面小组件、位置锁定、透明度和显示层级设置
- 系统托盘常驻、快速创建任务和窗口恢复
- 周报统计与可复制周报文本
- SQLite 本地存储、结构迁移和本地备份能力

## 技术栈

| 模块 | 技术 |
| --- | --- |
| 桌面界面 | WinUI 3、Windows App SDK |
| 业务代码 | C#、.NET 8 |
| 本地数据 | SQLite、Microsoft.Data.Sqlite |
| 自动化测试 | xUnit |

目标架构包括 `x64`、`x86` 和 `ARM64`。

## 环境要求

- Windows 10 1809（Build 17763）或更高版本
- Visual Studio 2022，并安装 .NET 桌面开发及 WinUI 3/Windows App SDK 相关组件
- .NET 8 SDK 或能够构建 `net8.0` 目标框架的更高版本 SDK

## 使用 Visual Studio 启动

1. 打开 [`TodoList.slnx`](TodoList.slnx)。
2. 将 `TodoList.App` 设置为启动项目。
3. 选择 `Debug` 和 `x64`；Core、Data、Tests 项目保持配置管理器中的兼容平台即可。
4. 按 `F5` 调试运行，或按 `Ctrl+F5` 不调试运行。

如果错误列表只显示 IntelliSense 错误但项目能够生成，请重新加载项目或关闭 Visual Studio 后清理 `.vs` 缓存。

## 使用命令行启动

在项目根目录执行：

```powershell
dotnet restore src\TodoList.App\TodoList.App.csproj -p:Platform=x64
dotnet build src\TodoList.App\TodoList.App.csproj --no-restore -p:Platform=x64 -m:1
dotnet run --project src\TodoList.App\TodoList.App.csproj --no-build -p:Platform=x64
```

首次启动会自动创建应用目录、SQLite 数据库和默认分类。

## 发布

当前工程使用自包含文件夹发布，不生成 MSIX 安装包。根据目标设备执行对应命令：

### Windows x64

```powershell
dotnet publish src\TodoList.App\TodoList.App.csproj -c Release -p:Platform=x64 -p:PublishProfile=win-x64
```

输出目录：

```text
src\TodoList.App\bin\Release\net8.0-windows10.0.26100.0\win-x64\publish\
```

### Windows x86

```powershell
dotnet publish src\TodoList.App\TodoList.App.csproj -c Release -p:Platform=x86 -p:PublishProfile=win-x86
```

### Windows ARM64

```powershell
dotnet publish src\TodoList.App\TodoList.App.csproj -c Release -p:Platform=ARM64 -p:PublishProfile=win-arm64
```

发布时 `TodoList.Core`、`TodoList.Data` 和 NuGet 依赖会按照项目引用自动进入发布目录。分发时必须复制整个 `publish` 文件夹，不能只复制 `TodoList.App.exe`。

## 本地数据

应用数据默认位于：

```text
%LOCALAPPDATA%\TodoList\
|-- todo.sqlite3
|-- Backups\
`-- Logs\
    `-- crash.log
```

- `todo.sqlite3`：任务、分类、便签、小组件状态和应用设置
- `Backups`：本地数据库备份
- `Logs`：崩溃与诊断日志

应用升级不会主动覆盖数据库。迁移、备份或重新安装前，建议先备份整个 `%LOCALAPPDATA%\TodoList` 目录。

## 项目结构

```text
.
|-- src/
|   |-- TodoList.Core/          # 任务规则和领域模型
|   |-- TodoList.Data/          # SQLite、仓储、迁移和备份
|   `-- TodoList.App/           # WinUI 3 桌面应用
|-- tests/
|   |-- TodoList.Core.Tests/    # Core 定向测试
|   `-- TodoList.Data.Tests/    # Data 定向测试
|-- tools/                      # 图标等开发辅助工具
|-- docs/                       # 产品设计与架构文档
`-- TodoList.slnx
```

## 定向测试

按测试类运行 Core 测试：

```powershell
dotnet test tests\TodoList.Core.Tests\TodoList.Core.Tests.csproj --no-restore -m:1 --filter "FullyQualifiedName~CategoryServiceTests"
```

按测试类运行 Data 测试：

```powershell
dotnet test tests\TodoList.Data.Tests\TodoList.Data.Tests.csproj --no-restore -m:1 --filter "FullyQualifiedName~DatabaseInitializerTests"
```

## 相关文档

- [正式产品设计](docs/product-design.md)
- [分类与数据库设计](docs/category-and-database.md)
- [应用数据目录设计](docs/app-storage.md)
- [图标生成脚本](tools/generate_app_icons.py)
