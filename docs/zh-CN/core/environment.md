---
title: "宿主环境"
description: "在组合根解析运行路径、环境名称、平台信息与系统时钟，并以显式契约注入业务服务。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10"
key_apis: ["IHostEnvironment", "ITimeProvider", "SystemTimeProvider", "Environment", "OperatingSystem"]
difficulty: "beginner"
---

# 宿主环境 {#overview}

GFramework 刻意不引入框架私有的全局 `IEnvironment` 单例。控制台程序、ASP.NET / .NET Generic Host 服务端、单元测试运行器与 Godot 客户端各自通过不同的平台 API 提供环境名称、内容根目录与可写用户目录。推荐的做法是在**组合根**中一次性完成解析，再将显式的路径/运行时契约（以及 `ITimeProvider`）注入到需要它们的服务中。

## 适用场景

每当适配器需要定位只读资源（如本地化表、内容配置目录）、可写用户目录（存档、日志、缓存）或宿主元数据（开发/生产模式、操作系统判断）时，都应采用该模式：

| 宿主类型 | 环境与路径来源 | 建议注入服务的契约 |
| --- | --- | --- |
| .NET Generic Host / Worker / 服务端 | `IHostEnvironment`（`EnvironmentName`、`ContentRootPath`）、`AppContext.BaseDirectory`、`Environment.GetFolderPath(...)` | 不可变 `HostPaths` / 运行时选项记录 + `ITimeProvider` |
| Godot 客户端 | 宿主适配器解析 `res://` / `user://`（`ProjectSettings.GlobalizePath`、`OS.GetUserDataDir()`）或使用[Godot 存储](../godot/storage.md) | 已解析的绝对路径或存储抽象（`IStorage`） |
| 单元测试 | 临时目录（`Path.GetTempPath()`）与模拟 `ITimeProvider` | 测试隔离的 `HostPaths` 与确定性替身 |

## 安装

安装 `GeWuYou.GFramework.Core` 即可使用 `ITimeProvider` / `SystemTimeProvider` 等核心契约；仅在消费 `IHostEnvironment` 的 .NET Generic Host 项目中添加 `Microsoft.Extensions.Hosting.Abstractions`。

## 最小可运行示例

在应用层定义一个宿主无关的路径记录，在各宿主的组合根中分别填充，并在生产环境注册 `SystemTimeProvider` 作为 `ITimeProvider`（测试中可替换为可控假时钟）：

```csharp
using System;
using System.IO;
using GFramework.Core.Abstractions.Time;
using GFramework.Core.Time;
using Microsoft.Extensions.DependencyInjection;

public sealed record HostPaths(
    string EnvironmentName,
    string ContentRoot,
    string UserDataRoot,
    bool IsDevelopment)
{
    public string LocalizationDirectory => Path.Combine(ContentRoot, "localization");
    public string SavesDirectory => Path.Combine(UserDataRoot, "saves");
}

public sealed class SaveIndexService(HostPaths paths, ITimeProvider timeProvider)
{
    public string GetLatestSavePath() => Path.Combine(paths.SavesDirectory, "latest.json");
    public DateTime GetTimestampUtc() => timeProvider.UtcNow;
}

public static class HostEnvironmentDemo
{
    public static ServiceProvider BuildStandaloneHost()
    {
        var envName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";
        var contentRoot = AppContext.BaseDirectory;
        var userDataRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MyGame");

        var hostPaths = new HostPaths(
            EnvironmentName: envName,
            ContentRoot: contentRoot,
            UserDataRoot: userDataRoot,
            IsDevelopment: string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase));

        var services = new ServiceCollection();
        services.AddSingleton(hostPaths);
        services.AddSingleton<ITimeProvider, SystemTimeProvider>();
        services.AddSingleton<SaveIndexService>();
        return services.BuildServiceProvider();
    }
}
```

在 .NET Generic Host（`Host.CreateApplicationBuilder`）中，可直接从 `builder.Environment.EnvironmentName`、`builder.Environment.ContentRootPath` 与 `builder.Environment.IsDevelopment()` 填充 `HostPaths`。在 Godot 中，可在 Godot 组合根中填充路径，或直接将文件持久化委托给[Godot 存储](../godot/storage.md)。

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `IHostEnvironment` | `Microsoft.Extensions.Hosting` | 标准 .NET 宿主元数据（`EnvironmentName`、`ApplicationName`、`ContentRootPath`、`ContentRootFileProvider`）。 | 只读宿主服务；将解析集中在组合根。 |
| `ITimeProvider` / `SystemTimeProvider` | `GFramework.Core.Abstractions.Time` / `GFramework.Core.Time` | 可注入的 UTC 系统时钟（`DateTime UtcNow`），便于时间戳单元测试。 | 无状态且线程安全（返回 `DateTime.UtcNow`）。 |
| `OperatingSystem` / `Environment` | `System` | 平台检测（`IsWindows()`、`IsLinux()`、`IsMacOS()`、`IsAndroid()`、`IsIOS()`）与标准系统目录解析。 | 优先收敛到宿主适配器，避免在领域逻辑中到处散落平台分支。 |

## 常见陷阱与最佳实践

::: warning 不要让引擎虚拟路径渗入纯领域服务
纯 .NET 库（包括 Core 的 `LocalizationManager` 和 `System.IO` 适配器）在打包导出后无法直接打开 Godot 的虚拟 URI（`res://`、`user://`）。务必在宿主层完成路径解析，或注入引擎层实现的存储接口（`IStorage`）。
:::

::: warning 避免向内容根目录写入数据
在已安装应用或移动端/沙盒平台上，内容根目录（`AppContext.BaseDirectory` 或 `res://`）通常是只读的。存档、缓存与滚动日志必须写入宿主提供的用户数据目录。
:::

::: tip 将路径与时间作为显式依赖便于测试
通过构造函数注入 `HostPaths` 与 `ITimeProvider`，单元测试可以在隔离的临时目录与确定性时间戳下并行运行，无需修改全局环境变量或污染本机用户目录。
:::

## 相关主题

- [应用配置](./configuration.md) — 在组合根加载并校验启动参数。
- [Godot 存储](../godot/storage.md) — Godot 宿主中的 `user://` 存储与存档路径映射。
- [存储抽象](../game/storage.md) — `GeWuYou.GFramework.Game` 中的跨宿主存储契约。
