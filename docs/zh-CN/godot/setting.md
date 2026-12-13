---
title: "应用 Godot 设置"
description: "在引擎线程应用音频、图形和语言偏好。"
---

# 应用 Godot 设置 {#overview}

创建[设置模型](../game/setting.md)和位置提供者，使用宿主的调度器装配模型与 `SettingsSystem`。根据实际功能登记 `GodotAudioSettings`、`GodotGraphicsSettings`、`GodotLocalizationSettings` 或 `GodotInputBindingsSettings`。

先等待模型加载，再应用到引擎。通过设置 UI 改变数据，在玩家确认时保存。验证项目中实际存在的 Audio Bus、窗口配置、输入绑定及本地化服务。

- `GodotAudioSettings` 支持注入可选 `ILogger<GodotAudioSettings>`，并可通过 `AudioBusMap` 配置各总线基准分贝偏移（`MasterBaseDb`、`BgmBaseDb`、`SfxBaseDb`）、可选独立 `Ui`/`Ambient` 总线目标（对应 `AudioSettings.UiVolume` / `AmbientVolume`）、多音效/音乐总线列表（`SfxTargets` / `BgmTargets`）、静音底噪阈值（`SilentDb`、`SilenceLinearThreshold`、`MuteBusWhenSilent`）以及主总线手动/失焦静音（`MasterMuted`、`MuteWhenUnfocused` 与 `SetWindowFocused(bool)`）。
- `GodotGraphicsSettings` 在无头（headless）环境或嵌入式窗口下跳过窗口模式与几何修改（嵌入式窗口可通过 `ApplyScaleInEmbeddedWindow` 选择仍应用 `ContentScaleFactor` 与 `OnApplied`），在启用 `SkipWindowGeometry` 时跳过原生窗口几何、`VSync`、缩放钩子与 `OnApplied`（若配置了 `MaxFps` 仍应用帧率上限），并在可用屏幕数为 `0` 时跳过窗口模式与定位操作以避免平台显示服务越界；支持 `WindowDisplayMode` 三态切换（`Windowed`、`BorderlessFullscreen` 映射为 Godot 4 原生 `Fullscreen`、`ExclusiveFullscreen`）、退出全屏且目标分辨率未变时恢复原窗口几何、幂等窗口几何应用、仅在无边框标志开启时清除 `Borderless`、可选 `VSync`/`MaxFps`、通过 `ClampWindowSizeToUsableRect` 按安全屏幕可用区夹取尺寸与位置，以及通过 `GodotGraphicsSettingsOptions` 绑定缩放/嵌入检测目标窗口（`TargetWindow`；窗口模式、尺寸与位置仍作用于主窗口）、UI 内容缩放（`ContentScaleFactor`）与应用后回调。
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

- **多域 gettext `.po` 目录组织**：`GodotLocalizationService` 委托给 Godot 原生 `TranslationServer`，对单语加载 1 个还是多个 `.po` 文件透明。当词条规模增长到数百条以上或需要多人/多分支并行维护时，建议按“语言目录 + 业务域文件”拆分（例如 `res://localization/zh_CN/system.po`、`res://localization/zh_CN/gameplay.po`，每域保持约 100–600 条键），保留每个 `.po` 文件独立的 `Language: <locale>\n` 头部并在 `project.godot` 的 `locale/translations` 中显式注册全部文件。由于 Godot 在同语种多 `.po` 存在重复 `msgid` 时会按注册顺序静默覆盖，可配合 `gframework-game-tools` 中的 `localization` 模块守卫词库一致性。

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

  引入 `gframework-game-tools` `1.2.0` 后，可直接通过 `gframework_game_tools.localization.cli_main` 执行校验、格式化与首次扁平词库迁移：

  ```bash
  # 校验多域结构、跨文件去重、双语同域与占位符对等、UTF-16 Ordinal 排序及 project.godot 注册同步
  PYTHONPATH=scripts python3 -c 'import sys; from gframework_game_tools.localization import cli_main; raise SystemExit(cli_main(sys.argv[1:]))' check

  # 首次将旧的扁平 game/localization/<locale>.po 无损拆分至多域目录并同步 project.godot
  PYTHONPATH=scripts python3 -c 'import sys; from gframework_game_tools.localization import cli_main; raise SystemExit(cli_main(sys.argv[1:]))' format --migrate-flat

  # 日常格式化排序与检查（不写盘时附加 --check）
  PYTHONPATH=scripts python3 -c 'import sys; from gframework_game_tools.localization import cli_main; raise SystemExit(cli_main(sys.argv[1:]))' format --check
  ```

- **`GodotAudioService` 与 `GodotUiAudioBinder`**：将 `GodotAudioService` 挂载到根宿主以复用分组 SFX 声道池（限流、优先级抢占、同音效并发上限 `MaxConcurrentSameCue`、音高与音量分贝抖动 `PitchJitter`/`VolumeJitterDb`）、等功率双声道 BGM 交叉淡入与环境音铺底（`TryLoadBgm` / `TryLoadAmbient`），并通过 `GodotUiAudioBinder.AttachTree(rootControl, audio)` 幂等绑定按钮悬停与点击音效。
- **`GodotKeyFormatting`**：提供键盘修饰键/系统保留键判定（`IsModifierKey`、`IsStandardSystemKey`）与紧凑键帽文本格式化（`FormatKey`）。

## 音频与设置装配

使用 `GodotSettings.CreateModel` 传入存储、序列化器、路径和调度器，按需选择 audio、localization、input 和 graphics，再登记自定义应用器并创建 SettingsSystem。已持有音频数据时可直接使用 `GodotAudioSettings.Apply(data, map)`。BgmTargets 非空时替代单一 Bgm，可给音乐及环境声设置独立基准增益。

`new ProceduralAudio(44100)` 提供单声道 PCM16、扫频、音符序列、噪声和和弦。调用 `RegisterSfxWithFallback` 时传入外部路径和延迟构造的音效工厂，返回值标记是否加载了外部资源，out 参数返回实际采用的音频流。

## 保存与关闭

在宿主线程为每份设置创建一个 `GodotSettingsRuntime`，把已有的读取、应用与写入函数交给它。
例如，以下函数可接在 `GodotSettings.CreateModel` 和 `SettingsSystem` 的装配之后。

```csharp
using GFramework.Game.Abstractions.Setting;
using GFramework.Godot.Setting;

static GodotSettingsRuntime CreateRuntime(ISettingsModel model, ISettingsSystem system)
{
    return new GodotSettingsRuntime(async token =>
    {
        await model.InitializeAsync(token);
        await system.ApplyAllAsync(token);
    }, () => system.RequestSaveAsync());
}
```

1. 在同一主线程上下文等待 `InitializeAsync()`，成功后再开放编辑。旧版 JSON 可以使用自己的读写委托，
   保留文件名、字段与版本检查。写入失败时委托应抛出异常；不要在委托内等待同一运行时。
2. 修改前检查 `IsAcceptingChanges`，修改后调用并观察 `RequestSaveAsync()`。写入期间的后续请求合并为补写，
   每次写入委托读取最新值。关闭对话框仍可取消时使用 `FlushAsync()`，失败后允许重试。
3. 确认退出后等待 `StopAsync()` 停止接收修改并刷新，再等待 `DisposeAsync()` 释放独占资源。
   写入失败会保留待保存状态，可再次刷新。多个文档共享的存储不要传给 `ownedResource`，
   应通过 `services.AddDocumentStorage(storage)` 注册，并由宿主在使用者全部停止后释放。
   该注册要求实例同时支持 `IStorage` 与 `IStorageBackup`，不提供跨进程互斥。

已有独立显示配置时，可使用 `GodotGraphicsSettings.ForData(data, options)` 关联一份可变的
`GraphicsSettings`（按需设置 `WindowMode`、`ResolutionWidth`/`ResolutionHeight`、`VSync`、`MaxFps`）。
主窗口生命周期内复用同一个应用器（窗口模式、尺寸与位置始终作用于主窗口；`TargetWindow` 仅控制嵌入式检测、缩放读写与回调尺寸），修改数据后在主线程调用 `Apply()`，即可获得屏幕索引越界守卫、幂等窗口几何更新以及退出全屏且目标分辨率未变更时的原窗口几何恢复（分辨率变更时则按新尺寸居中）；隔离冒烟或固定分辨率截图场景可通过 `SkipWindowGeometry = true` 跳过原生窗口几何、`VSync`、缩放钩子与 `OnApplied`（仅保留 `MaxFps`）。保存格式和自定义视觉选项由宿主管理。
