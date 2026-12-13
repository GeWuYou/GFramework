---
title: "应用配置"
description: "在组合根使用标准 Microsoft.Extensions.Configuration 与强类型 Options 加载、校验并注入启动参数。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10"
key_apis: ["IConfiguration", "ConfigurationBuilder", "IOptions<T>"]
difficulty: "beginner"
---

# 应用配置 {#overview}

GFramework 刻意**不**对应用启动配置额外封装私有接口，而是遵循标准 .NET 实践：在组合根中通过 `Microsoft.Extensions.Configuration`（`IConfiguration`）读取部署与运行参数，完成校验后再以强类型 Options 或参数对象通过构造函数注入到各服务中。

## 适用场景

应用启动配置、游戏内容表与玩家个人偏好拥有不同的所有权与持久化节奏，应清晰分离：

| 数据类别 | 推荐机制 | 典型内容 | 可变性与持久化 |
| --- | --- | --- | --- |
| 应用 / 宿主启动参数 | `Microsoft.Extensions.Configuration` + 强类型 Options | 服务端地址、功能开关、日志级别、模拟步长 | 启动后只读；来自 JSON、环境变量、命令行参数 |
| 静态游戏内容表 | [类型化配置系统](../game/config-system.md) | 武器数值、敌人属性、掉落表、YAML/JSON Schema | 运行时只读内容；支持 Schema 校验与重载 |
| 玩家个人偏好 | [设置服务](../game/setting.md) | 音量、分辨率、键位映射、语言选择 | 运行时可修改；持久化到用户存档目录 |

## 安装

按宿主需要添加标准 .NET 配置包（例如 JSON 文件与环境变量提供程序）：

```bash
dotnet add package Microsoft.Extensions.Configuration
dotnet add package Microsoft.Extensions.Configuration.Binder
dotnet add package Microsoft.Extensions.Configuration.Json
dotnet add package Microsoft.Extensions.Configuration.EnvironmentVariables
```

## 最小可运行示例

在组合根中将配置节绑定到纯 C# Options 类型，在构造依赖服务**之前**执行范围与必填校验，并向业务服务注入强类型 Options 而非原始 `IConfiguration`：

```csharp
using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public sealed class SimulationOptions
{
    public const string SectionName = "Simulation";

    public double FixedStepSeconds { get; set; } = 0.05;
    public int MaxStepsPerFrame { get; set; } = 8;
    public string Region { get; set; } = "default";

    public void Validate()
    {
        if (!double.IsFinite(FixedStepSeconds) || FixedStepSeconds <= 0)
        {
            throw new InvalidOperationException("Simulation:FixedStepSeconds must be a positive finite number.");
        }

        if (MaxStepsPerFrame is < 1 or > 60)
        {
            throw new InvalidOperationException("Simulation:MaxStepsPerFrame must be between 1 and 60.");
        }

        if (string.IsNullOrWhiteSpace(Region))
        {
            throw new InvalidOperationException("Simulation:Region is required.");
        }
    }
}

public sealed class MatchSimulation(SimulationOptions options)
{
    public double StepSeconds => options.FixedStepSeconds;
}

public static class ConfigurationDemo
{
    public static ServiceProvider BuildCompositionRoot(string[] args)
    {
        // 在组合根按优先级叠加配置源。
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Simulation:FixedStepSeconds"] = "0.02",
                ["Simulation:MaxStepsPerFrame"] = "5",
                ["Simulation:Region"] = "ap-east",
            })
            .AddEnvironmentVariables(prefix: "MYGAME_")
            .Build();

        // 启动时立即绑定并校验，尽早暴露非法配置。
        var simOptions = configuration
            .GetSection(SimulationOptions.SectionName)
            .Get<SimulationOptions>() ?? new SimulationOptions();
        simOptions.Validate();

        var services = new ServiceCollection();
        services.AddSingleton(simOptions);
        services.AddSingleton<MatchSimulation>();
        return services.BuildServiceProvider();
    }
}
```

如果使用 `Microsoft.Extensions.Hosting`，也可以等价地使用 `services.AddOptions<SimulationOptions>().BindConfiguration(SimulationOptions.SectionName).Validate(...).ValidateOnStart()`。

## 核心 API 与契约

| API | 命名空间 | 职责 | 线程模型与所有权 |
| --- | --- | --- | --- |
| `ConfigurationBuilder` | `Microsoft.Extensions.Configuration` | 叠加 JSON 文件、环境变量、命令行或内存测试字典等多层配置源。 | 仅在组合根启动阶段使用一次。 |
| `IConfiguration` | `Microsoft.Extensions.Configuration` | 分层键值读取与 `GetSection(...)` 绑定入口。 | 留在组合根；避免把原始 `IConfiguration` 散落注入到领域服务。 |
| 强类型 Options / `IOptions<T>` | 应用层 / `Microsoft.Extensions.Options` | 经过启动校验的强类型参数对象，供服务消费。 | 启动校验完成后支持安全并发读取。 |

## 常见陷阱与最佳实践

::: warning 启动前尽早失败校验
务必在组合根构建阶段校验必填项、非空字符串与数值边界。把缺失配置或非法 `0` 步长拖延到对局运行时才暴露，会让排错成本大幅增加。
:::

::: warning 不要把 `IConfiguration` 透传到所有服务
在领域模型中直接依赖 `IConfiguration` 会隐藏真实依赖、让单元测试耦合于魔法字符串键名。应集中在组合根绑定一次，只向服务传递所需的强类型参数对象。
:::

::: tip 将密钥与受控配置文件分离
API 密钥、中继令牌与本地覆盖值应通过环境变量或本地用户密钥注入，不要提交到版本库中的 `appsettings.json`。
:::

## 相关主题

- [宿主环境](./environment.md) — 在启动时解析内容根目录、用户数据目录与环境名称。
- [类型化配置系统](../game/config-system.md) — 支持 Schema 校验的游戏内容配置表（`GeWuYou.GFramework.Game`）。
- [设置服务](../game/setting.md) — 支持运行时修改与持久化的玩家偏好设置。
- [应用日志](./logging.md) — 配置日志级别与输出管线。
