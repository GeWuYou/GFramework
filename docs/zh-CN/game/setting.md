---
title: "玩家设置"
description: "加载、迁移、应用并合并写入音频、画面、本地化与输入绑定等玩家偏好设置。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["SettingsModel<TRepository>", "SettingsSystem", "SettingsDraftController<TDraft>", "DefaultSettingsLocationProvider", "UnifiedSettingsDataRepository", "AudioSettings", "GraphicsSettings", "LocalizationSettings", "InputBindingsSettings", "AccessibilitySettings"]
difficulty: "beginner"
---

# 玩家设置 {#overview}

GFramework 将**设置状态与持久化**（`SettingsModel<TRepository>`）和**设置应用**（`SettingsSystem` 与各分区应用器）分离：领域偏好对象可在无引擎环境下独立测试，而面向引擎的副作用（音频总线、显示模式、语言切换、输入映射）则统一调度到宿主拥有线程执行。

## 内置设置数据类型

`GFramework.Game.Abstractions.Setting.Data` 内置了常见的 `ISettingsData` 数据模型：

| 类型 | `DefaultSettingsLocationProvider` 默认派生键 | 常见用途 |
| --- | --- | --- |
| `AudioSettings` | `audio` | 主音量、音乐、音效、UI 音量与静音状态 |
| `GraphicsSettings` | `graphics` | 分辨率、窗口/全屏模式、垂直同步与画质选项 |
| `LocalizationSettings` | `localization` | 当前语言 / 区域文化代码 |
| `InputBindingsSettings` | `input_bindings` | 配合[输入绑定](./input.md)保存玩家自定义的差量键位覆盖 |
| `AccessibilitySettings` | `accessibility` | 减少动态（`ReducedMotion`）、减少闪光（`ReducedFlash`）、震屏倍率（`ScreenShakeScale`）、界面缩放（`UiScale`）、高对比度（`HighContrast`）、字号档位（`TextScaleIndex`）、飘字开关（`ShowDamageNumbers`）与打字机开关（`EnableTypewriterText`） |

`DefaultSettingsLocationProvider` 会自动去除类型名尾部的 `Settings` 后缀并转为 `snake_case`，同时也支持通过 `.Register<T>("custom_key")` 显式覆盖特定键名。

## 装配与生命周期

1. **选择设置仓库**：多数项目推荐使用 `UnifiedSettingsDataRepository` 将多个设置分区写入同一个文件；若需按分区拆分文件，可提供自定义 `ISettingsDataRepository`。
2. **创建 `SettingsModel<TRepository>`**：传入 `DefaultSettingsLocationProvider`、仓库实例、可选日志/事件回调以及宿主线程的 `IGameDispatcher`。
3. **注册数据与 applicator**：通过 `model.GetData<T>()` 获取模型持有的唯一数据实例，并将同一实例交给对应的 applicator，确保读取、重置、迁移与保存操作始终作用于同一对象。在初始化前完成 applicator 与可选 `ISettingsMigration` 的注册。
4. **加载并应用**：等待 `model.InitializeAsync()` 加载本地设置（若加载失败则保留磁盘原文件并向上报告可操作的错误），再调用 `await settingsSystem.ApplyAllAsync()` 生效。
5. **保存与合并落盘**：
   - 在玩家明确点击确认时调用 `SaveAllAsync()`。
   - 在高频修改场景（如连续拖动音量滑块）调用 `RequestSaveAsync()`，合并重叠写盘请求且不丢失最新状态。
   - 应用退出前调用 `await settingsSystem.FlushAsync()`，等待所有挂起的合并写盘完成。

```csharp
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Runtime;
using GFramework.Game.Serializer;
using GFramework.Game.Setting;
using GFramework.Game.Storage;

using var storage = new FileStorage("GameData", new JsonSerializer(), ".json");
var repository = new UnifiedSettingsDataRepository(storage, "settings");
var locations = new DefaultSettingsLocationProvider();
var dispatcher = new InlineGameDispatcher(); // Godot 宿主中请替换为 GodotGameDispatcher

var model = new SettingsModel<UnifiedSettingsDataRepository>(
    locations,
    repository,
    dispatcher: dispatcher);

var audio = model.GetData<AudioSettings>();
model.RegisterApplicator(new MyAudioApplicator(audio));

var settingsSystem = new SettingsSystem(model, dispatcher: dispatcher);

await model.InitializeAsync().ConfigureAwait(false);
await settingsSystem.ApplyAllAsync().ConfigureAwait(false);

// 高频修改（如拖动滑块）时合并写盘
audio.MasterVolume = 0.8f;
await settingsSystem.RequestSaveAsync().ConfigureAwait(false);

// 应用关闭前等待所有挂起写盘落盘
await settingsSystem.FlushAsync().ConfigureAwait(false);
```

## 快照克隆与线程约束

::: warning 必须为引擎宿主注入宿主线程 `IGameDispatcher`
当 applicator 需要访问引擎对象（如 Godot 音频总线或 `DisplayServer`），或者宿主会在保存挂起期间继续在主线程修改设置数据时，请向 `SettingsModel<TRepository>` 与 `SettingsSystem` **同时**注入执行在宿主线程的 `IGameDispatcher`。`SettingsModel<TRepository>` 会在该调度器上捕获脱离快照后再执行后台写盘，防止后台序列化与主线程编辑发生数据竞争；默认的 `InlineGameDispatcher` 会直接在恢复线程执行。
:::

- 自定义 `ISettingsData` 类型为了在 `SaveAllAsync` / `RequestSaveAsync` 时安全生成脱离快照，需要实现 `ICloneable`，或者同时具备公开无参构造函数与 `ILoadableFrom<T>.LoadFrom(...)`。
- `SettingsSystem.ApplyAllAsync` 会依次执行每个已注册的 applicator，并将全部失败汇总为 `AggregateException`，避免单个分区失败阻断其余独立分区的应用。
- `SettingsSystem.ResetAsync<T>` 仅要求 `where T : class, ISettingsData, new()`：先调用 `ISettingsModel.Reset<T>()` 重置目标数据，再遍历并重新应用所有 `DataType == typeof(T)` 的已注册应用器，完整支持“数据与应用器分离”及“合一实现”两种模式。
- 当设置界面支持“实时预览 + 取消回滚 + 确认提交”时，可使用 `SettingsDraftController<TDraft>` 维护基准快照与草稿副本，提供 `IsDirty` 脏状态检测、`BeginEdit`、`Update`、`PreviewAsync`、`CommitAsync` 与 `CancelAsync` 能力，避免未确认修改污染已提交状态。
- 当配置了 `DataRepositoryOptions.LatchReadOnlyOnCorruptLoad = true` 时，`UnifiedSettingsDataRepository` 在读取到损坏文件或损坏分区后会锁存只读状态（`IsReadOnlyLatched`）并在写入时抛出 `InvalidOperationException`，防止自动保存用默认值覆盖受损设置；玩家确认恢复后再调用 `ClearReadOnlyLatch(...)` 解锁。

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `SettingsModel<TRepository>` | `GFramework.Game.Setting` | 持有 `ISettingsData` 实例、版本迁移、applicator 与合并保存周期 | 注入宿主 `IGameDispatcher` 以保证快照捕获线程安全 |
| `SettingsSystem` | `GFramework.Game.Setting` | 编排 `ApplyAllAsync`、`ApplyAsync<T>`、`SaveAllAsync`、`RequestSaveAsync`、`FlushAsync`、`ResetAsync<T>`、`ResetAllAsync` | 通过 `IGameDispatcher` 派发各 applicator |
| `SettingsDraftController<TDraft>` | `GFramework.Game.Setting` | 管理设置草稿、实时预览、脏状态比较与取消回滚 | 在 UI 宿主线程使用；支持自定义比较器与克隆委托 |
| `DefaultSettingsLocationProvider` | `GFramework.Game.Data` | 按 `snake_case` 约定派生分区键，支持 `.Register<T>(key)` 显式覆盖 | 线程安全并缓存解析结果 |
| `UnifiedSettingsDataRepository` | `GFramework.Game.Data` | 将多个设置分区读写到同一持久化文件 | 底层 `IStorage` 需搭配 `IRuntimeTypeSerializer` |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "Godot 设置", "description": "将 AudioSettings、GraphicsSettings 与 LocalizationSettings 接入 Godot 原生服务。", "href": "/godot/setting", "badge": "Godot"},
  {"title": "输入绑定与 UI 动作", "description": "配合 InputBindingsSettings 与 ExportOverrides 持久化玩家改键。", "href": "/game/input", "badge": "输入"}
]' />
