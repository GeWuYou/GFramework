---
title: "v4.0.0 迁移指南"
description: "GFramework v4.0.0 的破坏性清理清单、Before/After 代码迁移示例、快速升级检查表，以及 NativeAOT、新包、Roslyn CodeFix、Gameplay、Core、CQRS、Arch ECS、Godot 4 与 Steam 能力总览。"
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Game"
  - "GeWuYou.GFramework.Ecs.Arch"
  - "GeWuYou.GFramework.Gameplay.Common"
  - "GeWuYou.GFramework.Gameplay.Stats"
  - "GeWuYou.GFramework.Gameplay.Timing"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Godot.All"
  - "GeWuYou.GFramework.Networking.Steam"
  - "GeWuYou.GFramework.Testing"
  - "GeWuYou.GFramework.Analyzers"
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis:
  - "ScopedStorage.Create"
  - "BackupScopedStorage"
  - "ExclusiveBackupScopedStorage"
  - "ISettingsSystem.ResetAsync"
  - "GameplayTag"
  - "StatContainer"
  - "InputBuffer"
  - "CoyoteTime"
  - "ArchCommandBuffer"
  - "GodotThreadedResourceLoader"
  - "SteamCloudStorage"
difficulty: "intermediate"
---

# GFramework v4.0.0 迁移指南 {#overview}

GFramework `v4.0.0` 是一个聚焦**运行时瘦身、契约精确化、NativeAOT 友好与生产级玩法/引擎能力补齐**的主版本。本版本彻底移除了 5 处历史遗留的传递依赖与违背职责边界的 API（不保留 `[Obsolete]` 过渡壳），同时带来了 NativeAOT/裁剪支持、一站式 Godot 聚合包、独立测试包、5 项内置 Roslyn CodeFix 与全栈核心能力升级。

> 如果你是从 `v2.x` 跨版本升级，请先查阅 [v3.0.0 迁移指南](./migration-v3.md)，再按本页完成 `v4.0.0` 迁移。

## 快速升级清单 {#upgrade-checklist}

将包版本更新到 `4.0.0` 后，按以下顺序逐项检查即可在数分钟内完成平滑迁移：

- [ ] **控制台日志显式化**：使用控制台日志（`AddConsole()` / `AddSimpleConsole()`）的独立应用，在应用 `.csproj` 中显式添加 `Microsoft.Extensions.Logging.Console`，并在 `Architecture.ConfigureServices` 中注册控制台提供程序。
- [ ] **Arch ECS 示例类型替换**：将引用的 `GFramework.Ecs.Arch.Components.Position`、`Velocity` 与 `GFramework.Ecs.Arch.Systems.MovementSystem` 替换为项目自定义的组件结构体与系统。
- [ ] **移除 `EasyEvents` 全局静态访问**：将 `EasyEvents.Get<T>()` / `Register<T>()` / `GetOrAdd<T>()` 迁移至 DI 注入的 `IEventBus`（推荐）或显式实例化的 `EasyEvents`。
- [ ] **检查自定义 `ISettingsSystem` 实现**：若项目自行实现了 `ISettingsSystem`，将 `ResetAsync<T>` 的泛型约束更新为 `where T : class, ISettingsData, new()`；调用方现可直接对纯数据类调用 `ResetAsync<TData>()`。
- [ ] **检查 `ScopedStorage` 快照/备份用法**：需要保留 `IStorageBackup` 或 `IExclusiveSnapshotStorage` 能力时，改用 `ScopedStorage.Create(inner, prefix)` 工厂方法，或显式构造 `BackupScopedStorage` / `ExclusiveBackupScopedStorage`。
- [ ] **按需采用 v4.0 新能力**：可选接入 `GeWuYou.GFramework.Godot.All`、`GeWuYou.GFramework.Testing` 与 `<GFrameworkAnalyzerPreset>`（`GodotStrict` / `CoreAot`）。

## 破坏性变更 {#breaking-changes}

### 1. `GFramework.Core` 不再传递依赖 `Microsoft.Extensions.Logging.Console` {#logging-console}

- **变更原因**：Godot 宿主（使用 `GodotLoggerProvider`）、移动端及 NativeAOT 应用并不需要控制台日志提供程序；过去由 `GFramework.Core` 传递拉取该包并在 `Architecture` 中默认调用 `builder.AddConsole()`，既增大了发布体积，也在非控制台宿主中引入了不必要的后台控制台线程。
- **具体变化**：
  - `GeWuYou.GFramework.Core` 移除对 `Microsoft.Extensions.Logging.Console` 的 `PackageReference`。
  - `Architecture` 默认日志初始化从 `descriptions.AddLogging(builder => builder.AddConsole())` 收敛为仅调用 `descriptions.AddLogging()`。

**迁移前（v3.x）**：

```xml
<!-- MyConsoleApp.csproj：依赖 Core 隐式传递 Microsoft.Extensions.Logging.Console -->
<ItemGroup>
  <PackageReference Include="GeWuYou.GFramework.Core" Version="3.9.0" />
</ItemGroup>
```

```csharp
// Architecture 自动附带控制台日志输出
internal sealed class AppArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<OrderProcessor>();
    }
}
```

**迁移后（v4.0.0）**：

```xml
<!-- MyConsoleApp.csproj：仅控制台应用按需显式声明控制台日志包 -->
<ItemGroup>
  <PackageReference Include="GeWuYou.GFramework.Core" Version="4.0.0" />
  <PackageReference Include="Microsoft.Extensions.Logging.Console" Version="10.0.0" />
</ItemGroup>
```

```csharp
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// 控制台宿主显式注册控制台提供程序；Godot 宿主则继续注册 GodotLoggerProvider
internal sealed class AppArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(builder => builder.AddSimpleConsole());
        services.AddSingleton<OrderProcessor>();
    }
}
```

延伸阅读：[应用日志](../core/logging.md) · [1. 准备示例环境](../tutorials/basic/01-environment.md)

---

### 2. `GFramework.Ecs.Arch` 移除示例组件与示例系统 {#ecs-demo-types}

- **变更原因**：`Position`、`Velocity` 和 `MovementSystem` 属于 2D 教学演示代码，不同游戏的坐标系（2D/3D、定点数、`Vector2`/`Vector3`）与移动规则差异巨大，将其留在核心运行库中容易与业务类型命名冲突。
- **已移除类型**：
  - `GFramework.Ecs.Arch.Components.Position`
  - `GFramework.Ecs.Arch.Components.Velocity`
  - `GFramework.Ecs.Arch.Systems.MovementSystem`

**迁移前（v3.x）**：

```csharp
using Arch.Core;
using GFramework.Ecs.Arch;
using GFramework.Ecs.Arch.Components;
using GFramework.Ecs.Arch.Systems;

using var world = World.Create();
using var movement = new MovementSystem(world);
var runtime = new ArchRuntime(world, [movement]);
runtime.Initialize();
world.Create(new Position(0f, 0f), new Velocity(10f, 5f));
```

**迁移后（v4.0.0）**：

```csharp
using System.Runtime.InteropServices;
using Arch.Core;
using Arch.System;
using GFramework.Ecs.Arch;

[StructLayout(LayoutKind.Auto)]
internal struct Position(float x, float y)
{
    public float X { get; set; } = x;
    public float Y { get; set; } = y;
}

[StructLayout(LayoutKind.Auto)]
internal struct Velocity(float x, float y)
{
    public float X { get; set; } = x;
    public float Y { get; set; } = y;
}

internal sealed class MovementSystem(World world)
    : BaseSystem<World, float>(world), IEcsPhaseSystem
{
    private readonly QueryDescription _query =
        new QueryDescription().WithAll<Position, Velocity>();

    public EcsUpdatePhase Phase => EcsUpdatePhase.Simulation;

    public override void Update(in float deltaTime)
    {
        var dt = deltaTime;
        World.Query(in _query, (ref Position pos, ref Velocity vel) =>
        {
            pos.X += vel.X * dt;
            pos.Y += vel.Y * dt;
        });
    }
}
```

延伸阅读：[运行 Arch ECS 系统](../ecs/arch.md)

---

### 3. `EasyEvents` 移除静态全局单例 `MGlobalEvents` {#easy-events-global}

- **变更原因**：隐式进程级静态单例会在并行单元测试、多世界/多 `Architecture` 实例以及热重载场景下造成状态污染与订阅泄漏。
- **已移除成员**（`GFramework.Core.Events.EasyEvents`）：
  - `MGlobalEvents` 私有静态单例
  - `EasyEvents.Get<T>()`、`EasyEvents.Register<T>()`、`EasyEvents.GetOrAdd<T>()` 静态便捷方法
- **保留成员**：实例方法 `AddEvent<T>()`、`GetEvent<T>()` 与 `GetOrAddEvent<T>()` 保持可用，推荐优先通过 DI 注入 `IEventBus`。

**迁移前（v3.x）**：

```csharp
using GFramework.Core.Events;

// 依赖隐式全局静态单例（测试间会相互污染）
EasyEvents.Register<ScoreEvent>();
var scoreEvent = EasyEvents.GetOrAdd<ScoreEvent>();
scoreEvent.Register(() => OnScoreChanged());
scoreEvent.Trigger();
```

**迁移后（v4.0.0 — 推荐方案：DI 注入 `IEventBus`）**：

```csharp
using System;
using GFramework.Core.Abstractions.Events;

internal sealed class ScoreHud : IDisposable
{
    private readonly IDisposable _scoreSub;

    public ScoreHud(IEventBus eventBus)
    {
        _scoreSub = eventBus.Subscribe<ScoreChanged>(OnScoreChanged);
    }

    public void Dispose() => _scoreSub.Dispose();

    private void OnScoreChanged(ScoreChanged e) { /* 更新 UI */ }
}
```

**迁移后（v4.0.0 — 保留 `EasyEvents` 时的实例作用域方案）**：

```csharp
using GFramework.Core.Events;

// 在组合根中按实例生命周期注册或持有，避免进程级全局状态
var events = new EasyEvents();
var scoreEvent = events.GetOrAddEvent<ScoreEvent>();
using var subscription = scoreEvent.Register(() => OnScoreChanged());
scoreEvent.Trigger();
```

延伸阅读：[同步事件总线](../core/events.md)

---

### 4. `ISettingsSystem.ResetAsync<T>` 约束简化为 `ISettingsData` {#settings-reset}

- **变更原因**：在「数据（`ISettingsData`）与应用器（`ISettingsApplicator`）分离」的推荐建模中，纯设置数据类（如 `AudioSettings`、`GraphicsSettings`）并不实现 `IResetApplyAbleSettings`，导致过去无法直接调用 `settingsSystem.ResetAsync<AudioSettings>()`。
- **具体变化**（`GFramework.Game.Abstractions.Setting.ISettingsSystem` 与 `GFramework.Game.Setting.SettingsSystem`）：
  - 泛型约束由 `where T : class, ISettingsData, IResetApplyAbleSettings, new()` 简化为 **`where T : class, ISettingsData, new()`**。
  - 运行时先通过 `_model.Reset<T>()` 恢复默认数据，随后自动遍历 `_model.AllApplicators()` 中所有 `applicator.DataType == typeof(T)` 的已注册应用器并调用 `TryApplyAsync`（多应用器失败时汇总为 `AggregateException`）。
- **受影响方**：所有实现了自定义 `ISettingsSystem` 包装器或测试替身的代码必须同步更新方法约束；现有调用方与合并型设置类无需更改且可立即受益。

**迁移前（v3.x）**：

```csharp
// v3.x：纯数据类 AudioSettings 无法满足 IResetApplyAbleSettings 约束，
// 只能被迫调用 ResetAllAsync() 或把数据与应用逻辑耦合在同一个类中。
await settingsSystem.ResetAllAsync(cancellationToken);

// 自定义实现也必须声明旧约束
public Task ResetAsync<T>(CancellationToken cancellationToken = default)
    where T : class, ISettingsData, IResetApplyAbleSettings, new() => ...;
```

**迁移后（v4.0.0）**：

```csharp
// v4.0.0：可直接按数据类型精细重置，已注册的 GodotAudioSettings 等应用器会自动重新应用
await settingsSystem.ResetAsync<AudioSettings>(cancellationToken);

// 自定义实现同步更新为简洁的数据约束
public Task ResetAsync<T>(CancellationToken cancellationToken = default)
    where T : class, ISettingsData, new() => ...;
```

延伸阅读：[玩家设置管理](../game/setting.md)

---

### 5. `ScopedStorage` 按能力拆分为严格 LSP 层次 {#scoped-storage-lsp}

- **变更原因**：旧版 `ScopedStorage` 无条件实现 `IStorageBackup` 与 `IExclusiveSnapshotStorage`，即使底层存储根本不支持快照或排他创建；在运行期调用快照方法才会抛出 `NotSupportedException`，违背了里氏替换原则（LSP），也迫使上层仓储依赖内部探测属性。
- **具体变化**（`GFramework.Game.Storage`）：
  - `ScopedStorage` 变为可继承（非 `sealed`），**仅实现 `IScopedStorage`（即 `IStorage`）**，不再宣称支持 `IStorageBackup` 或 `IExclusiveSnapshotStorage`，并暴露 `protected IStorage Inner`、`protected string Key(string key)` 与 `public virtual IStorage Scope(string scope)`。
  - 新增 **`BackupScopedStorage : ScopedStorage, IStorageBackup`**（构造期强校验底层支持 `IStorageBackup`，`Scope(...)` 自动保留备份能力）。
  - 新增 **`ExclusiveBackupScopedStorage : BackupScopedStorage, IExclusiveSnapshotStorage`**（构造期强校验同时支持备份与排他快照创建，`Scope(...)` 自动保留完整能力）。
  - 新增工厂方法 **`ScopedStorage.Create(IStorage inner, string prefix)`**：根据 `inner` 实际实现的接口自动返回精确匹配能力集的包装类型，使 `storage is IStorageBackup` 与 `storage is IExclusiveSnapshotStorage` 始终真实可靠。

**迁移前（v3.x）**：

```csharp
using GFramework.Game.Storage;

// 即使 inner 不支持快照，ScopedStorage 也声称实现了 IStorageBackup，
// 直到调用 ReadSnapshotAsync 时才在运行期抛出 NotSupportedException。
var scoped = new ScopedStorage(innerStorage, "saves/slot_1");
IStorageBackup backup = scoped; // v4.0.0 中编译报错
```

**迁移后（v4.0.0）**：

```csharp
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Storage;

// 方式 A（推荐）：由工厂自动保留底层存储实际支持的快照/排他能力
ScopedStorage scoped = ScopedStorage.Create(innerStorage, "saves/slot_1");
if (scoped is IStorageBackup backup)
{
    var snapshot = await backup.ReadSnapshotAsync("save.json", cancellationToken);
}

// 方式 B：已知底层存储具备备份或排他能力时显式构造（不满足时在构造期快速失败）
var backupScoped = new BackupScopedStorage(fileStorage, "saves/slot_1");
var exclusiveScoped = new ExclusiveBackupScopedStorage(fileStorage, "saves/slot_1");
```

延伸阅读：[文件存储与快照](../game/storage.md)

---

## v4.0.0 新增能力总览与采用指南 {#new-capabilities}

### NativeAOT 与裁剪支持 {#native-aot}

以下核心运行时包现已全面标注 `IsAotCompatible=true` 与 `IsTrimmable=true`，在 `dotnet publish /p:PublishAot=true` 下保持零 `IL2xxx`/`IL3xxx` 警告：

- `GeWuYou.GFramework.Core`（含 `WeakEvent<T>`、`LocalizationManager`、HFSM `StateMachine` 零反射载荷派发与泛型 `ObjectPool<T>`）
- `GeWuYou.GFramework.Cqrs`（配合源码生成的 `CqrsRegistration` 强类型无反射派发与 `ObservabilityBehavior`）
- `GeWuYou.GFramework.Game`（`System.Text.Json` 路径、设置与存储系统）
- `GeWuYou.GFramework.Ecs.Arch`（多阶段调度、`ArchCommandBuffer` 与 `ArchWorldRegistry` 均零反射）

配合静态分析器中的 `CoreAot` 预设（见下文），可在编译期拦截业务层引入的反射、动态类型与非确定性 API。

### 新增 NuGet 包：`Godot.All` 与 `Testing` {#new-packages}

| NuGet 包 | 定位与适用场景 | 核心内容 |
| --- | --- | --- |
| **`GeWuYou.GFramework.Godot.All`** | 面向最终 Godot 4.8 `.NET`（`net10.0`）游戏工程的一站式元包 | 单条引用聚合 `Godot`、`Godot.Vfx`、`Godot.Yaml`、`Godot.Networking`、`Godot.SourceGenerators` 与 `Analyzers`；纯领域类库仍建议按需引用细粒度包 |
| **`GeWuYou.GFramework.Testing`** | 零测试框架依赖、兼容 NativeAOT 的跨框架测试替身包（`net8.0`/`9.0`/`10.0`） | `TestArchitectureHarness`、`ManualTimeSource`（继承 BCL `TimeProvider` 含确定性 `CreateTimer`）、`InMemoryStorage`（`FailNext`/`FaultInjector` 故障注入）、`EventRecorder<TEvent>`、`InMemorySettingsRepository` |

```bash
# Godot 4.8 游戏工程一站式安装
dotnet add package GeWuYou.GFramework.Godot.All

# 单元测试工程安装测试替身包
dotnet add package GeWuYou.GFramework.Testing
```

延伸阅读：[安装与选包](../getting-started/installation.md)

### Roslyn CodeFix 与一键分析器预设 {#roslyn-dx}

`GeWuYou.GFramework.Analyzers` 新增 **5 项零运行时依赖的内置 `CodeFixProvider`** 与 **2 套 `.globalconfig` 预设**：

- **内置自动修复**：
  - `GF_Godot_001`：将 `Control.SetAnchorsPreset(...)` 重写为 `SetAnchorsAndOffsetsPreset(...)`（自动剔除不兼容的 `keepOffsets` 布尔参数）。
  - `GF_Godot_002`：将硬编码输入动作字符串替换为生成的 `InputActions.<Constant>`（自动处理命名空间与符号遮蔽）。
  - `GF_Life_002`：为被丢弃的订阅/暂停句柄提供显式丢弃（`_ = ...;`）或唯一局部变量捕获（`var handle = ...;`）。
  - `GF_Life_003`：在 Godot 节点或同步上下文宿主中移除 `.ConfigureAwait(false)` 或调整 `ConfigureAwaitOptions`。
  - `GF_Common_Class_001`：跨单文件与多文件自动补齐源码生成器目标类型缺失的 `partial` 修饰符。
- **一键启用预设**（`global_level = -10`，项目 `.editorconfig` 始终优先覆盖）：

```xml
<PropertyGroup>
  <!-- 可选值：GodotStrict、CoreAot，或分号组合 GodotStrict;CoreAot -->
  <GFrameworkAnalyzerPreset>GodotStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

延伸阅读：[静态分析器](../analyzers/index.md)

### 独立玩法规则包与 Core / CQRS / Arch ECS 升级 {#core-gameplay-ecs}

- **独立玩法规则包**（[独立玩法规则包总览](../game/gameplay-packages.md) · [游戏属性求值](../game/gameplay-stats.md)）：
  - **`GFramework.Gameplay.Common`**：新增层级化零分配校验的 `GameplayTag`（如 `Status.Debuff.Burn`，支持 `Matches`/`IsParentOf`/`IsAncestorOf`/`IsDescendantOf`）、引用计数标签容器 `GameplayTagSet` 与可组合查询 `GameplayTagQuery` / `GameplayTagQueryBuilder`（`RequireAll`/`RequireAny`/`BlockAny`/`And`/`Or`/`Not`）。
  - **`GFramework.Gameplay.Stats`**：新增带脏标记缓存与来源句柄管理的状态化属性容器 `StatContainer`（配套 `StatModifierHandle`、`StatModifierEntry`、`StatContainerSnapshot`），底层委托 `StatEvaluator` 并支持 `ClearSource`、`EvaluateWithTrace` 与 `CaptureSnapshot`。
  - **`GFramework.Gameplay.Timing`**（命名空间 `GFramework.Core.Time`）：新增动作手感基础件 `InputBuffer<TAction>` / `InputBuffer`（`Buffer`/`TryConsume`/`HasBuffered`/`Advance`）与土狼时间窗口 `CoyoteTime`（`MarkGrounded`/`LeaveGround`/`Advance`/`CanTrigger`/`TryConsume`）。
- **Core 本地化、状态机与对象池**：
  - **本地化**（[游戏文本本地化](../core/localization.md)）：新增 `ILocalizationTableSource`（内置 `FileLocalizationTableSource`、`InMemoryLocalizationTableSource`、`JsonLocalizationTableSource`）、`Bcp47LocaleFallbackChain`（如 `zh-Hans-CN` → `zh-Hans` → `zh` → 默认语言）、`IPluralRuleResolver` / `CldrPluralRuleResolver` 与 `LocalizationPluralCategory`（`Zero`/`One`/`Two`/`Few`/`Many`/`Other`），并在 `Initialize`/`SetLocale`/`Reload` 中采用无锁不可变快照原子替换。
  - **异步状态机 HFSM**（[异步状态机](../core/state-machine.md)）：新增层级父子状态 `IHierarchicalState`（按最近公共祖先 LCA 顺序退出/进入，`ActiveStateHierarchy`、`IsInState<TState>()`）、零反射类型化载荷状态 `IPayloadState<in TPayload>` / `IAsyncPayloadState<in TPayload>` 与 `ChangeToAsync<TState, TPayload>(payload)`、可重入安全队列 `QueueTransition` / `ProcessQueuedTransitionsAsync`（带最大排空深度循环保护）、显式自转换开关 `allowSelfTransition: true`，以及可取消的 `StopAsync(CancellationToken)`。
  - **泛型对象池**（[对象池](../core/pool.md)）：新增通用泛型 `ObjectPool<T>`（支持容量上限、`onGet`/`onRelease`/`onDestroy` 回调、线程安全与无锁单线程双模式）以及零堆分配值类型借用作用域 `PooledObject<T>`。
- **CQRS 管道与可观测性**（[CQRS 请求、通知与流](../core/cqrs.md)）：
  - `PerformanceBehavior<TRequest, TResponse>` 支持注入 `PerformanceBehaviorOptions`（可配置阈值、`Enabled` 开关与 `OnSlowRequest` 回调 `PerformanceBehaviorSlowRequestContext`），新增 `AddCqrsPerformanceBehavior(...)`。
  - 零额外 NuGet 依赖的可观测性体系：`ICqrsObserver`、`CqrsExecutionContext`、`CqrsDiagnostics`（内置 BCL `ActivitySource` 与 `Meter`）以及无监听者零分配快路径的 `ObservabilityBehavior<TRequest, TResponse>`，配套 `AddCqrsObservability()` / `AddCqrsObserver(...)`。
  - 新增 `SequentialContinueOnExceptionNotificationPublisher`（`UseSequentialContinueOnExceptionNotificationPublisher()`）：严格顺序执行所有处理器，不因单个处理器抛异常而中断后续处理器，统一汇总为 `AggregateException`。
- **Arch ECS 生产级调度**（[运行 Arch ECS 系统](../ecs/arch.md)）：
  - 多阶段调度：`EcsUpdatePhase`（`Input` → `PreSimulation` → `Simulation` → `PostSimulation` → `Presentation`）、`IEcsPhaseSystem` 与 `PhasedArchSystemAdapter<T>`，按 `(Phase, Priority, RegistrationOrder)` 排序执行。
  - 延迟结构变更：`ArchCommandBuffer` 与 `DeferredEntity`，支持迭代查询期间安全录制创建/销毁/增删组件并在每个阶段边界自动回放（`FlushCommandBuffer()`）。
  - 暂停门控：`ArchRuntime` 新增 `IsPaused`、`Pause()`、`Resume()`、`SetPaused(bool)` 以及阶段级 `SetPhaseRunWhilePaused(phase, bool)` 与系统级 `RunWhilePaused`。
  - 多世界管理与可取消生命周期：新增 `IArchWorldRegistry` / `ArchWorldRegistry`（`AddArchWorldRegistry`）以及支持 `CancellationToken` 的 `ContextRuntimeLifetime`。

### Godot 4.8 与 Steam 平台能力升级 {#godot-steam}

- **Godot 4.8 集成**：
  - **多线程异步资源与附加场景加载**（[加载 Godot 资源](../godot/resource.md)）：新增 `GodotThreadedResourceLoader`（`LoadAsync<TResource>`、`LoadSceneAdditiveAsync`、`LoadAdditiveAsync<TScene, TNode>`、`GodotThreadedLoadProgress` 与可测后端 `IGodotThreadedResourceLoaderBackend`）。
  - **UI 输入桥接、焦点恢复与设备字形**（[挂载 Godot UI](../godot/ui.md) · [适配 Godot InputMap](../godot/input.md)）：扩展 `GodotUiInputBridge` 并新增可单元测试的 `GodotUiInputBridgeController`、`GodotControllerFamily`（`KeyboardMouse`/`Xbox`/`PlayStation`/`Nintendo`/`SteamDeck`/`GenericGamepad`）、`GodotControllerFamilyDetector`、`GodotInputGlyphResolver`、`GodotStickDeadzoneShaper`，并提供解耦的输入缓冲/土狼时间桥接钩子。
  - **安全区自适应容器**（[挂载 Godot UI](../godot/ui.md)）：新增 `GodotSafeAreaContainer`（基于 `MarginContainer` 应用 `DisplayServer.GetDisplaySafeArea()`）与纯逻辑计算器 `GodotSafeAreaCalculator` / `SafeAreaInsets`。
  - **UI 控件自动本地化绑定**（[应用 Godot 设置与本地化](../godot/setting.md)）：新增 `GodotLocalizedControlBinder`（`BindLabel`/`BindButton`/`BindRichTextLabel`/`BindControl`/`BindMessage`/`BindCustom`/`RefreshAll`），语言切换时自动刷新已绑定控件。
  - **UI 焦点音效**（[Godot 音频服务与程序化音效](../godot/audio.md)）：`GodotUiAudioBinder` 与 `GodotUiAudioOptions` 新增 `FocusEntered` 音效绑定（`FocusCueId`、`FocusMinIntervalMsec`、`EnableFocusAudio`）。
- **Steam 平台集成**（[联机网络与传输适配](../networking/index.md)）：
  - **Steam Cloud 云存档存储**：新增 `ISteamRemoteStorage`（`SteamworksRemoteStorage`、`InMemorySteamRemoteStorage`、`NullSteamRemoteStorage`）、`SteamCloudQuota`、`SteamCloudFileInfo` 与实现 `IStorage` 的 `SteamCloudStorage`。
  - **私有大厅与实时成员/聊天事件**：新增 `SteamLobbyVisibility.Private`，并在 `ISteamPlatform`（全量覆盖 `SteamworksPlatform`、`LoopbackSteamPlatform`、`NullSteamPlatform`）新增 `LobbyMemberStateChanged`、`LobbyChatMessageReceived` 与 `SendLobbyChatMessageAsync`。
  - **只读侧统计与成就能力**：`ISteamPlatform` 新增 `TryGetStat(string, out int/float)`、`GetAchievement`、`ClearAchievement` 与 `IndicateAchievementProgress`（配套回环测试类型 `SteamAchievementProgress`）。
  - **SDR（Steam Datagram Relay）就绪检测**：新增 `EnsureRelayNetworkAccess()`、`GetRelayNetworkStatus()`、`SteamRelayNetworkStatus`、`SteamRelayNetworkAvailability` 与 `SteamRelayNetworkHelper.WaitForRelayNetworkReadyAsync`。
  - **非破坏式 `steam_display` 富状态管理**：新增 `SteamRichPresenceHelper` 及 `SetRichPresenceKey`、`SetRichPresenceDisplay`、`ClearRichPresenceKeys`；退出大厅时仅清理 `"connect"` 键，不再误删其他自定义 Rich Presence 状态。
