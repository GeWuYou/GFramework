---
title: "组织项目依赖"
description: "在领域逻辑、应用用例、宿主适配与组合根之间建立清晰且可静态校验的依赖边界。"
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Core.Abstractions"
  - "GeWuYou.GFramework.Analyzers"
host: "any-dotnet-or-godot"
key_apis:
  - "Architecture"
  - "IArchitectureModule"
  - "IEventBus"
  - "IServiceCollection"
difficulty: "intermediate"
---

# 组织项目依赖 {#overview}

当游戏从原型进入长期迭代阶段，最大的维护成本往往来自引擎类型（`Godot.Node`、`SceneTree`）、静态单例与 DI 服务定位器渗入玩法核心。将代码划分为四个职责明确的层次，既能保持纯 .NET 单元测试的高速反馈，又能让宿主层保持精简清晰。

## 分层依赖模型 {#layered-model}

```mermaid
flowchart TD
    ROOT["组合根 (Godot 启动节点 / Program.cs)"] --> APP["应用层 (CQRS 处理器、System、用例编排)"]
    ROOT --> HOST["宿主适配层 (Godot UI、场景、存储、传输层)"]
    APP --> DOMAIN["领域层 (Model、Rule、Gameplay.* — 纯 C#)"]
    HOST --> ABS["抽象契约 (*.Abstractions, netstandard2.1)"]
    APP --> ABS
    DOMAIN --> ABS
```

| 层次 | 允许依赖 | 禁止依赖 | 典型代码 |
| --- | --- | --- | --- |
| **领域层（Domain）** | `*.Abstractions`、`Gameplay.*`、BCL | `Godot.*`、`GFramework.Godot.*`、`IServiceProvider`、`System.IO` | 对局状态模型、战斗数值公式、回合规则与不变量 |
| **应用层（Application）** | 领域层、`*.Abstractions`、`GFramework.Cqrs.Abstractions` | `Godot.*`、具体文件/网络实现、`IArchitecture.Services` | 开始/继续/存档用例、CQRS 处理器、状态流转 |
| **宿主适配层（Host Adapters）** | `*.Abstractions`、`GFramework.Godot`、引擎/平台 SDK | 绕过命令或应用服务直接改写领域内部状态 | `GodotUiView`、`GodotSceneRoot`、`GodotFileStorage`、ENet/Steam 传输 |
| **组合根（Composition Root）** | 全部层次与具体实现包 | 业务规则或每帧模拟逻辑 | `Architecture` 子类、`IArchitectureModule` 注册、启停编排 |

## 构造函数注入 vs 服务定位器 {#di-discipline}

在业务服务中通过构造函数显式声明依赖，不要从 `IArchitecture.Services` 拉取服务或把 `IServiceProvider` 注入到玩法逻辑里。

### 反例：在业务服务内部使用服务定位器 {#avoid-service-locator}

```csharp
// DON'T：隐藏真实依赖，并会触发 GF_Arch_002
using GFramework.Core.Abstractions.Architectures;
using Microsoft.Extensions.DependencyInjection;

public sealed class RewardService(IArchitecture architecture)
{
    public void GrantBonus(int amount)
    {
        var wallet = architecture.Services.GetRequiredService<IWalletModel>();
        wallet.AddGold(amount);
    }
}
```

### 正例：通过构造函数显式声明协作者 {#prefer-constructor-injection}

```csharp
// DO：依赖关系一眼可见、易于单元测试，并在组合阶段即完成校验
using GFramework.Core.Abstractions.Events;

public sealed class RewardService(IWalletModel wallet, IEventBus eventBus)
{
    public void GrantBonus(int amount)
    {
        wallet.AddGold(amount);
        eventBus.Publish(new BonusGrantedEvent(amount));
    }
}
```

## 按功能拆分模块注册 {#feature-modules}

将关联服务的注册组织到高内聚的 `IArchitectureModule` 中，避免启动类不断膨胀：

```csharp
using GFramework.Core.Abstractions.Architectures;
using Microsoft.Extensions.DependencyInjection;

namespace MyGame.Economy;

public sealed class EconomyModule : IArchitectureModule
{
    public void Register(IServiceCollection services)
    {
        services.AddSingleton<IWalletModel, WalletModel>();
        services.AddSingleton<RewardService>();
    }
}
```

对于中大型 Godot 游戏，推荐至少拆分为三个项目（可参考 `Samples/DodgeTheCreeps.Advanced.Core` + `Samples/DodgeTheCreeps.Advanced`）：
1. `MyGame.Core`（`net8.0`/`net10.0`，零 Godot 引用）——领域模型、规则、CQRS 处理器与 `IArchitectureModule`。
2. `MyGame.Godot`（`net10.0`，`Godot.NET.Sdk`）——场景、UI 视图、输入/存储适配器与组合根。
3. `MyGame.Tests`——直接面向 `MyGame.Core` 运行的快速 NUnit 测试。

## 用编译器强制守住边界 {#compile-time-enforcement}

安装 `GeWuYou.GFramework.Analyzers` 并在 `.editorconfig` 中按目录配置禁用命名空间：

```ini
[src/MyGame.Core/**.cs]
gframework_size.max_file_lines = 500
gframework_arch.forbidden_namespaces = Godot.*, GFramework.Godot.*, Microsoft.Extensions.DependencyInjection.*
dotnet_diagnostic.GF_Arch_001.severity = error
dotnet_diagnostic.GF_Arch_002.severity = error
```

::: tip 避免过度抽象
只在跨越真实边界的地方定义接口（引擎 API、文件 I/O、网络传输、时钟或模组钩子）。纯内部值对象和领域规则通常不需要机械地一比一拆出接口。
:::

## 相关文档 {#related}

- [静态分析器](../analyzers/index.md)
- [组织进阶 Godot 分层项目](../tutorials/godot-advanced-project.md)
- [按功能组织大型项目](../tutorials/large-project-organization.md)
- [抽象契约概览](../abstractions/index.md)
