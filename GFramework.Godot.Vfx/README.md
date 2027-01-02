# GeWuYou.GFramework.Godot.Vfx

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 Godot 4.8 `.NET`（`net10.0`）的可选视觉特效、打击感编排、零 SDK 分层网格立绘与 `gl_compatibility` 着色器适配包，将纯托管可测试的规则内核与薄 Godot 节点适配器清晰分离。

- **图集清单与批量渲染**：`SpriteSheetManifestParser`、`SpriteFramesBuilder`、`PixelRegionAnimator`、采用单次 `MultiMesh.Buffer` 上传与保底缩容的 `GodotMultiMesh2DBuffer`、双 `SubViewport` 乒乓模糊 `GodotPingPongBlurBuffer` 与支持回退和 LRU 的 `GodotVisualAssetRegistry<TAsset>`。
- **动作编排与打击感**：`ActChoreography` / `ActTimelinePlayer`、局部顿帧 `HitstopController`（不改全局 `Engine.TimeScale`）、确定性震屏 `CameraTraumaController`、`DirectionalKickSpring`、`CombatFeelCoordinator`（`RequestImmediateKick` 与 `DensityAttenuationCurve`）、`ActTargetDummyState` 与世界飘字 `FloatingNumberAggregator`（`FloatingTextSnapshot` 与零分配 `ForEachActive` / `CopyActiveTo`）/ `GodotWorldTextOverlay` / `GodotWorldTextControlLayer`（`FloatingTextStyleOverride`）。
- **预算化特效池与着色器**：`VfxBudgetPool` / `GodotVfxService` / `GodotSprite2DPool`（`GodotSprite2DPoolOptions`、`VfxCoordinateSpace`）与 `ProceduralVfxTextureFactory`；`GodotVisualShaders`（`UniformNames` / `Uniforms`）内置染色/闪白、双层自发光、调色板替换、2D 法线阶梯金属、立绘扫光、2D 图集实例化、屏幕空间亚克力模糊与像素网格硬边溶解着色器。
- **零 SDK 分层立绘与工作台**：`PortraitRigParser`、`LayeredMeshDeformer`（含网格完整性审计）、`GodotLayeredPortrait2D` 与 `VisualWorkbenchSnapshots` A/B 对比快照。

仅依赖 `GodotSharp`、`GeWuYou.GFramework.Godot` 与 `GeWuYou.GFramework.Gameplay.Common`，也随 `GeWuYou.GFramework.Godot.All` 一并提供。

[VFX 与打击感手册](https://gewuyou.github.io/GFramework/zh-CN/godot/vfx.html) · [渲染辅助](https://gewuyou.github.io/GFramework/zh-CN/godot/rendering.html) · [相机与震屏](https://gewuyou.github.io/GFramework/zh-CN/godot/camera.html)

## English

Opt-in Godot 4.8 `.NET` (`net10.0`) visual effects, combat-feel choreography, zero-SDK layered mesh portraits, and `gl_compatibility` shaders separating pure-managed testable cores from thin Godot adapters.

- **Sprite sheets & batching**: `SpriteSheetManifestParser`, `SpriteFramesBuilder`, `PixelRegionAnimator`, `GodotMultiMesh2DBuffer` (single `MultiMesh.Buffer` upload, `CustomAabb`, and floor-bounded shrinking), `GodotPingPongBlurBuffer` (dual-`SubViewport` Kawase blur), and `GodotVisualAssetRegistry<TAsset>` (LRU + fallback cache).
- **Choreography & game feel**: `ActChoreography` / `ActTimelinePlayer`, non-global `HitstopController`, deterministic `CameraTraumaController`, `DirectionalKickSpring`, `CombatFeelCoordinator` (`RequestImmediateKick` & `DensityAttenuationCurve`), `ActTargetDummyState`, and `FloatingNumberAggregator` (`FloatingTextSnapshot` and zero-allocation `ForEachActive` / `CopyActiveTo`) / `GodotWorldTextOverlay` / `GodotWorldTextControlLayer` (`FloatingTextStyleOverride`).
- **Budgeted pooling & shaders**: `VfxBudgetPool` / `GodotVfxService` / `GodotSprite2DPool` (`GodotSprite2DPoolOptions`, `VfxCoordinateSpace`) and `ProceduralVfxTextureFactory`; `GodotVisualShaders` (`UniformNames` / `Uniforms`) for tint/rim/flash, dual-buffer palette FX, stepped 2D normal metallic, portrait glint, 2D atlas instancing, screen-space acrylic blur, and pixel-grid dissolve materials.
- **Zero-SDK layered portraits & workbench**: `PortraitRigParser`, `LayeredMeshDeformer` (with `AuditMeshIntegrity`), `GodotLayeredPortrait2D`, and `VisualWorkbenchSnapshots` A/B comparison slots.

Depends only on `GodotSharp`, `GeWuYou.GFramework.Godot`, and `GeWuYou.GFramework.Gameplay.Common`. Also bundled in `GeWuYou.GFramework.Godot.All`.

[VFX & Game Feel Manual](https://gewuyou.github.io/GFramework/godot/vfx.html) · [Rendering Guide](https://gewuyou.github.io/GFramework/godot/rendering.html) · [Camera & Trauma](https://gewuyou.github.io/GFramework/godot/camera.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.Vfx
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Godot.Vfx.Choreography;

var trauma = new CameraTraumaController();
trauma.AddTrauma(0.6f, reducedMotion: false);
CameraShakeSample sample = trauma.Step(deltaSeconds: 1.0 / 60.0);
// Apply sample.OffsetX, sample.OffsetY, and sample.RotationRadians to your Camera2D.
```
