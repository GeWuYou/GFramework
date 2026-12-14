# GFramework.Godot.Vfx

`GeWuYou.GFramework.Godot.Vfx` 是面向 Godot 4.8 .NET（`net10.0`）的独立可选视觉特效、打击感编排与着色器适配包。

## 中文简介

该包将纯托管可测试的视效规则内核与薄 Godot 节点适配器清晰分离，仅依赖 `GodotSharp`、`GFramework.Godot` 与 `GFramework.Gameplay.Common`，不引入任何源码生成器或分析器依赖：

- **精灵图集清单与切片（`GFramework.Godot.Vfx.Sprites`）**：`SpriteSheetSpec` / `SpriteSheetManifestParser` 负责 schema v1 图集 JSON 解析与网格校验，`SpriteFramesBuilder` 基于 `AtlasTexture` 零像素拷贝构建 `SpriteFrames`。
- **动作演出编排与打击感（`GFramework.Godot.Vfx.Choreography`）**：`ActChoreography` / `ActTimelinePlayer` 统一编排视听节拍；`HitstopController` 提供不修改全局 `Engine.TimeScale` 的局部顿帧；`CameraTraumaController` 提供平方曲线确定性镜头震动并支持无障碍减少动态模式。
- **预算化特效池（`GFramework.Godot.Vfx.Pooling`）**：`VfxBudgetPool` 提供全局并发上限、同类上限、高密动态冷却拉长与优先级抢占；`GodotVfxService` 复用 `GodotVfxInstance` 避免高频节点创建销毁抖动。
- **`gl_compatibility` 着色器工厂（`GFramework.Godot.Vfx.Shaders`）**：`GodotVisualShaders` 内置 GPU 阵营/环境染色 + 轮廓边缘光 + 受击闪白、双层 `blend_add` 自发光以及三通道遮罩调色板替换着色器。

## English Overview

`GeWuYou.GFramework.Godot.Vfx` is an opt-in Godot 4.8 .NET (`net10.0`) visual-effects, game-feel choreography, and shader package separating pure-managed deterministic cores from thin Godot adapters:

- **Sprite-sheet manifests (`Sprites`)**: `SpriteSheetManifestParser` validates schema v1 JSON specs; `SpriteFramesBuilder` slices `AtlasTexture` frames without CPU pixel copying.
- **Choreography & game feel (`Choreography`)**: `ActTimelinePlayer`, non-global `HitstopController`, and quadratic deterministic `CameraTraumaController` with reduced-motion support.
- **Budgeted VFX pooling (`Pooling`)**: `VfxBudgetPool` enforces global/per-effect concurrency, density-scaled cooldowns, and priority preemption; `GodotVfxService` pools `GodotVfxInstance` nodes.
- **`gl_compatibility` shaders (`Shaders`)**: `GodotVisualShaders` ships embedded GPU tint/rim/flash, dual-layer `blend_add` glow, and RGB palette-mask swap shaders.

## Installation

```bash
dotnet add package GeWuYou.GFramework.Godot.Vfx
```

## Documentation

- [Godot VFX, Choreography & Shaders (EN)](https://gewuyou.github.io/GFramework/godot/vfx)
- [Godot 视觉特效、打击感编排与着色器（中文）](https://gewuyou.github.io/GFramework/zh-CN/godot/vfx)
