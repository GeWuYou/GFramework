---
title: "Godot 相机与镜头震动"
description: "用 GodotTopDownCamera2D 构建支持光标锚点缩放、边界夹取、平滑运镜与可重绑平移的 2D 策略镜头，并与 CameraTraumaController、CombatFeelCoordinator 及无障碍设置无缝联动。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Vfx", "GeWuYou.GFramework.Game.Abstractions"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotTopDownCamera2D", "GodotTopDownCameraOptions", "CameraTraumaController", "CameraTraumaOptions", "CameraShakeSample", "CombatFeelCoordinator", "GodotAccessibilitySettings", "AccessibilitySettings"]
difficulty: "intermediate"
---

# Godot 相机与镜头震动 {#overview}

写一个能动的 `Camera2D` 只要十行代码，但想把 2D 相机打磨到“玩家完全感觉不到别扭”，你会很快撞上一连串细节坑：

- 中键或右键拖地图时，鼠标滑到 HUD 按钮上方松开，`MouseButton` 抬起事件被 UI 吃掉了，相机拖拽就此卡死；
- 鼠标停在背包列表上滚滚轮想翻页，结果背景大地图跟着一起缩放；
- 滚轮缩进时永远朝屏幕正中心拉近，而不是朝鼠标正指着的单位拉近；
- 受击时简单给 `Position` 加随机偏移，不仅把世界边界夹取打穿，还让对晕动敏感的玩家头晕不适。

GFramework 把这一整套细节拆成两个职责干净的积木：`GFramework.Godot.Camera` 里的 **`GodotTopDownCamera2D`** 负责俯视 2D 运镜、缩放、边缘滚动与边界约束；`GFramework.Godot.Vfx.Choreography` 里的 **`CameraTraumaController`** 与 **`CombatFeelCoordinator`** 负责确定性平方创伤震屏，并原生尊重玩家的 `ScreenShakeScale` 与 `ReducedMotion` 无障碍设置。

## 何时使用与何时不要使用 {#when-to-use}

- **适合使用**：俯视 2D 策略、城建、战术战棋、ARPG/Roguelite 大地图探索（使用 `GodotTopDownCamera2D`），以及任何需要“打击感有层次、支持无障碍衰减且可单元测试”的 2D 镜头震动（使用 `CameraTraumaController` / `CombatFeelCoordinator`）。
- **不要过度使用**：
  - 如果你在做横版平台跳跃的刚体角色紧跟镜头（带前瞻偏移、平台吸附与死区窗口），直接使用 Godot 原生 `Camera2D` 的 `Limit*` 与 `Drag*` 属性（或自定义横版跟随脚本）即可，无需强套俯视策略相机，但你依然可以单独复用 `CameraTraumaController` 来驱动 `Camera2D.Offset` 与 `Rotation`。
  - 3D 自由轨道镜头应基于 `Camera3D` 编写，同样可以只复用纯托管的 `CameraTraumaController`。

## 俯视 2D 策略相机（`GodotTopDownCamera2D`） {#top-down-camera}

`GodotTopDownCamera2D` 继承自 `Camera2D`，开箱整合了滚轮缩放、中键/右键拖拽（区分右键短按与超过 `RightDragThresholdPx` 的拖拽）、方向键或可重绑动作平移、窗口焦点感知的边缘滚动、随地图跨度自适应的最小缩放倍率、世界边界夹取和平滑运镜。

```csharp
using GFramework.Godot.Camera;
using Godot;

public partial class BattleMapHost : Node2D
{
    private GodotTopDownCamera2D _camera = null!;

    public override void _Ready()
    {
        _camera = new GodotTopDownCamera2D
        {
            IgnoreRotation = false, // 需要旋转微震动时设为 false
            Options = new GodotTopDownCameraOptions
            {
                DefaultMinZoom = 0.50f,
                AbsoluteMinZoom = 0.25f,
                MaxZoom = 2.0f,
                DefaultFrameZoom = 1.25f,
                BoundsPaddingPx = 140f,
                ZoomTowardCursor = true,
                IgnoreWheelOverGui = true,
                PanUpAction = "cam_up",
                PanDownAction = "cam_down",
                PanLeftAction = "cam_left",
                PanRightAction = "cam_right",
            },
        };
        AddChild(_camera);

        // 初始化地图边界与出生聚焦点
        var mapBounds = new Rect2(0f, 0f, 3200f, 2400f);
        _camera.FrameMap(mapBounds, focusWorld: new Vector2(1600f, 1200f), initialZoom: 1.1f);
    }

    public void FocusObjective(Vector2 objectiveWorldPos)
    {
        // 平滑运镜并轻微拉近；玩家手动拖拽或按方向键会自动取消该补间
        _camera.SmoothMoveAndZoom(objectiveWorldPos, targetZoom: 1.45f, durationSeconds: 0.45f);
    }
}
```

### 常用控制能力一览 {#camera-capabilities}

| 场景需求 | 对应方法 / 属性 | 说明 |
| --- | --- | --- |
| 初始化或切换关卡地图 | `FrameMap(worldBounds, focusWorld, initialZoom)` | 按世界跨度重算 `CurrentMinZoom`，定位并夹取到边界。 |
| 地图动态扩展（不重置玩家当前视角） | `UpdateWorldBounds(newBounds)` | 更新边界与最小缩放下限，保留当前位置与缩放。 |
| 剧情聚焦 / 跳回基地 | `SmoothPanToWorld(pos, duration)` / `SmoothMoveAndZoom(pos, zoom, duration)` / `CenterAtWorld(pos, edgePanCooldownSeconds)` | 平滑补间会在玩家手动操作时自动 `CancelSmoothPan()`；瞬移跳转可附加边缘滚动冷却防止指针停在屏边导致立即漂移。 |
| 诊断与测试只读探测 | `PanSpeedScale`、`ZoomSpeedScale`、`IsInputBlocked`、`IsDragging`、`EdgePanCooldownRemaining`、`HasSmoothPanTween` | 无需破坏封装即可在调试面板或自动化测试中观测相机状态。 |
| 打开模态框或取消在途拖拽 | `SetInputBlocked(true)` / `CancelDrag()` | 阻塞全部相机输入，或在切换工具/脚本接管时显式取消在途拖拽、释放卡住的键盘平移动作并归零边缘滚动坡道。 |
| 可选目标平滑跟随 | `SetFollowTarget(node, offset)` / `SetFollowWorldPosition(pos, offset)` / `ClearFollowTarget()` | 按 `FollowSmoothSpeed`、`FollowDeadzonePx` 追踪节点或 ECS 世界坐标，支持 `CancelFollowOnManualPan` 手动平移自动解除。 |
| 常驻 HUD 侧边栏边距补偿 | `SetHudMargins(l, t, r, b)` / `CenterAtWorldWithHudCompensation(pos)` / `SmoothPanToWorldWithHudCompensation(pos)` | 将聚焦点精准置于无遮挡视口中心，并按 `margin / zoom` 扩展边界夹取范围。 |
| 无头测试坐标注入 | `SetHeadlessCoordinateOverride(viewportSize, mousePos)` / `ClearHeadlessCoordinateOverride()` | 在 `--headless` 自动化测试中确定性注入视口尺寸与鼠标屏幕坐标，驱动边缘滚动与视口矩形验证。 |
| 鼠标悬停在 HUD 上时防误触 | `EdgePanSuppressed = true` 与 `Options.IgnoreWheelOverGui = true` | 分别抑制屏幕边缘滚动与滚轮穿透阻断型 GUI（`MouseFilter.Stop`）；非限窗模式下还会自动校对原生窗口指针矩形与物理按键状态，防止漏收抬起/移出事件导致持续漂移。 |
| 玩家灵敏度设置 | `SetSpeedScales(panScale, zoomScale)` | 自动钳制到 `[0.5, 2.0]`。 |
| 视锥裁剪 / 小地图视野框 | `GetVisibleWorldRect()` | 返回当前缩放下相机在世界坐标系中的可见矩形。 |

::: tip 纯 C# 可测数学核心
`GodotTopDownCamera2D` 将核心几何与状态推进抽成了纯静态方法：`ComputeCursorAnchoredZoomPosition`、`ComputeMinZoomForExtent`、`ClampPosition`、`ClampPositionWithHudMargins`、`ComputeHudCompensatedCameraPosition`、`StepFollowPosition`、`ComputeEdgePanVector` 与 `StepDeterministicFrameWithFollowAndHud`。你可以在无 Godot 运行时的单元测试中直接验证这些几何不变量。
:::

## 平方创伤镜头震动（`CameraTraumaController`） {#camera-trauma}

直接用 `Random.NextSingle()` 震屏容易出现两类问题：高频跳变刺眼，且连续受击时振幅线性叠加失控。`GFramework.Godot.Vfx.Choreography.CameraTraumaController` 采用业界经典的**平方创伤曲线**（`shake = trauma^2`）：

- 每次受击通过 `AddTrauma(amount, reducedMotion, densityScale)` 往 `[0, 1]` 区间叠加创伤值；
- 实际位移与倾角按 `trauma^2` 缩放，使得轻击有克制的质感、重击有爆发力，且尾段自然柔滑收束；
- 内部用多频无理数谐波采样生成确定性 `CameraShakeSample(OffsetX, OffsetY, RotationRadians, Trauma)`，不依赖随机数状态，回放与测试完全可复现。

```csharp
using GFramework.Godot.Camera;
using GFramework.Godot.Vfx.Choreography;
using Godot;

public sealed class CameraShakeDriver
{
    private readonly CameraTraumaController _trauma = new(new CameraTraumaOptions
    {
        MaxOffsetX = 14f,
        MaxOffsetY = 12f,
        MaxRotationRadians = 0.025f,
        DecayPerSecond = 2.4f,
        ReducedMotionScale = 0.2f,
        FrequencyHz = 22f,
    });

    public void OnExplosion(float intensity, bool reducedMotion)
    {
        _trauma.AddTrauma(intensity, reducedMotion: reducedMotion);
    }

    public void UpdateCamera(GodotTopDownCamera2D camera, double delta, float screenShakeScale)
    {
        var sample = _trauma.Step(delta);
        var scale = Math.Clamp(screenShakeScale, 0f, 1f);

        // 震动只写入 Camera2D.Offset 与 Rotation，绝不污染相机世界 Position 与边界夹取
        camera.ApplyShake(
            new Vector2(sample.OffsetX * scale, sample.OffsetY * scale),
            sample.RotationRadians * scale);
    }
}
```

## 联动无障碍设置与打击感协调器 {#accessibility-and-feel}

在正式发布的游戏里，你应该允许玩家在设置页独立调节 **`AccessibilitySettings.ScreenShakeScale`（`0..1`）** 或开启 **`AccessibilitySettings.ReducedMotion`**。把 `GodotAccessibilitySettings`、`CombatFeelCoordinator` 和 `GodotTopDownCamera2D` 串在一起，只需要一个清晰的数据流：

```mermaid
flowchart LR
    Settings["AccessibilitySettings (ReducedMotion / ScreenShakeScale)"] --> Applier["GodotAccessibilitySettings (onApplied 回调)"]
    Applier --> Coordinator["CombatFeelCoordinator (Hitstop + CameraTrauma + Density)"]
    Combat["战斗受击事件 TriggerImpact(...)"] --> Coordinator
    Coordinator -- "Step(unscaledDelta, activeEntities)" --> Sample["CombatFeelFrameResult.CameraShake"]
    Sample --> Camera["GodotTopDownCamera2D.ApplyShake(offset, rotation)"]
```

```csharp
using GFramework.Game.Abstractions.Setting;
using GFramework.Godot.Camera;
using GFramework.Godot.Setting;
using GFramework.Godot.Vfx.Choreography;
using Godot;

public sealed class BattleCameraFeelBridge
{
    private readonly CombatFeelCoordinator _feel = new();

    public GodotAccessibilitySettings CreateAccessibilityApplier(ISettingsModel settingsModel)
    {
        // 每次玩家修改或重置无障碍设置时，同步全局 ReducedMotion 与震屏倍率
        return new GodotAccessibilitySettings(settingsModel, settings =>
        {
            _feel.ReducedMotion = settings.ReducedMotion;
            _feel.ScreenShakeScale = settings.ScreenShakeScale;
        });
    }

    public void OnHeavyHit(float trauma = 0.45f, double hitstopSeconds = 0.045)
    {
        _feel.TriggerImpact(traumaAmount: trauma, hitstopSeconds: hitstopSeconds);
    }

    public double StepAndApply(GodotTopDownCamera2D camera, double unscaledDelta, int activeEntities)
    {
        var frame = _feel.Step(unscaledDelta, activeEntities);
        var shake = frame.CameraShake;
        camera.ApplyShake(new Vector2(shake.OffsetX, shake.OffsetY), shake.RotationRadians);

        // 返回经局部顿帧缩放后的战斗逻辑步长（游戏 UI 与相机继续使用 unscaledDelta）
        return frame.ScaledDeltaSeconds;
    }
}
```

当屏幕里同时爆发大量受击时，`CombatFeelCoordinator` 还会基于内置的 `FeedbackDensityGovernor` 自动柔和压低单次新增创伤（默认 `densityScale` 在 `[0.25, 1.0]` 之间，也可通过 `DensityAttenuationCurve` 注入自定义衰减曲线），防止高密混战时画面持续剧烈抖动到无法辨认战况。若需要受击当帧零延迟的方向性镜头顿推，可调用 `RequestImmediateKick(dirX, dirY, displacementPixels)` 注入瞬时像素位移并按临界阻尼无超调复位。

## 常见踩坑 {#pitfalls}

1. **直接把震动偏移加到 `Camera2D.Position` 上**：这样每帧都会破坏玩家平移与 `ClampPosition` 边界状态，甚至让相机在震动结束后“漂移”几像素。始终通过 `camera.ApplyShake(...)` / `camera.ApplyShakeOffset(...)` 写入 `Offset` 与 `Rotation`。
2. **传了 `RotationRadians` 却看不到倾角震动**：Godot `Camera2D` 默认 `IgnoreRotation = true`。如果你希望震屏包含轻微画面倾斜，需在节点或检视器中把 `IgnoreRotation` 设为 `false`；若不需要倾角震动，直接调用 `ApplyShakeOffset` 或把 `CameraTraumaOptions.MaxRotationRadians` 设为 `0f`。
3. **打开暂停/全屏菜单后，后台鼠标移动依然触发边缘滚动或缩放**：在模态界面打开时调用 `camera.SetInputBlocked(true)`，或在光标悬停在 HUD 面板上时设置 `camera.EdgePanSuppressed = true`（滚轮穿透默认已由 `IgnoreWheelOverGui = true` 拦截）。
4. **把经顿帧缩放后的 `ScaledDeltaSeconds` 传给 `CameraTraumaController.Step`**：顿帧期间 `ScaledDeltaSeconds` 为 `0`，如果拿它推进震屏，镜头会在顿帧结束前完全僵住。`CombatFeelCoordinator.Step` 内部始终用**未缩放的真实帧时间 `unscaledDelta`** 推进震屏和顿帧倒计时。

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "Godot 视觉特效与打击感编排", "description": "结合 ActTimelinePlayer、HitstopController 与 VfxBudgetPool 编排完整技能打击感。", "href": "/godot/vfx", "badge": "打击感进阶" },
  { "title": "应用 Godot 设置与本地化", "description": "了解 GodotAccessibilitySettings 与设置持久化、按节重置的完整接入。", "href": "/godot/setting", "badge": "无障碍设置" },
  { "title": "UI 输入与组件", "description": "了解 GodotUiMotion.GlobalReducedMotion 如何与无障碍设置同步关闭非必要 UI 补间。", "href": "/godot/ui-components", "badge": "UI 动效" },
  { "title": "Godot 渲染与视口", "description": "配合 GodotMultiMesh2DBuffer 与着色器预热保持混战帧率稳定。", "href": "/godot/rendering", "badge": "渲染" }
]' />
