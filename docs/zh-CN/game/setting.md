---
title: "玩家设置管理"
description: "分离设置数据与引擎应用器，使用合并落盘、脱离快照克隆与 v4.0 泛型重置，优雅管理音频、画面、语言与无障碍偏好。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["SettingsModel<TRepository>", "SettingsSystem", "ISettingsSystem", "IResetApplyAbleSettings", "ISettingsData", "SettingsDraftController<TDraft>", "DefaultSettingsLocationProvider", "UnifiedSettingsDataRepository", "DataRepositoryOptions", "AudioSettings", "GraphicsSettings", "LocalizationSettings", "InputBindingsSettings", "AccessibilitySettings"]
difficulty: "beginner"
---

# 玩家设置管理 {#overview}

做设置界面时，最容易把代码写得一团糟的地方有三个：第一，玩家拖着音量滑块一秒触发六十次值变化，结果你一秒写了六十次磁盘，主线程跟着一起卡顿；第二，测试设置逻辑必须拉起整个 Godot 引擎，因为数据类里直接调了 `AudioServer` 和 `DisplayServer`；第三，玩家点“恢复默认”后，数值重置了但引擎没立刻刷新，或者反过来在设置弹窗里预览了一半点“取消”，原来的分辨率和音量回不去了。

GFramework 的设置系统用一条清晰的分界线解决这些问题：**设置数据（`ISettingsData`）只存纯 C# 偏好值，应用器（`IResetApplyAbleSettings`）只负责把数据同步到引擎**。数据可以在无引擎的纯单元测试里随便折腾，而真正碰音频总线、窗口模式、语言和键位的副作用，全部通过宿主线程调度器（`IGameDispatcher`）安全落地。

## 何时使用与何时不要用 {#when-to-use}

- **什么时候适合用**：只要你的游戏有音频、画质、语言、改键或无障碍选项，并且希望它们自动持久化、支持“恢复默认”、支持高频滑块拖动而不爆 I/O，就应该直接上 `SettingsModel<TRepository>` + `SettingsSystem`。
- **什么时候不要用**：
  - **玩家游戏进度 / 槽位存档**不要塞进设置系统——设置默认没有多槽位备份和两阶段玩家确认弹窗，进度请用[数据与版本化存档](./data.md)。
  - **纯开发者调试开关**（如“显示碰撞箱”“无限生命”）通常不需要写入玩家长期配置，放在开发控制台或内存状态里即可。

## 数据与应用器分离架构 {#separation}

```mermaid
flowchart LR
    UI["设置界面 / 音量滑块"] -->|改写字段| Data["ISettingsData（纯 C# 数据）"]
    UI -->|RequestSaveAsync| System["SettingsSystem"]
    UI -->|ResetAsync&lt;T&gt; / ApplyAllAsync| System
    System -->|宿主线程捕获脱离快照| Model["SettingsModel&lt;TRepository&gt;"]
    Model -->|后台合并落盘| Repo["UnifiedSettingsDataRepository"]
    System -->|经 IGameDispatcher 派发| App["IResetApplyAbleSettings（引擎应用器）"]
    App -->|写入音频/显示/语言| Engine["宿主引擎（如 Godot）"]
```

这种分离带来两个直接好处：

1. **同一份数据可以挂多个独立应用器，也可以零引擎单测**：`SettingsModel<TRepository>.GetData<T>()` 返回模型持有的唯一数据实例。把这同一个实例交给你的 `IResetApplyAbleSettings` 应用器后，加载、迁移、重置和保存始终围绕同一份源数据运转。
2. **v4.0 按数据类型精准重置（`ResetAsync<T>`）**：从 v4.0 开始，`ISettingsSystem.ResetAsync<T>` 的约束简化为 `where T : class, ISettingsData, new()`。调用 `await settingsSystem.ResetAsync<AudioSettings>()` 时，系统会先调用 `ISettingsModel.Reset<AudioSettings>()` 重置数据，再自动遍历所有 `DataType == typeof(AudioSettings)` 的已注册应用器重新应用。无论你采用“数据与应用器分离”还是“二合一实现”，一套调用全兼容。

### 内置设置数据类型 {#built-in-data}

`GFramework.Game.Abstractions.Setting.Data` 已为你准备好五种最常见的 `ISettingsData` 模型；`DefaultSettingsLocationProvider` 会自动去掉尾部的 `Settings` 后缀并转为 `snake_case` 分区键（也可以用 `.Register<T>("custom_key")` 覆盖）：

| 类型 | 默认分区键 | 覆盖内容 |
| --- | --- | --- |
| `AudioSettings` | `audio` | 主音量、音乐、音效、UI 音量与静音状态 |
| `GraphicsSettings` | `graphics` | 分辨率、窗口/全屏模式、垂直同步与画质选项 |
| `LocalizationSettings` | `localization` | 当前语言 / 区域文化代码 |
| `InputBindingsSettings` | `input_bindings` | 配合[输入绑定与 UI 动作](./input.md)保存玩家改键的差量覆盖 |
| `AccessibilitySettings` | `accessibility` | `ReducedMotion`、`ReducedFlash`、`ScreenShakeScale`、`UiScale`、`HighContrast`、`TextScaleIndex`、`ShowDamageNumbers`、`EnableTypewriterText` |

## 完整装配、合并写盘与重置示例 {#setup-and-coalesced-save}

下面的示例展示了在纯 .NET 环境下如何把仓库、模型、应用器与 `SettingsSystem` 串起来，并用 `RequestSaveAsync()` + `FlushAsync()` 应对高频滑块修改（在 Godot 项目中，请直接使用[应用 Godot 设置与本地化](../godot/setting.md)中的现成应用器与 Godot 主线程调度器）：

```csharp
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Runtime;
using GFramework.Game.Serializer;
using GFramework.Game.Setting;
using GFramework.Game.Storage;

var serializer = new JsonSerializer(MySettingsJsonContext.Default);
using var storage = new FileStorage("GameData", serializer, ".json");
using var repository = new UnifiedSettingsDataRepository(
    storage,
    serializer,
    options: new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true },
    fileName: "settings");

var locations = new DefaultSettingsLocationProvider();
var dispatcher = new InlineGameDispatcher(); // Godot 宿主中请注入宿主主线程 IGameDispatcher

var model = new SettingsModel<UnifiedSettingsDataRepository>(
    locations,
    repository,
    dispatcher: dispatcher);

// 通过 GetData<T>() 拿到模型持有的唯一数据实例，再交给应用器
var audio = model.GetData<AudioSettings>();
model.RegisterApplicator(new ConsoleAudioApplicator(audio));

var settingsSystem = new SettingsSystem(model, dispatcher: dispatcher);

// 启动时：先加载磁盘数据（含迁移），再统一应用到引擎
await model.InitializeAsync().ConfigureAwait(false);
await settingsSystem.ApplyAllAsync().ConfigureAwait(false);

// 玩家连续拖动滑块时，用 RequestSaveAsync 合并写盘，避免每秒数十次 I/O
audio.MasterVolume = 0.75f;
await settingsSystem.RequestSaveAsync().ConfigureAwait(false);

// 玩家点击“恢复音频默认设置”：重置 AudioSettings 并自动重新应用关联应用器
await settingsSystem.ResetAsync<AudioSettings>().ConfigureAwait(false);
await settingsSystem.RequestSaveAsync().ConfigureAwait(false);

// 游戏退出前：务必冲刷所有挂起的合并写入，确保最后一次调整落盘
await settingsSystem.FlushAsync().ConfigureAwait(false);

public sealed class ConsoleAudioApplicator(AudioSettings data) : IResetApplyAbleSettings
{
    public ISettingsData Data => data;
    public Type DataType => typeof(AudioSettings);

    public void Reset() => data.Reset();

    public Task ApplyAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // 在引擎项目中，这里负责把 data.MasterVolume 等写入音频总线
        return Task.CompletedTask;
    }
}
```

- **`SaveAllAsync()`**：立刻执行一次完整保存，适合玩家点击“确认保存”按钮时调用。
- **`RequestSaveAsync()`**：合并高频保存请求。若当前已有写入正在执行，新的修改会被合并进下一轮写盘，既不丢失最后一次状态，也不阻塞 UI 拖动。
- **`FlushAsync()` / `StopAsync()` / `DiscardPending()`**：`FlushAsync()` 等待所有已受理的合并写盘周期全部落盘；`StopAsync()` 停止受理新修改（`IsAcceptingChanges == false`）、等待在途初始化并冲刷挂起写入；`DiscardPending()` 允许玩家在保存失败后显式放弃挂起修改以便退出。`SettingsModel<TRepository>` 同时实现 `IAsyncDisposable`，可在停止并落盘后自动释放可选的 `ownedResource`。

## 脱离快照克隆、线程约束与草稿弹窗 {#snapshot-and-drafts}

### 脱离快照克隆如何避免竞态 {#snapshot-cloner}

当 `SettingsModel<TRepository>` 在后台执行合并落盘时，玩家可能同时正在主线程继续拖动滑块。如果后台线程直接序列化主线程正在改的对象，轻则读出撕裂状态，重则直接抛并发修改异常。

因此，`SettingsModel<TRepository>` 会先在 `IGameDispatcher`（宿主线程）上，通过内部快照克隆器（`SettingsSnapshotCloner`）把每个 `ISettingsData` 克隆出一份完全脱离实时对象的副本，再把这份副本交给后台写入磁盘：

- **自定义 `ISettingsData` 的两条零反射路径**：
  1. 实现 `ICloneable`（返回非空、类型一致且与原对象引用隔离的新实例；内置 5 个设置模型均已实现 `ICloneable`，`[GenerateSettingsData]` 也会自动生成）；
  2. 或者通过 `model.GetData<T>()` 注册带公开无参构造函数与 `LoadFrom(...)` 的类型，框架会在编译期泛型路径直接生成 `new T()` + `LoadFrom(source)` 的零反射委托。
- **不满足条件时会怎样**：仅通过 `RegisterApplicator` 注册且未实现 `ICloneable` 的类型（未经过 `GetData<T>()`）在捕获快照时会直接抛出 `NotSupportedException`，`SettingsSnapshotCloner` 全程零反射。

::: warning 引擎宿主务必同时给 Model 和 System 注入主线程 `IGameDispatcher`
默认的 `InlineGameDispatcher` 会在调用方当前线程直接运行。在 Godot 等单线程引擎中，请向 `SettingsModel<TRepository>` 和 `SettingsSystem` **同时**传入主线程调度器，确保快照捕获与引擎 API 调用都在主线程完成。
:::

### 设置弹窗的“实时预览 + 取消回滚”：`SettingsDraftController<TDraft>` {#draft-controller}

玩家打开设置弹窗调高了音乐音量、试听后又点了“取消”，你不想手工记录一堆旧变量。用 `SettingsDraftController<TDraft>`（推荐搭配不可变 `record` 作为草稿类型）可以把整套交互收口成四个清晰动作：

- `BeginEdit(committedSnapshot)`：打开弹窗时记录基准快照 `Original` 与当前草稿 `Current`。
- `Update(mutator)` / `PreviewAsync(mutator, applyPreviewAsync)`：修改草稿，并按需触发实时试听预览（标记 `HasLivePreview = true`）。
- `IsDirty`：一眼判断玩家有没有未保存的改动，用来控制“应用”按钮启用态或关闭弹窗前的挽留提示。
- `CommitAsync(...)` / `CancelAsync(...)`：确认时提交新快照；取消时若曾触发过实时预览，自动把 `Original` 基准快照重新应用回去。

### 损坏设置文件的只读锁存 {#corrupt-latch}

给 `UnifiedSettingsDataRepository` 传入 `new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true }` 后，如果磁盘上的 `settings.json` 或其中某个分区损坏导致加载失败：

1. 仓库不会静默用默认值覆写原文件，而是立刻进入**只读锁存状态**（`repository.IsReadOnlyLatched == true`，并在 `repository.LastLoadFailure` 保留原始异常）。
2. 在锁存期间，任何 `SaveAsync`、`SaveAllAsync` 或 `DeleteAsync` 都会抛出 `InvalidOperationException`，保护现场不被自动保存破坏。
3. 待玩家在弹窗中选择“重置为默认设置”后，调用 `await repository.ClearReadOnlyLatchAsync(reloadFromStorage: false)` 解锁并允许覆写；若玩家手工修好了文件，则调用 `await repository.ClearReadOnlyLatchAsync(reloadFromStorage: true)` 重新读取。

## 常见踩坑 {#common-pitfalls}

- **坑 1：应用器里自己 `new AudioSettings()` 而不是用 `model.GetData<AudioSettings>()`**
  如果你自己 `new` 了一套数据塞给应用器，那么 `model.InitializeAsync()` 从磁盘加载出来的对象和 `model.Reset<AudioSettings>()` 重置的对象，跟应用器持有的根本不是同一个实例，结果就是“改了不生效、读了没反应”。**永远先通过 `model.GetData<T>()` 拿到唯一实例，再交给应用器。**
- **坑 2：只调 `RequestSaveAsync()`，退出游戏时忘记 `FlushAsync()`**
  玩家改完音量直接点窗口右上角 `×` 退出，如果合并写盘还在排队中，未 `FlushAsync()` 可能导致最后一次改动丢在半路上。请在退出钩子里 `await settingsSystem.FlushAsync()`。
- **坑 3：把 `ApplyAllAsync` 当成“一个失败全中断”**
  `SettingsSystem.ApplyAllAsync()` 故意按顺序尝试所有已注册的应用器，最后把全部失败打包成一个 `AggregateException` 抛出，避免声卡初始化失败顺带导致画质和语言设置也没应用。捕获时记得检查 `AggregateException.InnerExceptions`。
- **坑 4：自定义 `ISettingsData` 实现了 `ICloneable.Clone()` 却返回 `this`**
  `SettingsSnapshotCloner` 会显式做 `ReferenceEquals` 校验，如果 `Clone()` 返回了自身引用，保存时会直接抛出 `InvalidOperationException`，避免后台线程和主线程读写同一对象。

## 核心 API 速查 {#api-summary}

| 类型 | 命名空间 | 职责 |
| --- | --- | --- |
| `SettingsModel<TRepository>` | `GFramework.Game.Setting` | 管理 `ISettingsData` 唯一实例、版本迁移、应用器注册与合并保存循环 |
| `SettingsSystem` | `GFramework.Game.Setting` | 编排 `ApplyAllAsync`、`ApplyAsync<T>`、`SaveAllAsync`、`RequestSaveAsync`、`FlushAsync`、`ResetAsync<T>` 与 `ResetAllAsync` |
| `IResetApplyAbleSettings` | `GFramework.Game.Abstractions.Setting` | 引擎应用器契约，声明 `Data`、`DataType`、`Reset()` 与 `ApplyAsync(...)` |
| `SettingsDraftController<TDraft>` | `GFramework.Game.Setting` | 管理设置弹窗基准快照、实时预览、`IsDirty` 检测与取消回滚 |
| `DefaultSettingsLocationProvider` | `GFramework.Game.Data` | 自动按 `snake_case` 派生设置分区键，支持 `.Register<T>(key)` 覆盖 |
| `UnifiedSettingsDataRepository` | `GFramework.Game.Data` | 基于 UTF-8 `VersionedDocumentStore` + `SaveMigrationGraph` 以单层 JSON 聚合读写多个 `ISettingsData` 分区，支持 `LatchReadOnlyOnCorruptLoad` 与异步 `ClearReadOnlyLatchAsync` |

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "应用 Godot 设置与本地化", "description": "直接使用内置的 GodotAudioSettings、GodotGraphicsSettings 与 GodotLocalizationSettings。", "href": "/godot/setting", "badge": "Godot"},
  {"title": "输入绑定与 UI 动作", "description": "将玩家改键增量保存到 InputBindingsSettings 并接入输入系统。", "href": "/game/input", "badge": "输入"},
  {"title": "数据与版本化存档", "description": "用 VersionedDocumentStore 与 GuardedSaveWorkflow 保护玩家的游戏进度。", "href": "/game/data", "badge": "持久化"}
]' />
