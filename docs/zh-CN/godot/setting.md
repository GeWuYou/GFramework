---
title: "应用 Godot 设置"
description: "在 Godot 主线程应用并持久化音频、三态窗口图形、多域 gettext 本地化与输入重绑设置。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotSettings", "GodotAudioSettings", "GodotGraphicsSettings", "GodotGraphicsSettingsOptions", "GodotLocalizationSettings", "GodotLocalizationService", "GodotInputBindingsSettings", "GodotAccessibilitySettings", "GodotAudioService", "GodotUiAudioBinder", "ProceduralAudio", "AudioBusMap", "GenerateSettingsDataAttribute", "GodotSettingsShell", "IGameSettingsSection", "IGameSettingsSection<TDraft>", "SettingsRowFactory", "GodotRebindRow", "InputBindingStoreExportExtensions"]
difficulty: "intermediate"
---

# 应用 Godot 设置 {#overview}

创建[设置模型](../game/setting.md)（或使用 `GodotSettings.CreateModel` 组合），并通过宿主的 Godot 主线程 `IGameDispatcher` 装配模型与 `SettingsSystem`。按项目实际需要登记原生应用器：`GodotAudioSettings`、`GodotGraphicsSettings`、`GodotLocalizationSettings` 与 `GodotInputBindingsSettings`。

先等待模型加载完成，再把配置应用到引擎。通过设置界面修改数据，将预览态与确认落盘分离，并核对项目中实际存在的 Audio Bus、窗口配置、输入绑定与本地化服务。完整游戏接入见[暂停与设置示例](../tutorials/godot-complete-project.md#pause-settings)。

## 原生应用器能力

- **`GodotAudioSettings`**：支持注入可选 `ILogger<GodotAudioSettings>`，并通过 `AudioBusMap` 配置各总线基准分贝偏移（`MasterBaseDb`、`BgmBaseDb`、`SfxBaseDb`、`UiBaseDb`、`AmbientBaseDb`）、声明式多总线目标列表（`SfxTargets` / `BgmTargets` / `UiTargets` / `AmbientTargets`，使用 `AudioBusTarget(Name, BaseDb)`）、运行期可变的 `ManageAmbientBus`、与 `GodotAudioServiceOptions` 统一对齐的静音底噪阈值（`SilentDb = -72f`、`SilenceLinearThreshold`、`MuteBusWhenSilent`）、完整 `Reset()` 与 `ToAudioServiceOptions()` / `GodotAudioServiceOptions.FromBusMap(busMap)` 同步，以及主总线手动/失焦静音（`MasterMuted`、`MuteWhenUnfocused` 与 `SetWindowFocused(bool)`）。
- **`GodotGraphicsSettings`**：
  - 支持 `WindowDisplayMode` 三态切换：`Windowed`、`BorderlessFullscreen`（直接映射为 Godot 4 原生 `Fullscreen`）与 `ExclusiveFullscreen`。
  - 退出全屏且目标分辨率未变时自动恢复原窗口几何（分辨率变更时按新尺寸居中），仅修改 `VSync` 或 `MaxFps` 等非几何参数时保持最大化/最小化窗口不被还原，幂等更新窗口几何，仅在无边框标志开启时清除 `Borderless`，并可通过 `ClampWindowSizeToUsableRect` 按安全屏幕可用区夹取尺寸与居中。
  - 在无头（headless）环境、嵌入式窗口（嵌入式窗口可通过 `ApplyScaleInEmbeddedWindow` 选择仍应用 `ContentScaleFactor` 与 `OnApplied`）或可用屏幕数 `<= 0` 时自动跳过窗口模式与几何修改，避免平台显示服务越界。
  - 启用 `SkipWindowGeometry = true`（适用于隔离冒烟测试或固定分辨率截图）时跳过原生窗口几何、`VSync`、缩放钩子与 `OnApplied`（若配置了 `MaxFps` 仍应用帧率上限）。
  - 通过 `GodotGraphicsSettingsOptions` 绑定 `TargetWindow`（仅控制嵌入式检测、`ContentScaleFactor` 缩放读写与 `OnApplied` 回调尺寸；窗口模式、尺寸与位置始终作用于主窗口）。
  - 已有独立可变显示配置时，可使用 `GodotGraphicsSettings.ForData(data, options)`，在主窗口生命周期内复用同一个应用器，修改数据后在主线程调用 `Apply()`。
- **`GodotInputBindingsSettings`**：将 `InputBindingsSettings` 桥接到 `IInputBindingStore`（如 `GodotInputBindingStore`），在 `ApplyAsync` 应用已保存覆盖，并在玩家重绑后通过 `SyncFromStore()` 回写模型；传入可选 `ScopedInputBindingsApplicatorOptions` 可将游戏键位与 `ui_accept` 等内置 `ui_*` 动作严格隔离。
- **`GodotLocalizationSettings` 与 `LocalizationMap`**：默认 `LocalizationMap` 同时支持显示名（`简体中文`、`English`）以及多语种标准 locale 别名规范化（`zh_CN`/`zh-Hans`、`zh_TW`/`zh-Hant`、`en`、`ja`、`ko`、`fr`、`de`、`es`、`pt`、`ru`、`it`、`pl`、`tr`，提供 `LocalizationMap.NormalizeLocaleAlias`）。需要自定义默认语言而不影响既有默认行为时，使用 `GodotLocalizationSettings.CreateWithOptions(...)` 传入 `LocalizationSettingsOptions`。
- **`GodotAccessibilitySettings`**：将 `AccessibilitySettings` 应用到 Godot 运行时，同步更新 `GodotUiMotion.GlobalReducedMotion`，并可通过可选 `onApplied` 回调联动界面缩放、字号、高对比度、闪光减弱与镜头震动强度。

## 持久化与同步输入重绑设置 {#input-rebind-persistence}

在组合根共享同一个 `GodotInputBindingStore` 实例，向设置模型注册 `GodotInputBindingsSettings` 后先加载并应用设置；当玩家在设置页修改按键绑定后调用 `SyncFromStore()` 回写并持久化：

```csharp
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Setting;
using GFramework.Godot.Input;
using GFramework.Godot.Setting;

var inputStore = new GodotInputBindingStore(new InputRebindOptions
{
    AllowedActions = ["move_left", "move_right"],
});

var inputApplicator = new GodotInputBindingsSettings(model, inputStore);
model.RegisterApplicator(inputApplicator);

var settings = new SettingsSystem(model, dispatcher: dispatcher);
await model.InitializeAsync(cancellationToken);
await settings.ApplyAllAsync(cancellationToken);

// 玩家重绑按键后，从输入存储同步覆盖差量并保存
var keyQ = new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:81", "Q");
var result = inputStore.TrySetPrimaryBinding("move_left", keyQ);
if (result.Changed)
{
    inputApplicator.SyncFromStore();
    await settings.RequestSaveAsync(cancellationToken);
    await settings.FlushAsync(cancellationToken);
}
```

## 用一个设置控制多条音效总线 {#audio-buses}

在 Godot 的音频总线布局中，为每类音效保留独立的基础增益，再将它们发送到共同的音效父总线（父总线放在子总线左侧）。以下是接入示例的推荐布局：

| 总线 | 发送到 | 布局初始增益 |
| --- | --- | --- |
| `Master` | 应用输出 | `0 dB` |
| `Music` | `Master` | `0 dB` |
| `SFX` | `Master` | `0 dB` |
| `UI` | `Master` | `0 dB` |
| `Ambient` | `Master` | `0 dB` |
| `Interface` | `SFX` | `-3 dB` |
| `Combat` | `SFX` | `-6 dB` |

::: tip 3.9.0 音频总线默认名称统一
自 `3.9.0` 起，`AudioBusMap` 的默认总线名称统一为 `Master` / `Music` / `SFX` / `UI` / `Ambient`（`Bgm` 默认值由 `"BGM"` 调整为 `"Music"`；`UI` 与 `Ambient` 仍为可选总线，缺失时不输出告警）。若现有工程的 `default_bus_layout.tres` 仍使用 `"BGM"`，可通过 `new AudioBusMap { Bgm = "BGM" }` 保持兼容。此外，`GodotGameHost` 已内置 `IsApplicationFocused`、`ApplicationFocusChanged` 与 `OnApplicationFocusChanged(bool)`，可直接联动 `GodotAudioSettings.SetWindowFocused(bool)` 实现失焦静音。
:::

音效播放节点按用途选择 `Interface` 或 `Combat`。在组合根使用同一个宿主调度器给设置模型与设置系统接线，默认的 `AudioBusMap` 会把 `AudioSettings.SfxVolume` 应用到 `SFX`：

```csharp
using GFramework.Game.Setting;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;

model.RegisterApplicator(new GodotAudioSettings(model, new AudioBusMap()));
var settings = new SettingsSystem(model, dispatcher: dispatcher);
await model.InitializeAsync(cancellationToken);
await settings.ApplyAllAsync(cancellationToken);
```

音效滑条为 50% 时，`SFX` 约为 `-6.02 dB`，两个子总线与 `SFX` 合计约为 `-9.02 dB` 与 `-12.02 dB`。若游戏提供独立静音开关，可在 Godot 线程调用 `AudioServer.SetBusMute` 切换父总线；重置会将滑条恢复为默认值，独立静音开关仍由游戏控制（滑条零值是音量下限，独立开关负责静音）。[原生冒烟示例](../../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs)在 `AudioServer` 中检查实际路由、父子增益、父总线静音与设置重置。

## 运行期本地化服务与音频服务接线 {#localization-audio}

### `GodotLocalizationService` 与多域 gettext `.po` 目录组织

在组合根创建 `GodotLocalizationService` 并直接传入 `GodotLocalizationSettings(model, localizationMap, localization)`，在语言设置应用时同步更新 `TranslationServer`、`.NET` `CultureInfo` 并广播 `LocaleChanged`，同时支持直接翻译领域层的 `LocalizedMessage`：

```csharp
using GFramework.Godot.Localization;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;

var localizationMap = new LocalizationMap();
var localization = new GodotLocalizationService(new GodotLocalizationOptions
{
    DefaultLocale = "zh_CN",
    LocalizationMap = localizationMap,
});
localization.SetLocale(localization.CurrentLocale);
model.RegisterApplicator(new GodotLocalizationSettings(model, localizationMap, localization));
```

`GodotLocalizationService` 委托给 Godot 原生 `TranslationServer`，对单语加载 1 个还是多个 `.po` 文件透明。当词条规模增长到数百条以上或需要多人/多分支并行维护时，建议按「语言目录 + 业务域文件」拆分（例如 `res://localization/zh_CN/system.po`、`res://localization/zh_CN/gameplay.po`，每域保持约 100–600 条键），保留每个 `.po` 文件独立的 `Language: <locale>\n` 头部并在 `project.godot` 的 `locale/translations` 中显式注册全部文件。

当单数与复数各是一个独立 `msgid` 时，调用 `GetPluralFromKeys` 先按当前 `CultureInfo` 选键，再执行普通翻译与格式化：

```csharp
var label = localization.GetPluralFromKeys("inventory.item.one", "inventory.item.many", count, count);
```

使用 `msgid_plural` 的条目可继续调用 `GetPlural`，由 Godot 原生复数后端优先解析。

::: warning 防止同语种重复 `msgid` 静默覆盖
Godot 在同语种多个 `.po` 文件存在重复 `msgid` 时会按注册顺序静默覆盖。采用多域拆分结构时，建议配合 `gframework-game-tools` 中的 `localization` 模块在 CI 中守卫词库唯一性与双语对等性。
:::

在项目根目录下新增声明式路由清单 `scripts/localization/domains.json`：

```json
{
  "schemaVersion": 1,
  "localizationDir": "game/localization",
  "projectGodot": "game/project.godot",
  "defaultLocale": "zh_CN",
  "locales": [
    { "code": "zh_CN", "pluralForms": "nplurals=1; plural=0;", "disallowHan": false },
    { "code": "en", "pluralForms": "nplurals=2; plural=(n != 1);", "disallowHan": true, "allowHanKeys": [] }
  ],
  "keyPattern": "^l10n(?:\\.[a-z0-9][a-z0-9_]*){2,}$",
  "defaultDomain": null,
  "requireSorted": true,
  "domains": [
    { "name": "system", "prefixes": ["l10n.ui", "l10n.app"] },
    { "name": "gameplay", "prefixes": ["l10n.core"] }
  ]
}
```

安装 `gframework-game-tools 2.0.0`（见[开发工具集](../tools/index.md)）后，可直接使用 `gft` CLI 执行校验、格式化与首次扁平词库迁移：

```bash
# 校验多域结构、跨文件去重、双语同域与占位符对等、UTF-16 Ordinal 排序及 project.godot 注册同步
gft check-localization --json

# 日常格式化排序与检查（不写盘时附加 --check）
gft format-localization --check

# 首次将旧的扁平 game/localization/<locale>.po 无损拆分至多域目录并同步 project.godot
gft format-localization --migrate-flat
```

### `GodotAudioService`、`GodotUiAudioBinder` 与 `ProceduralAudio`

- **`GodotAudioService`**：挂载到根宿主以复用分组 SFX 声道池（限流、优先级抢占、同音效并发上限 `MaxConcurrentSameCue`、音高与音量分贝抖动 `PitchJitter` / `VolumeJitterDb`）、等功率双声道 BGM 交叉淡入与环境音铺底（`TryLoadBgm` / `TryLoadAmbient`）。
- **`GodotUiAudioBinder`**：通过 `GodotUiAudioBinder.AttachTree(rootControl, audio)` 幂等绑定整个 UI 子树下按钮的悬停（`MouseEntered`）、焦点进入（`FocusEntered`，通过 `GodotUiAudioOptions.FocusCueId` / `EnableFocusAudio` 配置）与点击音效。
- **`GodotLocalizedControlBinder`**：将 `Label`、`Button`、`RichTextLabel`、`LinkButton` 或自定义目标绑定到本地化键或 `LocalizedMessage` 提供器，在 `LocaleChanged` 触发时自动刷新并在 `TreeExited` 时自动清理。
- **`ProceduralAudio`**：`new ProceduralAudio(44100)` 在 Godot 线程生成单声道 PCM16 音频流（扫频、音符序列、噪声与和弦）。调用 `RegisterSfxWithFallback` 传入外部路径与延迟构造工厂，返回值表示是否成功加载外部资源，`out` 参数返回实际采用的音频流；待播放与所有使用者停止后再释放音频流。

## 音频与设置装配及保存生命周期（`GodotSettings` 与 `SettingsModel`） {#settings-runtime}

使用 `GodotSettings.CreateModel(storage, serializer, path, dispatcher, ...)` 传入存储、序列化器、路径与调度器，按需选择 `audio`、`localization`、`input` 与 `graphics`，再追加自定义领域应用器并创建 `SettingsSystem`。当 `AudioBusMap.BgmTargets` 非空时会替代单一 `Bgm` 目标，通过已注册的 `GodotAudioSettings` 应用器为音乐与环境声设置独立基准增益。

`SettingsModel<TRepository>` 直接承载合并保存、停止排空、放弃挂起变更与 `IAsyncDisposable` 异步释放生命周期（`IsAcceptingChanges`、`RequestSaveAsync`、`FlushAsync`、`StopAsync` 与 `DiscardPending`），且 `GodotSettings.CreateModel(...)` 自动将其内部创建的 `UnifiedSettingsDataRepository` 交给模型托管，退出时 `await model.DisposeAsync()` 即可统一排空落盘并释放仓库：

```csharp
using GFramework.Game.Setting;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;

await using var model = GodotSettings.CreateModel(
    storage,
    serializer,
    "user://settings.json",
    dispatcher,
    audio: new AudioBusMap(),
    graphics: new GodotGraphicsSettingsOptions());

var settings = new SettingsSystem(model, dispatcher: dispatcher);
await model.InitializeAsync(cancellationToken);
await settings.ApplyAllAsync(cancellationToken);

// 宿主退出时停止接收修改并冲刷全部挂起写入：
await settings.StopAsync(cancellationToken);
```

1. **先初始化再开放编辑**：在同一主线程上下文等待 `InitializeAsync()`，并发调用自动去重，失败后允许重试。
2. **合并写入与可重试刷新**：修改前检查 `model.IsAcceptingChanges`，修改后调用并观察 `settings.RequestSaveAsync()`。写入期间的后续修改会合并为补写并捕获最新脱离快照。关闭可取消对话框前调用 `FlushAsync()`，失败后允许重试。
3. **停止、放弃与存储所有权**：确认退出后等待 `StopAsync()`（或 `DisposeAsync()`）停止接收修改、汇合在途初始化并冲刷挂起写入。若保存失败，脏态会保留以便重试，或由玩家显式调用 `DiscardPending()` 放弃后完成释放。多个文档共享的存储切勿传给 `ownedResource`，应通过 `services.AddDocumentStorage(storage)` 注册并由宿主在全部使用者停止后释放。

## 零反射设置数据生成（`[GenerateSettingsData]`） {#settings-sourcegen}

在自定义 `ISettingsData` 类型上使用 `GeWuYou.GFramework.Game.SourceGenerators` 提供的 `[GenerateSettingsData]` 特性，可在编译期生成零反射、兼容 NativeAOT 的 `Clone()`、`CopyFrom(T)`、`LoadFrom(ISettingsData)`、`Reset()` 及可选 `Version` / `LastModified` 属性：

```csharp
using System.Collections.Generic;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.SourceGenerators.Abstractions;

[GenerateSettingsData(Version = 2)]
public sealed partial class GameplayProfileSettings : ISettingsData
{
    public float CameraShake { get; set; } = 1.0f;
    public List<string> PinnedPanels { get; set; } = new() { "hud" };

    [SettingsIgnore]
    public string TransientNote { get; set; } = string.Empty;
}
```

- **递归深拷贝与安全守卫**：生成器对 `List<T>`、`HashSet<T>`、`Dictionary<TKey, TValue>`、一维数组与带强类型 `Clone()` 的嵌套设置类执行递归深拷贝，并通过 `GF_SettingsData_005` 在编译期拒绝无法深拷贝的可变引用属性（要求标注 `[SettingsIgnore]` 或实现强类型 `Clone()`），防止快照与草稿共享可变引用。
- **保留原始导入与兼容性**：生成的 `Reset()` 从新建默认实例恢复字段，保留声明文件内的 `using` 别名与基类初始值；该能力默认按需启用，与手写 `ISettingsData` 实现完全并存。

## 标签页式设置外壳、跨分组草稿、改键行与脱敏导出 {#settings-shell}

使用 `GFramework.Godot.UI.Settings` 命名空间下的 `GodotSettingsShell` 组织音频、画面、键位与无障碍等可插拔设置分组（支持独立 `IGameSettingsSection` 或共享草稿 `IGameSettingsSection<TDraft>`，按 `SettingsSectionOrders` 排序），并使用 `SettingsRowFactory`（所有行工厂方法同时返回 `Label` 与控件句柄以支持运行期本地化刷新）与 `GodotRebindRow`（带冲突互换提示的交互式改键行）：

```csharp
using GFramework.Game.Setting;
using GFramework.Godot.Input;
using GFramework.Godot.UI.Settings;

var shell = new GodotSettingsShell();
var draft = new SettingsDraftController<MySettingsDraft>();
shell.ConfigureDraft(
    draft,
    loadSnapshot: CaptureCommittedDraft,
    createDefaults: static () => MySettingsDraft.Default,
    commitAsync: CommitDraftAsync,
    revertPreviewAsync: RevertPreviewAsync);
shell.RegisterDraftSection(audioSection);
shell.RegisterDraftSection(controlsSection);
shell.OperationFailed += (_, e) => GD.PushError($"Settings {e.OperationName} failed: {e.Exception.Message}");

// 切换语言后一次性刷新外壳按钮文案与全部分组标签：
shell.RefreshLocalizedTexts();

// 导出不含本机路径与敏感状态的脱敏键位绑定 JSON（用于故障排查或反馈附件）
var sanitizedJson = inputStore.ExportSanitizedJson();
```

- **Godot 生命周期与零 `async void`**：`GodotSettingsShell` 将全部 Godot 节点构建推迟到 `_Ready()`（构造函数不实例化任何节点），通过 `PendingOperationTask` 追踪所有 UI 触发的异步事务（零 `async void` 信号处理器），在 `_ExitTree()` 自动解绑全部信号与控制器事件，并通过 `HandleCancelInput()` 协调取消/返回输入。
- **主线程上下文与事务串行化**：`SettingsShellController` 在异步 `ApplyAllAsync` / `RevertAllAsync` / `ResetActiveSectionAsync` / `ResetAllSectionsAsync` 期间保留调用方同步上下文（Godot 主线程），禁用底部操作按钮与页签防止重叠触发，并在底层写入异常时通过 `OperationFailed` 上报且保留脏草稿以便重试。

## 无头设置分组控制器与滑条防抖保存 {#headless-sections-and-debounce}

当游戏需要完全自定义视觉皮肤而不绑定固定弹窗外壳时，可以直接组合 `GFramework.Game.Setting` 中的五个纯 C# 无头分组控制器：`AudioSettingsSectionController`、`DisplaySettingsSectionController`、`ControlsSettingsSectionController`、`AccessibilitySettingsSectionController` 与 `LocalizationSettingsSectionController`。它们统一管理草稿编辑、实时预览、参数校验、恢复默认、原子提交与取消回滚，不强绑任何 Godot 节点结构。

面对音量、灵敏度等连续拖动滑条时，可使用 `model.RequestSaveDebouncedAsync()`（通过 `model.DebounceInterval` 配置静默窗，默认 `250ms`）将高频拖动合并为单次落盘，并在关闭设置页时调用 `await model.FlushAsync()` 立即抢占落盘，确保最后一次修改绝不丢失：

```csharp
using System;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Setting;
using GFramework.Godot.Setting;

model.DebounceInterval = TimeSpan.FromMilliseconds(250);

var audioSection = new AudioSettingsSectionController(
    model,
    applyRuntimeAsync: (preview, ct) =>
    {
        // 仅同步实时试听或取消回滚状态到音频总线，不落盘未确认草稿
        model.GetData<AudioSettings>().LoadFrom(preview);
        return audioApplicator.ApplyAsync(ct);
    },
    saveOnCommit: false);

// 1) 事务型设置弹窗：先实时试听，取消时调用 RevertAsync()，确认后再提交并落盘
await audioSection.PreviewAsync(settings => settings.MasterVolume = 0.65f);
if (await audioSection.CommitAsync(cancellationToken))
{
    await model.RequestSaveAsync(cancellationToken);
}

// 2) 即时生效滑条（无“取消”回滚）：防抖合并高频拖动为单次落盘，关闭弹窗时调用 FlushAsync
model.GetData<AudioSettings>().SfxVolume = 0.50f;
await audioApplicator.ApplyAsync(cancellationToken);
_ = model.RequestSaveDebouncedAsync(); // 关闭页面时调用 await model.FlushAsync(cancellationToken)

// 先提交显示草稿使变更写入模型并入队保存，再根据是否涉及几何变更选择非几何或全量应用
var displaySection = new DisplaySettingsSectionController(model);
displaySection.SetVSync(false);
var geometryChanged = displaySection.HasGeometryChanges;
if (await displaySection.CommitAsync(cancellationToken))
{
    if (geometryChanged)
    {
        await graphicsApplicator.ApplyAsync(cancellationToken);
    }
    else
    {
        graphicsApplicator.ApplyNonGeometry();
    }

    await model.FlushAsync(cancellationToken);
}
```

在构建自定义 Godot 设置行时，`SettingsRowFactory` 默认关闭滑条滚轮调值（`SettingsRowFactoryOptions.SliderScrollable = false`）以防滚动页面误改数值，并支持副标题说明与卡片外层包装委托（`RowWrapper`）；`GodotRebindRow` 暴露强类型内部控件句柄（`Elements`）、`ThemeTypeVariation`、按钮尺寸/命名、`StyleRow` 样式委托与 `ResetCommitted` 事件，彻底消除按子节点下标访问的脆弱代码。首次启动屏幕人机工学与 Steam/OS 语种检测规则则由 `GFramework.Gameplay.Common` 中的 `DisplayErgonomicsRules`、`LocaleDetectionRules`、`LocaleFontProfile` 与 `LocalizedDataText` 提供。

## 核心 API 与契约

| 类型 | 命名空间 | 线程要求 | 职责 |
| --- | --- | --- | --- |
| `GodotSettings` | `GFramework.Godot.Setting` | 组合根配置阶段 | 通过 `CreateModel` 组合单文件设置仓库、托管生命周期 `SettingsModel` 与所选 Godot 应用器。 |
| `GodotSettingsShell` | `GFramework.Godot.UI.Settings` | Godot 主线程 | `_Ready()` 构建的标签页设置外壳，支持跨分组 `SettingsDraftController<TDraft>`、`RefreshLocalizedTexts()`、`HandleCancelInput()` 与 `_ExitTree()` 清理。 |
| `GodotAudioSettings` | `GFramework.Godot.Setting` | Godot 主线程 | 将 `AudioSettings` 应用到 `AudioServer` 总线，支持基准分贝偏移与失焦静音。 |
| `GodotGraphicsSettings` | `GFramework.Godot.Setting` | Godot 主线程 | 应用三态 `WindowDisplayMode`、几何恢复、可用区夹取、`VSync`、`MaxFps` 与 UI 缩放。 |
| `GodotAccessibilitySettings` | `GFramework.Godot.Setting` | Godot 主线程 | 应用无障碍偏好（同步 `GodotUiMotion.GlobalReducedMotion` 并驱动自定义应用回调）。 |
| `GodotLocalizationService` | `GFramework.Godot.Localization` | Godot 主线程 | 同步 `TranslationServer`、`.NET` `CultureInfo`、`LocaleChanged` 与 `LocalizedMessage`。 |
| `GodotAudioService` | `GFramework.Godot.Audio` | Godot 主线程 | 分组 SFX 声道池、等功率双声道 BGM 交叉淡入与环境音播放。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "Godot 读写路径", "description": "了解 res:// 与 user:// 路径边界以及 GodotFileStorage 的原子快照写入。", "href": "/godot/storage", "badge": "存储" },
  { "title": "适配 Godot InputMap", "description": "配置受作用域保护的按键重绑、单键模式与活跃设备追踪。", "href": "/godot/input", "badge": "输入" },
  { "title": "通用设置系统", "description": "了解 ISettingsModel、SettingsSystem 与自定义领域设置节。", "href": "/game/setting", "badge": "Game" },
  { "title": "制作 Godot 小游戏", "description": "查看 Dodge the Creeps 中的暂停与设置预览/保存流程。", "href": "/tutorials/godot-complete-project#pause-settings", "badge": "教程" }
]' />
