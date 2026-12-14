---
title: "Godot 视觉特效、打击感编排与着色器"
description: "使用独立可选包 GeWuYou.GFramework.Godot.Vfx 接入精灵图集清单、动作节拍编排、局部顿帧、平方创伤震屏、预算化特效池与 gl_compatibility 着色器。"
packages: ["GeWuYou.GFramework.Godot.Vfx", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Gameplay.Common"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["SpriteSheetManifestParser", "SpriteFramesBuilder", "ActTimelinePlayer", "HitstopController", "CameraTraumaController", "VfxBudgetPool", "GodotVfxService", "GodotVisualShaders"]
difficulty: "intermediate"
---

# Godot 视觉特效、打击感编排与着色器 {#overview}

`GeWuYou.GFramework.Godot.Vfx` 是面向 **Godot 4.8 .NET（`net10.0`）** 的独立可选扩展包。它将确定性的特效预算调度、图集清单解析、局部顿帧与镜头创伤震动保持为纯托管 C# 内核，同时提供薄 Godot 节点与 `gl_compatibility` 着色器适配器：

- **精灵图集清单与切片（`GFramework.Godot.Vfx.Sprites`）**：通过 `SpriteSheetManifestParser.Parse` 校验并解析 schema v1 JSON 图集清单，通过 `SpriteFramesBuilder.Build` 以零像素拷贝的 `AtlasTexture` 构建 `SpriteFrames`。
- **动作编排与打击感（`GFramework.Godot.Vfx.Choreography`）**：使用 `ActTimelinePlayer` 统一驱动特效/音效/顿帧/震屏节拍，`HitstopController` 实现不修改全局 `Engine.TimeScale` 的受击顿帧，`CameraTraumaController` 以确定性平方创伤曲线（`shake = trauma^2`）输出镜头偏移并兼容减少动态模式。
- **预算化特效对象池（`GFramework.Godot.Vfx.Pooling`）**：通过 `VfxBudgetPool` 与 `GodotVfxService` 约束全局与同类特效并发数、随拥挤度动态拉长冷却并执行优先级抢占。
- **内置 `gl_compatibility` 着色器（`GFramework.Godot.Vfx.Shaders`）**：通过 `GodotVisualShaders` 快速创建 GPU 阵营/环境染色 + 轮廓边缘光 + 受击闪白、双层 `blend_add` 自发光以及三通道遮罩调色板替换材质。

## 安装

```bash
dotnet add package GeWuYou.GFramework.Godot.Vfx
```

## 动作编排、顿帧与镜头震动

```csharp
using GFramework.Godot.Vfx.Choreography;

var act = new ActChoreography
{
    ActId = "heavy_strike",
    DurationSeconds = 0.35d,
    Beats =
    [
        new ActHitBeat(0.0d, VfxCueId: "windup_glow"),
        new ActHitBeat(0.14d, VfxCueId: "impact_burst", AudioCueId: "HeavyHit", HitstopSeconds: 0.045d, Trauma: 0.55f),
    ],
};

var timeline = new ActTimelinePlayer();
var hitstop = new HitstopController();
var trauma = new CameraTraumaController();

timeline.Start(act);
var step = hitstop.Step(delta);
timeline.Advance(step.ScaledDeltaSeconds, beat =>
{
    hitstop.Request(beat.HitstopSeconds, reducedMotion: reducedMotion);
    trauma.AddTrauma(beat.Trauma, reducedMotion: reducedMotion);
});
var shake = trauma.Step(delta);
```

## 预算化特效池与 `gl_compatibility` 着色器

```csharp
using GFramework.Godot.Vfx.Pooling;
using GFramework.Godot.Vfx.Shaders;

vfxService.RegisterEffect(
    new VfxEffectPolicy
    {
        EffectId = "impact_burst",
        MaxConcurrent = 6,
        MinIntervalMsec = 30UL,
        Priority = 2,
        DefaultDurationSeconds = 0.35f,
    },
    () => new ImpactBurstVfxInstance());

vfxService.TrySpawn(new VfxSpawnRequest("impact_burst", worldPos.X, worldPos.Y, Scale: 1.1f));

var entityMaterial = GodotVisualShaders.CreateEntityTintRimFlashMaterial();
var glowMaterial = GodotVisualShaders.CreateDualLayerGlowMaterial();
```

## 相关主题

- [Godot 音频服务与程序化音效](./audio.md)：将 `ActHitBeat.AudioCueId` 与 `GodotAudioService`、`FeedbackDensityGovernor` 联动。
- [复用 Godot 节点](./pool.md)：了解通用 Godot 节点对象池模式。
