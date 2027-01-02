---
title: "GFramework.Godot.Vfx API 参考"
description: "GeWuYou.GFramework.Godot.Vfx 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Godot.Vfx"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Vfx API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Godot.Vfx` |
| 程序集 | `GFramework.Godot.Vfx` |
| 目标框架 | `net10.0` |
| 命名空间数 | 8 |
| 已记录类型数 | 94 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-godot-vfx)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Godot.Vfx.Choreography`](#ns-gframework-godot-vfx-choreography) | 13 |
| [`GFramework.Godot.Vfx.Pooling`](#ns-gframework-godot-vfx-pooling) | 22 |
| [`GFramework.Godot.Vfx.Portraits`](#ns-gframework-godot-vfx-portraits) | 23 |
| [`GFramework.Godot.Vfx.Preview`](#ns-gframework-godot-vfx-preview) | 1 |
| [`GFramework.Godot.Vfx.Rendering`](#ns-gframework-godot-vfx-rendering) | 13 |
| [`GFramework.Godot.Vfx.Shaders`](#ns-gframework-godot-vfx-shaders) | 3 |
| [`GFramework.Godot.Vfx.Sprites`](#ns-gframework-godot-vfx-sprites) | 5 |
| [`GFramework.Godot.Vfx.Text`](#ns-gframework-godot-vfx-text) | 14 |

## `GFramework.Godot.Vfx.Choreography` {#ns-gframework-godot-vfx-choreography}

### `ActChoreography` {#type-gframework-godot-vfx-choreography-actchoreography}

`public sealed class ActChoreography`

纯托管动作演出编排定义：以单调递增的时间节拍描述一次技能、打击或演出序列的视听触发点。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ActChoreography()` | — |
| 属性 | `double DurationSeconds { get; set; }` | 获取或设置编排总时长（秒，必须为有限正数）。 |
| 属性 | `double RecoverySeconds { get; set; }` | 获取或设置后摇时长（秒，必须为有限非负数，且与前摇时长之和不超过 `ActChoreography.DurationSeconds`）。 |
| 属性 | `double WindupSeconds { get; set; }` | 获取或设置前摇时长（秒，必须为有限非负数，且与后摇时长之和不超过 `ActChoreography.DurationSeconds`）。 |
| 属性 | `IReadOnlyList<ActHitBeat> Beats { get; set; }` | 获取或设置该编排包含的打击节拍列表。 |
| 属性 | `string ActId { get; set; }` | 获取或设置编排唯一标识键。 |
| 方法 | `ActTimingSummary GetTimingSummary()` | 校验当前编排并生成静态时序摘要；其中 `ActTimingSummary.HitCount` 统计满足 `HitstopSeconds > 0d \|\| Trauma > 0f` 的打击节拍数，`ActTimingSummary.TotalBeatCount` 统计全部节拍数。 返回：反映总时长、前后摇、命中节拍与总顿帧时长的 `ActTimingSummary`。 |
| 方法 | `void Validate(string paramName)` | 校验编排标识、总时长、前后摇窗口以及全部节拍时刻与参数的合法性。 |

### `ActHitBeat` {#type-gframework-godot-vfx-choreography-acthitbeat}

`public readonly struct ActHitBeat`

动作编排时间轴上的单个视听打击节拍，用于同步触发特效、音效、顿帧与镜头震动。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ActHitBeat(double TimeSeconds, string? VfxCueId, string? AudioCueId, double HitstopSeconds, float Trauma, string? EventTag)` | 动作编排时间轴上的单个视听打击节拍，用于同步触发特效、音效、顿帧与镜头震动。 |
| 属性 | `double HitstopSeconds { get; init; }` | 可选触发顿帧时长（秒，非负）。 |
| 属性 | `double TimeSeconds { get; init; }` | 节拍在时间轴上的触发时刻（秒，非负）。 |
| 属性 | `float Trauma { get; init; }` | 可选叠加的镜头震动创伤量（`[0, 1]`）。 |
| 属性 | `string? AudioCueId { get; init; }` | 可选音频提示标识键。 |
| 属性 | `string? EventTag { get; init; }` | 可选语义事件标签，供上层玩法或演出回调区分节点。 |
| 属性 | `string? VfxCueId { get; init; }` | 可选视觉特效标识键。 |

### `ActTargetDummyState` {#type-gframework-godot-vfx-choreography-acttargetdummystate}

`public sealed class ActTargetDummyState`

纯托管受击靶桩状态机：以解析阻尼弹簧摆动、击退位移衰减和受击闪白组成独立打击感沙盒反馈，不依赖任何引擎节点。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ActTargetDummyState(float springStiffness, float springDamping, float knockbackDecayPerSecond, float maxSwayRadians, float maxKnockbackOffset, float reducedMotionScale)` | 使用指定的弹簧刚度、阻尼、击退衰减与限幅参数初始化受击靶桩状态机。 |
| 属性 | `bool IsResting { get; }` | 获取靶桩当前是否完全静止且无残留闪白。 |
| 属性 | `float FlashAmount { get; }` | 获取当前受击闪白强度（`[0, 1]`）。 |
| 属性 | `float KnockbackOffset { get; }` | 获取当前击退位移偏移量（正负方向与受击冲量符号一致）。 |
| 属性 | `float SwayRadians { get; }` | 获取当前弹簧摆动角度（弧度，正负方向与受击冲量符号一致）。 |
| 方法 | `void ApplyHit(float impulse, float flashSeconds, bool reducedMotion)` | 施加一次受击冲量与闪白脉冲。 |
| 方法 | `void Reset()` | 立即清零摆动、角速度、击退偏移与受击闪白状态，使靶桩恢复静止。 |
| 方法 | `void Step(double deltaSeconds)` | 按给定帧时间步进解析阻尼弹簧摆动、击退复位与受击闪白衰减。 |

### `ActTimelinePlayer` {#type-gframework-godot-vfx-choreography-acttimelineplayer}

`public sealed class ActTimelinePlayer`

纯托管确定性动作编排时间轴播放器：按时间推进严格按序且不重复地派发 `ActHitBeat`，支持零时刻节拍与随时中止。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ActTimelinePlayer()` | — |
| 属性 | `ActChoreography? Current { get; }` | 获取当前正在播放的编排定义；未播放或自然结束后为 `null`。 |
| 属性 | `bool IsPlaying { get; }` | 获取当前是否正处于播放状态。 |
| 属性 | `double ElapsedSeconds { get; }` | 获取当前已播放的累计时长（秒）。 |
| 属性 | `float NormalizedProgress { get; }` | 获取当前归一化播放进度（`[0, 1]`）。 |
| 方法 | `int Advance(double deltaSeconds, Action<ActHitBeat>? onBeat)` | 以帧增量时间推进编排并触发区间内的全部节拍回调。 返回：本次推进触发的节拍数量。 |
| 方法 | `void Start(ActChoreography choreography)` | 启动指定动作编排并按节拍时刻稳定排序准备播放。 |
| 方法 | `void Stop()` | 立即停止当前编排并清空内部播放进度。 |

### `ActTimingSummary` {#type-gframework-godot-vfx-choreography-acttimingsummary}

`public readonly struct ActTimingSummary`

动作演出编排的静态时序摘要，用于预览面板、打击感调参和自动化回归断言。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ActTimingSummary()` | 使用默认值初始化动作时序摘要。 |
| 属性 | `double DurationSeconds { get; init; }` | 获取动作编排的总时长（秒）。 |
| 属性 | `double RecoverySeconds { get; init; }` | 获取动作后摇时长（秒）。 |
| 属性 | `double TotalHitstopSeconds { get; init; }` | 获取编排内所有节拍声明的顿帧时长累计值（秒）。 |
| 属性 | `double WindupSeconds { get; init; }` | 获取动作前摇时长（秒）。 |
| 属性 | `double? FirstHitSeconds { get; init; }` | 获取最早一次打击节拍的触发时刻（秒）；若编排中不存在打击节拍则为 `null`。 |
| 属性 | `int HitCount { get; init; }` | 获取包含顿帧或震屏创伤（`HitstopSeconds > 0d \|\| Trauma > 0f`）的打击节拍数量。 |
| 属性 | `int TotalBeatCount { get; init; }` | 获取编排中登记的全部时间轴节拍数量。 |
| 属性 | `string ActId { get; init; }` | 获取所属动作编排的唯一标识键。 |

### `CameraShakeSample` {#type-gframework-godot-vfx-choreography-camerashakesample}

`public readonly struct CameraShakeSample`

单帧镜头震动采样结果，包含水平/垂直位移（像素）、旋转角（弧度）与当前剩余创伤值。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CameraShakeSample(float OffsetX, float OffsetY, float RotationRadians, float Trauma)` | 单帧镜头震动采样结果，包含水平/垂直位移（像素）、旋转角（弧度）与当前剩余创伤值。 |
| 属性 | `float OffsetX { get; init; }` | 水平位移（像素）。 |
| 属性 | `float OffsetY { get; init; }` | 垂直位移（像素）。 |
| 属性 | `float RotationRadians { get; init; }` | 镜头倾角偏移（弧度）。 |
| 属性 | `float Trauma { get; init; }` | 当前剩余创伤强度（`[0, 1]`）。 |

### `CameraTraumaController` {#type-gframework-godot-vfx-choreography-cameratraumacontroller}

`public sealed class CameraTraumaController`

纯托管平方创伤曲线镜头震动控制器（`shake = trauma^2`）：使用确定性多频无理数谐波采样， 支持高密战场缩放与无障碍减少动态衰减，不依赖任何引擎节点。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CameraTraumaController(CameraTraumaOptions? options)` | 使用指定参数初始化镜头震动控制器。 |
| 属性 | `float Trauma { get; }` | 获取当前剩余创伤值（`[0, 1]`）。 |
| 方法 | `CameraShakeSample Step(double deltaSeconds)` | 按帧时间推进创伤衰减并返回本帧镜头位移与旋转采样。 返回：本帧镜头震动采样结果。 |
| 方法 | `void AddTrauma(float amount, bool reducedMotion, float densityScale)` | 叠加一次镜头震动创伤量，自动夹取至 `[0, 1]`。 |
| 方法 | `void Reset()` | 清空创伤值并重置内部谐波相位时钟。 |

### `CameraTraumaOptions` {#type-gframework-godot-vfx-choreography-cameratraumaoptions}

`public sealed class CameraTraumaOptions`

配置 `CameraTraumaController` 的最大位移、最大倾角、衰减速率与振荡频率。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CameraTraumaOptions()` | — |
| 属性 | `float DecayPerSecond { get; set; }` | 获取或设置创伤值每秒线性衰减速度，默认 `2.2f`。 |
| 属性 | `float FrequencyHz { get; set; }` | 获取或设置确定性高频震荡基频（Hz），默认 `22f`。 |
| 属性 | `float MaxOffsetX { get; set; }` | 获取或设置满创伤时的最大水平位移（像素），默认 `14f`。 |
| 属性 | `float MaxOffsetY { get; set; }` | 获取或设置满创伤时的最大垂直位移（像素），默认 `12f`。 |
| 属性 | `float MaxRotationRadians { get; set; }` | 获取或设置满创伤时的最大旋转弧度，默认 `0.03f`。 |
| 属性 | `float ReducedMotionScale { get; set; }` | 获取或设置无障碍减少动态模式下的振幅缩放倍率（`[0, 1]`），默认 `0.2f`。 |
| 方法 | `void Validate(string paramName)` | 校验各项震屏配置参数合法性。 |

### `CombatFeelCoordinator` {#type-gframework-godot-vfx-choreography-combatfeelcoordinator}

`public sealed class CombatFeelCoordinator`

纯托管战斗打击感综合协调器：统一编排 `HitstopController`、 `CameraTraumaController` 与 `FeedbackDensityGovernor`， 并内建无障碍减少动态（`CombatFeelCoordinator.ReducedMotion`）与用户震屏倍率（`CombatFeelCoordinator.ScreenShakeScale`）约束。

> 使用可选的顿帧、震屏与反馈密度控制器初始化打击感协调器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CombatFeelCoordinator(HitstopController? hitstop, CameraTraumaController? trauma, FeedbackDensityGovernor? density)` | 纯托管战斗打击感综合协调器：统一编排 `HitstopController`、 `CameraTraumaController` 与 `FeedbackDensityGovernor`， 并内建无障碍减少动态（`CombatFeelCoordinator.ReducedMotion`）与用户震屏倍率（`CombatFeelCoordinator.ScreenShakeScale`）约束。 |
| 属性 | `bool HitstopEnabled { get; set; }` | 获取或设置是否允许触发顿帧效果（默认 `true`；关闭时跳过所有顿帧请求而不影响震屏）。 |
| 属性 | `bool IsHitstopActive { get; }` | 获取当前是否处于顿帧状态。 |
| 属性 | `bool ReducedMotion { get; set; }` | 获取或设置是否启用无障碍减少动态模式（启用时自动禁用顿帧冻结并衰减震屏）。 |
| 属性 | `CombatFeelFrameResult LastFrameResult { get; }` | 获取最近一次 `CombatFeelCoordinator.Step(double, int)` 产出的非破坏性只读帧结果快照（读取不推进任何模拟状态）。 |
| 属性 | `float Density { get; }` | 获取当前归一化反馈拥挤度（`[0, 1]`，取内部密度控制器与外部输入密度的较大值）。 |
| 属性 | `float KickOffsetX { get; }` | 获取当前临界阻尼方向回弹弹簧的水平位移（像素，已缩放前原始位移）。 |
| 属性 | `float KickOffsetY { get; }` | 获取当前临界阻尼方向回弹弹簧的垂直位移（像素，已缩放前原始位移）。 |
| 属性 | `float ScreenShakeScale { get; set; }` | 获取或设置玩家自定义屏幕震动倍率（夹取至 `[0, 1]`，默认 `1.0f`）。 |
| 属性 | `float Trauma { get; }` | 获取当前剩余镜头创伤值（`[0, 1]`）。 |
| 属性 | `Func<float, float>? DensityAttenuationCurve { get; set; }` | 获取或设置可选的自定义高密拥挤度衰减曲线（输入归一化拥挤度 `[0, 1]`，返回衰减倍率并自动夹取至 `[0, 1]`）； 为 `null` 时使用内置默认线性衰减 `clamp(1 - 0.65 * density, 0.25, 1.0)`。 |
| 方法 | `CombatFeelFrameResult Step(double unscaledDeltaSeconds, int activeEntityCount)` | 以未缩放真实帧时间推进顿帧、震屏、方向弹簧与拥挤度控制器并返回综合帧结果。 返回：包含缩放后模拟增量、镜头震动采样与拥挤度的结果。 |
| 方法 | `CombatFeelFrameResult Step(double unscaledDeltaSeconds, int activeEntityCount, float? externalDensity)` | 以未缩放真实帧时间与可选外部拥挤度输入推进顿帧、震屏、临界阻尼方向弹簧与拥挤度控制器， 同时更新非破坏性只读快照 `CombatFeelCoordinator.LastFrameResult`。 返回：包含缩放后模拟增量、合并方向回弹后的镜头震动采样与生效拥挤度的结果。 |
| 方法 | `float EvaluateDensityScale(float density)` | 计算指定归一化拥挤度对应的反馈衰减倍率（若配置了 `CombatFeelCoordinator.DensityAttenuationCurve` 则优先调用自定义曲线）。 返回：位于 `[0, 1]` 之间的衰减倍率。 |
| 方法 | `void RequestDirectionalKick(float directionX, float directionY, float impulsePixelsPerSecond, float stiffnessOmega, float maxOffsetPx)` | 触发一次临界阻尼方向性镜头回弹冲量（自动受拥挤度衰减、`CombatFeelCoordinator.ReducedMotion` 与 `CombatFeelCoordinator.ScreenShakeScale` 约束）。 |
| 方法 | `void RequestImmediateKick(float directionX, float directionY, float displacementPixels, float stiffnessOmega, float maxOffsetPx, bool suppressWhenReducedMotion)` | 触发一次即时像素位移方向冲击（零帧延迟直接推动镜头回弹弹簧，随后按临界阻尼平滑无超调复位）， 自动受 `CombatFeelCoordinator.DensityAttenuationCurve`、`CombatFeelCoordinator.ReducedMotion` 与 `CombatFeelCoordinator.ScreenShakeScale` 约束。 |
| 方法 | `void Reset()` | 重置顿帧、镜头震动、方向回弹弹簧、拥挤度与最近帧结果快照。 |
| 方法 | `void TriggerImpact(float traumaAmount, double hitstopSeconds, float hitstopTimeScale, int eventWeight)` | 触发一次打击反馈事件：记录反馈密度事件、按当前拥挤度缩放叠加震屏创伤，并按需请求顿帧。 |
| 方法 | `void TriggerImpact(float traumaAmount, double hitstopSeconds, float hitstopTimeScale, int eventWeight, float? maxTraumaCap)` | 触发一次打击反馈事件：记录反馈密度事件、按当前拥挤度缩放叠加震屏创伤（可选受 `maxTraumaCap` 上限约束）， 并在 `CombatFeelCoordinator.HitstopEnabled` 开启时按需请求顿帧。 |

### `CombatFeelFrameResult` {#type-gframework-godot-vfx-choreography-combatfeelframeresult}

`public readonly struct CombatFeelFrameResult`

`CombatFeelCoordinator.Step(double, int)` 返回的单帧打击感综合结果（含缩放后的模拟增量、顿帧状态、镜头震动与拥挤度）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CombatFeelFrameResult(float EffectiveTimeScale, double ScaledSimulationDelta, bool IsHitstopActive, CameraShakeSample CameraShake, float Density)` | `CombatFeelCoordinator.Step(double, int)` 返回的单帧打击感综合结果（含缩放后的模拟增量、顿帧状态、镜头震动与拥挤度）。 |
| 属性 | `bool IsHitstopActive { get; init; }` | 当前是否处于顿帧或局部慢放激活态。 |
| 属性 | `CameraShakeSample CameraShake { get; init; }` | 经过无障碍与震屏倍率缩放后的本帧镜头震动采样。 |
| 属性 | `double ScaledSimulationDelta { get; init; }` | 经过顿帧缩放后的模拟时间增量（秒）。 |
| 属性 | `float Density { get; init; }` | 当前归一化场景反馈拥挤度（`[0, 1]`）。 |
| 属性 | `float EffectiveTimeScale { get; init; }` | 本帧受顿帧调节后的时间缩放（`[0, 1]`）。 |

### `DirectionalKickSpring` {#type-gframework-godot-vfx-choreography-directionalkickspring}

`public sealed class DirectionalKickSpring`

纯托管 2D 临界阻尼方向性镜头回弹弹簧（无超调振铃、解析精确步进、任意大帧间隔下无条件稳定）， 用于受击方向性顿推与武器后坐力镜头偏移。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DirectionalKickSpring()` | — |
| 属性 | `bool IsActive { get; }` | 获取弹簧当前是否仍处于活跃回弹中。 |
| 属性 | `float OffsetX { get; }` | 获取当前水平方向位移（像素）。 |
| 属性 | `float OffsetY { get; }` | 获取当前垂直方向位移（像素）。 |
| 方法 | `ValueTuple<float, float> Step(double deltaSeconds)` | 使用临界阻尼解析闭式解推进弹簧状态并返回当前 2D 位移（像素）。 返回：推进后的 `(OffsetX, OffsetY)` 位移（像素）。 |
| 方法 | `void AddDisplacement(float directionX, float directionY, float displacementPixels, float stiffnessOmega, float maxOffsetPx)` | 沿指定 2D 方向立即叠加一次像素位移冲击（首帧即呈现确定性偏移，随后按临界阻尼平滑无超调回弹至零）。 |
| 方法 | `void AddImpulse(float directionX, float directionY, float impulsePixelsPerSecond, float stiffnessOmega, float maxOffsetPx)` | 沿指定 2D 方向注入一次速度冲量。 |
| 方法 | `void Reset()` | 重置位移与速度为零。 |

### `HitstopController` {#type-gframework-godot-vfx-choreography-hitstopcontroller}

`public sealed class HitstopController`

纯托管受击顿帧（Hitstop）与局部慢放控制器：不修改引擎全局 `Engine.TimeScale`， 以非累加取大策略合并并发顿帧请求，并在开启减少动态效果时自动克制或跳过完全冻结。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HitstopController(double maxDurationSeconds)` | 初始化受击顿帧控制器。 |
| 属性 | `bool IsActive { get; }` | 获取当前是否处于顿帧或局部慢放激活态。 |
| 属性 | `double RemainingSeconds { get; }` | 获取当前剩余顿帧时长（秒）。 |
| 方法 | `HitstopStepResult Step(double unscaledDeltaSeconds)` | 以未缩放的真实帧时间推进顿帧状态，返回本帧有效时间缩放与缩放后时间增量。 返回：包含有效时间缩放与缩放后增量的结果。 |
| 方法 | `void Request(double durationSeconds, float timeScale, bool reducedMotion)` | 请求一次顿帧或局部慢放；若当前已有激活顿帧，则对剩余时长取最大值、对时间缩放取较小值。 |
| 方法 | `void Reset()` | 立即清除当前顿帧状态并恢复正常时间缩放。 |

### `HitstopStepResult` {#type-gframework-godot-vfx-choreography-hitstopstepresult}

`public readonly struct HitstopStepResult`

单帧顿帧控制器步进结果，提供有效时间缩放与缩放后的帧时间增量。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HitstopStepResult(float EffectiveTimeScale, double ScaledDeltaSeconds, bool IsHitstopActive)` | 单帧顿帧控制器步进结果，提供有效时间缩放与缩放后的帧时间增量。 |
| 属性 | `bool IsHitstopActive { get; init; }` | 当前是否仍处于顿帧激活状态。 |
| 属性 | `double ScaledDeltaSeconds { get; init; }` | 经顿帧时间缩放后的逻辑/表现增量时间（秒）。 |
| 属性 | `float EffectiveTimeScale { get; init; }` | 当前帧有效时间缩放系数（`[0, 1]`）。 |

## `GFramework.Godot.Vfx.Pooling` {#ns-gframework-godot-vfx-pooling}

### `GodotBurstVfxInstance` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance}

`public class GodotBurstVfxInstance`

通用的爆发粒子视觉特效实例节点：自动发现子节点中的 `GpuParticles2D` 与 `CpuParticles2D`， 在池化激活时按 `effectiveIntensity` 调节粒子发射比例并执行一次性重放，在归还时安全停止发射。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotBurstVfxInstance()` | — |
| 属性 | `float MinAmountRatio { get; set; }` | 获取或设置当无障碍减少动态或拥挤度降低时的最小粒子发射比例（默认 `0.25f`）。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void OnVfxActivate(VfxSpawnRequest request, float effectiveIntensity, float effectiveDurationSeconds)` | 继承自基类或接口文档。 |
| 方法 | `void OnVfxDeactivate()` | 继承自基类或接口文档。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `GodotBurstVfxInstance.GodotInternal` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-godotinternal}

`protected static class GodotBurstVfxInstance.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotBurstVfxInstance.MethodName` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-methodname}

`public class GodotBurstVfxInstance.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName CacheEmitters` | — |
| 字段 | `static readonly StringName CollectRecursive` | — |
| 字段 | `static readonly StringName OnVfxDeactivate` | — |

### `GodotBurstVfxInstance.PropertyName` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-propertyname}

`public class GodotBurstVfxInstance.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _emittersCached` | — |
| 字段 | `static readonly StringName MinAmountRatio` | — |

### `GodotBurstVfxInstance.SignalName` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-signalname}

`public class GodotBurstVfxInstance.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotSprite2DPool` {#type-gframework-godot-vfx-pooling-godotsprite2dpool}

`public sealed class GodotSprite2DPool`

可复用 `Sprite2D` 对象池管理器： 在指定父节点下缓存并复用 `Sprite2D` 实例，提供容量上限控制、预热、批量归还、清空与释放时原生节点安全销毁， 避免高频 2D 特效或弹幕反复创建销毁节点导致的帧时间抖动。

> 线程安全契约：本对象池仅允许在所属 Godot 场景树主线程调用；若外部手动销毁了池中节点，池会在借出时自动跳过无效实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSprite2DPool(Node parent, GodotSprite2DPoolOptions options)` | 使用完整选项初始化 `Sprite2D` 对象池（支持保留材质/图集区域及借出与归还生命周期回调）。 |
| 构造函数 | `GodotSprite2DPool(Node parent, int maxCapacity, Func<Sprite2D>? factory)` | 初始化 `Sprite2D` 对象池。 |
| 属性 | `bool IsDisposed { get; }` | 获取该对象池是否已释放。 |
| 属性 | `bool PreserveMaterial { get; }` | 获取借出与归还空闲复位时是否保留节点上的 `CanvasItem.Material`。 |
| 属性 | `bool PreserveRegion { get; }` | 获取借出与归还空闲复位时是否保留节点上的 `Sprite2D.RegionEnabled` 配置。 |
| 属性 | `int ActiveCount { get; }` | 获取当前已借出且处于活跃状态的 `Sprite2D` 数量。 |
| 属性 | `int IdleCount { get; }` | 获取当前在空闲池中等待复用的 `Sprite2D` 数量。 |
| 属性 | `int MaxCapacity { get; }` | 获取对象池允许的最大实例容量。 |
| 属性 | `int TotalCount { get; }` | 获取当前池中追踪的活跃与空闲实例总数。 |
| 方法 | `bool Release(Sprite2D? sprite)` | 将活跃 `Sprite2D` 归还至空闲池（幂等；忽略非本池活跃实例或空引用）。 返回：成功从活跃态归还返回 `true`。 |
| 方法 | `Sprite2D? Acquire(Texture2D? texture, Vector2? position, bool visible)` | 从对象池借出一个干净复位后的 `Sprite2D`；达到 `GodotSprite2DPool.MaxCapacity` 上限时返回 `null`。 返回：借出的 `Sprite2D` 实例；池已满或父节点失效时返回 `null`。 |
| 方法 | `void Clear()` | 销毁并移除全部活跃与空闲 `Sprite2D` 节点（不标记对象池为已释放，后续仍可继续借用）。 |
| 方法 | `void Dispose()` | 幂等释放对象池并清理全部托管的原生 `Sprite2D` 节点。 |
| 方法 | `void Prewarm(int count)` | 预先创建并缓存指定数量的隐藏 `Sprite2D` 实例（不超过 `GodotSprite2DPool.MaxCapacity`）。 |
| 方法 | `void ReleaseAll()` | 将全部当前活跃的 `Sprite2D` 批量隐藏并归还至空闲池。 |

### `GodotSprite2DPoolOptions` {#type-gframework-godot-vfx-pooling-godotsprite2dpooloptions}

`public sealed class GodotSprite2DPoolOptions`

配置 `GodotSprite2DPool` 的容量、精灵工厂、材质/图集区域保留策略与借出/归还生命周期钩子。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSprite2DPoolOptions()` | — |
| 属性 | `Action<Sprite2D>? OnAcquire { get; set; }` | 获取或设置可选借出后回调（在基础复位、纹理与可见性设置完成后执行）。 |
| 属性 | `Action<Sprite2D>? OnReset { get; set; }` | 获取或设置可选归还空闲池复位回调（在标准隐藏与属性复位完成后执行）。 |
| 属性 | `bool PreserveMaterial { get; set; }` | 获取或设置在借出与归还空闲复位时是否保留节点上的 `CanvasItem.Material`（默认 `false`， 设为 `true` 时可避免工厂预设的共享材质或每精灵 `ShaderMaterial` 被自动清空）。 |
| 属性 | `bool PreserveRegion { get; set; }` | 获取或设置在借出与归还空闲复位时是否保留节点上的 `Sprite2D.RegionEnabled` 与 `Sprite2D.RegionRect` （默认 `false`，设为 `true` 时便于复用图集区域配置）。 |
| 属性 | `Func<Sprite2D>? Factory { get; set; }` | 获取或设置可选自定义 `Sprite2D` 创建工厂；为空时默认创建空白 `Sprite2D`。 |
| 属性 | `int MaxCapacity { get; set; }` | 获取或设置对象池允许同时存在的最大实例容量（至少为 1，默认 `64`）。 |

### `GodotVfxInstance` {#type-gframework-godot-vfx-pooling-godotvfxinstance}

`public abstract class GodotVfxInstance`

可复用的 Godot 2D 视觉特效实例节点基类：由 `GodotVfxService` 统一激活、复用与归还，避免高频 `Instantiate/QueueFree` 抖动。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotVfxInstance()` | — |
| 方法 | `void OnVfxActivate(VfxSpawnRequest request, float effectiveIntensity, float effectiveDurationSeconds)` | 当特效被对象池准入激活时调用；子类可在此重置 `GpuParticles2D`、着色器参数或动画状态。 |
| 方法 | `void OnVfxDeactivate()` | 当特效到期、被抢占或服务清空时调用；子类可在此停止粒子发射并隐藏视觉节点。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `GodotVfxInstance.GodotInternal` {#type-gframework-godot-vfx-pooling-godotvfxinstance-godotinternal}

`protected static class GodotVfxInstance.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotVfxInstance.MethodName` {#type-gframework-godot-vfx-pooling-godotvfxinstance-methodname}

`public class GodotVfxInstance.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName OnVfxDeactivate` | — |

### `GodotVfxInstance.PropertyName` {#type-gframework-godot-vfx-pooling-godotvfxinstance-propertyname}

`public class GodotVfxInstance.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |

### `GodotVfxInstance.SignalName` {#type-gframework-godot-vfx-pooling-godotvfxinstance-signalname}

`public class GodotVfxInstance.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotVfxService` {#type-gframework-godot-vfx-pooling-godotvfxservice}

`public class GodotVfxService`

薄 Godot 场景树视觉特效池化服务：持有纯托管 `VfxBudgetPool` 并按特效标识复用 `GodotVfxInstance` 节点。

> 线程安全：本节点仅允许在所属 Godot 场景树主线程中调用，且禁止在工厂、`GodotVfxInstance.OnVfxActivate(VfxSpawnRequest, float, float)` 或 `GodotVfxInstance.OnVfxDeactivate()` 回调内重入服务方法。
> 失败语义：若工厂抛错、返回空值、子节点未能挂载至当前节点（例如父节点处于 `_Ready` 子节点遍历阶段）或激活回调抛错，服务会回滚本次预算与冷却记录、隐藏并销毁异常实例，避免预算与可见节点泄漏；批量停用时会隔离单个实例异常以保证其余槽位继续回收。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotVfxService()` | 使用默认容量（`48` 个并发槽位）初始化特效池化服务。 |
| 构造函数 | `GodotVfxService(int maxActiveSlots)` | 薄 Godot 场景树视觉特效池化服务：持有纯托管 `VfxBudgetPool` 并按特效标识复用 `GodotVfxInstance` 节点。 |
| 属性 | `bool AutoUpdate { get; set; }` | 获取或设置是否在 `GodotVfxService._Process(double)` 中自动推进特效模拟时钟并回收过期实例（默认 `true`）； 设为 `false` 时可由外部暂停/顿帧时钟显式调用 `GodotVfxService.Step(double)` 驱动。 |
| 属性 | `bool ReducedMotion { get; set; }` | 获取或设置是否启用无障碍减少动态模式。 |
| 属性 | `double ElapsedSimulationSeconds { get; }` | 获取当前已累计的特效模拟时长（秒）。 |
| 属性 | `float Density { get; set; }` | 获取或设置当前战场/场景拥挤度（`[0, 1]`），可直接绑定至 `FeedbackDensityGovernor.Density`。 |
| 属性 | `int ActiveCount { get; }` | 获取当前处于活跃状态的特效槽位数。 |
| 属性 | `int Capacity { get; }` | 获取全局最大活跃特效槽位容量。 |
| 属性 | `VfxCoordinateSpace CoordinateSpace { get; set; }` | 获取或设置激活特效实例位置时使用的坐标系（默认 `VfxCoordinateSpace.Local`，写入 `Node2D.Position`； 设为 `VfxCoordinateSpace.Global` 时写入 `Node2D.GlobalPosition`）。 |
| 方法 | `bool TrySpawn(VfxSpawnRequest request)` | 按策略预算尝试在指定位置生成一个池化特效实例。 返回：成功准入、挂载并激活实例时返回 `true`；被预算拒绝或子节点当前无法挂载时返回 `false`。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void ClearAll()` | 立即停用并归还全部活跃特效实例，重置预算池计时状态。 |
| 方法 | `void RegisterEffect(VfxEffectPolicy policy, Func<GodotVfxInstance> factory)` | 注册一类视觉特效的策略与节点创建工厂。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void Step(double scaledDelta)` | 使用外部已缩放的模拟帧时间增量推进特效时钟并回收所有已过期实例（适合与顿帧/暂停时钟精确同步）。 |

### `GodotVfxService.GodotInternal` {#type-gframework-godot-vfx-pooling-godotvfxservice-godotinternal}

`protected static class GodotVfxService.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotVfxService.MethodName` {#type-gframework-godot-vfx-pooling-godotvfxservice-methodname}

`public class GodotVfxService.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName AdvanceSimulationMsec` | — |
| 字段 | `static readonly StringName ClearAll` | — |
| 字段 | `static readonly StringName CurrentClockMsec` | — |
| 字段 | `static readonly StringName DiscardInstance` | — |
| 字段 | `static readonly StringName EnsureNotMutating` | — |
| 字段 | `static readonly StringName RecycleExpiredCore` | — |
| 字段 | `static readonly StringName ShouldUseGlobalPosition` | — |
| 字段 | `static readonly StringName Step` | — |

### `GodotVfxService.PropertyName` {#type-gframework-godot-vfx-pooling-godotvfxservice-propertyname}

`public class GodotVfxService.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _elapsedSimMsec` | — |
| 字段 | `static readonly StringName _expiredScratch` | — |
| 字段 | `static readonly StringName _isMutating` | — |
| 字段 | `static readonly StringName ActiveCount` | — |
| 字段 | `static readonly StringName AutoUpdate` | — |
| 字段 | `static readonly StringName Capacity` | — |
| 字段 | `static readonly StringName CoordinateSpace` | — |
| 字段 | `static readonly StringName Density` | — |
| 字段 | `static readonly StringName ElapsedSimulationSeconds` | — |
| 字段 | `static readonly StringName ReducedMotion` | — |

### `GodotVfxService.SignalName` {#type-gframework-godot-vfx-pooling-godotvfxservice-signalname}

`public class GodotVfxService.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `VfxBudgetDecision` {#type-gframework-godot-vfx-pooling-vfxbudgetdecision}

`public readonly struct VfxBudgetDecision`

`VfxBudgetPool` 对单次特效生成请求的准入裁决结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `VfxBudgetDecision(bool Admitted, int SlotIndex, bool Preempted, float EffectiveDurationSeconds, float EffectiveIntensity)` | `VfxBudgetPool` 对单次特效生成请求的准入裁决结果。 |
| 属性 | `bool Admitted { get; init; }` | 是否准入并分配了槽位。 |
| 属性 | `bool Preempted { get; init; }` | 是否通过抢占更低优先级或更早旧槽位获得名额。 |
| 属性 | `float EffectiveDurationSeconds { get; init; }` | 生效的存活时长（秒）。 |
| 属性 | `float EffectiveIntensity { get; init; }` | 经拥挤度与无障碍模式调节后的有效强度。 |
| 属性 | `int SlotIndex { get; init; }` | 分配到的全局槽位下标；拒绝时为 `-1`。 |
| 属性 | `VfxBudgetDecision Rejected { get; }` | 获取标准拒绝裁决（`VfxBudgetDecision.Admitted` 为 `false`，`VfxBudgetDecision.SlotIndex` 为 `-1`）。 |

### `VfxBudgetPool` {#type-gframework-godot-vfx-pooling-vfxbudgetpool}

`public sealed class VfxBudgetPool`

纯托管确定性视觉特效预算治理器与槽位分配池：控制全局同时活跃特效上限、同类并发上限、 高密动态冷却拉长、优先级抢占与自动到期回收，不依赖任何 Godot 场景树节点。

> 线程安全：本类型非线程安全；若跨线程共享同一实例，调用方必须自行加锁同步。
> 失败语义：若调用方在 `VfxBudgetPool.TryAcquire(ref VfxSpawnRequest, ulong, float, bool)` 返回准入后于下游创建或激活实例失败，必须调用 `VfxBudgetPool.ReleaseSlot(int)` 释放槽位以免预算泄漏。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `VfxBudgetPool(int maxActiveSlots)` | 使用指定的全局最大并发槽位数初始化视觉特效预算池。 |
| 属性 | `int ActiveCount { get; }` | 获取当前处于活跃状态的槽位数量。 |
| 属性 | `int Capacity { get; }` | 获取全局最大槽位容量。 |
| 方法 | `int ExpireAt(ulong nowMsec, Span<int> expiredIndices)` | 回收所有到期时间小于等于 `nowMsec` 的活跃槽位，并将被回收槽位下标写入调用方缓冲区（零堆分配）。 返回：实际写入 `expiredIndices` 的槽位数量。 |
| 方法 | `int[] ExpireAt(ulong nowMsec)` | 回收所有到期时间小于等于 `nowMsec` 的活跃槽位。 返回：本次被回收的槽位下标数组。 |
| 方法 | `VfxBudgetDecision TryAcquire(in VfxSpawnRequest request, ulong nowMsec, float density, bool reducedMotion)` | 尝试为特效生成请求申请一个预算槽位，执行限流、同类并发上限、高密衰减与优先级抢占。 返回：准入裁决与分配到的槽位信息。 |
| 方法 | `void RegisterPolicy(VfxEffectPolicy policy)` | 注册或更新一类特效的预算策略（内部保存校验后的不可变快照，后续修改入参对象不会影响已注册策略）。 |
| 方法 | `void ReleaseSlot(int slotIndex)` | 手动释放指定下标的槽位。 |
| 方法 | `void Reset()` | 清空全部活跃槽位与限流记录（保留已注册策略）。 |

### `VfxCoordinateSpace` {#type-gframework-godot-vfx-pooling-vfxcoordinatespace}

`public enum VfxCoordinateSpace`

指定 2D 视觉特效池化服务与爆发覆盖层放置生成坐标时使用的坐标系。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Global` | 世界坐标系：写入 `Node2D.GlobalPosition`，即使宿主容器经过平移/缩放也能精确定位到世界坐标。 |
| 字段 | `Local` | 局部坐标系（默认）：写入 `Node2D.Position`，相对宿主容器节点定位。 |

### `VfxEffectPolicy` {#type-gframework-godot-vfx-pooling-vfxeffectpolicy}

`public sealed class VfxEffectPolicy`

单类视觉特效的并发预算、限流冷却、优先级与持续时长策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `VfxEffectPolicy()` | — |
| 属性 | `bool RespectReducedMotion { get; set; }` | 获取或设置在开启无障碍减少动态模式时是否压低特效强度。 |
| 属性 | `float DefaultDurationSeconds { get; set; }` | 获取或设置默认存活时长（秒，必须为有限正数）。 |
| 属性 | `int MaxConcurrent { get; set; }` | 获取或设置同类特效允许同时存在的最大实例数（`0` 表示仅受全局槽位上限约束）。 |
| 属性 | `int Priority { get; set; }` | 获取或设置特效默认优先级（数值越大越不易被抢占）。 |
| 属性 | `string EffectId { get; set; }` | 获取或设置特效唯一标识键。 |
| 属性 | `ulong MaxDensityAddedIntervalMsec { get; set; }` | 获取或设置高密拥挤状态（`density = 1`）下附加的最大限流间隔（毫秒）。 |
| 属性 | `ulong MinIntervalMsec { get; set; }` | 获取或设置同类特效最小触发间隔（毫秒）。 |
| 方法 | `void Validate(string paramName)` | 校验特效策略各项参数合法性。 |

### `VfxSpawnRequest` {#type-gframework-godot-vfx-pooling-vfxspawnrequest}

`public readonly struct VfxSpawnRequest`

触发一次对象池视觉特效的参数载荷，支持位置、旋转、缩放、强度与可选优先级/时长覆盖。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `VfxSpawnRequest(string EffectId, float PositionX, float PositionY, float RotationRadians, float Scale, float Intensity, int? PriorityOverride, float? DurationOverrideSeconds)` | 触发一次对象池视觉特效的参数载荷，支持位置、旋转、缩放、强度与可选优先级/时长覆盖。 |
| 属性 | `float Intensity { get; init; }` | 请求强度倍率（默认 `1f`）。 |
| 属性 | `float PositionX { get; init; }` | 世界或局部 X 坐标。 |
| 属性 | `float PositionY { get; init; }` | 世界或局部 Y 坐标。 |
| 属性 | `float RotationRadians { get; init; }` | 初始旋转弧度。 |
| 属性 | `float Scale { get; init; }` | 初始缩放倍率（默认 `1f`）。 |
| 属性 | `float? DurationOverrideSeconds { get; init; }` | 可选存活时长覆盖（秒）；为空或非正数时沿用策略默认值。 |
| 属性 | `int? PriorityOverride { get; init; }` | 可选优先级覆盖；为空时沿用策略默认值。 |
| 属性 | `string EffectId { get; init; }` | 目标特效标识键。 |

## `GFramework.Godot.Vfx.Portraits` {#ns-gframework-godot-vfx-portraits}

### `GodotLayeredPortrait2D` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d}

`public class GodotLayeredPortrait2D`

薄 Godot 4.8 分层立绘渲染适配控件：将纯托管 `PortraitRigSpec` 与 `LayeredMeshDeformer` 驱动至按深度排列的 `Polygon2D` 网格节点，并支持无障碍减少动态、静态底图模式与扫光着色器调制。

> 线程与材质所有权：本控件及其内部复用的实例级加法混合材质（`CanvasItemMaterial`） 仅允许在 Godot 主线程访问（跨线程调用将抛出 `InvalidOperationException`）。 不再持有进程级静态原生材质，避免引擎关闭时触发 Godot 原生资源泄漏告警； 节点离开场景树或释放时自动解除并释放内部材质，重新入树时按需重建。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLayeredPortrait2D()` | — |
| 属性 | `bool Paused { get; set; }` | 获取或设置是否暂停相位推进（暂停时保持当前相位画面不变）。 |
| 属性 | `bool ReducedMotion { get; set; }` | 获取或设置是否启用无障碍减少动态模式（启用时锁定在静态默认位姿并隐藏闭眼层）。 |
| 属性 | `bool ShowStaticMaster { get; set; }` | 获取或设置是否强制展示静态原始底图位姿（启用时锁定在静态默认位姿并隐藏闭眼层）。 |
| 属性 | `double Phase { get; set; }` | 获取或设置当前归一化循环相位（自动环绕至 `[0, 1)`）。 |
| 属性 | `PortraitRigSpec? Rig { get; }` | 获取当前已装配的分层立绘骨架规范；未装配时为 `null`。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void Advance(double deltaSeconds)` | 按给定时间步长推进循环相位，并仅在位姿变化时刷新全部图层网格顶点、透明度调制与扫光着色器相位。 |
| 方法 | `void Configure(PortraitRigSpec spec, IReadOnlyDictionary<string, Texture2D> textures)` | 依据立绘骨架规范与图层纹理映射表重新构建所有 `Polygon2D` 网格节点，并立即求值首帧位姿。 若任一图层纹理缺失或校验失败，则在销毁现有舞台前抛出异常，保证当前立绘不受破坏。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `GodotLayeredPortrait2D.GodotInternal` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-godotinternal}

`protected static class GodotLayeredPortrait2D.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotLayeredPortrait2D.MethodName` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-methodname}

`public class GodotLayeredPortrait2D.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Notification` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName Advance` | — |
| 字段 | `static readonly StringName ApplyPose` | — |
| 字段 | `static readonly StringName ClearStage` | — |
| 字段 | `static readonly StringName EnsureMainThread` | — |
| 字段 | `static readonly StringName GetOrCreateAdditiveMaterial` | — |
| 字段 | `static readonly StringName RebindAdditiveMaterialsIfNeeded` | — |
| 字段 | `static readonly StringName ReleaseAdditiveMaterial` | — |
| 字段 | `static readonly StringName UpdateStageTransform` | — |
| 字段 | `static readonly StringName ValidateMainThreadAccess` | — |

### `GodotLayeredPortrait2D.PropertyName` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-propertyname}

`public class GodotLayeredPortrait2D.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _additiveMaterial` | — |
| 字段 | `static readonly StringName _ownerThreadId` | — |
| 字段 | `static readonly StringName _stage` | — |
| 字段 | `static readonly StringName Paused` | — |
| 字段 | `static readonly StringName Phase` | — |
| 字段 | `static readonly StringName ReducedMotion` | — |
| 字段 | `static readonly StringName ShowStaticMaster` | — |

### `GodotLayeredPortrait2D.SignalName` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-signalname}

`public class GodotLayeredPortrait2D.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `LayeredMeshDeformer` {#type-gframework-godot-vfx-portraits-layeredmeshdeformer}

`public static class LayeredMeshDeformer`

纯托管分层立绘确定性网格形变核心：无 Godot 运行时依赖，负责参考网格生成、多模式柔性形变、 眨眼/脉冲曲线采样、局部高斯呼吸位移以及网格翻转与边长拉伸审计。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `float EvaluateBlinkAlpha(PortraitBlinkSpec blink, double phase, double loopDurationSeconds)` | 求值眨眼叠层在给定循环相位下的闭眼透明度（`[0, 1]`）：峰值位于 `PortraitBlinkSpec.BlinkPhase`，窗口外严格为 `0`。 返回：平滑钟形曲线采样透明度。 |
| 方法 | `float EvaluatePointDisplacementPx(PortraitLayerSpec layer, float nx, float ny, double phase, int canvasWidth, int canvasHeight)` | 计算指定归一化参考点在给定相位下相对于静态位置的欧氏像素位移量。 返回：欧氏像素位移距离（像素）。 |
| 方法 | `float EvaluatePulseOpacity(PortraitPulseSpec pulse, double phase)` | 求值透明度脉冲在给定循环相位下的当前不透明度（落在 `[MinOpacity, MaxOpacity]` 之间）。 返回：脉冲调制后的透明度值。 |
| 方法 | `PortraitLayerSpec ResolveEffectiveDeformLayer(PortraitRigSpec rig, PortraitLayerSpec layer)` | 解析图层在骨架上下文中的有效形变规范：若眨眼层声明了 `PortraitBlinkSpec.HeadLayerId`， 自动继承对应头部图层的锚点与运动参数，确保闭眼叠层始终紧锁移动中的面部。 返回：可直接用于顶点形变求值的有效 `PortraitLayerSpec`。 |
| 方法 | `PortraitMeshAuditResult AuditMeshIntegrity(PortraitLayerSpec layer, int phases, int cols, int rows, float aspectRatio)` | 对图层在完整循环的多个相位上执行网格拓扑与拉伸审计，检测三角形翻转与超限拉伸； 自动依据图层最高活跃谐波倍频扩增采样点数以避免高频形变周期混叠漏检，并在进入循环前拒绝超过 `512` 采样上限的请求。 返回：包含翻转计数、最小/最大边长拉伸比与综合合法结论的 `PortraitMeshAuditResult`。 |
| 方法 | `PortraitRestGrid BuildRestGrid(PortraitBounds bounds, int cols, int rows)` | 根据图层包围盒与细分行列数生成归一化静态参考网格与正向绕序三角形拓扑。 返回：构建完成的 `PortraitRestGrid`。 |
| 方法 | `Vector2 EvaluatePoint(PortraitLayerSpec layer, float nx, float ny, double phase, float aspectRatio)` | 在给定循环相位下求值单个归一化参考点经图层所有形变组件叠加后的归一化坐标。 返回：形变后的归一化二维坐标。 |
| 方法 | `void EvaluateVertices(PortraitLayerSpec layer, PortraitRestGrid restGrid, double phase, Span<Vector2> destination, float aspectRatio)` | 批量求值整个静态参考网格在指定相位下的形变顶点坐标，写入目标缓冲区。 |

### `PortraitBlinkSpec` {#type-gframework-godot-vfx-portraits-portraitblinkspec}

`public sealed class PortraitBlinkSpec`

眨眼叠层时间窗口与眼部区域规范。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitBlinkSpec()` | — |
| 属性 | `float BlinkDurationSec { get; set; }` | 获取或设置单次完整眨眼持续时长（秒，必须为正数，默认 `0.16f`）。 |
| 属性 | `float BlinkPhase { get; set; }` | 获取或设置眨眼闭眼峰值在主循环内的归一化相位（范围 `[0, 1]`，默认 `0.5f`）。 |
| 属性 | `IReadOnlyList<PortraitEyeEllipse> EyeEllipses { get; set; }` | 获取或设置眨眼覆盖的眼部椭圆集合。 |
| 属性 | `string? HeadLayerId { get; set; }` | 获取或设置关联的头部图层标识（可选）。 |
| 方法 | `void Validate(string paramName)` | 校验眨眼时长、峰值相位与全部眼部椭圆参数的合法性。 |

### `PortraitBounds` {#type-gframework-godot-vfx-portraits-portraitbounds}

`public readonly struct PortraitBounds`

归一化立绘图层包围盒（坐标范围 `[0, 1]`，要求 `X1 > X0` 且 `Y1 > Y0`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitBounds()` | 使用完整画布范围 `(0, 0, 1, 1)` 初始化包围盒。 |
| 构造函数 | `PortraitBounds(float X0, float Y0, float X1, float Y1)` | 归一化立绘图层包围盒（坐标范围 `[0, 1]`，要求 `X1 > X0` 且 `Y1 > Y0`）。 |
| 属性 | `float X0 { get; init; }` | 左边界归一化 X 坐标。 |
| 属性 | `float X1 { get; init; }` | 右边界归一化 X 坐标。 |
| 属性 | `float Y0 { get; init; }` | 上边界归一化 Y 坐标。 |
| 属性 | `float Y1 { get; init; }` | 下边界归一化 Y 坐标。 |
| 属性 | `PortraitBounds Full { get; }` | 获取覆盖整幅画布的默认归一化包围盒 `(0, 0, 1, 1)`。 |
| 方法 | `void Validate(string paramName)` | 校验包围盒边界是否为有限数、落在 `[0, 1]` 且满足正面积约束。 |

### `PortraitChestBounceSpec` {#type-gframework-godot-vfx-portraits-portraitchestbouncespec}

`public sealed class PortraitChestBounceSpec`

局部高斯呼吸起伏与轻微垂向惯性微弹规范，通过以 `PortraitChestBounceSpec.Cx`、`PortraitChestBounceSpec.Cy` 为中心、 以 `PortraitChestBounceSpec.Rx`、`PortraitChestBounceSpec.Ry` 为衰减半轴的高斯权重快速平滑衰减，显著降低对肩颈与外轮廓的牵连。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitChestBounceSpec()` | — |
| 属性 | `float BreathLift { get; set; }` | 获取或设置呼吸垂直抬升振幅（归一化画布坐标）。 |
| 属性 | `float BreathSwell { get; set; }` | 获取或设置呼吸径向扩张系数（设为 `0f` 时不产生任何径向膨胀）。 |
| 属性 | `float Cx { get; set; }` | 获取或设置高斯影响区中心归一化 X 坐标（默认 `0.5f`）。 |
| 属性 | `float Cy { get; set; }` | 获取或设置高斯影响区中心归一化 Y 坐标（默认 `0.5f`）。 |
| 属性 | `float JiggleAmp { get; set; }` | 获取或设置二次谐波微弹振幅（归一化画布坐标）。 |
| 属性 | `float Rx { get; set; }` | 获取或设置高斯椭圆水平半轴（必须为正数，默认 `0.08f`）。 |
| 属性 | `float Ry { get; set; }` | 获取或设置高斯椭圆垂直半轴（必须为正数，默认 `0.06f`）。 |
| 属性 | `int PeriodMult { get; set; }` | 获取或设置主循环内的整数周期倍率（必须 `>= 1`）。 |
| 方法 | `void Validate(string paramName)` | 校验高斯呼吸参数的有限性与正半轴约束。 |

### `PortraitDeformMode` {#type-gframework-godot-vfx-portraits-portraitdeformmode}

`public enum PortraitDeformMode`

分层立绘网格的形变模式，控制图层顶点如何响应周期摆动与锚点权重。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Linear` | 线性波模式：沿指定方向角传播平稳横向行波，适用于披风、飘带与轻质布料。 |
| 字段 | `Rigid` | 刚体模式：不产生柔性网格摆动，仅跟随刚性枢轴或局部呼吸位姿。 |
| 字段 | `SplineFlow` | 样条悬臂流模式：以固定根部为悬臂梁产生 C∞ 光滑弯曲形变，适用于长发、衣摆与丝带。 |
| 字段 | `StrandFlow` | 发束流动模式：沿发丝方向做带弧长补偿的横向摆动，抑制非物理橡皮筋拉伸。 |

### `PortraitEyeEllipse` {#type-gframework-godot-vfx-portraits-portraiteyeellipse}

`public readonly struct PortraitEyeEllipse`

归一化眼部椭圆区域描述，用于眨眼叠层的区域定位与校验。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitEyeEllipse(float Cx, float Cy, float Rx, float Ry)` | 归一化眼部椭圆区域描述，用于眨眼叠层的区域定位与校验。 |
| 属性 | `float Cx { get; init; }` | 椭圆中心归一化 X 坐标。 |
| 属性 | `float Cy { get; init; }` | 椭圆中心归一化 Y 坐标。 |
| 属性 | `float Rx { get; init; }` | 椭圆水平半轴（必须为正数）。 |
| 属性 | `float Ry { get; init; }` | 椭圆垂直半轴（必须为正数）。 |
| 方法 | `void Validate(string paramName)` | 校验眼部椭圆中心与半轴参数合法性。 |

### `PortraitGlintSpec` {#type-gframework-godot-vfx-portraits-portraitglintspec}

`public sealed class PortraitGlintSpec`

金属/晶面扫光着色器参数规范，对应立绘扫光材质的 uniform 契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitGlintSpec()` | — |
| 属性 | `float DarkBoost { get; set; }` | 获取或设置暗部提亮补偿（范围 `[0, 1]`，默认 `0.25f`）。 |
| 属性 | `float DirX { get; set; }` | 获取或设置扫光方向向量 X 分量（默认 `0.75f`）。 |
| 属性 | `float DirY { get; set; }` | 获取或设置扫光方向向量 Y 分量（默认 `0.66f`）。 |
| 属性 | `float PhaseOffset { get; set; }` | 获取或设置归一化相位偏移。 |
| 属性 | `float Strength { get; set; }` | 获取或设置扫光高光强度（范围 `[0, 2]`，默认 `0.6f`）。 |
| 属性 | `float SweepSpan { get; set; }` | 获取或设置扫光总行程跨度（必须为正数，默认 `1.5f`）。 |
| 属性 | `float SweepStart { get; set; }` | 获取或设置扫光起始位置（默认 `-0.25f`）。 |
| 属性 | `int PeriodMult { get; set; }` | 获取或设置主循环内的整数周期倍率（必须 `>= 1`）。 |
| 方法 | `void Validate(string paramName)` | 校验扫光强度、方向、跨度与周期倍率参数合法性。 |

### `PortraitLayerKind` {#type-gframework-godot-vfx-portraits-portraitlayerkind}

`public enum PortraitLayerKind`

分层立绘图层的渲染与语义类别。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Background` | 背景图层。 |
| 字段 | `Blink` | 眨眼闭眼叠层，随周期性眨眼窗口平滑淡入淡出。 |
| 字段 | `Glow` | 自发光叠层，默认采用加法混合并可配合脉冲透明度。 |
| 字段 | `Part` | 主体或可动部件图层（躯干、头部、发丝、服饰、配饰等）。 |

### `PortraitLayerSpec` {#type-gframework-godot-vfx-portraits-portraitlayerspec}

`public sealed class PortraitLayerSpec`

单个分层立绘图层的完整绑定规范，涵盖纹理路径、语义类别、包围盒及所有可选运动与视觉调制组件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitLayerSpec()` | — |
| 属性 | `float Opacity { get; set; }` | 获取或设置基础不透明度（范围 `[0, 1]`，默认 `1f`）。 |
| 属性 | `float ZDepth { get; set; }` | 获取或设置图层渲染深度（值越大越靠前）。 |
| 属性 | `PortraitBlinkSpec? Blink { get; set; }` | 获取或设置可选的眨眼叠层参数。 |
| 属性 | `PortraitBounds Bounds { get; set; }` | 获取或设置图层在画布中的归一化包围盒（默认覆盖整幅画布）。 |
| 属性 | `PortraitChestBounceSpec? ChestBounce { get; set; }` | 获取或设置可选的局部高斯呼吸微弹参数。 |
| 属性 | `PortraitGlintSpec? Glint { get; set; }` | 获取或设置可选的扫光着色器参数。 |
| 属性 | `PortraitLayerKind Kind { get; set; }` | 获取或设置图层语义与混合类别（默认 `PortraitLayerKind.Part`）。 |
| 属性 | `PortraitMotionSpec? Motion { get; set; }` | 获取或设置可选的刚性/半刚性周期运动参数。 |
| 属性 | `PortraitParentPivotSpec? ParentPivot { get; set; }` | 获取或设置可选的父级枢轴联动参数。 |
| 属性 | `PortraitPinSpec? Pin { get; set; }` | 获取或设置可选的根部锚定钉点定义。 |
| 属性 | `PortraitPulseSpec? Pulse { get; set; }` | 获取或设置可选的透明度脉冲参数。 |
| 属性 | `PortraitSwaySpec? Sway { get; set; }` | 获取或设置可选的柔性摆动形变参数。 |
| 属性 | `string Id { get; set; }` | 获取或设置图层在当前立绘骨架内的唯一标识。 |
| 属性 | `string? Role { get; set; }` | 获取或设置可选的语义角色标签（如 `"hair_front"`、`"torso"`）。 |
| 属性 | `string? TexturePath { get; set; }` | 获取或设置可选的纹理相对文件名或资源路径（例如 `"02_body.png"`）。 |
| 方法 | `void Validate(string paramName)` | 校验图层自身属性与全部非空子规范的完整性与数值边界。 |

### `PortraitMeshAuditResult` {#type-gframework-godot-vfx-portraits-portraitmeshauditresult}

`public readonly struct PortraitMeshAuditResult`

分层立绘网格完整性审计结果，报告采样周期内的翻转三角形数量与边长拉伸极值。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitMeshAuditResult(int FlippedTriangles, float MinEdgeStretch, float MaxEdgeStretch, bool IsValid)` | 分层立绘网格完整性审计结果，报告采样周期内的翻转三角形数量与边长拉伸极值。 |
| 属性 | `bool IsValid { get; init; }` | 是否同时满足零翻转且边长拉伸比落在 `[0.65, 1.35]` 安全区间内。 |
| 属性 | `float MaxEdgeStretch { get; init; }` | 全部采样相位中观测到的最大边长拉伸比。 |
| 属性 | `float MinEdgeStretch { get; init; }` | 全部采样相位中观测到的最小边长拉伸比。 |
| 属性 | `int FlippedTriangles { get; init; }` | 全部采样相位中累计出现非正有向面积的翻转三角形数。 |

### `PortraitMotionSpec` {#type-gframework-godot-vfx-portraits-portraitmotionspec}

`public sealed class PortraitMotionSpec`

图层刚性/半刚性周期运动规范，支持绕锚定根点的钟摆旋转与轻微垂直漂浮。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitMotionSpec()` | — |
| 属性 | `bool FloatEnabled { get; set; }` | 获取或设置是否启用轻微垂直悬浮位移。 |
| 属性 | `float PendulumDeg { get; set; }` | 获取或设置钟摆最大摆角（角度制）。 |
| 属性 | `float PhaseOffset { get; set; }` | 获取或设置归一化相位偏移。 |
| 属性 | `int PeriodMult { get; set; }` | 获取或设置主循环内的整数周期倍率（必须 `>= 1`）。 |
| 方法 | `void Validate(string paramName)` | 校验运动参数的数值合法性。 |

### `PortraitParentPivotSpec` {#type-gframework-godot-vfx-portraits-portraitparentpivotspec}

`public readonly struct PortraitParentPivotSpec`

父级联动枢轴规范：使子图层整体跟随父部件枢轴做刚性钟摆旋转。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitParentPivotSpec(float X, float Y, float PendulumDeg, int PeriodMult, float PhaseOffset)` | 父级联动枢轴规范：使子图层整体跟随父部件枢轴做刚性钟摆旋转。 |
| 属性 | `float PendulumDeg { get; init; }` | 父级钟摆最大摆角（角度制）。 |
| 属性 | `float PhaseOffset { get; init; }` | 归一化相位偏移。 |
| 属性 | `float X { get; init; }` | 父级枢轴归一化 X 坐标。 |
| 属性 | `float Y { get; init; }` | 父级枢轴归一化 Y 坐标。 |
| 属性 | `int PeriodMult { get; init; }` | 主循环内的整数周期倍率（必须 `>= 1`）。 |
| 方法 | `void Validate(string paramName)` | 校验父级枢轴坐标、摆角与周期倍率合法性。 |

### `PortraitPinSpec` {#type-gframework-godot-vfx-portraits-portraitpinspec}

`public readonly struct PortraitPinSpec`

图层锚定骨骼/钉点定义：由根点 `(X0, Y0)` 指向末端 `(X1, Y1)`，并指定完全锁定半径与过渡影响半径。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitPinSpec(float X0, float Y0, float X1, float Y1, float FixedRadius, float InfluenceRadius)` | 图层锚定骨骼/钉点定义：由根点 `(X0, Y0)` 指向末端 `(X1, Y1)`，并指定完全锁定半径与过渡影响半径。 |
| 属性 | `float FixedRadius { get; init; }` | 根部完全锁定半径（归一化距离，默认 `0.05f`）。 |
| 属性 | `float InfluenceRadius { get; init; }` | 平滑过渡至满权重的影响半径（归一化距离，默认 `0.25f`）。 |
| 属性 | `float X0 { get; init; }` | 锚定根点归一化 X 坐标。 |
| 属性 | `float X1 { get; init; }` | 锚定轴向末端归一化 X 坐标。 |
| 属性 | `float Y0 { get; init; }` | 锚定根点归一化 Y 坐标。 |
| 属性 | `float Y1 { get; init; }` | 锚定轴向末端归一化 Y 坐标。 |
| 方法 | `void Validate(string paramName)` | 校验锚点坐标与半径参数的有限性与顺序约束。 |

### `PortraitPulseSpec` {#type-gframework-godot-vfx-portraits-portraitpulsespec}

`public sealed class PortraitPulseSpec`

图层周期透明度脉冲规范，常用于自发光与呼吸微光图层。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitPulseSpec()` | — |
| 属性 | `float MaxOpacity { get; set; }` | 获取或设置最高透明度（范围 `[0, 1]` 且不得小于 `PortraitPulseSpec.MinOpacity`，默认 `1f`）。 |
| 属性 | `float MinOpacity { get; set; }` | 获取或设置最低透明度（范围 `[0, 1]`，默认 `0.5f`）。 |
| 属性 | `float PhaseOffset { get; set; }` | 获取或设置归一化相位偏移。 |
| 属性 | `int PeriodMult { get; set; }` | 获取或设置主循环内的整数周期倍率（必须 `>= 1`）。 |
| 方法 | `void Validate(string paramName)` | 校验脉冲透明度上下限与周期倍率合法性。 |

### `PortraitRestGrid` {#type-gframework-godot-vfx-portraits-portraitrestgrid}

`public sealed class PortraitRestGrid`

图层静态参考网格，保存归一化顶点位置、对应 UV 坐标与三角形索引拓扑。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitRestGrid(Vector2[] restPositions, Vector2[] uvs, int[] indices, int cols, int rows)` | 使用预构建的顶点、UV 与三角形索引初始化静态网格实例。 |
| 属性 | `int Cols { get; }` | 获取网格列数。 |
| 属性 | `int Rows { get; }` | 获取网格行数。 |
| 属性 | `int[] Indices { get; }` | 获取三角形拓扑索引数组（长度为 `Cols * Rows * 6`）。 |
| 属性 | `Vector2[] RestPositions { get; }` | 获取归一化静态顶点坐标数组。 |
| 属性 | `Vector2[] Uvs { get; }` | 获取归一化纹理坐标数组。 |

### `PortraitRigParser` {#type-gframework-godot-vfx-portraits-portraitrigparser}

`public static class PortraitRigParser`

纯托管分层立绘骨架 JSON 解析器：零反射读取并校验为 `PortraitRigSpec`，不依赖 Godot 原生运行时。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `PortraitRigSpec Parse(string json)` | 解析并校验分层立绘骨架 JSON 文本。 返回：校验通过的 `PortraitRigSpec` 实例。 |

### `PortraitRigSpec` {#type-gframework-godot-vfx-portraits-portraitrigspec}

`public sealed class PortraitRigSpec`

纯托管分层立绘骨架规范，定义画布尺寸、无缝循环时长、网格细分密度以及全部有序图层声明。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitRigSpec()` | — |
| 属性 | `double LoopDurationSeconds { get; set; }` | 获取或设置主动画无缝循环周期（秒，必须为正有限数，默认 `4.0`）。 |
| 属性 | `int CanvasHeight { get; set; }` | 获取或设置逻辑画布高度（像素，必须为正数，默认 `1024`）。 |
| 属性 | `int CanvasWidth { get; set; }` | 获取或设置逻辑画布宽度（像素，必须为正数，默认 `1024`）。 |
| 属性 | `int GridCols { get; set; }` | 获取或设置图层变形网格列数（范围 `[2, 32]`，默认 `12`）。 |
| 属性 | `int GridRows { get; set; }` | 获取或设置图层变形网格行数（范围 `[2, 32]`，默认 `12`）。 |
| 属性 | `int SchemaVersion { get; set; }` | 获取或设置清单 schema 版本号（固定为 `PortraitRigSpec.SupportedSchemaVersion`）。 |
| 属性 | `IReadOnlyList<PortraitLayerSpec> Layers { get; set; }` | 获取或设置立绘包含的全部图层规范列表。 |
| 方法 | `void Validate(string paramName)` | 校验骨架规范与全部图层定义的完整性、唯一性与边界合法性。 |
| 字段 | `const int MaxGridSubdivisions` | 允许的最大网格细分列/行数。 |
| 字段 | `const int MinGridSubdivisions` | 允许的最小网格细分列/行数。 |
| 字段 | `const int SupportedSchemaVersion` | 当前支持的分层立绘骨架清单 schema 版本号。 |

### `PortraitSwaySpec` {#type-gframework-godot-vfx-portraits-portraitswayspec}

`public sealed class PortraitSwaySpec`

图层柔性摆动参数规范，控制形变模式、振幅、波频、整数周期倍率及发束散布度。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PortraitSwaySpec()` | — |
| 属性 | `float Amplitude { get; set; }` | 获取或设置归一化摆动振幅（必须非负）。 |
| 属性 | `float DirectionDeg { get; set; }` | 获取或设置主行波方向角（角度制）。 |
| 属性 | `float Irregularity { get; set; }` | 获取或设置高次谐波扰动不规则度（范围 `[0, 1]`）。 |
| 属性 | `float PhaseOffset { get; set; }` | 获取或设置归一化相位偏移（`1.0` 表示一个完整周期）。 |
| 属性 | `float StrandSpread { get; set; }` | 获取或设置发束横向相位散布系数（范围 `[0, 3]`，默认 `1f`）。 |
| 属性 | `float WaveFreq { get; set; }` | 获取或设置空间波频（必须非负，默认 `1f`）。 |
| 属性 | `int PeriodMult { get; set; }` | 获取或设置主循环内的整数周期倍率（必须 `>= 1` 以保证无缝循环）。 |
| 属性 | `PortraitDeformMode Mode { get; set; }` | 获取或设置网格形变模式（默认 `PortraitDeformMode.Rigid`）。 |
| 方法 | `void Validate(string paramName)` | 校验摆动参数的枚举合法性与数值边界。 |

## `GFramework.Godot.Vfx.Preview` {#ns-gframework-godot-vfx-preview}

### `VisualWorkbenchSnapshots` {#type-gframework-godot-vfx-preview-visualworkbenchsnapshots}

`public sealed class VisualWorkbenchSnapshots`

纯托管确定性 A/B 参数快照存储：用于在视觉调参工作台中登记默认值、切换 A/B 对比槽位并导出与默认值的差异行。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `VisualWorkbenchSnapshots()` | — |
| 属性 | `bool HasSlotA { get; }` | 获取是否已保存 A 槽位快照。 |
| 属性 | `bool HasSlotB { get; }` | 获取是否已保存 B 槽位快照。 |
| 属性 | `string ActiveSlot { get; }` | 获取当前生效槽位标签（`"Default"`、`"A"`、`"B"` 或 `"Custom"`）。 |
| 方法 | `bool ApplySlotA()` | 将 A 槽位快照恢复为当前参数。 返回：若 A 槽位已保存并成功应用则返回 `true`，否则返回 `false`。 |
| 方法 | `bool ApplySlotB()` | 将 B 槽位快照恢复为当前参数。 返回：若 B 槽位已保存并成功应用则返回 `true`，否则返回 `false`。 |
| 方法 | `bool TryGetValue(string key, out double value)` | 尝试读取指定参数的当前值。 返回：若参数存在则返回 `true`，否则返回 `false`。 |
| 方法 | `double GetValue(string key)` | 读取指定参数的当前值。 返回：该参数当前的数值。 |
| 方法 | `IReadOnlyList<string> ExportDiffLines()` | 导出所有当前值相对已登记默认值偏差超过 `1e-6`（以及无默认值的自定义键）的参数行， 按序数排序并以 `CultureInfo.InvariantCulture` 格式化为单行 `key = value`（转义键中的回车与换行符，保留字面反斜杠）。 返回：按序数排序的差异参数行只读列表。 |
| 方法 | `string ToggleAB()` | 在已保存的 A/B 槽位间切换并返回切换后生效的槽位标签（`"A"` 或 `"B"`）。 返回：切换后生效的槽位标签（`"A"` 或 `"B"`）。 |
| 方法 | `void RegisterDefault(string key, double value)` | 登记参数默认值；若该参数尚无当前值或当前仍处于默认槽位，则同步更新当前值。 |
| 方法 | `void ResetToDefaults()` | 将当前参数重置为所有已登记的默认值，并将活跃槽位设为 `"Default"`（保留已保存的 A/B 快照）。 |
| 方法 | `void SaveSlotA()` | 将当前全部参数快照保存至 A 槽位，并激活 `"A"`。 |
| 方法 | `void SaveSlotB()` | 将当前全部参数快照保存至 B 槽位，并激活 `"B"`。 |
| 方法 | `void SetValue(string key, double value)` | 更新指定参数的当前值并将活跃槽位标记为 `"Custom"`。 |
| 字段 | `const string CustomSlotLabel` | 自定义编辑状态标签。 |
| 字段 | `const string DefaultSlotLabel` | 默认参数槽位标签。 |
| 字段 | `const string SlotALabel` | A 对比槽位标签。 |
| 字段 | `const string SlotBLabel` | B 对比槽位标签。 |

## `GFramework.Godot.Vfx.Rendering` {#ns-gframework-godot-vfx-rendering}

### `DualLayerBurstOverlay` {#type-gframework-godot-vfx-rendering-duallayerburstoverlay}

`public class DualLayerBurstOverlay`

双层（普通 Alpha 底纹 + Additive 加法辉光）池化爆发特效覆盖节点（`Node2D`）： 使用两套受容量约束的 `GodotSprite2DPool` 零分配复用精灵节点，并在 `DualLayerBurstOverlay._ExitTree()` 中 完整回收对象池与共享加法混合材质，防止原生节点与着色器材质泄漏。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DualLayerBurstOverlay()` | — |
| 属性 | `bool AutoUpdate { get; set; }` | 获取或设置是否在 `DualLayerBurstOverlay._Process(double)` 中自动推进爆发动画（默认 `true`）； 设为 `false` 时可由外部确定性或顿帧时钟显式调用 `DualLayerBurstOverlay.Step(double)` 驱动。 |
| 属性 | `bool UseDualLayerGlowShader { get; set; }` | 获取或设置加法层默认是否使用 `GodotVisualShaders.CreateDualLayerGlowMaterial()` 着色器爆发模式（默认 `false` 使用常规加法混合材质）。 |
| 属性 | `int ActiveBurstCount { get; }` | 获取当前处于活跃播放状态的爆发特效数量。 |
| 属性 | `int MaxConcurrentBursts { get; set; }` | 获取或设置允许同时活跃的双层爆发实例上限（至少为 1，默认 `32`）。 |
| 属性 | `VfxCoordinateSpace CoordinateSpace { get; set; }` | 获取或设置爆发位置所使用的坐标系（默认 `VfxCoordinateSpace.Local`； 设为 `VfxCoordinateSpace.Global` 时通过 `Node2D.GlobalPosition` 定位）。 |
| 方法 | `bool ResolveUseGlowShader(DualLayerBurstSpec spec, bool overlayDefaultUseGlowShader)` | 解析单次爆发请求是否启用双层加法自发光着色器模式（纯托管可测试辅助）。 返回：启用着色器爆发模式返回 `true`。 |
| 方法 | `bool SpawnBurst(DualLayerBurstSpec spec)` | 按给定规格在双层对象池中生成一个爆发特效；若已达到并发上限或两层纹理均为空则返回 `false`。 返回：成功生成返回 `true`。 |
| 方法 | `DualLayerBurstSample EvaluateBurstSample(double ageSeconds, double durationSeconds, float startScale, float endScale, float additiveScaleMultiplier, bool reducedMotion)` | 计算指定存活时刻下双层爆发特效的缩放与不透明度曲线采样（纯托管静态方法，便于单元测试）。 返回：当前时刻采样结果。 |
| 方法 | `float EvaluateGlowShaderIntensity(float baseIntensity, float additiveOpacity)` | 计算着色器爆发模式下当前帧应当写入 `intensity` uniform 的安全衰减亮度值（纯托管可测试辅助）。 返回：有限非负的实时辉光强度。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void Clear()` | 立即停用并归还全部活跃爆发实例至对象池。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void Step(double scaledDelta)` | 使用外部已缩放的帧增量推进所有活跃爆发动画并回收过期实例。 |
| 方法 | `void Step(double scaledDelta, bool reducedMotion)` | 使用外部已缩放的帧增量与显式减少动态标志推进所有活跃爆发动画并回收过期实例。 |

### `DualLayerBurstOverlay.GodotInternal` {#type-gframework-godot-vfx-rendering-duallayerburstoverlay-godotinternal}

`protected static class DualLayerBurstOverlay.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `DualLayerBurstOverlay.MethodName` {#type-gframework-godot-vfx-rendering-duallayerburstoverlay-methodname}

`public class DualLayerBurstOverlay.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ApplySpritePosition` | — |
| 字段 | `static readonly StringName Clear` | — |
| 字段 | `static readonly StringName EnsureLayersAndPools` | — |
| 字段 | `static readonly StringName EvaluateGlowShaderIntensity` | — |
| 字段 | `static readonly StringName Step` | — |

### `DualLayerBurstOverlay.PropertyName` {#type-gframework-godot-vfx-rendering-duallayerburstoverlay-propertyname}

`public class DualLayerBurstOverlay.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _additiveLayer` | — |
| 字段 | `static readonly StringName _additiveMaterial` | — |
| 字段 | `static readonly StringName _alphaLayer` | — |
| 字段 | `static readonly StringName _maxConcurrentBursts` | — |
| 字段 | `static readonly StringName ActiveBurstCount` | — |
| 字段 | `static readonly StringName AutoUpdate` | — |
| 字段 | `static readonly StringName CoordinateSpace` | — |
| 字段 | `static readonly StringName MaxConcurrentBursts` | — |
| 字段 | `static readonly StringName UseDualLayerGlowShader` | — |

### `DualLayerBurstOverlay.SignalName` {#type-gframework-godot-vfx-rendering-duallayerburstoverlay-signalname}

`public class DualLayerBurstOverlay.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `DualLayerBurstSample` {#type-gframework-godot-vfx-rendering-duallayerburstsample}

`public readonly struct DualLayerBurstSample`

双层爆发视觉特效在指定存活时刻的纯托管缩放与不透明度采样结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DualLayerBurstSample(float NormalizedAge, float AlphaScale, float AdditiveScale, float AlphaOpacity, float AdditiveOpacity, bool IsExpired)` | 双层爆发视觉特效在指定存活时刻的纯托管缩放与不透明度采样结果。 |
| 属性 | `bool IsExpired { get; init; }` | 爆发寿命是否已结束。 |
| 属性 | `float AdditiveOpacity { get; init; }` | 加法辉光层当前不透明度系数（`[0, 1]`）。 |
| 属性 | `float AdditiveScale { get; init; }` | 加法辉光层当前缩放倍率。 |
| 属性 | `float AlphaOpacity { get; init; }` | 底纹层当前不透明度系数（`[0, 1]`）。 |
| 属性 | `float AlphaScale { get; init; }` | 底纹层当前缩放倍率。 |
| 属性 | `float NormalizedAge { get; init; }` | 归一化存活进度（`[0, 1]`）。 |

### `DualLayerBurstSpec` {#type-gframework-godot-vfx-rendering-duallayerburstspec}

`public sealed class DualLayerBurstSpec`

双层（普通 Alpha 底纹层 + Additive 加法辉光层）瞬态爆发视觉特效的生成规格。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DualLayerBurstSpec(Vector2 Position, Texture2D? AlphaTexture, Texture2D? AdditiveTexture, Color AlphaColor, Color AdditiveColor, float StartScale, float EndScale, float DurationSeconds, float RotationRadians, float AdditiveScaleMultiplier)` | 双层（普通 Alpha 底纹层 + Additive 加法辉光层）瞬态爆发视觉特效的生成规格。 |
| 属性 | `bool? UseGlowShader { get; init; }` | 获取或设置是否强制使用 `GodotVisualShaders.CreateDualLayerGlowMaterial()` 着色器爆发模式； 为 `null` 时继承覆盖层的 `DualLayerBurstOverlay.UseDualLayerGlowShader` 默认配置。 |
| 属性 | `Color AdditiveColor { get; init; }` | 加法辉光层初始调制颜色。 |
| 属性 | `Color AlphaColor { get; init; }` | 底纹层初始调制颜色。 |
| 属性 | `Color? GlowCoreColor { get; init; }` | 获取或设置着色器爆发模式下的可选中心核心颜色；为空时使用偏白加亮的 `DualLayerBurstSpec.AdditiveColor`。 |
| 属性 | `float AdditiveScaleMultiplier { get; init; }` | 加法辉光层相对底纹层的额外缩放系数（默认 `1.15f`）。 |
| 属性 | `float DurationSeconds { get; init; }` | 爆发总持续时长（秒，默认 `0.35f`）。 |
| 属性 | `float EndScale { get; init; }` | 结束缩放倍率（默认 `1.6f`）。 |
| 属性 | `float GlowCoreRadius { get; init; }` | 获取或设置着色器爆发模式下的中心白炽核心半径（默认 `0.22f`）。 |
| 属性 | `float GlowIntensity { get; init; }` | 获取或设置着色器爆发模式下的基础辉光强度倍率（默认 `1.2f`）。 |
| 属性 | `float GlowSoftness { get; init; }` | 获取或设置着色器爆发模式下的外圈柔化衰减指数（默认 `1.8f`）。 |
| 属性 | `float RotationRadians { get; init; }` | 初始旋转弧度（默认 `0f`）。 |
| 属性 | `float StartScale { get; init; }` | 起始缩放倍率（默认 `0.5f`）。 |
| 属性 | `Texture2D? AdditiveTexture { get; init; }` | 加法混合辉光层纹理（可为空表示仅播放底纹层）。 |
| 属性 | `Texture2D? AlphaTexture { get; init; }` | 普通混合底纹层纹理（可为空表示仅播放辉光层）。 |
| 属性 | `Vector2 Position { get; init; }` | 爆发中心的局部或世界坐标。 |

### `GodotMultiMesh2DBuffer` {#type-gframework-godot-vfx-rendering-godotmultimesh2dbuffer}

`public sealed class GodotMultiMesh2DBuffer`

可复用、自动按 2 的幂扩容并支持保底缩容的 2D `MultiMesh` 批量绘制缓冲区： 通过每帧 `GodotMultiMesh2DBuffer.BeginFrame()` -&gt; `GodotMultiMesh2DBuffer.Push(Transform2D, Color?, Color?)` -&gt; `GodotMultiMesh2DBuffer.Flush()` 流程， 将全部实例打包为连续 `float[]` 后通过单次 `MultiMesh.Buffer` 赋值批量提交至 GPU， 消除逐实例原生互调开销，并支持自定义裁剪包围盒（`GodotMultiMesh2DBuffer.CustomAabb`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotMultiMesh2DBuffer(MultiMesh multiMesh, int initialCapacity, bool useColors, bool useCustomData)` | 初始化 2D 批量实例缓冲区并配置关联的 `MultiMesh`。 |
| 属性 | `Aabb? CustomAabb { get; set; }` | 获取或设置可选的自定义渲染裁剪包围盒（`MultiMesh.CustomAabb`）； 设置后将在 `GodotMultiMesh2DBuffer.Flush()` 时同步到 `MultiMesh`，防止屏幕外原点实例被错误视锥裁剪。 |
| 属性 | `int Capacity { get; }` | 获取当前缓冲区容量（实例数）。 |
| 属性 | `int Count { get; }` | 获取当前帧已压入的实例数量。 |
| 属性 | `int FloatsPerInstance { get; }` | 获取单个实例在打包浮点缓冲中占用的 `float` 数量（8、12 或 16）。 |
| 属性 | `int ShrinkFloorCapacity { get; set; }` | 获取或设置自动缩容与 `GodotMultiMesh2DBuffer.TrimExcess()` 保留的最小实例容量下限（至少为 1）。 |
| 属性 | `int ShrinkHysteresisFrames { get; set; }` | 获取或设置连续低水位多少帧后自动减半缩容（默认 `60` 帧；设为 `0` 禁用自动缩容）。 |
| 属性 | `ReadOnlySpan<float> StagingBuffer { get; }` | 获取当前帧已写入的连续浮点暂存视图（长度等于 `Count * FloatsPerInstance`）。 |
| 方法 | `Aabb ComputeBounds2D(ReadOnlySpan<float> buffer, int count, int stride, float padding)` | 从已打包的 2D 实例浮点缓冲区计算覆盖所有实例原点的 3D `Aabb`（纯托管静态方法）。 返回：覆盖所有实例原点的 `Aabb`；无实例时返回空包围盒。 |
| 方法 | `int ComputeFloatsPerInstance(bool useColors, bool useCustomData)` | 计算 2D MultiMesh 单个实例在 `MultiMesh.Buffer` 中的浮点步长（纯托管静态方法，便于单元测试）。 返回：每实例占用的 `float` 个数（8、12 或 16）。 |
| 方法 | `int ComputeNextCapacity(int currentCapacity, int requiredCount)` | 计算按 2 的幂向上增长的目标容量（纯托管静态方法，便于单元测试）。 返回：不小于 `requiredCount` 的目标容量。 |
| 方法 | `int ComputeNextShrinkCapacity(int currentCapacity, int requiredCount, int shrinkFloor)` | 根据当前容量、所需实例数与保底容量计算缩容后的目标容量（始终不小于 `shrinkFloor`，纯托管静态方法）。 返回：缩容后的目标容量；无需缩容时返回 `currentCapacity`。 |
| 方法 | `void BeginFrame()` | 重置当前帧写入游标，准备写入新一帧实例数据。 |
| 方法 | `void Flush()` | 通过单次 `MultiMesh.Buffer` 批量上传将本帧压入的全部实例提交至 GPU， 更新 `MultiMesh.VisibleInstanceCount`，并按需应用 `GodotMultiMesh2DBuffer.CustomAabb` 与低水位保底缩容。 |
| 方法 | `void PackInstance2D(Span<float> destination, int instanceIndex, Transform2D transform, bool useColors, Color color, bool useCustomData, Color customData)` | 按 Godot 4 `TransformFormatEnum.Transform2D` 原生内存布局将单个实例打包至目标浮点切片 （纯托管静态方法，便于单元测试）。 |
| 方法 | `void Push(Transform2D transform, Color? color, Color? customData)` | 向当前帧缓冲区追加一个 2D 实例变换与可选颜色及自定义数据。 |
| 方法 | `void TrimExcess()` | 立即将缓冲区容量收缩至不低于当前实例数与 `GodotMultiMesh2DBuffer.ShrinkFloorCapacity` 的最小 2 的幂容量。 |

### `GodotPingPongBlurBuffer` {#type-gframework-godot-vfx-rendering-godotpingpongblurbuffer}

`public sealed class GodotPingPongBlurBuffer`

通用多级 `SubViewport` 双 Kawase 模糊缓冲管线（适配 `gl_compatibility` 渲染后端）： 按 `GodotPingPongBlurBuffer.Iterations` 真实装配并逐级执行全部降采样与升采样通道（共 `Iterations * 2` 级离屏视口）， 提供纯托管尺寸/通道计划计算与确定性零 RID 泄漏的释放封装。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotPingPongBlurBuffer(int downsampleFactor, int iterations, float baseBlurOffset, int minDimension, int maxDimension)` | 初始化多级 `SubViewport` 双 Kawase 模糊缓冲配置。 |
| 属性 | `bool IsAttached { get; }` | 获取一个值，指示全部多级模糊视口是否已挂载且有效。 |
| 属性 | `bool IsDisposed { get; }` | 获取一个值，指示当前缓冲是否已释放。 |
| 属性 | `float BaseBlurOffset { get; }` | 获取基准 Kawase 采样像素偏移。 |
| 属性 | `int DownsampleFactor { get; }` | 获取首级降采样倍率。 |
| 属性 | `int Iterations { get; }` | 获取双 Kawase 迭代组数。 |
| 属性 | `int LastExecutedPassCount { get; }` | 获取最近一次 `GodotPingPongBlurBuffer.Execute(Texture2D, Vector2I?)` 实际调度的通道数量。 |
| 属性 | `int MaxDimension { get; }` | 获取离屏缓冲最大像素边长。 |
| 属性 | `int MinDimension { get; }` | 获取离屏缓冲最小像素边长。 |
| 属性 | `int PassCount { get; }` | 获取配置的完整通道总数（`Iterations * 2`）。 |
| 属性 | `Vector2I CurrentBufferSize { get; }` | 获取当前生效的基准输出离屏缓冲尺寸；尚未装配或已释放时为 `Vector2I.Zero`。 |
| 属性 | `ViewportTexture? OutputTexture { get; }` | 获取最近一次渲染输出的 `ViewportTexture`；尚未执行渲染或已释放时为 `null`。 |
| 方法 | `bool EnsureSize(Vector2I sourceSize)` | 按源画面尺寸惰性调整全部多级离屏缓冲尺寸；源尺寸未变化时零分配直接复用缓存计划。 返回：实际发生了尺寸调整时返回 `true`。 |
| 方法 | `bool ShouldResizeBuffer(Vector2I currentSize, Vector2I desiredSize)` | 判断缓冲是否需要执行重建/调尺寸操作（纯托管静态方法，避免每帧重复触发视口重建）。 返回：目标尺寸有效且与当前尺寸不同时返回 `true`。 |
| 方法 | `ValueTuple<int, float, Vector2I>[] ComputeDualKawasePassPlan(Vector2I sourceSize, int downsampleFactor, int iterations, float baseOffset, float stepIncrement, int minDimension, int maxDimension)` | 计算完整多级双 Kawase 模糊计划（每级通道模式、像素偏移及逐级减半/回升的离屏视口尺寸，纯托管静态方法）。 返回：按执行顺序排列的各级通道参数与视口尺寸数组。 |
| 方法 | `ValueTuple<int, float>[] ComputeDualKawaseSchedule(int iterations, float baseOffset, float stepIncrement)` | 生成对称双 Kawase 降采样（`PassMode = 0`）与升采样（`PassMode = 1`）通道调度序列（纯托管静态方法）。 返回：长度为 `iterations * 2` 的通道模式与偏移数组。 |
| 方法 | `Vector2I ComputeBufferSize(Vector2I sourceSize, int downsampleFactor, int minDimension, int maxDimension)` | 根据源视口像素尺寸与降采样倍率计算安全的离屏缓冲尺寸（纯托管静态方法，便于单元测试）。 返回：夹取至安全范围的缓冲像素尺寸。 |
| 方法 | `ViewportTexture? Execute(Texture2D? sourceTexture, Vector2I? sourceSizeOverride)` | 将源纹理送入完整多级双 Kawase 通道管线（共 `GodotPingPongBlurBuffer.PassCount` 个降/升采样通道）并触发单帧链式渲染，返回最终模糊输出纹理。 返回：最终输出的 `ViewportTexture`；未挂载或输入无效时返回 `null`。 |
| 方法 | `void Attach(Node hostParent, Vector2I initialSourceSize)` | 在宿主父节点下按 `GodotPingPongBlurBuffer.PassCount` 挂载完整多级 `SubViewport` 与配套双 Kawase 全屏矩形（幂等调用）。 |
| 方法 | `void Dispose()` | 释放全部受管 `SubViewport`、矩形节点与材质引用（幂等，防止孤儿节点与 RID 泄漏）。 |

### `GodotVisualAssetRegistry<TAsset>` {#type-gframework-godot-vfx-rendering-godotvisualassetregistry-1}

`public sealed class GodotVisualAssetRegistry<TAsset>`

线程安全的通用视觉资源注册与缓存表：统一管理贴图、图集、材质与着色器等表现资源的键值注册、路径别名解析、 可选有界 LRU 淘汰、缺失资源占位回退以及按对象引用身份计数的所有权安全释放。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotVisualAssetRegistry(Func<string, TAsset?>? loader, Func<string, TAsset>? fallbackFactory, Action<TAsset>? disposer, int maxEntries, IEqualityComparer<string>? comparer)` | 初始化视觉资源注册缓存表。 |
| 属性 | `bool IsDisposed { get; }` | 获取一个值，指示注册表是否已释放。 |
| 属性 | `int Count { get; }` | 获取当前缓存条目数量。 |
| 属性 | `int MaxEntries { get; }` | 获取最大缓存容量上限（`0` 表示无界）。 |
| 属性 | `long EvictionCount { get; }` | 获取累计因 LRU 容量上限被淘汰的条目数。 |
| 属性 | `long FallbackCount { get; }` | 获取累计触发缺失占位回退的次数。 |
| 属性 | `long HitCount { get; }` | 获取累计缓存命中次数。 |
| 属性 | `long MissCount { get; }` | 获取累计缓存未命中次数。 |
| 方法 | `bool ContainsKey(string key)` | 判定指定键当前是否已存在于缓存中。 返回：命中缓存时返回 `true`。 |
| 方法 | `bool Invalidate(string key)` | 使单个视觉资源键失效并移除其缓存条目（仅在没有其余键引用同一受管实例时触发释放）。 返回：移除成功返回 `true`。 |
| 方法 | `bool TryGet(string key, out TAsset? asset)` | 尝试仅从既有缓存读取视觉资源（不触发按需加载或回退，命中时刷新 LRU 活跃顺序）。 返回：缓存命中时返回 `true`。 |
| 方法 | `int InvalidateFallbacks()` | 移除全部处于回退占位状态的缓存条目（适用于热重载补齐缺失贴图后重新尝试加载真实资源）。 返回：被清除的回退条目数量。 |
| 方法 | `TAsset? GetOrLoad(string key, bool ownsLoadedLifetime)` | 获取视觉资源：依次查询内存缓存、通过已注册路径别名或原键调用按需加载器，若仍缺失则调用回退占位工厂。 若在加载期间注册表被并发释放，将安全释放新加载的受管实例并抛出 `ObjectDisposedException`，绝不返回已销毁对象。 返回：解析到的视觉资源或回退实例；若加载器与回退工厂均未提供结果则返回 `null`。 |
| 方法 | `void Clear()` | 清空全部缓存条目并按对象身份去重释放受管资源（保留路径别名表以便后续按需重新加载）。 |
| 方法 | `void Dispose()` | 释放注册表并按对象身份去重清理全部缓存条目、路径别名与受管资源（幂等）。 |
| 方法 | `void Register(string key, TAsset asset, bool ownsLifetime)` | 显式注册一个视觉资源实例至缓存表；若多个键共享同一受管对象引用，仅在最后一个引用移除时释放一次。 |
| 方法 | `void RegisterPath(string key, string resourcePath)` | 注册逻辑键到资源路径的别名映射，供按需加载器解析。 |

### `HollowRingMeshData` {#type-gframework-godot-vfx-rendering-hollowringmeshdata}

`public sealed class HollowRingMeshData`

程序化空心圆环 2D 网格的纯托管顶点、UV 与三角形索引几何数据包。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HollowRingMeshData(Vector2[] Vertices, Vector2[] Uvs, int[] Indices, float InnerRadius, float OuterRadius, int Segments)` | 程序化空心圆环 2D 网格的纯托管顶点、UV 与三角形索引几何数据包。 |
| 属性 | `float InnerRadius { get; init; }` | 圆环内半径（像素）。 |
| 属性 | `float OuterRadius { get; init; }` | 圆环外半径（像素）。 |
| 属性 | `int Segments { get; init; }` | 圆周分段数。 |
| 属性 | `int[] Indices { get; init; }` | 三角形列表索引数组（长度为 `Segments * 6`）。 |
| 属性 | `Vector2[] Uvs { get; init; }` | 对应的纹理坐标数组（`U` 沿圆周 `[0, 1]`，`V` 内环为 `0`、外环为 `1`）。 |
| 属性 | `Vector2[] Vertices { get; init; }` | 按内环/外环交替排列的 2D 顶点数组（长度为 `(Segments + 1) * 2`）。 |

### `ProceduralVfxMeshBuilder` {#type-gframework-godot-vfx-rendering-proceduralvfxmeshbuilder}

`public static class ProceduralVfxMeshBuilder`

程序化 2D 特效网格构建工具：提供纯托管几何生成与 Godot `ArrayMesh` 封装（如范围指示/冲击波空心圆环网格）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ArrayMesh CreateHollowRingMesh(float innerRadius, float outerRadius, int segments)` | 创建可直接赋值给 `MeshInstance2D` 或 `MultiMesh` 的 2D 空心圆环 `ArrayMesh`。 返回：包含 2D 顶点、纹理 UV 与索引缓冲的 `ArrayMesh` 实例。 |
| 方法 | `HollowRingMeshData BuildHollowRingGeometry(float innerRadius, float outerRadius, int segments)` | 生成以原点为圆心的 2D 空心圆环顶点、连续接缝 UV 与三角形索引（纯托管静态方法，便于单元测试）。 返回：包含顶点、UV 与三角形索引的几何数据包。 |

### `ProceduralVfxTextureFactory` {#type-gframework-godot-vfx-rendering-proceduralvfxtexturefactory}

`public static class ProceduralVfxTextureFactory`

程序化 2D 粒子与光晕精灵贴图工厂：提供确定性纯托管 RGBA8 像素生成与 Godot `ImageTexture` 封装， 内置 8×8 曼哈顿菱形（像素火花/受击颗粒）与柔边径向光晕贴图，无需额外外部 PNG 美术资产即可快速驱动 VFX 与爆发层。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `byte[] BuildManhattanDiamondRgba8(int size, Color? tint, float edgeSharpness)` | 生成对称曼哈顿距离菱形（默认 8×8）的 RGBA8 原始字节缓冲区（纯托管静态方法，便于单元测试）。 返回：长度为 `size * size * 4` 的 RGBA8 字节数组。 |
| 方法 | `byte[] BuildSoftRadialRgba8(int size, Color? tint, float falloffExponent, float coreRadius)` | 生成无方形裁剪边界的柔边径向光晕 RGBA8 原始字节缓冲区（纯托管静态方法，便于单元测试）。 返回：长度为 `size * size * 4` 的 RGBA8 字节数组。 |
| 方法 | `ImageTexture CreateManhattanDiamondTexture(int size, Color? tint, float edgeSharpness)` | 创建 8×8（或自定义尺寸）曼哈顿菱形程序化 `ImageTexture`。 返回：可直接用于 `Sprite2D` 或粒子的 `ImageTexture`。 |
| 方法 | `ImageTexture CreateSoftRadialTexture(int size, Color? tint, float falloffExponent, float coreRadius)` | 创建柔边径向光晕程序化 `ImageTexture`。 返回：可直接用于辉光或爆发层的 `ImageTexture`。 |

## `GFramework.Godot.Vfx.Shaders` {#ns-gframework-godot-vfx-shaders}

### `GodotVisualShaders` {#type-gframework-godot-vfx-shaders-godotvisualshaders}

`public static class GodotVisualShaders`

内置 `gl_compatibility` 安全的 2D `canvas_item` 着色器源码与材质工厂： 覆盖阵营/环境染色与受击闪白、双层加法自发光（`blend_add`）、三通道遮罩调色板替换、 阶梯漫反射法线金属高光、双缓冲调色板渐变特效以及立绘斜向扫光。

> 线程与所有权约定：底层共享 `Shader` 缓存必须在 Godot 主线程调用材质工厂方法时访问； 托管并发字典仅保护集合完整性，不代表允许在后台工作线程创建或校验原生 Godot `Shader` 资源。
> 调用方独占每次工厂调用返回的 `ShaderMaterial` 实例，可自由覆写 uniform 参数或释放该材质， 但不得修改其引用的共享 `Shader.Code` 或手动销毁共享 `Shader` 实例。 调用 `GodotVisualShaders.ClearShaderCache()` 仅移除静态缓存表中的托管引用，不影响已创建的 `ShaderMaterial` （它们仍通过 Godot `RefCounted` 持有各自着色器引用）；后续工厂调用将重新编译并缓存新的 `Shader`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ShaderMaterial CreateAtlas2DInstancedMaterial()` | 创建配置好 2D 图集坐标（`(col, row)`）实例化、单实例水平镜像与闪白着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreateDualBufferPaletteFxMaterial()` | 创建配置好双缓冲亮度调色板重映射与附加辉光特效着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreateDualKawaseBlurMaterial()` | 创建配置好双 Kawase 降采样/升采样模糊着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreateDualLayerGlowMaterial()` | 创建配置好双层加法自发光（`blend_add, unshaded`）着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreateEntityTintRimFlashMaterial()` | 创建配置好 GPU 阵营染色、环境色调、边缘轮廓光与受击闪白着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例（调用方可在 Godot 节点上覆写各项 uniform）。 |
| 方法 | `ShaderMaterial CreateHitFlashDissolveMaterial()` | 创建配置好受击闪白与灼烧边缘溶解着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreateInstancedAtlasRimFlashMaterial()` | 创建配置好 `MultiMeshInstance2D` 实例化图集切帧、轮廓边缘光与受击闪白着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreatePaletteMaskMaterial()` | 创建配置好三通道遮罩调色板替换着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreatePixelGridDissolveMaterial()` | 创建配置好像素网格对齐硬边溶解着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreatePortraitGlintAdditiveMaterial()` | 创建配置好立绘斜向高光扫光加法混合着色器（`blend_add, unshaded`）的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreatePortraitGlintMaterial()` | 创建配置好立绘斜向高光扫光着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreateScreenSpaceAcrylicBlurMaterial()` | 创建配置好屏幕空间 Kawase 磨砂亚克力背景着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `ShaderMaterial CreateSteppedNormalMetallicMaterial()` | 创建配置好阶梯漫反射法线与 Blinn-Phong 金属高光着色器的 `ShaderMaterial`。 返回：新的 `ShaderMaterial` 实例。 |
| 方法 | `void ClearShaderCache()` | 清空已缓存的内置共享 `Shader` 资源（通常用于测试隔离或进程关闭前释放原生引用）。 |
| 字段 | `const string Atlas2DInstancedShaderCode` | 面向 `MultiMeshInstance2D` 的 2D 网格坐标图集实例化着色器： 通过 `INSTANCE_CUSTOM = vec4(col, row, flash_amount, flip_h_sign)` 直接按二维图集行列切帧， 支持单实例水平镜像（`INSTANCE_CUSTOM.w < 0.0`）、`uv_flip_y` 网格纵轴适配、半像素内缩防渗色、去饱和度与受击闪白。 |
| 字段 | `const string DualBufferPaletteFxShaderCode` | 双缓冲亮度调色板重映射与附加辉光特效着色器源码：支持最近邻 1D 渐变映射、亮度辉光与受击闪白（兼容 `gl_compatibility`）。 |
| 字段 | `const string DualKawaseBlurShaderCode` | 双 Kawase 降采样/升采样 2D 模糊着色器源码：通过 `pass_mode`（`0` 为 5 采样降采样，`1` 为 8 采样升采样） 在 `SubViewport` 或 `TextureRect` 上高效构建多级 UI/场景背景模糊与可选色调融合（兼容 `gl_compatibility`）。 |
| 字段 | `const string DualLayerAdditiveGlowShaderCode` | 双层加法自发光着色器源码（核心白炽 + 外圈光晕，使用 `blend_add, unshaded`，兼容 `gl_compatibility`）。 |
| 字段 | `const string EntityTintRimFlashShaderCode` | GPU 阵营染色 + 环境色调融合 + 1 像素轮廓边缘光 + 受击闪白着色器源码（兼容 `gl_compatibility`）。 |
| 字段 | `const string HitFlashDissolveShaderCode` | 受击闪白与灼烧边缘溶解着色器源码：内置无纹理程序化哈希噪声并支持可选自定义噪声贴图， 适合单位阵亡消散、护盾击碎与传送溶解特效（兼容 `gl_compatibility`）。 |
| 字段 | `const string InstancedAtlasRimFlashShaderCode` | `MultiMeshInstance2D` 实例化图集切帧 + 轮廓边缘光 + 受击闪白着色器源码： 从 `INSTANCE_CUSTOM` 读取每实例图集格索引（`x`）、闪白强度（`y`）、边缘光强度（`z`）与染色权重（`w`）， 并在子图集单元格内做半像素夹取采样防止邻格渗色（兼容 `gl_compatibility`）。 |
| 字段 | `const string PaletteMaskSwapShaderCode` | RGB 通道遮罩调色板替换着色器源码：将纹理 R/G/B 通道分别映射至主色、辅色、强调色，并支持受击闪白（兼容 `gl_compatibility`）。 |
| 字段 | `const string PixelGridDissolveShaderCode` | 像素网格严格对齐硬边溶解着色器： 将程序化哈希噪声锁定至精灵真实纹素网格（`1.0 / TEXTURE_PIXEL_SIZE` 及可选整数 `pixel_block_size`）， 支持图集子区域 `region_uv_rect`、方向性消散偏向、硬边灼烧轮廓带与受击闪白，避免像素风边缘出现半透明模糊噪点。 |
| 字段 | `const string PortraitGlintAdditiveShaderCode` | 立绘斜向高光扫光着色器源码（加法混合变体，适用于 `Glow` 自发光层叠加扫光，兼容 `gl_compatibility`）。 |
| 字段 | `const string PortraitGlintShaderCode` | 立绘斜向高光扫光着色器源码：结合高光亮度权重、暗部微光补偿与冷暖色温自适应混合（兼容 `gl_compatibility`）。 |
| 字段 | `const string ScreenSpaceAcrylicBlurShaderCode` | 屏幕空间 Kawase 磨砂亚克力背景着色器（兼容 `gl_compatibility` 后端，仅需单层 `hint_screen_texture`）： 执行 8 采样双环 Kawase 模糊、磨砂叠色与亮度微调，并可选应用像素级圆角矩形 SDF 裁切与细边框高光。 |
| 字段 | `const string SteppedNormalMetallicShaderCode` | 阶梯漫反射法线与 Blinn-Phong 金属高光着色器源码：支持法线贴图、金属度贴图、白模灰度检视与受击闪白（兼容 `gl_compatibility`）。 |

### `GodotVisualShaders.UniformNames` {#type-gframework-godot-vfx-shaders-godotvisualshaders-uniformnames}

`public static class GodotVisualShaders.UniformNames`

所有内置 2D 着色器 uniform 参数名的纯托管字符串常量（可在无 Godot 原生运行时的单元测试中安全读取）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `const string AccentColor` | 三通道调色板替换强调色（`accent_color`）。 |
| 字段 | `const string AmbientColor` | 环境光颜色（`ambient_color`）。 |
| 字段 | `const string AtlasGrid` | 实例化图集网格行列数 `(columns, rows)`（`atlas_grid`）。 |
| 字段 | `const string AtlasInsetPx` | 实例化图集单元防渗色像素内缩量（`atlas_inset_px`）。 |
| 字段 | `const string BackdropBrightness` | 磨砂背景亮度乘子（`backdrop_brightness`）。 |
| 字段 | `const string BiomeColor` | 环境/生物群系色调颜色（`biome_color`）。 |
| 字段 | `const string BiomeStrength` | 环境/生物群系色调强度（`biome_strength`）。 |
| 字段 | `const string BlurOffset` | 双 Kawase 模糊像素采样偏移（`blur_offset`）。 |
| 字段 | `const string BlurRadiusPx` | 屏幕空间磨砂模糊像素半径（`blur_radius_px`）。 |
| 字段 | `const string BorderColor` | 圆角矩形内描边颜色（`border_color`）。 |
| 字段 | `const string BorderWidthPx` | 圆角矩形内描边像素宽度（`border_width_px`）。 |
| 字段 | `const string ClayMode` | 白模灰度检视混合系数（`clay_mode`）。 |
| 字段 | `const string CoolTint` | 立绘扫光冷色调（`cool_tint`）。 |
| 字段 | `const string CoreColor` | 双层加法自发光核心颜色（`core_color`）。 |
| 字段 | `const string CoreRadius` | 双层加法自发光核心半径（`core_radius`）。 |
| 字段 | `const string CornerRadiusPx` | 圆角矩形 SDF 圆角像素半径（`corner_radius_px`）。 |
| 字段 | `const string DesaturateAmount` | 去饱和度混合系数（`desaturate_amount`）。 |
| 字段 | `const string DiffuseSteps` | 阶梯漫反射量化色阶数（`diffuse_steps`）。 |
| 字段 | `const string DirectionalWeight` | 方向性溶解梯度权重（`directional_weight`）。 |
| 字段 | `const string DissolveAmount` | 溶解进度（`dissolve_amount`）。 |
| 字段 | `const string DissolveDirection` | 方向性溶解梯度向量（`dissolve_direction`）。 |
| 字段 | `const string DissolveEdgeColor` | 溶解灼烧边缘颜色（`dissolve_edge_color`）。 |
| 字段 | `const string DissolveEdgeWidth` | 溶解灼烧边缘宽度（`dissolve_edge_width`）。 |
| 字段 | `const string FactionColor` | 阵营染色目标颜色（`faction_color`）。 |
| 字段 | `const string FactionStrength` | 阵营染色强度（`faction_strength`）。 |
| 字段 | `const string FlashAmount` | 受击闪白混合强度（`flash_amount`）。 |
| 字段 | `const string FlashColor` | 受击闪白颜色（`flash_color`）。 |
| 字段 | `const string GlintDarkBoost` | 立绘扫光暗部补偿权重（`glint_dark_boost`）。 |
| 字段 | `const string GlintDir` | 立绘扫光斜向方向向量（`glint_dir`）。 |
| 字段 | `const string GlintPhase` | 立绘扫光相位（`glint_phase`）。 |
| 字段 | `const string GlintStrength` | 立绘扫光强度（`glint_strength`）。 |
| 字段 | `const string GlintSweepSpan` | 立绘扫光跨度（`glint_sweep_span`）。 |
| 字段 | `const string GlintSweepStart` | 立绘扫光起始偏移（`glint_sweep_start`）。 |
| 字段 | `const string GlowColor` | 双缓冲特效附加辉光颜色（`glow_color`）。 |
| 字段 | `const string GlowStrength` | 双缓冲特效附加辉光强度（`glow_strength`）。 |
| 字段 | `const string HaloColor` | 双层加法自发光外圈光晕颜色（`halo_color`）。 |
| 字段 | `const string Intensity` | 双层加法自发光总亮度倍率（`intensity`）。 |
| 字段 | `const string LightColor` | 主光源颜色（`light_color`）。 |
| 字段 | `const string LightDir` | 平行光方向向量（`light_dir`）。 |
| 字段 | `const string MetallicMap` | 金属度贴图采样器（`metallic_map`）。 |
| 字段 | `const string NoiseScale` | 程序化溶解噪声缩放频率（`noise_scale`）。 |
| 字段 | `const string NoiseTexture` | 自定义溶解噪声贴图采样器（`noise_texture`）。 |
| 字段 | `const string NormalMap` | 法线贴图采样器（`normal_map`）。 |
| 字段 | `const string NormalStrength` | 法线扰动强度（`normal_strength`）。 |
| 字段 | `const string PaletteRamp` | 双缓冲调色板 1D 渐变映射纹理（`palette_ramp`）。 |
| 字段 | `const string PassMode` | 双 Kawase 模糊通道模式（`0` 降采样，`1` 升采样；`pass_mode`）。 |
| 字段 | `const string PixelBlockSize` | 像素网格对齐溶解的块尺寸（单位：纹素；`pixel_block_size`）。 |
| 字段 | `const string PrimaryColor` | 三通道调色板替换主色（`primary_color`）。 |
| 字段 | `const string PulseAmount` | 双层加法自发光脉冲调制幅度（`pulse_amount`）。 |
| 字段 | `const string PulseSpeed` | 双层加法自发光脉冲角速度（`pulse_speed`）。 |
| 字段 | `const string RectSizePx` | 圆角矩形 SDF 裁切区域像素尺寸（`rect_size_px`）。 |
| 字段 | `const string RegionUvRect` | 图集子区域归一化 UV 矩形（`region_uv_rect`）。 |
| 字段 | `const string RimColor` | 边缘轮廓光颜色（`rim_color`）。 |
| 字段 | `const string RimStrength` | 边缘轮廓光强度（`rim_strength`）。 |
| 字段 | `const string RimWidthPx` | 边缘轮廓光采样像素宽度（`rim_width_px`）。 |
| 字段 | `const string ScreenTexture` | 屏幕空间背景采样纹理（`screen_texture`）。 |
| 字段 | `const string SecondaryColor` | 三通道调色板替换辅色（`secondary_color`）。 |
| 字段 | `const string Shininess` | Blinn-Phong 高光锐度指数（`shininess`）。 |
| 字段 | `const string Softness` | 双层加法自发光柔化衰减指数（`softness`）。 |
| 字段 | `const string SpecularStrength` | 金属高光强度（`specular_strength`）。 |
| 字段 | `const string TintColor` | 双 Kawase 模糊或实例化图集叠加色调（`tint_color`）。 |
| 字段 | `const string TintStrength` | 双 Kawase 模糊色调融合强度（`tint_strength`）。 |
| 字段 | `const string UseMetallicMap` | 是否启用金属度贴图（`use_metallic_map`）。 |
| 字段 | `const string UseNoiseTexture` | 是否使用自定义溶解噪声贴图（`use_noise_texture`）。 |
| 字段 | `const string UseNormalMap` | 是否启用法线贴图（`use_normal_map`）。 |
| 字段 | `const string UsePaletteRamp` | 是否启用调色板渐变映射（`use_palette_ramp`）。 |
| 字段 | `const string UvFlipY` | 是否翻转图集局部纵轴 UV（`uv_flip_y`）。 |
| 字段 | `const string WarmTint` | 立绘扫光暖色调（`warm_tint`）。 |

### `GodotVisualShaders.Uniforms` {#type-gframework-godot-vfx-shaders-godotvisualshaders-uniforms}

`public static class GodotVisualShaders.Uniforms`

所有内置 2D 着色器 uniform 的静态预缓存 `StringName` 常量， 供热路径调用 `ShaderMaterial.SetShaderParameter(StringName, Variant)` 时实现零字符串分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `static readonly StringName AccentColor` | `UniformNames.AccentColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName AmbientColor` | `UniformNames.AmbientColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName AtlasGrid` | `UniformNames.AtlasGrid` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName AtlasInsetPx` | `UniformNames.AtlasInsetPx` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName BackdropBrightness` | `UniformNames.BackdropBrightness` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName BiomeColor` | `UniformNames.BiomeColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName BiomeStrength` | `UniformNames.BiomeStrength` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName BlurOffset` | `UniformNames.BlurOffset` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName BlurRadiusPx` | `UniformNames.BlurRadiusPx` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName BorderColor` | `UniformNames.BorderColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName BorderWidthPx` | `UniformNames.BorderWidthPx` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName ClayMode` | `UniformNames.ClayMode` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName CoolTint` | `UniformNames.CoolTint` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName CoreColor` | `UniformNames.CoreColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName CoreRadius` | `UniformNames.CoreRadius` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName CornerRadiusPx` | `UniformNames.CornerRadiusPx` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName DesaturateAmount` | `UniformNames.DesaturateAmount` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName DiffuseSteps` | `UniformNames.DiffuseSteps` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName DirectionalWeight` | `UniformNames.DirectionalWeight` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName DissolveAmount` | `UniformNames.DissolveAmount` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName DissolveDirection` | `UniformNames.DissolveDirection` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName DissolveEdgeColor` | `UniformNames.DissolveEdgeColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName DissolveEdgeWidth` | `UniformNames.DissolveEdgeWidth` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName FactionColor` | `UniformNames.FactionColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName FactionStrength` | `UniformNames.FactionStrength` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName FlashAmount` | `UniformNames.FlashAmount` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName FlashColor` | `UniformNames.FlashColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName GlintDarkBoost` | `UniformNames.GlintDarkBoost` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName GlintDir` | `UniformNames.GlintDir` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName GlintPhase` | `UniformNames.GlintPhase` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName GlintStrength` | `UniformNames.GlintStrength` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName GlintSweepSpan` | `UniformNames.GlintSweepSpan` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName GlintSweepStart` | `UniformNames.GlintSweepStart` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName GlowColor` | `UniformNames.GlowColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName GlowStrength` | `UniformNames.GlowStrength` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName HaloColor` | `UniformNames.HaloColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName Intensity` | `UniformNames.Intensity` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName LightColor` | `UniformNames.LightColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName LightDir` | `UniformNames.LightDir` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName MetallicMap` | `UniformNames.MetallicMap` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName NoiseScale` | `UniformNames.NoiseScale` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName NoiseTexture` | `UniformNames.NoiseTexture` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName NormalMap` | `UniformNames.NormalMap` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName NormalStrength` | `UniformNames.NormalStrength` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName PaletteRamp` | `UniformNames.PaletteRamp` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName PassMode` | `UniformNames.PassMode` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName PixelBlockSize` | `UniformNames.PixelBlockSize` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName PrimaryColor` | `UniformNames.PrimaryColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName PulseAmount` | `UniformNames.PulseAmount` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName PulseSpeed` | `UniformNames.PulseSpeed` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName RectSizePx` | `UniformNames.RectSizePx` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName RegionUvRect` | `UniformNames.RegionUvRect` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName RimColor` | `UniformNames.RimColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName RimStrength` | `UniformNames.RimStrength` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName RimWidthPx` | `UniformNames.RimWidthPx` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName ScreenTexture` | `UniformNames.ScreenTexture` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName SecondaryColor` | `UniformNames.SecondaryColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName Shininess` | `UniformNames.Shininess` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName Softness` | `UniformNames.Softness` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName SpecularStrength` | `UniformNames.SpecularStrength` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName TintColor` | `UniformNames.TintColor` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName TintStrength` | `UniformNames.TintStrength` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName UseMetallicMap` | `UniformNames.UseMetallicMap` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName UseNoiseTexture` | `UniformNames.UseNoiseTexture` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName UseNormalMap` | `UniformNames.UseNormalMap` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName UsePaletteRamp` | `UniformNames.UsePaletteRamp` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName UvFlipY` | `UniformNames.UvFlipY` 对应的缓存 `StringName`。 |
| 字段 | `static readonly StringName WarmTint` | `UniformNames.WarmTint` 对应的缓存 `StringName`。 |

## `GFramework.Godot.Vfx.Sprites` {#ns-gframework-godot-vfx-sprites}

### `PixelRegionAnimator` {#type-gframework-godot-vfx-sprites-pixelregionanimator}

`public sealed class PixelRegionAnimator`

纯托管像素图集区域动画状态机与脏标记 `ImageTexture.Update(Image)` 辅助工具： 按帧率推进矩形区域索引（支持循环、单次与往返模式），并仅在帧变化时置位脏标记以规避冗余 GPU 纹理上传。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PixelRegionAnimator(IEnumerable<Rect2> frames, double fps, bool loop, bool pingPong)` | 初始化像素区域动画器。 |
| 构造函数 | `PixelRegionAnimator(IEnumerable<Rect2> frames, IEnumerable<double> frameDurationsSeconds, bool loop, bool pingPong)` | 使用逐帧可变持续时长初始化像素区域动画器（例如前摇长、打击帧短的非均匀帧动画）。 |
| 属性 | `bool HasVariableFrameDurations { get; }` | 获取当前是否启用逐帧可变持续时长模式。 |
| 属性 | `bool IsDirty { get; }` | 获取自上次消费以来帧区域是否发生变化。 |
| 属性 | `bool IsFinished { get; }` | 获取单次播放动画是否已到达尾帧。 |
| 属性 | `bool Loop { get; set; }` | 获取或设置是否循环播放。 |
| 属性 | `bool PingPong { get; set; }` | 获取或设置是否采用往返播放。 |
| 属性 | `double CurrentFrameDurationSeconds { get; }` | 获取当前激活帧的持续时长（秒）。 |
| 属性 | `int CurrentFrameIndex { get; }` | 获取当前帧索引。 |
| 属性 | `int FrameCount { get; }` | 获取总帧数。 |
| 属性 | `Rect2 CurrentRegion { get; }` | 获取当前激活的图集区域矩形。 |
| 方法 | `bool ApplyDirtyImageUpdate(ref ImageTexture? texture, Image source, ref bool dirty)` | 仅当脏标记为真时将更新后的 `Image` 像素数据上传到已有 `ImageTexture`（尺寸一致时零重新分配）。 返回：实际执行了纹理上传或创建时返回 `true`。 |
| 方法 | `bool ConsumeDirty()` | 消费并清除当前脏标记。 返回：调用前为脏返回 `true`。 |
| 方法 | `bool Update(double deltaSeconds)` | 按帧增量推进动画并在帧索引变化时置位 `PixelRegionAnimator.IsDirty`。 返回：本帧发生了帧索引切换时返回 `true`。 |
| 方法 | `double GetFrameDuration(int frameIndex)` | 获取指定帧索引的持续时长（秒）。 返回：该帧的持续时长（秒）。 |
| 方法 | `void Reset()` | 重置动画回到第 0 帧并置位脏标记。 |
| 方法 | `void SetFps(double fps)` | 更新播放帧率并切换回均匀帧时长模式。 |
| 方法 | `void SetFrameDurations(IEnumerable<double> frameDurationsSeconds)` | 设置与各帧一一对应的可变持续时长（秒），切换至逐帧时长模式。 |

### `SpriteFramesBuilder` {#type-gframework-godot-vfx-sprites-spriteframesbuilder}

`public static class SpriteFramesBuilder`

薄 Godot 适配器：依据 `SpriteSheetSpec` 与已加载的 `Texture2D` 图集， 以零像素拷贝的 `AtlasTexture` 区域切片构建 `SpriteFrames`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `SpriteFrames Build(SpriteSheetSpec spec, Texture2D atlas)` | 按图集规范与纹理实例构建完整的 `SpriteFrames` 资源。 返回：包含全部动画切片与帧率/循环配置的 `SpriteFrames` 实例。 |

### `SpriteSheetAnimationSpec` {#type-gframework-godot-vfx-sprites-spritesheetanimationspec}

`public sealed class SpriteSheetAnimationSpec`

精灵图集单条动画切片描述，用于声明图集行号、起始列、帧数、帧率与循环策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SpriteSheetAnimationSpec()` | — |
| 属性 | `bool Loop { get; set; }` | 获取或设置动画是否循环播放。 |
| 属性 | `float Fps { get; set; }` | 获取或设置动画播放帧率（FPS，必须为有限正数）。 |
| 属性 | `int FrameCount { get; set; }` | 获取或设置当前动画包含的连续帧数（必须为正数）。 |
| 属性 | `int Row { get; set; }` | 获取或设置动画在图集网格中的零基行号。 |
| 属性 | `int StartColumn { get; set; }` | 获取或设置动画在当前行中的零基起始列号。 |
| 属性 | `string Name { get; set; }` | 获取或设置动画名称（例如 `"idle"`、`"attack"`）。 |
| 方法 | `void Validate(int columns, int rows, string paramName)` | 校验单条动画切片配置是否在图集网格范围内且参数合法。 |

### `SpriteSheetManifestParser` {#type-gframework-godot-vfx-sprites-spritesheetmanifestparser}

`public static class SpriteSheetManifestParser`

纯托管精灵图集清单解析器：将符合 schema v1 的 JSON 文本解析并校验为 `SpriteSheetSpec`，不依赖 Godot 原生运行时。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `SpriteSheetSpec Parse(string json)` | 解析并校验精灵图集 JSON 清单文本。 返回：校验通过的 `SpriteSheetSpec` 实例。 |

### `SpriteSheetSpec` {#type-gframework-godot-vfx-sprites-spritesheetspec}

`public sealed class SpriteSheetSpec`

纯托管精灵图集网格与动画清单规范，定义纹理路径、单帧尺寸、行列网格、锚点与全部动画切片。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SpriteSheetSpec()` | — |
| 属性 | `float PivotX { get; set; }` | 获取或设置归一化水平锚点（通常为 `0.5f` 居中）。 |
| 属性 | `float PivotY { get; set; }` | 获取或设置归一化垂直锚点（通常为 `0.5f` 居中或 `1.0f` 脚底对齐）。 |
| 属性 | `int Columns { get; set; }` | 获取或设置图集网格总列数（必须为正数）。 |
| 属性 | `int FrameHeight { get; set; }` | 获取或设置单帧高度（像素，必须为正数）。 |
| 属性 | `int FrameWidth { get; set; }` | 获取或设置单帧宽度（像素，必须为正数）。 |
| 属性 | `int Rows { get; set; }` | 获取或设置图集网格总行数（必须为正数）。 |
| 属性 | `int SchemaVersion { get; set; }` | 获取或设置清单 schema 版本号（固定为 `SpriteSheetSpec.SupportedSchemaVersion`）。 |
| 属性 | `IReadOnlyList<SpriteSheetAnimationSpec> Animations { get; set; }` | 获取或设置该图集声明的动画切片列表。 |
| 属性 | `string TexturePath { get; set; }` | 获取或设置图集纹理资源路径（例如 `"res://assets/vfx/impact_sheet.png"`）。 |
| 方法 | `void Validate(string paramName)` | 校验图集规范与所有动画切片的完整性与边界合法性。 |
| 字段 | `const int SupportedSchemaVersion` | 当前支持的精灵图集清单 schema 版本号。 |

## `GFramework.Godot.Vfx.Text` {#ns-gframework-godot-vfx-text}

### `FloatingNumberAggregator` {#type-gframework-godot-vfx-text-floatingnumberaggregator}

`public sealed class FloatingNumberAggregator`

纯托管世界空间飘字数值聚合器：在短时间窗内合并同一目标与分类的连续伤害/治疗跳字， 支持同屏条目上限、单目标条目上限、局部空间聚簇上限、径向防重叠分离、上升位移推进与自定义格式化， 避免高频 DoT/霰弹满屏堆叠掉帧与文字互遮。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FloatingNumberAggregator(int maxEntries, double mergeWindowSeconds, float riseSpeedPxPerSecond)` | 初始化飘字聚合器。 |
| 构造函数 | `FloatingNumberAggregator(int maxEntries, double mergeWindowSeconds, float riseSpeedPxPerSecond, int maxPerTarget, int maxPerSpatialCluster, float spatialClusterRadiusPx, float radialSeparationPx)` | 使用完整密度控制与防重叠参数初始化飘字聚合器。 |
| 属性 | `float RadialSeparationPx { get; set; }` | 获取或设置重叠飘字的确定性径向分离基础半径（像素；`0f` 表示不偏移）。 |
| 属性 | `float SpatialClusterRadiusPx { get; set; }` | 获取或设置局部空间聚簇检测半径（像素，默认 `36f`）。 |
| 属性 | `int Count { get; }` | 获取当前活跃飘字条数（零堆分配）。 |
| 属性 | `int MaxPerSpatialCluster { get; set; }` | 获取或设置局部空间聚簇内允许同时保留的最大飘字条目数（`0` 表示不限制）。 |
| 属性 | `int MaxPerTarget { get; set; }` | 获取或设置单个非零目标允许同时保留的最大飘字条目数（`0` 表示不限制）。 |
| 属性 | `IReadOnlyList<FloatingTextEntry> Entries { get; }` | 获取当前活跃飘字列表的实时只读视图（按槽位懒缓存条目，热路径请优先使用 `FloatingNumberAggregator.ForEachActive<T>(Action<FloatingTextSnapshot, TMethod>, TMethod)` 或 `FloatingNumberAggregator.CopyActiveTo(Span<FloatingTextSnapshot>)`）。 |
| 方法 | `FloatingTextEntry PushNumber(long targetId, string category, double amount, Vector2 worldPosition, Color color, float scale, double lifetimeSeconds, Func<double, string>? formatter)` | 推送一条数值飘字；若存在同一 `targetId` 与 `category` 且仍在合并窗内，则累加数值并刷新寿命。 返回：新增或合并后的飘字条目。 |
| 方法 | `FloatingTextEntry PushNumber(long targetId, string category, double amount, Vector2 worldPosition, Color color, FloatingTextStyleOverride styleOverride, float scale, double lifetimeSeconds, Func<double, string>? formatter)` | 推送一条携带单条目弹性过冲与描边样式覆写的数值飘字。 返回：新增或合并后并应用样式覆写的飘字条目。 |
| 方法 | `FloatingTextEntry PushText(string text, Vector2 worldPosition, Color color, float scale, double lifetimeSeconds)` | 推送一条纯文本状态飘字（不参与数值合并，如“闪避”、“免疫”）。 返回：新增的飘字条目。 |
| 方法 | `FloatingTextEntry PushText(string text, Vector2 worldPosition, Color color, FloatingTextStyleOverride styleOverride, float scale, double lifetimeSeconds)` | 推送一条携带单条目弹性过冲与描边样式覆写的纯文本状态飘字。 返回：新增并应用样式覆写的飘字条目。 |
| 方法 | `int CopyActiveTo(Span<FloatingTextSnapshot> destination)` | 将当前活跃飘字快照零分配复制到目标切片中，返回实际写入条数。 返回：实际写入到 `destination` 的条目数量。 |
| 方法 | `void Clear()` | 清空全部活跃飘字。 |
| 方法 | `void ForEachActive<TState>(Action<FloatingTextSnapshot, TState> visitor, TState state)` | 零堆分配遍历全部当前活跃飘字快照；遍历期间禁止修改集合。 |
| 方法 | `void Update(double deltaSeconds, bool reducedMotion)` | 按帧增量原地推进全部飘字的上升位移与寿命并回收已过期条目（稳态零堆分配）。 |

### `FloatingTextEntry` {#type-gframework-godot-vfx-text-floatingtextentry}

`public sealed class FloatingTextEntry`

表示一条世界空间飘字（伤害、治疗、暴击或状态提示）的运行态快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FloatingTextEntry(long Id, long TargetId, string Category, double Amount, string DisplayText, Vector2 WorldPosition, Color Color, float Scale, double AgeSeconds, double LifetimeSeconds)` | 表示一条世界空间飘字（伤害、治疗、暴击或状态提示）的运行态快照。 |
| 属性 | `bool? DrawOutline { get; init; }` | 获取或设置单条飘字的可选 4 向回退轮廓描边开关覆写。 |
| 属性 | `bool? EnablePopOvershoot { get; init; }` | 获取或设置单条飘字的可选弹性过冲开关覆写；为 `null` 时继承覆盖层默认设置。 |
| 属性 | `bool? UseStringOutline { get; init; }` | 获取或设置单条飘字的可选原生 `CanvasItem.DrawStringOutline` 描边开关覆写。 |
| 属性 | `Color Color { get; init; }` | 文字颜色。 |
| 属性 | `Color? OutlineColor { get; init; }` | 获取或设置单条飘字的可选轮廓描边颜色覆写。 |
| 属性 | `double AgeSeconds { get; init; }` | 已存活时长（秒）。 |
| 属性 | `double Amount { get; init; }` | 当前累计数值（纯文本提示时为 0）。 |
| 属性 | `double LifetimeSeconds { get; init; }` | 总存活时长（秒）。 |
| 属性 | `float Alpha { get; }` | 获取当前建议不透明度（尾部 30% 线性淡出）。 |
| 属性 | `float NormalizedAge { get; }` | 获取归一化生命周期进度（`[0, 1]`）。 |
| 属性 | `float Scale { get; init; }` | 文字缩放倍率。 |
| 属性 | `float? OutlineThicknessPx { get; init; }` | 获取或设置单条飘字的可选 4 向轮廓描边偏移厚度（像素）覆写。 |
| 属性 | `float? PopDurationNormalized { get; init; }` | 获取或设置单条飘字的可选弹性过冲归一化时长覆写。 |
| 属性 | `float? PopOvershootPeakScale { get; init; }` | 获取或设置单条飘字的可选弹性过冲峰值缩放倍率覆写。 |
| 属性 | `float? PopStartScale { get; init; }` | 获取或设置单条飘字的可选弹性过冲起始缩放倍率覆写。 |
| 属性 | `int? OutlineSizePx { get; init; }` | 获取或设置单条飘字的可选原生描边像素宽度覆写（设 `0` 可单独关闭该条目的原生描边）。 |
| 属性 | `long Id { get; init; }` | 单调递增唯一标识。 |
| 属性 | `long TargetId { get; init; }` | 可选目标实体标识（用于短时间窗内合并同目标同分类数值）。 |
| 属性 | `string Category { get; init; }` | 飘字语义分类（如 `damage`、`heal`、`crit`）。 |
| 属性 | `string DisplayText { get; init; }` | 最终渲染文本。 |
| 属性 | `Vector2 WorldPosition { get; init; }` | 当前世界坐标。 |
| 方法 | `FloatingTextEntry WithStyleOverride(FloatingTextStyleOverride styleOverride)` | 基于指定 `FloatingTextStyleOverride` 生成应用了单条目样式覆写的新条目副本。 返回：应用覆写后的新 `FloatingTextEntry`。 |

### `FloatingTextSnapshot` {#type-gframework-godot-vfx-text-floatingtextsnapshot}

`public readonly struct FloatingTextSnapshot`

表示一条世界空间飘字的零分配只读值类型快照，用于热路径遍历与渲染避免逐帧堆分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FloatingTextSnapshot(long Id, long TargetId, string Category, double Amount, string DisplayText, Vector2 WorldPosition, Color Color, float Scale, double AgeSeconds, double LifetimeSeconds, FloatingTextStyleOverride StyleOverride)` | 表示一条世界空间飘字的零分配只读值类型快照，用于热路径遍历与渲染避免逐帧堆分配。 |
| 属性 | `Color Color { get; init; }` | 文字颜色。 |
| 属性 | `double AgeSeconds { get; init; }` | 已存活时长（秒）。 |
| 属性 | `double Amount { get; init; }` | 当前累计数值。 |
| 属性 | `double LifetimeSeconds { get; init; }` | 总存活时长（秒）。 |
| 属性 | `float Alpha { get; }` | 获取当前建议不透明度（尾部 30% 线性淡出）。 |
| 属性 | `float NormalizedAge { get; }` | 获取归一化生命周期进度（`[0, 1]`）。 |
| 属性 | `float Scale { get; init; }` | 文字缩放倍率。 |
| 属性 | `FloatingTextStyleOverride StyleOverride { get; init; }` | 可选单条目弹性过冲与描边覆写参数。 |
| 属性 | `long Id { get; init; }` | 单调递增唯一标识。 |
| 属性 | `long TargetId { get; init; }` | 可选目标实体标识。 |
| 属性 | `string Category { get; init; }` | 飘字语义分类。 |
| 属性 | `string DisplayText { get; init; }` | 最终渲染文本。 |
| 属性 | `Vector2 WorldPosition { get; init; }` | 当前世界坐标。 |
| 方法 | `FloatingTextEntry ToEntry()` | 转换为兼容既有只读列表契约的 `FloatingTextEntry` 实例。 返回：对应的 `FloatingTextEntry`。 |

### `FloatingTextStyleOverride` {#type-gframework-godot-vfx-text-floatingtextstyleoverride}

`public readonly struct FloatingTextStyleOverride`

单条世界空间飘字的弹性过冲与描边样式覆写参数；任一属性为 `null` 时继承覆盖层全局默认设置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool? DrawOutline { get; init; }` | 获取或设置是否启用 4 向回退轮廓描边。 |
| 属性 | `bool? EnablePopOvershoot { get; init; }` | 获取或设置是否启用生成初期弹性过冲缩放曲线。 |
| 属性 | `bool? UseStringOutline { get; init; }` | 获取或设置是否使用 Godot 原生 `CanvasItem.DrawStringOutline` 绘制描边。 |
| 属性 | `Color? OutlineColor { get; init; }` | 获取或设置文字轮廓描边颜色。 |
| 属性 | `float? OutlineThicknessPx { get; init; }` | 获取或设置 4 向轮廓描边偏移厚度（像素）。 |
| 属性 | `float? PopDurationNormalized { get; init; }` | 获取或设置弹性过冲占总寿命的归一化时长比例。 |
| 属性 | `float? PopOvershootPeakScale { get; init; }` | 获取或设置弹性过冲峰值缩放倍率。 |
| 属性 | `float? PopStartScale { get; init; }` | 获取或设置弹性过冲起始缩放倍率。 |
| 属性 | `int? OutlineSizePx { get; init; }` | 获取或设置原生描边像素尺寸（`0` 可显式关闭原生描边，正数表示像素宽度）。 |

### `GodotWorldTextControlLayer` {#type-gframework-godot-vfx-text-godotworldtextcontrollayer}

`public class GodotWorldTextControlLayer`

基于 `Control` 的世界空间飘字 HUD 图层宿主： 适用于需要将飘字挂载到 UI `CanvasLayer` / `Control` 层级并自动避让 HUD 面板矩形的场景， 共享 `FloatingNumberAggregator` 与 `GodotWorldTextOverlay` 的投影、弹性弹出与描边算法。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotWorldTextControlLayer()` | 使用默认聚合器初始化 Control 飘字图层。 |
| 构造函数 | `GodotWorldTextControlLayer(FloatingNumberAggregator aggregator)` | 使用指定飘字聚合器初始化 Control 飘字图层。 |
| 属性 | `bool AutoUpdate { get; set; }` | 获取或设置是否在 `GodotWorldTextControlLayer._Process(double)` 中自动推进飘字寿命与位移（默认 `true`）。 |
| 属性 | `bool DrawOutline { get; set; }` | 获取或设置是否启用 4 向回退描边（仅在未启用原生描边时生效）。 |
| 属性 | `bool DrawShadow { get; set; }` | 获取或设置是否绘制文字阴影（默认 `true`）。 |
| 属性 | `bool EnablePopOvershoot { get; set; }` | 获取或设置是否启用生成初期弹性过冲缩放曲线（默认 `true`）。 |
| 属性 | `bool ShowNumbers { get; set; }` | 获取或设置是否允许显示飘字（默认 `true`）。 |
| 属性 | `bool UseStringOutline { get; set; }` | 获取或设置是否启用原生 `CanvasItem.DrawStringOutline` 描边（默认 `true`）。 |
| 属性 | `Color OutlineColor { get; set; }` | 获取或设置描边颜色。 |
| 属性 | `float HudAvoidPaddingPx { get; set; }` | 获取或设置避让 HUD 矩形时附加的安全边距（像素，默认 `6f`）。 |
| 属性 | `float OutlineThicknessPx { get; set; }` | 获取或设置 4 向描边厚度（像素，默认 `1.5f`）。 |
| 属性 | `float PopDurationNormalized { get; set; }` | 获取或设置弹性弹出占总寿命的归一化时长比例（默认 `0.22f`）。 |
| 属性 | `float PopOvershootPeakScale { get; set; }` | 获取或设置弹性弹出峰值缩放倍率（默认 `1.35f`）。 |
| 属性 | `float PopStartScale { get; set; }` | 获取或设置弹性弹出起始缩放倍率（默认 `0.65f`）。 |
| 属性 | `FloatingNumberAggregator Aggregator { get; }` | 获取底层飘字数值聚合器。 |
| 属性 | `Font? Font { get; set; }` | 获取或设置绘制飘字使用的字体；为空时回退至 `ThemeDB.FallbackFont`。 |
| 属性 | `Func<Transform2D>? WorldCanvasTransformProvider { get; set; }` | 获取或设置可选的世界画布变换提供器（例如 `() => worldViewport.GetCanvasTransform()`）； 为空时自动从当前 `Node.GetViewport()` 读取 `Viewport.GetCanvasTransform()`。 |
| 属性 | `int BaseFontSize { get; set; }` | 获取或设置基准字号（像素，默认 `18`）。 |
| 属性 | `int OutlineSizePx { get; set; }` | 获取或设置原生描边像素宽度（默认 `2`）。 |
| 属性 | `IReadOnlyList<Rect2> HudAvoidRects { get; set; }` | 获取或设置需要避让的屏幕空间 HUD 矩形集合。 |
| 属性 | `Rect2? ViewportClampRect { get; set; }` | 获取或设置可选的视口夹取矩形；为空时默认使用当前控件的可见矩形。 |
| 方法 | `Transform2D ComputeViewportSpaceDrawTransform(Transform2D globalTransformWithCanvas)` | 计算用于抵消当前控件画布全局变换（`CanvasItem.GetGlobalTransformWithCanvas()`）的绘制矩阵（纯托管静态方法，便于单元测试）， 使投影后的视口像素坐标直接在 1:1 视口坐标系下渲染，避免重复叠加父级 HUD 控件平移/缩放或世界画布相机变换。 返回：非奇异时返回 `globalTransformWithCanvas` 的仿射逆矩阵； 若变换矩阵包含非有限分量或行列式接近零（奇异变换），则安全回退为 `Transform2D.Identity`。 |
| 方法 | `void _Draw()` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void Step(double deltaSeconds)` | 按外部时钟增量推进飘字聚合器并在必要时请求重绘。 |
| 方法 | `void Step(double deltaSeconds, bool reducedMotion)` | 按外部时钟增量与显式减少动态标志推进飘字聚合器并在必要时请求重绘。 |
| 方法 | `void Update(float deltaSeconds)` | 单精度外部时钟推进便捷重载。 |

### `GodotWorldTextControlLayer.GodotInternal` {#type-gframework-godot-vfx-text-godotworldtextcontrollayer-godotinternal}

`protected static class GodotWorldTextControlLayer.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotWorldTextControlLayer.MethodName` {#type-gframework-godot-vfx-text-godotworldtextcontrollayer-methodname}

`public class GodotWorldTextControlLayer.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Draw` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ComputeViewportSpaceDrawTransform` | — |
| 字段 | `static readonly StringName Step` | — |
| 字段 | `static readonly StringName Update` | — |

### `GodotWorldTextControlLayer.PropertyName` {#type-gframework-godot-vfx-text-godotworldtextcontrollayer-propertyname}

`public class GodotWorldTextControlLayer.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName AutoUpdate` | — |
| 字段 | `static readonly StringName BaseFontSize` | — |
| 字段 | `static readonly StringName DrawOutline` | — |
| 字段 | `static readonly StringName DrawShadow` | — |
| 字段 | `static readonly StringName EnablePopOvershoot` | — |
| 字段 | `static readonly StringName Font` | — |
| 字段 | `static readonly StringName HudAvoidPaddingPx` | — |
| 字段 | `static readonly StringName OutlineColor` | — |
| 字段 | `static readonly StringName OutlineSizePx` | — |
| 字段 | `static readonly StringName OutlineThicknessPx` | — |
| 字段 | `static readonly StringName PopDurationNormalized` | — |
| 字段 | `static readonly StringName PopOvershootPeakScale` | — |
| 字段 | `static readonly StringName PopStartScale` | — |
| 字段 | `static readonly StringName ShowNumbers` | — |
| 字段 | `static readonly StringName UseStringOutline` | — |

### `GodotWorldTextControlLayer.SignalName` {#type-gframework-godot-vfx-text-godotworldtextcontrollayer-signalname}

`public class GodotWorldTextControlLayer.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotWorldTextOverlay` {#type-gframework-godot-vfx-text-godotworldtextoverlay}

`public class GodotWorldTextOverlay`

轻量级世界空间飘字渲染覆盖节点（`Node2D`）： 使用单个 `CanvasItem._Draw()` 批量绘制 `FloatingNumberAggregator` 中的全部活跃飘字， 支持屏幕空间像素对齐清晰投影与 4 向描边绘制，零子节点创建与销毁开销， 并自动尊重 `GodotUiMotion.GlobalReducedMotion`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotWorldTextOverlay()` | 使用默认聚合器配置初始化世界空间飘字覆盖节点。 |
| 构造函数 | `GodotWorldTextOverlay(FloatingNumberAggregator aggregator)` | 使用指定飘字聚合器初始化覆盖节点。 |
| 属性 | `bool AutoUpdate { get; set; }` | 获取或设置是否在 `GodotWorldTextOverlay._Process(double)` 中自动推进飘字寿命与位移（默认 `true`）； 设为 `false` 时可由外部确定性时钟显式调用 `GodotWorldTextOverlay.Step(double)` 或 `GodotWorldTextOverlay.Update(float)` 驱动。 |
| 属性 | `bool DrawOutline { get; set; }` | 获取或设置是否绘制 4 向（上下左右）轮廓描边以在复杂背景上保持清晰可读（默认 `false`）。 |
| 属性 | `bool DrawShadow { get; set; }` | 获取或设置是否绘制文字阴影以提升战场对比度（默认 `true`）。 |
| 属性 | `bool EnablePopOvershoot { get; set; }` | 获取或设置是否在飘字生成初期启用弹性过冲缩放曲线（默认 `false` 以保持既有字号行为）。 |
| 属性 | `bool ShowNumbers { get; set; }` | 获取或设置是否允许显示飘字（可绑定至 `AccessibilitySettings.ShowDamageNumbers`，默认 `true`）。 |
| 属性 | `bool UseScreenSpaceProjection { get; set; }` | 获取或设置是否将世界坐标投影至整数对齐的 1:1 屏幕像素空间绘制（默认 `false`）， 启用后可避免相机缩放导致的字体模糊与亚像素抖动。 |
| 属性 | `bool UseStringOutline { get; set; }` | 获取或设置是否使用 Godot 原生 `CanvasItem.DrawStringOutline` 绘制文字描边（默认 `false`）； 当 `GodotWorldTextOverlay.OutlineSizePx` 为正数时也会自动启用原生描边。 |
| 属性 | `Color OutlineColor { get; set; }` | 获取或设置 4 向轮廓描边颜色（默认高对比深黑）。 |
| 属性 | `float HudAvoidPaddingPx { get; set; }` | 获取或设置飘字避让 HUD 矩形时额外保留的外边距像素（默认 `6f`）。 |
| 属性 | `float OutlineThicknessPx { get; set; }` | 获取或设置 4 向轮廓描边偏移厚度（像素，默认 `1.5f`）。 |
| 属性 | `float PopDurationNormalized { get; set; }` | 获取或设置弹性过冲弹出阶段占总寿命的归一化时长比例（默认 `0.22f`）。 |
| 属性 | `float PopOvershootPeakScale { get; set; }` | 获取或设置弹性过冲弹出动画的峰值缩放倍率（默认 `1.35f`）。 |
| 属性 | `float PopStartScale { get; set; }` | 获取或设置弹性过冲弹出动画的起始缩放倍率（默认 `0.65f`）。 |
| 属性 | `FloatingNumberAggregator Aggregator { get; }` | 获取底层飘字数值聚合器。 |
| 属性 | `Font? Font { get; set; }` | 获取或设置绘制飘字使用的字体；为空时回退至 `ThemeDB.FallbackFont`。 |
| 属性 | `int BaseFontSize { get; set; }` | 获取或设置基准字号（像素，默认 `18`）。 |
| 属性 | `int OutlineSizePx { get; set; }` | 获取或设置原生 `CanvasItem.DrawStringOutline` 描边像素尺寸（默认 `0` 表示未显式指定； 大于 `0` 时优先于 4 向手动描边启用单次原生描边绘制）。 |
| 属性 | `IReadOnlyList<Rect2> HudAvoidRects { get; set; }` | 获取或设置屏幕空间 HUD 避让矩形列表（例如血条、小地图或技能栏区域）； 启用 `GodotWorldTextOverlay.UseScreenSpaceProjection` 且列表非空时自动将重叠飘字推离 HUD 区域。 |
| 属性 | `Rect2? ViewportClampRect { get; set; }` | 获取或设置可选的屏幕空间夹取边界矩形；避让 HUD 后确保飘字仍留在视口可见范围内。 |
| 方法 | `float EvaluateOvershootPopScale(float normalizedAge, float startScale, float peakScale, float popDurationNormalized, bool reducedMotion)` | 计算飘字生成初期的弹性过冲弹出缩放倍率（纯托管静态方法，便于单元测试）： 前 45% 弹出时长由 `startScale` 缓出跃升至 `peakScale`， 后 55% 平滑回落并稳定至 `1.0f`；开启 `reducedMotion` 时恒定返回 `1.0f`。 返回：当前帧应乘算的缩放系数。 |
| 方法 | `float ResolveEntryPopScale(FloatingTextEntry entry, bool defaultEnablePopOvershoot, float defaultStartScale, float defaultPeakScale, float defaultPopDurationNormalized, bool reducedMotion)` | 结合单条飘字的可选弹性过冲覆写与覆盖层默认参数，计算本帧生效的缩放倍率（纯托管静态方法，便于单元测试）。 返回：生效的弹出缩放系数。 |
| 方法 | `int ResolveStringOutlineSize(bool useStringOutline, int outlineSizePx, float fallbackThicknessPx)` | 解析最终生效的原生 `CanvasItem.DrawStringOutline` 描边像素大小（纯托管静态方法，便于单元测试）。 返回：大于 `0` 表示启用原生描边的整数像素宽度；`0` 表示未启用原生描边。 |
| 方法 | `Rect2 NudgeOutsideAvoidRects(Rect2 textRect, IReadOnlyList<Rect2>? avoidRects, Rect2? clampBounds, float paddingPx)` | 将屏幕空间文本包围盒沿最小位移方向推离所有重叠的 HUD 避让矩形，并可选夹取至视口边界内（纯托管静态方法，便于单元测试）。 返回：调整后的文本外接矩形。 |
| 方法 | `ValueTuple<int, bool, float, Color> ResolveEntryOutlineStyle(FloatingTextEntry entry, bool defaultUseStringOutline, int defaultOutlineSizePx, bool defaultDrawOutline, float defaultOutlineThicknessPx, Color defaultOutlineColor)` | 结合单条飘字的可选描边覆写与覆盖层默认参数，解析本条目最终生效的原生描边与 4 向描边配置（纯托管静态方法，便于单元测试）。 返回：解析后的原生描边像素宽、4 向描边开关、4 向厚度与描边颜色。 |
| 方法 | `Vector2 NudgeBaselineOriginOutsideAvoidRects(Vector2 baselineOrigin, Vector2 measuredSize, IReadOnlyList<Rect2>? avoidRects, Rect2? clampBounds, float paddingPx)` | 将基于基线左端坐标的文本通过 `GodotWorldTextOverlay.NudgeOutsideAvoidRects(Rect2, IReadOnlyList<Rect2>, Rect2?, float)` 推离 HUD 避让矩形并返回调整后的基线左端坐标（纯托管静态方法）。 返回：调整后的基线左端坐标。 |
| 方法 | `Vector2 ProjectWorldToCrispScreen(Vector2 worldPosition, Transform2D canvasTransform)` | 使用指定画布变换将世界坐标投影为整数对齐的屏幕像素坐标（纯托管静态方法，便于单元测试）。 返回：四舍五入至整像素的屏幕坐标。 |
| 方法 | `void _Draw()` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void GetFourWayOutlineOffsets(float thicknessPx, Span<Vector2> destination)` | 生成 4 向（左、右、上、下）描边绘制偏移向量并写入 `destination`（纯托管静态方法，便于单元测试）。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void Step(double deltaSeconds)` | 按外部时钟增量推进飘字聚合器并在存在活跃/刚过期条目时请求重绘。 |
| 方法 | `void Step(double deltaSeconds, bool reducedMotion)` | 按外部时钟增量与显式减少动态标志推进飘字聚合器并在必要时请求重绘。 |
| 方法 | `void Update(float deltaSeconds)` | 单精度外部时钟推进便捷重载（转发至 `GodotWorldTextOverlay.Step(double)`）。 |

### `GodotWorldTextOverlay.GodotInternal` {#type-gframework-godot-vfx-text-godotworldtextoverlay-godotinternal}

`protected static class GodotWorldTextOverlay.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotWorldTextOverlay.MethodName` {#type-gframework-godot-vfx-text-godotworldtextoverlay-methodname}

`public class GodotWorldTextOverlay.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Draw` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName ClampRectInsideBounds` | — |
| 字段 | `static readonly StringName ComputeCenteredDrawOrigin` | — |
| 字段 | `static readonly StringName EvaluateOvershootPopScale` | — |
| 字段 | `static readonly StringName ProjectWorldToCrispScreen` | — |
| 字段 | `static readonly StringName ResolveStringOutlineSize` | — |
| 字段 | `static readonly StringName Step` | — |
| 字段 | `static readonly StringName Update` | — |

### `GodotWorldTextOverlay.PropertyName` {#type-gframework-godot-vfx-text-godotworldtextoverlay-propertyname}

`public class GodotWorldTextOverlay.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName AutoUpdate` | — |
| 字段 | `static readonly StringName BaseFontSize` | — |
| 字段 | `static readonly StringName DrawOutline` | — |
| 字段 | `static readonly StringName DrawShadow` | — |
| 字段 | `static readonly StringName EnablePopOvershoot` | — |
| 字段 | `static readonly StringName Font` | — |
| 字段 | `static readonly StringName HudAvoidPaddingPx` | — |
| 字段 | `static readonly StringName OutlineColor` | — |
| 字段 | `static readonly StringName OutlineSizePx` | — |
| 字段 | `static readonly StringName OutlineThicknessPx` | — |
| 字段 | `static readonly StringName PopDurationNormalized` | — |
| 字段 | `static readonly StringName PopOvershootPeakScale` | — |
| 字段 | `static readonly StringName PopStartScale` | — |
| 字段 | `static readonly StringName ShowNumbers` | — |
| 字段 | `static readonly StringName UseScreenSpaceProjection` | — |
| 字段 | `static readonly StringName UseStringOutline` | — |

### `GodotWorldTextOverlay.SignalName` {#type-gframework-godot-vfx-text-godotworldtextoverlay-signalname}

`public class GodotWorldTextOverlay.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |
