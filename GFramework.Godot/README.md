# GeWuYou.GFramework.Godot

[简体中文](#简体中文) · [English](#english)

## 简体中文

将 GFramework 的架构、存档、设置、音频、本地化与协程原生接入 Godot 4.8 `.NET`（`net10.0`）场景树，省去在每个 Godot 项目里重复手写宿主启动、UI 焦点恢复、异步加载、音频池与安全区适配的样板代码。

- **宿主、场景与 UI 路由**：`GodotGameHost`、`AddGodotGameRuntime`、`GodotSceneFactory` / `GodotSceneRegistry`、`UiRegistry.RegisterGodotScene` / `RegisterGodotRetained`（离树控件安全释放）、`GodotSettingsShell` / `GodotSettingsModal`（含 `SegmentedChoiceBar`、`InlineConfirmButtonController`、`GodotRebindRowGroup` 与 `IGameSettingsSection<TDraft>.ResetTransientState`）、`GodotModalShell` / `UiModalStackCoordinator`、安全原语 `Ui.*`、`UiDirtyGroup` / `UiDirtySlot<T>`、`UiSubscriptionScope` / `UiReactiveBindingExtensions`、`CollapsibleSectionDrawer`、`HoverCardHost` / `HudAvoidRectRegistry`、`GodotUiMotion` / `GodotUiMotionTokens`、`GodotThemeTokens`、`GodotToastStack`（含 `DismissByDedupeKey`）、`GodotAnchoredPopover` 与失效节点安全守卫的 `DisposeWhenNodeExits`。
- **UI 输入、安全区与本地化**：`GodotUiInputBridge`（统一 `GodotInputDeviceHysteresisTracker`、`ControllerGlyphFamily` 热插拔手柄家族识别、`GamepadStickMath` 死区整形、零轮询 `UiFocusPolicy.GamepadOnly`、焦点恢复、`GodotInputGlyphResolver` 与输入缓冲/土狼时间钩子）、`GodotSafeAreaContainer` / `GodotSafeAreaCalculator`、`GodotLocalizedControlBinder` 与 `GodotLocalizationService`。
- **异步资源加载与渲染辅助**：`GodotThreadedResourceLoader`（后台线程加载 `LoadAsync<TResource>` 与叠加场景挂载 `LoadSceneAdditiveAsync`）、`GodotAssetCache`、`GodotMsaaProbe.ResolveSafeMsaa2D/3D`、`SubViewportBakeGate`（多画布绘制计数与有限重武装重试）、`GodotSubViewportResolution.Sync`、`GodotTopDownCamera2D` 与 `GodotShaderPrewarmer`（含 `PrewarmInstanced2D` / `PrewarmMesh3D`）。
- **音频、设置、存储与协程**：`GodotAudioService`（分组声道池、清单多变体、纯托管 DSP、2D 空间衰减、等功率 BGM 交叉淡入）、`GodotUiAudioBinder`（悬停、`FocusEntered` 与点击音效）、`GodotAudioSettings` / `GodotGraphicsSettings` / `GodotInputBindingStore`、`GodotFileStorage`，以及 `Timing` 池化 `ValueTask` 等待与 `Node.WaitForSignalAsync`。
- **运行期诊断**：`GodotPerformanceMonitorNode`、`GodotDiagnosticsCoordinator` 与 `GodotFpsOverlay`（运行时验收隔离、开发脚本、UI 可读性探针与调试控制台位于独立包 `GeWuYou.GFramework.Godot.Acceptance`）。

本包依赖 `GeWuYou.GFramework.Game`（传递引入 `Core` 与 `Abstractions`）。若希望一站式引入 Godot 核心运行时、验收套件、VFX、ENet、源码生成器与 Roslyn 分析器，推荐在最终 Godot 工程直接安装 `GeWuYou.GFramework.Godot.All`。

[Godot 接入总览](https://gewuyou.github.io/GFramework/zh-CN/godot/index.html) · [UI 组件与输入桥接](https://gewuyou.github.io/GFramework/zh-CN/godot/ui-components.html) · [异步资源加载](https://gewuyou.github.io/GFramework/zh-CN/godot/resource.html) · [音频与 UI 音效](https://gewuyou.github.io/GFramework/zh-CN/godot/audio.html)

## English

Native Godot 4.8 `.NET` (`net10.0`) integration connecting GFramework architecture, saves, settings, audio, localization, and coroutines to the scene tree without rewriting host bootstrap, UI focus recovery, threaded loading, or audio pooling in every project.

- **Host, scenes & UI routing**: `GodotGameHost`, `AddGodotGameRuntime`, `GodotSceneFactory` / `GodotSceneRegistry`, `UiRegistry.RegisterGodotScene` / `RegisterGodotRetained` (safe off-tree control disposal), `GodotSettingsShell` / `GodotSettingsModal` (`SegmentedChoiceBar`, `InlineConfirmButtonController`, `GodotRebindRowGroup`, `IGameSettingsSection<TDraft>.ResetTransientState`), `GodotModalShell` / `UiModalStackCoordinator`, safe `Ui.*` primitives, `UiDirtyGroup` / `UiDirtySlot<T>`, `UiSubscriptionScope` / `UiReactiveBindingExtensions`, `CollapsibleSectionDrawer`, `HoverCardHost` / `HudAvoidRectRegistry`, `GodotUiMotion` / `GodotUiMotionTokens`, `GodotThemeTokens`, `GodotToastStack` (`DismissByDedupeKey`), `GodotAnchoredPopover`, and instance-validity-guarded `DisposeWhenNodeExits`.
- **UI input, safe area & localization**: `GodotUiInputBridge` (unified `GodotInputDeviceHysteresisTracker`, hot-plug `ControllerGlyphFamily` detection, `GamepadStickMath` deadzone shaping, event-driven `UiFocusPolicy.GamepadOnly`, focus recovery, `GodotInputGlyphResolver`, buffer/coyote hooks), `GodotSafeAreaContainer` / `GodotSafeAreaCalculator`, `GodotLocalizedControlBinder`, and `GodotLocalizationService`.
- **Threaded resource loading & rendering**: `GodotThreadedResourceLoader` (`LoadAsync<TResource>`, `LoadSceneAdditiveAsync`), `GodotAssetCache`, `GodotMsaaProbe.ResolveSafeMsaa2D/3D`, `SubViewportBakeGate` (multi-canvas draw counting & bounded rearm retries), `GodotSubViewportResolution.Sync`, `GodotTopDownCamera2D`, and `GodotShaderPrewarmer` (`PrewarmInstanced2D`, `PrewarmMesh3D`).
- **Audio, settings, storage & coroutines**: `GodotAudioService` (grouped SFX pools, manifest catalogs, procedural DSP, 2D spatial attenuation, equal-power BGM crossfade), `GodotUiAudioBinder` (hover, `FocusEntered`, click SFX), `GodotAudioSettings` / `GodotGraphicsSettings` / `GodotInputBindingStore`, `GodotFileStorage`, and `Timing` pooled `ValueTask` waits + `Node.WaitForSignalAsync`.
- **Runtime diagnostics**: `GodotPerformanceMonitorNode`, `GodotDiagnosticsCoordinator`, and `GodotFpsOverlay` (acceptance isolation, dev scripts, UI readability probing, and debug console overlay live in `GeWuYou.GFramework.Godot.Acceptance`).

Depends on `GeWuYou.GFramework.Game` (and transitively `Core` and `Abstractions`). For a one-line Godot bundle including Acceptance, VFX, ENet, source generators, and analyzers, install `GeWuYou.GFramework.Godot.All` in your final Godot project.

[Godot Guide](https://gewuyou.github.io/GFramework/godot/index.html) · [UI Components & Input Bridge](https://gewuyou.github.io/GFramework/godot/ui-components.html) · [Threaded Resource Loading](https://gewuyou.github.io/GFramework/godot/resource.html) · [Audio & UI SFX](https://gewuyou.github.io/GFramework/godot/audio.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot
```

## 最小示例 · Minimal Example

```csharp
using System.Threading;
using System.Threading.Tasks;
using GFramework.Godot.Data;
using Godot;

public static class SceneLoaderExample
{
    public static async Task<Node> LoadOverlayAsync(Node parent, CancellationToken ct = default)
    {
        var loader = new GodotThreadedResourceLoader();
        return await loader.LoadSceneAdditiveAsync("res://scenes/overlay.tscn", parent, cancellationToken: ct);
    }
}
```
