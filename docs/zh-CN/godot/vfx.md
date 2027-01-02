---
title: "Godot 视觉特效、打击感编排与着色器"
description: "使用独立可选包 GeWuYou.GFramework.Godot.Vfx 接入精灵图集清单、动作节拍编排、靶桩沙盒、局部顿帧、平方创伤震屏、预算化特效池、零 SDK 分层网格立绘、gl_compatibility 着色器与工作台 A/B 快照。"
packages: ["GeWuYou.GFramework.Godot.Vfx", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Gameplay.Common"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["SpriteSheetManifestParser", "SpriteFramesBuilder", "PixelRegionAnimator", "ActChoreography", "ActTimelinePlayer", "ActTargetDummyState", "HitstopController", "CameraTraumaController", "DirectionalKickSpring", "CombatFeelCoordinator", "VfxBudgetPool", "GodotVfxService", "GodotSprite2DPool", "GodotSprite2DPoolOptions", "VfxCoordinateSpace", "GodotBurstVfxInstance", "GodotMultiMesh2DBuffer", "GodotPingPongBlurBuffer", "GodotVisualAssetRegistry", "ProceduralVfxTextureFactory", "FloatingNumberAggregator", "GodotWorldTextOverlay", "FloatingTextStyleOverride", "GodotVisualShaders", "PortraitRigParser", "LayeredMeshDeformer", "GodotLayeredPortrait2D", "VisualWorkbenchSnapshots"]
difficulty: "intermediate"
---

# Godot 视觉特效、打击感编排与着色器 {#overview}

`GeWuYou.GFramework.Godot.Vfx` 是面向 **Godot 4.8 .NET（`net10.0`）** 的独立可选扩展包。它将确定性的特效预算调度、图集与立绘清单解析、网格形变校验、局部顿帧、镜头创伤震动与工作台参数快照保持为纯托管 C# 内核，同时提供薄 Godot 节点与 `gl_compatibility` 着色器适配器：

- **精灵图集清单、区域帧动画与多实例批处理（`GFramework.Godot.Vfx.Sprites`、`GFramework.Godot.Vfx.Rendering`）**：通过 `SpriteSheetManifestParser.Parse` 校验并解析 schema v1 JSON 图集清单，通过 `SpriteFramesBuilder.Build` 以零像素拷贝的 `AtlasTexture` 构建 `SpriteFrames`；`PixelRegionAnimator` 驱动循环/往返/单次图集区域帧并支持脏标记消费与图像增量回写；`GodotMultiMesh2DBuffer` 提供自动倍增容量与零分配批量写入的 2D 多实例缓冲。
- **动作编排、统一打击感与世界飘字（`GFramework.Godot.Vfx.Choreography`、`GFramework.Godot.Vfx.Text`）**：通过 `ActChoreography` 配置前摇/后摇时长（`WindupSeconds`、`RecoverySeconds`）并调用 `GetTimingSummary()` 获取 `ActTimingSummary`；使用 `ActTimelinePlayer` 统一驱动特效/音效/顿帧/震屏节拍；借助 `ActTargetDummyState` 模拟靶桩受击摆动、击退与闪白；`HitstopController` 实现不修改全局 `Engine.TimeScale` 的受击顿帧，`CameraTraumaController` 以确定性平方创伤曲线（`shake = trauma^2`）输出镜头偏移并配合 `DirectionalKickSpring` 实现定向冲击回弹；`CombatFeelCoordinator`（返回 `CombatFeelFrameResult`）将顿帧、震屏缩放、减少动态与反馈密度收敛为单入口帧步进；`FloatingNumberAggregator`（`FloatingTextEntry`、`FloatingTextSnapshot`、零分配 `ForEachActive` / `CopyActiveTo` 与 `FloatingTextStyleOverride`）、`GodotWorldTextOverlay` 与 `GodotWorldTextControlLayer` 提供短时间窗数值合并与世界空间飘字渲染。
- **预算化特效对象池与程序化贴图（`GFramework.Godot.Vfx.Pooling`、`GFramework.Godot.Vfx.Rendering`）**：通过 `VfxBudgetPool`、`GodotVfxService` 与 `GodotSprite2DPool`（`GodotSprite2DPoolOptions`、`VfxCoordinateSpace`）约束全局与同类特效并发数、动态拉长冷却并执行优先级抢占，通过 `ProceduralVfxTextureFactory` 生成程序化贴图，并用 `GodotBurstVfxInstance` 自动管理粒子一次性重放。
- **内置 `gl_compatibility` 着色器（`GFramework.Godot.Vfx.Shaders`）**：通过 `GodotVisualShaders`（搭配类型化 `GodotVisualShaders.UniformNames` / `Uniforms` 常量）快速创建 GPU 阵营/环境染色 + 轮廓边缘光 + 受击闪白、双层 `blend_add` 自发光、三通道遮罩调色板替换、阶梯 2D 法线金属高光（含 `clay_mode` 灰模体积调试开关）、1D 调色板重映射 + 加法自发光双通道特效以及分层立绘扫光材质。
- **零 SDK 分层网格立绘（`GFramework.Godot.Vfx.Portraits`）**：通过 `PortraitRigParser.Parse` 解析 schema v1 分层立绘清单，使用 `LayeredMeshDeformer` 进行纯托管网格细分、形变与拓扑完整性审计，并通过 `GodotLayeredPortrait2D`（`Control`）在场景中渲染与推进动画。
- **视效工作台快照（`GFramework.Godot.Vfx.Preview`）**：使用 `VisualWorkbenchSnapshots` 管理工作台参数默认值、A/B 对比槽位、重置操作与差异行导出。

## 安装

```bash
dotnet add package GeWuYou.GFramework.Godot.Vfx
```

## 动作编排、顿帧、镜头震动与靶桩沙盒

`ActChoreography` 支持声明 `WindupSeconds`（前摇）与 `RecoverySeconds`（后摇），并通过 `GetTimingSummary()` 生成 `ActTimingSummary` 以便在编辑器或测试中断言节奏窗口。调试打击反馈时，可搭配 `ActTargetDummyState`（`ApplyHit`、`Step`、`Reset`）输出 `SwayRadians`、`KnockbackOffset` 与 `FlashAmount` 驱动靶桩节点：

```csharp
using GFramework.Godot.Vfx.Choreography;

var act = new ActChoreography
{
    ActId = "heavy_strike",
    DurationSeconds = 0.35d,
    WindupSeconds = 0.14d,
    RecoverySeconds = 0.12d,
    Beats =
    [
        new ActHitBeat(0.0d, VfxCueId: "windup_glow"),
        new ActHitBeat(0.14d, VfxCueId: "impact_burst", AudioCueId: "HeavyHit", HitstopSeconds: 0.045d, Trauma: 0.55f),
    ],
};

ActTimingSummary summary = act.GetTimingSummary();

var timeline = new ActTimelinePlayer();
var hitstop = new HitstopController();
var trauma = new CameraTraumaController();
var dummy = new ActTargetDummyState();

timeline.Start(act);
var step = hitstop.Step(delta);
timeline.Advance(step.ScaledDeltaSeconds, beat =>
{
    hitstop.Request(beat.HitstopSeconds, reducedMotion: reducedMotion);
    trauma.AddTrauma(beat.Trauma, reducedMotion: reducedMotion);
    if (beat.Trauma > 0f)
    {
        dummy.ApplyHit(beat.Trauma, reducedMotion: reducedMotion);
    }
});

var shake = trauma.Step(delta);
dummy.Step(step.ScaledDeltaSeconds);
// 使用 dummy.SwayRadians、dummy.KnockbackOffset 与 dummy.FlashAmount 驱动靶桩表现；重置时调用 dummy.Reset()
```

## 预算化特效池与 `gl_compatibility` 着色器

`GodotVisualShaders` 提供的全部材质均兼容 `gl_compatibility` 渲染后端：

- `CreateEntityTintRimFlashMaterial()`：GPU 阵营/环境染色、轮廓边缘光与受击闪白。
- `CreateDualLayerGlowMaterial()`：双层 `blend_add` 自发光。
- `CreatePaletteMaskMaterial()`：RGB 三通道遮罩调色板替换。
- `CreateSteppedNormalMetallicMaterial()`：阶梯 2D 法线贴图漫反射、金属高光，以及用于检验体积明暗关系的 `clay_mode` 灰模调试开关。
- `CreateDualBufferPaletteFxMaterial()`：面向像素或程序化特效的 1D 调色板渐变重映射与加法自发光双通道材质。
- `CreatePortraitGlintMaterial()`：面向分层立绘的冷暖自适应扫光高光材质。
- `CreateAtlas2DInstancedMaterial()`：基于 `INSTANCE_CUSTOM` 的二维 `(col, row)` 图集实例化材质，支持单实例水平镜像、受击闪白、`uv_flip_y` 与去饱和。
- `CreateScreenSpaceAcrylicBlurMaterial()`：基于单层 `hint_screen_texture` 的屏幕空间 Kawase 亚克力磨砂模糊，支持圆角矩形 SDF 裁切与细边框高光。
- `CreatePixelGridDissolveMaterial()`：严格锁定 `1.0 / TEXTURE_PIXEL_SIZE` 纹素网格的硬边像素溶解，支持整数 `pixel_block_size`、方向性消散与 `region_uv_rect` 图集子区域。

上述材质可与 **`GodotPingPongBlurBuffer`**（双 `SubViewport` 乒乓 Kawase 模糊缓冲，内置纯托管尺寸/通道调度与零 RID 泄漏 `Dispose()`）及 **`GodotVisualAssetRegistry<TAsset>`**（线程安全视觉资源缓存，支持路径别名、缺失回退占位、有界 LRU 淘汰与所有权安全释放）组合使用。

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
var normalMetallicMaterial = GodotVisualShaders.CreateSteppedNormalMetallicMaterial();
var dualBufferFxMaterial = GodotVisualShaders.CreateDualBufferPaletteFxMaterial();
var portraitGlintMaterial = GodotVisualShaders.CreatePortraitGlintMaterial();
```

## 零 SDK 分层网格立绘

`GFramework.Godot.Vfx.Portraits` 在不引入第三方 Live2D/Spine 运行时的前提下提供分层网格立绘能力：

- **`PortraitRigParser.Parse(string json)`**：解析 schema v1 JSON 清单为 `PortraitRigSpec`，支持形变模式 `PortraitDeformMode`（`Rigid`、`Linear`、`StrandFlow`、`SplineFlow`）与图层类型 `PortraitLayerKind`（`Background`、`Part`、`Blink`、`Glow`）。
- **`LayeredMeshDeformer`**：纯托管网格细分、顶点形变、眨眼与呼吸脉冲求值内核；提供 `AuditMeshIntegrity(layer, phases, cols, rows)` 检查零翻转三角形与边长拉伸上限，并提供 `EvaluatePointDisplacementPx(...)` 在无头测试中量化指定采样点的像素位移。
- **`GodotLayeredPortrait2D`**：继承 `Control` 的立绘宿主节点，通过 `Configure(PortraitRigSpec spec, IReadOnlyDictionary<string, Texture2D> textures)` 装配规格与贴图，支持 `ReducedMotion`、`ShowStaticMaster`、`Paused`、`Phase` 与 `Advance(double deltaSeconds)`。

```csharp
using System.Collections.Generic;
using GFramework.Godot.Vfx.Portraits;
using Godot;

PortraitRigSpec rigSpec = PortraitRigParser.Parse(rigJson);

var portrait = new GodotLayeredPortrait2D
{
    ReducedMotion = reducedMotion,
    ShowStaticMaster = false,
    Paused = false,
};
portrait.Configure(rigSpec, textures);

// 加入场景树后，GodotLayeredPortrait2D._Process 会自动推进播放；
// 如需在预览工具中进行确定性手动步进，请先关闭自动 _Process：
portrait.SetProcess(false);
portrait.Advance(delta);
var currentPhase = portrait.Phase;
```

## 飘字密度治理与打击感开关 {#floating-text-and-feel}

- **`FloatingNumberAggregator` & `GodotWorldTextOverlay`**：配置 `MaxPerTarget`、`MaxPerSpatialCluster`（配合 `SpatialClusterRadiusPx`）与确定性黄金角径向分离 `RadialSeparationPx`，即使在高频合并命中下也能保持飘字清晰不重叠；热路径渲染可通过值类型 `FloatingTextSnapshot` 搭配 `ForEachActive`（内置重入修改守卫）与 `CopyActiveTo(Span<FloatingTextSnapshot>)` 实现稳态零分配读取；在 `GodotWorldTextOverlay` 上开启 `UseScreenSpaceProjection = true` 可将飘字投影到 1:1 整像素屏幕空间避免缩放发糊，开启 `DrawOutline = true` 可绘制 4 向高对比描边。
- **`CombatFeelCoordinator`**：可通过 `HitstopEnabled = false` 独立关闭顿帧而保留震屏，在 `TriggerImpact(..., maxTraumaCap: 0.45f)` 中为轻微受击指定创伤上限（不会推高超限也不会削弱已有更高创伤），通过 `RequestImmediateKick(...)` 注入零帧延迟方向性位移回弹，并通过 `DensityAttenuationCurve` 自定义高密衰减曲线。

## 视效工作台快照

`GFramework.Godot.Vfx.Preview.VisualWorkbenchSnapshots` 为独立预览场景与参数调优工具提供纯托管 A/B 快照对比与差异导出：

```csharp
using GFramework.Godot.Vfx.Preview;

var snapshots = new VisualWorkbenchSnapshots();
snapshots.RegisterDefault("rim_strength", 0.35f);
snapshots.RegisterDefault("flash_amount", 0.0f);

snapshots.SaveSlotA();

snapshots.SetValue("rim_strength", 0.72f);
snapshots.SaveSlotB();

snapshots.ToggleAB();
var diffLines = snapshots.ExportDiffLines();
snapshots.ResetToDefaults();
```

## 相关主题

- [Godot 音频服务与程序化音效](./audio.md)：将 `ActHitBeat.AudioCueId` 与 `GodotAudioService`、`FeedbackDensityGovernor` 联动。
- [复用 Godot 节点](./pool.md)：了解通用 Godot 节点对象池模式。
