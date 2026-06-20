# Arc Shelf

Arc Shelf 是一个本地第三方游戏管理库软件，用于管理个人创作、原型构建、外部平台游戏和其他第三方游戏。项目重点是稳定的本地数据管理、可编辑启动配置，以及每个游戏独立的封面、横幅、图标等美术资源。

当前主线实现为 **C# + .NET + WinUI + SQLite**。项目已放弃 Web 原型，公开仓库仅保留 WinUI 桌面程序相关代码。

## 功能特性

- 管理个人创作、第三方游戏、独立游戏、原型构建和外部平台游戏。
- 为每个游戏维护标题、类型、引擎、状态、启动路径、工作目录、来源和启动配置。
- 为每个游戏导入并显示独立美术资源，包括封面、横幅和图标。
- 使用 SQLite 持久化游戏库和启动日志。
- 支持添加、编辑、保存、删除游戏。
- 支持通过原生 Windows 文件/文件夹选择器选择启动文件、工作目录和来源目录。
- 支持扫描本地文件夹，导入 `.exe`、`.bat`、`.cmd`、`.url` 启动目标。
- 支持启动游戏，并记录启动成功或被阻止的原因。
- 支持 SQLite 数据库备份和恢复。
- 提供 WinUI 卡片式游戏库界面、状态徽标、元数据展示和右侧详情编辑面板。

## 技术栈

- 语言：C#
- 运行时：.NET 10
- 桌面界面：WinUI 3 / Windows App SDK
- 本地数据库：SQLite / Microsoft.Data.Sqlite
- 数据访问：仓储接口 + SQLite 实现

## 项目结构

```text
src/
  ArcShelf.Core/          核心模型、服务、仓储接口、种子数据
  ArcShelf.Data.Sqlite/   SQLite 数据库、表结构、读写实现
  ArcShelf.WinUI/         WinUI 3 桌面应用

tools/
  ArcShelf.Tools.Check/        核心逻辑检查工具
  ArcShelf.Tools.SqliteCheck/  SQLite 流程检查工具

scripts/
  publish-winui.ps1       发布 WinUI 应用
  package-winui.ps1       生成 ZIP 分发包
  package-msix.ps1        生成未签名 MSIX 包

docs/
  dotnet-winui-sql-migration.md  .NET / WinUI / SQL 迁移记录
  publish-winui.md               发布和打包说明

```

## 环境要求

- Windows 10 19041 或更高版本
- .NET 10 SDK
- Windows App SDK / WinUI 3 运行依赖
- PowerShell

## 运行 WinUI 桌面应用

先发布 WinUI 应用：

```powershell
powershell -ExecutionPolicy Bypass -File scripts\publish-winui.ps1
```

发布后运行：

```text
dist\winui\ArcShelf.WinUI.exe
```

也可以双击：

```text
ArcShelf.WinUI.cmd
```

## 生成分发包

生成 ZIP 包：

```powershell
powershell -ExecutionPolicy Bypass -File scripts\package-winui.ps1
```

输出：

```text
dist\ArcShelf-WinUI-win-x64.zip
dist\ArcShelf-WinUI-win-x64.manifest.txt
```

生成未签名 MSIX 包：

```powershell
powershell -ExecutionPolicy Bypass -File scripts\package-msix.ps1
```

输出：

```text
dist\msix\ArcShelf-WinUI-win-x64.msix
```

注意：MSIX 包当前未签名。正式发布前需要使用可信证书签名，否则 Windows 默认不会直接安装。

## 验证

运行核心检查：

```powershell
dotnet run --project tools\ArcShelf.Tools.Check\ArcShelf.Tools.Check.csproj
```

运行 SQLite 检查：

```powershell
dotnet run --project tools\ArcShelf.Tools.SqliteCheck\ArcShelf.Tools.SqliteCheck.csproj
```

构建完整解决方案：

```powershell
dotnet build ArcShelf.slnx
```

发布并打包：

```powershell
powershell -ExecutionPolicy Bypass -File scripts\publish-winui.ps1
powershell -ExecutionPolicy Bypass -File scripts\package-winui.ps1
powershell -ExecutionPolicy Bypass -File scripts\package-msix.ps1
```

## 数据位置

WinUI 应用的用户数据保存在：

```text
%LocalAppData%\ArcShelf\arc-shelf.db
%LocalAppData%\ArcShelf\assets\
```

- `arc-shelf.db` 保存游戏库和启动日志。
- `assets\` 保存导入的封面、横幅和图标资源。
- 数据库备份和恢复通过应用内按钮完成。

## 启动行为

Arc Shelf 在启动游戏前会验证游戏记录和启动路径：

- 没有配置启动文件时会阻止启动。
- 启动文件不存在时会阻止启动。
- 成功启动时会记录进程 ID。
- 所有启动尝试都会写入 SQLite 启动日志。

示例种子游戏使用的是占位路径，因此首次运行时直接启动这些示例游戏会产生可见的安全阻止信息。配置真实启动文件后即可正常启动。

## GitHub 发布建议

公开发布前建议确认以下事项：

- 检查 `.gitignore`，确保 `dist/`、`bin/`、`obj/`、`app-data/`、`node_modules/`、Web 原型目录不会提交。
- 不提交个人数据库、导入的本地游戏资源或真实启动路径。
- 根据项目授权意图添加 `LICENSE` 文件。当前仓库未指定开源许可证。
- 如需发布 MSIX，先建立正式签名流程。
- GitHub Releases 可上传 `dist\ArcShelf-WinUI-win-x64.zip` 和签名后的 MSIX。

## 许可证

当前未指定许可证。公开仓库不等于开源授权；如果希望他人可以使用、修改或分发本项目，请先添加明确的开源许可证。
