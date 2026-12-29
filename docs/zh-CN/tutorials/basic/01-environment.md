---
title: "1. 准备示例环境"
description: "核对 global.json 指定的 .NET SDK 版本，并在运行前阅读 MinimalApp.csproj 的最小依赖配置。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 10 控制台"
key_apis: ["GFramework.Core"]
difficulty: "beginner"
---

# 1. 准备示例环境 {#overview}

## 学习目标 {#goal}

确认本机 `.NET` SDK 与仓库工具链要求一致，并理解为什么 `MinimalApp` 只需要引用单个框架模块（`GFramework.Core`）和标准 `Microsoft.Extensions.Logging`。

## 核心概念与原因 {#concept}

GFramework 将**构建本仓库源码**与**在外部项目消费 NuGet 包**清晰区分：

- **外部项目安装 NuGet 包**：全部运行时与 `.Abstractions` 包（`GeWuYou.GFramework.Core`、`Cqrs`、`Game`、`Game.Modding`、`Gameplay.*`、`Ecs.Arch`、`Networking`、`Networking.Steam`、`Godot.*`、`Testing`）均统一面向 `net10.0`（源码生成器与分析器面向 `netstandard2.0`）。
- **构建仓库内样例（`Samples/MinimalApp`）**：仓库根目录 `global.json` 指定 `.NET` SDK `10.0.403`（`rollForward: "latestPatch"`），保证本地和 CI 的编译与分析器行为一致。

完整版本与宿主兼容矩阵见[环境要求](../../getting-started/installation.md#requirements)。

## 代码走读 {#walkthrough}

打开 `Samples/MinimalApp/MinimalApp.csproj`：

<<< ../../../../Samples/MinimalApp/MinimalApp.csproj{xml}

关键观察点：

1. **单一框架依赖**：工程仅引用 `GFramework.Core`，不会被动引入 CQRS、Game、Godot 或任何源码生成器。
2. **显式 `.NET` 控制台日志**：`GeWuYou.GFramework.Core` 不传递依赖 `Microsoft.Extensions.Logging.Console`。控制台应用需显式安装该包，并在 `Program.cs` 的纯标准 DI 路径与 `OrderArchitecture.ConfigureServices` 中注册 `AddSimpleConsole()`（或 `AddConsole()`）。
3. **显式编译卫生**：启用 `<Nullable>enable</Nullable>` 与 `<ImplicitUsings>disable</ImplicitUsings>`，确保每个命名空间与可空性都清晰可见。

::: info 独立新建项目配置
在你自己的独立控制台项目中，用以下命令替代 `<ProjectReference Include="..\..\GFramework.Core\GFramework.Core.csproj" />`：

```bash
dotnet add package GeWuYou.GFramework.Core
dotnet add package Microsoft.Extensions.Logging.Console
```

若宿主是 Godot（使用 `GodotLoggerProvider`）或其他非控制台应用，可省略 `Microsoft.Extensions.Logging.Console`。
:::

## 验证方式 {#verify}

在仓库根目录检查当前解析到的 SDK 版本并构建 `MinimalApp`：

```bash
dotnet --version
dotnet build Samples/MinimalApp -c Release
```

预期结果：
- `dotnet --version` 输出 `10.0.403` 或 `10.0.4xx` 功能带内的较新补丁版本。
- `dotnet build` 以 `0 Warning(s)`、`0 Error(s)` 成功完成。

::: warning 处理 `global.json` SDK 版本不匹配
若提示未找到 `10.0.403` 版本 SDK，请先安装 `.NET` SDK `10.0.403`（或同功能带较新补丁）后再构建仓库示例。
:::

## 下一步 {#next}

继续阅读[第 2 步：理解启动入口](./02-project-setup.md)，运行示例并对比纯标准 `.NET` DI 与 `Architecture`。
