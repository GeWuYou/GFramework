# Godot

[简体中文](#简体中文) · [English](#english)

## 简体中文

将 GFramework 的服务与 Godot .NET 4.8（`net10.0`）场景树接线。安装后选择场景、UI、输入、存储或协程等原生适配，用引擎线程的调度器装配。

`GFramework.Godot` 依赖 `GFramework.Game`，并通过它取得 `GFramework.Core` 和游戏契约。需要从 `project.godot` 生成项目常量，或需要节点查找、信号绑定等编译期辅助时，在 Godot 工程中另装 `GFramework.Godot.SourceGenerators`。

需要在挂载前给游戏场景注入依赖时，可使用 `GodotSceneFactory`（支持无参构造与 `Create<TNode>`）或在 `GodotSceneRegistry` 上直接调用 `RegisterGodotScene<TNode>`。页面与对话框可在 `UiRegistry` 上使用 `RegisterGodotScene`（含无参 `UiRoute`）与 `RegisterGodotDialogScene`，并在控件入树后结合尊重 `ReducedMotion` 偏好的 `GodotUiMotion` 驱动入场与交互动效。玩家存储可用可选 `ISerializer?` 的 `GodotFileStorage`；设置与输入重绑支持 `GodotInputBindingsSettings`、`GodotAccessibilitySettings`、可选 `ILogger` 的 `GodotAudioSettings` 与多音效总线 `AudioBusMap`（`AudioBusTarget` / `SilentDb`）、支持三态窗口模式（`WindowDisplayMode`）、屏幕越界守卫与可选 `VSync`/`MaxFps` 的 `GodotGraphicsSettings`（配合 `GodotGraphicsSettingsOptions` 挂载缩放、可用区尺寸夹取、缩放/嵌入检测目标窗口与冒烟几何跳过）以及 `GodotInputBindingStore`。

运行期通用宿主与服务包括：封装根宿主启动/动作互斥/优雅退出与 `ThemeDB` 默认字体回退同步的 `GodotGameHost`、`GodotHostLifecycle` 与 `GodotThemeSync`；提供分组声道池（含单音效并发上限 `MaxConcurrentSameCue` 与分贝抖动 `VolumeJitterDb`）、多变体清单银行（`AudioCueCatalog` / `LoadAudioManifest`）、纯托管分层 DSP（`ProceduralPcmSynth` / `ProceduralSfxRecipe`）、2D 空间衰减（`AudioSpatialCalculator` / `PlayCueAt`）、等功率双声道 BGM 交叉淡入、环境音加载（`TryLoadAmbient`）与按钮音效自动绑定的 `GodotAudioService`（实现 `IAudioCuePlayer`）与 `GodotUiAudioBinder`；支持 `UiVolume`/`AmbientVolume`/`MasterMuted`/`MuteWhenUnfocused` 与 `SetWindowFocused` 的 `GodotAudioSettings`；支持 `LocalizedMessage` 递归翻译与 `LocaleChanged` 广播的 `GodotLocalizationService`（可直接接入 `GodotLocalizationSettings`）；支持缺失负缓存与派生变体缓存的 `GodotAssetCache`；运行时性能监控、增量引擎日志采集与一键脱敏诊断包协调组件 `GodotPerformanceMonitorNode` / `GodotDiagnosticsCoordinator` / `GodotEngineLogCollector`（含 `ReadSliceSince`） / `GodotDiagnosticEnvironmentCollector`；以及支持附加诊断指标的 `GodotFpsOverlay`、`GodotKeyFormatting`、支持着色器进度参数与静态预览的 `GodotSceneTransitionCurtain`、多卡启动开屏编排组件 `GodotSplashOverlay` / `SplashSequenceController` 与自动化界面可读性探针 `GodotUiReadabilityProbe` 及非交互式开发探测脚本运行器 `GodotDevScriptRunner`。

独立单复数词条可调用 `GodotLocalizationService.GetPluralFromKeys`，手动管理的嵌入式子视口可通过 `GodotSubViewportResolution.Sync` 保持渲染像素尺寸与逻辑坐标同步。

协程宿主 `Timing` 提供单次消费的池化异步等待入口 `WaitNextFrameAsync`、`WaitFramesAsync`、`DelayAsync`，以及分组时间倍率门面 `SetGroupTimeScale` / `GetGroupTimeScale` / `ResetGroupTimeScale`（及对应的 `*OnInstance` 实例方法）；`GodotCoroutineAsyncExtensions` 提供 `Node.GetTreeExitCancellationToken` 与自动断开连接的 `Node.WaitForSignalAsync`（均遵循 Godot 主线程亲和性，返回的 `ValueTask` 仅可消费一次）。

[Godot 接入](https://gewuyou.github.io/GFramework/zh-CN/godot/) · [玩家文件与 JSON](https://gewuyou.github.io/GFramework/zh-CN/godot/storage) · [场景 UI 与节点归属](https://gewuyou.github.io/GFramework/zh-CN/godot/ui) · [从 Godot 4.7 / 1.x 升级](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation.html#migration-godot-4-8)（Godot 4.7 或 `net8.0` / `net9.0` 项目请固定 `1.5.x`）

## English

Connect GFramework services to a Godot .NET 4.8 (`net10.0`) scene tree. Choose native adapters for scenes, UI, input, storage, or coroutines and compose them with the engine-thread dispatcher.

`GFramework.Godot` depends on `GFramework.Game`, which brings in `GFramework.Core` and the game contracts. For generated constants from `project.godot` or build-time helpers such as node lookups and signal bindings, add `GFramework.Godot.SourceGenerators` to the Godot project.

Use `GodotSceneFactory` (including its parameterless constructor and `Create<TNode>`) or `GodotSceneRegistry.RegisterGodotScene<TNode>` to validate and bind game scene roots before mounting. Register pages and dialogs on `UiRegistry` with `RegisterGodotScene` (including parameterless `UiRoute`) and `RegisterGodotDialogScene`, and call `ReducedMotion`-aware `GodotUiMotion` helpers after controls enter the scene tree. Use `GodotFileStorage` (with optional `ISerializer?` for raw snapshot/document stores), `GodotInputBindingsSettings`, `GodotAccessibilitySettings`, `GodotAudioSettings` (with optional `ILogger`) paired with multi-bus `AudioBusMap` (`AudioBusTarget`, `SilentDb`), `GodotGraphicsSettings` (with three-state `WindowDisplayMode`, screen-bounds guards, optional `VSync`/`MaxFps`, and `GodotGraphicsSettingsOptions` for UI scale hooks, usable-rect size clamping, scale/embedded target-window binding, and smoke geometry skipping), and `GodotInputBindingStore`.

Runtime host and utility services include `GodotGameHost`, `GodotHostLifecycle`, and `GodotThemeSync` (for observed startup, serialized actions, graceful shutdown, and `ThemeDB` fallback font synchronization), `GodotAudioService` (implementing `IAudioCuePlayer`) and `GodotUiAudioBinder` (for grouped SFX voice pools with `MaxConcurrentSameCue` and `VolumeJitterDb`, manifest-driven multi-variant catalogs via `AudioCueCatalog` / `LoadAudioManifest`, pure-managed layered DSP via `ProceduralPcmSynth`, 2D spatial attenuation via `AudioSpatialCalculator` / `PlayCueAt`, equal-power dual-voice BGM crossfades, ambient beds with `TryLoadAmbient`, and idempotent UI button audio wiring), `GodotAudioSettings` (with optional `Ui`/`Ambient` bus targets, `MasterMuted`, `MuteWhenUnfocused`, and `SetWindowFocused`), `GodotLocalizationService` (wired directly to `GodotLocalizationSettings` with `LocalizedMessage` formatting and `LocaleChanged` events), `GodotAssetCache` (lazy `res://` loading with negative caching and derived variant caches), runtime performance monitoring, incremental engine log collection, and diagnostic bundle coordinator helpers (`GodotPerformanceMonitorNode` / `GodotDiagnosticsCoordinator` / `GodotEngineLogCollector` including `ReadSliceSince` / `GodotDiagnosticEnvironmentCollector`), `GodotFpsOverlay` (with optional diagnostic metrics attachment), `GodotKeyFormatting`, shader/preview-capable `GodotSceneTransitionCurtain`, multi-slide startup intro sequencer `GodotSplashOverlay` / `SplashSequenceController`, the automated UI readability probe `GodotUiReadabilityProbe`, and the non-interactive dev script probe runner `GodotDevScriptRunner`.

Use `GodotLocalizationService.GetPluralFromKeys` for independent singular and plural entries. Use `GodotSubViewportResolution.Sync` to keep a manually sized embedded viewport's render target and logical coordinates in sync.

`Timing` also exposes single-consumption pooled `ValueTask` waits (`WaitNextFrameAsync`, `WaitFramesAsync`, and `DelayAsync`) and per-group time-scale facades (`SetGroupTimeScale`, `GetGroupTimeScale`, `ResetGroupTimeScale`, plus `*OnInstance` overloads), and `GodotCoroutineAsyncExtensions` provides `Node.GetTreeExitCancellationToken` and auto-disconnecting `Node.WaitForSignalAsync` (Godot main-thread affinity; consume each returned `ValueTask` once).

[Godot integration](https://gewuyou.github.io/GFramework/godot/) · [Player files and JSON](https://gewuyou.github.io/GFramework/godot/storage) · [Scene UI and node ownership](https://gewuyou.github.io/GFramework/godot/ui) · [Upgrading from Godot 4.7 / 1.x](https://gewuyou.github.io/GFramework/getting-started/installation.html#migration-godot-4-8) (pin `1.5.x` on Godot 4.7 or `net8.0` / `net9.0`)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot
```

[Host composition and testing](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/godot/architecture.md) cover shutdown, registration and capture. See [interaction feedback](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/godot/ui.md) and [audio and settings](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/godot/setting.md).
