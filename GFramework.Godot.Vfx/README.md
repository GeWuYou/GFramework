# GFramework.Godot.Vfx

`GeWuYou.GFramework.Godot.Vfx` 是面向 Godot 4.8 .NET（`net10.0`）的独立可选视觉特效、打击感编排、零 SDK 分层立绘与着色器适配包。

## 中文简介

该包将纯托管可测试的视效规则内核与薄 Godot 节点适配器清晰分离，仅依赖 `GodotSharp`、`GFramework.Godot` 与 `GFramework.Gameplay.Common`，不引入任何源码生成器或分析器依赖：

- **精灵图集清单、区域帧动画与批处理（`GFramework.Godot.Vfx.Sprites`、`GFramework.Godot.Vfx.Rendering`）**：`SpriteSheetSpec` / `SpriteSheetManifestParser` 负责 schema v1 图集 JSON 解析与网格校验，`SpriteFramesBuilder` 基于 `AtlasTexture` 零像素拷贝构建 `SpriteFrames`；`PixelRegionAnimator` 提供循环/往返/单次图集帧步进与脏标记消费；`GodotMultiMesh2DBuffer` 提供自动扩容的 2D 批量实例缓冲。
- **动作演出编排、统一打击感、飘字与靶桩沙盒（`GFramework.Godot.Vfx.Choreography`、`GFramework.Godot.Vfx.Text`）**：`ActChoreography` 支持前摇/后摇时长（`WindupSeconds`、`RecoverySeconds`）与 `GetTimingSummary()`（`ActTimingSummary`）；`ActTimelinePlayer` 统一编排视听节拍；`ActTargetDummyState` 提供纯托管靶桩受击反馈状态（`ApplyHit`、`Step`、`Reset` 与 `SwayRadians`、`KnockbackOffset`、`FlashAmount`）；`HitstopController` 提供不修改全局 `Engine.TimeScale` 的局部顿帧；`CameraTraumaController` 提供平方曲线确定性镜头震动并支持无障碍减少动态模式；`CombatFeelCoordinator`（`CombatFeelFrameResult`）统一协调顿帧、震屏缩放与密度调节；`FloatingNumberAggregator`（`FloatingTextEntry`）与 `GodotWorldTextOverlay` 提供短时间窗数值合并与世界飘字渲染。
- **预算化特效池（`GFramework.Godot.Vfx.Pooling`）**：`VfxBudgetPool` 提供全局并发上限、同类上限、高密动态冷却拉长与优先级抢占；`GodotVfxService` 复用 `GodotVfxInstance` 与 `GodotBurstVfxInstance` 避免高频节点创建销毁抖动。
- **`gl_compatibility` 着色器工厂（`GFramework.Godot.Vfx.Shaders`）**：`GodotVisualShaders` 内置 GPU 阵营/环境染色 + 轮廓边缘光 + 受击闪白、双层 `blend_add` 自发光、三通道遮罩调色板替换、阶梯 2D 法线漫反射 + 金属高光 + `clay_mode` 灰模体积调试开关（`CreateSteppedNormalMetallicMaterial`）、1D 调色板重映射 + 加法自发光双通道像素/程序化特效（`CreateDualBufferPaletteFxMaterial`）以及冷暖自适应扫光立绘高光（`CreatePortraitGlintMaterial`）。
- **零 SDK 分层网格立绘（`GFramework.Godot.Vfx.Portraits`）**：`PortraitRigParser.Parse` 解析 schema v1 分层立绘配置（`PortraitDeformMode`：`Rigid`、`Linear`、`StrandFlow`、`SplineFlow`；`PortraitLayerKind`：`Background`、`Part`、`Blink`、`Glow`）；`LayeredMeshDeformer` 提供纯托管网格细分、顶点形变、眨眼/脉冲求值、`AuditMeshIntegrity` 零翻转三角形与边长拉伸守卫以及 `EvaluatePointDisplacementPx`；`GodotLayeredPortrait2D` 作为 Godot `Control` 节点提供纹理配置、减少动态与确定性推进。
- **视效工作台快照（`GFramework.Godot.Vfx.Preview`）**：`VisualWorkbenchSnapshots` 提供参数默认值注册、实时修改、A/B 对比槽位保存与切换、重置默认值及差异行导出。

## English Overview

`GeWuYou.GFramework.Godot.Vfx` is an opt-in Godot 4.8 .NET (`net10.0`) visual-effects, game-feel choreography, zero-SDK layered portrait, and shader package separating pure-managed deterministic cores from thin Godot adapters:

- **Sprite-sheet manifests, region animation & batching (`Sprites`, `Rendering`)**: `SpriteSheetManifestParser` validates schema v1 JSON specs; `SpriteFramesBuilder` slices `AtlasTexture` frames without CPU pixel copying; `PixelRegionAnimator` drives loop/ping-pong/one-shot atlas frames with dirty tracking; `GodotMultiMesh2DBuffer` batches 2D instances with automatic power-of-two capacity growth.
- **Choreography, unified game feel, floating text & target dummy (`Choreography`, `Text`)**: `ActChoreography` exposes `WindupSeconds`, `RecoverySeconds`, and `GetTimingSummary()` (`ActTimingSummary`); `ActTimelinePlayer` drives synchronized beats; `ActTargetDummyState` models deterministic dummy hit reactions (`ApplyHit`, `Step`, `Reset`, `SwayRadians`, `KnockbackOffset`, `FlashAmount`); `HitstopController` handles non-global hitstop; `CameraTraumaController` delivers quadratic deterministic screen shake with reduced-motion support; `CombatFeelCoordinator` (`CombatFeelFrameResult`) coordinates hitstop, shake scaling, reduced motion, and density throttling; `FloatingNumberAggregator` (`FloatingTextEntry`) and `GodotWorldTextOverlay` aggregate and render world-space combat text.
- **Budgeted VFX pooling (`Pooling`)**: `VfxBudgetPool` enforces global/per-effect concurrency, density-scaled cooldowns, and priority preemption; `GodotVfxService` pools `GodotVfxInstance` and `GodotBurstVfxInstance` nodes.
- **`gl_compatibility` shaders (`Shaders`)**: `GodotVisualShaders` ships embedded GPU tint/rim/flash, dual-layer `blend_add` glow, RGB palette-mask swap, stepped 2D normal-map diffuse + metallic specular with `clay_mode` gray-clay volume debugging (`CreateSteppedNormalMetallicMaterial`), 1D palette-ramp + additive glow dual-buffer FX (`CreateDualBufferPaletteFxMaterial`), and warm/cool adaptive portrait glint (`CreatePortraitGlintMaterial`).
- **Zero-SDK layered mesh portraits (`Portraits`)**: `PortraitRigParser.Parse` parses schema v1 portrait rigs (`PortraitDeformMode`: `Rigid`, `Linear`, `StrandFlow`, `SplineFlow`; `PortraitLayerKind`: `Background`, `Part`, `Blink`, `Glow`); `LayeredMeshDeformer` provides pure-managed mesh subdivision, vertex/blink/pulse evaluation, `AuditMeshIntegrity`, and `EvaluatePointDisplacementPx`; `GodotLayeredPortrait2D` (`Control`) renders rigs with reduced-motion, static master, pause, and deterministic stepping controls.
- **Visual workbench snapshots (`Preview`)**: `VisualWorkbenchSnapshots` manages parameter defaults, live edits, A/B comparison slots (`SaveSlotA`, `SaveSlotB`, `ToggleAB`), default resets, and diff-line export.

## Installation

```bash
dotnet add package GeWuYou.GFramework.Godot.Vfx
```

## Documentation

- [Godot VFX, Choreography & Shaders (EN)](https://gewuyou.github.io/GFramework/godot/vfx)
- [Godot 视觉特效、打击感编排与着色器（中文）](https://gewuyou.github.io/GFramework/zh-CN/godot/vfx)
