---
title: "应用 Godot 设置"
description: "在引擎线程应用音频、图形和语言偏好。"
---

# 应用 Godot 设置 {#overview}

创建[设置模型](../game/setting.md)和位置提供者，使用宿主的调度器装配模型与 `SettingsSystem`。根据实际功能登记 `GodotAudioSettings`、`GodotGraphicsSettings`、`GodotLocalizationSettings` 或 `GodotInputBindingsSettings`。

先等待模型加载，再应用到引擎。通过设置 UI 改变数据，在玩家确认时保存。验证项目中实际存在的 Audio Bus、窗口配置、输入绑定及本地化服务。

- `GodotAudioSettings` 支持注入可选 `ILogger<GodotAudioSettings>`，并可通过 `AudioBusMap` 配置各总线基准分贝偏移（`MasterBaseDb`、`BgmBaseDb`、`SfxBaseDb`）、多音效总线列表（`SfxTargets` 搭配 `AudioBusTarget(Name, BaseDb)`）以及静音底噪阈值（`SilentDb`、`SilenceLinearThreshold`）。
- `GodotGraphicsSettings` 在无头（headless）环境与编辑器嵌入式窗口下不修改窗口几何；切入全屏前记录窗口化尺寸和位置，并在切回窗口模式且分辨率未变更时恢复，同时钳制超大窗口居中坐标并支持通过 `GodotGraphicsSettingsOptions` 挂载主视口 UI 内容缩放（`ContentScaleFactor`）与应用后回调。
- `GodotInputBindingsSettings` 将 `InputBindingsSettings` 桥接到 `IInputBindingStore`（如 `GodotInputBindingStore`），在 `ApplyAsync` 应用已保存覆盖并在重绑后通过 `SyncFromStore()` 回写模型。
- 默认 `LocalizationMap` 同时接受显示名（`简体中文`、`English`）与标准 locale 码（如 `zh_CN`、`zh-CN`、`en`、`en_US`）。

游戏代码见[暂停和设置示例](../tutorials/godot-complete-project.md#pause-settings)。

## 持久化与同步输入重绑设置

在组合根共享同一个 `GodotInputBindingStore` 实例，向设置模型注册 `GodotInputBindingsSettings` 后先加载并应用设置；当玩家在设置页修改按键绑定后调用 `SyncFromStore()` 回写并持久化：

```csharp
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

## 用一个设置控制多条音效总线

在 Godot 的音频总线布局中，为每类音效保留独立的基础增益，再将它们发送到共同的音效父总线。父总线放在子总线左侧。下面是接入示例的布局。

| 总线 | 发送到 | 布局初始增益 |
| --- | --- | --- |
| `Master` | 应用输出 | 0 dB |
| `BGM` | `Master` | 0 dB |
| `SFX` | `Master` | 0 dB |
| `Interface` | `SFX` | -3 dB |
| `Combat` | `SFX` | -6 dB |

音效播放节点按用途选择 `Interface` 或 `Combat`。在组合根使用同一个宿主调度器给设置模型和设置系统接线。默认的 `AudioBusMap` 会把 `AudioSettings.SfxVolume` 应用到 `SFX`。

```csharp
model.RegisterApplicator(new GodotAudioSettings(model, new AudioBusMap()));
var settings = new SettingsSystem(model, dispatcher: dispatcher);
await model.InitializeAsync(cancellationToken);
await settings.ApplyAllAsync(cancellationToken);
```

音效滑条为 50% 时，`SFX` 约为 -6.02 dB，两个子总线与 `SFX` 合计约为 -9.02 dB 与 -12.02 dB。若游戏提供独立静音开关，可在 Godot 线程调用 `AudioServer.SetBusMute` 切换父总线。重置会将滑条恢复为默认值，父总线的静音开关仍由游戏控制。滑条零值是音量下限，独立静音开关用于静音。

[原生冒烟示例](../../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs)在 `AudioServer` 中检查实际路由、父子增益、父总线静音和设置重置。

## 运行期本地化服务与音频服务接线

- **`GodotLocalizationService`**：在组合根创建服务并直接传入 `GodotLocalizationSettings(model, localizationMap, localization)`，在语言设置应用时同步更新 `TranslationServer`、`.NET` `CultureInfo` 并广播 `LocaleChanged`，同时支持直接翻译领域层的 `LocalizedMessage`。

```csharp
var localizationMap = new LocalizationMap();
var localization = new GodotLocalizationService(new GodotLocalizationOptions
{
    DefaultLocale = "zh_CN",
    LocalizationMap = localizationMap,
});
localization.SetLocale(localization.CurrentLocale);
model.RegisterApplicator(new GodotLocalizationSettings(model, localizationMap, localization));
```

- **`GodotAudioService` 与 `GodotUiAudioBinder`**：将 `GodotAudioService` 挂载到根宿主以复用分组 SFX 声道池（限流、优先级抢占、音高抖动）、等功率双声道 BGM 交叉淡入与环境音铺底，并通过 `GodotUiAudioBinder.AttachTree(rootControl, audio)` 幂等绑定按钮悬停与点击音效。

## 音频与设置装配

使用 `GodotSettings.CreateModel` 传入存储、序列化器、路径和调度器，按需选择 audio、localization、input 和 graphics，再登记自定义应用器并创建 SettingsSystem。已持有音频数据时可直接使用 `GodotAudioSettings.Apply(data, map)`。BgmTargets 非空时替代单一 Bgm，可给音乐及环境声设置独立基准增益。

`new ProceduralAudio(44100)` 提供单声道 PCM16、扫频、音符序列、噪声和和弦。调用 `RegisterSfxWithFallback` 时传入外部路径和延迟构造的音效工厂，返回值标记是否加载了外部资源，out 参数返回实际采用的音频流。
