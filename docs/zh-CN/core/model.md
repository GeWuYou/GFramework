---
title: "领域状态（Model）"
description: "用纯 C# 对象承载游戏与应用领域状态，通过领域方法维护不变量，并向外部暴露只读属性或脱离引擎的快照。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["GameSession", "RunSnapshot", "DodgePreferences", "IBindableProperty<T>", "IReadonlyBindableProperty<T>"]
difficulty: "beginner"
---

# 领域状态（Model） {#overview}

在 GFramework 中，**Model（领域状态）** 是一种架构职责，而不是必须继承的框架基类或标记接口。将核心状态放在普通 C# 类中，通过显式业务方法维护不变量，向外部暴露只读属性或快照，同时不依赖任何 Godot 节点、文件 I/O 或 DI 容器。

由于领域模型就是普通 C# 对象，核心玩法程序集可以在不引入引擎依赖的情况下编译，每条状态迁移都能通过 `new` 直接做单元测试。

## 区分领域状态、快照与展示状态 {#state-boundaries}

清晰区分三类数据表达，可以防止存档格式或界面控件渗透进核心玩法规则：

| 层次 | 职责 | `Samples/DodgeTheCreeps.Advanced.Core` 示例 | 可变性与依赖 |
| --- | --- | --- | --- |
| **领域模型（Domain Model）** | 持有运行期策略状态、世代计数与不变量转换 | `GameSession` | `private set`；仅通过领域方法修改；零引擎、零 I/O 依赖 |
| **可移植快照 / DTO** | 脱离运行时的可序列化数据，用于存档、检查点或网络传输 | `RunSnapshot`、`DodgePreferences` | 纯数据字段（不含引擎节点与原生向量）；由[业务规则](./rule.md)校验 |
| **展示状态（Presentation State）** | 面向界面的响应式数据（格式化文本、开关、绑定属性） | `IBindableProperty<T>` / ViewModel | 由领域状态或快照派生；在 UI / 引擎线程更新 |

## 参考示例：`GameSession` {#example}

`Samples/DodgeTheCreeps.Advanced.Core` 中的 `GameSession` 展示了一个纯粹的领域模型。它通过意图明确的领域方法（`Begin`、`MarkChanged`、`MarkSaved`、`Retire`、`MarkCheckpointDeleted`、`RequireStartAllowed`）管理 `Generation`、`ChangeVersion`、`IsRetired`、`IsCheckpointRetired` 与 `HasChanges`，全程不接触存储或场景 API：

<<< ../../../Samples/DodgeTheCreeps.Advanced.Core/Gameplay/GameSession.cs

`GameSession` 体现的关键设计原则：

- **封装变更入口**：所有状态标志均使用 `private set`，调用方无法绕过 `MarkSaved` 或 `MarkClean` 擅自篡改 `HasChanges`。
- **效果成功后再提交状态**：`MarkSaved(snapshot, observedChangeVersion)` 与 `MarkCheckpointDeleted()` 由应用服务（`RunUseCases`）在持久化**成功后**调用；通过比较 `_changeVersion != observedChangeVersion`，即使异步存档期间又发生了新变更，也不会误清除未保存标记。
- **副作用前置校验**：`RequireStartAllowed(contentReady, restore)` 在执行任何场景准备或文件读取之前就拦截“继续已结束对局”的非法请求。

## 在组合根注册模型 {#registration}

在 `ConfigureServices` 中按标准 DI 单例（或请求级 `Scoped`）注册领域模型即可：

```csharp
using DodgeTheCreeps.Advanced.Core.Gameplay;
using Microsoft.Extensions.DependencyInjection;

services.AddSingleton<GameSession>();
```

除非模型本身需要参与启停回调，否则不需要调用 `AddComponent`。

## 核心职责与契约 {#contracts}

| 职责 | 契约 | 原因 |
| --- | --- | --- |
| 状态所有权 | 保持属性为 `private set` 或 `init`，通过业务方法驱动状态变化 | 防止调用方或界面绕过业务不变量 |
| 独立草稿副本 | 需要界面编辑的配置提供显式拷贝方法（如 `DodgePreferences.Copy()`） | 玩家取消设置弹窗时不会污染当前运行中的状态 |
| 零 I/O 与引擎类型 | 不在领域模型中注入 `IRunStore`、`IServiceProvider` 或 `Godot.Node` | 保证领域逻辑完全确定，可在纯 `dotnet test` 中毫秒级运行 |
| 可选响应式观察 | 仅在视图确实需要标量实时推送时暴露 `IReadonlyBindableProperty<T>` | 当快照足以表达展示状态时，避免给纯领域类型增加额外绑定复杂度 |

## 常见陷阱 {#pitfalls}

::: warning 避免把模型退化为全是 `public set` 的贫血数据袋
一旦所有字段都允许外部直接赋值，业务校验就会散落到各个界面和服务中。请把 `Retire()`、`RequireStartAllowed(...)` 这类规则放回拥有状态的对象本身。
:::

::: warning 不要让设置界面直接修改正在运行的领域对象
对于设置页、装备配置等可取消编辑的界面，先拷贝独立草稿（如 `preferences.Copy()`），经[业务规则](./rule.md)校验并持久化成功后，再提交到活跃状态。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"应用服务（System）","description":"通过构造注入把领域模型与引擎、存储端口编排成完整用例。","href":"/core/system","badge":"领域建模"},
  {"title":"业务规则（Rule）","description":"将无状态快照校验与可替换策略抽离为纯 C# 规则。","href":"/core/rule","badge":"领域建模"},
  {"title":"可绑定属性","description":"当视图需要标量实时推送时暴露只读可绑定属性。","href":"/core/property","badge":"状态"},
  {"title":"单元测试应用逻辑","description":"不启动宿主或引擎，直接测试纯 C# 领域模型与规则。","href":"/tutorials/unit-testing","badge":"测试"}
]' />
