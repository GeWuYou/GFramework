---
title: "GFramework.Godot.Vfx API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Godot.Vfx."
packages:
  - "GeWuYou.GFramework.Godot.Vfx"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Vfx {#overview}

Opt-in Godot 4.8 VFX, sprite-sheet manifest, act choreography, hitstop/camera-trauma, gl_compatibility shader, and pooled effect budget adapters for GFramework.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Godot.Vfx` |
| Assembly | `GFramework.Godot.Vfx` |
| Target Frameworks | `net10.0` |
| Namespaces | 8 |
| Documented Types | 70 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Vfx.Choreography`](#ns-gframework-godot-vfx-choreography) | 12 |
| [`GFramework.Godot.Vfx.Pooling`](#ns-gframework-godot-vfx-pooling) | 18 |
| [`GFramework.Godot.Vfx.Portraits`](#ns-gframework-godot-vfx-portraits) | 26 |
| [`GFramework.Godot.Vfx.Preview`](#ns-gframework-godot-vfx-preview) | 1 |
| [`GFramework.Godot.Vfx.Rendering`](#ns-gframework-godot-vfx-rendering) | 1 |
| [`GFramework.Godot.Vfx.Shaders`](#ns-gframework-godot-vfx-shaders) | 1 |
| [`GFramework.Godot.Vfx.Sprites`](#ns-gframework-godot-vfx-sprites) | 5 |
| [`GFramework.Godot.Vfx.Text`](#ns-gframework-godot-vfx-text) | 6 |

## `GFramework.Godot.Vfx.Choreography` {#ns-gframework-godot-vfx-choreography}

### `ActChoreography` {#type-gframework-godot-vfx-choreography-actchoreography}

纯托管动作演出编排定义：以单调递增的时间节拍描述一次技能、打击或演出序列的视听触发点。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ActId` | 获取或设置编排唯一标识键。 |
| Property | `Beats` | 获取或设置该编排包含的打击节拍列表。 |
| Property | `DurationSeconds` | 获取或设置编排总时长（秒，必须为有限正数）。 |
| Property | `RecoverySeconds` | 获取或设置后摇时长（秒，必须为有限非负数，且与前摇时长之和不超过 `ActChoreography.DurationSeconds`）。 |
| Property | `WindupSeconds` | 获取或设置前摇时长（秒，必须为有限非负数，且与后摇时长之和不超过 `ActChoreography.DurationSeconds`）。 |
| Method | `GetTimingSummary()` | 校验当前编排并生成静态时序摘要；其中 `ActTimingSummary.HitCount` 统计满足 `HitstopSeconds > 0d \|\| Trauma > 0f` 的打击节拍数，`ActTimingSummary.TotalBeatCount` 统计全部节拍数。 Returns: 反映总时长、前后摇、命中节拍与总顿帧时长的 `ActTimingSummary`。 |
| Method | `Validate(string paramName)` | 校验编排标识、总时长、前后摇窗口以及全部节拍时刻与参数的合法性。 |

### `ActHitBeat` {#type-gframework-godot-vfx-choreography-acthitbeat}

动作编排时间轴上的单个视听打击节拍，用于同步触发特效、音效、顿帧与镜头震动。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActHitBeat(double TimeSeconds, string VfxCueId, string AudioCueId, double HitstopSeconds, float Trauma, string EventTag)` | 动作编排时间轴上的单个视听打击节拍，用于同步触发特效、音效、顿帧与镜头震动。 |
| Property | `AudioCueId` | 可选音频提示标识键。 |
| Property | `EventTag` | 可选语义事件标签，供上层玩法或演出回调区分节点。 |
| Property | `HitstopSeconds` | 可选触发顿帧时长（秒，非负）。 |
| Property | `TimeSeconds` | 节拍在时间轴上的触发时刻（秒，非负）。 |
| Property | `Trauma` | 可选叠加的镜头震动创伤量（`[0, 1]`）。 |
| Property | `VfxCueId` | 可选视觉特效标识键。 |

### `ActTargetDummyState` {#type-gframework-godot-vfx-choreography-acttargetdummystate}

纯托管受击靶桩状态机：以解析阻尼弹簧摆动、击退位移衰减和受击闪白组成独立打击感沙盒反馈，不依赖任何引擎节点。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActTargetDummyState(float springStiffness, float springDamping, float knockbackDecayPerSecond, float maxSwayRadians, float maxKnockbackOffset, float reducedMotionScale)` | 使用指定的弹簧刚度、阻尼、击退衰减与限幅参数初始化受击靶桩状态机。 |
| Property | `FlashAmount` | 获取当前受击闪白强度（`[0, 1]`）。 |
| Property | `IsResting` | 获取靶桩当前是否完全静止且无残留闪白。 |
| Property | `KnockbackOffset` | 获取当前击退位移偏移量（正负方向与受击冲量符号一致）。 |
| Property | `SwayRadians` | 获取当前弹簧摆动角度（弧度，正负方向与受击冲量符号一致）。 |
| Method | `ApplyHit(float impulse, float flashSeconds, bool reducedMotion)` | 施加一次受击冲量与闪白脉冲。 |
| Method | `Reset()` | 立即清零摆动、角速度、击退偏移与受击闪白状态，使靶桩恢复静止。 |
| Method | `Step(double deltaSeconds)` | 按给定帧时间步进解析阻尼弹簧摆动、击退复位与受击闪白衰减。 |

### `ActTimelinePlayer` {#type-gframework-godot-vfx-choreography-acttimelineplayer}

纯托管确定性动作编排时间轴播放器：按时间推进严格按序且不重复地派发 `ActHitBeat`，支持零时刻节拍与随时中止。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Current` | 获取当前正在播放的编排定义；未播放或自然结束后为 `null`。 |
| Property | `ElapsedSeconds` | 获取当前已播放的累计时长（秒）。 |
| Property | `IsPlaying` | 获取当前是否正处于播放状态。 |
| Property | `NormalizedProgress` | 获取当前归一化播放进度（`[0, 1]`）。 |
| Method | `Advance(double deltaSeconds, Action<ActHitBeat> onBeat)` | 以帧增量时间推进编排并触发区间内的全部节拍回调。 Returns: 本次推进触发的节拍数量。 |
| Method | `Start(ActChoreography choreography)` | 启动指定动作编排并按节拍时刻稳定排序准备播放。 |
| Method | `Stop()` | 立即停止当前编排并清空内部播放进度。 |

### `ActTimingSummary` {#type-gframework-godot-vfx-choreography-acttimingsummary}

动作演出编排的静态时序摘要，用于预览面板、打击感调参和自动化回归断言。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActTimingSummary()` | 使用默认值初始化动作时序摘要。 |
| Property | `ActId` | 获取所属动作编排的唯一标识键。 |
| Property | `DurationSeconds` | 获取动作编排的总时长（秒）。 |
| Property | `FirstHitSeconds` | 获取最早一次打击节拍的触发时刻（秒）；若编排中不存在打击节拍则为 `null`。 |
| Property | `HitCount` | 获取包含顿帧或震屏创伤（`HitstopSeconds > 0d \|\| Trauma > 0f`）的打击节拍数量。 |
| Property | `RecoverySeconds` | 获取动作后摇时长（秒）。 |
| Property | `TotalBeatCount` | 获取编排中登记的全部时间轴节拍数量。 |
| Property | `TotalHitstopSeconds` | 获取编排内所有节拍声明的顿帧时长累计值（秒）。 |
| Property | `WindupSeconds` | 获取动作前摇时长（秒）。 |

### `CameraShakeSample` {#type-gframework-godot-vfx-choreography-camerashakesample}

单帧镜头震动采样结果，包含水平/垂直位移（像素）、旋转角（弧度）与当前剩余创伤值。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CameraShakeSample(float OffsetX, float OffsetY, float RotationRadians, float Trauma)` | 单帧镜头震动采样结果，包含水平/垂直位移（像素）、旋转角（弧度）与当前剩余创伤值。 |
| Property | `OffsetX` | 水平位移（像素）。 |
| Property | `OffsetY` | 垂直位移（像素）。 |
| Property | `RotationRadians` | 镜头倾角偏移（弧度）。 |
| Property | `Trauma` | 当前剩余创伤强度（`[0, 1]`）。 |

### `CameraTraumaController` {#type-gframework-godot-vfx-choreography-cameratraumacontroller}

纯托管平方创伤曲线镜头震动控制器（`shake = trauma^2`）：使用确定性多频无理数谐波采样， 支持高密战场缩放与无障碍减少动态衰减，不依赖任何引擎节点。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CameraTraumaController(CameraTraumaOptions options)` | 使用指定参数初始化镜头震动控制器。 |
| Property | `Trauma` | 获取当前剩余创伤值（`[0, 1]`）。 |
| Method | `AddTrauma(float amount, bool reducedMotion, float densityScale)` | 叠加一次镜头震动创伤量，自动夹取至 `[0, 1]`。 |
| Method | `Reset()` | 清空创伤值并重置内部谐波相位时钟。 |
| Method | `Step(double deltaSeconds)` | 按帧时间推进创伤衰减并返回本帧镜头位移与旋转采样。 Returns: 本帧镜头震动采样结果。 |

### `CameraTraumaOptions` {#type-gframework-godot-vfx-choreography-cameratraumaoptions}

配置 `CameraTraumaController` 的最大位移、最大倾角、衰减速率与振荡频率。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DecayPerSecond` | 获取或设置创伤值每秒线性衰减速度，默认 `2.2f`。 |
| Property | `FrequencyHz` | 获取或设置确定性高频震荡基频（Hz），默认 `22f`。 |
| Property | `MaxOffsetX` | 获取或设置满创伤时的最大水平位移（像素），默认 `14f`。 |
| Property | `MaxOffsetY` | 获取或设置满创伤时的最大垂直位移（像素），默认 `12f`。 |
| Property | `MaxRotationRadians` | 获取或设置满创伤时的最大旋转弧度，默认 `0.03f`。 |
| Property | `ReducedMotionScale` | 获取或设置无障碍减少动态模式下的振幅缩放倍率（`[0, 1]`），默认 `0.2f`。 |
| Method | `Validate(string paramName)` | 校验各项震屏配置参数合法性。 |

### `CombatFeelCoordinator` {#type-gframework-godot-vfx-choreography-combatfeelcoordinator}

纯托管战斗打击感综合协调器：统一编排 `HitstopController`、 `CameraTraumaController` 与 `FeedbackDensityGovernor`， 并内建无障碍减少动态（`CombatFeelCoordinator.ReducedMotion`）与用户震屏倍率（`CombatFeelCoordinator.ScreenShakeScale`）约束。

> 使用可选的顿帧、震屏与反馈密度控制器初始化打击感协调器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CombatFeelCoordinator(HitstopController hitstop, CameraTraumaController trauma, FeedbackDensityGovernor density)` | 纯托管战斗打击感综合协调器：统一编排 `HitstopController`、 `CameraTraumaController` 与 `FeedbackDensityGovernor`， 并内建无障碍减少动态（`CombatFeelCoordinator.ReducedMotion`）与用户震屏倍率（`CombatFeelCoordinator.ScreenShakeScale`）约束。 |
| Property | `Density` | 获取当前归一化反馈拥挤度（`[0, 1]`）。 |
| Property | `IsHitstopActive` | 获取当前是否处于顿帧状态。 |
| Property | `ReducedMotion` | 获取或设置是否启用无障碍减少动态模式（启用时自动禁用顿帧冻结并衰减震屏）。 |
| Property | `ScreenShakeScale` | 获取或设置玩家自定义屏幕震动倍率（夹取至 `[0, 1]`，默认 `1.0f`）。 |
| Property | `Trauma` | 获取当前剩余镜头创伤值（`[0, 1]`）。 |
| Method | `Reset()` | 重置顿帧、镜头震动与拥挤度状态。 |
| Method | `Step(double unscaledDeltaSeconds, int activeEntityCount)` | 以未缩放真实帧时间推进顿帧、震屏与拥挤度控制器并返回综合帧结果。 Returns: 包含缩放后模拟增量、镜头震动采样与拥挤度的结果。 |
| Method | `TriggerImpact(float traumaAmount, double hitstopSeconds, float hitstopTimeScale, int eventWeight)` | 触发一次打击反馈事件：记录反馈密度事件、按当前拥挤度缩放叠加震屏创伤，并按需请求顿帧。 |

### `CombatFeelFrameResult` {#type-gframework-godot-vfx-choreography-combatfeelframeresult}

`CombatFeelCoordinator.Step(double, int)` 返回的单帧打击感综合结果（含缩放后的模拟增量、顿帧状态、镜头震动与拥挤度）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CombatFeelFrameResult(float EffectiveTimeScale, double ScaledSimulationDelta, bool IsHitstopActive, CameraShakeSample CameraShake, float Density)` | `CombatFeelCoordinator.Step(double, int)` 返回的单帧打击感综合结果（含缩放后的模拟增量、顿帧状态、镜头震动与拥挤度）。 |
| Property | `CameraShake` | 经过无障碍与震屏倍率缩放后的本帧镜头震动采样。 |
| Property | `Density` | 当前归一化场景反馈拥挤度（`[0, 1]`）。 |
| Property | `EffectiveTimeScale` | 本帧受顿帧调节后的时间缩放（`[0, 1]`）。 |
| Property | `IsHitstopActive` | 当前是否处于顿帧或局部慢放激活态。 |
| Property | `ScaledSimulationDelta` | 经过顿帧缩放后的模拟时间增量（秒）。 |

### `HitstopController` {#type-gframework-godot-vfx-choreography-hitstopcontroller}

纯托管受击顿帧（Hitstop）与局部慢放控制器：不修改引擎全局 `Engine.TimeScale`， 以非累加取大策略合并并发顿帧请求，并在开启减少动态效果时自动克制或跳过完全冻结。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HitstopController(double maxDurationSeconds)` | 初始化受击顿帧控制器。 |
| Property | `IsActive` | 获取当前是否处于顿帧或局部慢放激活态。 |
| Property | `RemainingSeconds` | 获取当前剩余顿帧时长（秒）。 |
| Method | `Request(double durationSeconds, float timeScale, bool reducedMotion)` | 请求一次顿帧或局部慢放；若当前已有激活顿帧，则对剩余时长取最大值、对时间缩放取较小值。 |
| Method | `Reset()` | 立即清除当前顿帧状态并恢复正常时间缩放。 |
| Method | `Step(double unscaledDeltaSeconds)` | 以未缩放的真实帧时间推进顿帧状态，返回本帧有效时间缩放与缩放后时间增量。 Returns: 包含有效时间缩放与缩放后增量的结果。 |

### `HitstopStepResult` {#type-gframework-godot-vfx-choreography-hitstopstepresult}

单帧顿帧控制器步进结果，提供有效时间缩放与缩放后的帧时间增量。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HitstopStepResult(float EffectiveTimeScale, double ScaledDeltaSeconds, bool IsHitstopActive)` | 单帧顿帧控制器步进结果，提供有效时间缩放与缩放后的帧时间增量。 |
| Property | `EffectiveTimeScale` | 当前帧有效时间缩放系数（`[0, 1]`）。 |
| Property | `IsHitstopActive` | 当前是否仍处于顿帧激活状态。 |
| Property | `ScaledDeltaSeconds` | 经顿帧时间缩放后的逻辑/表现增量时间（秒）。 |

## `GFramework.Godot.Vfx.Pooling` {#ns-gframework-godot-vfx-pooling}

### `GodotBurstVfxInstance` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance}

通用的爆发粒子视觉特效实例节点：自动发现子节点中的 `GpuParticles2D` 与 `CpuParticles2D`， 在池化激活时按 `effectiveIntensity` 调节粒子发射比例并执行一次性重放，在归还时安全停止发射。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `MinAmountRatio` | 获取或设置当无障碍减少动态或拥挤度降低时的最小粒子发射比例（默认 `0.25f`）。 |
| Method | `_Ready()` | Inherited documentation. |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `OnVfxActivate(VfxSpawnRequest, float, float)` | Inherited documentation. |
| Method | `OnVfxDeactivate()` | Inherited documentation. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `GodotBurstVfxInstance.MethodName` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `CacheEmitters` | Cached name for the 'CacheEmitters' method. |
| Field | `CollectRecursive` | Cached name for the 'CollectRecursive' method. |
| Field | `OnVfxDeactivate` | Cached name for the 'OnVfxDeactivate' method. |

### `GodotBurstVfxInstance.PropertyName` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_emittersCached` | Cached name for the '_emittersCached' field. |
| Field | `MinAmountRatio` | Cached name for the 'MinAmountRatio' property. |

### `GodotBurstVfxInstance.SignalName` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotVfxInstance` {#type-gframework-godot-vfx-pooling-godotvfxinstance}

可复用的 Godot 2D 视觉特效实例节点基类：由 `GodotVfxService` 统一激活、复用与归还，避免高频 `Instantiate/QueueFree` 抖动。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `OnVfxActivate(VfxSpawnRequest request, float effectiveIntensity, float effectiveDurationSeconds)` | 当特效被对象池准入激活时调用；子类可在此重置 `GpuParticles2D`、着色器参数或动画状态。 |
| Method | `OnVfxDeactivate()` | 当特效到期、被抢占或服务清空时调用；子类可在此停止粒子发射并隐藏视觉节点。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `GodotVfxInstance.MethodName` {#type-gframework-godot-vfx-pooling-godotvfxinstance-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `OnVfxDeactivate` | Cached name for the 'OnVfxDeactivate' method. |

### `GodotVfxInstance.PropertyName` {#type-gframework-godot-vfx-pooling-godotvfxinstance-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

### `GodotVfxInstance.SignalName` {#type-gframework-godot-vfx-pooling-godotvfxinstance-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotVfxService` {#type-gframework-godot-vfx-pooling-godotvfxservice}

薄 Godot 场景树视觉特效池化服务：持有纯托管 `VfxBudgetPool` 并按特效标识复用 `GodotVfxInstance` 节点。

> 线程安全：本节点仅允许在所属 Godot 场景树主线程中调用，且禁止在工厂、`GodotVfxInstance.OnVfxActivate(VfxSpawnRequest, float, float)` 或 `GodotVfxInstance.OnVfxDeactivate()` 回调内重入服务方法。
> 失败语义：若工厂抛错、返回空值、子节点未能挂载至当前节点（例如父节点处于 `_Ready` 子节点遍历阶段）或激活回调抛错，服务会回滚本次预算与冷却记录、隐藏并销毁异常实例，避免预算与可见节点泄漏；批量停用时会隔离单个实例异常以保证其余槽位继续回收。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotVfxService()` | 使用默认容量（`48` 个并发槽位）初始化特效池化服务。 |
| Constructor | `GodotVfxService(int maxActiveSlots)` | 薄 Godot 场景树视觉特效池化服务：持有纯托管 `VfxBudgetPool` 并按特效标识复用 `GodotVfxInstance` 节点。 |
| Property | `ActiveCount` | 获取当前处于活跃状态的特效槽位数。 |
| Property | `Capacity` | 获取全局最大活跃特效槽位容量。 |
| Property | `Density` | 获取或设置当前战场/场景拥挤度（`[0, 1]`），可直接绑定至 `FeedbackDensityGovernor.Density`。 |
| Property | `ReducedMotion` | 获取或设置是否启用无障碍减少动态模式。 |
| Method | `_Process(double)` | Inherited documentation. |
| Method | `ClearAll()` | 立即停用并归还全部活跃特效实例，重置预算池计时状态。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RegisterEffect(VfxEffectPolicy policy, Func<GodotVfxInstance> factory)` | 注册一类视觉特效的策略与节点创建工厂。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `TrySpawn(VfxSpawnRequest request)` | 按策略预算尝试在指定位置生成一个池化特效实例。 Returns: 成功准入、挂载并激活实例时返回 `true`；被预算拒绝或子节点当前无法挂载时返回 `false`。 |

### `GodotVfxService.MethodName` {#type-gframework-godot-vfx-pooling-godotvfxservice-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `ClearAll` | Cached name for the 'ClearAll' method. |
| Field | `CurrentClockMsec` | Cached name for the 'CurrentClockMsec' method. |
| Field | `DiscardInstance` | Cached name for the 'DiscardInstance' method. |
| Field | `EnsureNotMutating` | Cached name for the 'EnsureNotMutating' method. |
| Field | `RecycleExpiredCore` | Cached name for the 'RecycleExpiredCore' method. |

### `GodotVfxService.PropertyName` {#type-gframework-godot-vfx-pooling-godotvfxservice-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_elapsedSimMsec` | Cached name for the '_elapsedSimMsec' field. |
| Field | `_expiredScratch` | Cached name for the '_expiredScratch' field. |
| Field | `_isMutating` | Cached name for the '_isMutating' field. |
| Field | `ActiveCount` | Cached name for the 'ActiveCount' property. |
| Field | `Capacity` | Cached name for the 'Capacity' property. |
| Field | `Density` | Cached name for the 'Density' property. |
| Field | `ReducedMotion` | Cached name for the 'ReducedMotion' property. |

### `GodotVfxService.SignalName` {#type-gframework-godot-vfx-pooling-godotvfxservice-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `VfxBudgetDecision` {#type-gframework-godot-vfx-pooling-vfxbudgetdecision}

`VfxBudgetPool` 对单次特效生成请求的准入裁决结果。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VfxBudgetDecision(bool Admitted, int SlotIndex, bool Preempted, float EffectiveDurationSeconds, float EffectiveIntensity)` | `VfxBudgetPool` 对单次特效生成请求的准入裁决结果。 |
| Property | `Admitted` | 是否准入并分配了槽位。 |
| Property | `EffectiveDurationSeconds` | 生效的存活时长（秒）。 |
| Property | `EffectiveIntensity` | 经拥挤度与无障碍模式调节后的有效强度。 |
| Property | `Preempted` | 是否通过抢占更低优先级或更早旧槽位获得名额。 |
| Property | `Rejected` | 获取标准拒绝裁决（`VfxBudgetDecision.Admitted` 为 `false`，`VfxBudgetDecision.SlotIndex` 为 `-1`）。 |
| Property | `SlotIndex` | 分配到的全局槽位下标；拒绝时为 `-1`。 |

### `VfxBudgetPool` {#type-gframework-godot-vfx-pooling-vfxbudgetpool}

纯托管确定性视觉特效预算治理器与槽位分配池：控制全局同时活跃特效上限、同类并发上限、 高密动态冷却拉长、优先级抢占与自动到期回收，不依赖任何 Godot 场景树节点。

> 线程安全：本类型非线程安全；若跨线程共享同一实例，调用方必须自行加锁同步。
> 失败语义：若调用方在 `VfxBudgetPool.TryAcquire(ref VfxSpawnRequest, ulong, float, bool)` 返回准入后于下游创建或激活实例失败，必须调用 `VfxBudgetPool.ReleaseSlot(int)` 释放槽位以免预算泄漏。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VfxBudgetPool(int maxActiveSlots)` | 使用指定的全局最大并发槽位数初始化视觉特效预算池。 |
| Property | `ActiveCount` | 获取当前处于活跃状态的槽位数量。 |
| Property | `Capacity` | 获取全局最大槽位容量。 |
| Method | `ExpireAt(ulong nowMsec)` | 回收所有到期时间小于等于 `nowMsec` 的活跃槽位。 Returns: 本次被回收的槽位下标数组。 |
| Method | `ExpireAt(ulong nowMsec, Span<int> expiredIndices)` | 回收所有到期时间小于等于 `nowMsec` 的活跃槽位，并将被回收槽位下标写入调用方缓冲区（零堆分配）。 Returns: 实际写入 `expiredIndices` 的槽位数量。 |
| Method | `RegisterPolicy(VfxEffectPolicy policy)` | 注册或更新一类特效的预算策略（内部保存校验后的不可变快照，后续修改入参对象不会影响已注册策略）。 |
| Method | `ReleaseSlot(int slotIndex)` | 手动释放指定下标的槽位。 |
| Method | `Reset()` | 清空全部活跃槽位与限流记录（保留已注册策略）。 |
| Method | `RollbackAcquire(ref BudgetRollbackToken rollback)` | 回滚最近一次 `VfxBudgetPool.TryBeginAcquire(ref VfxSpawnRequest, ulong, float, bool, ref VfxBudgetDecision, ref BudgetRollbackToken)` 对槽位状态与同类冷却时间戳的写入。 |
| Method | `TryAcquire(ref VfxSpawnRequest request, ulong nowMsec, float density, bool reducedMotion)` | 尝试为特效生成请求申请一个预算槽位，执行限流、同类并发上限、高密衰减与优先级抢占。 Returns: 准入裁决与分配到的槽位信息。 |
| Method | `TryBeginAcquire(ref VfxSpawnRequest request, ulong nowMsec, float density, bool reducedMotion, ref VfxBudgetDecision decision, ref BudgetRollbackToken rollback)` | 以事务方式尝试申请特效预算槽位，并返回用于失败回滚的快照令牌。 Returns: 成功预占槽位时返回 `true`；否则返回 `false`。 |

### `VfxBudgetPool.BudgetRollbackToken` {#type-gframework-godot-vfx-pooling-vfxbudgetpool-budgetrollbacktoken}

记录单次 `VfxBudgetPool.TryBeginAcquire(ref VfxSpawnRequest, ulong, float, bool, ref VfxBudgetDecision, ref BudgetRollbackToken)` 修改前的槽位与冷却时间戳，用于下游节点创建或激活失败时的原子回滚。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `BudgetRollbackToken(int SlotIndex, SlotState PreviousSlot, string EffectId, bool HadPreviousSpawn, ulong PreviousSpawnMsec)` | 记录单次 `VfxBudgetPool.TryBeginAcquire(ref VfxSpawnRequest, ulong, float, bool, ref VfxBudgetDecision, ref BudgetRollbackToken)` 修改前的槽位与冷却时间戳，用于下游节点创建或激活失败时的原子回滚。 |
| Property | `EffectId` | 本次请求的特效标识键。 |
| Property | `HadPreviousSpawn` | 写入前该特效是否存在历史冷却时间戳。 |
| Property | `PreviousSlot` | 写入前该槽位的原始状态。 |
| Property | `PreviousSpawnMsec` | 写入前该特效的历史冷却时间戳（毫秒）。 |
| Property | `SlotIndex` | 本次被写入的目标槽位下标。 |

### `VfxBudgetPool.SlotState` {#type-gframework-godot-vfx-pooling-vfxbudgetpool-slotstate}

预算池单个槽位的活跃占用状态快照。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SlotState(bool Active, string EffectId, int Priority, ulong ExpiresAtMsec, ulong Sequence)` | 预算池单个槽位的活跃占用状态快照。 |
| Property | `Active` | 槽位当前是否处于活跃占用状态。 |
| Property | `EffectId` | 占用该槽位的特效标识键。 |
| Property | `ExpiresAtMsec` | 该槽位的单调时钟到期毫秒时间戳。 |
| Property | `Priority` | 占用该槽位时的生效优先级。 |
| Property | `Sequence` | 用于同优先级最旧抢占判定的单调递增分配序号。 |

### `VfxEffectPolicy` {#type-gframework-godot-vfx-pooling-vfxeffectpolicy}

单类视觉特效的并发预算、限流冷却、优先级与持续时长策略。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DefaultDurationSeconds` | 获取或设置默认存活时长（秒，必须为有限正数）。 |
| Property | `EffectId` | 获取或设置特效唯一标识键。 |
| Property | `MaxConcurrent` | 获取或设置同类特效允许同时存在的最大实例数（`0` 表示仅受全局槽位上限约束）。 |
| Property | `MaxDensityAddedIntervalMsec` | 获取或设置高密拥挤状态（`density = 1`）下附加的最大限流间隔（毫秒）。 |
| Property | `MinIntervalMsec` | 获取或设置同类特效最小触发间隔（毫秒）。 |
| Property | `Priority` | 获取或设置特效默认优先级（数值越大越不易被抢占）。 |
| Property | `RespectReducedMotion` | 获取或设置在开启无障碍减少动态模式时是否压低特效强度。 |
| Method | `Validate(string paramName)` | 校验特效策略各项参数合法性。 |

### `VfxSpawnRequest` {#type-gframework-godot-vfx-pooling-vfxspawnrequest}

触发一次对象池视觉特效的参数载荷，支持位置、旋转、缩放、强度与可选优先级/时长覆盖。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VfxSpawnRequest(string EffectId, float PositionX, float PositionY, float RotationRadians, float Scale, float Intensity, int? PriorityOverride, float? DurationOverrideSeconds)` | 触发一次对象池视觉特效的参数载荷，支持位置、旋转、缩放、强度与可选优先级/时长覆盖。 |
| Property | `DurationOverrideSeconds` | 可选存活时长覆盖（秒）；为空或非正数时沿用策略默认值。 |
| Property | `EffectId` | 目标特效标识键。 |
| Property | `Intensity` | 请求强度倍率（默认 `1f`）。 |
| Property | `PositionX` | 世界或局部 X 坐标。 |
| Property | `PositionY` | 世界或局部 Y 坐标。 |
| Property | `PriorityOverride` | 可选优先级覆盖；为空时沿用策略默认值。 |
| Property | `RotationRadians` | 初始旋转弧度。 |
| Property | `Scale` | 初始缩放倍率（默认 `1f`）。 |

## `GFramework.Godot.Vfx.Portraits` {#ns-gframework-godot-vfx-portraits}

### `GodotLayeredPortrait2D` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d}

薄 Godot 4.8 分层立绘渲染适配控件：将纯托管 `PortraitRigSpec` 与 `LayeredMeshDeformer` 驱动至按深度排列的 `Polygon2D` 网格节点，并支持无障碍减少动态、静态底图模式与扫光着色器调制。

> 线程与共享材质所有权：本控件及其内部复用的静态加法混合材质（`CanvasItemMaterial`） 仅允许在 Godot 主线程访问。纯加法图层共享同一只读 `CanvasItemMaterial` 实例以减少材质切换开销， 调用方不得修改该共享材质属性或手动销毁它；若原生实例失效，控件会在下一次 `GodotLayeredPortrait2D.Configure(PortraitRigSpec, IReadOnlyDictionary<string, Texture2D>)` 时在主线程重建。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `LayerBinding.DeformSpec` | 获取用于网格形变求值的图层规范。 |
| Property | `LayerBinding.GlintMaterial` | 获取可选的扫光着色器材质。 |
| Property | `LayerBinding.PolygonNode` | 获取绑定到场景树的 `Polygon2D` 节点。 |
| Property | `LayerBinding.RestGrid` | 获取图层静止网格拓扑数据。 |
| Property | `LayerBinding.ScratchCanvas` | 获取复用的画布像素顶点暂存缓冲区。 |
| Property | `LayerBinding.ScratchNormalized` | 获取复用的归一化形变顶点暂存缓冲区。 |
| Property | `LayerBinding.Spec` | 获取图层原始配置规范。 |
| Property | `Paused` | 获取或设置是否暂停相位推进（暂停时保持当前相位画面不变）。 |
| Property | `Phase` | 获取或设置当前归一化循环相位（自动环绕至 `[0, 1)`）。 |
| Property | `ReducedMotion` | 获取或设置是否启用无障碍减少动态模式（启用时锁定在静态默认位姿并隐藏闭眼层）。 |
| Property | `Rig` | 获取当前已装配的分层立绘骨架规范；未装配时为 `null`。 |
| Property | `ShowStaticMaster` | 获取或设置是否强制展示静态原始底图位姿（启用时锁定在静态默认位姿并隐藏闭眼层）。 |
| Method | `_Notification(int)` | Inherited documentation. |
| Method | `_Process(double)` | Inherited documentation. |
| Method | `Advance(double deltaSeconds)` | 按给定时间步长推进循环相位，并仅在位姿变化时刷新全部图层网格顶点、透明度调制与扫光着色器相位。 |
| Method | `Configure(PortraitRigSpec spec, IReadOnlyDictionary<string, Texture2D> textures)` | 依据立绘骨架规范与图层纹理映射表重新构建所有 `Polygon2D` 网格节点，并立即求值首帧位姿。 若任一图层纹理缺失或校验失败，则在销毁现有舞台前抛出异常，保证当前立绘不受破坏。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Field | `CachedNames.GlintDarkBoost` | 扫光暗部增益着色器参数名。 |
| Field | `CachedNames.GlintDir` | 扫光方向着色器参数名。 |
| Field | `CachedNames.GlintPhase` | 扫光相位着色器参数名。 |
| Field | `CachedNames.GlintStrength` | 扫光强度着色器参数名。 |
| Field | `CachedNames.GlintSweepSpan` | 扫光跨度着色器参数名。 |
| Field | `CachedNames.GlintSweepStart` | 扫光起始偏移着色器参数名。 |

### `GodotLayeredPortrait2D.MethodName` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_Notification` | Cached name for the '_Notification' method. |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `Advance` | Cached name for the 'Advance' method. |
| Field | `ApplyPose` | Cached name for the 'ApplyPose' method. |
| Field | `ClearStage` | Cached name for the 'ClearStage' method. |
| Field | `GetSharedAdditiveMaterial` | Cached name for the 'GetSharedAdditiveMaterial' method. |
| Field | `UpdateStageTransform` | Cached name for the 'UpdateStageTransform' method. |

### `GodotLayeredPortrait2D.PropertyName` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_stage` | Cached name for the '_stage' field. |
| Field | `Paused` | Cached name for the 'Paused' property. |
| Field | `Phase` | Cached name for the 'Phase' property. |
| Field | `ReducedMotion` | Cached name for the 'ReducedMotion' property. |
| Field | `ShowStaticMaster` | Cached name for the 'ShowStaticMaster' property. |

### `GodotLayeredPortrait2D.SignalName` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `LayeredMeshDeformer` {#type-gframework-godot-vfx-portraits-layeredmeshdeformer}

纯托管分层立绘确定性网格形变核心：无 Godot 运行时依赖，负责参考网格生成、多模式柔性形变、 眨眼/脉冲曲线采样、局部高斯呼吸位移以及网格翻转与边长拉伸审计。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AuditMeshIntegrity(PortraitLayerSpec layer, int phases, int cols, int rows, float aspectRatio)` | 对图层在完整循环的多个相位上执行网格拓扑与拉伸审计，检测三角形翻转与超限拉伸； 自动依据图层最高活跃谐波倍频扩增采样点数以避免高频形变周期混叠漏检，并在进入循环前拒绝超过 `512` 采样上限的请求。 Returns: 包含翻转计数、最小/最大边长拉伸比与综合合法结论的 `PortraitMeshAuditResult`。 |
| Method | `BuildRestGrid(PortraitBounds bounds, int cols, int rows)` | 根据图层包围盒与细分行列数生成归一化静态参考网格与正向绕序三角形拓扑。 Returns: 构建完成的 `PortraitRestGrid`。 |
| Method | `EvaluateBlinkAlpha(PortraitBlinkSpec blink, double phase, double loopDurationSeconds)` | 求值眨眼叠层在给定循环相位下的闭眼透明度（`[0, 1]`）：峰值位于 `PortraitBlinkSpec.BlinkPhase`，窗口外严格为 `0`。 Returns: 平滑钟形曲线采样透明度。 |
| Method | `EvaluatePoint(PortraitLayerSpec layer, float nx, float ny, double phase, float aspectRatio)` | 在给定循环相位下求值单个归一化参考点经图层所有形变组件叠加后的归一化坐标。 Returns: 形变后的归一化二维坐标。 |
| Method | `EvaluatePointDisplacementPx(PortraitLayerSpec layer, float nx, float ny, double phase, int canvasWidth, int canvasHeight)` | 计算指定归一化参考点在给定相位下相对于静态位置的欧氏像素位移量。 Returns: 欧氏像素位移距离（像素）。 |
| Method | `EvaluatePulseOpacity(PortraitPulseSpec pulse, double phase)` | 求值透明度脉冲在给定循环相位下的当前不透明度（落在 `[MinOpacity, MaxOpacity]` 之间）。 Returns: 脉冲调制后的透明度值。 |
| Method | `EvaluateVertices(PortraitLayerSpec layer, PortraitRestGrid restGrid, double phase, Span<Vector2> destination, float aspectRatio)` | 批量求值整个静态参考网格在指定相位下的形变顶点坐标，写入目标缓冲区。 |
| Method | `ResolveEffectiveDeformLayer(PortraitRigSpec rig, PortraitLayerSpec layer)` | 解析图层在骨架上下文中的有效形变规范：若眨眼层声明了 `PortraitBlinkSpec.HeadLayerId`， 自动继承对应头部图层的锚点与运动参数，确保闭眼叠层始终紧锁移动中的面部。 Returns: 可直接用于顶点形变求值的有效 `PortraitLayerSpec`。 |

### `PortraitBlinkSpec` {#type-gframework-godot-vfx-portraits-portraitblinkspec}

眨眼叠层时间窗口与眼部区域规范。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BlinkDurationSec` | 获取或设置单次完整眨眼持续时长（秒，必须为正数，默认 `0.16f`）。 |
| Property | `BlinkPhase` | 获取或设置眨眼闭眼峰值在主循环内的归一化相位（范围 `[0, 1]`，默认 `0.5f`）。 |
| Property | `EyeEllipses` | 获取或设置眨眼覆盖的眼部椭圆集合。 |
| Property | `HeadLayerId` | 获取或设置关联的头部图层标识（可选）。 |
| Method | `Validate(string paramName)` | 校验眨眼时长、峰值相位与全部眼部椭圆参数的合法性。 |

### `PortraitBounds` {#type-gframework-godot-vfx-portraits-portraitbounds}

归一化立绘图层包围盒（坐标范围 `[0, 1]`，要求 `X1 > X0` 且 `Y1 > Y0`）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitBounds()` | 使用完整画布范围 `(0, 0, 1, 1)` 初始化包围盒。 |
| Constructor | `PortraitBounds(float X0, float Y0, float X1, float Y1)` | 归一化立绘图层包围盒（坐标范围 `[0, 1]`，要求 `X1 > X0` 且 `Y1 > Y0`）。 |
| Property | `Full` | 获取覆盖整幅画布的默认归一化包围盒 `(0, 0, 1, 1)`。 |
| Property | `X0` | 左边界归一化 X 坐标。 |
| Property | `X1` | 右边界归一化 X 坐标。 |
| Property | `Y0` | 上边界归一化 Y 坐标。 |
| Property | `Y1` | 下边界归一化 Y 坐标。 |
| Method | `Validate(string paramName)` | 校验包围盒边界是否为有限数、落在 `[0, 1]` 且满足正面积约束。 |

### `PortraitChestBounceSpec` {#type-gframework-godot-vfx-portraits-portraitchestbouncespec}

局部高斯呼吸起伏与轻微垂向惯性微弹规范，通过以 `PortraitChestBounceSpec.Cx`、`PortraitChestBounceSpec.Cy` 为中心、 以 `PortraitChestBounceSpec.Rx`、`PortraitChestBounceSpec.Ry` 为衰减半轴的高斯权重快速平滑衰减，显著降低对肩颈与外轮廓的牵连。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BreathLift` | 获取或设置呼吸垂直抬升振幅（归一化画布坐标）。 |
| Property | `BreathSwell` | 获取或设置呼吸径向扩张系数（设为 `0f` 时不产生任何径向膨胀）。 |
| Property | `Cx` | 获取或设置高斯影响区中心归一化 X 坐标（默认 `0.5f`）。 |
| Property | `Cy` | 获取或设置高斯影响区中心归一化 Y 坐标（默认 `0.5f`）。 |
| Property | `JiggleAmp` | 获取或设置二次谐波微弹振幅（归一化画布坐标）。 |
| Property | `PeriodMult` | 获取或设置主循环内的整数周期倍率（必须 `>= 1`）。 |
| Property | `Rx` | 获取或设置高斯椭圆水平半轴（必须为正数，默认 `0.08f`）。 |
| Property | `Ry` | 获取或设置高斯椭圆垂直半轴（必须为正数，默认 `0.06f`）。 |
| Method | `Validate(string paramName)` | 校验高斯呼吸参数的有限性与正半轴约束。 |

### `PortraitDeformMode` {#type-gframework-godot-vfx-portraits-portraitdeformmode}

分层立绘网格的形变模式，控制图层顶点如何响应周期摆动与锚点权重。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Linear` | 线性波模式：沿指定方向角传播平稳横向行波，适用于披风、飘带与轻质布料。 |
| Field | `Rigid` | 刚体模式：不产生柔性网格摆动，仅跟随刚性枢轴或局部呼吸位姿。 |
| Field | `SplineFlow` | 样条悬臂流模式：以固定根部为悬臂梁产生 C∞ 光滑弯曲形变，适用于长发、衣摆与丝带。 |
| Field | `StrandFlow` | 发束流动模式：沿发丝方向做带弧长补偿的横向摆动，抑制非物理橡皮筋拉伸。 |

### `PortraitEyeEllipse` {#type-gframework-godot-vfx-portraits-portraiteyeellipse}

归一化眼部椭圆区域描述，用于眨眼叠层的区域定位与校验。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitEyeEllipse(float Cx, float Cy, float Rx, float Ry)` | 归一化眼部椭圆区域描述，用于眨眼叠层的区域定位与校验。 |
| Property | `Cx` | 椭圆中心归一化 X 坐标。 |
| Property | `Cy` | 椭圆中心归一化 Y 坐标。 |
| Property | `Rx` | 椭圆水平半轴（必须为正数）。 |
| Property | `Ry` | 椭圆垂直半轴（必须为正数）。 |
| Method | `Validate(string paramName)` | 校验眼部椭圆中心与半轴参数合法性。 |

### `PortraitGlintSpec` {#type-gframework-godot-vfx-portraits-portraitglintspec}

金属/晶面扫光着色器参数规范，对应立绘扫光材质的 uniform 契约。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DarkBoost` | 获取或设置暗部提亮补偿（范围 `[0, 1]`，默认 `0.25f`）。 |
| Property | `DirX` | 获取或设置扫光方向向量 X 分量（默认 `0.75f`）。 |
| Property | `DirY` | 获取或设置扫光方向向量 Y 分量（默认 `0.66f`）。 |
| Property | `PeriodMult` | 获取或设置主循环内的整数周期倍率（必须 `>= 1`）。 |
| Property | `PhaseOffset` | 获取或设置归一化相位偏移。 |
| Property | `Strength` | 获取或设置扫光高光强度（范围 `[0, 2]`，默认 `0.6f`）。 |
| Property | `SweepSpan` | 获取或设置扫光总行程跨度（必须为正数，默认 `1.5f`）。 |
| Property | `SweepStart` | 获取或设置扫光起始位置（默认 `-0.25f`）。 |
| Method | `Validate(string paramName)` | 校验扫光强度、方向、跨度与周期倍率参数合法性。 |

### `PortraitLayerKind` {#type-gframework-godot-vfx-portraits-portraitlayerkind}

分层立绘图层的渲染与语义类别。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Background` | 背景图层。 |
| Field | `Blink` | 眨眼闭眼叠层，随周期性眨眼窗口平滑淡入淡出。 |
| Field | `Glow` | 自发光叠层，默认采用加法混合并可配合脉冲透明度。 |
| Field | `Part` | 主体或可动部件图层（躯干、头部、发丝、服饰、配饰等）。 |

### `PortraitLayerSpec` {#type-gframework-godot-vfx-portraits-portraitlayerspec}

单个分层立绘图层的完整绑定规范，涵盖纹理路径、语义类别、包围盒及所有可选运动与视觉调制组件。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Blink` | 获取或设置可选的眨眼叠层参数。 |
| Property | `Bounds` | 获取或设置图层在画布中的归一化包围盒（默认覆盖整幅画布）。 |
| Property | `ChestBounce` | 获取或设置可选的局部高斯呼吸微弹参数。 |
| Property | `Glint` | 获取或设置可选的扫光着色器参数。 |
| Property | `Id` | 获取或设置图层在当前立绘骨架内的唯一标识。 |
| Property | `Kind` | 获取或设置图层语义与混合类别（默认 `PortraitLayerKind.Part`）。 |
| Property | `Motion` | 获取或设置可选的刚性/半刚性周期运动参数。 |
| Property | `Opacity` | 获取或设置基础不透明度（范围 `[0, 1]`，默认 `1f`）。 |
| Property | `ParentPivot` | 获取或设置可选的父级枢轴联动参数。 |
| Property | `Pin` | 获取或设置可选的根部锚定钉点定义。 |
| Property | `Pulse` | 获取或设置可选的透明度脉冲参数。 |
| Property | `Role` | 获取或设置可选的语义角色标签（如 `"hair_front"`、`"torso"`）。 |
| Property | `Sway` | 获取或设置可选的柔性摆动形变参数。 |
| Property | `TexturePath` | 获取或设置可选的纹理相对文件名或资源路径（例如 `"02_body.png"`）。 |
| Property | `ZDepth` | 获取或设置图层渲染深度（值越大越靠前）。 |
| Method | `Validate(string paramName)` | 校验图层自身属性与全部非空子规范的完整性与数值边界。 |

### `PortraitMeshAuditResult` {#type-gframework-godot-vfx-portraits-portraitmeshauditresult}

分层立绘网格完整性审计结果，报告采样周期内的翻转三角形数量与边长拉伸极值。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitMeshAuditResult(int FlippedTriangles, float MinEdgeStretch, float MaxEdgeStretch, bool IsValid)` | 分层立绘网格完整性审计结果，报告采样周期内的翻转三角形数量与边长拉伸极值。 |
| Property | `FlippedTriangles` | 全部采样相位中累计出现非正有向面积的翻转三角形数。 |
| Property | `IsValid` | 是否同时满足零翻转且边长拉伸比落在 `[0.65, 1.35]` 安全区间内。 |
| Property | `MaxEdgeStretch` | 全部采样相位中观测到的最大边长拉伸比。 |
| Property | `MinEdgeStretch` | 全部采样相位中观测到的最小边长拉伸比。 |

### `PortraitMotionSpec` {#type-gframework-godot-vfx-portraits-portraitmotionspec}

图层刚性/半刚性周期运动规范，支持绕锚定根点的钟摆旋转与轻微垂直漂浮。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `FloatEnabled` | 获取或设置是否启用轻微垂直悬浮位移。 |
| Property | `PendulumDeg` | 获取或设置钟摆最大摆角（角度制）。 |
| Property | `PeriodMult` | 获取或设置主循环内的整数周期倍率（必须 `>= 1`）。 |
| Property | `PhaseOffset` | 获取或设置归一化相位偏移。 |
| Method | `Validate(string paramName)` | 校验运动参数的数值合法性。 |

### `PortraitParentPivotSpec` {#type-gframework-godot-vfx-portraits-portraitparentpivotspec}

父级联动枢轴规范：使子图层整体跟随父部件枢轴做刚性钟摆旋转。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitParentPivotSpec(float X, float Y, float PendulumDeg, int PeriodMult, float PhaseOffset)` | 父级联动枢轴规范：使子图层整体跟随父部件枢轴做刚性钟摆旋转。 |
| Property | `PendulumDeg` | 父级钟摆最大摆角（角度制）。 |
| Property | `PeriodMult` | 主循环内的整数周期倍率（必须 `>= 1`）。 |
| Property | `PhaseOffset` | 归一化相位偏移。 |
| Property | `X` | 父级枢轴归一化 X 坐标。 |
| Property | `Y` | 父级枢轴归一化 Y 坐标。 |
| Method | `Validate(string paramName)` | 校验父级枢轴坐标、摆角与周期倍率合法性。 |

### `PortraitPinSpec` {#type-gframework-godot-vfx-portraits-portraitpinspec}

图层锚定骨骼/钉点定义：由根点 `(X0, Y0)` 指向末端 `(X1, Y1)`，并指定完全锁定半径与过渡影响半径。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitPinSpec(float X0, float Y0, float X1, float Y1, float FixedRadius, float InfluenceRadius)` | 图层锚定骨骼/钉点定义：由根点 `(X0, Y0)` 指向末端 `(X1, Y1)`，并指定完全锁定半径与过渡影响半径。 |
| Property | `FixedRadius` | 根部完全锁定半径（归一化距离，默认 `0.05f`）。 |
| Property | `InfluenceRadius` | 平滑过渡至满权重的影响半径（归一化距离，默认 `0.25f`）。 |
| Property | `X0` | 锚定根点归一化 X 坐标。 |
| Property | `X1` | 锚定轴向末端归一化 X 坐标。 |
| Property | `Y0` | 锚定根点归一化 Y 坐标。 |
| Property | `Y1` | 锚定轴向末端归一化 Y 坐标。 |
| Method | `Validate(string paramName)` | 校验锚点坐标与半径参数的有限性与顺序约束。 |

### `PortraitPulseSpec` {#type-gframework-godot-vfx-portraits-portraitpulsespec}

图层周期透明度脉冲规范，常用于自发光与呼吸微光图层。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `MaxOpacity` | 获取或设置最高透明度（范围 `[0, 1]` 且不得小于 `PortraitPulseSpec.MinOpacity`，默认 `1f`）。 |
| Property | `MinOpacity` | 获取或设置最低透明度（范围 `[0, 1]`，默认 `0.5f`）。 |
| Property | `PeriodMult` | 获取或设置主循环内的整数周期倍率（必须 `>= 1`）。 |
| Property | `PhaseOffset` | 获取或设置归一化相位偏移。 |
| Method | `Validate(string paramName)` | 校验脉冲透明度上下限与周期倍率合法性。 |

### `PortraitRestGrid` {#type-gframework-godot-vfx-portraits-portraitrestgrid}

图层静态参考网格，保存归一化顶点位置、对应 UV 坐标与三角形索引拓扑。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitRestGrid(Vector2[] restPositions, Vector2[] uvs, int[] indices, int cols, int rows)` | 使用预构建的顶点、UV 与三角形索引初始化静态网格实例。 |
| Property | `Cols` | 获取网格列数。 |
| Property | `Indices` | 获取三角形拓扑索引数组（长度为 `Cols * Rows * 6`）。 |
| Property | `RestPositions` | 获取归一化静态顶点坐标数组。 |
| Property | `Rows` | 获取网格行数。 |
| Property | `Uvs` | 获取归一化纹理坐标数组。 |

### `PortraitRigParser` {#type-gframework-godot-vfx-portraits-portraitrigparser}

纯托管分层立绘骨架 JSON 解析器：零反射读取并校验为 `PortraitRigSpec`，不依赖 Godot 原生运行时。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Parse(string json)` | 解析并校验分层立绘骨架 JSON 文本。 Returns: 校验通过的 `PortraitRigSpec` 实例。 |

### `PortraitRigSpec` {#type-gframework-godot-vfx-portraits-portraitrigspec}

纯托管分层立绘骨架规范，定义画布尺寸、无缝循环时长、网格细分密度以及全部有序图层声明。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CanvasHeight` | 获取或设置逻辑画布高度（像素，必须为正数，默认 `1024`）。 |
| Property | `CanvasWidth` | 获取或设置逻辑画布宽度（像素，必须为正数，默认 `1024`）。 |
| Property | `GridCols` | 获取或设置图层变形网格列数（范围 `[2, 32]`，默认 `12`）。 |
| Property | `GridRows` | 获取或设置图层变形网格行数（范围 `[2, 32]`，默认 `12`）。 |
| Property | `Layers` | 获取或设置立绘包含的全部图层规范列表。 |
| Property | `LoopDurationSeconds` | 获取或设置主动画无缝循环周期（秒，必须为正有限数，默认 `4.0`）。 |
| Property | `SchemaVersion` | 获取或设置清单 schema 版本号（固定为 `PortraitRigSpec.SupportedSchemaVersion`）。 |
| Method | `Validate(string paramName)` | 校验骨架规范与全部图层定义的完整性、唯一性与边界合法性。 |
| Field | `MaxGridSubdivisions` | 允许的最大网格细分列/行数。 |
| Field | `MinGridSubdivisions` | 允许的最小网格细分列/行数。 |
| Field | `SupportedSchemaVersion` | 当前支持的分层立绘骨架清单 schema 版本号。 |

### `PortraitStageController` {#type-gframework-godot-vfx-portraits-portraitstagecontroller}

纯托管分层立绘播放与舞台适配控制器：封装 `GodotLayeredPortrait2D` 的原子化配置预校验、 循环相位步进、无障碍静态位姿判定、等比居中缩放变换与图层材质混合模式选择，便于无 Godot 运行时直接单测。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Paused` | 获取或设置是否暂停相位推进（暂停时保持当前相位画面不变）。 |
| Property | `Phase` | 获取或设置当前归一化循环相位（自动环绕至 `[0, 1)`）。 |
| Property | `ReducedMotion` | 获取或设置是否启用无障碍减少动态模式（启用时锁定在静态默认位姿并隐藏闭眼层）。 |
| Property | `Rig` | 获取当前已提交的立绘骨架规范；未装配时为 `null`。 |
| Property | `ShowStaticMaster` | 获取或设置是否强制展示静态原始底图位姿（启用时锁定在静态默认位姿并隐藏闭眼层）。 |
| Property | `UseStaticPose` | 获取当前是否处于静态位姿锁定状态。 |
| Method | `Clear()` | 清空当前已提交的立绘骨架引用。 |
| Method | `CommitRig(PortraitRigSpec spec)` | 提交已通过预校验的新骨架规范并重置循环相位至 `0`。 |
| Method | `ComputeStageFitTransform(float targetWidth, float targetHeight, int canvasWidth, int canvasHeight)` | 计算在目标控件尺寸下等比居中容纳立绘逻辑画布的缩放与偏移变换。 Returns: 包含统一缩放比与居中偏移坐标的 `StageTransform`。 |
| Method | `MarkPoseApplied(bool useStaticPose)` | 记录当前骨架的最近一次已渲染位姿状态，供 `PortraitStageController.TryAdvanceIfDirty(double, ref bool)` 跳过静止/暂停帧的冗余网格上传。 |
| Method | `PrepareLayers<TTexture>(PortraitRigSpec spec, IReadOnlyDictionary<string, TTexture> textures)` | 预校验骨架规范并按深度顺序解析全部图层纹理、有效形变规范与材质混合模式； 任意纹理缺失时在变更控制器状态前抛出异常，保证旧立绘不受破坏。 Returns: 按 `PortraitLayerSpec.ZDepth` 升序排列的已解析图层计划数组。 |
| Method | `ResolveLayerMaterialKind(PortraitLayerSpec layer)` | 依据图层类型与扫光配置决定应绑定的着色器与混合模式，确保 `Glow` 层叠加扫光时保留加法混合。 Returns: 对应的 `LayerMaterialKind`。 |
| Method | `TryAdvance(double deltaSeconds, ref bool useStaticPose)` | 根据时间步长推进循环相位，并返回当前帧是否应锁定静态位姿。 Returns: 若存在有效骨架规范且可应用姿态则返回 `true`；否则返回 `false`。 |
| Method | `TryAdvanceIfDirty(double deltaSeconds, ref bool useStaticPose)` | 推进循环相位并仅在位姿或可变图层渲染规范相对上次渲染状态发生变化时返回 `true`， 避免静止模式或暂停状态下每帧重复计算形变与跨互操作写入 `Polygon2D.Polygon`。 Returns: 需要重新提交顶点/透明度/扫光参数时返回 `true`；位姿与规范未变时返回 `false`。 |

### `PortraitStageController.LayerMaterialKind` {#type-gframework-godot-vfx-portraits-portraitstagecontroller-layermaterialkind}

图层渲染材质与混合模式分类。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Additive` | 纯加法混合自发光材质（`CanvasItemMaterial.BlendModeEnum.Add`），适用于未配置扫光的 `Glow` 图层。 |
| Field | `Default` | 使用默认普通 Alpha 混合（无额外自定义材质）。 |
| Field | `Glint` | 普通 Alpha 混合下的立绘斜向高光扫光着色器材质，适用于非 `Glow` 图层的扫光效果。 |
| Field | `GlintAdditive` | 保留 `blend_add, unshaded` 加法混合的立绘斜向扫光着色器材质，适用于同时启用扫光的 `Glow` 图层。 |

### `PortraitStageController.PreparedLayer<T>` {#type-gframework-godot-vfx-portraits-portraitstagecontroller-preparedlayer-1}

预解析完成的单个图层装配计划。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PreparedLayer(PortraitLayerSpec, PortraitLayerSpec, T, LayerMaterialKind)` | 预解析完成的单个图层装配计划。 |

### `PortraitStageController.StageTransform` {#type-gframework-godot-vfx-portraits-portraitstagecontroller-stagetransform}

控件尺寸变化时立绘舞台的等比居中变换参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StageTransform(float, float, float)` | 控件尺寸变化时立绘舞台的等比居中变换参数。 |

### `PortraitSwaySpec` {#type-gframework-godot-vfx-portraits-portraitswayspec}

图层柔性摆动参数规范，控制形变模式、振幅、波频、整数周期倍率及发束散布度。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Amplitude` | 获取或设置归一化摆动振幅（必须非负）。 |
| Property | `DirectionDeg` | 获取或设置主行波方向角（角度制）。 |
| Property | `Irregularity` | 获取或设置高次谐波扰动不规则度（范围 `[0, 1]`）。 |
| Property | `Mode` | 获取或设置网格形变模式（默认 `PortraitDeformMode.Rigid`）。 |
| Property | `PeriodMult` | 获取或设置主循环内的整数周期倍率（必须 `>= 1` 以保证无缝循环）。 |
| Property | `PhaseOffset` | 获取或设置归一化相位偏移（`1.0` 表示一个完整周期）。 |
| Property | `StrandSpread` | 获取或设置发束横向相位散布系数（范围 `[0, 3]`，默认 `1f`）。 |
| Property | `WaveFreq` | 获取或设置空间波频（必须非负，默认 `1f`）。 |
| Method | `Validate(string paramName)` | 校验摆动参数的枚举合法性与数值边界。 |

## `GFramework.Godot.Vfx.Preview` {#ns-gframework-godot-vfx-preview}

### `VisualWorkbenchSnapshots` {#type-gframework-godot-vfx-preview-visualworkbenchsnapshots}

纯托管确定性 A/B 参数快照存储：用于在视觉调参工作台中登记默认值、切换 A/B 对比槽位并导出与默认值的差异行。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ActiveSlot` | 获取当前生效槽位标签（`"Default"`、`"A"`、`"B"` 或 `"Custom"`）。 |
| Property | `HasSlotA` | 获取是否已保存 A 槽位快照。 |
| Property | `HasSlotB` | 获取是否已保存 B 槽位快照。 |
| Method | `ApplySlotA()` | 将 A 槽位快照恢复为当前参数。 Returns: 若 A 槽位已保存并成功应用则返回 `true`，否则返回 `false`。 |
| Method | `ApplySlotB()` | 将 B 槽位快照恢复为当前参数。 Returns: 若 B 槽位已保存并成功应用则返回 `true`，否则返回 `false`。 |
| Method | `ExportDiffLines()` | 导出所有当前值相对已登记默认值偏差超过 `1e-6`（以及无默认值的自定义键）的参数行， 按序数排序并以 `CultureInfo.InvariantCulture` 格式化为单行 `key = value`（转义键中的回车与换行符，保留字面反斜杠）。 Returns: 按序数排序的差异参数行只读列表。 |
| Method | `GetValue(string key)` | 读取指定参数的当前值。 Returns: 该参数当前的数值。 |
| Method | `RegisterDefault(string key, double value)` | 登记参数默认值；若该参数尚无当前值或当前仍处于默认槽位，则同步更新当前值。 |
| Method | `ResetToDefaults()` | 将当前参数重置为所有已登记的默认值，并将活跃槽位设为 `"Default"`（保留已保存的 A/B 快照）。 |
| Method | `SaveSlotA()` | 将当前全部参数快照保存至 A 槽位，并激活 `"A"`。 |
| Method | `SaveSlotB()` | 将当前全部参数快照保存至 B 槽位，并激活 `"B"`。 |
| Method | `SetValue(string key, double value)` | 更新指定参数的当前值并将活跃槽位标记为 `"Custom"`。 |
| Method | `ToggleAB()` | 在已保存的 A/B 槽位间切换并返回切换后生效的槽位标签（`"A"` 或 `"B"`）。 Returns: 切换后生效的槽位标签（`"A"` 或 `"B"`）。 |
| Method | `TryGetValue(string key, ref double value)` | 尝试读取指定参数的当前值。 Returns: 若参数存在则返回 `true`，否则返回 `false`。 |
| Field | `CustomSlotLabel` | 自定义编辑状态标签。 |
| Field | `DefaultSlotLabel` | 默认参数槽位标签。 |
| Field | `SlotALabel` | A 对比槽位标签。 |
| Field | `SlotBLabel` | B 对比槽位标签。 |

## `GFramework.Godot.Vfx.Rendering` {#ns-gframework-godot-vfx-rendering}

### `GodotMultiMesh2DBuffer` {#type-gframework-godot-vfx-rendering-godotmultimesh2dbuffer}

可复用、自动按 2 的幂扩容的 2D `MultiMesh` 批量绘制缓冲区： 通过每帧 `GodotMultiMesh2DBuffer.BeginFrame()` -&gt; `GodotMultiMesh2DBuffer.Push(Transform2D, Color?, Color?)` -&gt; `GodotMultiMesh2DBuffer.Flush()` 流程， 以单一 Draw Call 高效渲染成百上千个弹幕、血条、粒子片元或地面标记，避免每帧增删节点。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotMultiMesh2DBuffer(MultiMesh multiMesh, int initialCapacity, bool useColors, bool useCustomData)` | 初始化 2D 批量实例缓冲区并配置关联的 `MultiMesh`。 |
| Property | `Capacity` | 获取当前缓冲区容量。 |
| Property | `Count` | 获取当前帧已压入的实例数量。 |
| Method | `BeginFrame()` | 重置当前帧写入游标，准备写入新一帧实例数据。 |
| Method | `ComputeNextCapacity(int currentCapacity, int requiredCount)` | 计算按 2 的幂向上增长的目标容量（纯托管静态方法，便于单元测试）。 Returns: 不小于 `requiredCount` 的目标容量。 |
| Method | `Flush()` | 将本帧压入的全部实例提交到 `MultiMesh` 并更新 `MultiMesh.VisibleInstanceCount`。 |
| Method | `Push(Transform2D transform, Color? color, Color? customData)` | 向当前帧缓冲区追加一个 2D 实例变换与可选颜色及自定义数据。 |

## `GFramework.Godot.Vfx.Shaders` {#ns-gframework-godot-vfx-shaders}

### `GodotVisualShaders` {#type-gframework-godot-vfx-shaders-godotvisualshaders}

内置 `gl_compatibility` 安全的 2D `canvas_item` 着色器源码与材质工厂： 覆盖阵营/环境染色与受击闪白、双层加法自发光（`blend_add`）、三通道遮罩调色板替换、 阶梯漫反射法线金属高光、双缓冲调色板渐变特效以及立绘斜向扫光。

> 线程与所有权约定：底层共享 `Shader` 缓存必须在 Godot 主线程调用材质工厂方法时访问； 托管并发字典仅保护集合完整性，不代表允许在后台工作线程创建或校验原生 Godot `Shader` 资源。
> 调用方独占每次工厂调用返回的 `ShaderMaterial` 实例，可自由覆写 uniform 参数或释放该材质， 但不得修改其引用的共享 `Shader.Code` 或手动销毁共享 `Shader` 实例。 调用 `GodotVisualShaders.ClearShaderCache()` 仅移除静态缓存表中的托管引用，不影响已创建的 `ShaderMaterial` （它们仍通过 Godot `RefCounted` 持有各自着色器引用）；后续工厂调用将重新编译并缓存新的 `Shader`。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ClearShaderCache()` | 清空已缓存的内置共享 `Shader` 资源（通常用于测试隔离或进程关闭前释放原生引用）。 |
| Method | `CreateDualBufferPaletteFxMaterial()` | 创建配置好双缓冲亮度调色板重映射与附加辉光特效着色器的 `ShaderMaterial`。 Returns: 新的 `ShaderMaterial` 实例。 |
| Method | `CreateDualLayerGlowMaterial()` | 创建配置好双层加法自发光（`blend_add, unshaded`）着色器的 `ShaderMaterial`。 Returns: 新的 `ShaderMaterial` 实例。 |
| Method | `CreateEntityTintRimFlashMaterial()` | 创建配置好 GPU 阵营染色、环境色调、边缘轮廓光与受击闪白着色器的 `ShaderMaterial`。 Returns: 新的 `ShaderMaterial` 实例（调用方可在 Godot 节点上覆写各项 uniform）。 |
| Method | `CreatePaletteMaskMaterial()` | 创建配置好三通道遮罩调色板替换着色器的 `ShaderMaterial`。 Returns: 新的 `ShaderMaterial` 实例。 |
| Method | `CreatePortraitGlintAdditiveMaterial()` | 创建配置好立绘斜向高光扫光加法混合着色器（`blend_add, unshaded`）的 `ShaderMaterial`。 Returns: 新的 `ShaderMaterial` 实例。 |
| Method | `CreatePortraitGlintMaterial()` | 创建配置好立绘斜向高光扫光着色器的 `ShaderMaterial`。 Returns: 新的 `ShaderMaterial` 实例。 |
| Method | `CreateSteppedNormalMetallicMaterial()` | 创建配置好阶梯漫反射法线与 Blinn-Phong 金属高光着色器的 `ShaderMaterial`。 Returns: 新的 `ShaderMaterial` 实例。 |
| Field | `DualBufferPaletteFxShaderCode` | 双缓冲亮度调色板重映射与附加辉光特效着色器源码：支持最近邻 1D 渐变映射、亮度辉光与受击闪白（兼容 `gl_compatibility`）。 |
| Field | `DualLayerAdditiveGlowShaderCode` | 双层加法自发光着色器源码（核心白炽 + 外圈光晕，使用 `blend_add, unshaded`，兼容 `gl_compatibility`）。 |
| Field | `EntityTintRimFlashShaderCode` | GPU 阵营染色 + 环境色调融合 + 1 像素轮廓边缘光 + 受击闪白着色器源码（兼容 `gl_compatibility`）。 |
| Field | `PaletteMaskSwapShaderCode` | RGB 通道遮罩调色板替换着色器源码：将纹理 R/G/B 通道分别映射至主色、辅色、强调色，并支持受击闪白（兼容 `gl_compatibility`）。 |
| Field | `PortraitGlintAdditiveShaderCode` | 立绘斜向高光扫光着色器源码（加法混合变体，适用于 `Glow` 自发光层叠加扫光，兼容 `gl_compatibility`）。 |
| Field | `PortraitGlintShaderCode` | 立绘斜向高光扫光着色器源码：结合高光亮度权重、暗部微光补偿与冷暖色温自适应混合（兼容 `gl_compatibility`）。 |
| Field | `SteppedNormalMetallicShaderCode` | 阶梯漫反射法线与 Blinn-Phong 金属高光着色器源码：支持法线贴图、金属度贴图、白模灰度检视与受击闪白（兼容 `gl_compatibility`）。 |

## `GFramework.Godot.Vfx.Sprites` {#ns-gframework-godot-vfx-sprites}

### `PixelRegionAnimator` {#type-gframework-godot-vfx-sprites-pixelregionanimator}

纯托管像素图集区域动画状态机与脏标记 `ImageTexture.Update(Image)` 辅助工具： 按帧率推进矩形区域索引（支持循环、单次与往返模式），并仅在帧变化时置位脏标记以规避冗余 GPU 纹理上传。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PixelRegionAnimator(IEnumerable<Rect2> frames, double fps, bool loop, bool pingPong)` | 初始化像素区域动画器。 |
| Property | `CurrentFrameIndex` | 获取当前帧索引。 |
| Property | `CurrentRegion` | 获取当前激活的图集区域矩形。 |
| Property | `FrameCount` | 获取总帧数。 |
| Property | `IsDirty` | 获取自上次消费以来帧区域是否发生变化。 |
| Property | `IsFinished` | 获取单次播放动画是否已到达尾帧。 |
| Property | `Loop` | 获取或设置是否循环播放。 |
| Property | `PingPong` | 获取或设置是否采用往返播放。 |
| Method | `ApplyDirtyImageUpdate(ref ImageTexture texture, Image source, ref bool dirty)` | 仅当脏标记为真时将更新后的 `Image` 像素数据上传到已有 `ImageTexture`（尺寸一致时零重新分配）。 Returns: 实际执行了纹理上传或创建时返回 `true`。 |
| Method | `ConsumeDirty()` | 消费并清除当前脏标记。 Returns: 调用前为脏返回 `true`。 |
| Method | `Reset()` | 重置动画回到第 0 帧并置位脏标记。 |
| Method | `SetFps(double fps)` | 更新播放帧率。 |
| Method | `Update(double deltaSeconds)` | 按帧增量推进动画并在帧索引变化时置位 `PixelRegionAnimator.IsDirty`。 Returns: 本帧发生了帧索引切换时返回 `true`。 |

### `SpriteFramesBuilder` {#type-gframework-godot-vfx-sprites-spriteframesbuilder}

薄 Godot 适配器：依据 `SpriteSheetSpec` 与已加载的 `Texture2D` 图集， 以零像素拷贝的 `AtlasTexture` 区域切片构建 `SpriteFrames`。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Build(SpriteSheetSpec spec, Texture2D atlas)` | 按图集规范与纹理实例构建完整的 `SpriteFrames` 资源。 Returns: 包含全部动画切片与帧率/循环配置的 `SpriteFrames` 实例。 |

### `SpriteSheetAnimationSpec` {#type-gframework-godot-vfx-sprites-spritesheetanimationspec}

精灵图集单条动画切片描述，用于声明图集行号、起始列、帧数、帧率与循环策略。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Fps` | 获取或设置动画播放帧率（FPS，必须为有限正数）。 |
| Property | `FrameCount` | 获取或设置当前动画包含的连续帧数（必须为正数）。 |
| Property | `Loop` | 获取或设置动画是否循环播放。 |
| Property | `Name` | 获取或设置动画名称（例如 `"idle"`、`"attack"`）。 |
| Property | `Row` | 获取或设置动画在图集网格中的零基行号。 |
| Property | `StartColumn` | 获取或设置动画在当前行中的零基起始列号。 |
| Method | `Validate(int columns, int rows, string paramName)` | 校验单条动画切片配置是否在图集网格范围内且参数合法。 |

### `SpriteSheetManifestParser` {#type-gframework-godot-vfx-sprites-spritesheetmanifestparser}

纯托管精灵图集清单解析器：将符合 schema v1 的 JSON 文本解析并校验为 `SpriteSheetSpec`，不依赖 Godot 原生运行时。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Parse(string json)` | 解析并校验精灵图集 JSON 清单文本。 Returns: 校验通过的 `SpriteSheetSpec` 实例。 |

### `SpriteSheetSpec` {#type-gframework-godot-vfx-sprites-spritesheetspec}

纯托管精灵图集网格与动画清单规范，定义纹理路径、单帧尺寸、行列网格、锚点与全部动画切片。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Animations` | 获取或设置该图集声明的动画切片列表。 |
| Property | `Columns` | 获取或设置图集网格总列数（必须为正数）。 |
| Property | `FrameHeight` | 获取或设置单帧高度（像素，必须为正数）。 |
| Property | `FrameWidth` | 获取或设置单帧宽度（像素，必须为正数）。 |
| Property | `PivotX` | 获取或设置归一化水平锚点（通常为 `0.5f` 居中）。 |
| Property | `PivotY` | 获取或设置归一化垂直锚点（通常为 `0.5f` 居中或 `1.0f` 脚底对齐）。 |
| Property | `Rows` | 获取或设置图集网格总行数（必须为正数）。 |
| Property | `SchemaVersion` | 获取或设置清单 schema 版本号（固定为 `SpriteSheetSpec.SupportedSchemaVersion`）。 |
| Property | `TexturePath` | 获取或设置图集纹理资源路径（例如 `"res://assets/vfx/impact_sheet.png"`）。 |
| Method | `Validate(string paramName)` | 校验图集规范与所有动画切片的完整性与边界合法性。 |
| Field | `SupportedSchemaVersion` | 当前支持的精灵图集清单 schema 版本号。 |

## `GFramework.Godot.Vfx.Text` {#ns-gframework-godot-vfx-text}

### `FloatingNumberAggregator` {#type-gframework-godot-vfx-text-floatingnumberaggregator}

纯托管世界空间飘字数值聚合器：在短时间窗内合并同一目标与分类的连续伤害/治疗跳字， 支持同屏条目上限淘汰、上升位移推进与自定义格式化，避免高频 DoT/霰弹满屏堆叠掉帧。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FloatingNumberAggregator(int maxEntries, double mergeWindowSeconds, float riseSpeedPxPerSecond)` | 初始化飘字聚合器。 |
| Property | `Entries` | 获取当前活跃飘字列表只读视图。 |
| Method | `Clear()` | 清空全部活跃飘字。 |
| Method | `PushNumber(long targetId, string category, double amount, Vector2 worldPosition, Color color, float scale, double lifetimeSeconds, Func<double, string> formatter)` | 推送一条数值飘字；若存在同一 `targetId` 与 `category` 且仍在合并窗内，则累加数值并刷新寿命。 Returns: 新增或合并后的飘字条目。 |
| Method | `PushText(string text, Vector2 worldPosition, Color color, float scale, double lifetimeSeconds)` | 推送一条纯文本状态飘字（不参与数值合并，如“闪避”、“免疫”）。 Returns: 新增的飘字条目。 |
| Method | `Update(double deltaSeconds, bool reducedMotion)` | 按帧增量推进全部飘字的上升位移与寿命并回收已过期条目。 |

### `FloatingTextEntry` {#type-gframework-godot-vfx-text-floatingtextentry}

表示一条世界空间飘字（伤害、治疗、暴击或状态提示）的运行态快照。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FloatingTextEntry(long Id, long TargetId, string Category, double Amount, string DisplayText, Vector2 WorldPosition, Color Color, float Scale, double AgeSeconds, double LifetimeSeconds)` | 表示一条世界空间飘字（伤害、治疗、暴击或状态提示）的运行态快照。 |
| Property | `AgeSeconds` | 已存活时长（秒）。 |
| Property | `Alpha` | 获取当前建议不透明度（尾部 30% 线性淡出）。 |
| Property | `Amount` | 当前累计数值（纯文本提示时为 0）。 |
| Property | `Category` | 飘字语义分类（如 `damage`、`heal`、`crit`）。 |
| Property | `Color` | 文字颜色。 |
| Property | `DisplayText` | 最终渲染文本。 |
| Property | `Id` | 单调递增唯一标识。 |
| Property | `LifetimeSeconds` | 总存活时长（秒）。 |
| Property | `NormalizedAge` | 获取归一化生命周期进度（`[0, 1]`）。 |
| Property | `Scale` | 文字缩放倍率。 |
| Property | `TargetId` | 可选目标实体标识（用于短时间窗内合并同目标同分类数值）。 |
| Property | `WorldPosition` | 当前世界坐标。 |

### `GodotWorldTextOverlay` {#type-gframework-godot-vfx-text-godotworldtextoverlay}

轻量级世界空间飘字渲染覆盖节点（`Node2D`）： 使用单个 `CanvasItem._Draw()` 批量绘制 `FloatingNumberAggregator` 中的全部活跃飘字， 零子节点创建与销毁开销，并自动尊重 `GodotUiMotion.GlobalReducedMotion`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotWorldTextOverlay()` | 使用默认聚合器配置初始化世界空间飘字覆盖节点。 |
| Constructor | `GodotWorldTextOverlay(FloatingNumberAggregator aggregator)` | 使用指定飘字聚合器初始化覆盖节点。 |
| Property | `Aggregator` | 获取底层飘字数值聚合器。 |
| Property | `BaseFontSize` | 获取或设置基准字号（像素，默认 `18`）。 |
| Property | `DrawShadow` | 获取或设置是否绘制文字阴影描边以提升战场对比度（默认 `true`）。 |
| Property | `Font` | 获取或设置绘制飘字使用的字体；为空时回退至 `ThemeDB.FallbackFont`。 |
| Property | `ShowNumbers` | 获取或设置是否允许显示飘字（可绑定至 `AccessibilitySettings.ShowDamageNumbers`，默认 `true`）。 |
| Method | `_Draw()` | Inherited documentation. |
| Method | `_Process(double)` | Inherited documentation. |
| Method | `ComputeCenteredDrawOrigin(Vector2 centerPosition, float measuredWidth)` | 依据测量得到的文本宽度计算使文本水平居中于 `centerPosition` 的基线左端绘制坐标。 Returns: 供 `CanvasItem.DrawString` 使用的水平居中起始坐标。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `GodotWorldTextOverlay.MethodName` {#type-gframework-godot-vfx-text-godotworldtextoverlay-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_Draw` | Cached name for the '_Draw' method. |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `ComputeCenteredDrawOrigin` | Cached name for the 'ComputeCenteredDrawOrigin' method. |

### `GodotWorldTextOverlay.PropertyName` {#type-gframework-godot-vfx-text-godotworldtextoverlay-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `BaseFontSize` | Cached name for the 'BaseFontSize' property. |
| Field | `DrawShadow` | Cached name for the 'DrawShadow' property. |
| Field | `Font` | Cached name for the 'Font' property. |
| Field | `ShowNumbers` | Cached name for the 'ShowNumbers' property. |

### `GodotWorldTextOverlay.SignalName` {#type-gframework-godot-vfx-text-godotworldtextoverlay-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.
