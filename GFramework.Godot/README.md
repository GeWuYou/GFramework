# GeWuYou.GFramework.Godot

[简体中文](#简体中文) · [English](#english)

## 简体中文

将 GFramework 的架构、存档、设置、音频、本地化与协程原生接入 Godot 4.8 `.NET`（`net10.0`）场景树，省去在每个 Godot 项目里重复手写宿主启动、UI 焦点恢复、异步加载、音频池与安全区适配的样板代码。

- **宿主、场景与 UI 路由**：`GodotGameHost`、`AddGodotGameRuntime`、`GodotSceneFactory` / `GodotSceneRegistry`（含 `RegisterGodotSceneAsync`）、`GodotFadeTransitionCurtain`、`GodotSettingsModal`、`GodotModalShell` / `UiModalStackCoordinator`、`GodotCollapsibleContainer` / `CollapsibleSectionDrawer`、`GodotUiMotion`（含 `CreateUiTween`）、`UiPooledList<TKey, TItem, TRow>`、`GodotDockedInspectorCard`、`GodotTextScaleCoordinator`、`GodotUiLayoutMeasure`、`Ui.*`、`UiDirtySlot<T>`、`UiSubscriptionScope` / `UiReactiveBindingExtensions`、`HoverCardHost` / `HudAvoidRectRegistry`、`GodotThemeTokens`、`GodotToastStack` 与 `GodotAnchoredPopover`。
- **输入、安全区与本地化**：`GodotUiInputBridge`（`GodotInputDeviceHysteresisTracker`、`ControllerGlyphFamily`、`GamepadStickMath`、`GodotInputGlyphResolver`、`GodotInputPromptFormatter`）、`GodotInputBindingStore`（`PhysicalKey`、`GodotInputRebindOptions.AppendPhysicalKeyFallbackForLogicalKeys`、`EnsurePhysicalKeyFallbacks`）、`GodotImeKeyHelper`（`TryDeactivateWindowIme`、`SanitizeGameplayInputAndFocus`）、`GodotSafeAreaContainer`、`GodotLocalizedControlBinder` 与 `GodotLocalizationService`。
- **异步资源、渲染与音频**：`GodotThreadedResourceLoader`、`GodotAssetCache`、`GodotMsaaProbe`、`SubViewportBakeGate`、`GodotSubViewportResolution.Sync`、`GodotTopDownCamera2D`（跟随、HUD 边距与无头注入）、`GodotShaderPrewarmer`、`GodotAudioService`（`BgmSeekMode`、`AudioSpatialCalculator`、`TryPlayPreview`）、`GodotUiAudioBinder`、`GodotFileStorage` 与 `Timing` 池化 `ValueTask`。
- **运行期诊断**：`GodotDiagnosticsRuntime`（一站式接线 `GodotLog.Provider`、全局崩溃捕获与 Theme-aware `GodotFailureOverlay`）、`GodotPerformanceMonitorNode`、`GodotDiagnosticsCoordinator` 与 `GodotFpsOverlay`（验收隔离与 UI 审计探针位于 `GeWuYou.GFramework.Godot.Acceptance`）。

本包依赖 `GeWuYou.GFramework.Game`（传递引入 `Core` 与 `Abstractions`）。若希望一站式引入 Godot 核心运行时、验收套件、VFX、ENet、源码生成器与 Roslyn 分析器，推荐在最终 Godot 工程直接安装 `GeWuYou.GFramework.Godot.All`。

[Godot 接入总览](https://gewuyou.github.io/GFramework/zh-CN/godot/index.html) · [UI 组件与输入桥接](https://gewuyou.github.io/GFramework/zh-CN/godot/ui-components.html) · [异步资源加载](https://gewuyou.github.io/GFramework/zh-CN/godot/resource.html) · [音频与 UI 音效](https://gewuyou.github.io/GFramework/zh-CN/godot/audio.html)

## English

Native Godot 4.8 `.NET` (`net10.0`) integration connecting GFramework architecture, saves, settings, audio, localization, and coroutines to the scene tree without rewriting host bootstrap, UI focus recovery, threaded loading, or audio pooling in every project.

- **Host, scenes & UI**: `GodotGameHost`, `AddGodotGameRuntime`, `GodotSceneFactory` / `GodotSceneRegistry` (`RegisterGodotSceneAsync`), `GodotFadeTransitionCurtain`, `GodotSettingsModal`, `GodotModalShell` / `UiModalStackCoordinator`, `GodotCollapsibleContainer` / `CollapsibleSectionDrawer`, `GodotUiMotion` (`CreateUiTween`), `UiPooledList<TKey, TItem, TRow>`, `GodotDockedInspectorCard`, `GodotTextScaleCoordinator`, `GodotUiLayoutMeasure`, `Ui.*`, `UiDirtySlot<T>`, `UiSubscriptionScope` / `UiReactiveBindingExtensions`, `HoverCardHost` / `HudAvoidRectRegistry`, `GodotThemeTokens`, `GodotToastStack`, and `GodotAnchoredPopover`.
- **Input, safe area & localization**: `GodotUiInputBridge` (`GodotInputDeviceHysteresisTracker`, `ControllerGlyphFamily`, `GamepadStickMath`, `GodotInputGlyphResolver`, `GodotInputPromptFormatter`), `GodotInputBindingStore` (`PhysicalKey`, `GodotInputRebindOptions.AppendPhysicalKeyFallbackForLogicalKeys`, `EnsurePhysicalKeyFallbacks`), `GodotImeKeyHelper` (`TryDeactivateWindowIme`, `SanitizeGameplayInputAndFocus`), `GodotSafeAreaContainer`, `GodotLocalizedControlBinder`, and `GodotLocalizationService`.
- **Threaded loading, rendering & audio**: `GodotThreadedResourceLoader`, `GodotAssetCache`, `GodotMsaaProbe`, `SubViewportBakeGate`, `GodotSubViewportResolution.Sync`, `GodotTopDownCamera2D` (follow, HUD margins & headless injection), `GodotShaderPrewarmer`, `GodotAudioService` (`BgmSeekMode`, `AudioSpatialCalculator`, `TryPlayPreview`), `GodotUiAudioBinder`, `GodotFileStorage`, and pooled `Timing` `ValueTask` waits.
- **Runtime diagnostics**: `GodotDiagnosticsRuntime` (`GodotLog.Provider`, global crash handlers, and Theme-aware `GodotFailureOverlay`), `GodotPerformanceMonitorNode`, `GodotDiagnosticsCoordinator`, and `GodotFpsOverlay` (acceptance isolation and UI audit probes live in `GeWuYou.GFramework.Godot.Acceptance`).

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
