---
title: "抽象契约包"
description: "面向引擎无关领域层、模组 API、宿主适配器与测试替身的 netstandard2.1 接口契约包。"
packages:
  - "GeWuYou.GFramework.Core.Abstractions"
  - "GeWuYou.GFramework.Cqrs.Abstractions"
  - "GeWuYou.GFramework.Game.Abstractions"
  - "GeWuYou.GFramework.Ecs.Arch.Abstractions"
  - "GeWuYou.GFramework.Networking.Abstractions"
host: "any-dotnet-netstandard21"
key_apis:
  - "IArchitecture"
  - "IEventBus"
  - "IRequest<TResponse>"
  - "IStorage"
  - "IArchRuntime"
  - "IPeerTransport<TEnvelope>"
difficulty: "intermediate"
---

# 抽象接口 {#overview}

GFramework 将公开接口契约（`GeWuYou.GFramework.*.Abstractions`）与具体运行时实现（`GeWuYou.GFramework.*`）彻底分离。所有抽象包均面向 `netstandard2.1` 且依赖极简，使共享领域库、模组 SDK、宿主适配器与测试替身可以仅依赖接口，而无需引入游戏引擎 SDK 或具体运行时实现。

## 依赖边界 {#dependency-boundary}

```mermaid
flowchart TD
    CORE_ABS["Core.Abstractions (netstandard2.1)"]
    CQRS_ABS["Cqrs.Abstractions (netstandard2.1，零外部依赖)"]
    GAME_ABS["Game.Abstractions (netstandard2.1)"] --> CORE_ABS
    ECS_ABS["Ecs.Arch.Abstractions (netstandard2.1)"] --> CORE_ABS
    NET_ABS["Networking.Abstractions (netstandard2.1)"] --> CORE_ABS

    DOMAIN["共享领域库 / 模组 API / 协议契约"] --> CORE_ABS
    DOMAIN --> CQRS_ABS
    DOMAIN --> GAME_ABS
    HOST["宿主组合根 (Godot / 控制台 / 服务端)"] --> RUNTIME["具体运行时包 (net8.0–net10.0)"]
    RUNTIME --> CORE_ABS
    RUNTIME --> GAME_ABS
    RUNTIME --> NET_ABS
```

## 为何目标框架为 `netstandard2.1`？ {#netstandard-rationale}

- **广泛的类库兼容性**：共享契约库、模组 SDK（例如 `Samples/DodgeTheCreeps.ModApi`）以及客户端/服务端共用程序集可以目标 `netstandard2.1` 或任意现代 `.NET` 框架（`net8.0`、`net9.0`、`net10.0`）。
- **彻底隔离引擎依赖**：纯领域规则无需引用 `GodotSharp`、`Arch`、`Steamworks` 或 `YamlDotNet` 即可编译与运行。
- **易于编写单元测试**：测试代码可以直接围绕小而清晰的接口（如 `ITimeProvider`、`IStorage`、`IPeerTransport<TEnvelope>`）构造轻量假对象，无需启动完整宿主。

## 契约包地图 {#package-map}

| NuGet 包 | 依赖项 | 核心契约范围 | 参考页 |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Core.Abstractions` | `Microsoft.Extensions.DependencyInjection.Abstractions`、`Microsoft.Extensions.Logging.Abstractions` | 生命周期、架构模块、事件总线、协程、状态机、Store、资源租约、本地化、存储、时钟 | [Core 接口契约](./core-abstractions.md) |
| `GeWuYou.GFramework.Cqrs.Abstractions` | 无 | `IRequest<TResponse>`、`IRequestHandler<TRequest, TResponse>`、`INotification`、`INotificationHandler<TNotification>`、`IStreamRequest<TResponse>`、`IStreamRequestHandler<TRequest, TResponse>`、`IPipelineBehavior<TRequest, TResponse>`、`ICqrsRuntime` | [CQRS 请求、通知与流](../core/cqrs.md) |
| `GeWuYou.GFramework.Game.Abstractions` | `Core.Abstractions` | 配置表、内容包、版本化存档、输入绑定、模组（`IGameMod`）、场景与 UI 路由、设置、快照存储 | [Game 接口契约](./game-abstractions.md) |
| `GeWuYou.GFramework.Ecs.Arch.Abstractions` | `Core.Abstractions` | `IArchRuntime`、`IArchSystemAdapter<T>`、`ArchOptions`、`ArchUpdatePhase`、运行统计快照 | [Arch ECS 接口契约](./ecs-arch-abstractions.md) |
| `GeWuYou.GFramework.Networking.Abstractions` | `Core.Abstractions` | `IPeerTransport<TEnvelope>`、`IPacketCodec<TEnvelope>`、`IHostSeatAuthority`、断线原因、席位名册与赛后屏障 | [网络接口契约](./networking-abstractions.md) |

## 何时直接引用 `.Abstractions`？ {#when-to-use}

| 场景 | 推荐引用方式 |
| --- | --- |
| 应用宿主 / Godot 工程 / 组合根 | 直接引用具体运行时包（`GeWuYou.GFramework.Core`、`Game`、`Cqrs`、`Godot`、`Networking` 等），它们会自动传递对应的 `.Abstractions`。 |
| 共享领域或纯玩法规则库 | 仅引用 `Core.Abstractions`、`Cqrs.Abstractions` 与 `Game.Abstractions`（按需搭配独立 `Gameplay.*` 包）。 |
| 对外发布的模组 SDK / 插件契约程序集 | 引用 `Game.Abstractions`（`IGameMod`、`IGameModContext`、`IGameModExtension`）与 `Core.Abstractions`。 |
| 自定义引擎适配器或传输层插件 | 仅引用对应的 `.Abstractions` 包（例如自定义中继传输层只需引用 `Networking.Abstractions`）。 |

::: tip 用静态分析器守住契约边界
将只引用 `.Abstractions` 的领域项目与[静态分析器](../analyzers/index.md)（`GF_Arch_001` 与 `GF_Arch_002`）搭配使用，可在编译期阻止引擎命名空间或 DI 容器接口渗入共享库。
:::

## 延伸阅读 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Core 接口契约","description":"查阅生命周期、事件总线、协程、Store、资源租约与本地化接口。","href":"/zh-CN/abstractions/core-abstractions","badge":"Core"},
  {"title":"Game 接口契约","description":"查阅存储、存档、UI/场景路由、输入、设置与模组契约。","href":"/zh-CN/abstractions/game-abstractions","badge":"Game"},
  {"title":"Arch ECS 接口契约","description":"查阅 ECS 运行时、更新阶段与系统适配器接口。","href":"/zh-CN/abstractions/ecs-arch-abstractions","badge":"ECS"},
  {"title":"网络接口契约","description":"查阅传输层、零反射编解码器与主机席位权威契约。","href":"/zh-CN/abstractions/networking-abstractions","badge":"网络"}
]' />
