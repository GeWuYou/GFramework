---
title: "GFramework.Godot API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Godot."
packages:
  - "GeWuYou.GFramework.Godot"
doc_type: "reference"
generated: true
---

# GFramework.Godot {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Godot` |
| Assembly | `GFramework.Godot` |
| Target Frameworks | `net10.0` |
| Namespaces | 25 |
| Documented Types | 331 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Architectures`](#ns-gframework-godot-architectures) | 9 |
| [`GFramework.Godot.Audio`](#ns-gframework-godot-audio) | 37 |
| [`GFramework.Godot.Camera`](#ns-gframework-godot-camera) | 5 |
| [`GFramework.Godot.Content`](#ns-gframework-godot-content) | 4 |
| [`GFramework.Godot.Coroutine`](#ns-gframework-godot-coroutine) | 12 |
| [`GFramework.Godot.Data`](#ns-gframework-godot-data) | 10 |
| [`GFramework.Godot.Diagnostics`](#ns-gframework-godot-diagnostics) | 11 |
| [`GFramework.Godot.Extensions`](#ns-gframework-godot-extensions) | 3 |
| [`GFramework.Godot.Extensions.Signal`](#ns-gframework-godot-extensions-signal) | 2 |
| [`GFramework.Godot.Host`](#ns-gframework-godot-host) | 11 |
| [`GFramework.Godot.Input`](#ns-gframework-godot-input) | 9 |
| [`GFramework.Godot.Localization`](#ns-gframework-godot-localization) | 6 |
| [`GFramework.Godot.Logging`](#ns-gframework-godot-logging) | 11 |
| [`GFramework.Godot.Pause`](#ns-gframework-godot-pause) | 1 |
| [`GFramework.Godot.Pool`](#ns-gframework-godot-pool) | 2 |
| [`GFramework.Godot.Rendering`](#ns-gframework-godot-rendering) | 9 |
| [`GFramework.Godot.Scene`](#ns-gframework-godot-scene) | 27 |
| [`GFramework.Godot.Setting`](#ns-gframework-godot-setting) | 12 |
| [`GFramework.Godot.Setting.Data`](#ns-gframework-godot-setting-data) | 3 |
| [`GFramework.Godot.Storage`](#ns-gframework-godot-storage) | 1 |
| [`GFramework.Godot.Testing`](#ns-gframework-godot-testing) | 27 |
| [`GFramework.Godot.Text`](#ns-gframework-godot-text) | 22 |
| [`GFramework.Godot.Text.Effects`](#ns-gframework-godot-text-effects) | 36 |
| [`GFramework.Godot.Typography`](#ns-gframework-godot-typography) | 2 |
| [`GFramework.Godot.UI`](#ns-gframework-godot-ui) | 59 |

## `GFramework.Godot.Architectures` {#ns-gframework-godot-architectures}

### `AbstractArchitecture` {#type-gframework-godot-architectures-abstractarchitecture}

抽象架构类，为特定类型的架构提供基础实现框架。 此类负责管理架构的初始化、生命周期绑定以及扩展模块的安装与销毁。

> Creates an isolated architecture whose node attachment and detachment use the Godot thread.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AbstractArchitecture(IArchitectureConfiguration configuration)` | 抽象架构类，为特定类型的架构提供基础实现框架。 此类负责管理架构的初始化、生命周期绑定以及扩展模块的安装与销毁。 |
| Property | `ArchitectureRoot` | 获取架构根节点。如果尚未初始化或已被销毁，则抛出异常。 |
| Method | `AttachToGodotLifecycle()` | 将架构绑定到Godot生命周期中，确保在场景树销毁时能够正确清理资源。 通过创建一个锚节点来监听场景树的销毁事件。 |
| Method | `CleanupHostAsync()` | 仅在主线程分离已经附加的模块，并释放本实例拥有的锚点。 Returns: 宿主对象清理任务。 |
| Method | `ConfigureServices(IServiceCollection services)` | 只声明模块和组件，不访问场景树；正式 provider 由核心随后构建。 |
| Method | `InstallGodotModule<TModule>(IServiceCollection services, TModule module)` | 在配置期声明 Godot 模块，模块只在异步启动阶段访问节点并附加到场景树。 |
| Method | `InstallModules(IServiceCollection)` | 安装模块抽象方法，由子类实现具体的模块注册逻辑。 子类应在此方法中完成所有模型、系统及工具的注册工作。 |
| Method | `InvokeInheritedStartupAsync(CancellationToken cancellationToken)` | Runs the inherited startup hook on the Godot thread after all host attachments exist. Returns: Completion of the inherited host setup. |
| Method | `ObserveDestroyAsync()` | 观察架构异步销毁流程，确保退出树时触发的 fire-and-forget 清理失败可见。 |
| Method | `ObserveDestroyCoreAsync()` | 执行并观察异步销毁流程。 Returns: 表示观察任务本身完成的任务。 |
| Method | `OnStartedAsync(CancellationToken cancellationToken)` | 将所有节点操作显式派发回 Godot 主线程，并等待注册模块完成附加后才允许 Ready。 Returns: 宿主锚点与模块附加完成的值任务。 |
| Method | `OnStoppedAsync()` | 核心已等待组件和服务模块停止后，才分离本实例宿主节点。 异步场景退出和 UI 清理期间，模块根节点及锚点仍然存活；分离和并发销毁由核心唯一清理任务负责。 Returns: 宿主分离完成的值任务。 |
| Method | `StartHostAsync(CancellationToken)` | Inherited documentation. |
| Field | `_anchor` | 架构锚点节点引用 用于将架构绑定到Godot生命周期并作为扩展节点的父节点 |
| Field | `_architectureAnchorName` | 架构锚点节点的唯一标识名称 用于在Godot场景树中创建和查找架构锚点节点 |
| Field | `_extensions` | 存储所有已安装的Godot架构扩展组件列表 用于在架构销毁时正确清理所有扩展资源 |

### `AbstractGodotModule` {#type-gframework-godot-architectures-abstractgodotmodule}

抽象的Godot模块基类，用于定义Godot框架中的模块行为

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Node` | 获取模块关联的Godot节点 |
| Method | `ConfigureServices(IServiceCollection services)` | 安装模块到指定架构中 |
| Method | `OnAttach(Architecture architecture)` | 当模块被附加到架构时调用此方法 |
| Method | `OnDetach()` | 当模块从架构中分离时调用此方法 |

### `ArchitectureAnchor` {#type-gframework-godot-architectures-architectureanchor}

架构锚点节点类，用于在Godot场景树中作为架构组件的根节点 该类提供了退出时的回调绑定功能，可以在节点从场景树中移除时执行清理操作

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `_ExitTree()` | 当节点从场景树中移除时调用此方法 执行绑定的退出回调并清理引用 |
| Method | `Bind(Action onExit)` | 绑定节点退出时的回调动作 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `ArchitectureAnchor.MethodName` {#type-gframework-godot-architectures-architectureanchor-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |

### `ArchitectureAnchor.PropertyName` {#type-gframework-godot-architectures-architectureanchor-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

### `ArchitectureAnchor.SignalName` {#type-gframework-godot-architectures-architectureanchor-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotMainThreadDispatcher` {#type-gframework-godot-architectures-godotmainthreaddispatcher}

将短小的节点操作交给宿主主线程。取消只撤销尚未开始的操作；已经执行的操作必须完成， 以免调用方在节点操作仍运行时开始释放同一对象。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotMainThreadDispatcher(Func<bool> isMainThread, Action<Action> defer)` | 将短小的节点操作交给宿主主线程。取消只撤销尚未开始的操作；已经执行的操作必须完成， 以免调用方在节点操作仍运行时开始释放同一对象。 |
| Method | `InvokeAsync(Action action, CancellationToken cancellationToken)` | 执行动作并观察结果，传播队列错误和动作异常。 Returns: 动作执行结束或未开始时已取消的任务。 |

### `GodotMainThreadDispatcher.PendingOperation` {#type-gframework-godot-architectures-godotmainthreaddispatcher-pendingoperation}

用原子状态连接宿主队列和取消回调，避免取消完成与正在执行的动作竞态。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PendingOperation(Action action, ExecutionContext executionContext, CancellationToken cancellationToken)` | 用原子状态连接宿主队列和取消回调，避免取消完成与正在执行的动作竞态。 |
| Property | `Completion` | 获取调度操作的完成任务。 |
| Method | `Cancel()` | 仅队列尚未开始时发布取消完成；开始后的动作仍有同一完成屏障。 |
| Method | `Execute()` | 执行一次宿主动作，随后发布成功或原始异常。 |
| Method | `ExecuteAction()` | 在调用方执行上下文内进入节点动作，使 AsyncLocal 的清理权限和重入守卫一致。 |
| Method | `Fail(Exception exception)` | 把队列拒绝错误交给正在等待的调用方。 |

### `IGodotModule` {#type-gframework-godot-architectures-igodotmodule}

Godot模块接口，定义了Godot引擎中模块的基本行为和属性

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Node` | 获取模块关联的Godot节点 |
| Method | `OnAttach(Architecture architecture)` | 当模块被附加到架构时调用 |
| Method | `OnDetach()` | 当模块从架构分离时调用 |

## `GFramework.Godot.Audio` {#ns-gframework-godot-audio}

### `AudioAmbientFader` {#type-gframework-godot-audio-audioambientfader}

单声道环境音铺底平滑切轨控制器：切轨时先线性淡出当前音轨，静音后切换流再平滑淡入。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioAmbientFader(IAudioAmbientVoiceSink sink, float silentDb, float fadeOutRate, float fadeInRate)` | 单声道环境音铺底平滑切轨控制器：切轨时先线性淡出当前音轨，静音后切换流再平滑淡入。 |
| Property | `ActiveTrack` | 获取当前正在播放的环境音轨。 |
| Property | `CurrentLevel` | 获取当前归一化淡入淡出增益（`0..1`）。 |
| Property | `RequestedTrack` | 获取调用方最新请求的环境音轨。 |
| Method | `Reset()` | 立即停止环境音播放并清空状态。 |
| Method | `SetTrack(string trackId, float targetGainDb)` | 设置目标环境音轨与稳态分贝增益；传入 `null` 或空白将平滑淡出至静音。 |
| Method | `Update(float deltaSeconds)` | 按帧推进环境音淡出、切轨与淡入流程。 |

### `AudioBusEffectState` {#type-gframework-godot-audio-audiobuseffectstate}

纯托管音频总线滤波/闷音效果平滑插值状态机（适用于暂停、水下、受击耳鸣等低通滤波过渡）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioBusEffectState(float openCutoffHz, float muffledCutoffHz, float smoothingRate)` | 初始化总线低通滤波状态机。 |
| Property | `CurrentCutoffHz` | 获取当前生效截止频率（Hz）。 |
| Property | `MuffledCutoffHz` | 获取闷音目标截止频率（Hz）。 |
| Property | `OpenCutoffHz` | 获取常规未闷音截止频率（Hz）。 |
| Property | `ShouldEnableEffect` | 获取效果是否应处于启用状态（当前截止频率显著低于开放频率）。 |
| Property | `SmoothingRate` | 获取指数平滑逼近速率。 |
| Property | `TargetCutoffHz` | 获取当前目标截止频率（Hz）。 |
| Method | `SetMuffled(bool muffled)` | 切换标准闷音态（例如游戏暂停或进入菜单）。 |
| Method | `SetTargetCutoffHz(float cutoffHz)` | 设置自定义目标截止频率（Hz）。 |
| Method | `SnapToTarget()` | 立即跳转至目标截止频率而不经过过渡插值。 |
| Method | `Update(float deltaSeconds)` | 按帧增量平滑推进截止频率。 Returns: 频率发生有效变化时返回 `true`。 |

### `AudioCueAdmittedEventArgs` {#type-gframework-godot-audio-audiocueadmittedeventargs}

表示一次音效请求通过限流与声道分配后的准入事件参数（包含无头/冒烟抑制输出模式下的准入记录）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCueAdmittedEventArgs(string cueId, string voiceGroup, int channelIndex, float gainDb, float pitchScale, bool playbackSuppressed, float pan)` | 表示一次音效请求通过限流与声道分配后的准入事件参数（包含无头/冒烟抑制输出模式下的准入记录）。 |
| Property | `ChannelIndex` | 获取分配到的音效槽索引。 |
| Property | `CueId` | 获取准入的音效标识键。 |
| Property | `GainDb` | 获取应用的分贝增益（dB）。 |
| Property | `Pan` | 获取此次准入请求的归一化立体声声像偏移（`-1..+1`）。 |
| Property | `PitchScale` | 获取应用的音高倍率。 |
| Property | `PlaybackSuppressed` | 获取一个值，指示此次准入是否抑制了实际播放器输出。 |
| Property | `VoiceGroup` | 获取命中的声道组名称。 |

### `AudioCueCatalog` {#type-gframework-godot-audio-audiocuecatalog}

纯托管音效清单目录与确定性无连续重复变体选择器：负责解析 `audio_manifest.json`、 存储每条音效的默认播放策略，并为多变体音效提供可复现的洗牌索引选择。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCueCatalog(uint seed)` | 使用可选确定性随机种子初始化音效清单目录。 |
| Property | `Count` | 获取已注册音效定义数量。 |
| Property | `Definitions` | 获取当前已注册的全部音效定义枚举。 |
| Property | `SampleRate` | 获取清单声明的统一采样率（Hz）；未从清单加载时为 `0`。 |
| Method | `LoadFromJson(string json, uint seed)` | 从 JSON 文本解析并构建一个新的 `AudioCueCatalog` 实例。 Returns: 包含清单内所有音效定义的目录实例。 |
| Method | `MergeJson(string json)` | 将 JSON 清单内容合并注册到当前目录中；重复的 `cueId` 将覆盖旧定义。 Returns: 本次调用解析并合并的音效定义列表。 |
| Method | `Register(AudioCueDefinition definition)` | 以代码方式注册或更新一条音效定义。 |
| Method | `ResetSelectionState()` | 将变体选择历史与随机数发生器重置为初始状态。 |
| Method | `SelectNextVariantIndex(string cueId, int variantCount)` | 为指定音效选择一个确定性变体下标；当 `variantCount` 大于 1 时避免连续两次选中同一变体。 Returns: 选中的零基变体下标。 |
| Method | `TryGetDefinition(string cueId, ref AudioCueDefinition definition)` | 尝试按标识获取音效定义。 Returns: 存在该定义时返回 `true`。 |

### `AudioCueDefinition` {#type-gframework-godot-audio-audiocuedefinition}

描述清单中单条音效的变体资源路径、默认播放策略与可选程序化回退配方。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BusOverride` | 获取或设置可选默认音频总线覆写。 |
| Property | `Category` | 获取或设置可选语义分类标签（如 `explosion`、`impact`、`ui`）。 |
| Property | `CueId` | 获取或设置音效唯一标识键。 |
| Property | `FallbackRecipe` | 获取或设置当所有外部变体文件缺失时的可选程序化合成回退配方。 |
| Property | `GainDb` | 获取或设置默认分贝增益偏移（dB）。 |
| Property | `Loop` | 获取或设置是否为循环音轨。 |
| Property | `MaxConcurrentSameCue` | 获取或设置默认同音效并发播放上限（小于等于 0 表示不限制）。 |
| Property | `MinIntervalMsec` | 获取或设置默认最小限流间隔（毫秒）。 |
| Property | `PitchJitter` | 获取或设置默认音高对称抖动幅度。 |
| Property | `Priority` | 获取或设置默认抢占优先级。 |
| Property | `VariantPaths` | 获取或设置候选音频变体资源路径列表（如 `res://...`）。 |
| Property | `VoiceGroup` | 获取或设置默认目标声道组名称，默认 `AudioVoiceGroups.Combat`。 |
| Property | `VolumeJitterDb` | 获取或设置默认分贝增益对称抖动幅度（dB）。 |

### `AudioCuePlayRequest` {#type-gframework-godot-audio-audiocueplayrequest}

描述一次音效播放请求及其声道组归属、优先级、限流间隔、增益偏移与音高抖动参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCuePlayRequest(string CueId, string VoiceGroup, int Priority, ulong MinIntervalMsec, float GainDb, float PitchJitter, string BusOverride)` | 描述一次音效播放请求及其声道组归属、优先级、限流间隔、增益偏移与音高抖动参数。 |
| Property | `BusOverride` | 可选的单次播放音频总线覆写；为空时使用声道组默认总线。 |
| Property | `CueId` | 音效资源标识键。 |
| Property | `GainDb` | 附加分贝增益偏移（dB）。 |
| Property | `MaxConcurrentSameCue` | 可选的同声道组内相同 `AudioCuePlayRequest.CueId` 并发播放上限；小于等于 `0` 表示不限制。 |
| Property | `MinIntervalMsec` | 同一 `CueId` 两次播放之间的最小限流间隔（毫秒）。 |
| Property | `Pan` | 可选的归一化立体声声像偏移（`-1` 最左，`0` 居中，`+1` 最右）；默认 `0f`。 |
| Property | `PitchJitter` | 音高对称抖动幅度（例如 `0.07f` 表示 `[0.93, 1.07]`）。 |
| Property | `Priority` | 同组全忙时的抢占优先级；值越大越不易被抢占。 |
| Property | `VoiceGroup` | 目标声道组名称，默认 `AudioVoiceGroups.Interface`。 |
| Property | `VolumeJitterDb` | 可选的分贝增益对称随机抖动幅度（例如 `1.2f` 表示 `[-1.2, +1.2]` dB）；默认 `0f` 不抖动。 |

### `AudioDualVoiceCrossfader` {#type-gframework-godot-audio-audiodualvoicecrossfader}

双声道等功率（equal-power）背景音乐交叉淡入淡出状态机： 支持反向切换时平滑复用仍在播放的旧声道，以及双槽占满时挂起最新目标并在当前过渡结束后自动续切。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioDualVoiceCrossfader(IAudioMusicVoiceSink sink, float silentDb, float defaultCrossfadeSeconds, float defaultStopFadeSeconds)` | 初始化双声道交叉淡入淡出控制器。 |
| Property | `ActiveTargetTrack` | 获取当前正在过渡或已稳定的混音目标音轨。 |
| Property | `IsTransitioning` | 获取一个值，指示当前是否正在进行交叉淡入淡出或静默留白过渡。 |
| Property | `PendingGapTrack` | 获取当前三拍式过渡中挂起等待静默留白结束后切入的音轨键；无挂起音轨时为 `null`。 |
| Property | `RequestedTrack` | 获取调用方最新请求的目标音轨（即使双槽占满尚未开始过渡也会保留最新目标）。 |
| Method | `RequestTrack(string trackId, float targetGainDb, float? fadeSeconds)` | 请求切换到目标音轨或淡出至静音（`trackId` 为 `null` 或空白）。 |
| Method | `RequestTrack(string trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | 按指定过渡模式请求切换音轨；选择 `BgmTransitionMode.FadeOutGapFadeIn` 时将先淡出旧曲并留出静默间隙，再平滑淡入目标曲目。 |
| Method | `Reset()` | 立即停止全部背景音乐声道并清空过渡状态。 |
| Method | `Update(float deltaSeconds)` | 推进交叉淡入淡出与静默留白进度并向接收端输出等功率分贝音量，必要时停止淡出完成的声道并续切挂起目标。 |

### `AudioGainMath` {#type-gframework-godot-audio-audiogainmath}

提供不依赖引擎原生的纯托管线性振幅与分贝（dB）换算辅助方法。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `DbToGain(float volumeDb, float silentDb)` | 将分贝值转换为线性振幅，低于等于底噪阈值时归零。 Returns: 非负线性振幅。 |
| Method | `DbToLinear(float gainDb)` | 将任意有效分贝增益转换为线性振幅（不应用底噪归零）。 Returns: 对应的正线性振幅；非有限输入回退为 `1f`。 |
| Method | `GainToDb(float linearGain, float silentDb)` | 将线性振幅转换为分贝值，并在接近零振幅时钳制到 `silentDb`。 Returns: 不低于 `silentDb` 的分贝值。 |
| Method | `Lerp(float from, float to, float t)` | 计算两个浮点值之间的线性插值。 Returns: 插值结果。 |
| Method | `MoveToward(float current, float target, float maxDelta)` | 按最大步长将当前值平滑推进到目标值。 Returns: 推进后的值。 |

### `AudioMuteChangedEventArgs` {#type-gframework-godot-audio-audiomutechangedeventargs}

包含全局静音状态变更通知的事件参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioMuteChangedEventArgs(bool isMuted)` | 包含全局静音状态变更通知的事件参数。 |
| Property | `IsMuted` | 获取当前是否处于全局静音状态。 |

### `AudioPlaybackTelemetry` {#type-gframework-godot-audio-audioplaybacktelemetry}

纯托管音频播放遥测计数器：记录音效准入/拒绝、按声道组计数与并发声道峰值，用于性能监控与诊断包导出。

> 线程安全约定：本类型非线程安全，所有记录（`AudioPlaybackTelemetry.RecordAdmitted(string, int)` / `AudioPlaybackTelemetry.RecordRejected()`）、 快照捕获（`AudioPlaybackTelemetry.CaptureSnapshot()`）与重置（`AudioPlaybackTelemetry.Reset()`）操作须在 Godot 主线程或由调用方通过外部同步串行调用。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `PeakConcurrentVoices` | 获取观测到的峰值同时活跃声道数。 |
| Property | `TotalAdmitted` | 获取累计准入播放总次数。 |
| Property | `TotalRejected` | 获取累计被限流、并发上限或抢占失败拒绝的次数。 |
| Method | `CaptureSnapshot()` | 捕获当前遥测计数器的不可变快照。 Returns: 遥测快照。 |
| Method | `RecordAdmitted(string voiceGroup, int activeVoices)` | 记录一次准入播放与当前估算活跃声道数。 |
| Method | `RecordRejected()` | 记录一次播放请求被拒绝（限流、缺失、并发上限或空间剔除）。 |
| Method | `Reset()` | 重置所有遥测计数。 |

### `AudioPlaybackTelemetrySnapshot` {#type-gframework-godot-audio-audioplaybacktelemetrysnapshot}

音频播放遥测不可变快照：汇总累计准入次数、被限流/拒绝次数、峰值并发声道数与按组统计。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioPlaybackTelemetrySnapshot(long TotalAdmitted, long TotalRejected, int PeakConcurrentVoices, IReadOnlyDictionary<string, long> AdmittedByGroup)` | 音频播放遥测不可变快照：汇总累计准入次数、被限流/拒绝次数、峰值并发声道数与按组统计。 |
| Property | `AdmittedByGroup` | 按声道组名称汇总的累计准入次数。 |
| Property | `PeakConcurrentVoices` | 观测到的同时活跃声道峰值。 |
| Property | `TotalAdmitted` | 累计准入播放总次数。 |
| Property | `TotalRejected` | 累计因限流、并发上限或槽满被拒绝的次数。 |

### `AudioSpatialCalculator` {#type-gframework-godot-audio-audiospatialcalculator}

纯托管 2D 空间声像与距离衰减计算器：将声源与听者坐标映射为分贝偏移与立体声声像，不依赖引擎节点。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Compute(float sourceX, float sourceY, float listenerX, float listenerY, AudioSpatialOptions options)` | 根据声源坐标与听者坐标计算 2D 距离衰减与水平立体声声像。 Returns: 包含增益偏移、声像与剔除标记的计算结果。 |

### `AudioSpatialOptions` {#type-gframework-godot-audio-audiospatialoptions}

配置 2D 空间声像与距离衰减计算参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CullBeyondMaxDistance` | 获取或设置超过 `AudioSpatialOptions.MaxDistance` 后是否标记为不可听见以跳过播放。 |
| Property | `MaxAttenuationDb` | 获取或设置在 `AudioSpatialOptions.MaxDistance` 处的最大分贝衰减幅度（正值 dB），默认 `14f`。 |
| Property | `MaxDistance` | 获取或设置达到最大衰减的距离上限（世界单位），默认 `1600f`。 |
| Property | `PanHalfWidth` | 获取或设置对应满左/满右声像的水平半宽距离（世界单位），默认 `800f`。 |
| Property | `ReferenceDistance` | 获取或设置不产生距离衰减的参考半径（世界单位），默认 `240f`。 |

### `AudioSpatialResult` {#type-gframework-godot-audio-audiospatialresult}

表示一次 2D 空间音效定位计算的结果。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioSpatialResult(float GainDbOffset, float Pan, bool IsCulled)` | 表示一次 2D 空间音效定位计算的结果。 |
| Property | `GainDbOffset` | 因距离产生的非正分贝增益偏移（dB）。 |
| Property | `IsCulled` | 当距离超限且启用剔除时为 `true`。 |
| Property | `Pan` | 归一化立体声声像（`-1` 最左，`0` 居中，`+1` 最右）。 |

### `AudioStemBlendState` {#type-gframework-godot-audio-audiostemblendstate}

纯托管多轨同步分轨（Stem）权重平滑过渡状态机： 驱动各同步音频层在静默分贝与激活分贝之间按独立的淡入/淡出速率平滑插值，适用于战斗紧张度、阶段叠加等动态配乐控制。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioStemBlendState(int stemCount, float silentDb, float defaultActiveDb, float riseSeconds, float fallSeconds)` | 初始化同步分轨权重状态机。 |
| Property | `StemCount` | 获取托管的同步分轨总数。 |
| Method | `GetStemBlend(int stemIndex)` | 获取指定分轨当前的归一化混合权重（`[0, 1]`）。 Returns: 当前混合权重。 |
| Method | `GetStemVolumeDb(int stemIndex)` | 获取指定分轨当前对应的分贝音量（dB）。 Returns: 当前音量（dB）。 |
| Method | `SetStemActive(int stemIndex, bool active, bool immediate)` | 以开关语义设置指定分轨目标权重（0 或 1）。 |
| Method | `SetStemActiveDb(int stemIndex, float activeDb)` | 配置指定分轨满激活时的目标分贝增益。 |
| Method | `SetStemTarget(int stemIndex, float target, bool immediate)` | 设置指定分轨的连续目标权重（夹取至 `[0, 1]`）。 |
| Method | `Update(float deltaSeconds)` | 按增量时间推进所有分轨的混合权重平滑过渡。 Returns: 任一分轨权重发生变化时返回 `true`。 |

### `AudioVoiceGroupConfig` {#type-gframework-godot-audio-audiovoicegroupconfig}

描述单个独立音效声道组的名称、并发声道数与首选 Godot 音频总线名称。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioVoiceGroupConfig(string name, int voiceCount, string preferredBusName)` | 初始化单个独立音效声道组配置并校验参数合法性。 |
| Property | `Name` | 获取声道组唯一名称。 |
| Property | `PreferredBusName` | 获取首选 Godot 音频总线名称。 |
| Property | `VoiceCount` | 获取该声道组独占的并发播放槽数量。 |

### `AudioVoiceGroups` {#type-gframework-godot-audio-audiovoicegroups}

定义 `GodotAudioService` 默认提供的标准音效声道组名称常量。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Combat` | 高频战斗或环境交互音效组。 |
| Field | `Interface` | 用户界面悬停、点击与反馈音效组。 |
| Field | `Priority` | 高优先级提示、警报或结算事件音效组。 |

### `AudioVoicePool` {#type-gframework-godot-audio-audiovoicepool}

纯托管音效声道池调度器：按独立声道组隔离并发槽、执行按音效限流、空闲优先轮询、 满载优先级抢占与确定性音高微抖动。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioVoicePool(IEnumerable<AudioVoiceGroupConfig> groups, Func<ulong> getTicksMsec, Func<int, bool> isChannelPlaying, uint pitchRngSeed)` | 使用声道组配置、时钟源与播放状态查询委托初始化声道池调度器。 |
| Property | `TotalChannels` | 获取所有声道组合计分配的总槽位数量。 |
| Method | `GetChannelDefaultBus(int channelIndex)` | 获取指定槽位配置的默认 Godot 音频总线名称。 Returns: 首选总线名称。 |
| Method | `Reset()` | 重置限流记录、轮询游标、声道优先级、音效标识与随机序列状态。 |
| Method | `TryAcquireChannel(AudioCuePlayRequest request, ref int channelIndex, ref float pitchScale)` | 尝试为一次音效播放请求分配声道槽并计算音高倍率。 Returns: 成功准入并分配声道时返回 `true`；被限流、声道组未知、超出同音效并发上限或高优先级占满时返回 `false`。 |
| Method | `TryAcquireChannel(AudioCuePlayRequest request, ref int channelIndex, ref float pitchScale, ref float gainDbOffset)` | 尝试为一次音效播放请求分配声道槽，并计算音高倍率与确定性分贝增益抖动偏移。 Returns: 成功准入并分配声道时返回 `true`；被限流、声道组未知、超出同音效并发上限或高优先级占满时返回 `false`。 |
| Method | `TryGetGroupChannelRange(string voiceGroup, ref int startChannel, ref int channelCount)` | 获取指定声道组在总池中的起始槽位索引与槽位数量。 Returns: 找到对应声道组返回 `true`。 |

### `BgmTransitionMode` {#type-gframework-godot-audio-bgmtransitionmode}

背景音乐音轨切换过渡模式。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Crossfade` | 双声道等功率交叉淡入淡出（旧曲淡出的同时新曲淡入）。 |
| Field | `FadeOutGapFadeIn` | 三拍式过渡：先将旧曲淡出至静音，静默留白指定间隙后再淡入目标新曲。 |

### `GodotAudioBusEffectsController` {#type-gframework-godot-audio-godotaudiobuseffectscontroller}

Godot 音频总线低通滤波效果控制器：驱动指定总线上的 `AudioEffectLowPassFilter` 平滑过渡（自动定位或按需附加滤波器）， 在常规态自动旁路以零成本保持干声质量。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAudioBusEffectsController(string busName, float openCutoffHz, float muffledCutoffHz, float smoothingRate)` | 初始化指定音频总线的效果控制器。 |
| Property | `State` | 获取底层纯托管效果插值状态机。 |
| Method | `SetMuffled(bool muffled, bool immediate)` | 切换总线闷音目标状态。 |
| Method | `Update(float deltaSeconds)` | 每帧推进滤波截止频率平滑过渡并同步到 `AudioServer`。 |

### `GodotAudioService` {#type-gframework-godot-audio-godotaudioservice}

Godot 运行期全局音频服务节点：提供按组隔离的 SFX 声道池（含限流、优先级抢占、确定性音高抖动）、 清单驱动的多变体音效库、双声道等功率 BGM 交叉淡入淡出、可选环境音铺底、全局主总线静音与无头/冒烟抑制模式。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAudioService()` | 使用默认配置初始化 Godot 运行期音频服务节点。 |
| Constructor | `GodotAudioService(GodotAudioServiceOptions options)` | Godot 运行期全局音频服务节点：提供按组隔离的 SFX 声道池（含限流、优先级抢占、确定性音高抖动）、 清单驱动的多变体音效库、双声道等功率 BGM 交叉淡入淡出、可选环境音铺底、全局主总线静音与无头/冒烟抑制模式。 |
| Property | `AdmittedCueCount` | 获取累计通过限流与声道分配的音效播放次数。 |
| Property | `Catalog` | 获取当前音频服务关联的音效清单目录（用于查询定义或注册多变体策略）。 |
| Property | `IsMuted` | 获取当前主总线是否处于静音状态。 |
| Property | `IsPlaybackSuppressed` | 获取或设置是否抑制硬件播放输出（无头/冒烟模式下仍运行限流、准入事件与混音状态机）。 |
| Property | `RequestedAmbient` | 获取最新请求的环境音轨键。 |
| Property | `RequestedBgm` | 获取最新请求的背景音乐音轨键。 |
| Property | `Telemetry` | 获取音效播放遥测计数器（准入/拒绝次数、按组统计与峰值并发声道数）。 |
| Method | `_ExitTree()` | Inherited documentation. |
| Method | `_Process(double)` | Inherited documentation. |
| Method | `_Ready()` | Inherited documentation. |
| Method | `ConfigureOptions(GodotAudioServiceOptions options)` | 在节点进入场景树前替换音频服务配置。 |
| Method | `FadeOutVoiceGroup(string voiceGroup, float fadeSeconds)` | 平滑淡出并停止指定声道组中所有正在播放的音效通道（含匹配的 2D 空间音效声道，适用于切场或跳过过场时消除突兀截断）。 Returns: 受到淡出或停止影响的活跃通道数量。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `HasAmbient(string trackId)` | 检查环境音库是否已注册指定音轨键。 Returns: 已注册时返回 `true`。 |
| Method | `HasBgm(string trackId)` | 检查背景音乐库是否已注册指定音轨键。 Returns: 已注册时返回 `true`。 |
| Method | `HasSfx(string cueId)` | 检查音效库是否已注册指定音效键。 Returns: 已注册时返回 `true`。 |
| Method | `LoadAudioManifest(string json, Func<string, AudioStream> streamLoader)` | 从 `audio_manifest.json` 文本批量注册本次清单中的多变体音效与默认播放策略（不重复加载先前已合并的清单条目）。 Returns: 本次清单中成功注册至少一条音频流的音效条目数量。 |
| Method | `LoadAudioManifestFromPath(string manifestPath, Func<string, AudioStream> streamLoader)` | 从指定 Godot 资源路径（如 `res://audio/audio_manifest.json`）读取清单文本并批量注册音效定义。 Returns: 成功注册的音效条目数；文件缺失或读取失败返回 `0`。 |
| Method | `OnAudioProcess(double delta)` | 子类可扩展钩子：在基础 BGM 与环境音混音更新后执行自定义动态混音逻辑（例如战斗紧张度 EQ）。 |
| Method | `OnAudioReady()` | 子类可扩展钩子：在基础声道池创建完成后注册游戏专属音效库或配置总线效果。 |
| Method | `OnVoiceDispatched(AudioStreamPlayer player, AudioCuePlayRequest request)` | 子类可扩展钩子：在单条音效开始于池化播放器上播放后触发，可用于应用自定义立体声声像或空间总线路由。 |
| Method | `PlayCue(string cueId, AudioCueOptions options)` | 按音效清单目录中的默认策略播放音效，并合并可选单次覆写参数（不与旧版 `GodotAudioService.PlaySfx(string, string, ulong, float, float, int, string)` 产生单参重载冲突）。 Returns: 成功准入时返回 `true`。 |
| Method | `PlayCue(string cueId, float gainDbOffset, ulong? minIntervalOverride, string busOverride)` | 使用清单默认策略播放指定标识音效，并显式传入附加增益偏移与可选限流/总线覆写。 Returns: 成功准入时返回 `true`。 |
| Method | `PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialOptions spatialOptions, AudioCueOptions cueOptions)` | 基于 2D 声源与听者坐标计算距离衰减与声像，并合并可选 `AudioCueOptions` 后播放音效。 Returns: 未被空间剔除且成功准入时返回 `true`。 |
| Method | `PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialOptions spatialOptions, float gainDbOffset)` | 基于 2D 声源与听者坐标计算距离衰减与声像后，按清单策略播放音效。 默认池化播放器将应用距离分贝衰减，同时把夹取后的立体声声像通过 `GodotAudioService.CueAdmitted` 与 `GodotAudioService.OnVoiceDispatched(AudioStreamPlayer, AudioCuePlayRequest)` 透传给自定义空间混音子类。 Returns: 未被空间剔除且成功准入时返回 `true`。 |
| Method | `PlaySfx(AudioCuePlayRequest request)` | 通过完整请求对象在对应声道组中播放一条已注册音效（多变体音效自动无连续重复轮选）。 Returns: 通过限流与声道分配时返回 `true`；未注册、被限流或被高优先级占满时返回 `false`。 |
| Method | `PlaySfx(string cueId, string voiceGroup, ulong minIntervalMsec, float gainDb, float pitchJitter, int priority, string busOverride)` | 使用便捷参数在指定声道组中播放一条已注册音效。 Returns: 成功准入时返回 `true`。 |
| Method | `PlaySfx(string, AudioCueOptions)` | Inherited documentation. |
| Method | `RegisterAmbient(string trackId, AudioStream stream)` | 向环境音库注册一条音频流。 |
| Method | `RegisterBgm(string trackId, AudioStream stream)` | 向背景音乐库注册一条音频流。 |
| Method | `RegisterCueDefinition(AudioCueDefinition definition, Func<string, AudioStream> streamLoader, int fallbackSampleRate)` | 注册单条清单音效定义并尝试加载其变体资源；全部资源缺失时按需使用 `AudioCueDefinition.FallbackRecipe` 合成回退流。 Returns: 成功注册至少一条可用音频流时返回 `true`。 |
| Method | `RegisterSfx(string cueId, AudioStream stream)` | 向音效库注册一条已加载或程序化生成的音效流。 |
| Method | `RegisterSfxVariants(string cueId, IReadOnlyList<AudioStream> streams)` | 向音效库注册同一标识的多个音频变体，播放时自动按确定性无连续重复策略轮选。 |
| Method | `RegisterSfxWithFallback(string cueId, string path, Func<AudioStream> fallback)` | 优先注册可选外部音效，缺失时才创建回退流。 Returns: 是否成功使用外部资源。 |
| Method | `RegisterSfxWithFallback(string cueId, string path, Func<AudioStream> fallback, ref AudioStream selected)` | 返回实际登记的音频流；返回值指示是否使用外部资源。 Returns: 是否成功使用外部资源。 |
| Method | `ResolveBus(string preferredBus)` | 将首选总线名称解析为当前 Godot 音频布局中存在的总线，不存在时回退至主总线。 Returns: 解析后的可用总线名称。 |
| Method | `ResolveSpatial2DMaxDistance(AudioSpatialOptions spatialOptions, float fallbackMaxDistance, float actualDistance)` | 根据本次空间选项与池默认配置解析 `AudioStreamPlayer2D.MaxDistance`， 确保原生 2D 播放器听距与 `AudioSpatialOptions` 保持同步且不会在未开启剔除时过早截断远距声音。 Returns: 同步给 `AudioStreamPlayer2D.MaxDistance` 的正有限距离值。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SetAmbient(string trackId, float targetGainDb)` | 平滑切换背景环境音铺底；传入 `null` 或未注册音轨将淡出至静音。 |
| Method | `SetAmbientVolumeDb(float)` | Inherited documentation. |
| Method | `SetBgm(string trackId, float targetGainDb, float? fadeSeconds)` | 平滑交叉淡入淡出切换到目标背景音乐；传入 `null` 或未注册音轨将淡出至静音。 |
| Method | `SetBgm(string trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | 按指定过渡模式切换背景音乐（支持等功率交叉淡入或淡出-静默留白-淡入三拍式过渡）。 |
| Method | `SetMuted(bool muted)` | 设置全局主总线静音状态并在变化时触发 `GodotAudioService.MuteChanged`。 |
| Method | `SetVoiceVolumeDb(int, float)` | Inherited documentation. |
| Method | `Shutdown()` | 停止全部播放器并释放音频流引用，供宿主在优雅关闭前调用。 |
| Method | `StartAmbient(string, float)` | Inherited documentation. |
| Method | `StartVoice(int, string, float)` | Inherited documentation. |
| Method | `StopAmbient()` | Inherited documentation. |
| Method | `StopVoice(int)` | Inherited documentation. |
| Method | `ToggleMute()` | 切换全局主总线静音状态。 |
| Method | `TryLoadAmbient(string trackId, bool enableLoop, string[] candidatePaths)` | 按顺序尝试从候选资源路径加载一条环境底噪音轨并注册到环境音库（可选自动开启 OGG/WAV 循环）。 Returns: 成功加载并注册时返回 `true`。 |
| Method | `TryLoadBgm(string trackId, bool enableLoop, string[] candidatePaths)` | 按顺序尝试从候选资源路径加载一条背景音乐流并注册到音轨库（可选自动开启 OGG/WAV 循环）。 Returns: 成功加载并注册时返回 `true`。 |
| Event | `CueAdmitted` | 当某条音效请求通过限流与声道分配时触发（包括抑制播放模式）。 |
| Event | `MuteChanged` | 当全局静音状态变化时触发。 |

### `GodotAudioService.MethodName` {#type-gframework-godot-audio-godotaudioservice-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `CancelVoiceFadeForChannel` | Cached name for the 'CancelVoiceFadeForChannel' method. |
| Field | `CountActiveSfxVoices` | Cached name for the 'CountActiveSfxVoices' method. |
| Field | `DispatchSpatial2DVoice` | Cached name for the 'DispatchSpatial2DVoice' method. |
| Field | `EnableLoopIfSupported` | Cached name for the 'EnableLoopIfSupported' method. |
| Field | `FadeOutSpatial2DVoiceGroup` | Cached name for the 'FadeOutSpatial2DVoiceGroup' method. |
| Field | `FadeOutStandardVoiceGroup` | Cached name for the 'FadeOutStandardVoiceGroup' method. |
| Field | `FadeOutVoiceGroup` | Cached name for the 'FadeOutVoiceGroup' method. |
| Field | `GetOrCreateBusStringName` | Cached name for the 'GetOrCreateBusStringName' method. |
| Field | `HasAmbient` | Cached name for the 'HasAmbient' method. |
| Field | `HasBgm` | Cached name for the 'HasBgm' method. |
| Field | `HasSfx` | Cached name for the 'HasSfx' method. |
| Field | `InitializeAmbientChannel` | Cached name for the 'InitializeAmbientChannel' method. |
| Field | `InitializePools` | Cached name for the 'InitializePools' method. |
| Field | `InitializeSpatial2DPool` | Cached name for the 'InitializeSpatial2DPool' method. |
| Field | `OnAudioProcess` | Cached name for the 'OnAudioProcess' method. |
| Field | `OnAudioReady` | Cached name for the 'OnAudioReady' method. |
| Field | `PlaySfx` | Cached name for the 'PlaySfx' method. |
| Field | `RegisterAmbient` | Cached name for the 'RegisterAmbient' method. |
| Field | `RegisterBgm` | Cached name for the 'RegisterBgm' method. |
| Field | `RegisterSfx` | Cached name for the 'RegisterSfx' method. |
| Field | `ResolveBus` | Cached name for the 'ResolveBus' method. |
| Field | `ResolveBusName` | Cached name for the 'ResolveBusName' method. |
| Field | `SetAmbient` | Cached name for the 'SetAmbient' method. |
| Field | `SetMuted` | Cached name for the 'SetMuted' method. |
| Field | `Shutdown` | Cached name for the 'Shutdown' method. |
| Field | `ToggleMute` | Cached name for the 'ToggleMute' method. |
| Field | `TryLoadAmbient` | Cached name for the 'TryLoadAmbient' method. |
| Field | `TryLoadBgm` | Cached name for the 'TryLoadBgm' method. |
| Field | `UpdateVoiceFades` | Cached name for the 'UpdateVoiceFades' method. |

### `GodotAudioService.PropertyName` {#type-gframework-godot-audio-godotaudioservice-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ambientPlayer` | Cached name for the '_ambientPlayer' field. |
| Field | `_initialized` | Cached name for the '_initialized' field. |
| Field | `_musicPlayers` | Cached name for the '_musicPlayers' field. |
| Field | `_sfxPool` | Cached name for the '_sfxPool' field. |
| Field | `_spatial2DChannelGroups` | Cached name for the '_spatial2DChannelGroups' field. |
| Field | `_spatial2DPool` | Cached name for the '_spatial2DPool' field. |
| Field | `AdmittedCueCount` | Cached name for the 'AdmittedCueCount' property. |
| Field | `IsMuted` | Cached name for the 'IsMuted' property. |
| Field | `IsPlaybackSuppressed` | Cached name for the 'IsPlaybackSuppressed' property. |
| Field | `RequestedAmbient` | Cached name for the 'RequestedAmbient' property. |
| Field | `RequestedBgm` | Cached name for the 'RequestedBgm' property. |

### `GodotAudioService.SignalName` {#type-gframework-godot-audio-godotaudioservice-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotAudioServiceOptions` {#type-gframework-godot-audio-godotaudioserviceoptions}

配置 `GodotAudioService` 的声道组布局、音频总线名称、淡入淡出时长与音高随机种子。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AmbientBusName` | 获取或设置环境音铺底总线名称，默认 `"Ambient"`。 |
| Property | `AmbientFadeInRate` | 获取或设置环境音进入时的淡入速率（每秒线性增益增长量），默认 `1.4f`。 |
| Property | `AmbientFadeOutRate` | 获取或设置环境音切轨时的淡出速率（每秒线性增益衰减量），默认 `2.2f`。 |
| Property | `DefaultCrossfadeSeconds` | 获取或设置双声道 BGM 默认交叉淡入淡出时长（秒），默认 `0.85f`。 |
| Property | `DefaultStopFadeSeconds` | 获取或设置 BGM 淡出至静音的默认时长（秒），默认 `0.25f`。 |
| Property | `EnableAmbientChannel` | 获取或设置是否启用独立环境音铺底播放器，默认 `true`。 |
| Property | `EnableSpatial2DPool` | 获取或设置是否启用 2D 立体声声像池（基于 `AudioStreamPlayer2D`），开启后 `GodotAudioService.PlayCueAt(string, Vector2, Vector2, AudioSpatialOptions, float)` 将在世界坐标处渲染左右声像。 默认为 `false`。 |
| Property | `MasterBusName` | 获取或设置主总线名称，默认 `"Master"`。 |
| Property | `MusicBusName` | 获取或设置背景音乐总线名称，默认 `"Music"`。 |
| Property | `PitchRngSeed` | 获取或设置确定性音高抖动随机发生器的非零种子，默认 `0x13579BDFu`。 |
| Property | `SilentDb` | 获取或设置静音底噪分贝下限（dB），默认 `-72f`。 |
| Property | `Spatial2DBusName` | 获取或设置 2D 空间音效池默认路由总线（默认 `"SFX"`）。 |
| Property | `Spatial2DMaxDistance` | 获取或设置 2D 空间音效池播放器的最大听距（像素，默认 `2000f`）。 |
| Property | `Spatial2DPanningStrength` | 获取或设置 2D 空间音效池播放器的立体声声像强度（默认 `1f`）。 |
| Property | `Spatial2DPoolSize` | 获取或设置 2D 空间音效池容量（默认 `8`）。 |
| Property | `VoiceGroups` | 获取或设置音效声道组配置列表；默认包含 `AudioVoiceGroups.Combat`(8)、 `AudioVoiceGroups.Interface`(2) 与 `AudioVoiceGroups.Priority`(2)。 |

### `GodotSynchronizedMusicController` {#type-gframework-godot-audio-godotsynchronizedmusiccontroller}

驱动 Godot `AudioStreamSynchronized` 多分轨动态配乐的轻量控制器： 内部复用 `AudioStemBlendState` 管理各分轨目标权重与平滑升降，自动同步写入各同步流音量。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSynchronizedMusicController(AudioStreamSynchronized stream, float silentDb, float defaultActiveDb, float riseSeconds, float fallSeconds)` | 使用同步音频流与分轨渐变参数初始化动态分轨音乐控制器。 |
| Property | `State` | 获取托管的纯逻辑分轨权重状态机。 |
| Property | `Stream` | 获取底层同步音频流资源。 |
| Method | `ApplyAllVolumes()` | 立即将所有分轨当前状态机计算的分贝音量写入底层同步音频流。 |
| Method | `SetStemActive(int stemIndex, bool active, bool immediate)` | 设置指定分轨的激活开关状态。 |
| Method | `SetStemActiveDb(int stemIndex, float activeDb)` | 配置指定分轨满激活时的分贝增益并立即刷新当前音量。 |
| Method | `SetStemTarget(int stemIndex, float target, bool immediate)` | 设置指定分轨的连续目标混合权重（`[0, 1]`）。 |
| Method | `Update(float deltaSeconds)` | 每帧推进分轨权重过渡，并在有变化时同步更新 `AudioStreamSynchronized` 音量。 Returns: 本帧有分轨音量变更时返回 `true`。 |

### `GodotUiAudioBinder` {#type-gframework-godot-audio-godotuiaudiobinder}

递归为 Godot UI 节点树中的 `BaseButton` 幂等绑定悬停、焦点进入（`Control.FocusEntered`）与默认点击音效， 并支持保留自定义点击音效标记及处理禁用按钮点击反馈。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AttachButton(BaseButton button, Action<string, ulong> playCue, string clickCueId, GodotUiAudioOptions options)` | 使用自定义播放委托为单个按钮幂等绑定悬停与点击音效。 |
| Method | `AttachButton(BaseButton button, GodotAudioService audio, string clickCueId, GodotUiAudioOptions options)` | 为单个按钮幂等绑定悬停与可选点击音效（传入非默认 `clickCueId` 时自动标记自定义点击）。 |
| Method | `AttachTree(Node root, Action<string, ulong> playCue, GodotUiAudioOptions options)` | 使用自定义播放委托递归为节点树中的所有 `BaseButton` 幂等绑定悬停与默认点击音效。 |
| Method | `AttachTree(Node root, GodotAudioService audio, GodotUiAudioOptions options)` | 递归为节点树中的所有 `BaseButton` 幂等绑定悬停与默认点击音效。 |
| Method | `MarkCustomClick(BaseButton button, GodotUiAudioOptions options)` | 标记指定按钮使用独立自定义点击音效，避免递归绑树时叠加播放默认点击音效。 |
| Method | `TryHandleDisabledButtonClick(InputEvent inputEvent, Viewport viewport, Action<string, ulong> playCue, GodotUiAudioOptions options)` | 使用自定义播放委托检测鼠标左键点击禁用按钮并播放反馈音效。 Returns: 命中禁用按钮并触发反馈时返回 `true`。 |
| Method | `TryHandleDisabledButtonClick(InputEvent inputEvent, Viewport viewport, GodotAudioService audio, GodotUiAudioOptions options)` | 在根宿主 `_Input` 中检测鼠标左键点击处于禁用状态的悬停按钮并播放禁用反馈音效。 Returns: 命中禁用按钮并触发反馈时返回 `true`。 |
| Method | `TryResolveFocusCue(GodotUiAudioOptions options, bool isDisabled, ref string cueId, ref ulong minIntervalMsec)` | 根据按钮禁用状态与配置解析焦点进入（`Control.FocusEntered`）音效键及限流间隔。 Returns: 应当触发焦点音效时返回 `true`。 |
| Method | `TryResolveHoverCue(GodotUiAudioOptions options, bool isDisabled, ref string cueId, ref ulong minIntervalMsec)` | 根据按钮禁用状态与配置解析悬停音效键及限流间隔。 Returns: 应当触发悬停音效时返回 `true`。 |

### `GodotUiAudioOptions` {#type-gframework-godot-audio-godotuiaudiooptions}

配置 `GodotUiAudioBinder` 的默认 UI 音效键名、限流间隔、声道组与节点元数据标记键。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BoundMetaKey` | 获取或设置防止重复绑定信号的节点元数据键，默认 `"_gf_audio_bound"`。 |
| Property | `ClickCueId` | 获取或设置默认按钮点击音效键，默认 `"ui.click"`。 |
| Property | `ClickMinIntervalMsec` | 获取或设置点击音效的最小限流间隔（毫秒），默认 `45`。 |
| Property | `CustomClickMetaKey` | 获取或设置标识按钮拥有自定义点击音效的节点元数据键，默认 `"_gf_custom_audio_click"`。 |
| Property | `DisabledClickCueId` | 获取或设置禁用按钮被点击时的提示音效键，默认 `"ui.disabled"`。 |
| Property | `DisabledClickMinIntervalMsec` | 获取或设置禁用按钮点击音效的最小限流间隔（毫秒），默认 `120`。 |
| Property | `EnableFocusAudio` | 获取或设置是否启用控件获得焦点音效，默认 `true`。 |
| Property | `FocusCueId` | 获取或设置默认控件获得焦点（`Control.FocusEntered`）时的音效键，默认 `"ui.focus"`。 |
| Property | `FocusMinIntervalMsec` | 获取或设置焦点音效的最小限流间隔（毫秒），默认 `70`。 |
| Property | `HoverCueId` | 获取或设置默认按钮悬停音效键，默认 `"ui.hover"`。 |
| Property | `HoverMinIntervalMsec` | 获取或设置悬停音效的最小限流间隔（毫秒），默认 `70`。 |
| Property | `VoiceGroup` | 获取或设置 UI 音效使用的声道组名称，默认 `AudioVoiceGroups.Interface`。 |

### `IAudioAmbientVoiceSink` {#type-gframework-godot-audio-iaudioambientvoicesink}

抽象单声道环境音铺底淡入淡出控制器对底层播放器的最小操作接口。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `SetAmbientVolumeDb(float volumeDb)` | 更新环境音播放器的当前分贝音量。 |
| Method | `StartAmbient(string trackId, float initialVolumeDb)` | 启动指定环境音轨并应用初始分贝音量。 |
| Method | `StopAmbient()` | 停止并清空当前环境音播放器。 |

### `IAudioMusicVoiceSink` {#type-gframework-godot-audio-iaudiomusicvoicesink}

抽象双声道背景音乐交叉淡入淡出控制器对底层播放槽（0 / 1）的最小操作接口。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `SetVoiceVolumeDb(int slot, float volumeDb)` | 更新指定播放槽的当前分贝音量。 |
| Method | `StartVoice(int slot, string trackId, float initialVolumeDb)` | 在指定播放槽启动目标音轨并设置初始分贝音量。 |
| Method | `StopVoice(int slot)` | 停止并清空指定播放槽。 |

### `ModalPartial` {#type-gframework-godot-audio-modalpartial}

描述模态共振合成中的单个谐波分音。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ModalPartial(float FrequencyHz, float Gain, float DecaySeconds, float PitchDropHz)` | 描述模态共振合成中的单个谐波分音。 |
| Property | `DecaySeconds` | 指数衰减时间常数（秒）。 |
| Property | `FrequencyHz` | 基频（Hz）。 |
| Property | `Gain` | 分音线性权重。 |
| Property | `PitchDropHz` | 可选的起音瞬间频降偏移（Hz）。 |

### `ProceduralAudio` {#type-gframework-godot-audio-proceduralaudio}

按给定采样率构造单声道 PCM16，原生音频流须在 Godot 中创建。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ProceduralAudio(int sampleRate)` | 初始化采样率（Hz）。 |
| Property | `SampleRate` | 每秒采样数。 |
| Method | `CreateBurst(float duration, float startFreq, float endFreq, float gain, float noiseMix)` | 合成指数衰减的短音。 Returns: 在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| Method | `CreateSweep(float duration, float startFreq, float endFreq, float gain, float noiseMix, float squareMix)` | 合成线性扫频和噪声。 Returns: 在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| Method | `CreateToneSequence(float totalDuration, ValueTuple<float, float, float>[] notes, float squareMix)` | 按序合成音符，可混入方波。 Returns: 新建的小端单声道 PCM16 流，采样率由构造函数指定。调用方负责释放不再使用的流。 |
| Method | `EncodePcm(float[] samples)` | 限制峰值并编码为单声道音频。 Returns: 小端 PCM16 字节。 |
| Method | `EncodeWav(float[] samples)` | 编码为单声道音频。 Returns: 在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| Method | `NextNoise(ref uint state)` | 生成确定性的有符号噪声。 Returns: 范围为 [-1,1) 的噪声采样。 |
| Method | `PackWav(byte[] pcm)` | 封装小端 PCM16 数据。 Returns: 在 Godot 主线程以当前采样率封装的流。播放结束且不再使用后由调用方释放。 |
| Method | `SynthesizeChord(double duration, double[] freqs, double gain)` | 合成逐音延迟的和弦。 Returns: 在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| Method | `SynthesizeRecipe(ProceduralSfxRecipe recipe)` | 按分层配方在纯托管合成器中生成单声道 PCM16 音频流。 Returns: 在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| Method | `SynthesizeRustle(double duration, double gain, double cutoff)` | 合成带通噪声。 Returns: 在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| Method | `SynthesizeTone(double duration, double fStart, double fEnd, double gain, double noiseMix)` | 合成带包络的正弦音。 Returns: 在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| Method | `WriteSample(byte[] bytes, int index, double value)` | 将单个采样编码为小端 PCM16。 |

### `ProceduralFilterType` {#type-gframework-godot-audio-proceduralfiltertype}

二阶 Biquad 滤波器类型。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `BandPass` | 带通滤波。 |
| Field | `HighPass` | 高通滤波。 |
| Field | `LowPass` | 低通滤波。 |
| Field | `None` | 禁用滤波。 |

### `ProceduralPcmSynth` {#type-gframework-godot-audio-proceduralpcmsynth}

纯托管、确定性的分层程序化 PCM 音频合成器：支持 PolyBLEP 振荡器、FM、带滤波噪声、 模态共振体与 Karplus-Strong 拨弦叠加，不依赖 Godot 原生运行时，可直接用于单元测试或离线烘焙。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ProceduralPcmSynth(int sampleRate)` | 以指定采样率初始化纯托管合成器。 |
| Property | `SampleRate` | 获取合成器采样率（Hz）。 |
| Method | `RenderPcm16(ProceduralSfxRecipe recipe)` | 按给定配方确定性渲染并编码为小端单声道 PCM16 字节数组（保留配方 `ProceduralSfxRecipe.PeakCeiling` 内的完整动态范围）。 Returns: 小端 PCM16 字节序列。 |
| Method | `RenderSamples(ProceduralSfxRecipe recipe)` | 按给定配方确定性渲染归一化浮点单声道采样缓冲区。 Returns: 归一化单声道浮点采样数组。 |

### `ProceduralSfxLayer` {#type-gframework-godot-audio-proceduralsfxlayer}

描述程序化音效中的一个独立声学层（起音、主体、低频配重或尾音）。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AttackSeconds` | 获取或设置起音包络时长（秒），默认 `0.004f`。 |
| Property | `DecaySeconds` | 获取或设置指数衰减时长（秒），默认 `0.09f`。 |
| Property | `DelaySeconds` | 获取或设置层起始延迟（秒），默认 `0f`。 |
| Property | `DurationSeconds` | 获取或设置层持续时长（秒）；非正数时自动填充至配方剩余时长。 |
| Property | `EndFrequencyHz` | 获取或设置结束频率（Hz）；非正数时保持 `ProceduralSfxLayer.StartFrequencyHz`。 |
| Property | `FilterFrequencyHz` | 获取或设置滤波器截止或中心频率（Hz），默认 `2000f`。 |
| Property | `FilterQ` | 获取或设置滤波器品质因数 Q，默认 `0.707f`。 |
| Property | `FilterType` | 获取或设置可选二阶 Biquad 滤波器类型。 |
| Property | `Gain` | 获取或设置层线性增益权重，默认 `0.5f`。 |
| Property | `ModalPartials` | 获取或设置模态敲击分音列表（当 `ProceduralSfxLayer.Waveform` 为 `ProceduralWaveform.Modal` 时使用）。 |
| Property | `ModulationIndex` | 获取或设置 FM 调制深度指数，默认 `2.5f`。 |
| Property | `ModulatorFrequencyHz` | 获取或设置 FM 调制器频率（Hz）；非正数时取载波频率的 1.5 倍。 |
| Property | `PluckDamping` | 获取或设置拨弦阻尼系数（`0.85..0.999`），默认 `0.985f`。 |
| Property | `ReleaseSeconds` | 获取或设置释音包络时长（秒），默认 `0.02f`。 |
| Property | `StartFrequencyHz` | 获取或设置起始频率（Hz），默认 `440f`。 |
| Property | `SustainLevel` | 获取或设置持续电平比例（`0..1`），默认 `0f`（纯冲击衰减）。 |
| Property | `Waveform` | 获取或设置该层的波形或发声模式。 |

### `ProceduralSfxRecipe` {#type-gframework-godot-audio-proceduralsfxrecipe}

描述一条完整的可复现分层程序化音效配方，供 `ProceduralPcmSynth` 在纯托管环境中确定性渲染。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DurationSeconds` | 获取或设置总时长（秒），必须为有限正数。 |
| Property | `GlobalHighPassHz` | 获取或设置全局高通滤波截止频率（Hz，默认 `35f` 用于去除次声直流偏移）。 |
| Property | `Layers` | 获取或设置组成该音效的声学层集合。 |
| Property | `PeakCeiling` | 获取或设置目标输出峰值上限（线性 `(0, 0.98]`），默认 `0.85f`。 |
| Property | `Seed` | 获取或设置确定性伪随机种子，默认 `0x517CC1B7u`。 |
| Property | `TargetRms` | 获取或设置可选的目标归一化 RMS（线性；非正数时不按 RMS 拉伸仅限幅）。 |

### `ProceduralWaveform` {#type-gframework-godot-audio-proceduralwaveform}

程序化分层合成器支持的振荡或物理发声类型。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Fm` | 双算子频率调制（FM）合成。 |
| Field | `Modal` | 模态敲击共振体（多谐波指数衰减，适合金属、石材与木质打击）。 |
| Field | `Noise` | 确定性白噪声。 |
| Field | `Pluck` | Karplus-Strong 拨弦波导合成。 |
| Field | `Saw` | 带 PolyBLEP 抗混叠的锯齿波。 |
| Field | `Sine` | 正弦波。 |
| Field | `Square` | 带 PolyBLEP 抗混叠的方波。 |
| Field | `Triangle` | 三角波。 |

## `GFramework.Godot.Camera` {#ns-gframework-godot-camera}

### `GodotTopDownCamera2D` {#type-gframework-godot-camera-godottopdowncamera2d}

通用 2D 俯视策略相机控制器：支持滚轮缩放、中键/右键拖拽（区分短按与拖拽阈值）、方向键平移、 窗口焦点感知的边缘滚动、自适应世界边界夹取、屏幕震动偏移与电影式平滑运镜。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CurrentMinZoom` | 获取当前世界边界对应的自适应最小缩放倍率。 |
| Property | `EdgePanEnabled` | 获取或设置是否启用屏幕边缘滚动。 |
| Property | `EdgePanSuppressed` | 获取或设置是否临时抑制边缘滚动（例如鼠标悬停在 HUD 面板上时）。 |
| Property | `Options` | 获取或设置相机行为参数选项。 |
| Property | `WorldBounds` | 获取当前世界边界矩形。 |
| Method | `_EnterTree()` | Inherited documentation. |
| Method | `_ExitTree()` | Inherited documentation. |
| Method | `_Input(InputEvent)` | Inherited documentation. |
| Method | `_Process(double)` | Inherited documentation. |
| Method | `_Ready()` | Inherited documentation. |
| Method | `_UnhandledInput(InputEvent)` | Inherited documentation. |
| Method | `ApplyShake(Vector2 offset, float rotationRadians)` | 应用外部屏幕震动像素偏移与可选旋转弧度（可直接消费 `CameraShakeSample`）。 |
| Method | `ApplyShakeOffset(Vector2 offset)` | 应用外部屏幕震动偏移量（仅更新 `Camera2D.Offset`，不修改旋转角）。 |
| Method | `CancelSmoothPan()` | 立即取消正在进行的平滑运镜或缩放补间。 |
| Method | `CenterAtWorld(Vector2 worldPos)` | 将相机瞬间移动至目标世界坐标并夹取到边界内。 |
| Method | `ClampPosition(Vector2 position, Rect2 worldBounds, float paddingPx)` | 将世界坐标夹取到含留白的世界边界内（纯托管静态方法，便于单元测试）。 Returns: 夹取后的世界坐标。 |
| Method | `ComputeCursorAnchoredZoomPosition(Vector2 cameraPosition, Vector2 viewportSize, Vector2 cursorScreenPosition, float oldZoom, float newZoom)` | 计算以屏幕光标为锚点从 `oldZoom` 缩放到 `newZoom` 后的新相机中心世界坐标， 使光标指向的世界点在缩放前后保持同一屏幕位置（纯托管静态方法，便于单元测试）。 Returns: 保持光标世界锚点不变的新相机世界坐标。 |
| Method | `ComputeEdgePanVector(Vector2 mousePosition, Vector2 viewportSize, float marginPx)` | 根据鼠标位置与视口尺寸计算归一化边缘滚动方向向量（纯托管静态方法，便于单元测试）。 Returns: 各分量在 `[-1, 1]` 范围内的边缘推力向量。 |
| Method | `ComputeMinZoomForExtent(float maxWorldExtentPx, GodotTopDownCameraOptions options)` | 按世界像素跨度计算自适应最小缩放下限（纯托管静态方法，便于单元测试）。 Returns: 位于 `[AbsoluteMinZoom, DefaultMinZoom]` 之间的缩放下限。 |
| Method | `FrameMap(Rect2 worldBounds, Vector2 focusWorld, float? initialZoom)` | 按新世界边界初始化相机位置与默认缩放。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GetVisibleWorldRect()` | 获取当前相机在世界坐标系中的可见矩形。 Returns: 世界坐标系可见矩形。 |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SetCameraImmediate(Vector2 worldPos, float zoom)` | 立即设置相机世界坐标与缩放倍率。 |
| Method | `SetInputBlocked(bool blocked)` | 设置是否阻塞所有相机输入（阻塞时立即清除拖拽状态）。 |
| Method | `SetSpeedScales(float panSpeedScale, float zoomSpeedScale)` | 设置平移与缩放速度倍率（夹取至 `[0.5, 2.0]`）。 |
| Method | `SmoothMoveAndZoom(Vector2 worldPos, float targetZoom, float durationSeconds)` | 平滑同步平移并缩放至目标世界坐标与缩放倍率。 |
| Method | `SmoothPanToWorld(Vector2 worldPos, float durationSeconds)` | 平滑缓动平移至目标世界坐标（玩家手动平移或拖拽会自动中止）。 |
| Method | `UpdateWorldBounds(Rect2 worldBounds)` | 动态更新世界边界与自适应最小缩放，不重置当前视角位置与缩放比例。 |
| Field | `CachedPaths.Position` | 相机位置属性路径。 |
| Field | `CachedPaths.Zoom` | 相机缩放属性路径。 |

### `GodotTopDownCamera2D.MethodName` {#type-gframework-godot-camera-godottopdowncamera2d-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `_Input` | Cached name for the '_Input' method. |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `_UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `AdjustZoom` | Cached name for the 'AdjustZoom' method. |
| Field | `ApplyShake` | Cached name for the 'ApplyShake' method. |
| Field | `ApplyShakeOffset` | Cached name for the 'ApplyShakeOffset' method. |
| Field | `BindWindow` | Cached name for the 'BindWindow' method. |
| Field | `CancelSmoothPan` | Cached name for the 'CancelSmoothPan' method. |
| Field | `CenterAtWorld` | Cached name for the 'CenterAtWorld' method. |
| Field | `ClampPosition` | Cached name for the 'ClampPosition' method. |
| Field | `ClampToBounds` | Cached name for the 'ClampToBounds' method. |
| Field | `ComputeCursorAnchoredZoomPosition` | Cached name for the 'ComputeCursorAnchoredZoomPosition' method. |
| Field | `ComputeEdgePanVector` | Cached name for the 'ComputeEdgePanVector' method. |
| Field | `GetCachedActionName` | Cached name for the 'GetCachedActionName' method. |
| Field | `GetVisibleWorldRect` | Cached name for the 'GetVisibleWorldRect' method. |
| Field | `HandleMouseButton` | Cached name for the 'HandleMouseButton' method. |
| Field | `HandleMouseMotion` | Cached name for the 'HandleMouseMotion' method. |
| Field | `IsPanInputPressed` | Cached name for the 'IsPanInputPressed' method. |
| Field | `OnWindowMouseEntered` | Cached name for the 'OnWindowMouseEntered' method. |
| Field | `OnWindowMouseExited` | Cached name for the 'OnWindowMouseExited' method. |
| Field | `ReadArrowPanDirection` | Cached name for the 'ReadArrowPanDirection' method. |
| Field | `SetCameraImmediate` | Cached name for the 'SetCameraImmediate' method. |
| Field | `SetInputBlocked` | Cached name for the 'SetInputBlocked' method. |
| Field | `SetSpeedScales` | Cached name for the 'SetSpeedScales' method. |
| Field | `ShouldIgnoreWheelInput` | Cached name for the 'ShouldIgnoreWheelInput' method. |
| Field | `SmoothMoveAndZoom` | Cached name for the 'SmoothMoveAndZoom' method. |
| Field | `SmoothPanToWorld` | Cached name for the 'SmoothPanToWorld' method. |
| Field | `UnbindWindow` | Cached name for the 'UnbindWindow' method. |
| Field | `UpdateEdgePan` | Cached name for the 'UpdateEdgePan' method. |
| Field | `UpdateWorldBounds` | Cached name for the 'UpdateWorldBounds' method. |

### `GodotTopDownCamera2D.PropertyName` {#type-gframework-godot-camera-godottopdowncamera2d-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_boundWindow` | Cached name for the '_boundWindow' field. |
| Field | `_edgePanEnabled` | Cached name for the '_edgePanEnabled' field. |
| Field | `_edgePanHoldTime` | Cached name for the '_edgePanHoldTime' field. |
| Field | `_edgePanSuppressed` | Cached name for the '_edgePanSuppressed' field. |
| Field | `_hasMouseMovedInViewport` | Cached name for the '_hasMouseMovedInViewport' field. |
| Field | `_inputBlocked` | Cached name for the '_inputBlocked' field. |
| Field | `_lastMouseScreen` | Cached name for the '_lastMouseScreen' field. |
| Field | `_middleDragging` | Cached name for the '_middleDragging' field. |
| Field | `_minZoom` | Cached name for the '_minZoom' field. |
| Field | `_mouseInWindow` | Cached name for the '_mouseInWindow' field. |
| Field | `_panSpeedScale` | Cached name for the '_panSpeedScale' field. |
| Field | `_panTween` | Cached name for the '_panTween' field. |
| Field | `_rightDownScreen` | Cached name for the '_rightDownScreen' field. |
| Field | `_rightDragging` | Cached name for the '_rightDragging' field. |
| Field | `_rightPending` | Cached name for the '_rightPending' field. |
| Field | `_worldBounds` | Cached name for the '_worldBounds' field. |
| Field | `_zoomSpeedScale` | Cached name for the '_zoomSpeedScale' field. |
| Field | `CurrentMinZoom` | Cached name for the 'CurrentMinZoom' property. |
| Field | `EdgePanEnabled` | Cached name for the 'EdgePanEnabled' property. |
| Field | `EdgePanSuppressed` | Cached name for the 'EdgePanSuppressed' property. |
| Field | `WorldBounds` | Cached name for the 'WorldBounds' property. |

### `GodotTopDownCamera2D.SignalName` {#type-gframework-godot-camera-godottopdowncamera2d-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotTopDownCameraOptions` {#type-gframework-godot-camera-godottopdowncameraoptions}

配置 `GodotTopDownCamera2D` 的缩放上下限、平移速率、边缘滚动与边界留白参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AbsoluteMinZoom` | 获取或设置超大世界尺寸时的绝对最小缩放下限（默认 `0.25f`）。 |
| Property | `BoundsPaddingPx` | 获取或设置世界边界外允许相机中心继续越界留白的像素宽度（默认 `140f`）。 |
| Property | `DefaultFrameZoom` | 获取或设置调用 `GodotTopDownCamera2D.FrameMap(Rect2, Vector2, float?)` 时的默认初始缩放倍率（默认 `1.55f`）。 |
| Property | `DefaultMinZoom` | 获取或设置基准地图尺寸下的默认最小缩放倍率（默认 `0.50f`）。 |
| Property | `EdgePanMarginPx` | 获取或设置触发边缘滚动的视口边距厚度（像素，默认 `22f`）。 |
| Property | `EdgePanRampSeconds` | 获取或设置边缘滚动从起步加速到全速的坡道时长（秒，默认 `0.10f`）。 |
| Property | `EdgePanSpeed` | 获取或设置屏幕边缘滚动基准速度（像素/秒，默认 `680f`）。 |
| Property | `IgnoreWheelOverGui` | 获取或设置当鼠标悬停在任意可交互 GUI 控件上时是否忽略滚轮缩放（默认 `true`）。 |
| Property | `KeyboardPanSpeed` | 获取或设置方向键平移基准速度（像素/秒，默认 `620f`）。 |
| Property | `MaxZoom` | 获取或设置最大放大倍率（默认 `2.0f`）。 |
| Property | `PanDownAction` | 获取或设置可选的可重绑向下平移输入动作名；为空时回退至方向键下。 |
| Property | `PanLeftAction` | 获取或设置可选的可重绑向左平移输入动作名；为空时回退至方向键左。 |
| Property | `PanRightAction` | 获取或设置可选的可重绑向右平移输入动作名；为空时回退至方向键右。 |
| Property | `PanUpAction` | 获取或设置可选的可重绑向上平移输入动作名；为空时回退至方向键上。 |
| Property | `RightDragThresholdPx` | 获取或设置右键按下后判定为拖拽（而非短按取消）的屏幕像素位移阈值（默认 `6f`）。 |
| Property | `ZoomScaleReferenceExtentPx` | 获取或设置自适应最小缩放的参考世界跨度（像素，默认 `2048f`）。 |
| Property | `ZoomStep` | 获取或设置单次滚轮步进缩放系数（默认 `0.12f`）。 |
| Property | `ZoomTowardCursor` | 获取或设置滚轮缩放时是否以鼠标光标所在世界坐标为锚点进行缩放（默认 `false` 以保持既有中心缩放行为）。 |

## `GFramework.Godot.Content` {#ns-gframework-godot-content}

### `GodotContentFileResolver` {#type-gframework-godot-content-godotcontentfileresolver}

Resolves loose content files inside one physical package directory. The host supplies the root; package data may supply only relative paths. Symbolic links are rejected so a package cannot redirect reads outside its installation after textual validation.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotContentFileResolver(string rootDirectory)` | Creates a resolver for an existing physical package directory. |
| Method | `Resolve(string relativePath)` | Resolves a package-relative path without allowing absolute paths, traversal or links. Returns: The validated physical file path. |

### `GodotContentPackDescriptor` {#type-gframework-godot-content-godotcontentpackdescriptor}

Identifies an optional native resource pack selected by the host's content plan.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotContentPackDescriptor(string packId, string packageDirectory, string relativePackPath)` | Creates a native pack descriptor; its label is not evidence of trust. |
| Property | `FilePath` | Gets the validated physical PCK path. |
| Property | `PackId` | Gets the package identity used by the host trust policy. |
| Property | `ResourceRoot` | Gets the namespace required for resources exported by this package. |

### `GodotContentPackMounter` {#type-gframework-godot-content-godotcontentpackmounter}

Mounts host-trusted PCKs once during startup, before any of their resources are loaded. Create and use this service on the Godot thread. It validates the complete selection before mounting, disables file replacement and fails closed after a native mount failure. Godot has no matching unmount API: a failed mount session requires process restart.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotContentPackMounter(Func<GodotContentPackDescriptor, string, bool> trustPolicy)` | Creates a startup mounter; a missing trust policy rejects every native pack. |
| Constructor | `GodotContentPackMounter(Func<GodotContentPackDescriptor, string, bool>, Func<string, bool>)` | Creates a mounter with a native boundary seam for managed tests. |
| Property | `RequiresRestart` | Gets whether mounting failed after entering the irreversible native operation. |
| Method | `GetResourcePath(string packId, string relativePath)` | Returns a path inside an already trusted and mounted package's namespace. Returns: A Godot virtual resource path. |
| Method | `MountAll(IReadOnlyList<GodotContentPackDescriptor> packs)` | Verifies every selected PCK before mounting any, then mounts in effective content order. |

### `GodotLooseContentAssets` {#type-gframework-godot-content-godotloosecontentassets}

Loads data-mod media through native image/audio decoders rather than ResourceLoader. This entry point never accepts scenes, resources, scripts or assemblies. Call it on the Godot thread and release returned resources after their final native consumer.

> Creates an asset reader restricted to one package directory.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLooseContentAssets(string rootDirectory)` | Loads data-mod media through native image/audio decoders rather than ResourceLoader. This entry point never accepts scenes, resources, scripts or assemblies. Call it on the Godot thread and release returned resources after their final native consumer. |
| Method | `LoadAudio(string relativePath)` | Decodes an OGG or WAV stream without loading a native resource file. Returns: A caller-owned audio stream. |
| Method | `LoadTexture(string relativePath)` | Decodes a PNG as a texture without invoking script-bearing resource loaders. Returns: A caller-owned texture. |

## `GFramework.Godot.Coroutine` {#ns-gframework-godot-coroutine}

### `CoroutineNodeExtensions` {#type-gframework-godot-coroutine-coroutinenodeextensions}

提供协程相关的扩展方法，用于在Godot环境中管理协程的生命周期。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CancelWith(IEnumerator<IYieldInstruction> coroutine, Node node)` | 让协程在指定节点被销毁时自动取消。 Returns: 包装后的协程枚举器。 |
| Method | `CancelWith(IEnumerator<IYieldInstruction> coroutine, Node node1, Node node2)` | 让协程在任一节点被销毁时自动取消。 Returns: 包装后的协程枚举器。 |
| Method | `CancelWith(IEnumerator<IYieldInstruction> coroutine, Node[] nodes)` | 让协程在任一绑定节点退出场景树时取消，包括当前等待尚未结束的情况。 Returns: 包装后的协程枚举器。 |
| Method | `CreateCoroutineScope(Node owner, CoroutineFailurePolicy policy)` | Creates an independent scope that cannot outlive its node. Returns: The new node-owned scope. |
| Method | `RunCoroutine(IEnumerator<IYieldInstruction> coroutine, Segment segment, string tag)` | 启动协程的扩展方法。 Returns: 返回协程的句柄，可用于后续操作（如停止协程）。 |
| Method | `RunCoroutine(Node owner, Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string tag, CancellationToken cancellationToken)` | Runs a structured flow in the node's default Supervisor scope. Returns: The flow handle. |
| Method | `RunCoroutine(Node owner, IEnumerator<IYieldInstruction> coroutine, Segment segment, string tag, CancellationToken cancellationToken)` | 以指定节点作为生命周期所有者运行协程。 Returns: 返回协程句柄。 |

### `DeferredCoroutineLogger` {#type-gframework-godot-coroutine-deferredcoroutinelogger}

Defers logging-provider materialization until a coroutine actually uses its logging surface.

> Creating or prewarming Timing must leave GodotLog configuration available until logging begins.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DeferredCoroutineLogger(Func<ILogger> factory)` | Retains a factory without resolving global provider state during host initialization. |
| Method | `BeginScope<T>(TMethod)` | Inherited documentation. |
| Method | `IsEnabled(LogLevel)` | Inherited documentation. |
| Method | `Log<T>(LogLevel, EventId, TMethod, Exception, Func<TMethod, Exception, string>)` | Inherited documentation. |

### `GodotCoroutineAsyncExtensions` {#type-gframework-godot-coroutine-godotcoroutineasyncextensions}

为 Godot `Node` 提供基于离树令牌与池化 `ValueTask<T>` 的零/低分配信号及生命周期异步扩展。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetTreeExitCancellationToken(Node node)` | 获取与当前节点场景树生命周期绑定的取消令牌；节点离开场景树时自动取消并在 `Node.TreeExited` 时释放。 Returns: 若节点仍在树内且未排队删除则返回其缓存令牌，否则返回已取消令牌。 |
| Method | `WaitForSignalAsync(Node node, StringName signal, CancellationToken cancellationToken)` | 使用 `ConnectFlags.OneShot` 与池化 `IValueTaskSource<T>` 异步等待节点上的指定信号，在取消令牌触发或节点退出场景树时自动断开连接。 Returns: 信号触发时的参数数组；节点无效或等待被取消时抛出 `OperationCanceledException`。 |

### `GodotTimeSource` {#type-gframework-godot-coroutine-godottimesource}

Godot 时间源实现，用于为协程调度器提供缩放时间或真实时间数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTimeSource(Func<double> timeProvider, bool useAbsoluteTime)` | Godot 时间源实现，用于为协程调度器提供缩放时间或真实时间数据。 |
| Property | `CurrentTime` | 获取当前累计时间。 |
| Property | `DeltaTime` | 获取上一帧的时间增量。 |
| Method | `CreateRealtime()` | 创建基于 Godot 单调时钟的真实时间源。 Returns: 返回一个不受场景暂停与时间缩放影响的时间源实例。 |
| Method | `Reset()` | 重置时间源到初始状态。 |
| Method | `Update()` | 更新时间源，计算新的时间增量与累计时间。 |

### `NodeBoundCoroutine` {#type-gframework-godot-coroutine-nodeboundcoroutine}

An owned iterator whose intrinsic node lifetime is consumed by every Core coroutine start boundary.

> Native subscriptions are attached and released on the Godot thread. External cancellation only touches the managed cancellation source. The scheduler consumes its intrinsic token for direct, scoped, factory and child starts, so long waits and scene pause do not hide node exit.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NodeBoundCoroutine(IEnumerator<IYieldInstruction> inner, IReadOnlyCollection<Node> nodes)` | Transfers iterator ownership and subscribes each valid node exactly once. |
| Property | `CancellationToken` | Gets the intrinsic lifetime independently from whichever facade, scope or context starts this iterator. |
| Property | `Current` | Gets the underlying instruction without hiding scheduler-recognized instruction types. |
| Property | `Current` | Inherited documentation. |
| Method | `Dispose()` | Detaches native callbacks and disposes the actual user iterator even if cleanup throws. |
| Method | `MoveNext()` | Stops before the next user step when a bound node has exited. Returns: Whether the inner iterator produced another instruction. |
| Method | `Reset()` | Rejects reset because cancellation subscriptions and iterators have single ownership. |
| Method | `TryDispose(Action dispose, ref List<Exception> failures)` | Attempts independent cleanup and retains every failure for the scheduler's terminal result. |

### `PooledSignalValueTaskSource` {#type-gframework-godot-coroutine-pooledsignalvaluetasksource}

将 Godot `GodotObject.Connect(StringName, Callable, uint)` 一次性信号回调桥接为可池化 `IValueTaskSource<T>`， 在信号触发、取消令牌触发或宿主离树时安全断开连接并回收实例。

> 信号回调与主动断开连接仅在创建该等待请求的 Godot 主线程执行；若取消令牌在后台线程触发， 则仅标记完成并将 `PooledSignalValueTaskSource._canRecycle` 置为 `false`，避免跨线程调用原生 API 或误回收仍挂载的一次性回调。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Token` | 获取与当前代际关联的 `ValueTask<T>` 令牌。 |
| Method | `BeginManagedWaitForTests(CancellationToken cancellationToken, CancellationToken treeExitToken)` | 仅用于无原生引擎环境的单元测试，初始化受管状态与取消令牌监听。 |
| Method | `CompleteSignal(Variant[] args)` | 完成一次信号触发；仅第一个到达的终态会交付给 `PooledSignalValueTaskSource._core`。 |
| Method | `Connect(GodotObject target, StringName signal, int arity, CancellationToken cancellationToken, CancellationToken treeExitToken)` | 将等待源连接到目标对象的指定信号，并绑定取消与离树清理回调。 Returns: 连接成功时返回 `Error.Ok`，否则返回底层错误码。 |
| Method | `GetResult(short)` | Inherited documentation. |
| Method | `GetStatus(short)` | Inherited documentation. |
| Method | `OnCompleted(Action<object>, object, short, ValueTaskSourceOnCompletedFlags)` | Inherited documentation. |
| Method | `Rent()` | 从有界池中借出或创建新的信号等待源。 Returns: 可初始化的等待源实例。 |

### `Segment` {#type-gframework-godot-coroutine-segment}

定义协程执行的不同时间段枚举

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `DeferredProcess` | Godot 的延迟调用阶段；表示 idle dispatch，不保证渲染已经结束。 |
| Field | `PhysicsProcess` | 物理处理阶段，在物理更新循环中执行，通常用于需要与物理引擎同步的操作 |
| Field | `Process` | 普通处理阶段，在每一帧的常规处理过程中执行（默认用于游戏级协程） |
| Field | `ProcessIgnorePause` | 在暂停状态下仍然执行的处理阶段，适合暂停菜单等需要继续更新的UI级协程 |

### `Timing` {#type-gframework-godot-coroutine-timing}

Drives one engine-neutral scheduler from Godot's process, physics and deferred callbacks.

> Control APIs belong to the Godot main thread. A node's Supervisor scope owns its entire task tree; stage changes preserve ownership and pause policy. Deferred denotes idle dispatch, not render completion.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DeferredCoroutines` | Gets tasks currently assigned to deferred dispatch. |
| Property | `Instance` | Gets a default host initialized before deferred mounting, so its first caller can start work immediately. |
| Property | `PhysicsCoroutines` | Gets tasks currently assigned to physics, regardless of pause policy. |
| Property | `ProcessCoroutines` | Gets normal Update task count, including paused and waiting tasks. |
| Property | `ProcessIgnorePauseCoroutines` | Gets Update task count for tasks that ignore scene pause. |
| Property | `Scheduler` | Gets managed state only while the host accepts work. |
| Method | `_EnterTree()` | Initializes each native entry, including re-entry after an earlier tree exit. |
| Method | `_ExitTree()` | Cancels scopes and removes the scheduler identity on native tree exit. |
| Method | `_PhysicsProcess(double delta)` | Applies the same pause policy to physics as to other stages. |
| Method | `_Process(double delta)` | Advances Update while paused as well, allowing cancellation cleanup to run. |
| Method | `_Ready()` | Idempotently initializes manually mounted hosts. |
| Method | `AdvancePhysicsFrameForTests(bool paused)` | Advances a controlled physics tick with the same pause rule as production. |
| Method | `AdvanceProcessFrameForTests(bool paused)` | Advances controlled Update then Deferred ticks, including paused cancellation draining. |
| Method | `AdvanceProcessWithDeferredIdleSamplingForTests(GodotTimeSource realtimeSource, bool paused)` | 模拟生产 `Timing._Process(double)` 的空闲分派逻辑：无 Deferred 工作时仅采样 Deferred 实时时钟而不推进 Deferred 阶段。 |
| Method | `AdvanceStage(CoroutineExecutionStage stage, double delta, GodotTimeSource realtime, bool paused)` | Samples clocks continuously, including paused ticks, preventing resume-time catch-up. |
| Method | `AdvanceStageForTests(CoroutineExecutionStage stage, Func<double> provider, bool paused)` | Runs one synthetic stage using identical scaled and unscaled increments. |
| Method | `CallDelayed(double delay, Action action, Node cancelWith, Segment segment)` | Schedules a delayed action whose task tree cannot outlive its node. Returns: The owned task handle or default. |
| Method | `CallDelayed(double delay, Action action, Segment segment)` | Schedules an independent delayed action. Returns: The task handle or default. |
| Method | `CancelOwnedScopes(ulong ownerId)` | Cancels a snapshot because task cleanup can dispose another scope in the same owner. Returns: The count of accepted cancellations. |
| Method | `CountCoroutines(CoroutineExecutionStage stage, bool? ignorePause)` | Counts active tasks in O(1) without allocating diagnostic snapshots. Returns: The matching active task count. |
| Method | `CreateScope(Node owner, CoroutineFailurePolicy policy)` | Creates an independent node-owned scope with an explicit, immutable failure policy. Returns: A scope whose disposal or owner exit cancels all of its tasks and descendants. |
| Method | `CreateScopeOnInstance(Node owner, CoroutineFailurePolicy policy)` | Creates an explicitly configured scope owned by a node on this host. Returns: The newly created independent scope. |
| Method | `DefaultDeltaProvider()` | Provides a deterministic synthetic 60 Hz host increment. Returns: One sixtieth of a second. |
| Method | `DelayAsync(double seconds, Segment segment, bool realtime, CancellationToken ct)` | 异步等待默认宿主指定阶段的缩放或真实时间延迟。 Returns: 在目标单调时钟到达后完成的 `ValueTask`。 |
| Method | `DelayedCallCoroutine(double delay, Action action)` | Executes one action when its delay completes. Returns: The iterator transferred to the scheduler. |
| Method | `DelayOnInstanceAsync(double seconds, Segment segment, bool realtime, CancellationToken ct)` | 在当前宿主实例上异步等待指定阶段的缩放或真实时间延迟。 Returns: 在目标单调时钟到达后完成的 `ValueTask`。 |
| Method | `DetachOwnerCallbacks(OwnedCoroutineScope registration)` | Detaches only when the weak native owner still exists. |
| Method | `DisposeForTests()` | Cleans only managed state so pure tests never call native Godot APIs. |
| Method | `DisposeOwnedScopes()` | Detaches all native registrations before host shutdown completes. |
| Method | `DisposeScheduler()` | Invalidates routing before callbacks can attempt replacement work on an exiting host. |
| Method | `EnumerateActiveInstances()` | Copies hosts before callbacks can mutate the registry. Returns: The hosts whose managed schedulers remain active. |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GetGroupTimeScale(string group)` | 获取默认宿主上指定协程分组当前的时间缩放倍率。 Returns: 分组时间缩放倍率；未配置时返回 `1.0`。 |
| Method | `GetGroupTimeScaleOnInstance(string group)` | 在当前宿主实例上获取指定协程分组当前的时间缩放倍率。 Returns: 分组时间缩放倍率；未配置时返回 `1.0`。 |
| Method | `GetInstance(long schedulerId)` | Looks up a scheduler identity, which is never reused when a node re-enters the tree. Returns: The host or null after teardown. |
| Method | `GetOrCreateOwnedScope(Node owner)` | Subscribes before synchronous prewarming, so an iterator cannot escape ownership by exiting its node. Returns: The registered owner scopes. |
| Method | `GetOwnedCoroutineCount(Node owner)` | Counts every active owned task, including descendants and explicitly configured scopes. Returns: The active owned task count across current hosts. |
| Method | `GetSchedulerForTests(Segment segment)` | Exposes the unified scheduler for observable results and snapshots. Returns: The single Core scheduler. |
| Method | `GetStage(Segment segment)` | Maps convenience segments to one scheduler's stages. Returns: The corresponding Core stage. |
| Method | `GetTreeExitCancellationToken(Node owner)` | 获取与节点场景树退出绑定的缓存取消令牌；节点不在树内或已排队删除时返回已取消令牌。 Returns: 节点离树时自动取消的令牌。 |
| Method | `GetTreeExitCancellationTokenOnInstance(Node owner)` | 在当前宿主实例上获取或创建节点绑定的离树取消令牌。 Returns: 节点离树时自动取消的令牌。 |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `HandleOwnerExited(ulong ownerId)` | Releases native event subscriptions after all pre-exit callbacks have run. |
| Method | `HandleOwnerExiting(ulong ownerId)` | Closes every scope while the node is still valid, preventing replacement work from cleanup callbacks. |
| Method | `InitializeForTests(Func<double> processDeltaProvider, Func<double> physicsDeltaProvider, Func<double> deferredDeltaProvider, ILogger logger)` | Initializes only managed state, without constructing Godot's native Node base. |
| Method | `InitializeScheduler()` | Initializes managed state before task prewarming or native mounting. |
| Method | `InitializeScheduler(ITimeSource timeSource, ILogger logger)` | Registers a scheduler only after all instance state exists. |
| Method | `IsNodeAlive(Node node)` | Determines whether a native node can still own new tasks. Returns: True only for a live attached node not queued for deletion. |
| Method | `KillAllCoroutines()` | Cancels every current host's tasks without creating a singleton as a side effect. Returns: The number of active tasks before cancellation. |
| Method | `KillCoroutine(CoroutineHandle handle)` | Cancels a task tree without mounting another host. Returns: Whether an active task was found. |
| Method | `KillCoroutines(Node owner)` | Cancels all scopes owned by a node across active hosts without detaching lifetime ownership. Returns: The number of active owned tasks cancelled. |
| Method | `KillCoroutines(string tag)` | Cancels tagged tasks on all registered hosts. Returns: The number of accepted matching root requests. |
| Method | `MountDefaultHost(Node root, Timing timing)` | Mounts only while the captured native root remains usable. |
| Method | `PauseCoroutine(CoroutineHandle handle)` | Pauses a task and its owned descendants without mounting another host. Returns: Whether an active task accepted the request. |
| Method | `Prewarm()` | Initializes the default host before its first business operation. |
| Method | `ProcessDeferred()` | Advances one coalesced idle callback; rendering need not have completed. |
| Method | `ResetGroupTimeScale(string group)` | 将默认宿主上指定协程分组的时间缩放倍率重置为 `1.0`。 |
| Method | `ResetGroupTimeScaleOnInstance(string group)` | 在当前宿主实例上将指定协程分组的时间缩放倍率重置为 `1.0`。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `ResumeCoroutine(CoroutineHandle handle)` | Resumes a task while preserving independent child pauses. Returns: Whether a paused task accepted the request. |
| Method | `RunCoroutine(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string tag, CancellationToken cancellationToken)` | Runs a structured flow factory on the default host. Returns: The flow handle. |
| Method | `RunCoroutine(IEnumerator<IYieldInstruction> coroutine, Segment segment, string tag, CancellationToken cancellationToken)` | Runs an independent iterator on the default host. Returns: The task handle, or default for rejected input. |
| Method | `RunCoroutineOnInstance(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string tag, CancellationToken cancellationToken)` | Runs a structured flow factory on this host. Returns: The task handle. |
| Method | `RunCoroutineOnInstance(IEnumerator<IYieldInstruction> coroutine, Segment segment, string tag, CancellationToken cancellationToken)` | Runs an independent iterator on this host, consuming any node-bound cancellation. Returns: The task handle or default. |
| Method | `RunGameCoroutine(IEnumerator<IYieldInstruction> coroutine, string tag)` | Runs an independent game task that freezes during scene pause. Returns: The task handle. |
| Method | `RunOwnedCoroutine(Node owner, Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string tag, CancellationToken cancellationToken)` | Runs a structured flow within a node's Supervisor scope. Returns: The flow handle. |
| Method | `RunOwnedCoroutine(Node owner, IEnumerator<IYieldInstruction> coroutine, Segment segment, string tag, CancellationToken cancellationToken)` | Runs an iterator owned by a node's Supervisor scope, including descendants. Returns: The task handle. |
| Method | `RunOwnedCoroutineOnInstance(Node owner, Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string tag, CancellationToken cancellationToken)` | Runs a structured flow in the owner's default Supervisor scope. Returns: The flow handle, or default for an unavailable owner. |
| Method | `RunOwnedCoroutineOnInstance(Node owner, IEnumerator<IYieldInstruction> coroutine, Segment segment, string tag, CancellationToken cancellationToken)` | Runs an iterator in the owner's default Supervisor scope. Returns: The task handle, or default for an unavailable owner. |
| Method | `RunUiCoroutine(IEnumerator<IYieldInstruction> coroutine, string tag)` | Runs an independent UI task that continues during scene pause. Returns: The task handle. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SetGroupTimeScale(string group, double timeScale)` | 在默认宿主上设置指定协程分组的时间缩放倍率。 |
| Method | `SetGroupTimeScaleOnInstance(string group, double timeScale)` | 在当前宿主实例上设置指定协程分组的时间缩放倍率。 |
| Method | `TryCleanup(Action cleanup, ref List<Exception> failures)` | Continues independent shutdown operations after a cleanup failure. |
| Method | `TryGetCoroutineResult(CoroutineHandle handle, ref CoroutineResult result)` | Reads a retained result without requiring knowledge of the task's current or original stage. Returns: Whether the host retains the terminal result. |
| Method | `TryGetCoroutineSnapshot(CoroutineHandle handle, ref CoroutineSnapshot snapshot)` | Queries a running task after any number of stage changes. Returns: Whether the task remains active. |
| Method | `WaitForResultAsync(CoroutineHandle handle)` | Observes a task's eventual result; acquire it before host exit to retain its outcome after teardown. Returns: The immutable result, or Unknown if the host or retained history is unavailable. |
| Method | `WaitFramesAsync(int frames, Segment segment, CancellationToken ct)` | 异步等待默认宿主指定阶段经过给定帧数。 Returns: 在指定帧数推进完成后完成的 `ValueTask`。 |
| Method | `WaitFramesOnInstanceAsync(int frames, Segment segment, CancellationToken ct)` | 在当前宿主实例上异步等待指定阶段经过给定帧数。 Returns: 在指定帧数推进完成后完成的 `ValueTask`。 |
| Method | `WaitNextFrameAsync(Segment segment, CancellationToken ct)` | 异步等待默认宿主指定阶段的下一帧，稳态复用池化等待源而不分配协程枚举器。 Returns: 在目标阶段下一帧完成的 `ValueTask`。 |
| Method | `WaitNextFrameOnInstanceAsync(Segment segment, CancellationToken ct)` | 在当前宿主实例上异步等待指定阶段的下一帧。 Returns: 在目标阶段下一帧完成的 `ValueTask`。 |

### `Timing.MethodName` {#type-gframework-godot-coroutine-timing-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `_PhysicsProcess` | Cached name for the '_PhysicsProcess' method. |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `AdvancePhysicsFrameForTests` | Cached name for the 'AdvancePhysicsFrameForTests' method. |
| Field | `AdvanceProcessFrameForTests` | Cached name for the 'AdvanceProcessFrameForTests' method. |
| Field | `CancelOwnedScopes` | Cached name for the 'CancelOwnedScopes' method. |
| Field | `DefaultDeltaProvider` | Cached name for the 'DefaultDeltaProvider' method. |
| Field | `DisposeForTests` | Cached name for the 'DisposeForTests' method. |
| Field | `DisposeOwnedScopes` | Cached name for the 'DisposeOwnedScopes' method. |
| Field | `DisposeScheduler` | Cached name for the 'DisposeScheduler' method. |
| Field | `EnumerateActiveInstances` | Cached name for the 'EnumerateActiveInstances' method. |
| Field | `GetGroupTimeScale` | Cached name for the 'GetGroupTimeScale' method. |
| Field | `GetGroupTimeScaleOnInstance` | Cached name for the 'GetGroupTimeScaleOnInstance' method. |
| Field | `GetInstance` | Cached name for the 'GetInstance' method. |
| Field | `GetOwnedCoroutineCount` | Cached name for the 'GetOwnedCoroutineCount' method. |
| Field | `GetStage` | Cached name for the 'GetStage' method. |
| Field | `HandleOwnerExited` | Cached name for the 'HandleOwnerExited' method. |
| Field | `HandleOwnerExiting` | Cached name for the 'HandleOwnerExiting' method. |
| Field | `InitializeScheduler` | Cached name for the 'InitializeScheduler' method. |
| Field | `IsNodeAlive` | Cached name for the 'IsNodeAlive' method. |
| Field | `KillAllCoroutines` | Cached name for the 'KillAllCoroutines' method. |
| Field | `KillCoroutines` | Cached name for the 'KillCoroutines' method. |
| Field | `MountDefaultHost` | Cached name for the 'MountDefaultHost' method. |
| Field | `Prewarm` | Cached name for the 'Prewarm' method. |
| Field | `ProcessDeferred` | Cached name for the 'ProcessDeferred' method. |
| Field | `ResetGroupTimeScale` | Cached name for the 'ResetGroupTimeScale' method. |
| Field | `ResetGroupTimeScaleOnInstance` | Cached name for the 'ResetGroupTimeScaleOnInstance' method. |
| Field | `SetGroupTimeScale` | Cached name for the 'SetGroupTimeScale' method. |
| Field | `SetGroupTimeScaleOnInstance` | Cached name for the 'SetGroupTimeScaleOnInstance' method. |

### `Timing.OwnedCoroutineScope` {#type-gframework-godot-coroutine-timing-ownedcoroutinescope}

Tracks native exit callbacks and all independently selectable scopes belonging to one node.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `OwnedCoroutineScope(Node owner, ulong ownerId, CoroutineScope defaultScope, Action<ulong> onExiting, Action<ulong> onExited)` | Creates an owner registration before any user iterator is prewarmed. |
| Property | `DefaultScope` | Gets the default scope used by ordinary node task entrypoints. |
| Property | `ExitCancellationSource` | Lazily allocated cancellation source cancelled on TreeExiting and disposed on TreeExited. |
| Property | `IsExiting` | Prevents synchronous cleanup callbacks from starting replacement work on an exiting node. |
| Property | `OnExited` | Gets the post-exit callback that releases this registration. |
| Property | `OnExiting` | Gets the pre-exit cancellation callback. |
| Property | `Owner` | Gets the weak native owner, avoiding an ownership cycle with a persistent Timing host. |
| Property | `Scopes` | Gets every explicitly selected scope that must be closed on tree exit. |

### `Timing.PropertyName` {#type-gframework-godot-coroutine-timing-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_deferredPending` | Cached name for the '_deferredPending' field. |
| Field | `_isStopping` | Cached name for the '_isStopping' field. |
| Field | `_processDelta` | Cached name for the '_processDelta' field. |
| Field | `DeferredCoroutines` | Cached name for the 'DeferredCoroutines' property. |
| Field | `PhysicsCoroutines` | Cached name for the 'PhysicsCoroutines' property. |
| Field | `ProcessCoroutines` | Cached name for the 'ProcessCoroutines' property. |
| Field | `ProcessIgnorePauseCoroutines` | Cached name for the 'ProcessIgnorePauseCoroutines' property. |

### `Timing.SignalName` {#type-gframework-godot-coroutine-timing-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

## `GFramework.Godot.Data` {#ns-gframework-godot-data}

### `GodotAssetCache` {#type-gframework-godot-data-godotassetcache}

支持负缓存（缺失资源记忆）与派生变体缓存的 Godot 懒加载资产缓存器； 可在渲染热路径安全重复查询可选资产，并在宿主退出时通过 `GodotAssetCache.Clear()` 或 `GodotAssetCache.Dispose()` 统一释放引用。

> 线程安全与并发约定：内部缓存字典的读写受互斥锁保护，但底层 `IGodotResourceLoaderBackend` 加载与 `GodotAssetCache.TryGetOrAddVariant<T1, T2>(TMethod, Func<TMethod, TMethod2>, ref TMethod2)` 的工厂委托在锁外执行，以便派生工厂安全重入 `GodotAssetCache.TryGet<T>(string, ref TMethod)` 而不发生死锁。因此，同一键发生并发缓存未命中时，加载器或工厂可能被重复调用，且最先回写锁内的实例将胜出（工厂应保持幂等且无外部副作用）。
> 生命周期与清理边界：每次调用 `GodotAssetCache.Clear()` 或 `GodotAssetCache.Dispose()` 都会撤销未完成的加载票据， 使清理之前发起的在途加载/工厂结果不会在 `GodotAssetCache.Clear()` 返回后重新回填缓存；使用默认 Godot `ResourceLoader` 后端时仍应在 Godot 主线程执行查询，并在宿主停止消费方后再执行最终清理。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAssetCache(IGodotResourceLoaderBackend backend, bool cacheMissing)` | 支持负缓存（缺失资源记忆）与派生变体缓存的 Godot 懒加载资产缓存器； 可在渲染热路径安全重复查询可选资产，并在宿主退出时通过 `GodotAssetCache.Clear()` 或 `GodotAssetCache.Dispose()` 统一释放引用。 |
| Property | `CachedResourceCount` | 获取当前资源缓存表中的条目数量（含负缓存条目）。 |
| Property | `CachedVariantCount` | 获取当前派生变体缓存表中的条目数量（含负缓存条目）。 |
| Property | `LoadTicket.Readers` | 仍持有当前代次票据的在途调用数，仅在缓存锁内读写。 |
| Method | `Clear()` | 清空全部资源与派生变体引用（不直接 Dispose 共享的 Godot ResourceLoader 实例，由引擎引用计数安全回收）。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `GetOrAddMetadata<TKey, TValue>(TKey key, Func<TKey, TValue> factory)` | 获取值类型元数据，按键和值类型隔离，默认值也是有效命中。 Returns: 缓存值或新创建的值。 |
| Method | `Invalidate(string resourcePath)` | 失效指定资源路径对应的全部已缓存资源条目（不限于单一资源类型）。 Returns: 移除了至少一条缓存记录时返回 `true`。 |
| Method | `InvalidateMetadata<TKey, TValue>(TKey key)` | 使指定的值类型元数据及未完成的创建操作失效。 Returns: 是否移除了既有条目。 |
| Method | `InvalidateVariant<TKey, TValue>(TKey key)` | 失效指定变体键与值类型对应的缓存条目。 Returns: 成功移除条目时返回 `true`。 |
| Method | `TryCreateShaderMaterial(string resourcePath)` | 根据缓存的着色器资源创建一个新的 `ShaderMaterial` 实例。 Returns: 着色器存在时返回新的材质实例；否则返回 `null`。 |
| Method | `TryGet<TResource>(string resourcePath, ref TResource resource)` | 尝试懒加载并缓存指定路径与类型的资源。 Returns: 成功获取到资源时返回 `true`。 |
| Method | `TryGetAudioStream(string resourcePath, ref AudioStream stream)` | 尝试懒加载并缓存音频流资源。 Returns: 加载成功时返回 `true`。 |
| Method | `TryGetFont(string resourcePath, ref Font font)` | 尝试懒加载并缓存字体资源。 Returns: 加载成功时返回 `true`。 |
| Method | `TryGetOrAddVariant<TKey, TValue>(TKey key, Func<TKey, TValue> factory, ref TValue value)` | 尝试获取或按需创建派生资产变体（例如染色贴图、解析后的图集元数据或解压后的只读图像）。 工厂委托在缓存锁外执行，可安全回调同一缓存实例上的 `GodotAssetCache.TryGet<T>(string, ref TMethod)`。 Returns: 存在有效变体时返回 `true`。 |
| Method | `TryGetShader(string resourcePath, ref Shader shader)` | 尝试懒加载并缓存着色器资源。 Returns: 加载成功时返回 `true`。 |
| Method | `TryGetTexture(string resourcePath, ref Texture2D texture)` | 尝试懒加载并缓存 2D 贴图资源。 Returns: 加载成功时返回 `true`。 |

### `GodotResourceLoaderBackend` {#type-gframework-godot-data-godotresourceloaderbackend}

基于 Godot 原生 `ResourceLoader` 的默认资源加载后端实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Instance` | 获取无状态的默认单例实例。 |
| Method | `Exists(string)` | Inherited documentation. |
| Method | `Load(string, Type)` | Inherited documentation. |

### `GodotResourceRepository<TKey, TResource>` {#type-gframework-godot-data-godotresourcerepository-2}

Godot资源仓储实现类，用于管理Godot资源的存储和加载。 实现了IResourceRepository接口，提供基于键的资源存取功能。

> 创建资源仓储实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotResourceRepository(ILogger<GodotResourceRepository<TKey, TResource>> logger)` | Godot资源仓储实现类，用于管理Godot资源的存储和加载。 实现了IResourceRepository接口，提供基于键的资源存取功能。 |
| Method | `Add(TKey key, TResource value)` | 向仓储中添加资源 |
| Method | `Clear()` | 清空仓储中的所有资源 |
| Method | `Contains(TKey key)` | 检查是否包含指定键的资源 Returns: 如果包含该键返回true，否则返回false |
| Method | `Get(TKey key)` | 根据键获取资源 Returns: 对应的资源对象 |
| Method | `GetAll()` | 获取所有资源的只读集合 Returns: 包含所有资源的只读集合 |
| Method | `LoadFromPath(IEnumerable<string> paths)` | 从指定路径集合加载资源（非递归） |
| Method | `LoadFromPath(string[] paths)` | 从指定路径数组加载资源（非递归） |
| Method | `LoadFromPathInternal(IEnumerable<string> paths, bool recursive)` | 内部方法，根据路径集合和递归标志加载资源 |
| Method | `LoadFromPathRecursive(IEnumerable<string> paths)` | 递归从指定路径集合加载资源 |
| Method | `LoadFromPathRecursive(string[] paths)` | 递归从指定路径数组加载资源 |
| Method | `LoadSinglePath(string path, bool recursive)` | 从单个路径加载资源 遍历目录中的所有.tres和.res文件（含导出后的 .remap 文件）并加载为资源 |
| Method | `ProcessEntry(string basePath, string entry, bool isDir, bool recursive, HashSet<string> loadedPaths)` | 处理目录中的单个条目 如果是目录且启用递归则继续深入处理，如果是资源文件则加载到存储中 |
| Method | `Remove(TKey key)` | 从仓储中移除指定键的资源 |
| Method | `TryGet(TKey key, ref TResource value)` | 尝试根据键获取资源 Returns: 如果找到资源返回true，否则返回false |
| Method | `TryNormalizeResourceEntryName(string entry, ref string normalizedEntry)` | 尝试将目录条目名规范化为可加载的资源文件名，自动剥离 Godot 导出产物附加的 `.remap` 后缀。 Returns: 条目为受支持的 `.tres` 或 `.res` 资源（含 `.remap` 导出形式）时返回 `true`。 |
| Field | `_logger` | 标准日志记录器，通过构造注入获取；未注入时退化为空记录器。 |
| Field | `_storage` | 内部存储字典，用于保存键值对形式的资源 |

### `GodotThreadedLoadProgress` {#type-gframework-godot-data-godotthreadedloadprogress}

表示一次后台线程资源加载轮询的进度快照。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotThreadedLoadProgress(string ResourcePath, float Progress, GodotThreadedLoadStatus Status)` | 表示一次后台线程资源加载轮询的进度快照。 |
| Property | `Progress` | 归一化进度值（范围 `[0, 1]`）。 |
| Property | `ResourcePath` | 正在加载的 Godot 资源路径。 |
| Property | `Status` | 当前后台加载状态。 |

### `GodotThreadedLoadStatus` {#type-gframework-godot-data-godotthreadedloadstatus}

表示后台线程资源加载请求的当前状态，与 Godot 原生 `ThreadLoadStatus` 一一对应。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Failed` | 资源加载失败。 |
| Field | `InProgress` | 资源仍在后台线程加载中。 |
| Field | `InvalidResource` | 资源路径无效或尚未发起加载请求。 |
| Field | `Loaded` | 资源已完成加载，可读取实例。 |

### `GodotThreadedResourceLoader` {#type-gframework-godot-data-godotthreadedresourceloader}

封装 Godot `ResourceLoader.LoadThreaded*` 的异步资源加载器，支持进度报告、取消控制与叠加场景（Additive Scene）加载。

> 轮询等待始终保留调用方同步上下文（不使用 `ConfigureAwait(false)`）， 确保主线程调用时 `IGodotThreadedResourceLoaderBackend.GetResource(string)` 与叠加场景节点挂载在 Godot 主线程安全执行。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotThreadedResourceLoader(IGodotThreadedResourceLoaderBackend backend, Func<TimeSpan, CancellationToken, Task> delayAsync, TimeSpan? pollInterval)` | 创建线程化资源加载器实例。 |
| Method | `LoadAdditiveAsync<TScene, TNode>(string scenePath, Func<TScene, TNode> instantiate, Action<TNode> attach, IProgress<GodotThreadedLoadProgress> progress, bool useSubThreads, CacheMode cacheMode, CancellationToken cance...` | 可测试的通用叠加加载编排：异步加载资源后，仅在未取消时执行实例化与挂载回调。 Returns: 已实例化并完成挂载的节点。 |
| Method | `LoadAsync<TResource>(string resourcePath, IProgress<GodotThreadedLoadProgress> progress, string typeHint, bool useSubThreads, CacheMode cacheMode, CancellationToken cancellationToken)` | 异步加载指定路径的 Godot 资源，并在加载过程中上报单调递增的归一化进度。 Returns: 加载完成且类型匹配的资源实例。 |
| Method | `LoadSceneAdditiveAsync(string scenePath, Node parent, IProgress<GodotThreadedLoadProgress> progress, bool useSubThreads, CacheMode cacheMode, CancellationToken cancellationToken)` | 异步加载场景资源并在取消检查通过后实例化并挂载至父节点（叠加场景加载），不替换当前主场景。 Returns: 已实例化并添加到 `parent` 下的场景根节点。 |
| Field | `DefaultPollInterval` | 默认后台加载状态轮询间隔（16 毫秒，约一帧）。 |

### `GodotThreadedResourceLoaderBackend` {#type-gframework-godot-data-godotthreadedresourceloaderbackend}

基于 Godot 原生 `ResourceLoader` 线程加载 API 的默认后端实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Instance` | 获取无状态的默认单例实例。 |
| Method | `GetResource(string)` | Inherited documentation. |
| Method | `GetStatus(string, ref float)` | Inherited documentation. |
| Method | `RequestLoad(string, string, bool, CacheMode)` | Inherited documentation. |

### `IGodotResourceLoaderBackend` {#type-gframework-godot-data-igodotresourceloaderbackend}

抽象 `GodotAssetCache` 依赖的最小资源探测与加载后端， 便于在无原生 Godot 引擎环境下测试懒加载、缺失负缓存与按类型隔离行为。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Exists(string resourcePath)` | 检查指定路径的 Godot 资源是否存在。 Returns: 资源存在时返回 `true`。 |
| Method | `Load(string resourcePath, Type resourceType)` | 按期望资源类型加载指定路径的资源；类型不兼容或加载失败时返回 `null`。 Returns: 兼容目标类型的资源实例，或 `null`。 |

### `IGodotThreadedResourceLoaderBackend` {#type-gframework-godot-data-igodotthreadedresourceloaderbackend}

抽象 Godot 线程化资源加载（`ResourceLoader.LoadThreaded*`）的最小底层后端， 便于在无原生 Godot 引擎环境下对进度上报、取消与叠加场景挂载进行确定性单元测试。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetResource(string resourcePath)` | 获取已加载完成的资源对象；未就绪或加载失败时返回 `null`。 Returns: 加载完成的资源实例，或 `null`。 |
| Method | `GetStatus(string resourcePath, ref float progress)` | 查询指定资源路径的当前后台加载状态与归一化进度。 Returns: 当前加载状态。 |
| Method | `RequestLoad(string resourcePath, string typeHint, bool useSubThreads, CacheMode cacheMode)` | 向底层加载器发起后台线程资源加载请求。 Returns: 提交请求的结果错误码；成功时返回 `Error.Ok`。 |

### `IResourceRepository<TKey, TResource>` {#type-gframework-godot-data-iresourcerepository-2}

定义资源仓储接口，专门用于管理Godot资源的加载和存储 继承自通用仓储接口，添加了从路径加载资源的功能

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `LoadFromPath(IEnumerable<string> paths)` | 从指定路径集合加载资源 |
| Method | `LoadFromPath(string[] paths)` | 从指定路径数组加载资源 |
| Method | `LoadFromPathRecursive(IEnumerable<string> paths)` | 递归从指定路径集合加载资源 |
| Method | `LoadFromPathRecursive(string[] paths)` | 递归从指定路径数组加载资源 |

## `GFramework.Godot.Diagnostics` {#ns-gframework-godot-diagnostics}

### `AsyncSessionLogWriter` {#type-gframework-godot-diagnostics-asyncsessionlogwriter}

异步会话日志后台写入器： 通过有界 `BoundedChannelFullMode.DropOldest` 队列承载高突发告警写入， 并以独立于数据通道的单调序号屏障支持无丢弃 `AsyncSessionLogWriter.Flush(int)`，同时按写入器代次隔离刷盘等待列表， 确保重启后的新写入器不会被旧写入器退出时的收尾逻辑提前唤醒。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AsyncSessionLogWriter(Action<string, string> writeAction, int capacity)` | 初始化异步会话日志后台写入器。 |
| Property | `WriterState.Channel` | 获取日志写入通道。 |
| Property | `WriterState.Cts` | 获取后台消费取消令牌源。 |
| Property | `WriterState.EnqueuedSequence` | 获取或设置已入队的最新序号。 |
| Property | `WriterState.FlushWaiters` | 获取等待指定序号落盘的刷盘等待者列表。 |
| Property | `WriterState.ProcessedSequence` | 获取或设置已落盘的最新序号。 |
| Property | `WriterState.WriterTask` | 获取或设置后台消费任务。 |
| Method | `Enqueue(string directory, string line)` | 将一条待落盘的会话日志写入后台队列，必要时按需启动新一轮单消费者后台写线程。 |
| Method | `Flush(int timeoutMs)` | 在指定超时时间内等待当前活动写入器已入队的全部日志完成落盘，同时保持后台写入通道持续开启且不向数据通道注入可淘汰项。 Returns: 在超时前完成刷盘或队列本就空闲时返回 `true`；超时返回 `false`。 |
| Method | `FlushAndStop(int timeoutMs)` | 关闭当前活动写入器通道并在限定时间内等待其排空剩余日志后停止；旧写入器若超时仍在收尾，其生命周期与后续新启动的写入器完全隔离。 |
| Method | `FlushAsync(int timeoutMs, CancellationToken cancellationToken)` | 非阻塞异步等待当前活动写入器已入队的全部日志完成落盘，适用于 Godot 主线程诊断导出路径。 Returns: 在超时前完成刷盘或队列本就空闲时返回 `true`；超时或取消时返回 `false`。 |
| Method | `RequestStop(int timeoutMs)` | 非阻塞关闭当前活动写入器通道并在后台限定时间内排空剩余日志后停止，不阻塞调用线程（适用于 `_ExitTree` 主线程清理）。 |

### `DiagnosticLogFileSnapshot` {#type-gframework-godot-diagnostics-diagnosticlogfilesnapshot}

单个引擎日志文件的读取快照。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticLogFileSnapshot(string FileName, string Content, DateTime LastWriteTimeUtc)` | 单个引擎日志文件的读取快照。 |
| Property | `Content` | 已剥离 UTF-8 BOM 并按需截断和脱敏的日志尾部文本。 |
| Property | `FileName` | 日志文件名（不含目录路径）。 |
| Property | `LastWriteTimeUtc` | 日志文件的最后修改 UTC 时间。 |

### `GodotDiagnosticEnvironmentCollector` {#type-gframework-godot-diagnostics-godotdiagnosticenvironmentcollector}

Godot 运行环境采集与通用诊断包条目装配辅助器（纯托管格式化逻辑与引擎采集分离，便于单元测试）。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `BuildBundleEntries(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, IReadOnlyList<string> warningLines, IEnumerable<DiagnosticBundleEntry> extraEntries)` | 将脱敏环境信息、性能快照与告警日志装配为标准诊断包条目集合，支持追加调用方自定义条目。 Returns: 可直接传入 `IDiagnosticBundleWriter.WriteZip(string, IEnumerable<DiagnosticBundleEntry>)` 的条目列表。 |
| Method | `CollectCurrent()` | 采集当前 Godot 运行时的脱敏软硬件环境信息（不含用户名或本机绝对路径）。 Returns: 脱敏环境信息快照。 |
| Method | `FormatSummaryDocument(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot)` | 生成人类可读的脱敏运行环境与性能排查摘要正文。 Returns: 多行诊断摘要文本。 |
| Method | `FormatWarningsDocument(IReadOnlyList<string> warningLines)` | 将告警日志行格式化为纯文本日志内容。 Returns: 合并后的文本内容。 |
| Method | `SanitizeSingleLine(string raw, string fallback)` | 清洗单行文本字段，移除换行符并回退默认值。 Returns: 安全的单行字符串。 |

### `GodotDiagnosticExportResult` {#type-gframework-godot-diagnostics-godotdiagnosticexportresult}

自包含诊断包或性能报告导出的结构化结果。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDiagnosticExportResult(bool Succeeded, string FilePath, string FileNameOrError, long ByteLength, int ExportIndex)` | 自包含诊断包或性能报告导出的结构化结果。 |
| Property | `ByteLength` | 导出成功时的文件字节大小。 |
| Property | `ExportIndex` | 本次导出分配的单调递增导出序号。 |
| Property | `FileNameOrError` | 成功时为文件名，失败时为错误描述。 |
| Property | `FilePath` | 导出成功时的目标文件完整路径；失败时为空字符串。 |
| Property | `Succeeded` | 是否成功写出目标文件。 |

### `GodotDiagnosticsCoordinator` {#type-gframework-godot-diagnostics-godotdiagnosticscoordinator}

统一的 Godot 跨会话诊断生命周期协调器： 组合 `DiagnosticSessionJournal`、`DiagnosticEventRingBuffer`、 `DiagnosticExportWatermark`、`GodotEngineLogCollector` 与 `ZipDiagnosticBundleWriter`，统一管理会话留痕、异常退出检测、增量导出水位与后台打包写盘。

> 线程安全契约：`GodotDiagnosticsCoordinator.RecordEvent(string, string, string)`、`GodotDiagnosticsCoordinator.Events` 与 `GodotDiagnosticsCoordinator.Watermark` 均为线程安全实现； `GodotDiagnosticsCoordinator.ExportBundleAsync(string, Func<IReadOnlyList<DiagnosticBundleEntry>>, Action<GodotDiagnosticExportResult>, int, DateTime, DiagnosticBundleBudgetOptions, string)` 约定在 Godot 主线程调用以便安全采集场景/性能快照，随后将 ZIP 压缩与落盘移交后台线程池并通过 `Callable.CallDeferred` 切回主线程回调完成事件。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDiagnosticsCoordinator(string rootDirectory, string appVersion, bool skipEngineLogCollection, int maxRetainedSessions, int maxExportedRecentSessions, int maxEventEntries, string sessionId, DateTime? startedUtc)` | 初始化跨会话诊断协调器并开启当前会话记录。 |
| Property | `Events` | 获取当前会话的结构化诊断事件环形缓冲区。 |
| Property | `PerfLogsDirectory` | 获取默认性能告警日志目录（`{RootDirectory}/perf_logs`）的物理路径。 |
| Property | `PreviousUncleanSession` | 获取检测到的最近一次异常退出会话元数据；上次正常退出或无历史会话时为 `null`。 |
| Property | `RootDirectory` | 获取诊断根目录的规范物理路径。 |
| Property | `SessionDirectory` | 获取当前会话产物目录的物理路径。 |
| Property | `SessionId` | 获取当前会话标识符。 |
| Property | `Watermark` | 获取当前会话的单调导出水位游标管理器。 |
| Method | `AppendEngineAndRecentSessionEntries(ICollection<DiagnosticBundleEntry> entries, GodotPerformanceMonitorNode monitorNode, string logsDirectoryOverride, long previousLogByteOffset, ref long currentLogByteLength, ref str...` | 采集当前与前一次 Godot 引擎日志尾部、自 `previousLogByteOffset` 之后的增量引擎日志切片， 以及最近历史会话产物与对应性能告警日志，并追加至目标条目列表。 在 Godot 主线程中建议优先调用非阻塞的 `GodotDiagnosticsCoordinator.AppendEngineAndRecentSessionEntriesAsync(ICollection<DiagnosticBundleEntry>, GodotPerformanceMonitorNode, string, long, int, int, int, int, CancellationToken)`。 |
| Method | `AppendEngineAndRecentSessionEntriesAsync(ICollection<DiagnosticBundleEntry> entries, GodotPerformanceMonitorNode monitorNode, string logsDirectoryOverride, long previousLogByteOffset, int maxCurrentLogTailBytes, int m...` | 非阻塞异步刷盘性能监控节点日志后，采集当前与前一次 Godot 引擎日志及最近历史会话产物。 Returns: 包含本次读取后的活动引擎日志字节总长与增量切片的结果元组。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `ExportBundle(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry> entries, int exportIndex, DateTime generatedUtc, DiagnosticBundleBudgetOptions budgetOptions, string outputDirectoryOverride)` | 同步将给定诊断条目按体积预算打包写出至 `diagnostic_bundles/`（或自定义输出目录）。 Returns: 结构化导出结果。 |
| Method | `ExportBundleAsync(string fileNamePrefix, Func<IReadOnlyList<DiagnosticBundleEntry>> captureEntries, Action<GodotDiagnosticExportResult> onCompleted, int exportIndex, DateTime generatedUtc, DiagnosticBundleBudgetOption...` | 在调用线程（通常为 Godot 主线程）执行只读快照条目构造，随后将 ZIP 压缩落盘移交后台线程池， 并在完成后通过 `Callable.CallDeferred` 回到主线程通知 `onCompleted`。 |
| Method | `FormatPreviousUncleanSummaryLine()` | 将检测到的上次异常退出会话格式化为单行摘要文本；无异常会话时返回 `null`。 Returns: 脱敏后的单行异常退出说明或 `null`。 |
| Method | `MarkCleanShutdown()` | 标记当前会话为正常退出，避免下次启动误判为异常崩溃。 |
| Method | `RecordEvent(string category, string severity, string message)` | 记录一条自动脱敏的结构化诊断事件。 Returns: 入队后的事件条目；空白消息返回 `null`。 |
| Method | `ResolveLogsDirectory(string logsDirectoryOverride, bool skipDefaultEngineLogs)` | 解析本次采集应使用的引擎日志目录；优先使用显式覆盖路径，其次在未跳过采集时解析 Godot 文件日志配置目录或默认 `user://logs`。 Returns: 解析后的日志目录物理路径；跳过采集时返回 `null`。 |
| Method | `ResolvePerfLogsDirectory(string perfLogsDirectoryOverride)` | 将监控节点配置的性能告警日志目录与协调器默认目录统一规范化。 Returns: 规范化后的性能告警日志目录物理路径。 |
| Method | `TryWriteArtifact(string relativeFileName, string content)` | 向当前会话目录安全写入相对文件名的文本产物。 Returns: 写入成功返回 `true`；已释放或发生 I/O 异常返回 `false`。 |
| Method | `WriteCrashReport(Exception exception, string contextSummary)` | 写入崩溃报告并同步向结构化诊断事件缓冲记录一条 Fatal 事件。 Returns: 成功落盘返回 `true`；协调器已释放时返回 `false`。 |

### `GodotEngineLogCollector` {#type-gframework-godot-diagnostics-godotenginelogcollector}

Godot 引擎日志文件采集器： 从日志目录读取当前活动日志（`godot.log`）与最近一次轮转日志（`godot*.log`）， 以纯托管目录逻辑与引擎路径解析分离的方式实现，便于跨平台单元测试。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CollectCurrent(int maxBytesPerFile, bool sanitize)` | 解析当前 Godot 运行时的 `user://logs` 目录并采集当前与最近一次轮转的引擎日志。 Returns: 包含当前日志与最近一次轮转日志快照的元组。 |
| Method | `CollectFromDirectory(string logsDirectory, int maxBytesPerFile, bool sanitize)` | 从指定目录采集当前 Godot 日志（`godot.log`）及最近一次轮转日志的尾部内容。 Returns: 包含当前日志与最近一次轮转日志快照的元组；对应文件不存在或不可读时为 `null`。 |
| Method | `ReadSliceSince(string logsDirectory, long previousByteOffset, ref long currentByteLength, int maxSliceBytes, bool sanitize)` | 从指定目录中的活动日志文件（`godot.log`）读取自 `previousByteOffset` 之后新增的增量切片， 并输出当前文件总字节长度；若文件发生截断或轮转（`previousByteOffset` 大于当前长度），则自动从头截取尾部预算。 Returns: 新增日志切片文本；无新增内容或文件不可读时返回空字符串。 |

### `GodotEnvironmentSummary` {#type-gframework-godot-diagnostics-godotenvironmentsummary}

脱敏后的 Godot 运行环境快照。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotEnvironmentSummary(string ApplicationVersion, string BuildConfiguration, string GodotVersion, string PlatformName, int ProcessorCount, string RenderingMethod, string VideoAdapterName)` | 脱敏后的 Godot 运行环境快照。 |
| Property | `ApplicationVersion` | 应用版本号。 |
| Property | `BuildConfiguration` | 构建配置（Debug / Release）。 |
| Property | `GodotVersion` | Godot 引擎版本字符串。 |
| Property | `PlatformName` | 操作系统名称。 |
| Property | `ProcessorCount` | 逻辑处理器线程数。 |
| Property | `RenderingMethod` | Godot 渲染后端方法名。 |
| Property | `VideoAdapterName` | 显卡适配器名称。 |

### `GodotPerformanceMonitorNode` {#type-gframework-godot-diagnostics-godotperformancemonitornode}

Godot 运行时性能监控适配节点： 驱动 `IRuntimePerformanceMonitor` 帧采样、周期拉取 `Performance` 引擎指标、 自动在窗口失焦时抑制告警，并将告警转发至 `GD.PushWarning(string)` 与可选轮转日志文件。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotPerformanceMonitorNode()` | 初始化 Godot 运行时性能监控节点，并生成默认的进程级会话标识符与启动时间戳。 |
| Property | `AlertFormatter` | 获取或设置可选的自定义告警行格式化器；为空时使用 `RuntimePerformanceMonitor.FormatAlertLine(PerformanceAlert, RuntimePerformanceSnapshot)`。 |
| Property | `EmitGodotWarnings` | 获取或设置是否将告警转发至 `GD.PushWarning(string)`（默认开启）。 |
| Property | `GaugeSampleIntervalSeconds` | 获取或设置 Godot 引擎指标轮询周期（秒），默认 `0.5` 秒。 |
| Property | `LogDirectoryPath` | 获取或设置可选的告警日志输出目录（物理路径）；为空时仅写入内存缓冲与引擎警告输出。 |
| Property | `MaxBufferedWarningLines` | 获取或设置内存保留告警行上限（默认 400）。 |
| Property | `MaxRetainedLogFiles` | 获取或设置目录内最多保留的会话日志文件数量（默认 10）。 |
| Property | `Monitor` | 获取或设置底层运行时性能监控器。 |
| Property | `ProcessStartUtc` | 获取当前性能监控节点的启动 UTC 时间戳。 |
| Property | `SessionId` | 获取或设置当前会话标识符（默认按 `yyyyMMdd_HHmmss_<4hex>` 自动生成）； 建议在首次写入告警日志前设置为与 `DiagnosticSessionJournal.SessionId` 一致的值。 |
| Property | `SessionLogFilePath` | 获取当前会话告警日志文件的完整物理路径；在首次成功落盘前为 `null`。 |
| Property | `SessionLogHeaderProvider` | 获取或设置可选的会话日志头信息提供器；首次创建会话日志文件时追加写入于标准会话头之后。 |
| Property | `StartupWarmupFrames` | 获取或设置节点挂载与配置监控器时自动应用的启动预热帧数（默认 0，范围 0..600）。 |
| Property | `SuppressOnFocusLoss` | 获取或设置是否在窗口失焦期间自动抑制告警（默认开启）。 |
| Method | `_EnterTree()` | Inherited documentation. |
| Method | `_ExitTree()` | Inherited documentation. |
| Method | `_Notification(int)` | Inherited documentation. |
| Method | `_Process(double)` | Inherited documentation. |
| Method | `_Ready()` | Inherited documentation. |
| Method | `AppendSessionLogLineToDirectory(string directory, string existingFilePath, string sessionId, DateTime processStartUtc, Func<string> headerProvider, int maxRetainedLogFiles, string line)` | 将单条告警行以无 BOM 的 UTF-8 编码写入会话日志文件，并在首次创建文件时写入标准会话头与可选自定义头信息。 Returns: 本次写入对应的会话日志完整路径。 |
| Method | `CaptureSnapshotWithEngineGauges()` | 立即采样 Godot 引擎指标并返回最新性能快照。 Returns: 最新性能快照。 |
| Method | `ClearBufferedWarningLines()` | 清空当前会话的内存告警缓冲行。 |
| Method | `ConfigureMonitor(Action<RuntimePerformanceOptions> configure)` | 同步配置更新、重置帧计时基准并联动每帧轮询开关。 |
| Method | `FlushLogWriter(int timeoutMs)` | 在指定超时时间内安全刷盘当前已入队的会话告警日志，且保持后台写入通道持续可用（后续告警仍可正常落盘，且不会淘汰队列中的告警日志）。 若在 Godot 主线程调用，请优先使用非阻塞的 `GodotPerformanceMonitorNode.FlushLogWriterAsync(int, CancellationToken)`。 |
| Method | `FlushLogWriterAsync(int timeoutMs, CancellationToken cancellationToken)` | 非阻塞异步刷盘当前已入队的会话告警日志，避免在 Godot 主线程上同步等待磁盘 I/O。 Returns: 在超时前完成刷盘或队列空闲返回 `true`；超时或取消返回 `false`。 |
| Method | `GetBufferedWarningLines()` | 获取当前会话缓冲的告警日志行副本。 Returns: 告警日志行只读列表。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RecordManagedMemoryGauges(IRuntimePerformanceMonitor monitor)` | 记录在 Debug 与 Release 构建下均始终有效的 .NET 托管堆与进程工作集内存指标。 |
| Method | `Reset()` | 重置底层性能监控器统计、内存告警缓冲与本地采样计时状态。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SampleEngineGauges()` | 立即从 Godot `Performance` 与 .NET 运行时拉取标准引擎、对象及内存指标。 |
| Method | `SanitizeSessionId(string sessionId)` | 清洗会话标识符中的非安全文件名字符，保证生成的日志文件名始终安全有效。 Returns: 仅包含字母、数字与 `_`、`-`、`.` 的安全标识符。 |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SetMonitoringEnabled(bool enabled)` | 快捷切换底层性能监控器的启用状态，并在关闭时立即停止 `_Process` 帧轮询。 |

### `GodotPerformanceMonitorNode.MethodName` {#type-gframework-godot-diagnostics-godotperformancemonitornode-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `_Notification` | Cached name for the '_Notification' method. |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `AppendSessionLogLine` | Cached name for the 'AppendSessionLogLine' method. |
| Field | `ApplyFocusSuppression` | Cached name for the 'ApplyFocusSuppression' method. |
| Field | `ApplyStartupWarmupFramesIfConfigured` | Cached name for the 'ApplyStartupWarmupFramesIfConfigured' method. |
| Field | `AttachAlertSubscription` | Cached name for the 'AttachAlertSubscription' method. |
| Field | `ClearBufferedWarningLines` | Cached name for the 'ClearBufferedWarningLines' method. |
| Field | `DetachAlertSubscription` | Cached name for the 'DetachAlertSubscription' method. |
| Field | `EnqueueSessionLogLine` | Cached name for the 'EnqueueSessionLogLine' method. |
| Field | `EnsureSessionHeaderCapturedOnCallerThread` | Cached name for the 'EnsureSessionHeaderCapturedOnCallerThread' method. |
| Field | `FlushLogWriter` | Cached name for the 'FlushLogWriter' method. |
| Field | `IsOnMainThread` | Cached name for the 'IsOnMainThread' method. |
| Field | `PruneOldLogs` | Cached name for the 'PruneOldLogs' method. |
| Field | `ReleaseFocusSuppression` | Cached name for the 'ReleaseFocusSuppression' method. |
| Field | `Reset` | Cached name for the 'Reset' method. |
| Field | `SampleEngineGauges` | Cached name for the 'SampleEngineGauges' method. |
| Field | `SanitizeSessionId` | Cached name for the 'SanitizeSessionId' method. |
| Field | `SetMonitoringEnabled` | Cached name for the 'SetMonitoringEnabled' method. |

### `GodotPerformanceMonitorNode.PropertyName` {#type-gframework-godot-diagnostics-godotperformancemonitornode-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_applicationFocused` | Cached name for the '_applicationFocused' field. |
| Field | `_capturedSessionHeader` | Cached name for the '_capturedSessionHeader' field. |
| Field | `_focusSuppressionActive` | Cached name for the '_focusSuppressionActive' field. |
| Field | `_gaugeAccumulator` | Cached name for the '_gaugeAccumulator' field. |
| Field | `_hasPendingStartupWarmup` | Cached name for the '_hasPendingStartupWarmup' field. |
| Field | `_lastProcessTimestamp` | Cached name for the '_lastProcessTimestamp' field. |
| Field | `_mainThreadId` | Cached name for the '_mainThreadId' field. |
| Field | `_sessionHeaderCaptured` | Cached name for the '_sessionHeaderCaptured' field. |
| Field | `_sessionId` | Cached name for the '_sessionId' field. |
| Field | `_sessionLogFilePath` | Cached name for the '_sessionLogFilePath' field. |
| Field | `_startupWarmupFrames` | Cached name for the '_startupWarmupFrames' field. |
| Field | `_subscribed` | Cached name for the '_subscribed' field. |
| Field | `_suppressOnFocusLoss` | Cached name for the '_suppressOnFocusLoss' field. |
| Field | `EmitGodotWarnings` | Cached name for the 'EmitGodotWarnings' property. |
| Field | `GaugeSampleIntervalSeconds` | Cached name for the 'GaugeSampleIntervalSeconds' property. |
| Field | `LogDirectoryPath` | Cached name for the 'LogDirectoryPath' property. |
| Field | `MaxBufferedWarningLines` | Cached name for the 'MaxBufferedWarningLines' property. |
| Field | `MaxRetainedLogFiles` | Cached name for the 'MaxRetainedLogFiles' property. |
| Field | `SessionId` | Cached name for the 'SessionId' property. |
| Field | `SessionLogFilePath` | Cached name for the 'SessionLogFilePath' property. |
| Field | `StartupWarmupFrames` | Cached name for the 'StartupWarmupFrames' property. |
| Field | `SuppressOnFocusLoss` | Cached name for the 'SuppressOnFocusLoss' property. |

### `GodotPerformanceMonitorNode.SignalName` {#type-gframework-godot-diagnostics-godotperformancemonitornode-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

## `GFramework.Godot.Extensions` {#ns-gframework-godot-extensions}

### `GodotPathExtensions` {#type-gframework-godot-extensions-godotpathextensions}

提供对 Godot 路径相关操作的扩展方法。 包含判断路径类型的功能，例如用户数据路径（user://）和资源路径（res://）。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IsGodotPath(string path)` | 判断指定路径是否为 Godot 特殊路径（user:// 或 res://）。 Returns: 如果路径是用户数据路径或资源路径，则返回 true；否则返回 false。 |
| Method | `IsResPath(string path)` | 判断指定路径是否为 Godot 资源路径（res://）。 Returns: 如果路径以 "res://" 开头且不为空，则返回 true；否则返回 false。 |
| Method | `IsUserPath(string path)` | 判断指定路径是否为 Godot 用户数据路径（user://）。 Returns: 如果路径以 "user://" 开头且不为空，则返回 true；否则返回 false。 |

### `NodeExtensions` {#type-gframework-godot-extensions-nodeextensions}

节点扩展方法类，提供对Godot节点的扩展功能

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddChildXAsync(Node parent, Node child)` | 异步添加子节点并等待其准备就绪 Returns: 异步任务 |
| Method | `DisableInput(Node node)` | 禁用节点所在场景树的输入处理功能 |
| Method | `EnableInput(Node node)` | 启用节点所在场景树的输入处理功能 |
| Method | `FindChildX<T>(Node node, string name, bool recursive)` | 查找指定名称的子节点并将其转换为指定类型 Returns: 找到的子节点转换为指定类型后的结果，如果未找到或转换失败则返回null |
| Method | `ForEachChild<T>(Node node, Action<T> action)` | 遍历节点的所有子节点，并对指定类型的子节点执行特定操作 |
| Method | `FreeX(Node node)` | 立即释放节点资源，不等待下一帧 |
| Method | `GetOrCreateNode<T>(Node node, string path)` | 获取指定路径的节点，如果不存在则创建一个新的节点 Returns: 找到的现有节点或新创建的节点 |
| Method | `GetParentX<T>(Node node)` | 获取父节点并将其转换为指定类型 Returns: 父节点转换为指定类型后的结果，如果转换失败则返回null |
| Method | `GetRootNodeX(Node node)` | 获取场景树的根节点的第一个子节点 Returns: 根节点的第一个子节点 |
| Method | `IsInvalidNode(Node node)` | 检查节点是否无效： 1. 为 `null`，或者 2. Godot 实例已被释放，或者 3. 已加入删除队列，或者 4. 尚未加入 SceneTree 返回 `true` 表示该节点不可用。 Returns: 节点不可用时返回 `true`。 |
| Method | `IsValidNode(Node node)` | 检查节点是否有效： 1. 非 `null` 2. Godot 实例仍然存在（未被释放） 3. 未加入删除队列 4. 已经加入 SceneTree Returns: 节点有效且在场景树中时返回 `true`。 |
| Method | `LogNodePath(Node node)` | 打印节点的路径信息到控制台 |
| Method | `OfType<T>(Node node)` | 将指定节点转换为目标类型T Returns: 转换后的目标类型节点 |
| Method | `Paused(Node node, bool paused)` | 设置节点所在场景树的暂停状态 |
| Method | `PrintTreeX(Node node, string indent)` | 以树形结构递归打印节点及其所有子节点的名称 |
| Method | `QueueFreeX(Node node)` | 安全地将节点加入删除队列，在下一帧开始时释放节点资源 |
| Method | `SafeCallDeferred(Node node, string method)` | 安全地延迟调用指定方法，确保节点有效后再执行 |
| Method | `SetInputAsHandled(Node node)` | 将当前节点的输入事件标记为已处理，防止事件继续向父节点传播。 |
| Method | `WaitUntilReady(Node node, Action callback)` | 如果节点尚未完成就绪，则等待 `SignalName.Ready` 信号后执行回调函数。 若节点已就绪则立即执行回调；若节点已失效、已加入删除队列或在就绪前离开场景树，则直接跳过回调而不永久挂起。 |
| Method | `WaitUntilReadyAsync(Node node)` | 如果节点尚未完成就绪，则等待 `SignalName.Ready` 信号； 若节点已就绪、已失效、已加入删除队列或在就绪前离开场景树，则立即返回而不永久挂起。 Returns: 表示异步操作的任务。 |

### `SubscriptionExtensions` {#type-gframework-godot-extensions-subscriptionextensions}

Explicitly attach a subscription lifetime to a Godot node's current tree membership.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `DisposeWhenNodeExits(IDisposable subscription, Node node)` | Dispose a token on tree exit, or detach early through the returned token. Returns: A token that detaches both the node hook and the owned subscription once. |

## `GFramework.Godot.Extensions.Signal` {#ns-gframework-godot-extensions-signal}

### `SignalBuilder` {#type-gframework-godot-extensions-signal-signalbuilder}

信号连接构建器，用于以流畅的方式连接Godot信号

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalBuilder(GodotObject target, StringName signal)` | 信号连接构建器，用于以流畅的方式连接Godot信号 |
| Method | `End()` | 显式结束，返回 Node Returns: 目标节点 |
| Method | `To(Callable callable, ConnectFlags? flags)` | 连接信号到指定的可调用对象 Returns: 当前构建器实例 |
| Method | `ToAndCall(Callable callable, ConnectFlags? flags, Variant[] args)` | 连接信号到指定的可调用对象并立即调用 Returns: 当前构建器实例 |
| Method | `WithFlags(ConnectFlags flags)` | 设置连接标志 Returns: 当前构建器实例 |

### `SignalFluentExtensions` {#type-gframework-godot-extensions-signal-signalfluentextensions}

为Godot Node节点提供信号相关的流畅API扩展方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Signal(GodotObject object, StringName signal)` | 为指定节点创建信号构建器 Returns: 信号构建器实例 |

## `GFramework.Godot.Host` {#ns-gframework-godot-host}

### `GodotGameHost` {#type-gframework-godot-host-godotgamehost}

Godot 原生应用根宿主基类：统一封装常驻处理模式、窗口主题与默认字体回退、关闭拦截、 `ISceneRoot` 场景挂载、`GodotUiRoot` 借用与回收以及 `GodotHostLifecycle` 生命周期观测。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Dispatcher` | 获取绑定到 Godot 主线程的框架调度器。 |
| Property | `IsApplicationFocused` | 获取宿主窗口当前是否处于应用聚焦状态（默认 `true`）。 |
| Property | `Lifecycle` | 获取宿主生命周期协调器。 |
| Property | `SceneMountRoot` | 获取用于挂载游戏玩法场景的暂停感知容器节点（默认 `ProcessModeEnum.Pausable`）， 使采用默认 `ProcessModeEnum.Inherit` 的玩法场景在全局暂停时自动暂停，而不受宿主常驻模式影响。 |
| Property | `SyncDefaultThemeFallback` | 指示在 `GodotGameHost._Ready()` 应用窗口主题时是否同步写入 Godot 默认主题回退字体，默认 `true`。 |
| Property | `UiRoot` | 获取由宿主创建并借出给 UI 服务的原生 UI 挂载根节点。 |
| Method | `_ExitTree()` | Inherited documentation. |
| Method | `_Notification(int)` | Inherited documentation. |
| Method | `_Process(double)` | Inherited documentation. |
| Method | `_Ready()` | Inherited documentation. |
| Method | `AddScene(ISceneBehavior)` | Inherited documentation. |
| Method | `ConfirmShutdownAsync()` | 关闭前确认钩子；返回 `false` 可取消本次关闭并恢复运行状态。 Returns: 允许继续关闭时返回 `true`。 |
| Method | `CreateDispatcher()` | 创建绑定到当前 Godot 主线程 `SynchronizationContext` 的调度器。 Returns: 主线程框架调度器。 |
| Method | `CreateSceneMountRoot()` | 创建宿主用于承载玩法场景的暂停感知容器节点（默认 `ProcessModeEnum.Pausable`）。 Returns: 场景容器节点。 |
| Method | `CreateUiRoot()` | 创建宿主借出给 UI 服务的 `GodotUiRoot` 实例；若子类返回尚未入树的节点，宿主会在启动服务前自动挂载。 Returns: 新的或已挂载的 `GodotUiRoot` 实例。 |
| Method | `DetachUiRootAsync(int settleFrames)` | 在框架服务与架构停止后安全回收借出的 `GodotGameHost.UiRoot` 节点，并等待若干帧让原生队列释放落地。 Returns: 表示回收完成的异步任务。 |
| Method | `ForceQuit()` | 仅在无法继续运行时跳过确认，仍等待启动、动作与清理。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `NextFrameAsync()` | 等待场景树推进一个逻辑帧；若节点已离树则立即返回。 Returns: 表示下一帧到达的任务。 |
| Method | `OnApplicationFocusChanged(bool focused)` | 当应用窗口获得或失去系统焦点时调用（例如联动音频失焦静音、性能告警抑制或自动暂停）。 |
| Method | `OnHostFailure(Exception exception)` | 宿主边界首次观测到未处理异常时的处理钩子；默认记录错误并延后触发优雅退出。 |
| Method | `OnHostProcess(double delta)` | 宿主每帧处理钩子，在 `GodotGameHost.OnPostStartup()` 检查之后调用。 |
| Method | `OnHostShutdownAsync()` | 优雅关闭核心钩子：由子类销毁架构并释放音频、设置、缓存等宿主服务。 Returns: 表示宿主服务销毁完成的任务。 |
| Method | `OnHostStartupAsync(IGameDispatcher dispatcher)` | 由子类实现：在宿主启动阶段初始化游戏服务、设置与架构实例。 Returns: 表示启动完成的任务。 |
| Method | `OnPostStartup()` | 在启动任务完成后于下一帧 `GodotGameHost._Process(double)` 触发一次，可用于启动受控冒烟或延后动作。 |
| Method | `RemoveScene(ISceneBehavior)` | Inherited documentation. |
| Method | `RequestAction(Func<Task> action)` | 在宿主受控动作边界内发起互斥异步操作（例如页面切换、存档或场景迁移）。 Returns: 满足准入条件并已调度时返回 `true`。 |
| Method | `RequestQuit()` | 请求以同步入口发起优雅退出（可直接绑定至窗口 `CloseRequested` 信号或退出按钮）。 |
| Method | `RequestQuitAsync()` | 请求执行一次共享的优雅退出流程，并在清理完成后以最终退出码关闭场景树。 Returns: 表示本次退出流程完成的共享任务。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Event | `ApplicationFocusChanged` | 当应用窗口获得或失去系统焦点时触发。 |

### `GodotGameHost.MethodName` {#type-gframework-godot-host-godotgamehost-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `_Notification` | Cached name for the '_Notification' method. |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `CreateSceneMountRoot` | Cached name for the 'CreateSceneMountRoot' method. |
| Field | `CreateUiRoot` | Cached name for the 'CreateUiRoot' method. |
| Field | `DetachHostSubscriptions` | Cached name for the 'DetachHostSubscriptions' method. |
| Field | `ForceQuit` | Cached name for the 'ForceQuit' method. |
| Field | `OnApplicationFocusChanged` | Cached name for the 'OnApplicationFocusChanged' method. |
| Field | `OnHostProcess` | Cached name for the 'OnHostProcess' method. |
| Field | `OnPostStartup` | Cached name for the 'OnPostStartup' method. |
| Field | `QuitTree` | Cached name for the 'QuitTree' method. |
| Field | `RequestQuit` | Cached name for the 'RequestQuit' method. |
| Field | `UpdateApplicationFocus` | Cached name for the 'UpdateApplicationFocus' method. |

### `GodotGameHost.PropertyName` {#type-gframework-godot-host-godotgamehost-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_hostSubscriptionsAttached` | Cached name for the '_hostSubscriptionsAttached' field. |
| Field | `_postStartupTriggered` | Cached name for the '_postStartupTriggered' field. |
| Field | `_subscribedWindow` | Cached name for the '_subscribedWindow' field. |
| Field | `IsApplicationFocused` | Cached name for the 'IsApplicationFocused' property. |
| Field | `SceneMountRoot` | Cached name for the 'SceneMountRoot' property. |
| Field | `SyncDefaultThemeFallback` | Cached name for the 'SyncDefaultThemeFallback' property. |
| Field | `UiRoot` | Cached name for the 'UiRoot' property. |

### `GodotGameHost.SignalName` {#type-gframework-godot-host-godotgamehost-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotHostLifecycle` {#type-gframework-godot-host-godothostlifecycle}

协调 Godot 根宿主的单次启动、互斥异步动作观测与共享优雅关闭流程。

> 该协调器不直接依赖任何 Godot 原生节点，可在纯托管单元测试中验证所有状态迁移； 在 Godot 主线程使用时通过 `ConfigureAwait(true)` 保持回调继续运行于宿主同步上下文。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ConfirmationError` | 最近一次普通关闭确认失败。再次请求时清除，不转入致命错误流程。 |
| Property | `CurrentActionTask` | 获取当前正在执行的受控动作任务；空闲时为已完成任务。 |
| Property | `ExitCode` | 获取宿主退出码；发生未处理异常时自动置为非零（默认 `1`）。 |
| Property | `HasFailed` | 获取一个值，指示生命周期边界是否已观测到至少一次未处理异常。 |
| Property | `IsActionRunning` | 获取一个值，指示当前是否仍有受控异步动作在执行。 |
| Property | `IsClosing` | 获取一个值，指示宿主是否正在执行优雅关闭流程。 |
| Property | `IsReady` | 启动成功且未进入关闭阶段。 |
| Property | `IsStarted` | 获取一个值，指示宿主启动流程是否已发起。 |
| Property | `IsStartupCompleted` | 获取一个值，指示宿主启动任务是否已发起且执行完成。 |
| Property | `LastError` | 获取最近一次在宿主边界捕获到的异常。 |
| Property | `StartupTask` | 获取当前启动任务；尚未启动时为已完成任务。 |
| Method | `ObserveAsync(Func<Task> action)` | 在宿主错误观测边界内执行异步委托，捕获异常、标记非零退出码并在首次失败时通知订阅方。 Returns: 始终正常完成的观测任务。 |
| Method | `RequestForcedShutdown(Func<Task> shutdownCoreAsync, Action<int> completeQuit)` | 提升当前退出请求或发起不等待确认的关闭。始终等待启动和已接纳的动作。 |
| Method | `RequestShutdownAfterCallback(Func<Task<bool>> confirmShutdownAsync, Func<Task> shutdownCoreAsync, Action<int> completeQuit)` | 在启动或受控动作内请求退出，不等待当前回调自身。 |
| Method | `RequestShutdownAsync(Func<Task<bool>> confirmShutdownAsync, Func<Task> shutdownCoreAsync, Action<int> completeQuit)` | 请求执行共享的优雅关闭流程；重复调用复用同一个关闭任务，且支持通过确认回调取消关闭。 Returns: 共享关闭任务。确认或最终退出回调失败时，等待者收到原异常；确认失败可重试。 |
| Method | `SetExitCode(int exitCode)` | 显式设置宿主退出码（例如受控冒烟或命令行校验失败时）。 |
| Method | `StartAsync(Func<Task> startupAction)` | 发起宿主单次异步启动流程并在安全边界内观测其异常。 Returns: 受观测的启动任务。 |
| Method | `TryRequestAction(Func<Task> action)` | 尝试在宿主动作边界上调度一个互斥异步操作。 Returns: 满足准入条件并已调度时返回 `true`；若正在关闭、已失败、尚未完成启动或已有动作运行中则返回 `false`。 |
| Method | `WaitForCurrentActionAsync()` | 等待当前受控异步动作完成。 Returns: 表示当前动作完成的任务。 |
| Method | `WaitForStartupAsync()` | 等待宿主启动任务完成。 Returns: 表示启动完成的任务。 |
| Event | `FailureObserved` | 当宿主边界首次捕获未处理异常时触发（仅触发一次，便于展示错误覆盖层或触发降级退出）。 |
| Event | `ShutdownCompleted` | 当优雅关闭流程完成并准备退出宿主进程时触发，事件参数包含最终退出码。 |
| Event | `ShutdownStarting` | 当关闭确认通过且即将执行正式销毁回调时触发。 |

### `GodotRuntimeExtensions` {#type-gframework-godot-host-godotruntimeextensions}

显式组合宿主 UI、场景与可选转场，不接管业务依赖。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddGodotAcceptance(IServiceCollection services, GodotAcceptance acceptance)` | 将既有的 `GodotAcceptance` 实例及其只读契约 `IAcceptanceContext` 注册为单例服务。 Returns: 包含验收上下文服务的原集合。 |
| Method | `AddGodotAcceptance(IServiceCollection services, string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)` | 使用结构化验收标志规格创建并注册 `GodotAcceptance` 及其只读契约 `IAcceptanceContext`。 Returns: 包含验收上下文服务的原集合。 |
| Method | `AddGodotAcceptance(IServiceCollection services, string[] arguments, string[] additionalFlags)` | 创建并将 `GodotAcceptance` 及其只读契约 `IAcceptanceContext` 注册为单例服务， 使下游模块可通过依赖注入读取隔离状态与命令行参数。 Returns: 包含验收上下文服务的原集合。 |
| Method | `AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot, ISceneTransitionCurtain curtain, bool skipAnimation)` | 注册调度器及统一停止的运行时模块。传入帷幕时启用转场。 Returns: 包含运行时模块的原集合。 |

### `GodotThemeSync` {#type-gframework-godot-host-godotthemesync}

将项目主题与默认字体同步到 Godot 窗口及运行期默认主题（`ThemeDB`）， 避免 `CanvasLayer`、`SubViewport` 或脱离主主题树的弹窗回退到引擎内置字体。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ApplyDefaultThemeFallback(Theme theme)` | 将项目主题合并至 `ThemeDB.GetDefaultTheme()`，并将未覆写的默认字体槽位统一补齐为项目默认字体。 Returns: 主题包含有效 `Theme.DefaultFont` 并完成同步时返回 `true`；否则返回 `false`。 |
| Method | `ApplyDefaultThemeFallbackCore(IGodotThemeFallbackBackend backend)` | 执行主题回退同步核心流程（纯托管实现，供单元测试直接验证）。 Returns: 成功同步默认字体时返回 `true`；源主题缺少默认字体时返回 `false`。 |
| Method | `ApplyWindowTheme(Window window, Theme theme, bool syncDefaultThemeFallback)` | 将指定主题应用到窗口，并按需同步至 Godot 运行期默认主题回退链。 Returns: 当同步了默认主题回退字体时返回 `true`；未启用同步或主题缺少默认字体时返回 `false`。 |

### `HostApplicationFocusChangedEventArgs` {#type-gframework-godot-host-hostapplicationfocuschangedeventargs}

宿主应用窗口聚焦状态变更事件参数。

> 初始化聚焦状态变更事件参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostApplicationFocusChangedEventArgs(bool isFocused)` | 宿主应用窗口聚焦状态变更事件参数。 |
| Property | `IsFocused` | 获取应用窗口当前是否处于聚焦状态。 |

### `HostFailureEventArgs` {#type-gframework-godot-host-hostfailureeventargs}

包含宿主生命周期边界捕获到的未处理异常信息的事件参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostFailureEventArgs(Exception exception)` | 包含宿主生命周期边界捕获到的未处理异常信息的事件参数。 |
| Property | `Exception` | 获取观测到的异常实例。 |

### `HostShutdownEventArgs` {#type-gframework-godot-host-hostshutdowneventargs}

包含宿主优雅关闭完成时的最终退出码信息的事件参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostShutdownEventArgs(int exitCode)` | 包含宿主优雅关闭完成时的最终退出码信息的事件参数。 |
| Property | `ExitCode` | 获取宿主优雅关闭完成时的最终退出码。 |

### `IGodotThemeFallbackBackend` {#type-gframework-godot-host-igodotthemefallbackbackend}

抽象 `GodotThemeSync` 对 Godot 默认主题与回退字体的最小写入操作， 以便在无原生引擎环境下验证主题合并与选择性字体补齐语义。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `HasProjectDefaultFont` | 获取一个值，指示源主题是否声明了非空默认字体。 |
| Method | `ApplyFallbackFontAndMerge()` | 将项目默认字体写入全局回退字体并将源主题合并至默认主题。 |
| Method | `GetDefaultThemeFontNames(string typeName)` | 列举默认主题在指定控件类型下声明的全部字体项名称。 Returns: 字体项名称序列。 |
| Method | `GetDefaultThemeFontTypes()` | 列举默认主题中已注册字体条目的控件类型名称。 Returns: 控件类型名称序列。 |
| Method | `ProjectThemeHasFont(string fontName, string typeName)` | 判断源项目主题是否已为指定控件类型与字体项声明显式字体覆写。 Returns: 源主题存在显式字体覆写时返回 `true`。 |
| Method | `SetDefaultThemeFont(string fontName, string typeName)` | 将项目默认字体写入默认主题中尚未被源主题覆写的指定字体槽位。 |

## `GFramework.Godot.Input` {#ns-gframework-godot-input}

### `GodotImeKeyHelper` {#type-gframework-godot-input-godotimekeyhelper}

IME 输入法组合态与快捷键安全过滤辅助工具：防止中文/日文/韩文等输入法选词或焦点处于文本输入控件时误触发局内单键快捷键。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IsPrintableUnicode(long unicode)` | 判断给定 Unicode 码点是否为可见可打印字符（排除控制字符）。 Returns: 属于可打印字符返回 `true`。 |
| Method | `IsTextInputOrImeActive(Viewport viewport)` | 检查当前视口焦点是否位于文本编辑控件或系统 IME 正在组合输入。 Returns: 若文本控件持有焦点或 IME 正在组合输入则返回 `true`。 |
| Method | `ShouldIgnoreShortcut(Key key, bool isEcho, bool hasCtrlOrAltOrMeta, bool isTextInputFocused, bool isImeComposing)` | 判断当前按键事件是否应被全局快捷键处理器忽略（如处于 IME 组合态、按键重复或焦点位于文本输入控件且未按功能修饰键）。 Returns: 应忽略快捷键触发时返回 `true`。 |

### `GodotInputActionLabelCache` {#type-gframework-godot-input-godotinputactionlabelcache}

动作键帽标签缓存：订阅 `IInputBindingStore.BindingsChanged` 并在热路径以 `O(1)` 返回格式化后的主按键提示文本， 避免每帧重复解析绑定编码与拼接字符串。

> 线程安全约定：本类型非线程安全，读取、手动失效（`GodotInputActionLabelCache.Invalidate()`）、`IInputBindingStore.BindingsChanged` 回调 以及 `GodotInputActionLabelCache.Dispose()` 均须在 Godot 主线程或由调用方通过外部锁串行执行。 调用 `GodotInputActionLabelCache.Dispose()` 后继续调用 `GodotInputActionLabelCache.GetPrimaryLabel(string, string)` 将抛出 `ObjectDisposedException`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputActionLabelCache(IInputBindingStore store, Func<InputBindingDescriptor, string> formatter)` | 使用输入绑定存储与可选格式化委托初始化动作标签缓存。 |
| Property | `CachedCount` | 获取当前缓存的动作键帽数量。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `GetPrimaryLabel(string actionName, string unboundFallback)` | 获取指定动作主绑定的格式化键帽标签；未绑定时返回 `unboundFallback`。 Returns: 格式化键帽标签。 |
| Method | `Invalidate()` | 手动清空缓存并广播 `GodotInputActionLabelCache.Invalidated` 事件。 |
| Event | `Invalidated` | 当底层绑定变更导致缓存失效清空时触发。 |

### `GodotInputBindingCodec` {#type-gframework-godot-input-godotinputbindingcodec}

负责在 Godot 原生输入事件与框架绑定描述之间做双向转换。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateGamepadContext(int deviceIndex)` | 为手柄设备索引创建统一的输入设备上下文。 Returns: 手柄输入设备上下文。 |
| Method | `CreateInputEvent(InputBindingDescriptor binding)` | 把框架绑定描述还原为 Godot 输入事件。 Returns: 可写回 `InputMap` 的输入事件。 |
| Method | `GetAxisDisplayName(JoyAxis axis, float direction)` | 获取手柄轴与方向对应的可读显示名称。 Returns: 可读显示名称。 |
| Method | `GetDeviceContext(InputEvent inputEvent)` | 从原生输入事件推断当前设备上下文。 Returns: 推断出的设备上下文。 |
| Method | `ParseJoyAxisCode(string code)` | 解析形如 `joy-axis:<axis>:<direction>` 的手柄轴绑定编码。 Returns: 解析后的手柄轴与方向值。 |
| Method | `ParseSingleSegment(string code, string prefix)` | 解析单段数值绑定编码（例如 `mouse:1` 或 `joy-button:0`）。 Returns: 解析得到的整型键值。 |
| Method | `TryCreateBinding(InputEvent inputEvent, ref InputBindingDescriptor binding)` | 尝试把原生输入事件转换成框架绑定描述。 Returns: 如果转换成功则返回 `true`。 |

### `GodotInputBindingStore` {#type-gframework-godot-input-godotinputbindingstore}

提供基于 Godot `InputMap` 的输入绑定存储实现。

> 该类型把 Godot 原生 `InputEvent` / `InputMap` 适配到 `GFramework.Game.Abstractions.Input` 契约。 项目可以直接用它做受作用域保护的重绑定、差量覆盖导入导出、变更通知，以及“当前活跃设备”识别。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputBindingStore()` | 初始化一个基于全局 `InputMap` 的输入绑定存储。 |
| Constructor | `GodotInputBindingStore(IGodotInputMapBackend backend)` | 初始化一个可测试的输入绑定存储。 |
| Constructor | `GodotInputBindingStore(IGodotInputMapBackend backend, InputRebindOptions options)` | 初始化一个带重绑选项的可测试输入绑定存储。 |
| Constructor | `GodotInputBindingStore(InputRebindOptions options)` | 使用可选的重绑作用域与保留键选项初始化基于全局 `InputMap` 的输入绑定存储。 |
| Property | `CurrentDevice` | Inherited documentation. |
| Method | `ApplyChangedActions(InputBindingSnapshot before, InputBindingSnapshot after)` | 仅将前后快照之间发生实际变更（含新增、修改与移除）的动作同步回底层后端， 避免全表覆盖无关动作或清除未映射的原生事件。 |
| Method | `ApplyDraft(InputBindingDraft draft)` | 将输入绑定草稿的当前快照原子同步回底层 `InputMap`。 |
| Method | `ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor>)` | Inherited documentation. |
| Method | `CreateDraft()` | 基于当前 Godot `InputMap` 状态与默认基线创建一份隔离的输入绑定事务草稿， 提交时一次性同步回底层 `InputMap` 并仅触发一次 `GodotInputBindingStore.BindingsChanged`。 Returns: 可编辑、提交或回滚的输入绑定草稿。 |
| Method | `ExportOverrides()` | Inherited documentation. |
| Method | `ExportSnapshot()` | Inherited documentation. |
| Method | `GetBindings(string)` | Inherited documentation. |
| Method | `ImportSnapshot(InputBindingSnapshot)` | Inherited documentation. |
| Method | `LogicalKey(Key key)` | 从旧配置的单个逻辑键构造绑定，不需要初始化引擎。 Returns: 可传给重绑存储的键盘描述。 |
| Method | `MergeSnapshot(InputBindingSnapshot)` | Inherited documentation. |
| Method | `ResetAction(string)` | Inherited documentation. |
| Method | `ResetAll()` | Inherited documentation. |
| Method | `SetPrimaryBinding(string, InputBindingDescriptor, bool)` | Inherited documentation. |
| Method | `TryGetLogicalKey(InputBindingDescriptor binding, ref Key key)` | 仅接受能无损写回单键字段的逻辑键，避免丢失物理键或修饰符。 Returns: 是否能写回单键字段。 |
| Method | `TrySetPrimaryBinding(string, InputBindingDescriptor, bool)` | Inherited documentation. |
| Method | `UpdateDeviceFromInput(InputEvent inputEvent)` | 使用 Godot 原生输入事件更新当前活跃设备上下文。 |
| Event | `BindingsChanged` | Inherited documentation. |

### `GodotInputMapBackend` {#type-gframework-godot-input-godotinputmapbackend}

基于 Godot `InputMap` 的默认后端实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputMapBackend()` | 初始化后端，并捕获当前 `InputMap` 作为默认快照。 |
| Method | `GetActionNames()` | Inherited documentation. |
| Method | `GetBindings(string)` | Inherited documentation. |
| Method | `ResetAction(string)` | Inherited documentation. |
| Method | `ResetAll()` | Inherited documentation. |
| Method | `SetBindings(string, IReadOnlyList<InputBindingDescriptor>)` | Inherited documentation. |

### `GodotKeyboardBinding` {#type-gframework-godot-input-godotkeyboardbinding}

Describes the fields Godot uses to match a configured keyboard action.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotKeyboardBinding(Key Code, MatchMode Mode, KeyModifierMask Modifiers, KeyLocation Location)` | Describes the fields Godot uses to match a configured keyboard action. |
| Property | `Code` | The key value in the selected Godot matching mode. |
| Property | `Location` | The optional left or right location of a physical key. |
| Property | `Mode` | The event field Godot matches. |
| Property | `Modifiers` | The required modifiers, preserving platform-neutral Cmd or Ctrl. |
| Method | `CreateEvent()` | Builds a native action mapping with only the selected matching field populated. Returns: A Godot input event ready to add to an action. |
| Method | `Parse(string code)` | Reads the current match identity or a legacy unmodified logical keycode. Returns: The fields needed to reconstruct the native binding. |
| Method | `ToCode()` | Serializes the match identity for storage and exact binding-conflict detection. Returns: A layout-independent identifier in the Godot adapter's snapshot format. |
| Method | `TryRead(InputEventKey keyEvent, ref GodotKeyboardBinding binding)` | Captures the configured key, following Godot's keycode, physical keycode, then label priority. Returns: Whether the event declares a key Godot can match as an action. |

### `GodotKeyboardBinding.MatchMode` {#type-gframework-godot-input-godotkeyboardbinding-matchmode}

Identifies the key field used to match a native keyboard event.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Label` | Matches the label produced by the active keyboard layout. |
| Field | `Logical` | Matches the layout-dependent keycode. |
| Field | `Physical` | Matches the key's physical position and optional location. |

### `GodotKeyFormatting` {#type-gframework-godot-input-godotkeyformatting}

Godot 键盘按键键帽标签格式化与常用保留/修饰键分类辅助工具。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `FormatKey(Key key, string unboundText)` | 将 Godot 逻辑键码格式化为清晰紧凑的键帽展示文本。 Returns: 适合展示在设置列表或局内快捷键提示中的键帽标签。 |
| Method | `FormatKey(Key key, string unboundText, Func<Key, string> nativeNameResolver)` | 使用可替换的键名解析委托格式化逻辑键码（供无原生宿主环境的单元测试复用）。 Returns: 格式化后的键帽标签。 |
| Method | `FormatKeyCombo(Key key, KeyModifierMask modifiers, string unboundText)` | 将键码与修饰键掩码组合格式化为快捷键展示文本（如 `"Ctrl+Shift+S"`）。 Returns: 格式化后的组合键标签。 |
| Method | `FormatKeyCombo(Key key, KeyModifierMask modifiers, string unboundText, Func<Key, string> nativeNameResolver)` | 使用可替换原生键名解析器格式化组合键标签（便于无原生宿主单元测试）。 Returns: 格式化后的组合键标签。 |
| Method | `FormatMouseButton(MouseButton button, string unboundText)` | 将 Godot 鼠标按键枚举格式化为紧凑提示标签（如 `LMB`、`RMB`、`MMB`）。 Returns: 鼠标按键标签。 |
| Method | `IsModifierKey(Key key)` | 判断指定键码是否为纯修饰键或锁定键（通常不允许单独作为动作主键）。 Returns: 是修饰键或锁定键时返回 `true`。 |
| Method | `IsStandardSystemKey(Key key)` | 判断指定键码是否为常见的系统保留键（如未定义、Escape、Meta、锁键、Print/Pause/Menu）。 Returns: 属于标准系统保留键时返回 `true`。 |

### `IGodotInputMapBackend` {#type-gframework-godot-input-igodotinputmapbackend}

定义 `GodotInputBindingStore` 依赖的最小 `InputMap` 后端能力。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetActionNames()` | 获取当前 `InputMap` 中的动作名。 Returns: 动作名列表；永远不会返回 `null`。 |
| Method | `GetBindings(string actionName)` | 获取指定动作的框架绑定描述集合。 Returns: 框架绑定描述集合；永远不会返回 `null`。 |
| Method | `ResetAction(string actionName)` | 将指定动作恢复为项目默认绑定。 |
| Method | `ResetAll()` | 将所有动作恢复为项目默认绑定。 |
| Method | `SetBindings(string actionName, IReadOnlyList<InputBindingDescriptor> bindings)` | 用给定绑定集合替换动作当前绑定。 |

## `GFramework.Godot.Localization` {#ns-gframework-godot-localization}

### `GodotLocalizationOptions` {#type-gframework-godot-localization-godotlocalizationoptions}

配置 `GodotLocalizationService` 的默认语言、可用语言、映射表、区域文化解析与缺失键回退策略。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AuthoredKeyPrefix` | 获取或设置可选的受控本地化键前缀（例如 `"l10n."`）； 当翻译结果与带该前缀的原键完全相同时视为缺失键并触发回退与告警。 |
| Property | `AvailableLocales` | 获取或设置显式声明的可用 Godot locale 列表；为空时优先从 `GodotLocalizationOptions.LocalizationMap` 推导，否则包含默认 locale。 |
| Property | `DefaultLocale` | 获取或设置默认 Godot locale 标识，默认 `"en"`。 |
| Property | `LocalizationMap` | 获取或设置可选的 `GodotLocalizationOptions.LocalizationMap`；配置后用于将显示名与别名规范化为标准 Godot locale。 |
| Property | `MissingKeyFallbackKey` | 获取或设置缺失或格式化失败时查询的回退文案键（例如 `"l10n.ui.common.unavailable_text"`）。 |
| Property | `OnMissingOrInvalidKey` | 获取或设置缺失或格式非法键被触发时的可选通知回调。 |
| Property | `ResolveCulture` | 获取或设置可选的区域文化解析器；未配置时自动将 `zh_CN`/`en` 及下划线 locale 映射为对应 `CultureInfo`。 |

### `GodotLocalizationService` {#type-gframework-godot-localization-godotlocalizationservice}

统一的 Godot 运行期本地化服务：实现 `ILocalizationService`，负责 locale 规范化、 同步 `TranslationServer`、维护格式化 `CultureInfo`、广播 `GodotLocalizationService.LocaleChanged` 事件并递归解析 `LocalizedMessage`、单复数键与复合格式化参数。

> 同一进程内若使用默认的全局 `GodotTranslationServerBackend.Instance`，应仅由单一应用级服务实例控制语言同步； 需要多套独立语言上下文时请注入隔离的 `IGodotTranslationBackend` 实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLocalizationService(GodotLocalizationOptions options, IGodotTranslationBackend backend, ILogger<GodotLocalizationService> logger)` | 初始化 Godot 运行期本地化服务。 |
| Property | `AvailableLocales` | Inherited documentation. |
| Property | `CurrentCulture` | Inherited documentation. |
| Property | `CurrentLocale` | Inherited documentation. |
| Method | `Get(LocalizedMessage)` | Inherited documentation. |
| Method | `Get(string, object[])` | Inherited documentation. |
| Method | `GetFormatter(string)` | Inherited documentation. |
| Method | `GetPlural(string, string, long, object[])` | Inherited documentation. |
| Method | `GetPluralFromKeys(string singularKey, string pluralKey, long count, object[] arguments)` | 从两个独立的翻译键中选取单数或复数形式，再按当前区域文化解析并格式化文本。 Returns: 所选键的翻译结果。只有一个非空键时使用该键，两个键均为空时返回空字符串。 |
| Method | `NormalizeLocale(string)` | Inherited documentation. |
| Method | `RegisterFormatter(string, ILocalizationFormatter)` | Inherited documentation. |
| Method | `SetLocale(string)` | Inherited documentation. |
| Method | `TryGet(string, ref string)` | Inherited documentation. |
| Event | `LocaleChanged` | Inherited documentation. |

### `GodotLocalizationService.LocalizationFormatProvider` {#type-gframework-godot-localization-godotlocalizationservice-localizationformatprovider}

将 `ILocalizationFormatter` 集合桥接到 `string.Format(IFormatProvider, string, object[])` 的自定义格式提供器，使 `{0:compact}`、`{0:if:...}` 与 `{0:plural:...}` 在保持标准数字/日期格式符兼容的同时生效。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationFormatProvider(CultureInfo, Dictionary<string, ILocalizationFormatter>)` | 将 `ILocalizationFormatter` 集合桥接到 `string.Format(IFormatProvider, string, object[])` 的自定义格式提供器，使 `{0:compact}`、`{0:if:...}` 与 `{0:plural:...}` 在保持标准数字/日期格式符兼容的同时生效。 |
| Method | `Format(string, object, IFormatProvider)` | Inherited documentation. |
| Method | `GetFormat(Type)` | Inherited documentation. |

### `GodotLocalizedControlBinder` {#type-gframework-godot-localization-godotlocalizedcontrolbinder}

将 Godot UI 控件（`Label`、`Button`、`RichTextLabel` 等） 或任意文本应用目标绑定到本地化键或 `LocalizedMessage`， 在语言切换（`ILocalizationService.LocaleChanged`）时自动刷新并在控件失效或离树时清理绑定。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLocalizedControlBinder(ILocalizationService localization)` | 使用指定本地化服务初始化控件本地化绑定器并订阅语言变更事件。 |
| Property | `BindingCount` | 获取当前仍在追踪中的绑定条目数量。 |
| Method | `BindButton(Button button, Func<LocalizedMessage> messageProvider)` | 将 `Button` 绑定到结构化本地化消息并在离树时自动解绑。 |
| Method | `BindButton(Button button, string key, Func<object[]> argumentsProvider)` | 将 `Button` 绑定到本地化键并在离树时自动解绑。 |
| Method | `BindControl(Control control, string key, Func<object[]> argumentsProvider)` | 按具体控件类型将受支持的 Godot 控件（`Label`、`Button`、 `RichTextLabel` 或 `LinkButton`）绑定到本地化键。 |
| Method | `BindCustom(object target, string key, Action<string> applyText, Func<object[]> argumentsProvider, Func<bool> isAlive)` | 将任意目标对象绑定到指定本地化键与文本写入委托，并立即应用一次当前语言文本。 |
| Method | `BindLabel(Label label, Func<LocalizedMessage> messageProvider)` | 将 `Label` 绑定到结构化本地化消息并在离树时自动解绑。 |
| Method | `BindLabel(Label label, string key, Func<object[]> argumentsProvider)` | 将 `Label` 绑定到本地化键并在离树时自动解绑。 |
| Method | `BindMessage(object target, Func<LocalizedMessage> messageProvider, Action<string> applyText, Func<bool> isAlive)` | 将任意目标对象绑定到动态 `LocalizedMessage` 提供器，并立即应用一次当前语言文本。 |
| Method | `BindRichTextLabel(RichTextLabel label, Func<LocalizedMessage> messageProvider)` | 将 `RichTextLabel` 绑定到结构化本地化消息并在离树时自动解绑。 |
| Method | `BindRichTextLabel(RichTextLabel label, string key, Func<object[]> argumentsProvider)` | 将 `RichTextLabel` 绑定到本地化键并在离树时自动解绑。 |
| Method | `Clear()` | 清空所有已注册的控件本地化绑定。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `RefreshAll()` | 按注册顺序刷新全部存活绑定，并自动摘除已失效的目标条目。 Returns: 本次成功刷新文本的存活绑定数量。 |
| Method | `Unbind(object target)` | 解除指定目标对象的本地化绑定。 Returns: 存在并成功移除时返回 `true`；否则返回 `false`。 |

### `GodotTranslationServerBackend` {#type-gframework-godot-localization-godottranslationserverbackend}

基于 Godot 原生 `TranslationServer` 的默认翻译后端实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Instance` | 获取无状态的默认单例实例。 |
| Method | `GetLocale()` | Inherited documentation. |
| Method | `SetLocale(string)` | Inherited documentation. |
| Method | `Translate(string)` | Inherited documentation. |
| Method | `TranslatePlural(string, string, int)` | Inherited documentation. |

### `IGodotTranslationBackend` {#type-gframework-godot-localization-igodottranslationbackend}

抽象 `GodotLocalizationService` 依赖的最小翻译服务后端， 以便在无原生 Godot 引擎的单元测试中验证语言切换、单复数解析、格式化与缺失键回退逻辑。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetLocale()` | 获取底层翻译服务器当前生效的 locale 标识。 Returns: 当前 locale 标识。 |
| Method | `SetLocale(string locale)` | 设置底层翻译服务器的活动 locale 标识。 |
| Method | `Translate(string key)` | 根据本地化键查询当前语言对应的翻译文本模板。 Returns: 翻译后的文本；未命中时通常返回原键。 |
| Method | `TranslatePlural(string singularKey, string pluralKey, int count)` | 根据单数键、复数键与数量查询底层翻译服务器的单复数翻译文本模板。 Returns: 翻译后的文本；若底层未注册复数条目则通常返回原键。 |

## `GFramework.Godot.Logging` {#ns-gframework-godot-logging}

### `GodotLog` {#type-gframework-godot-logging-godotlog}

Static Godot logging composition entry with auto-discovered configuration and deferred provider materialization.

> `GodotLog` owns the `GodotLogProvider` and the configuration source (appsettings.json discovery plus hot reload). DI hosts attach the provider to their own standard logger factory, for example `LoggerFactory.Create(builder => builder.AddProvider(GodotLog.Provider))`, and pass that factory to the architecture; non-DI hosts can call `GodotLog.CreateLogger(string)` directly.
> There is deliberately no process-level default-provider override: two architecture instances must not pollute each other's logs, so every host composes its own factory. The provider resolves settings lazily, which keeps `GodotLog.Configure(Action<GodotLoggerOptions>)` usable until the first log call even when loggers were created earlier.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ConfigurationPath` | Gets the discovered configuration file path, if any, without materializing the global configuration source. |
| Property | `Provider` | Gets the Godot `ILoggerProvider` that renders standard log calls to Godot's output APIs. |
| Method | `Configure(Action<GodotLoggerOptions> configure)` | Applies imperative option overrides until logging settings are first read, including after logger creation. |
| Method | `CreateLogger(string category)` | Creates a standard logger for the specified category without materializing the configuration source. Returns: A standard logger rendering through the Godot provider. |
| Method | `CreateLogger<T>()` | Creates a standard logger for the specified type without materializing the configuration source. Returns: A standard logger rendering through the Godot provider. |
| Method | `Shutdown()` | Stops the file watcher owned by the materialized configuration source and disposes the provider, if materialized. |

### `GodotLogAppender` {#type-gframework-godot-logging-godotlogappender}

Writes Core `LogEntry` instances to the Godot output APIs.

> This appender is the Godot-specific edge of the Core appender pipeline. It keeps formatting, color selection, and Godot debugger routing in the host package while remaining composable with Core `ILogAppender` features such as filters and async appenders. The appender does not own unmanaged resources; `GodotLogAppender.Flush()` and `GodotLogAppender.Dispose()` are therefore no-op lifecycle hooks that satisfy the shared appender contract.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLogAppender()` | Initializes a Godot appender with default Godot logger options. |
| Constructor | `GodotLogAppender(Func<GodotLoggerOptions> optionsProvider)` | Initializes a Godot appender with a dynamic options provider. |
| Constructor | `GodotLogAppender(GodotLoggerOptions options)` | Initializes a Godot appender with fixed Godot logger options. |
| Method | `Append(LogEntry entry)` | Appends one Core log entry to Godot's console and debugger output. |
| Method | `Dispose()` | Releases appender resources. |
| Method | `EscapeBbCode(string text)` | Escapes BBCode square brackets so untrusted log content cannot inject or corrupt Godot rich-text tags. Returns: The escaped string with `[` replaced by `[lb]` and `]` replaced by `[rb]`, or `string.Empty` when `text` is `null`. |
| Method | `Flush()` | Completes pending writes. |
| Method | `FormatProperties(IReadOnlyDictionary<string, object> properties)` | Formats structured properties for the `{properties}` template placeholder. Returns: A leading separator plus formatted properties, or an empty string when no valid properties exist. |
| Method | `Render(LogEntry entry)` | Renders a Core log entry without writing it to Godot. Returns: The line that would be sent to the selected Godot output API. |

### `GodotLogConfigurationSource` {#type-gframework-godot-logging-godotlogconfigurationsource}

Owns discovery, loading, hot reload, and publication of the current Godot logger settings snapshot.

> Construction follows a fixed lifecycle: discover the configuration path, perform an initial strict load, then subscribe a `FileSystemWatcher` when a concrete file exists. `GodotLogConfigurationSource.CurrentSettings` is published through `Volatile` so cached loggers can read a last-good immutable snapshot without locking. Hot reload keeps the previous settings when a transient parse or file-system error occurs.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLogConfigurationSource(Action<GodotLoggerOptions> configure)` | Initializes the configuration source and starts watching the discovered file when one is available. |
| Property | `ConfigurationPath` | Gets the discovered configuration file path, or null when no supported location contains a file. |
| Property | `CurrentSettings` | Gets the last successfully loaded settings snapshot. |
| Method | `CloneOptions(GodotLoggerOptions options)` | Creates a mutable options copy before user overrides are applied. Returns: A normalized mutable copy. |
| Method | `CopyLoggerLevels(GodotLoggerSettings settings)` | Copies category log level overrides into an ordinal dictionary. Returns: A copy that preserves exact and prefix matching semantics. |
| Method | `CreateWatcher(string configurationPath)` | Creates the watcher that drives hot reload for the discovered configuration file. Returns: A configured watcher, or null when no stable directory and file name can be resolved. |
| Method | `Dispose()` | Stops the file watcher before the source is abandoned. |
| Method | `LoadSettings()` | Loads settings from disk or defaults, then applies imperative overrides. Returns: The settings snapshot to publish. |
| Method | `LoadSettingsWithRetry()` | Loads settings with short retry/backoff for startup races with file writers or deployment tools. Returns: The loaded settings snapshot. |
| Method | `Reload(bool throwOnError)` | Reloads settings and publishes them when loading succeeds. |

### `GodotLoggerMode` {#type-gframework-godot-logging-godotloggermode}

Selects the Godot logger output behavior.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Debug` | Uses rich BBCode console output and mirrors warnings/errors to the Godot debugger panel. |
| Field | `Release` | Uses plain console output without rich text or debugger panel mirroring. |

### `GodotLoggerOptions` {#type-gframework-godot-logging-godotloggeroptions}

Godot logger formatting and routing options.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Colors` | Gets or sets Godot named colors by log level. |
| Property | `DebugMinLevel` | Gets or sets the minimum level used by `GodotLoggerMode.Debug`. |
| Property | `DebugOutputTemplate` | Gets or sets the BBCode-capable template used by `GodotLoggerMode.Debug`. |
| Property | `Mode` | Gets or sets the output mode. |
| Property | `ReleaseMinLevel` | Gets or sets the minimum level used by `GodotLoggerMode.Release`. |
| Property | `ReleaseOutputTemplate` | Gets or sets the plain text template used by `GodotLoggerMode.Release`. |
| Method | `CreateNormalizedCopy()` | Creates a copy that replaces missing templates or color mappings with safe defaults. Returns: A normalized copy suitable for runtime rendering. |
| Method | `ForMinimumLevel(LogLevel minLevel)` | Creates options that preserve the fixed-format Godot logger defaults for a fixed minimum level. Returns: Options equivalent to the previous fixed-format logger behavior. |
| Method | `GetColor(LogLevel level)` | Returns the configured color for the specified level. Returns: The Godot named color. |
| Method | `GetEffectiveMinLevel()` | Gets the active minimum level for the current `GodotLoggerOptions.Mode`. Returns: `GodotLoggerOptions.DebugMinLevel` when `GodotLoggerOptions.Mode` is `GodotLoggerMode.Debug`; otherwise `GodotLoggerOptions.ReleaseMinLevel`. |
| Method | `WithMinimumLevelFloor(LogLevel minLevel)` | Creates a copy whose debug and release floors are at least `minLevel`. Returns: A normalized copy with stricter or equal mode-specific minimum levels. |

### `GodotLoggerSettings` {#type-gframework-godot-logging-godotloggersettings}

Represents one immutable Godot logger configuration snapshot.

> A snapshot combines mode-specific `GodotLoggerSettings.Options`, an optional default log level, and category overrides. Category matching is ordinal and deterministic: exact matches win first, then the longest dotted prefix such as `Game.Services` for `Game.Services.Inventory`, and finally `GodotLoggerSettings.DefaultLogLevel` is used when present.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLoggerSettings(GodotLoggerOptions options, LogLevel? defaultLogLevel, IReadOnlyDictionary<string, LogLevel> loggerLevels)` | Represents one immutable Godot logger configuration snapshot. |
| Property | `Default` | Gets the default settings snapshot used when no configuration file is available. |
| Property | `DefaultLogLevel` | Gets the optional fallback minimum level for categories without exact or prefix overrides. |
| Property | `LoggerLevels` | Gets exact and dotted-prefix category level overrides. |
| Property | `Options` | Gets normalized rendering and mode options for this snapshot. |
| Method | `FromOptions(GodotLoggerOptions options)` | Creates a settings snapshot from options without any category overrides. Returns: A settings snapshot that relies only on the option-level minimum level. |
| Method | `GetConfiguredMinLevel(string categoryName)` | Finds the configured category level using exact match, longest dotted-prefix match, then default fallback. Returns: The configured level, or null when no default or override applies. |
| Method | `GetEffectiveMinLevel(string categoryName, LogLevel providerMinLevel)` | Calculates the effective minimum level for a category. Returns: The strictest level selected from options, provider floor, and category configuration. |
| Method | `Max(LogLevel left, LogLevel right)` | Returns the stricter of two log levels. Returns: The level with the higher severity ordering. |

### `GodotLoggerSettingsLoader` {#type-gframework-godot-logging-godotloggersettingsloader}

Discovers and parses Godot logging configuration documents.

> The loader treats JSON as external input: enum values are validated, nullable serializer output is normalized, and unsupported values produce clear exceptions before a settings snapshot reaches runtime log rendering.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `DiscoverConfigurationPath(string environmentPath, string processPath, Func<string, string> projectPathResolver)` | Finds the first supported configuration file location. Returns: The first existing configuration path, or null when none exists. |
| Method | `LoadFromJsonFile(string filePath)` | Loads a settings snapshot from a JSON file. Returns: The parsed and normalized settings snapshot. |
| Method | `LoadFromJsonString(string json)` | Parses a settings snapshot from a JSON string. Returns: The parsed and normalized settings snapshot. |
| Field | `ConfigEnvironmentVariableName` | Names the environment variable that can point to an explicit Godot logging configuration file. |

### `GodotLogProvider` {#type-gframework-godot-logging-godotlogprovider}

标准 Microsoft.Extensions.Logging provider，把标准日志调用渲染到 Godot 输出 API。

> provider 按类别缓存 `ILogger` 实例；每条日志先经过 `GodotLoggerSettings` 的类别级别（精确匹配、点号前缀匹配、默认级别合并取严）门禁，再由共享的 `GodotLogAppender` 按当前模式（Debug/Release）、模板与颜色渲染， 通过 GD.PrintRich/GD.Print/GD.PushError/GD.PushWarning 输出。
> 宿主通过 `LoggerFactory.Create(builder => builder.AddProvider(provider))` 挂接； 非依赖注入宿主可直接调用 `GodotLogProvider.CreateLogger(string)`。注意：宿主工厂自身的过滤规则 （例如默认 Information 下限）叠加在本 provider 的类别门禁之上。
> 生命周期：provider 由标准 `ILoggerFactory` 拥有并在工厂释放时调用 `GodotLogProvider.Dispose()`。释放后不再创建新记录器；已存在的记录器实例继续以最后一次发布的 设置快照输出，因此共享宿主在关闭时不会因为残余日志调用而抛出异常。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLogProvider()` | Initializes a provider with the default settings snapshot. |
| Constructor | `GodotLogProvider(Func<GodotLoggerSettings> settingsProvider)` | Initializes a provider with a dynamic settings provider. |
| Constructor | `GodotLogProvider(GodotLoggerOptions options)` | Initializes a provider with fixed Godot logger options. |
| Property | `MinLevel` | Gets or sets the provider-level minimum level floor. |
| Method | `Append(LogEntry entry)` | Appends one rendered log entry to Godot's console and debugger output. |
| Method | `CreateLogger(string)` | Inherited documentation. |
| Method | `Dispose()` | Releases the provider and stops creating new loggers. |
| Method | `GetEffectiveMinLevel(string categoryName)` | Calculates the effective minimum level for a category from the current settings snapshot. Returns: The strictest level selected from options, provider floor, and category configuration. |
| Method | `NormalizeProperties(IEnumerable<KeyValuePair<string, object>> properties)` | Normalizes caller-provided structured properties for rendering. Returns: A dictionary with blank keys removed and valid keys trimmed, or null when no valid property exists. |
| Field | `_appender` | 共享的输出 appender，按当前设置快照渲染每条日志。 |
| Field | `_disposed` | 是否已释放；仅阻止新的记录器创建，不影响既有记录器输出。 |
| Field | `_loggers` | 按类别缓存的记录器；同一类别复用同一实例以观察热重载后的设置。 |
| Field | `_settingsProvider` | 提供最新设置快照的访问器；读取是线程安全的。 |

### `GodotLogProvider.GodotLogger` {#type-gframework-godot-logging-godotlogprovider-godotlogger}

标准 `ILogger` 实现，把一次标准日志调用转换为 `LogEntry` 并交给 provider 渲染。

> 记录器实例由 provider 按类别缓存，因此级别检查与渲染都通过 provider 读取最新设置快照， 热重载后无需重建记录器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLogger(string categoryName, GodotLogProvider provider)` | 标准 `ILogger` 实现，把一次标准日志调用转换为 `LogEntry` 并交给 provider 渲染。 |
| Method | `BeginScope<T>(TMethod)` | Inherited documentation. |
| Method | `IsEnabled(LogLevel)` | Inherited documentation. |
| Method | `Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)` | Converts one standard log call into a `LogEntry` and pushes it to the provider. |

### `GodotLogRenderContext` {#type-gframework-godot-logging-godotlogrendercontext}

Carries the already-resolved values that `GodotLogTemplate` needs to render one log line.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLogRenderContext(DateTime Timestamp, LogLevel Level, string Category, string Message, string Color, string Properties, bool EscapeBbCode)` | Carries the already-resolved values that `GodotLogTemplate` needs to render one log line. |
| Property | `Category` | The source logger category name. |
| Property | `Color` | The Godot BBCode color name resolved for `Level`. |
| Property | `EscapeBbCode` | When `true`, escapes BBCode brackets in formatted category text after alignment/abbreviation so truncated categories cannot break `GD.PrintRich` markup. |
| Property | `Level` | The severity level used for filtering, formatting, and Godot debug routing. |
| Property | `Message` | The formatted log message body. |
| Property | `Properties` | The preformatted structured property suffix, or an empty string when none exist. |
| Property | `Timestamp` | The UTC timestamp assigned to the log entry. |

### `GodotLogTemplate` {#type-gframework-godot-logging-godotlogtemplate}

Parses and renders Godot logger output templates.

> Supported placeholders include `{timestamp}`, `{timestamp:format}`, `{level}`, `{level:u3}`, `{level:l3}`, `{level:padded}`, `{category}`, `{category:lN}`, `{category:rN}`, `{color}`, `{message}`, and `{properties}`. Unknown placeholders are rendered back as `{key}` so configuration mistakes stay visible instead of silently deleting text. Parsed templates and category formatting results use bounded concurrent caches to avoid unbounded growth across hot reloads or dynamic category names.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AbbreviateCategory(string category, int maxLength)` | Abbreviates dotted category names to fit a target width. Returns: The category shortened by initials, dropped prefixes, or final-segment truncation. |
| Method | `CreateCategorySegment(string format)` | Creates the render delegate for a category placeholder. Returns: A delegate that appends the category with optional abbreviation and padding. |
| Method | `CreateLevelSegment(string format)` | Creates the render delegate for a level placeholder. Returns: A delegate that appends the formatted level. |
| Method | `CreateSegment(string key)` | Creates the render delegate for one placeholder key. Returns: A delegate that appends the placeholder value. |
| Method | `CreateTimestampSegment(string format)` | Creates the render delegate for a timestamp placeholder. Returns: A delegate that appends the formatted timestamp using invariant culture. |
| Method | `GetFormattedCategory(string category, string format, int width, bool padLeft)` | Formats and caches one category for a category alignment segment. Returns: The abbreviated and padded category string. |
| Method | `Parse(string template)` | Parses or retrieves a cached template. Returns: An immutable parsed template. |
| Method | `ParseCore(string template)` | Converts template text into literal and placeholder render segments. Returns: The render segments and total literal length used to size the output builder. |
| Method | `Render(GodotLogRenderContext context)` | Renders the template against a concrete log context. Returns: The rendered Godot log line. |
| Method | `ToPaddedLevel(LogLevel level)` | Converts a level to the fixed-width historical Godot logger label. Returns: A padded level label, or `object.ToString()` output for undefined enum values. |
| Method | `ToShortLevel(LogLevel level, bool upper)` | Converts a level to its three-character form. Returns: A three-character level label, or `unk` for undefined or `LogLevel.None` values. |
| Field | `_categoryCache` | Caches formatted category names for this template instance. |
| Field | `Cache` | Caches parsed template instances by the raw template text. |

## `GFramework.Godot.Pause` {#ns-gframework-godot-pause}

### `GodotPauseHandler` {#type-gframework-godot-pause-godotpausehandler}

Godot 引擎的暂停处理器，响应暂停栈状态变化并控制 `SceneTree.Paused`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotPauseHandler(SceneTree tree)` | 创建 Godot 暂停处理器。 |
| Constructor | `GodotPauseHandler(SceneTree tree, ILogger<GodotPauseHandler> logger)` | Godot 引擎的暂停处理器，响应暂停栈状态变化并控制 `SceneTree.Paused`。 |
| Property | `Priority` | 处理器优先级 |
| Method | `OnPauseStateChanged(PauseGroup group, bool isPaused)` | 当暂停状态变化时调用 |

## `GFramework.Godot.Pool` {#ns-gframework-godot-pool}

### `AbstractNodePoolSystem<TKey, TNode>` {#type-gframework-godot-pool-abstractnodepoolsystem-2}

抽象节点对象池系统，用于管理Godot节点类型的对象池

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Create(TKey key)` | 创建新节点实例的重写方法 Returns: 创建的新节点实例 |
| Method | `LoadScene(TKey key)` | 加载场景的抽象方法 Returns: 加载的PackedScene对象 |

### `IPoolableNode` {#type-gframework-godot-pool-ipoolablenode}

可池化节点接口，继承自IPoolableObject接口 用于定义可以被对象池管理的Godot节点类型

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AsNode()` | 将当前对象转换为Node类型 Returns: 返回当前对象对应的Node实例 |

## `GFramework.Godot.Rendering` {#ns-gframework-godot-rendering}

### `GodotMsaaProbe` {#type-gframework-godot-rendering-godotmsaaprobe}

MSAA 抗锯齿等级兼容性探针与安全回退工具：根据渲染后端（如 `gl_compatibility` 与 `forward_plus`）及无头模式 推导安全可用的 `Msaa` 等级，避免不兼容驱动上离屏帧缓冲报错或黑屏。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ApplySafeMsaa(Viewport viewport, Msaa requested2D, Msaa requested3D)` | 检测当前运行环境的渲染后端并安全应用 MSAA 等级到目标视口。 Returns: 实际应用后的 (2D, 3D) MSAA 等级。 |
| Method | `ResolveSafeMsaa(Msaa requested, string renderingMethod, bool isHeadless)` | 根据请求的 MSAA 等级、渲染后端名称与无头模式推导安全回退后的 MSAA 等级（纯托管静态方法，便于单元测试）。 Returns: 安全可用的 MSAA 等级。 |

### `GodotShaderPrewarmer` {#type-gframework-godot-rendering-godotshaderprewarmer}

着色器管线预热节点：在加载画面期间将一组 `ShaderMaterial` 分批挂载到极小不可见离屏四边形上绘制若干帧， 提前触发 GPU 着色器编译，消除首战首次触发特效时的卡顿尖峰。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CompletedCount` | 获取已完成预热的材质数量。 |
| Property | `IsRunning` | 获取当前预热是否正在进行。 |
| Property | `TotalCount` | 获取本次预热队列的材质总数。 |
| Method | `_EnterTree()` | Inherited documentation. |
| Method | `_ExitTree()` | Inherited documentation. |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `StartPrewarm(IEnumerable<Material> materials, int framesPerMaterial)` | 启动一批材质的逐帧 GPU 预热。 |
| Event | `PrewarmCompleted` | 当队列内全部材质完成预热时触发。 |
| Event | `ProgressChanged` | 当单个材质完成预热时触发。 |

### `GodotShaderPrewarmer.MethodName` {#type-gframework-godot-rendering-godotshaderprewarmer-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `AdvancePrewarmStepDeferred` | Cached name for the 'AdvancePrewarmStepDeferred' method. |
| Field | `AttachQuadDeferred` | Cached name for the 'AttachQuadDeferred' method. |
| Field | `EnsurePostDrawSubscribed` | Cached name for the 'EnsurePostDrawSubscribed' method. |
| Field | `EnsureQuadAndApplyCurrentMaterial` | Cached name for the 'EnsureQuadAndApplyCurrentMaterial' method. |
| Field | `OnFramePostDraw` | Cached name for the 'OnFramePostDraw' method. |
| Field | `StopPrewarmSubscription` | Cached name for the 'StopPrewarmSubscription' method. |

### `GodotShaderPrewarmer.PropertyName` {#type-gframework-godot-rendering-godotshaderprewarmer-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_currentIndex` | Cached name for the '_currentIndex' field. |
| Field | `_framesOnCurrent` | Cached name for the '_framesOnCurrent' field. |
| Field | `_framesPerMaterial` | Cached name for the '_framesPerMaterial' field. |
| Field | `_quad` | Cached name for the '_quad' field. |
| Field | `_quadAttachScheduled` | Cached name for the '_quadAttachScheduled' field. |
| Field | `_running` | Cached name for the '_running' field. |
| Field | `_stepScheduled` | Cached name for the '_stepScheduled' field. |
| Field | `_subscribedPostDraw` | Cached name for the '_subscribedPostDraw' field. |
| Field | `CompletedCount` | Cached name for the 'CompletedCount' property. |
| Field | `IsRunning` | Cached name for the 'IsRunning' property. |
| Field | `TotalCount` | Cached name for the 'TotalCount' property. |

### `GodotShaderPrewarmer.SignalName` {#type-gframework-godot-rendering-godotshaderprewarmer-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotSubViewportResolution` {#type-gframework-godot-rendering-godotsubviewportresolution}

为手动管理渲染大小的 `SubViewport` 同步逻辑坐标和渲染像素尺寸。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CalculateSizes(Vector2 logicalSize, Vector2 stretchScale, int minPixels, int maxPixels)` | 计算保持逻辑坐标所需的覆盖尺寸及经拉伸后应分配的整数像素尺寸。 Returns: 逻辑与物理尺寸。布局尚未产生有效尺寸或比例不可用时返回空值。 |
| Method | `Sync(Control host, SubViewport viewport, int minPixels, int maxPixels)` | 按宿主控件的布局大小和所在视口的拉伸比例同步子视口分辨率。 |

### `ShaderPrewarmProgressEventArgs` {#type-gframework-godot-rendering-shaderprewarmprogresseventargs}

着色器管线预热进度变更事件参数。

> 初始化着色器预热进度事件参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ShaderPrewarmProgressEventArgs(int completed, int total)` | 着色器管线预热进度变更事件参数。 |
| Property | `Completed` | 获取已完成预热的材质数量。 |
| Property | `Total` | 获取本次预热队列的材质总数。 |

### `SubViewportBakeGate` {#type-gframework-godot-rendering-subviewportbakegate}

纯托管离屏 `SubViewport` 烘焙帧门控状态机： 在触发一次烘焙请求后连续允许指定预热帧渲染，随后自动转入就绪/休眠状态，避免静态子视口每帧重复重绘。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SubViewportBakeGate(int requiredFrames)` | 初始化子视口烘焙门控。 |
| Property | `IsReady` | 获取本次烘焙是否已渲染足够帧并进入就绪态。 |
| Property | `RemainingFrames` | 获取当前剩余待烘焙帧数。 |
| Property | `ShouldRenderThisFrame` | 获取当前帧是否仍需要触发子视口渲染。 |
| Method | `ApplyTo(SubViewport viewport)` | 将门控状态直接同步到指定 `SubViewport` 的更新模式。 |
| Method | `OnFrameRendered()` | 在每次渲染帧推进后调用，递减剩余帧数并在归零时标记就绪。 Returns: 若本帧刚完成烘焙转入就绪态返回 `true`。 |
| Method | `RequestBake(int? framesOverride)` | 请求重新烘焙子视口（清除就绪状态并重置剩余帧数）。 |
| Method | `Reset()` | 重置门控回未烘焙状态。 |

### `ThrottledSubViewportController` {#type-gframework-godot-rendering-throttledsubviewportcontroller}

纯托管节流 `SubViewport` 刷新控制器：以目标刷新率（如 15/30 Hz）与按需脏标控制子视口重绘频率， 在不可见或暂停时自动停止刷新以节省离屏渲染开销。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ThrottledSubViewportController(double targetFps)` | 以目标刷新率初始化节流子视口控制器。 |
| Property | `IsPaused` | 获取或设置是否暂停子视口刷新（例如所在面板隐藏或窗口失焦时）。 |
| Property | `TargetIntervalSeconds` | 获取当前目标刷新间隔（秒）。 |
| Method | `MarkDirty()` | 标记内容已变化，强制在下次非暂停帧立即触发一次刷新。 |
| Method | `SetTargetFps(double targetFps)` | 更新目标刷新帧率（Hz）。 |
| Method | `Step(double deltaSeconds)` | 按帧时间推进节流计时器并返回本帧是否应刷新子视口。 Returns: 需要刷新时返回 `true`。 |
| Method | `UpdateViewport(SubViewport viewport, double deltaSeconds)` | 推进一步并同步更新指定 `SubViewport` 的 `SubViewport.RenderTargetUpdateMode`。 Returns: 本帧触发了刷新返回 `true`。 |

## `GFramework.Godot.Scene` {#ns-gframework-godot-scene}

### `ControlSceneBehavior` {#type-gframework-godot-scene-controlscenebehavior}

Control 场景行为类，用于管理 UI 场景节点的生命周期。 适用于基于 Control 的 UI 场景元素。

> 初始化 ControlSceneBehavior 实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ControlSceneBehavior(Control owner, string key)` | Control 场景行为类，用于管理 UI 场景节点的生命周期。 适用于基于 Control 的 UI 场景元素。 |

### `GenericSceneBehavior` {#type-gframework-godot-scene-genericscenebehavior}

通用场景行为类，用于管理任意 Node 类型场景节点的生命周期。 当场景节点不属于 Node2D、Node3D 或 Control 时使用此类。

> 初始化 GenericSceneBehavior 实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GenericSceneBehavior(Node owner, string key)` | 通用场景行为类，用于管理任意 Node 类型场景节点的生命周期。 当场景节点不属于 Node2D、Node3D 或 Control 时使用此类。 |

### `GodotSceneFactory` {#type-gframework-godot-scene-godotscenefactory}

Creates native scenes from an explicitly injected registry, reclaiming failed instances.

> Creates a factory usable with standard DI or direct composition.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSceneFactory(IGodotSceneRegistry registry, ILogger<GodotSceneFactory> logger)` | Creates native scenes from an explicitly injected registry, reclaiming failed instances. |
| Constructor | `GodotSceneFactory(ILogger<GodotSceneFactory> logger)` | 初始化一个拥有独立默认 `GodotSceneRegistry` 的场景工厂， 适用于仅调用 `GodotSceneFactory.Create<T>(PackedScene, string, Action<TMethod>)` 辅助方法的宿主工厂。 |
| Method | `Create(string)` | Inherited documentation. |
| Method | `Create<TNode>(PackedScene scene, string sceneKey, Action<TNode> bind)` | Creates a typed native scene and binds its dependencies before the scene is mounted. Returns: The scene behavior that takes ownership of the configured root. |
| Method | `CreateCore(PackedScene, string, Action<Node>)` | Owns the detached root until an initialized scene behavior is returned. |
| Method | `ValidateAndBindTypedRoot<TNode>(Node node, string sceneKey, PackedScene scene, Action<TNode> bind)` | 校验实例化后的场景根节点类型、调用可选绑定回调并验证根节点仍处于存活、未入删除队列且未挂载的游离状态。 |

### `GodotSceneRegistry` {#type-gframework-godot-scene-godotsceneregistry}

Godot 场景注册表，使用字符串键保存 `PackedScene` 资源， 并可选关联强类型根节点绑定回调以供 `GodotSceneFactory` 在挂载前校验与注入依赖。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSceneRegistry()` | Godot 场景注册表，使用字符串键保存 `PackedScene` 资源， 并可选关联强类型根节点绑定回调以供 `GodotSceneFactory` 在挂载前校验与注入依赖。 |
| Method | `RegisterGodotScene<TNode>(string sceneKey, PackedScene scene, Action<TNode> bind)` | 注册一个期望根节点类型为 `TNode` 的 Godot 场景资源与可选挂载前绑定回调。 Returns: 当前注册表实例，支持链式调用。 |
| Method | `Registry(string, PackedScene)` | Inherited documentation. |
| Method | `TryGetTypedBinder(string sceneKey, PackedScene scene, ref Action<Node, string> binder)` | 尝试获取与指定场景键及资源实例匹配的强类型根节点绑定器。 Returns: 存在与该资源匹配的绑定器时返回 `true`。 |
| Method | `Unregister(string key)` | 从注册表中注销指定场景键，并同步清理关联的强类型根节点绑定回调以释放场景与闭包引用。 Returns: 成功移除注册项时返回 `true`；否则返回 `false`。 |

### `GodotSceneTransitionCurtain` {#type-gframework-godot-scene-godotscenetransitioncurtain}

标准转场遮罩。子类提供遮罩控件、进度渲染和可选提示内容。

> 在 Godot 主线程串行调用。子类在入树后初始化控件，成功闭幕后须揭幕；离树时调用基类清理。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSceneTransitionCurtain()` | 初始化标准转场遮罩，默认启用 `ProcessModeEnum.Always` 以保证场景树暂停期间仍可安全过渡。 |
| Property | `CloseSeconds` | 闭幕时间。 |
| Property | `Curtain` | 拦截输入的全屏控件。 |
| Property | `HoldSeconds` | 提示可跳过停留时间。 |
| Property | `OpenSeconds` | 开幕时间。 |
| Property | `ReducedMotion` | 是否启用无障碍减少动态模式；启用时直接跳至起止进度而跳过补间动画与提示停留。 |
| Property | `ShaderProgressParameter` | 可选的着色器进度参数名；非空且 `GodotSceneTransitionCurtain.Curtain` 挂载 `ShaderMaterial` 时由默认 `GodotSceneTransitionCurtain.SetProgress(float)` 自动写入。 |
| Property | `TipLayer` | 可选的提示卡片。 |
| Method | `_ExitTree()` | Inherited documentation. |
| Method | `_Input(InputEvent)` | Inherited documentation. |
| Method | `CloseAsync(CancellationToken)` | Inherited documentation. |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `HideImmediately()` | 停止动画并解除输入拦截。 |
| Method | `OpenAsync(CancellationToken)` | Inherited documentation. |
| Method | `PrepareTransition()` | 准备下一次遮罩，返回是否展示提示。 Returns: 本次是否启用提示层。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SetProgress(float progress)` | 更新遮罩进度，0 表示透明，1 表示完全遮挡。 |
| Method | `ShowPreview(bool showTip)` | 在静止满幕状态下展示转场与可选提示层（供自动化截图或视觉检查使用，不启动过渡动画）。 |

### `GodotSceneTransitionCurtain.MethodName` {#type-gframework-godot-scene-godotscenetransitioncurtain-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `_Input` | Cached name for the '_Input' method. |
| Field | `HideImmediately` | Cached name for the 'HideImmediately' method. |
| Field | `PrepareTransition` | Cached name for the 'PrepareTransition' method. |
| Field | `ResolveShaderProgressParameterName` | Cached name for the 'ResolveShaderProgressParameterName' method. |
| Field | `SetAlpha` | Cached name for the 'SetAlpha' method. |
| Field | `SetProgress` | Cached name for the 'SetProgress' method. |
| Field | `ShowPreview` | Cached name for the 'ShowPreview' method. |

### `GodotSceneTransitionCurtain.PropertyName` {#type-gframework-godot-scene-godotscenetransitioncurtain-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_active` | Cached name for the '_active' field. |
| Field | `_cachedShaderProgressParameter` | Cached name for the '_cachedShaderProgressParameter' field. |
| Field | `_cachedShaderProgressParameterName` | Cached name for the '_cachedShaderProgressParameterName' field. |
| Field | `_showTip` | Cached name for the '_showTip' field. |
| Field | `_skip` | Cached name for the '_skip' field. |
| Field | `CloseSeconds` | Cached name for the 'CloseSeconds' property. |
| Field | `Curtain` | Cached name for the 'Curtain' property. |
| Field | `HoldSeconds` | Cached name for the 'HoldSeconds' property. |
| Field | `OpenSeconds` | Cached name for the 'OpenSeconds' property. |
| Field | `ReducedMotion` | Cached name for the 'ReducedMotion' property. |
| Field | `ShaderProgressParameter` | Cached name for the 'ShaderProgressParameter' property. |
| Field | `TipLayer` | Cached name for the 'TipLayer' property. |

### `GodotSceneTransitionCurtain.SignalName` {#type-gframework-godot-scene-godotscenetransitioncurtain-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotSplashOverlay` {#type-gframework-godot-scene-godotsplashoverlay}

通用全屏启动开屏覆盖层：在独立高优先级 `CanvasLayer` 上串行播放多张自定义幻灯片， 统一处理全屏底色防闪烁遮盖、输入隔离与任意键跳过、无障碍降级、冒烟直通及静帧截图预览。

> 所有公开成员均须在 Godot 主线程调用。启动阶段可在挂载主菜单前先调用 `GodotSplashOverlay.CoverWithBackground(Color)` 避免底层界面闪露一帧，待宿主就绪后再调用 `GodotSplashOverlay.PlayAsync(IReadOnlyList<GodotSplashSlide>, SplashPlaybackOptions, Action, CancellationToken)` 顺序播放并在最终遮罩淡出前释放输入拦截。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IsPlaying` | 获取一个值，指示当前是否正在播放开屏序列（包含最终底色淡出阶段）。 |
| Method | `_ExitTree()` | Inherited documentation. |
| Method | `_Input(InputEvent)` | Inherited documentation. |
| Method | `_Ready()` | Inherited documentation. |
| Method | `CoverWithBackground(Color backgroundColor)` | 在主菜单或其他底层界面挂载前立即以纯色遮盖全屏并阻断输入，防止冷启动首帧闪烁。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `HideImmediately()` | 立即停止当前播放、释放临时幻灯片节点并隐藏遮罩与提示，恢复底层界面输入。 |
| Method | `PlayAsync(IReadOnlyList<GodotSplashSlide> slides, SplashPlaybackOptions options, Action onRevealStarting, CancellationToken cancellationToken)` | 按顺序异步播放指定的开屏幻灯片序列，并在结束后平滑淡出底层遮罩。 Returns: 完整序列与底色揭幕结束后的异步任务。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `ShowPreviewSlide(IReadOnlyList<GodotSplashSlide> slides, int slideIndex, SplashPlaybackOptions options, float normalizedHoldProgress)` | 同步挂载并展示指定索引幻灯片在停留期的静止画面，供无头或隔离虚拟显示截图验收使用。 |
| Field | `CachedNames.FontSize` | 字体大小主题覆写名。 |
| Field | `CachedNames.MarginBottom` | 底部边距主题常量名。 |
| Field | `CachedNames.MarginRight` | 右侧边距主题常量名。 |
| Field | `CachedNames.UiCancel` | 取消/跳过动作名。 |
| Field | `DefaultLayer` | 覆盖层的默认渲染层级，位于常规 UI 与场景转场帷幕之上。 |

### `GodotSplashOverlay.MethodName` {#type-gframework-godot-scene-godotsplashoverlay-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `_Input` | Cached name for the '_Input' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `CoverWithBackground` | Cached name for the 'CoverWithBackground' method. |
| Field | `DetachActiveSlide` | Cached name for the 'DetachActiveSlide' method. |
| Field | `EnsureVisualTree` | Cached name for the 'EnsureVisualTree' method. |
| Field | `HandleActiveInput` | Cached name for the 'HandleActiveInput' method. |
| Field | `HideImmediately` | Cached name for the 'HideImmediately' method. |
| Field | `HideSkipHint` | Cached name for the 'HideSkipHint' method. |
| Field | `ResetBackdropVisuals` | Cached name for the 'ResetBackdropVisuals' method. |
| Field | `UpdateSkipHintAlpha` | Cached name for the 'UpdateSkipHintAlpha' method. |

### `GodotSplashOverlay.PropertyName` {#type-gframework-godot-scene-godotsplashoverlay-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_activeSlideControl` | Cached name for the '_activeSlideControl' field. |
| Field | `_backdrop` | Cached name for the '_backdrop' field. |
| Field | `_blockInput` | Cached name for the '_blockInput' field. |
| Field | `_isPlaying` | Cached name for the '_isPlaying' field. |
| Field | `_sessionVersion` | Cached name for the '_sessionVersion' field. |
| Field | `_skipHintLabel` | Cached name for the '_skipHintLabel' field. |
| Field | `_stage` | Cached name for the '_stage' field. |
| Field | `IsPlaying` | Cached name for the 'IsPlaying' property. |

### `GodotSplashOverlay.SignalName` {#type-gframework-godot-scene-godotsplashoverlay-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotSplashSlide` {#type-gframework-godot-scene-godotsplashslide}

描述交由 `GodotSplashOverlay` 顺序播放的单张启动开屏幻灯片定义。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AllowSkip` | 指示是否允许玩家通过输入跳过当前幻灯片，默认 `true`。 |
| Property | `CreateContent` | 用于按需创建该幻灯片根控件的工厂委托；返回节点由覆盖层负责挂载与释放。 |
| Property | `OnEntered` | 可选的入场回调，在当前幻灯片挂载入树时触发一次（例如播放开屏音效）。 |
| Property | `OnExiting` | 可选的离场回调，在当前幻灯片即将卸载释放前触发一次。 |
| Property | `OnUpdate` | 可选的每帧更新回调，用于在淡入、停留与淡出期间驱动自定义矢量绘制或着色器参数。 |
| Property | `Timing` | 当前幻灯片的时间分配配置。 |
| Method | `ToDescriptor()` | 提取供纯托管 `SplashSequenceController` 使用的调度元数据。 |

### `IGodotSceneRegistry` {#type-gframework-godot-scene-igodotsceneregistry}

Godot场景注册表接口，用于管理PackedScene资源的注册和访问

### `Node2DSceneBehavior` {#type-gframework-godot-scene-node2dscenebehavior}

Node2D 场景行为类，用于管理 2D 场景节点的生命周期。 适用于 Sprite2D、TileMap 等 2D 场景元素。

> 初始化 Node2DSceneBehavior 实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Node2DSceneBehavior(Node2D owner, string key)` | Node2D 场景行为类，用于管理 2D 场景节点的生命周期。 适用于 Sprite2D、TileMap 等 2D 场景元素。 |

### `Node3DSceneBehavior` {#type-gframework-godot-scene-node3dscenebehavior}

Node3D 场景行为类，用于管理 3D 场景节点的生命周期。 适用于 MeshInstance3D、Camera3D 等 3D 场景元素。

> 初始化 Node3DSceneBehavior 实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Node3DSceneBehavior(Node3D owner, string key)` | Node3D 场景行为类，用于管理 3D 场景节点的生命周期。 适用于 MeshInstance3D、Camera3D 等 3D 场景元素。 |

### `SceneBehaviorBase<T>` {#type-gframework-godot-scene-scenebehaviorbase-1}

场景行为基类，封装通用的场景生命周期管理逻辑。 提供对 Node 类型场景节点的统一管理，包括加载、进入、暂停、恢复、退出、卸载等操作。

> 初始化 SceneBehaviorBase 实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneBehaviorBase(T owner, string key)` | 场景行为基类，封装通用的场景生命周期管理逻辑。 提供对 Node 类型场景节点的统一管理，包括加载、进入、暂停、恢复、退出、卸载等操作。 |
| Property | `IsActive` | 获取场景是否处于活跃运行状态。 |
| Property | `IsAlive` | 获取场景节点是否有效。 |
| Property | `IsLoaded` | 获取场景是否已加载完成的状态。 |
| Property | `IsTransitioning` | 获取场景是否正在进行切换操作。 |
| Property | `Key` | 获取场景的唯一标识键。 该属性返回场景的唯一标识符，用于区分不同的场景实例。 |
| Property | `Original` | 获取场景的原始数据对象。 该属性返回场景的底层数据对象，通常用于序列化或反序列化操作。 |
| Method | `OnEnterAsync(CancellationToken cancellationToken)` | 异步处理场景正式进入逻辑。 在资源加载完成后调用，启动场景的主要运行逻辑。 Returns: 表示进入操作完成的ValueTask。 |
| Method | `OnExitAsync(CancellationToken cancellationToken)` | 异步处理场景退出逻辑。 在场景即将被替换或关闭时调用，执行清理工作。 Returns: 表示退出操作完成的ValueTask。 |
| Method | `OnLoadAsync(ISceneEnterParam param, CancellationToken cancellationToken)` | 异步加载场景所需资源。 在场景正式进入前调用，负责预加载场景所需的各类资源。 Returns: 表示加载操作完成的ValueTask。 |
| Method | `OnPauseAsync(CancellationToken cancellationToken)` | 异步处理场景暂停逻辑。 当场景被其他场景覆盖或失去焦点时调用。 首次暂停保存节点原有的 `Node.ProcessMode` 与处理开关；重复暂停及业务回调失败保留同一快照。 Returns: 表示暂停操作完成的ValueTask。 |
| Method | `OnResumeAsync(CancellationToken cancellationToken)` | 异步处理场景恢复逻辑。 当场景重新获得焦点或从暂停状态恢复时调用。 业务恢复成功后还原暂停前的 `Node.ProcessMode` 与处理开关；没有快照时保持当前原生设置。 Returns: 表示恢复操作完成的ValueTask。 |
| Method | `OnUnloadAsync(CancellationToken cancellationToken)` | 异步卸载场景资源。 在场景完全退出后调用，释放占用的内存和资源。 Returns: 表示卸载操作完成的ValueTask。 |
| Field | `_isActive` | 场景是否处于活跃状态。 |
| Field | `_isLoaded` | 场景是否已加载。 |
| Field | `_isTransitioning` | 场景是否正在过渡中。 |
| Field | `_key` | 场景的唯一标识键。 |
| Field | `_scene` | IScene 接口引用（如果节点实现了该接口）。 |
| Field | `Owner` | 场景节点的所有者实例。 |

### `SceneBehaviorFactory` {#type-gframework-godot-scene-scenebehaviorfactory}

场景行为工厂类，根据节点类型自动创建合适的场景行为实例。 使用模式匹配选择最适合的行为类型。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Create<T>(T owner, string key)` | 根据节点类型创建对应的场景行为实例。 Returns: 创建的场景行为实例。 |

### `SplashPlaybackOptions` {#type-gframework-godot-scene-splashplaybackoptions}

配置启动开屏序列的全局播放行为、跳过防抖、无障碍降级与底色表现。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BackgroundColor` | 全屏遮罩底色（默认深暗中性底色）。 |
| Property | `FinalBackdropFadeOutSeconds` | 所有幻灯片结束后，底层全屏遮罩淡出以显露底层界面的时长（秒）。 |
| Property | `MaxFrameDeltaSeconds` | 单帧时间步长钳制上限（秒），用于避免冷启动首帧加载卡顿导致首张幻灯片被瞬间快进。 设为不大于 `0` 时不进行钳制。 |
| Property | `ReducedMotion` | 指示是否启用无障碍减少动态偏好。 |
| Property | `ReducedMotionMode` | 在 `SplashPlaybackOptions.ReducedMotion` 为 `true` 时采用的降级行为。 |
| Property | `ShowSkipHintAfterSeconds` | 播放经过该时长（秒）后显现可选的角落跳过提示。 |
| Property | `SkipCooldownSeconds` | 播放开始后的跳过冷却时长（秒），用于防止冷启动瞬间的误触直接跳过首屏。 |
| Property | `SkipHintText` | 可选的本地化跳过提示文案；为空或空白时不显示角落提示标签。 |
| Property | `SkipImmediately` | 指示是否立即零延迟跳过整个开屏序列（适用于无头模式、自动化冒烟测试或命令行跳过参数）。 |

### `SplashReducedMotionMode` {#type-gframework-godot-scene-splashreducedmotionmode}

定义启用无障碍减少动态（Reduced Motion）偏好时启动开屏序列的降级策略。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ShortenAndFadeOnly` | 缩短过渡与停留时长并仅保留柔和淡入淡出，通知自定义视图关闭位移动效或强扫光。 |
| Field | `SkipImmediately` | 直接零延迟跳过整个开屏序列。 |

### `SplashSequenceController` {#type-gframework-godot-scene-splashsequencecontroller}

驱动多张启动开屏幻灯片状态迁移的纯托管状态机，负责阶段推进、跳过防抖、快速淡出与无障碍降级。

> 该控制器不依赖任何 Godot 原生场景树节点，可在纯托管单元测试中确定性验证所有边界条件； 宿主覆盖层（如 `GodotSplashOverlay`）只需在每帧传入帧间隔并订阅生命周期事件即可完成渲染编排。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SplashSequenceController(IReadOnlyList<SplashSlideDescriptor> slides, SplashPlaybackOptions options)` | 使用指定幻灯片描述列表与可选播放配置初始化启动开屏序列控制器。 |
| Property | `CurrentProgress` | 获取当前帧计算出的只读播放进度快照。 |
| Property | `CurrentSlideIndex` | 获取当前幻灯片的从零索引；未开始或已完成时为 `-1`。 |
| Property | `ElapsedSeconds` | 获取序列自启动以来累计推进的有效秒数。 |
| Property | `IsCompleted` | 获取一个值，指示整个序列是否已完成。 |
| Property | `IsStarted` | 获取一个值，指示序列是否已调用 `SplashSequenceController.Start()`。 |
| Property | `ShouldShowSkipHint` | 获取一个值，指示当前是否已满足显示角落跳过提示的条件。 |
| Method | `Advance(double deltaSeconds)` | 按帧时间增量推进状态机并更新 `SplashSequenceController.CurrentProgress`。 Returns: 推进后的进度快照。 |
| Method | `BuildPreviewSnapshot(int slideIndex, float normalizedHoldProgress)` | 构造指定幻灯片在停留阶段的静态预览快照，供自动化截图与视觉验收使用。 Returns: 满不透明度的停留期快照。 |
| Method | `RequestSkip(SplashSkipMode mode)` | 请求跳过当前幻灯片或整个剩余序列。 Returns: 请求被接纳时返回 `true`；处于冷却期、已完成或当前幻灯片禁止跳过时返回 `false`。 |
| Method | `Start()` | 启动开屏序列。当幻灯片列表为空或配置为立即跳过时直接完成而不进入任何幻灯片。 Returns: 启动后的初始进度快照。 |
| Event | `SequenceCompleted` | 当整个启动开屏序列自然播放结束或被跳过完成时触发（至多触发一次）。 |
| Event | `SlideEntered` | 每当序列进入一张新的幻灯片时触发，事件参数包含该幻灯片的从零索引。 |

### `SplashSkipMode` {#type-gframework-godot-scene-splashskipmode}

定义玩家在启动开屏播放期间触发跳过输入时的跳过粒度。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `SkipAll` | 快速淡出当前幻灯片并跳过所有剩余幻灯片，直接结束开屏序列。 |
| Field | `SkipCurrentSlide` | 仅快速淡出并跳过当前幻灯片，继续播放后续幻灯片。 |

### `SplashSlideDescriptor` {#type-gframework-godot-scene-splashslidedescriptor}

描述启动开屏序列中单张幻灯片的纯托管调度元数据，供 `SplashSequenceController` 使用。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AllowSkip` | 获取或初始化一个值，指示是否允许玩家通过输入跳过当前幻灯片。 |
| Property | `Timing` | 获取或初始化当前幻灯片的时间分配配置。 |

### `SplashSlideEnteredEventArgs` {#type-gframework-godot-scene-splashslideenteredeventargs}

包含启动开屏序列进入新幻灯片时的事件数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SplashSlideEnteredEventArgs(int slideIndex)` | 包含启动开屏序列进入新幻灯片时的事件数据。 |
| Property | `SlideIndex` | 获取刚刚进入的幻灯片从零索引。 |

### `SplashSlidePhase` {#type-gframework-godot-scene-splashslidephase}

表示启动开屏序列中当前幻灯片所处的播放阶段。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Completed` | 整个启动开屏序列已全部播放或跳过完成。 |
| Field | `FadeIn` | 当前幻灯片正在淡入显现。 |
| Field | `FadeOut` | 当前幻灯片正在淡出隐藏。 |
| Field | `Gap` | 相邻幻灯片之间的纯底色间隔阶段。 |
| Field | `Hold` | 当前幻灯片处于完整可见的停留阶段。 |
| Field | `Idle` | 尚未启动播放。 |

### `SplashSlideProgress` {#type-gframework-godot-scene-splashslideprogress}

描述启动开屏序列在某一帧的只读播放进度快照，供宿主覆盖层与自定义动画视图消费。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SplashSlideProgress(int SlideIndex, int SlideCount, SplashSlidePhase Phase, float PhaseProgress, float SlideOpacity, float SlideNormalizedTime, bool ReducedMotion)` | 描述启动开屏序列在某一帧的只读播放进度快照，供宿主覆盖层与自定义动画视图消费。 |
| Property | `Phase` | 当前所处的播放阶段。 |
| Property | `PhaseProgress` | 当前阶段的归一化进度（`0..1`）。 |
| Property | `ReducedMotion` | 指示本次播放是否处于无障碍减少动态模式。 |
| Property | `SlideCount` | 序列中的幻灯片总数。 |
| Property | `SlideIndex` | 当前幻灯片的从零索引；处于 `SplashSlidePhase.Idle` 或 `SplashSlidePhase.Completed` 时为 `-1`。 |
| Property | `SlideNormalizedTime` | 当前幻灯片在可见生命周期（淡入+停留+淡出）中的归一化进度（`0..1`）。 |
| Property | `SlideOpacity` | 当前幻灯片应应用的缓动不透明度（`0..1`）。 |

### `SplashSlideTiming` {#type-gframework-godot-scene-splashslidetiming}

定义单张启动开屏幻灯片各阶段的时间分配（秒）。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Default` | 获取默认节奏预设（淡入 0.45 秒、停留 1.00 秒、淡出 0.35 秒、间隔 0.12 秒）。 |
| Property | `FadeInSeconds` | 淡入阶段时长（秒）。 |
| Property | `FadeOutSeconds` | 自然淡出阶段时长（秒）。 |
| Property | `GapAfterSeconds` | 当前幻灯片淡出后、进入下一张幻灯片前的底色间隔时长（秒）；最后一张幻灯片自动忽略该间隔。 |
| Property | `HoldSeconds` | 满透明度停留阶段时长（秒）。 |
| Property | `Quick` | 获取紧凑轻快节奏预设（淡入 0.28 秒、停留 0.72 秒、淡出 0.30 秒、无尾随间隔）。 |
| Property | `SkipFadeOutSeconds` | 触发跳过时用于平滑收尾的快速淡出时长（秒）。 |
| Property | `VisibleDurationSeconds` | 计算单张幻灯片可见生命周期（淡入 + 停留 + 淡出）的总时长（秒）。 |
| Method | `ResolveEffective(bool reducedMotion)` | 将时间配置规范化为非负有限值，并在启用减少动态模式时按无障碍策略收短过渡时长。 Returns: 可直接用于状态机推进的有效时间配置。 |
| Method | `SanitizeDuration(double)` | 将非法或负值时长归零，避免状态机出现 `double.NaN` 或负时间推进。 |

## `GFramework.Godot.Setting` {#ns-gframework-godot-setting}

### `GodotAccessibilitySettings` {#type-gframework-godot-setting-godotaccessibilitysettings}

Godot 无障碍设置应用器：将 `AccessibilitySettings` 中的减少动态偏好同步到 `GodotUiMotion.GlobalReducedMotion`，并触发可选的宿主扩展回调（如震屏、闪光与界面缩放联动）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAccessibilitySettings(ISettingsModel model, Action<AccessibilitySettings> onApplied)` | 使用设置模型初始化无障碍设置应用器。 |
| Property | `Data` | 获取当前绑定的无障碍设置数据实例。 |
| Property | `Data` | Inherited documentation. |
| Property | `DataType` | Inherited documentation. |
| Method | `ApplyAsync(CancellationToken)` | Inherited documentation. |
| Method | `ForData(AccessibilitySettings data, Action<AccessibilitySettings> onApplied)` | 使用独立的数据对象创建应用器（适用于轻量宿主或纯单元测试场景）。 Returns: 新的无障碍设置应用器实例。 |
| Method | `Reset()` | Inherited documentation. |
| Method | `ResetAndApplyAsync(CancellationToken cancellationToken)` | 重置为默认无障碍设置并立即应用。 Returns: 表示应用完成的任务。 |

### `GodotAudioServerBackend` {#type-gframework-godot-setting-godotaudioserverbackend}

基于 Godot 原生 `AudioServer` 的默认音频总线后端实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetBusIndex(string)` | Inherited documentation. |
| Method | `IsBusMute(int)` | Inherited documentation. |
| Method | `SetBusMute(int, bool)` | Inherited documentation. |
| Method | `SetBusVolumeDb(int, float)` | Inherited documentation. |

### `GodotAudioSettings` {#type-gframework-godot-setting-godotaudiosettings}

Godot 音频设置应用器，用于将 `AudioSettings` 应用到 Godot 音频总线。

> 支持单总线与多音效总线映射（`AudioBusMap.SfxTargets`）、每总线基准增益偏移（`AudioBusTarget.BaseDb`）、 可配置静音底噪分贝（`AudioBusMap.SilentDb`）以及通过标准 `ILogger` 记录缺失总线诊断。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAudioSettings(ISettingsModel model, AudioBusMap audioBusMap)` | 使用默认的 Godot 音频后端初始化音频设置应用器。 |
| Constructor | `GodotAudioSettings(ISettingsModel model, AudioBusMap audioBusMap, IGodotAudioBackend backend, ILogger logger, Action<string> fallbackWarning)` | 使用可替换的音频后端初始化音频设置应用器（用于单元测试）。 |
| Constructor | `GodotAudioSettings(ISettingsModel model, AudioBusMap audioBusMap, ILogger<GodotAudioSettings> logger)` | 使用默认的 Godot 音频后端与可选标准日志记录器初始化音频设置应用器。 |
| Property | `Data` | 获取音频设置的数据对象。 该属性提供对音频设置数据的只读访问。 |
| Property | `DataType` | 获取音频设置数据的类型。 该属性返回音频设置数据的具体类型信息。 |
| Method | `Apply(AudioSettings data, AudioBusMap map)` | 在原生线程直接应用已有设置数据，无需创建设置模型。 |
| Method | `Apply(AudioSettings data, AudioBusMap map, bool isWindowFocused)` | 在原生线程直接应用已有设置数据与窗口焦点状态，无需创建设置模型。 |
| Method | `ApplyAsync(CancellationToken cancellationToken)` | 应用音频设置到 Godot 音频系统。 Returns: 已完成的任务；该实现只执行同步音频总线更新。 |
| Method | `ComputeVolumeDb(float linear, float baseDb, float silentDb, float silenceLinearThreshold)` | 根据线性音量、总线基准分贝偏移与静音阈值计算目标分贝值。 Returns: 计算得到的分贝值，不低于 `silentDb`。 |
| Method | `Reset()` | 重置音频设置为默认值。 |
| Method | `SetWindowFocused(bool focused)` | 更新宿主窗口焦点状态并立即重新合成主总线静音状态（用于支持 `AudioSettings.MuteWhenUnfocused`）。 |

### `GodotDisplayServerBackend` {#type-gframework-godot-setting-godotdisplayserverbackend}

基于 Godot 原生 `DisplayServer` 与主 `SceneTree` 的默认显示后端实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDisplayServerBackend(Window targetWindow)` | 基于 Godot 原生 `DisplayServer` 与主 `SceneTree` 的默认显示后端实现。 |
| Method | `GetContentScaleFactor()` | Inherited documentation. |
| Method | `GetCurrentScreen()` | Inherited documentation. |
| Method | `GetPrimaryScreen()` | Inherited documentation. |
| Method | `GetScaleTargetSize()` | Inherited documentation. |
| Method | `GetScreenCount()` | Inherited documentation. |
| Method | `GetScreenUsableRect(int)` | Inherited documentation. |
| Method | `GetWindowBorderless()` | Inherited documentation. |
| Method | `GetWindowMode()` | Inherited documentation. |
| Method | `GetWindowPosition()` | Inherited documentation. |
| Method | `GetWindowSize()` | Inherited documentation. |
| Method | `IsEmbeddedWindow()` | Inherited documentation. |
| Method | `IsHeadless()` | Inherited documentation. |
| Method | `SetContentScaleFactor(float)` | Inherited documentation. |
| Method | `SetMaxFps(int)` | Inherited documentation. |
| Method | `SetVsyncMode(VSyncMode)` | Inherited documentation. |
| Method | `SetWindowBorderless(bool)` | Inherited documentation. |
| Method | `SetWindowMode(WindowMode)` | Inherited documentation. |
| Method | `SetWindowPosition(Vector2I)` | Inherited documentation. |
| Method | `SetWindowSize(Vector2I)` | Inherited documentation. |

### `GodotGraphicsSettings` {#type-gframework-godot-setting-godotgraphicssettings}

Godot图形设置应用器

> 在 headless、编辑器嵌入式窗口或 `GodotGraphicsSettingsOptions.SkipWindowGeometry` 模式下跳过原生窗口几何修改； 在可用屏幕数为 0 时跳过窗口模式与定位操作以避免平台显示服务越界； 支持窗口化、无边框全屏（原生 `WindowMode.Fullscreen`）与独占全屏三态切换， 从窗口模式切入全屏时保存当前窗口尺寸、位置与模式，切回窗口模式且未修改目标分辨率时予以恢复。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotGraphicsSettings(ISettingsModel model)` | 使用默认的 Godot 显示后端初始化图形设置应用器。 |
| Constructor | `GodotGraphicsSettings(ISettingsModel model, GodotGraphicsSettingsOptions options)` | 使用默认的 Godot 显示后端与可选缩放钩子配置初始化图形设置应用器。 |
| Constructor | `GodotGraphicsSettings(ISettingsModel model, IGodotDisplayBackend backend, GodotGraphicsSettingsOptions options)` | 使用可替换的显示后端初始化图形设置应用器（用于单元测试）。 |
| Property | `Data` | 获取图形设置的数据对象。 该属性提供对图形设置数据的只读访问。 |
| Property | `DataType` | 获取图形设置数据的类型。 该属性返回图形设置数据的具体类型信息。 |
| Property | `GeometryApplyCount` | 获取已实际提交原生窗口模式或窗口几何变更的累计次数（便于诊断与测试断言幂等性）。 |
| Method | `Apply()` | 在 Godot 主线程同步应用本次窗口配置，保留切换全屏前的几何快照。 |
| Method | `ApplyAsync(CancellationToken cancellationToken)` | 将当前图形设置同步应用到 Godot 引擎。 Returns: 已完成的任务；该实现只执行同步引擎调用，不会启动后台异步工作。 |
| Method | `ApplyNonGeometry()` | 仅应用不触及原生窗口几何的显示参数（帧率上限、垂直同步与 UI 内容缩放/通知回调）， 适用于设置页仅调整帧率、垂直同步或缩放倍率时避免触发窗口重排。 |
| Method | `ForAdapter(Func<GraphicsSettings> dataProvider, Action resetAction, GodotGraphicsSettingsOptions options)` | 使用自定义适配委托创建图形设置应用器，允许宿主将自有显示设置 DTO 直接投影为 `GraphicsSettings` 而无需维护影子副本。 Returns: 图形设置应用器实例。 |
| Method | `ForAdapter(Func<GraphicsSettings>, IGodotDisplayBackend, Action, GodotGraphicsSettingsOptions)` | 使用可替换的显示后端创建自定义适配图形设置应用器（用于单元测试）。 |
| Method | `ForData(GraphicsSettings data, GodotGraphicsSettingsOptions options)` | 对已有显示配置使用同一窗口策略，不改变其文档格式。每个窗口应复用一个应用器。 Returns: 在 Godot 主线程应用的图形设置。 |
| Method | `ForData(GraphicsSettings data, IGodotDisplayBackend backend, GodotGraphicsSettingsOptions options)` | 使用可替换的显示后端创建独立图形设置应用器（用于单元测试）。 Returns: 图形设置应用器实例。 |
| Method | `InvalidateGeometryCache()` | 清除已缓存的窗口几何与恢复快照状态，使下一次 `GodotGraphicsSettings.Apply()` 强制重新应用窗口模式与分辨率。 |
| Method | `Reset()` | 重置图形设置 |
| Method | `ResolveSafeScreenIndex(int currentScreen, int primaryScreen, int screenCount)` | 根据当前屏幕下标、主屏下标与可用屏幕总数解析安全的屏幕索引；无可用屏幕时返回 `-1`。 Returns: 位于 `[0, screenCount)` 范围内的安全屏幕索引；当 `screenCount` 小于等于 0 时返回 `-1`。 |
| Method | `ResolveTargetWindowMode(WindowDisplayMode mode)` | 将引擎无关的 `WindowDisplayMode` 映射为对应的 Godot 原生 `WindowMode`。 Returns: 对应的 Godot 原生窗口模式（无边框全屏直接使用原生 `WindowMode.Fullscreen`）。 |

### `GodotGraphicsSettingsOptions` {#type-gframework-godot-setting-godotgraphicssettingsoptions}

配置 `GodotGraphicsSettings` 的可选 UI 内容缩放钩子与应用后通知行为。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ApplyScaleInEmbeddedWindow` | 指示在嵌入式窗口（例如编辑器嵌入式运行或带嵌入式窗口的冒烟测试）中是否仍然执行 UI 内容缩放钩子与 `GodotGraphicsSettingsOptions.OnApplied`。 默认为 `false`。 |
| Property | `ApplyScaleWhenSkippingGeometry` | 指示在启用 `GodotGraphicsSettingsOptions.SkipWindowGeometry` 时是否仍执行 UI 内容缩放钩子与 `GodotGraphicsSettingsOptions.OnApplied` 回调。 默认为 `false`。 |
| Property | `ClampWindowSizeToUsableRect` | 指示在窗口化模式下是否将目标尺寸按当前安全屏幕可用区域（`ScreenGetUsableRect`）夹取后再设置尺寸与居中。 默认为 `false`，保留请求尺寸不截断的既有行为。 |
| Property | `OnApplied` | 在窗口模式、分辨率或 UI 缩放更新完成后触发的可选通知回调，参数为当前有效窗口尺寸与图形设置。 |
| Property | `ResolveContentScaleFactor` | 根据当前窗口像素尺寸与图形设置计算主窗口 `ContentScaleFactor` 的可选委托。 返回有限正值时写入主窗口缩放因子；返回 `null` 或非正值时跳过更新。 |
| Property | `SkipWindowGeometry` | 指示是否跳过原生窗口模式、无边框标志、尺寸、位置与垂直同步修改（例如在隔离冒烟或固定分辨率截图场景下）。 默认为 `false`；即使为 `true`，若配置了 `GraphicsSettings.MaxFps` 仍会应用帧率上限。 |
| Property | `TargetWindow` | 可选显式目标窗口引用；指定后将纳入嵌入式窗口检测并作为 `ContentScaleFactor` 的读写目标。 为 `null` 时默认使用主 `SceneTree.Root`。 |

### `GodotInputBindingsSettings` {#type-gframework-godot-setting-godotinputbindingssettings}

Godot 输入绑定设置应用器，将 `InputBindingsSettings` 中的主绑定差量覆盖同步到 `IInputBindingStore`（如 `GodotInputBindingStore`），并支持反向抓取当前覆盖以供持久化。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputBindingsSettings(ISettingsModel model, IInputBindingStore bindingStore)` | 使用设置模型与输入绑定存储初始化输入绑定设置应用器。 |
| Property | `BindingStore` | 获取该应用器绑定的底层输入绑定存储。 |
| Property | `Data` | Inherited documentation. |
| Property | `DataType` | Inherited documentation. |
| Method | `ApplyAsync(CancellationToken cancellationToken)` | 将模型中的 `InputBindingsSettings.Overrides` 应用到关联的输入绑定存储。 Returns: 已完成的异步任务。 |
| Method | `Reset()` | 清空模型中的输入绑定覆盖以恢复默认值。 |
| Method | `SyncFromStore()` | 从底层 `IInputBindingStore` 导出当前主绑定覆盖（单键模式包含仅移除次键的修改）并回写至模型数据， 便于随后调用 `ISettingsModel.RequestSaveAsync(CancellationToken)` 或 `ISettingsModel.SaveAllAsync(CancellationToken)` 持久化。 |

### `GodotLocalizationSettings` {#type-gframework-godot-setting-godotlocalizationsettings}

将持久化的语言设置同步应用到统一的 `ILocalizationService` 与可选的 Godot 引擎语言回调。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLocalizationSettings(ISettingsModel model, LocalizationMap localizationMap, ILocalizationService localizationService, Action<string> applyGodotLocale)` | 将持久化的语言设置同步应用到统一的 `ILocalizationService` 与可选的 Godot 引擎语言回调。 |
| Property | `Data` | Inherited documentation. |
| Property | `DataType` | Inherited documentation. |
| Property | `LocalizationService` | 获取已绑定的统一本地化服务（若构造时提供）。 |
| Method | `ApplyAsync(CancellationToken)` | Inherited documentation. |
| Method | `Reset()` | Inherited documentation. |

### `GodotSettings` {#type-gframework-godot-setting-godotsettings}

组合单文件设置与选定的原生应用器。调用方负责初始化和释放存储。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateModel(IStorage storage, IRuntimeTypeSerializer serializer, string path, IGameDispatcher dispatcher, IDataLocationProvider locations, AudioBusMap audio, ValueTuple<LocalizationMap, ILocalizationService>? localiza...` | 仅登记显式选择的应用器，允许调用者追加领域设置后再启动系统。 Returns: 未初始化的模型，注册领域应用器后再初始化。 |

### `GodotSettingsRuntime` {#type-gframework-godot-setting-godotsettingsruntime}

在初始化、合并写入与宿主退出之间协调单份设置，保留调用方的序列化格式。

> 在同一 Godot 主线程上下文调用，委托在该线程读取当前数据。初始化和保存委托不得等待本实例的操作。 每次修改后请求保存，在退出时等待停止；失败后可重新刷新。只释放显式移交的资源。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSettingsRuntime(Func<CancellationToken, Task> initialize, Func<Task> save, IDisposable ownedResource)` | 在初始化、合并写入与宿主退出之间协调单份设置，保留调用方的序列化格式。 |
| Property | `IsAcceptingChanges` | 仅初始化成功且未开始关闭时允许提交更改。 |
| Method | `DiscardPending()` | 放弃尚未落盘的挂起修改标记，使后续 `GodotSettingsRuntime.FlushAsync()` 或 `GodotSettingsRuntime.DisposeAsync()` 可在明确放弃重试时完成资源释放。 |
| Method | `DisposeAsync()` | 停止并在成功后释放独占资源。保存失败时保留资源供调用者重试。 Returns: 停止与释放的异步操作。 |
| Method | `FlushAsync()` | 等待在途保存，或重试失败后保留的修改。没有修改时不写入。 Returns: 本轮保存任务。 |
| Method | `InitializeAsync(CancellationToken cancellationToken)` | 加载并应用一次。并发调用共享首次调用的取消令牌，失败后可重试。 Returns: 当前初始化任务。 |
| Method | `RequestSaveAsync()` | 登记修改。若已有写入，则在该写入完成后合并保存最新值。 Returns: 包括当前批次内追加写入的任务。委托错误传递给所有等待方。 |
| Method | `StopAsync()` | 立即停止接收新修改，等待初始化或最后一批写入。重复调用可重试保存。 Returns: 需要在宿主退出前等待的任务。 |

### `IGodotAudioBackend` {#type-gframework-godot-setting-igodotaudiobackend}

定义 `GodotAudioSettings` 依赖的最小音频总线后端能力， 以便在无原生 Godot 引擎的单元测试中验证多总线映射、基准增益偏移与静音阈值逻辑。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetBusIndex(string busName)` | 根据总线名称查询 Godot 音频总线索引；未找到时返回负值。 Returns: 总线索引，不存在时返回 `-1`。 |
| Method | `IsBusMute(int busIndex)` | 查询指定索引音频总线当前是否处于静音状态。 Returns: 处于静音状态时返回 `true`。 |
| Method | `SetBusMute(int busIndex, bool mute)` | 设置指定索引音频总线的静音状态。 |
| Method | `SetBusVolumeDb(int busIndex, float volumeDb)` | 设置指定索引音频总线的分贝音量。 |

### `IGodotDisplayBackend` {#type-gframework-godot-setting-igodotdisplaybackend}

定义 `GodotGraphicsSettings` 依赖的最小显示窗口后端能力， 以便在无原生 Godot 引擎的单元测试中验证窗口守卫与几何恢复语义。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetContentScaleFactor()` | 获取主视口当前的内容缩放因子（`Window.ContentScaleFactor`）。 Returns: 当前内容缩放因子。 |
| Method | `GetCurrentScreen()` | 获取当前窗口所在屏幕下标。 Returns: 当前屏幕下标。 |
| Method | `GetPrimaryScreen()` | 获取主显示器下标。 Returns: 主屏幕下标。 |
| Method | `GetScaleTargetSize()` | 获取当前用于计算 UI 缩放因子与触发应用后回调的目标窗口像素尺寸。 Returns: 目标缩放窗口的像素尺寸。 |
| Method | `GetScreenCount()` | 获取当前可用屏幕数量。 Returns: 可用屏幕数量；无可用显示输出时为 `0`。 |
| Method | `GetScreenUsableRect(int screen)` | 获取指定屏幕的可用工作区矩形（扣除任务栏等系统区域）。 Returns: 屏幕可用区矩形；无可用屏幕时返回默认值。 |
| Method | `GetWindowBorderless()` | 获取当前主窗口是否设置了无边框标志。 Returns: 若无边框标志为开启状态则返回 `true`。 |
| Method | `GetWindowMode()` | 获取当前主窗口模式。 Returns: 当前窗口模式。 |
| Method | `GetWindowPosition()` | 获取当前主窗口屏幕坐标。 Returns: 窗口左上角坐标。 |
| Method | `GetWindowSize()` | 获取当前主窗口尺寸。 Returns: 窗口像素尺寸。 |
| Method | `IsEmbeddedWindow()` | 检查主窗口是否嵌入在编辑器或其他宿主窗口中。 Returns: 若主窗口为嵌入窗口则返回 `true`。 |
| Method | `IsHeadless()` | 检查当前显示服务器是否处于无头（headless）模式。 Returns: 若处于 headless 模式则返回 `true`。 |
| Method | `SetContentScaleFactor(float factor)` | 设置主视口的内容缩放因子（`Window.ContentScaleFactor`）。 |
| Method | `SetMaxFps(int maxFps)` | 设置引擎最大帧率上限。 |
| Method | `SetVsyncMode(VSyncMode mode)` | 设置主窗口垂直同步模式。 |
| Method | `SetWindowBorderless(bool borderless)` | 设置主窗口无边框标志。 |
| Method | `SetWindowMode(WindowMode mode)` | 设置主窗口模式。 |
| Method | `SetWindowPosition(Vector2I position)` | 设置主窗口屏幕坐标。 |
| Method | `SetWindowSize(Vector2I size)` | 设置主窗口像素尺寸。 |

## `GFramework.Godot.Setting.Data` {#ns-gframework-godot-setting-data}

### `AudioBusMap` {#type-gframework-godot-setting-data-audiobusmap}

音频总线映射设置，定义了游戏中不同音频类型的 Godot 总线名称、基准增益偏移与静音阈值。

> 当 `AudioBusMap.SfxTargets` 非空时，音效滑块将同步驱动该集合中的所有总线及各自 `AudioBusTarget.BaseDb`； 否则回退到单一总线 `AudioBusMap.Sfx` 与 `AudioBusMap.SfxBaseDb`，保持与旧版配置完全兼容。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Ambient` | 可选的独立环境底噪总线名称，默认值为 `"Ambient"`；若总线未在 Godot 音频布局中配置或已包含于 `AudioBusMap.BgmTargets` / `AudioBusMap.SfxTargets`，应用时会自动跳过。 |
| Property | `AmbientBaseDb` | 独立环境底噪总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| Property | `Bgm` | 背景音乐总线名称，默认值为 `"Music"`（与 `GodotAudioServiceOptions.MusicBusName` 对齐）。 |
| Property | `BgmBaseDb` | 背景音乐总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| Property | `BgmTargets` | 非空时替代单个 Bgm 总线，可同步驱动多条音乐及环境总线。 |
| Property | `Master` | 主音频总线名称，默认值为 `"Master"`。 |
| Property | `MasterBaseDb` | 主音频总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| Property | `MuteBusWhenSilent` | 当目标总线线性音量低于或等于 `AudioBusMap.SilenceLinearThreshold` 时，是否同步设置总线静音标志，默认值为 `false`（仅应用静音底噪分贝，保留游戏外部独立静音开关语义）。 |
| Property | `Sfx` | 默认单一音效总线名称，默认值为 `"SFX"`（当 `AudioBusMap.SfxTargets` 为空时生效）。 |
| Property | `SfxBaseDb` | 默认单一音效总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| Property | `SfxTargets` | 多音效总线目标列表（例如同时驱动 `UI`、`Weapons`、`Ambient` 等总线）。 为空时自动回退到单一总线 `AudioBusMap.Sfx` 与 `AudioBusMap.SfxBaseDb`。 |
| Property | `SilenceLinearThreshold` | 判定为静音的线性音量阈值，低于或等于该值时直接钳制到 `AudioBusMap.SilentDb`，默认值为 `0.0001f`。 |
| Property | `SilentDb` | 静音底噪分贝下限（dB），默认值为 `-80f`。 |
| Property | `Ui` | 可选的独立界面交互音效总线名称，默认值为 `"UI"`；若总线未在 Godot 音频布局中配置或已包含于 `AudioBusMap.SfxTargets`，应用时会自动跳过。 |
| Property | `UiBaseDb` | 独立界面交互音效总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| Method | `GetEffectiveBgmTargets()` | 获取本次应用的音乐总线目标。 Returns: 自定义目标快照或单个默认音乐总线。 |
| Method | `GetEffectiveSfxTargets()` | 获取当前生效的音效总线目标只读快照。 Returns: 当 `AudioBusMap.SfxTargets` 非空时返回其副本，否则返回仅包含 `AudioBusMap.Sfx` 与 `AudioBusMap.SfxBaseDb` 的单元素集合。 |
| Method | `Reset()` | 重置音频总线映射设置为默认值。 |

### `AudioBusTarget` {#type-gframework-godot-setting-data-audiobustarget}

描述一个 Godot 音频总线目标及其在线性满音量下的基准分贝偏移（dB）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioBusTarget(string Name, float BaseDb)` | 描述一个 Godot 音频总线目标及其在线性满音量下的基准分贝偏移（dB）。 |
| Property | `BaseDb` | 线性音量为 `1.0` 时的基准增益偏移（单位 dB），默认为 `0f`。 |
| Property | `Name` | Godot `AudioServer` 中的总线名称。 |

### `LocalizationMap` {#type-gframework-godot-setting-data-localizationmap}

本地化映射设置

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationMap()` | 使用默认的 Godot locale 与框架语言码映射初始化本地化设置。 |
| Constructor | `LocalizationMap(IReadOnlyDictionary<string, string> languageMap, IReadOnlyDictionary<string, string> frameworkLanguageMap)` | 使用外部提供的映射初始化本地化设置。 构造函数会复制输入字典，避免调用方在实例创建后继续修改内部状态。 |
| Property | `FrameworkLanguageMap` | 获取用户语言到 GFramework 本地化语言码的只读映射表。 |
| Property | `LanguageMap` | 获取用户语言到 Godot locale 的只读映射表。 |
| Method | `ResolveFrameworkLanguage(string storedLanguage)` | 解析用户保存的语言值对应的框架语言码。 Returns: 对应的框架语言码；未知值时回退为英文。 |
| Method | `ResolveFrameworkLanguage(string storedLanguage, string fallbackLanguage)` | 解析用户保存的语言值对应的框架语言码，并在输入为空或未知时使用调用方指定的默认语言回退。 Returns: 对应的框架语言码。 |
| Method | `ResolveGodotLocale(string storedLanguage)` | 解析用户保存的语言值对应的 Godot locale。 Returns: 对应的 Godot locale；未知值时回退为英文。 |
| Method | `ResolveGodotLocale(string storedLanguage, string fallbackLocale)` | 解析用户保存的语言值对应的 Godot locale，并在输入为空或未知时使用调用方指定的默认 locale 回退。 Returns: 对应的 Godot locale。 |

## `GFramework.Godot.Storage` {#ns-gframework-godot-storage}

### `GodotFileStorage` {#type-gframework-godot-storage-godotfilestorage}

Godot 特化的文件存储实现，支持 res://、user:// 和普通文件路径 支持按 key 细粒度锁保证线程安全，持久化写入先写临时文件再替换目标文件。 res:// 只用于读取打包资源；存档和设置应使用 user://。user:// 文件操作在首次异步等待前解析路径， 因此应从 Godot 线程调用。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotFileStorage(ISerializer serializer, IAsyncKeyLockManager lockManager)` | 初始化 Godot 文件存储。 |
| Constructor | `GodotFileStorage(ISerializer serializer, IAsyncKeyLockManager lockManager, Func<string, string> globalizePath)` | Creates storage with an explicit native-path resolver, allowing file operations to be tested without Godot. |
| Method | `CreateDirectoryAsync(string path)` | 创建目录（递归创建父目录）。 Returns: 表示异步操作的任务。 |
| Method | `Delete(string key)` | 删除指定键对应的文件。文件或父目录不存在时直接返回。 |
| Method | `DeleteAsync(string key)` | 异步删除指定键对应的文件。文件或父目录不存在时直接返回。 Returns: 异步任务 |
| Method | `DeserializeSnapshot<T>(StorageSnapshot)` | Inherited documentation. |
| Method | `DirectoryExistsAsync(string path)` | 检查指定路径的目录是否存在。 Returns: 如果目录存在则返回 `true`，否则返回 `false`。 |
| Method | `Dispose()` | 释放资源 |
| Method | `Exists(string key)` | 检查指定键对应的文件是否存在 Returns: 文件存在返回 true，否则返回 false |
| Method | `ExistsAsync(string key)` | 异步检查指定键对应的文件是否存在。对物理路径保留访问权限等 I/O 错误。 Returns: 表示异步操作的任务，结果为布尔值表示文件是否存在 |
| Method | `ListDirectoriesAsync(string path)` | 列举指定路径下的所有子目录名称。 Returns: 子目录名称列表。 |
| Method | `ListFilesAsync(string path)` | 列举指定路径下的所有文件名称。 Returns: 文件名称列表。 |
| Method | `NormalizePath(string)` | 校验并清理路径段。目录 API 保留相对路径，由 Godot 解析。 |
| Method | `Read<T>(string key)` | 读取指定键对应的序列化数据并反序列化为指定类型 Returns: 反序列化后的对象实例 |
| Method | `Read<T>(string key, T defaultValue)` | 读取指定键对应的序列化数据，如果文件不存在则返回默认值 Returns: 反序列化后的对象实例或默认值 |
| Method | `ReadAsync<T>(string key)` | 异步读取指定键对应的序列化数据并反序列化为指定类型 Returns: 表示异步操作的任务，结果为反序列化后的对象实例 |
| Method | `ReadSnapshotAsync(string, CancellationToken)` | Inherited documentation. |
| Method | `ResolveLockKey(string, string)` | 计算路径锁键：外部注入共享锁管理器时保持原始路径键语义以兼容外部持锁方； 使用内部私有锁管理器时折叠 Godot 虚拟路径中的冗余分隔符，并在 Windows 上归并大小写，且不改变底层文件定位路径。 |
| Method | `ResolveSnapshotPath(string, string)` | Snapshots are for writable saves, never exported res:// resource packages. |
| Method | `SanitizeSegment(string segment)` | 清理路径段中的无效字符，将无效文件名字符替换为下划线 Returns: 清理后的路径段 |
| Method | `ToAbsolutePath(string)` | 在获取锁前确定普通文件键的绝对路径，保留 Godot 虚拟键。 |
| Method | `TryCreateSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |
| Method | `Write<T>(string key, T value)` | 将指定对象序列化并写入到指定键对应的文件中 |
| Method | `WriteAsync<T>(string key, T value)` | 异步将指定对象序列化并写入到指定键对应的文件中 Returns: 表示异步操作的任务 |
| Method | `WriteSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |

## `GFramework.Godot.Testing` {#ns-gframework-godot-testing}

### `AcceptanceFlagSpec` {#type-gframework-godot-testing-acceptanceflagspec}

声明验收或开发命令行标志的规格，供 `IAcceptanceContext.ValidateArguments(IEnumerable<AcceptanceFlagSpec>)` 校验拼写、缺失参数值与隔离触发规则。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AcceptanceFlagSpec(string Flag, bool RequiresValue, bool TriggersIsolation)` | 声明验收或开发命令行标志的规格，供 `IAcceptanceContext.ValidateArguments(IEnumerable<AcceptanceFlagSpec>)` 校验拼写、缺失参数值与隔离触发规则。 |
| Property | `Flag` | 完整标志名（例如 `"--smoke"` 或 `"--capture-dir"`）。 |
| Property | `RequiresValue` | 指示该标志后是否必须紧跟一个非标志参数值。 |
| Property | `TriggersIsolation` | 指示该标志是否代表隔离验收模式。 |

### `AcceptanceValidationResult` {#type-gframework-godot-testing-acceptancevalidationresult}

表示验收命令行参数校验的结果，汇总未知标志、缺失必需参数值或非法孤立位置参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AcceptanceValidationResult(bool IsValid, IReadOnlyList<string> Errors)` | 表示验收命令行参数校验的结果，汇总未知标志、缺失必需参数值或非法孤立位置参数。 |
| Property | `Errors` | 诊断错误消息列表；校验通过时为空集合。 |
| Property | `IsValid` | 所有参数均符合已声明规格时为 `true`。 |

### `GodotAcceptance` {#type-gframework-godot-testing-godotacceptance}

显式选择隔离验收环境，宿主保留场景断言与成功标记。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAcceptance(string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)` | 读取用户参数与结构化验收标志规格，使自定义标志的隔离语义在创建存储与音频前立即生效。 |
| Constructor | `GodotAcceptance(string[] arguments, string[] additionalFlags)` | 读取用户参数，附加触发器用于特定工程的测试模式。 |
| Property | `Arguments` | Inherited documentation. |
| Property | `IsIsolated` | 是否启用内存存档与静音。 |
| Method | `CaptureAsync(Viewport viewport, string path, CancellationToken cancellationToken)` | 等待绘制，保存视口图像。仅适用于带渲染的隔离显示器。 Returns: 写入完成的任务。 |
| Method | `ConfigureAudio(GodotAudioService audio)` | 在音频节点挂载前配置静音。 |
| Method | `CreateStorage()` | 创建当前模式的存储，调用者负责回收。 Returns: 仅处理原始快照的存储，类型化读写请使用序列化器重载。 |
| Method | `CreateStorage(ISerializer serializer)` | 为类型化读写配置存储层序列化器。 Returns: 隔离模式的内存存储或常规文件存储，调用方负责释放。 |
| Method | `Has(string flag)` | 是否提供指定参数。 Returns: 按大小写精确匹配的结果。 |
| Method | `RunAsync(GodotHostLifecycle lifecycle, Func<CancellationToken, Task> test, TimeSpan timeout)` | 以超时令牌执行验收并通过宿主记录异常和非零退出码。 Returns: 宿主退出码，异常或超时为非零。 |
| Method | `ValidateArguments(IEnumerable<AcceptanceFlagSpec>)` | Inherited documentation. |
| Method | `Value(string flag)` | 读取紧邻参数的值，缺少值返回空。 Returns: 首个匹配后的值，缺失时为空。 |
| Method | `WaitFramesAsync(Node node, int count, CancellationToken cancellationToken)` | 等待指定数量的处理帧。 Returns: 指定帧数结束时完成的任务。 |

### `GodotDebugConsoleLabels` {#type-gframework-godot-testing-godotdebugconsolelabels}

配置 `GodotDebugConsoleOverlay` 的可本地化界面文案，支持宿主在语言切换时动态刷新。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ClearButton` | 清空日志按钮文本。 |
| Property | `CloseButton` | 关闭控制台按钮文本。 |
| Property | `CopiedMessage` | 复制成功提示文案。 |
| Property | `CopyButton` | 复制日志按钮文本。 |
| Property | `ExportButton` | 导出日志按钮文本。 |
| Property | `InputPlaceholder` | 命令行输入框占位提示文本。 |
| Property | `Title` | 控制台标题栏文本。 |
| Property | `WelcomeMessage` | 初始欢迎日志行。 |

### `GodotDebugConsoleOptions` {#type-gframework-godot-testing-godotdebugconsoleoptions}

配置 `GodotDebugConsoleOverlay` 的命令执行器、补全提供器、样式与容量限制。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AsyncCommandExecutor` | 获取或设置可选的异步命令执行回调；设置后优先于 `GodotDebugConsoleOptions.Registry` 执行。 |
| Property | `CompletionProvider` | 获取或设置可选的自定义补全建议提供器；为空时自动从 `GodotDebugConsoleOptions.Registry` 生成前缀补全。 |
| Property | `ExportLogHandler` | 获取或设置可选的日志导出回调，接收纯文本日志并返回导出路径。 |
| Property | `Labels` | 获取或设置初始界面文案配置。 |
| Property | `Layer` | 获取或设置 `CanvasLayer.Layer` 层级（默认 `110`）。 |
| Property | `MaxHistoryEntries` | 获取或设置保留的最大历史命令条数（默认 `64`）。 |
| Property | `MaxLogLines` | 获取或设置保留的最大纯文本日志行数（默认 `256`）。 |
| Property | `Registry` | 获取或设置可选的内置同步斜杠命令注册表。 |
| Property | `ToggleActionName` | 获取或设置呼出/关闭控制台的 Godot 动作名称（为空时默认响应 `Key.Quoteleft` 与 `Key.F10`）。 |

### `GodotDebugConsoleOverlay` {#type-gframework-godot-testing-godotdebugconsoleoverlay}

通用下拉式斜杠命令调试控制台覆盖层（`CanvasLayer`）： 原生接入 `SlashCommandRegistry` 或异步命令执行器，支持历史记录上下翻阅、Tab 前缀补全、 日志复制/导出/清空与开关焦点恢复，且不绑定任何特定游戏美术风格。

> 控制台打开时会通过全屏 `MouseFilterEnum.Stop` 透明遮罩拦截全部 GUI 与 `Node._UnhandledInput(InputEvent)` 鼠标事件，并在 `Node._Input(InputEvent)` 阶段直接消费面板区域外的鼠标按下与移动事件； 面板区域内的鼠标事件会保留进入 Godot GUI 阶段以维持按钮、输入框与日志选择交互。若游戏世界脚本在 `Node._Input(InputEvent)` 直接监听鼠标点击，应同时订阅 `GodotDebugConsoleOverlay.OpenStateChanged` 或检查 `GodotDebugConsoleOverlay.IsOpen` 暂停世界输入。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CommandHistory` | 获取当前历史命令列表只读视图。 |
| Property | `IsOpen` | 获取控制台当前是否处于打开状态。 |
| Property | `LogLines` | 获取当前缓冲的纯文本日志行只读视图。 |
| Method | `_Input(InputEvent)` | Inherited documentation. |
| Method | `_Process(double)` | Inherited documentation. |
| Method | `_Ready()` | Inherited documentation. |
| Method | `_UnhandledInput(InputEvent)` | Inherited documentation. |
| Method | `AppendLine(string message, string hexColor)` | 向控制台输出一行带十六进制颜色的文本并写入纯文本环形缓冲。 |
| Method | `ApplyLabels(GodotDebugConsoleLabels labels)` | 更新控制台的可本地化文案（例如在语言切换回调中调用）。 |
| Method | `ClearOutput()` | 清空控制台输出缓冲区与视图。 |
| Method | `Close()` | 关闭控制台并恢复打开前的控件焦点。 |
| Method | `Configure(GodotDebugConsoleOptions options)` | 使用新选项配置控制台，并刷新文案与导出按钮可用状态。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GetPlainTextLog()` | 返回所有缓冲日志拼接而成的纯文本。 Returns: 按换行符拼接的日志文本。 |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `Open()` | 打开控制台并聚焦命令行输入框。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SubmitCommandAsync(string rawInput)` | 提交并执行一行斜杠命令（可由 UI 回车或自动化验收脚本直接调用）。 Returns: 结构化命令执行结果。 |
| Method | `Toggle()` | 切换控制台显隐状态。 |
| Event | `OpenStateChanged` | 当控制台打开或关闭状态发生变化时触发；订阅方可通过 `GodotDebugConsoleOverlay.IsOpen` 读取最新状态。 |
| Field | `CachedNames.Panel` | 面板样式盒主题名。 |
| Field | `CachedNames.Separation` | 容器子项间距主题常量名。 |

### `GodotDebugConsoleOverlay.MethodName` {#type-gframework-godot-testing-godotdebugconsoleoverlay-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_Input` | Cached name for the '_Input' method. |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `_UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `AcceptSelectedSuggestion` | Cached name for the 'AcceptSelectedSuggestion' method. |
| Field | `AppendLine` | Cached name for the 'AppendLine' method. |
| Field | `ApplyIncrementalOutputUpdate` | Cached name for the 'ApplyIncrementalOutputUpdate' method. |
| Field | `BuildHeaderRow` | Cached name for the 'BuildHeaderRow' method. |
| Field | `BuildInputEdit` | Cached name for the 'BuildInputEdit' method. |
| Field | `BuildOutputView` | Cached name for the 'BuildOutputView' method. |
| Field | `BuildSuggestionList` | Cached name for the 'BuildSuggestionList' method. |
| Field | `BuildVisualTree` | Cached name for the 'BuildVisualTree' method. |
| Field | `ClearOutput` | Cached name for the 'ClearOutput' method. |
| Field | `Close` | Cached name for the 'Close' method. |
| Field | `CreateDefaultPanelStyle` | Cached name for the 'CreateDefaultPanelStyle' method. |
| Field | `FlushBufferedLinesToOutputView` | Cached name for the 'FlushBufferedLinesToOutputView' method. |
| Field | `FocusInputLine` | Cached name for the 'FocusInputLine' method. |
| Field | `GetPlainTextLog` | Cached name for the 'GetPlainTextLog' method. |
| Field | `HandleOpenKeyInput` | Cached name for the 'HandleOpenKeyInput' method. |
| Field | `HasActiveOutputSelection` | Cached name for the 'HasActiveOutputSelection' method. |
| Field | `HideSuggestions` | Cached name for the 'HideSuggestions' method. |
| Field | `IsPointInsideConsolePanel` | Cached name for the 'IsPointInsideConsolePanel' method. |
| Field | `IsToggleTriggered` | Cached name for the 'IsToggleTriggered' method. |
| Field | `MoveSuggestionSelection` | Cached name for the 'MoveSuggestionSelection' method. |
| Field | `NavigateHistory` | Cached name for the 'NavigateHistory' method. |
| Field | `OnCopyPressed` | Cached name for the 'OnCopyPressed' method. |
| Field | `OnExportPressed` | Cached name for the 'OnExportPressed' method. |
| Field | `OnInputSubmitted` | Cached name for the 'OnInputSubmitted' method. |
| Field | `OnSuggestionActivated` | Cached name for the 'OnSuggestionActivated' method. |
| Field | `Open` | Cached name for the 'Open' method. |
| Field | `RecordHistory` | Cached name for the 'RecordHistory' method. |
| Field | `RefreshSuggestions` | Cached name for the 'RefreshSuggestions' method. |
| Field | `ResolveToggleActionName` | Cached name for the 'ResolveToggleActionName' method. |
| Field | `SetButtonText` | Cached name for the 'SetButtonText' method. |
| Field | `ShouldConsumeMouseInInput` | Cached name for the 'ShouldConsumeMouseInInput' method. |
| Field | `Toggle` | Cached name for the 'Toggle' method. |

### `GodotDebugConsoleOverlay.PropertyName` {#type-gframework-godot-testing-godotdebugconsoleoverlay-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_cachedToggleAction` | Cached name for the '_cachedToggleAction' field. |
| Field | `_cachedToggleActionName` | Cached name for the '_cachedToggleActionName' field. |
| Field | `_clearButton` | Cached name for the '_clearButton' field. |
| Field | `_closeButton` | Cached name for the '_closeButton' field. |
| Field | `_copyButton` | Cached name for the '_copyButton' field. |
| Field | `_exportButton` | Cached name for the '_exportButton' field. |
| Field | `_historyCursor` | Cached name for the '_historyCursor' field. |
| Field | `_historyDraft` | Cached name for the '_historyDraft' field. |
| Field | `_inputEdit` | Cached name for the '_inputEdit' field. |
| Field | `_outputView` | Cached name for the '_outputView' field. |
| Field | `_outputViewDirty` | Cached name for the '_outputViewDirty' field. |
| Field | `_panel` | Cached name for the '_panel' field. |
| Field | `_previousFocusOwner` | Cached name for the '_previousFocusOwner' field. |
| Field | `_suggestionList` | Cached name for the '_suggestionList' field. |
| Field | `_titleLabel` | Cached name for the '_titleLabel' field. |
| Field | `IsOpen` | Cached name for the 'IsOpen' property. |

### `GodotDebugConsoleOverlay.SignalName` {#type-gframework-godot-testing-godotdebugconsoleoverlay-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotDebugConsoleSuggestion` {#type-gframework-godot-testing-godotdebugconsolesuggestion}

表示调试控制台输入补全浮窗中的单条候选建议项。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDebugConsoleSuggestion(string InsertText, string DisplayText, string Description, bool AppendSpaceOnAccept)` | 表示调试控制台输入补全浮窗中的单条候选建议项。 |
| Property | `AppendSpaceOnAccept` | 采纳后是否自动追加空格以继续输入下一个参数。 |
| Property | `Description` | 可选的右侧说明文案。 |
| Property | `DisplayText` | 展示给用户的候选标签文本（为空时默认回退到 `InsertText`）。 |
| Property | `InsertText` | 采纳该建议时写入输入框的文本。 |

### `GodotDevCommandResult` {#type-gframework-godot-testing-godotdevcommandresult}

表示宿主自定义开发脚本命令的执行结果。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevCommandResult(bool Succeeded, string Message, string ArtifactPath)` | 表示宿主自定义开发脚本命令的执行结果。 |
| Property | `ArtifactPath` | 可选的产出物完整路径。 |
| Property | `Message` | 可选的状态或错误消息。 |
| Property | `Succeeded` | 命令是否成功执行。 |
| Method | `Fail(string message)` | 创建失败结果。 Returns: 失败状态的命令结果。 |
| Method | `Ok(string message, string artifactPath)` | 创建成功结果。 Returns: 成功状态的命令结果。 |

### `GodotDevScriptCommand` {#type-gframework-godot-testing-godotdevscriptcommand}

表示由 `GodotDevScriptParser` 解析出的单条开发脚本命令。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptCommand(int Index, string RawLine, string Verb, IReadOnlyList<string> Arguments)` | 表示由 `GodotDevScriptParser` 解析出的单条开发脚本命令。 |
| Property | `Arguments` | 命令参数列表。 |
| Property | `Index` | 1-based 命令序号。 |
| Property | `RawLine` | 规范化后的原始命令文本。 |
| Property | `Verb` | 命令动词（首个词元）。 |

### `GodotDevScriptJsonContext` {#type-gframework-godot-testing-godotdevscriptjsoncontext}

零反射开发脚本报告与单画面 UI 审计 JSON 序列化上下文。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptJsonContext()` | Inherited documentation. |
| Constructor | `GodotDevScriptJsonContext(JsonSerializerOptions)` | Inherited documentation. |
| Property | `Boolean` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `Default` | The default `JsonSerializerContext` associated with a default `JsonSerializerOptions` instance. |
| Property | `Double` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `GeneratedSerializerOptions` | The source-generated options associated with this context. |
| Property | `GodotDevScriptReport` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `GodotDevScriptStepResult` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `Int32` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `Int64` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `IReadOnlyDictionaryStringString` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `IReadOnlyListGodotDevScriptStepResult` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `IReadOnlyListUiReadabilityIssue` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `String` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `UiAuditScreenEntry` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `UiContrastSummary` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `UiReadabilityIssue` | Defines the source generated JSON serialization contract metadata for a given type. |
| Method | `GetTypeInfo(Type)` | Inherited documentation. |

### `GodotDevScriptOptions` {#type-gframework-godot-testing-godotdevscriptoptions}

配置 `GodotDevScriptRunner` 的宿主回调、超时与报告输出选项。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DumpStateJsonAsync` | 宿主运行期状态 JSON 导出器，供内置 `dump-state` 命令调用。 |
| Property | `ExecuteCommandAsync` | 宿主自定义命令处理器；当命令动词非内置指令时调用。 |
| Property | `ReportOutputPath` | 可选的结构化执行报告 JSON 输出路径。 |
| Property | `ResolveAuditRoot` | 可选的 UI 审计根节点解析器；未指定时默认使用当前宿主节点。 |
| Property | `ResolveUiReadabilityOptions` | 可选的 UI 可读性审计配置解析器，供内置 `ui-audit` 命令调用。 |
| Property | `StepTimeout` | 单步命令的最大执行超时，默认 30 秒。 |
| Property | `StopOnError` | 遇单步失败时是否立即中止后续步骤，默认 `true`。 注意：单步超时因底层宿主回调可能仍在运行，始终中止后续步骤以避免并发竞争。 |

### `GodotDevScriptParser` {#type-gframework-godot-testing-godotdevscriptparser}

纯托管开发探测脚本词法解析器：支持分号与换行分隔、单双引号参数、转义与注释行。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Parse(string script)` | 将脚本源码解析为按序编号的命令列表。 Returns: 不可变命令列表；空白脚本返回空列表。 |
| Method | `TryParseWaitDuration(string token, ref int frames, ref int milliseconds)` | 解析 `wait` 命令的时长参数（如 `30f`、`250ms` 或裸整数帧数 `10`）。 Returns: 格式有效且非负时返回 `true`。 |

### `GodotDevScriptReport` {#type-gframework-godot-testing-godotdevscriptreport}

汇总一次 `GodotDevScriptRunner` 脚本执行的完整报告。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptReport(int SchemaVersion, bool Ok, string GeneratedAtUtc, double TotalDurationMs, int PassedSteps, int FailedSteps, IReadOnlyList<GodotDevScriptStepResult> Steps)` | 汇总一次 `GodotDevScriptRunner` 脚本执行的完整报告。 |
| Property | `FailedSteps` | 失败步骤数。 |
| Property | `GeneratedAtUtc` | UTC ISO-8601 生成时间。 |
| Property | `Ok` | 是否全部步骤均成功完成。 |
| Property | `PassedSteps` | 通过步骤数。 |
| Property | `SchemaVersion` | 报告结构版本号。 |
| Property | `Steps` | 各步骤执行明细。 |
| Property | `TotalDurationMs` | 脚本总耗时（毫秒）。 |
| Method | `ToJson()` | 使用零反射 JSON 源生成上下文序列化当前报告。 Returns: 格式化后的 UTF-8 JSON 字符串。 |

### `GodotDevScriptRunner` {#type-gframework-godot-testing-godotdevscriptrunner}

在 Godot 运行时宿主线程上执行非交互式开发探测脚本：串联帧等待、视口截图、UI 可读性审计、 宿主状态导出与自定义调试命令，并输出结构化 JSON 报告。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `RunAsync(Node host, Viewport viewport, string script, GodotDevScriptOptions options, CancellationToken cancellationToken)` | 按序执行脚本中的所有命令并返回结构化报告。 Returns: 包含所有步骤状态与产出物路径的执行报告。 |

### `GodotDevScriptStepResult` {#type-gframework-godot-testing-godotdevscriptstepresult}

记录开发脚本单步命令的执行状态、耗时与产出物。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptStepResult(int Index, string Command, bool Succeeded, double DurationMs, string Message, string ArtifactPath)` | 记录开发脚本单步命令的执行状态、耗时与产出物。 |
| Property | `ArtifactPath` | 可选产出物路径。 |
| Property | `Command` | 执行的原始命令文本。 |
| Property | `DurationMs` | 步骤耗时（毫秒）。 |
| Property | `Index` | 1-based 步骤序号。 |
| Property | `Message` | 可选输出或失败原因。 |
| Property | `Succeeded` | 该步骤是否成功。 |

### `GodotUiReadabilityProbe` {#type-gframework-godot-testing-godotuireadabilityprobe}

在 Godot 场景树与渲染视口帧缓冲上执行自动化 UI 可读性审计：覆盖空屏、非祖先重叠、视口裁切、 文本截断、未本地化键名/禁用词、过小按钮目标、HUD 占屏比与 WCAG 2.1 像素对比度采样。

> 场景树遍历与视口截图读取必须在 Godot 主线程执行；内部正则表达式缓存为线程安全且带上限（128 条）的不可变只读 `Regex` 实例集合，超出上限的模式会直接按需编译且不写入缓存，避免长生命周期内存增长。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `InspectScreen(Node auditRoot, Viewport viewport, string screenId, string imagePath, UiReadabilityOptions options, string title, Image capturedImage, IReadOnlyDictionary<string, string> metadata)` | 对指定节点子树与当前视口图像执行完整可读性检查并返回结构化条目。 Returns: 包含所有检测指标与问题列表的审计条目。 |
| Method | `WriteManifest(string outputDirectory, Vector2I resolution, IReadOnlyList<UiAuditScreenEntry> screens)` | 将多画面审计结果序列化并写入目标目录下的 `audit_manifest.json`。 Returns: 落盘后的 `audit_manifest.json` 完整路径。 |

### `IAcceptanceContext` {#type-gframework-godot-testing-iacceptancecontext}

可注入 DI 容器的只读验收与命令行上下文契约，避免业务服务直接重复解析 `OS.GetCmdlineUserArgs()`。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Arguments` | 获取启动时捕获的只读用户命令行参数副本。 |
| Property | `IsIsolated` | 获取当前运行是否处于隔离验收模式（内存存储、静音与隔离网络/发现）。 |
| Method | `Has(string flag)` | 检查命令行参数中是否精确包含指定标志。 Returns: 包含时返回 `true`。 |
| Method | `ValidateArguments(IEnumerable<AcceptanceFlagSpec> specs)` | 按已声明的标志规格校验当前命令行参数，检测未知标志、缺失必需值及未预期的孤立位置参数。 Returns: 结构化校验结果。 |
| Method | `Value(string flag)` | 读取紧跟在指定标志之后的非标志参数值；不存在或缺失值时返回 `null`。 Returns: 参数值或 `null`。 |

### `UiAuditJsonContext` {#type-gframework-godot-testing-uiauditjsoncontext}

零反射 `UiAuditJsonContext.UiAuditManifest` JSON 序列化上下文。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiAuditJsonContext()` | Inherited documentation. |
| Constructor | `UiAuditJsonContext(JsonSerializerOptions)` | Inherited documentation. |
| Property | `Boolean` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `Default` | The default `JsonSerializerContext` associated with a default `JsonSerializerOptions` instance. |
| Property | `Double` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `GeneratedSerializerOptions` | The source-generated options associated with this context. |
| Property | `Int32` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `Int64` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `IReadOnlyDictionaryStringString` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `IReadOnlyListUiAuditScreenEntry` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `IReadOnlyListUiReadabilityIssue` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `String` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `UiAuditManifest` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `UiAuditScreenEntry` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `UiContrastSummary` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `UiReadabilityIssue` | Defines the source generated JSON serialization contract metadata for a given type. |
| Method | `GetTypeInfo(Type)` | Inherited documentation. |

### `UiAuditManifest` {#type-gframework-godot-testing-uiauditmanifest}

多画面 UI 可读性审计清单根对象（落盘为 `audit_manifest.json`）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiAuditManifest(int, string, int, int, string, bool, int, int, IReadOnlyList<UiAuditScreenEntry>)` | 多画面 UI 可读性审计清单根对象（落盘为 `audit_manifest.json`）。 |

### `UiAuditScreenEntry` {#type-gframework-godot-testing-uiauditscreenentry}

单个审计画面的完整布局、像素、对比度与可选业务元数据条目。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiAuditScreenEntry(string, string, string, int, int, long, bool, double, double, int, double, int, int, int, int, int, int, int, int, UiContrastSummary, IReadOnlyList<UiReadabilityIssue>, IReadOnlyDictionary<string, s...` | 单个审计画面的完整布局、像素、对比度与可选业务元数据条目。 |

### `UiContrastSummary` {#type-gframework-godot-testing-uicontrastsummary}

单帧渲染图 WCAG 2.1 对比度采样汇总。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiContrastSummary(int EvaluatedLabels, double MinContrastRatio, double MeanContrastRatio, int LowContrastCount, int CriticalContrastCount)` | 单帧渲染图 WCAG 2.1 对比度采样汇总。 |
| Property | `CriticalContrastCount` | 低于严重低对比度阈值的标签数。 |
| Property | `EvaluatedLabels` | 参与对比度采样的可见文本标签数量。 |
| Property | `LowContrastCount` | 低于最低可读阈值的标签数。 |
| Property | `MeanContrastRatio` | 采样到的平均对比度比值（无样本时为 `0`）。 |
| Property | `MinContrastRatio` | 采样到的最低对比度比值（无样本时为 `0`）。 |

### `UiReadabilityAnalyzer` {#type-gframework-godot-testing-uireadabilityanalyzer}

纯托管 UI 可读性几何与像素指标计算内核，与原生场景树解耦，便于单元测试与跨工程复用。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AnalyzePixelBlankness(ReadOnlySpan<Color> sampledPixels, double minLumaStdDev, double minNonBlackRatio)` | 统计抽样像素的亮度标准差、非黑像素占比与量化色数，用于判定渲染帧是否为空屏或纯黑屏。 Returns: 包含非空判定、亮度标准差、非黑比例与量化色数的元组。 |
| Method | `ComputeContrastRatio(double luminanceA, double luminanceB)` | 按 WCAG 2.1 公式计算两种相对亮度之间的对比度比值（范围 `[1, 21]`）。 Returns: 对比度比值。 |
| Method | `ComputeHudCoveragePercent(IReadOnlyList<Rect2> hudRects, Rect2 viewportRect)` | 通过均匀网格并集采样估算一组 HUD 区域占据视口面积的百分比（避免重叠面板重复计数）。 Returns: HUD 覆盖百分比（`0..100`）。 |
| Method | `ComputeOverlapRatio(Rect2 first, Rect2 second)` | 计算两个矩形的交集面积占较小矩形面积的比例（范围 `[0, 1]`）。 Returns: 重叠比例；任一矩形面积非正或无交集时返回 `0`。 |
| Method | `ComputeRelativeLuminance(Color color)` | 按 WCAG 2.1 定义将 sRGB 颜色转换为线性相对亮度（范围 `[0, 1]`）。 Returns: 相对亮度值。 |
| Method | `FindForbiddenTextToken(string text, IReadOnlyList<Regex> rawKeyRegexes, IReadOnlyList<string> forbiddenSubstrings)` | 检查可见文本是否命中未本地化键名正则或禁用子串。 Returns: 命中的首个违规标记；未命中时返回 `null`。 |
| Method | `IsFontSizeTooSmall(int effectiveFontSizePx, int? minFontSizePx)` | 判定文本控件有效字号是否低于可选最小可读字号下限。 Returns: 低于下限时返回 `true`。 |
| Method | `IsHudCoverageExceeded(double coveragePercent, double? maxCoveragePercent)` | 判定 HUD 占屏百分比是否超过可选上限阈值。 Returns: 超过上限时返回 `true`。 |
| Method | `IsLineLengthExceeded(string text, int? maxLineLengthChars)` | 判定未自动换行的单行文本是否超过可选最大行长上限。 Returns: 任一行超过上限时返回 `true`。 |
| Method | `IsOutsideViewport(Rect2 controlRect, Rect2 viewportRect, float tolerancePx)` | 判断控件矩形是否超出视口可见边界（允许指定像素容差）。 Returns: 超出任一边界时返回 `true`。 |

### `UiReadabilityIssue` {#type-gframework-godot-testing-uireadabilityissue}

单条 UI 可读性或布局检测记录。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiReadabilityIssue(string Severity, string Category, string NodePath, string Message)` | 单条 UI 可读性或布局检测记录。 |
| Property | `Category` | 问题分类（例如 `blank_frame`、`overlap`、`viewport_clip`、`truncation`、`unlocalized`、`small_target`、`contrast`）。 |
| Property | `Message` | 简洁可诊断的问题说明。 |
| Property | `NodePath` | 触发问题的节点路径或区域标识。 |
| Property | `Severity` | 严重级别：`"error"` 或 `"warning"`。 |

### `UiReadabilityOptions` {#type-gframework-godot-testing-uireadabilityoptions}

配置 `GodotUiReadabilityProbe` 的检测阈值、作用域过滤与文本规则。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CriticalWcagContrast` | 文本 WCAG 2.1 严重低对比度阈值，默认 `2.0`。 |
| Property | `DisallowEmptyInteractiveLabels` | 是否禁止可见且未禁用的无图标按钮显示空白文案，默认 `false`。 |
| Property | `ForbiddenSubstrings` | 禁止出现在玩家可见文本中的原始子串列表（例如占位符或内部开发术语）。 |
| Property | `HudRegionNames` | 用于统计 HUD 屏幕占比的顶层区域节点名称列表（为空时跳过占比统计）。 |
| Property | `IgnoredControlNames` | 跳过重叠/裁切检查的结构性容器或全屏遮罩节点名称列表。 |
| Property | `IgnoredSubtreeNames` | 跳过重叠/裁切检查的子树根节点名称列表（匹配节点本身及其全部后代均跳过检查）。 |
| Property | `MaxHudCoveragePercent` | 可选的 HUD 最大屏幕占比阈值（百分比，如 `35.0`）；启用后若 `HudCoveragePercent` 超出该阈值将上报 `hud_coverage_exceeded` 错误。 |
| Property | `MaxTextLineLengthChars` | 可选的未换行单行标签最大字符长度上限（如 `120`）；启用后超出上限的可见标签将上报 `line_too_long` 告警。 |
| Property | `MinBlankLumaStdDev` | 判定渲染帧非纯色/非空屏的最低亮度标准差，默认 `0.008`。 |
| Property | `MinButtonHeight` | 交互按钮最小建议高度（像素），默认 `22f`。 |
| Property | `MinButtonWidth` | 交互按钮最小建议宽度（像素），默认 `24f`。 |
| Property | `MinFontSizePx` | 可选的最小可见字号下限（像素，如 `12`）；启用后若可见文本控件有效字号低于该值将上报 `font_too_small` 告警。 |
| Property | `MinNonBlackRatio` | 判定渲染帧非黑屏的最低非黑像素比例，默认 `0.01`。 |
| Property | `MinWcagContrast` | 文本 WCAG 2.1 最低可读对比度告警阈值，默认 `3.0`。 |
| Property | `ModalScopeNames` | 按优先级顺序排列的模态覆盖层节点名称列表；匹配首个当前可见的模态子树，避免被遮挡底层控件产生误报。 |
| Property | `OverlapCandidateFilter` | 可选的重叠检查候选控件过滤器；非空时替代默认叶控件集合以决定参与重叠检查的可见控件。 |
| Property | `OverlapExemption` | 可选的重叠豁免谓词；返回 `true` 时忽略指定两个控件之间的预期重叠（如容器背景与覆盖瓦片）。 |
| Property | `OverlapThreshold` | 非祖先控件交集面积占较小控件面积的告警阈值，默认 `0.15f`（15%）。 |
| Property | `RawKeyRegexPatterns` | 用于检测未本地化原始键名的正则表达式列表（例如 `\bl10n\.[a-z0-9_.]+\b`）。 |
| Property | `RequireFocusVisibleOnInteractive` | 是否要求所有可见且未禁用的交互按钮开启焦点模式（非 `FocusModeEnum.None`），默认 `false`。 |
| Property | `SkipScrollClippedControls` | 是否跳过位于 `ScrollContainer` 可视区之外的裁剪控件，默认 `true`。 |
| Property | `TruncationTolerancePx` | 标签最小尺寸超过实际尺寸的截断判定容差，默认 `2f`。 |
| Property | `ViewportClipTolerancePx` | 视口边界裁切检测的像素容差，默认 `2f`。 |

## `GFramework.Godot.Text` {#ns-gframework-godot-text}

### `DefaultRichTextEffectRegistry` {#type-gframework-godot-text-defaultrichtexteffectregistry}

默认的富文本效果注册表。 该实现仅负责内置效果键的解析，不处理业务层文本构建或配置持久化。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateEffect(string key, bool animatedEffectsEnabled)` | 根据效果键创建单个效果实例。 Returns: 解析成功时返回效果实例；否则返回 `null`。 |
| Method | `CreateEffects(RichTextProfile profile, bool animatedEffectsEnabled)` | 创建当前配置对应的全部效果实例。 Returns: 内置效果实例集合。 |

### `GfRichTextLabel` {#type-gframework-godot-text-gfrichtextlabel}

GFramework 提供的组合式富文本标签宿主。 该类型只负责桥接 Godot 的 `RichTextLabel` 与框架的效果装配逻辑，不承载具体效果实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AnimatedEffectsEnabled` | 获取或设置是否允许字符级动态效果实际生效。 关闭后仍然会安装对应标签，使富文本内容保持可解析。 |
| Property | `EffectRegistry` | 获取当前使用的效果注册表。 |
| Property | `EnableFrameworkEffects` | 获取或设置是否启用框架管理的富文本效果装配。 关闭后只会停止框架效果安装，不会覆盖调用方手动维护的其他 BBCode 解析状态。 |
| Property | `Profile` | 获取或设置当前标签使用的效果配置。 为空时将回退到内置默认配置。 |
| Method | `_Ready()` | 节点就绪时初始化控制器并安装效果集合。 |
| Method | `ApplyEffects(RichTextEffectPlan profile, bool animatedEffectsEnabled)` | 根据控制器提供的配置参数在适配层实例化 Godot 原生效果，并写回标签宿主。 这样控制器与测试替身不需要直接触碰 `RichTextEffect` 或 `Array`，而真正依赖 Godot runtime 的工作只发生在节点边界上。 |
| Method | `ClearCustomEffects()` | 清空标签当前持有的自定义效果集合。 |
| Method | `EnsureController()` | 获取或创建控制器实例。 Returns: 组合式装配控制器。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RefreshFrameworkEffects()` | 手动刷新框架效果集合。 当调用方在运行时替换配置或切换动画开关时，可通过该方法同步宿主状态。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `GfRichTextLabel.MethodName` {#type-gframework-godot-text-gfrichtextlabel-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `RefreshFrameworkEffects` | Cached name for the 'RefreshFrameworkEffects' method. |

### `GfRichTextLabel.PropertyName` {#type-gframework-godot-text-gfrichtextlabel-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AnimatedEffectsEnabled` | Cached name for the 'AnimatedEffectsEnabled' property. |
| Field | `EnableFrameworkEffects` | Cached name for the 'EnableFrameworkEffects' property. |
| Field | `Profile` | Cached name for the 'Profile' property. |

### `GfRichTextLabel.SignalName` {#type-gframework-godot-text-gfrichtextlabel-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotTypewriterReveal` {#type-gframework-godot-text-godottypewriterreveal}

将 `TypewriterRevealState` 绑定到 `RichTextLabel` 或 `Label` 的轻薄逐字揭示驱动器， 自动尊重 `GodotUiMotion.GlobalReducedMotion` 并在揭示完成时触发事件。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `State` | 获取底层纯托管打字机状态机。 |
| Method | `Bind(Label label)` | 绑定目标 `Label` 控件。 |
| Method | `Bind(RichTextLabel label)` | 绑定目标 `RichTextLabel` 控件。 |
| Method | `Play(string text, bool? instantOverride)` | 向已绑定标签写入文本并开始逐字揭示（减少动态开启时瞬间完整展示）。 |
| Method | `Skip()` | 立即跳过剩余打字机动画并显示完整文本。 |
| Method | `Update(double deltaSeconds)` | 在 `_Process` 中推进逐字揭示。 |
| Event | `CharactersRevealed` | 当新字符被揭示时触发（可用于触发打字音效）。 |
| Event | `Completed` | 当文本全部揭示完成时触发（每次 `GodotTypewriterReveal.Play(string, bool?)` 至多触发一次）。 |

### `IRichTextEffectHost` {#type-gframework-godot-text-irichtexteffecthost}

抽象可被富文本效果控制器驱动的宿主。 该接口把装配决策从 Godot 原生 `RichTextLabel` 生命周期中解耦出来，便于在纯托管测试中验证开关、 配置回退和注册表替换行为。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BbcodeEnabled` | 获取或设置宿主是否启用 BBCode 解析。 |
| Method | `ApplyEffects(RichTextEffectPlan profile, bool animatedEffectsEnabled)` | 使用给定的配置和动画开关重建宿主上的自定义富文本效果。 纯托管控制器只负责组合刷新参数，适配层负责在真正需要时解析注册表、实例化 Godot 效果对象并写回宿主。 |
| Method | `ClearCustomEffects()` | 清空当前安装到宿主上的自定义富文本效果集合。 关闭框架效果时，控制器会通过该方法显式撤销之前安装的效果。 |

### `IRichTextEffectRegistry` {#type-gframework-godot-text-irichtexteffectregistry}

富文本效果注册表，负责把配置中的效果键解析为可安装的 `RichTextEffect` 实例。

> `RichTextEffectsController` 会在 `GfRichTextLabel` 就绪或显式刷新时调用该注册表，重建 `RichTextLabel.CustomEffects`。 该抽象存在的目的，是把“配置里声明了哪些效果”与“这些效果如何实例化”解耦，使宿主节点、配置资源和测试替身都不必 直接依赖具体内置效果类型。 当项目只需要组合现有标签时，应优先使用 `RichTextProfile`；当项目需要替换内置映射、注入自定义 `RichTextEffect`，或按“动态效果是否启用”的边界切换效果实现时，应实现该接口。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateEffect(string key, bool animatedEffectsEnabled)` | 根据单个效果键创建对应效果实例。 该方法主要用于将配置声明的 key 映射为宿主可安装的单个效果对象。 Returns: 解析成功时返回效果实例；否则返回 `null`。 |
| Method | `CreateEffects(RichTextProfile profile, bool animatedEffectsEnabled)` | 根据指定配置创建完整的效果实例集合。 该方法会在每次宿主刷新时执行，因此实现应保持可重复、确定且与宿主生命周期兼容。 Returns: 可直接写入 `RichTextLabel.CustomEffects` 的效果实例集合。 |

### `RichTextEffectEntry` {#type-gframework-godot-text-richtexteffectentry}

描述一条富文本效果配置项。 该资源只负责声明需要启用的效果键与开关状态，不承担实例创建逻辑。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Enabled` | 获取或设置该配置项是否启用。 |
| Property | `Key` | 获取或设置效果键。 键值由 `IRichTextEffectRegistry` 解析为具体的 `RichTextEffect` 实例。 |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextEffectEntry.MethodName` {#type-gframework-godot-text-richtexteffectentry-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

### `RichTextEffectEntry.PropertyName` {#type-gframework-godot-text-richtexteffectentry-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Enabled` | Cached name for the 'Enabled' property. |
| Field | `Key` | Cached name for the 'Key' property. |

### `RichTextEffectEntry.SignalName` {#type-gframework-godot-text-richtexteffectentry-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `RichTextEffectPlan` {#type-gframework-godot-text-richtexteffectplan}

描述一次富文本效果安装所需的纯托管计划。 该类型用于把控制器与测试替身隔离在 Godot runtime 之外，使刷新决策可以在普通 .NET 测试进程中验证。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextEffectPlan(IReadOnlyList<RichTextEffectPlanEntry> effects)` | 初始化一个富文本效果计划。 |
| Property | `Effects` | 获取当前计划启用的效果条目集合。 |
| Method | `CreateBuiltInDefault()` | 创建包含全部内置效果的默认计划。 Returns: 包含第一阶段全部内置效果键的默认计划。 |
| Method | `FromProfile(RichTextProfile profile)` | 从 Godot 资源配置转换为纯托管计划。 Returns: 与资源配置等价的纯托管计划。 |

### `RichTextEffectPlanEntry` {#type-gframework-godot-text-richtexteffectplanentry}

描述一条纯托管的富文本效果计划项。 控制器与测试替身只关心效果键和启用状态，不需要依赖 Godot 资源对象本身。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextEffectPlanEntry(string Key, bool Enabled)` | 描述一条纯托管的富文本效果计划项。 控制器与测试替身只关心效果键和启用状态，不需要依赖 Godot 资源对象本身。 |
| Property | `Enabled` | 该效果项是否启用。 |
| Property | `Key` | 效果键。 |

### `RichTextEffectsController` {#type-gframework-godot-text-richtexteffectscontroller}

负责把纯托管效果计划和开关装配为宿主标签的实际效果集合。 该控制器是组合式扩展的装配中心，使 `GfRichTextLabel` 保持轻量。

> 初始化控制器实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextEffectsController(IRichTextEffectHost host, Func<RichTextEffectPlan> profileAccessor, Func<bool> frameworkEffectsEnabledAccessor, Func<bool> animatedEffectsEnabledAccessor)` | 负责把纯托管效果计划和开关装配为宿主标签的实际效果集合。 该控制器是组合式扩展的装配中心，使 `GfRichTextLabel` 保持轻量。 |
| Method | `Initialize()` | 初始化并立即刷新宿主标签的效果集合。 |
| Method | `RefreshEffects()` | 根据当前配置和开关重建宿主标签上的 `RichTextLabel.CustomEffects`。 |

### `RichTextMarkup` {#type-gframework-godot-text-richtextmarkup}

提供语义化的富文本标签构建辅助方法。 该工具层用于减少业务代码直接手写原始 BBCode 字符串的重复工作。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Blue(string text)` | 使用 `blue` 标签包裹文本。 Returns: 包裹后的 BBCode 文本。 |
| Method | `CollectEnvironmentPairs(IReadOnlyDictionary<string, object> env)` | 收集并排序可写入 BBCode 的环境参数。 Returns: 按键名稳定排序后的参数集合。 |
| Method | `Color(string text, string tag)` | 使用指定标签包裹文本。 Returns: 包裹后的 BBCode 文本。 |
| Method | `Effect(string text, string tag, IReadOnlyDictionary<string, object> env)` | 使用指定效果标签包裹文本，并可附带参数环境。 环境参数会按键名进行稳定排序，避免不同字典实现导致输出顺序漂移。 Returns: 包裹后的 BBCode 文本。 |
| Method | `EscapeBbcode(string text)` | 转义任意文本中的 BBCode 左方括号（`[` -&gt; `[lb]`），防止玩家昵称、聊天消息或外部数据注入意外的富文本标签。 Returns: 可安全嵌入 Godot `RichTextLabel` BBCode 的转义文本。 |
| Method | `FormatValue(object value)` | 将标签参数值格式化为稳定的 BBCode 字符串表示。 Returns: 适用于 BBCode 参数的字符串。 |
| Method | `Gold(string text)` | 使用 `gold` 标签包裹文本。 Returns: 包裹后的 BBCode 文本。 |
| Method | `Green(string text)` | 使用 `green` 标签包裹文本。 Returns: 包裹后的 BBCode 文本。 |
| Method | `Red(string text)` | 使用 `red` 标签包裹文本。 Returns: 包裹后的 BBCode 文本。 |
| Method | `ValidateToken(string token, string paramName)` | 验证 BBCode 标签或参数键是否满足 token 约束。 |
| Method | `Wrap(string text, string tag)` | 使用指定标签包裹文本。 Returns: 包裹后的 BBCode 文本。 |

### `RichTextProfile` {#type-gframework-godot-text-richtextprofile}

描述一个富文本效果组合配置。 该资源是 Godot 编辑器与场景系统使用的配置载体；运行时控制器会先把它转换为 `RichTextEffectPlan`，再在纯托管边界内完成刷新决策。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Effects` | 获取或设置当前配置启用的效果条目集合。 |
| Method | `CreateBuiltInDefault()` | 创建包含全部内置效果的默认配置。 该方法为第一阶段提供零配置可用的回退组合。 Returns: 包含全部内置效果键的默认配置。 |
| Method | `FromPlan(RichTextEffectPlan plan)` | 从纯托管效果计划创建对应的 Godot 资源配置。 该转换只应发生在真正需要与 Godot 宿主或公开注册表交互的适配层边界上。 Returns: 与计划等价的 Godot 资源配置。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextProfile.MethodName` {#type-gframework-godot-text-richtextprofile-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `CreateBuiltInDefault` | Cached name for the 'CreateBuiltInDefault' method. |

### `RichTextProfile.PropertyName` {#type-gframework-godot-text-richtextprofile-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Effects` | Cached name for the 'Effects' property. |

### `RichTextProfile.SignalName` {#type-gframework-godot-text-richtextprofile-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `TypewriterCharactersRevealedEventArgs` {#type-gframework-godot-text-typewritercharactersrevealedeventargs}

逐字揭示新增可见字符时的事件参数。

> 初始化新增字符揭示事件参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TypewriterCharactersRevealedEventArgs(int revealedCount)` | 逐字揭示新增可见字符时的事件参数。 |
| Property | `RevealedCount` | 获取本帧新增揭示的字符数。 |

### `TypewriterRevealState` {#type-gframework-godot-text-typewriterrevealstate}

纯托管逐字打字机揭示状态机：按 Unicode 标量值（`Rune`）速率与中英文标点停顿推进可见字符计数， 与 Godot `VisibleCharacters` 口径保持一致，并支持无障碍减少动态瞬间揭示与手动快进跳过。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CharactersPerSecond` | 获取或设置每秒揭示字符速率（默认 `42.0` 字符/秒）。 |
| Property | `ClausePauseSeconds` | 获取或设置句中停顿标点（如 `, ; : ， ； ：`）额外停顿秒数（默认 `0.08` 秒）。 |
| Property | `IsCompleted` | 获取当前文本是否已全部揭示完毕。 |
| Property | `Progress` | 获取当前揭示进度（`[0, 1]`）。 |
| Property | `SentencePauseSeconds` | 获取或设置句末标点（如 `. ! ? 。 ！ ？`）额外停顿秒数（默认 `0.18` 秒）。 |
| Property | `TotalCharacters` | 获取当前纯文本总 Unicode 字符数。 |
| Property | `VisibleCharacters` | 获取当前已揭示的可见字符数。 |
| Method | `Advance(double deltaSeconds)` | 按帧时间推进逐字揭示状态。 Returns: 本帧新增揭示的字符数（0 表示无变化）。 |
| Method | `Skip()` | 立即跳过剩余动画并展示全部字符。 Returns: 若本次调用导致可见字符数变化返回 `true`。 |
| Method | `Start(string plainText, bool instant)` | 开启一段新文本的逐字揭示；若 `instant` 为 `true`（如减少动态开启）则立即全部显示。 |

## `GFramework.Godot.Text.Effects` {#ns-gframework-godot-text-effects}

### `RichTextBlueEffect` {#type-gframework-godot-text-effects-richtextblueeffect}

为文本应用蓝色语义高亮。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `TagName` | 获取标签名。 |
| Method | `_ProcessCustomFX(CharFXTransform charFx)` | 应用蓝色颜色效果。 Returns: 始终返回 `true`。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextBlueEffect.MethodName` {#type-gframework-godot-text-effects-richtextblueeffect-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextBlueEffect.PropertyName` {#type-gframework-godot-text-effects-richtextblueeffect-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `TagName` | Cached name for the 'TagName' property. |

### `RichTextBlueEffect.SignalName` {#type-gframework-godot-text-effects-richtextblueeffect-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `RichTextEffectBase` {#type-gframework-godot-text-effects-richtexteffectbase}

富文本效果基类，提供统一的标签命名和环境参数读取辅助逻辑。 该基类只负责 Godot 适配细节，不承载业务语义分层。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bbcode` | 获取 Godot 识别当前效果所需的 `bbcode` 属性。 属性名使用小写是 Godot `RichTextEffect` 的约定，不是框架对公共成员命名的放宽。 |
| Property | `TagName` | 获取当前效果对应的 BBCode 标签名。 |
| Method | `ApplyVisibility(CharFXTransform transform, bool defaultValue)` | 从字符环境参数中应用可见性开关。 |
| Method | `GetBool(CharFXTransform transform, string key, bool defaultValue)` | 尝试从字符环境参数中读取布尔值。 Returns: 最终布尔值；当环境参数不存在或类型不是 `Type.Bool` 时返回默认值。 |
| Method | `GetColor(CharFXTransform transform, string key, Color defaultValue)` | 尝试从字符环境参数中读取颜色值。 Returns: 最终颜色值。 |
| Method | `GetFloat(CharFXTransform transform, string key, float defaultValue)` | 尝试从字符环境参数中读取浮点值。 Returns: 最终浮点值；当环境参数不存在，或类型既不是 `Type.Float` 也不是 `Type.Int` 时返回默认值。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextEffectBase.MethodName` {#type-gframework-godot-text-effects-richtexteffectbase-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ApplyVisibility` | Cached name for the 'ApplyVisibility' method. |
| Field | `GetBool` | Cached name for the 'GetBool' method. |
| Field | `GetColor` | Cached name for the 'GetColor' method. |
| Field | `GetFloat` | Cached name for the 'GetFloat' method. |

### `RichTextEffectBase.PropertyName` {#type-gframework-godot-text-effects-richtexteffectbase-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `bbcode` | Cached name for the 'bbcode' property. |
| Field | `TagName` | Cached name for the 'TagName' property. |

### `RichTextEffectBase.SignalName` {#type-gframework-godot-text-effects-richtexteffectbase-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `RichTextFadeInEffect` {#type-gframework-godot-text-effects-richtextfadeineffect}

为文本提供逐字符淡入效果。

> 初始化淡入效果。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextFadeInEffect(bool animatedEffectsEnabled)` | 为文本提供逐字符淡入效果。 |
| Property | `TagName` | 获取标签名。 |
| Method | `_ProcessCustomFX(CharFXTransform charFx)` | 应用淡入动画。 Returns: 始终返回 `true`。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextFadeInEffect.MethodName` {#type-gframework-godot-text-effects-richtextfadeineffect-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextFadeInEffect.PropertyName` {#type-gframework-godot-text-effects-richtextfadeineffect-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_animatedEffectsEnabled` | Cached name for the '_animatedEffectsEnabled' field. |
| Field | `TagName` | Cached name for the 'TagName' property. |

### `RichTextFadeInEffect.SignalName` {#type-gframework-godot-text-effects-richtextfadeineffect-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `RichTextFlyInEffect` {#type-gframework-godot-text-effects-richtextflyineffect}

为文本提供逐字符飞入效果。

> 初始化飞入效果。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextFlyInEffect(bool animatedEffectsEnabled)` | 为文本提供逐字符飞入效果。 |
| Property | `TagName` | 获取标签名。 |
| Method | `_ProcessCustomFX(CharFXTransform charFx)` | 应用飞入动画。 Returns: 始终返回 `true`。 |
| Method | `EaseOutQuad(float value)` | 计算二次缓出值。 Returns: 缓出后的进度。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextFlyInEffect.MethodName` {#type-gframework-godot-text-effects-richtextflyineffect-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |
| Field | `EaseOutQuad` | Cached name for the 'EaseOutQuad' method. |

### `RichTextFlyInEffect.PropertyName` {#type-gframework-godot-text-effects-richtextflyineffect-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_animatedEffectsEnabled` | Cached name for the '_animatedEffectsEnabled' field. |
| Field | `TagName` | Cached name for the 'TagName' property. |

### `RichTextFlyInEffect.SignalName` {#type-gframework-godot-text-effects-richtextflyineffect-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `RichTextGoldEffect` {#type-gframework-godot-text-effects-richtextgoldeffect}

为文本应用金色语义高亮。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `TagName` | 获取标签名。 |
| Method | `_ProcessCustomFX(CharFXTransform charFx)` | 应用金色颜色效果。 Returns: 始终返回 `true`。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextGoldEffect.MethodName` {#type-gframework-godot-text-effects-richtextgoldeffect-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextGoldEffect.PropertyName` {#type-gframework-godot-text-effects-richtextgoldeffect-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `TagName` | Cached name for the 'TagName' property. |

### `RichTextGoldEffect.SignalName` {#type-gframework-godot-text-effects-richtextgoldeffect-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `RichTextGreenEffect` {#type-gframework-godot-text-effects-richtextgreeneffect}

为文本应用绿色语义高亮。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `TagName` | 获取标签名。 |
| Method | `_ProcessCustomFX(CharFXTransform charFx)` | 应用绿色颜色效果。 Returns: 始终返回 `true`。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextGreenEffect.MethodName` {#type-gframework-godot-text-effects-richtextgreeneffect-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextGreenEffect.PropertyName` {#type-gframework-godot-text-effects-richtextgreeneffect-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `TagName` | Cached name for the 'TagName' property. |

### `RichTextGreenEffect.SignalName` {#type-gframework-godot-text-effects-richtextgreeneffect-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `RichTextJitterEffect` {#type-gframework-godot-text-effects-richtextjittereffect}

为文本提供抖动效果。

> 默认注册表会在每次宿主刷新时为该效果创建独立实例。 `RichTextJitterEffect._ProcessCustomFX(CharFXTransform)` 内部会复用并修改 `RichTextJitterEffect._noise` 的 Seed，因此该类型假定 Godot 在主线程顺序 执行字符效果，不支持跨多个 `RichTextLabel` 共享同一实例，也不保证并发调用下的线程安全。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextJitterEffect(bool animatedEffectsEnabled)` | 初始化抖动效果。 |
| Property | `TagName` | 获取标签名。 |
| Method | `_ProcessCustomFX(CharFXTransform charFx)` | 应用抖动位移。 Returns: 始终返回 `true`。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextJitterEffect.MethodName` {#type-gframework-godot-text-effects-richtextjittereffect-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextJitterEffect.PropertyName` {#type-gframework-godot-text-effects-richtextjittereffect-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_animatedEffectsEnabled` | Cached name for the '_animatedEffectsEnabled' field. |
| Field | `_noise` | Cached name for the '_noise' field. |
| Field | `TagName` | Cached name for the 'TagName' property. |

### `RichTextJitterEffect.SignalName` {#type-gframework-godot-text-effects-richtextjittereffect-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `RichTextRedEffect` {#type-gframework-godot-text-effects-richtextredeffect}

为文本应用红色语义高亮。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `TagName` | 获取标签名。 |
| Method | `_ProcessCustomFX(CharFXTransform charFx)` | 应用红色颜色效果。 Returns: 始终返回 `true`。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextRedEffect.MethodName` {#type-gframework-godot-text-effects-richtextredeffect-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextRedEffect.PropertyName` {#type-gframework-godot-text-effects-richtextredeffect-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `TagName` | Cached name for the 'TagName' property. |

### `RichTextRedEffect.SignalName` {#type-gframework-godot-text-effects-richtextredeffect-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `RichTextSineEffect` {#type-gframework-godot-text-effects-richtextsineeffect}

为文本提供正弦波形的上下漂浮效果。

> 初始化正弦效果。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextSineEffect(bool animatedEffectsEnabled)` | 为文本提供正弦波形的上下漂浮效果。 |
| Property | `TagName` | 获取标签名。 |
| Method | `_ProcessCustomFX(CharFXTransform charFx)` | 应用正弦位移。 Returns: 始终返回 `true`。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `RichTextSineEffect.MethodName` {#type-gframework-godot-text-effects-richtextsineeffect-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextSineEffect.PropertyName` {#type-gframework-godot-text-effects-richtextsineeffect-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_animatedEffectsEnabled` | Cached name for the '_animatedEffectsEnabled' field. |
| Field | `TagName` | Cached name for the 'TagName' property. |

### `RichTextSineEffect.SignalName` {#type-gframework-godot-text-effects-richtextsineeffect-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

## `GFramework.Godot.Typography` {#ns-gframework-godot-typography}

### `GodotLocaleFontStack` {#type-gframework-godot-typography-godotlocalefontstack}

语言感知的 Godot 字体回退栈协调器： 按当前语言代码重排 `FontVariation` 的主字体与回退链顺序（就地更新而不破坏已绑定主题引用与 OpenType 字重轴）， 并可选订阅 `ILocalizationService.LocaleChanged` 自动同步。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CurrentLocale` | 获取最近一次应用的语言代码。 |
| Property | `CurrentTextScale` | 获取最近一次应用的文字缩放倍率（默认 `1.0f`）。 |
| Method | `ApplyTextScale(float textScale)` | 按给定缩放倍率同步更新所有已注册控件的字号覆写。 |
| Method | `Bind(ILocalizationService localization)` | 绑定到统一本地化服务，立即按当前语言同步所有已注册字体槽位，并在后续语言切换时自动刷新。 |
| Method | `ComputeScaledFontSize(int baseSize, float scale, int minSize, int maxSize)` | 按基字号与缩放倍率计算夹取后的整数像素字号（纯托管静态方法，便于单元测试）。 Returns: 夹取后的目标整数像素字号。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `RegisterFontScaleTarget(Control control, int baseFontSize)` | 注册一个接受统一文字缩放管理的控件及其基准字号，后续调用 `GodotLocaleFontStack.ApplyTextScale(float)` 时自动更新其 `font_size` 主题覆写。 |
| Method | `RegisterVariation(FontVariation variation, IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>> localeOverrides, Func<string, Font> fontLoader)` | 注册一个由本栈托管的 `FontVariation` 槽位，每次语言切换时自动按解析出的字体顺序就地刷新其主字体与回退链。 |
| Method | `ResolveFallbackOrder(string locale, IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>> localeOverrides)` | 根据语言代码解析匹配的字体键顺序：先尝试完整语言码（如 `zh-CN` / `zh_CN`），再尝试主语言前缀（如 `zh`），最后回退至默认顺序。 Returns: 按优先级排列的字体键列表。 |
| Method | `ResolveLocaleFamily(string locale)` | 将语言代码归一为规范的主语言家族标识（如 `zh_CN` -&gt; `zh`，`en-US` -&gt; `en`）。 Returns: 小写主语言家族标识；空白时返回空字符串。 |
| Method | `SyncLocale(string locale)` | 按指定语言代码立即同步所有已注册字体槽位；对尚未成功应用的槽位保留同语言重试能力。 |
| Method | `Unbind()` | 解除与本地化服务的语言变更事件订阅。 |

### `GodotTextScaleCoordinator<TRole, TPreset>` {#type-gframework-godot-typography-godottextscalecoordinator-2}

泛型 UI 语义字号与实时档位缩放协调器： 统一驱动活跃 `Theme` 的默认控件字号与已注册 `Control` 实例的语义角色字号/字体覆写， 并在控件退出场景树时自动注销追踪以避免句柄泄漏。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTextScaleCoordinator(TPreset initialPreset, TRole defaultBodyRole, Func<TRole, TPreset, int> sizeResolver, Func<TPreset, TPreset> presetNormalizer, Func<TRole, Font> roleFontResolver, Func<Font> defaultFontResolv...` | 初始化 UI 文字缩放协调器。 |
| Property | `CurrentPreset` | 获取当前生效的全局文字字号档位。 |
| Method | `Apply(Control control, TRole role)` | 为单个控件应用语义字号与可选角色字体，并登记安全的 `Node.TreeExiting` 自动注销追踪。 |
| Method | `RefreshSceneTree()` | 立即按当前档位刷新活跃主题与所有已追踪控件（例如语言字体栈变更后）。 |
| Method | `ResolveSize(TRole role)` | 解析当前档位下指定语义角色的像素字号。 Returns: 解析后的像素字号。 |
| Method | `ResolveSize(TRole role, TPreset preset)` | 解析指定档位与语义角色的像素字号。 Returns: 解析后的像素字号。 |
| Method | `SetPreset(TPreset preset, bool applyToSceneTree)` | 切换全局文字缩放档位，同步更新所有活跃主题与已追踪控件，并在档位变化时触发 `GodotTextScaleCoordinator<T1, T2>.TextSizeChanged`。 |
| Event | `TextSizeChanged` | 当全局文字档位发生实际变更后触发。 |

## `GFramework.Godot.UI` {#ns-gframework-godot-ui}

### `ConfirmDialogArgs` {#type-gframework-godot-ui-confirmdialogargs}

内置确认对话框的打开参数（标题、正文、按钮文案与危险操作语义）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ConfirmDialogArgs(string Title, string Message, string ConfirmText, string CancelText, bool IsDestructive, string SecondaryText)` | 内置确认对话框的打开参数（标题、正文、按钮文案与危险操作语义）。 |
| Property | `CancelText` | 取消按钮显示文本（默认 `"Cancel"`）。 |
| Property | `ConfirmText` | 确认按钮显示文本（默认 `"OK"`）。 |
| Property | `IsDestructive` | 指示确认操作是否具有破坏性（如重置存档、放弃进度），开启后默认聚焦取消按钮并应用警示样式。 |
| Property | `Message` | 对话框正文提示内容。 |
| Property | `SecondaryText` | 可选的第三按钮文案（如三态对话框中的“放弃更改”）；为空时渲染标准双按钮确认框。 |
| Property | `Title` | 对话框标题。 |

### `ConfirmDialogChoice` {#type-gframework-godot-ui-confirmdialogchoice}

表示三态确认对话框（如“保存 / 放弃 / 取消”）的玩家选择结果。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Cancelled` | 取消或通过 Escape 关闭对话框。 |
| Field | `Confirmed` | 点击主确认按钮。 |
| Field | `Secondary` | 点击次级第三按钮（如“不保存直接退出”）。 |

### `GodotAnchoredPopover` {#type-gframework-godot-ui-godotanchoredpopover}

锚定于目标控件矩形旁的自动防越界浮层容器（`PanelContainer`）： 使用 `GodotUiLayoutMeasure.ComputeClampedPopoverRect(Rect2, Vector2, Rect2, float, float)` 自动翻转上下位置并夹取在视口边界内， 支持点击外部区域或按 Escape 自动关闭。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AnchorGap` | 获取或设置浮层与锚点控件之间的间距（像素，默认 `6f`）。 |
| Property | `DismissOnOutsideClick` | 获取或设置是否在点击浮层外部或按下 Escape 时自动关闭（默认 `true`）。 |
| Property | `ViewportMargin` | 获取或设置浮层与视口边缘之间的安全留白（像素，默认 `8f`）。 |
| Method | `_Input(InputEvent)` | Inherited documentation. |
| Method | `_Ready()` | Inherited documentation. |
| Method | `Dismiss()` | 隐藏浮层并触发 `GodotAnchoredPopover.Dismissed` 事件。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `ShowAnchoredTo(Control anchor)` | 相对于指定锚点控件显示并自动定位浮层。 |
| Method | `ShowAtAnchorRect(Rect2 anchorRect)` | 相对于指定全局矩形显示并自动定位浮层。 |
| Event | `Dismissed` | 当浮层被关闭隐藏时触发。 |

### `GodotAnchoredPopover.MethodName` {#type-gframework-godot-ui-godotanchoredpopover-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_Input` | Cached name for the '_Input' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `Dismiss` | Cached name for the 'Dismiss' method. |
| Field | `ShowAnchoredTo` | Cached name for the 'ShowAnchoredTo' method. |
| Field | `ShowAtAnchorRect` | Cached name for the 'ShowAtAnchorRect' method. |

### `GodotAnchoredPopover.PropertyName` {#type-gframework-godot-ui-godotanchoredpopover-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AnchorGap` | Cached name for the 'AnchorGap' property. |
| Field | `DismissOnOutsideClick` | Cached name for the 'DismissOnOutsideClick' property. |
| Field | `ViewportMargin` | Cached name for the 'ViewportMargin' property. |

### `GodotAnchoredPopover.SignalName` {#type-gframework-godot-ui-godotanchoredpopover-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotButtonFeedback` {#type-gframework-godot-ui-godotbuttonfeedback}

单个按钮的交互反馈绑定。重复绑定复用同一实例，节点退出时复位。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Attach(BaseButton button, float hoverScale, float pressedScale, Func<bool> reducedMotion, Action<bool, bool, bool> render)` | 绑定悬停、聚焦与按压。提供 render 时仅报告三种状态，不改动控件布局。 Returns: 已有或新建的绑定，调用 Dispose 解除绑定。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `Reset()` | 立即取消按压反馈，可在切换减少动态选项时调用。 |

### `GodotConfirmDialog` {#type-gframework-godot-ui-godotconfirmdialog}

基于纯 `Control` 的可主题化确认对话框，避免原生 `ConfirmationDialog` 弹出子窗口破坏全屏样式与聚焦。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotConfirmDialog(ConfirmDialogArgs args, UiDialogContext<bool> context, GodotConfirmDialogOptions options)` | 使用打开参数、布尔结果上下文与可选样式选项初始化双态确认对话框。 |
| Constructor | `GodotConfirmDialog(ConfirmDialogArgs args, UiDialogContext<ConfirmDialogChoice> context, GodotConfirmDialogOptions options)` | 使用打开参数、三态选择上下文与可选样式选项初始化三态确认对话框（支持确认 / 次级操作 / 取消）。 |
| Method | `_Notification(int)` | Inherited documentation. |
| Method | `_Ready()` | Inherited documentation. |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GetInitialFocusControl()` | Inherited documentation. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `HandleActionAsync(UiInputAction, CancellationToken)` | Inherited documentation. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `GodotConfirmDialog.MethodName` {#type-gframework-godot-ui-godotconfirmdialog-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_Notification` | Cached name for the '_Notification' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `BuildVisualTree` | Cached name for the 'BuildVisualTree' method. |
| Field | `CreateActionButton` | Cached name for the 'CreateActionButton' method. |
| Field | `CreateDefaultPanelStyle` | Cached name for the 'CreateDefaultPanelStyle' method. |
| Field | `CreateMessageLabel` | Cached name for the 'CreateMessageLabel' method. |
| Field | `CreateTitleLabel` | Cached name for the 'CreateTitleLabel' method. |
| Field | `GetInitialFocusControl` | Cached name for the 'GetInitialFocusControl' method. |
| Field | `UpdateResponsiveWidth` | Cached name for the 'UpdateResponsiveWidth' method. |

### `GodotConfirmDialog.PropertyName` {#type-gframework-godot-ui-godotconfirmdialog-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_cancelButton` | Cached name for the '_cancelButton' field. |
| Field | `_completed` | Cached name for the '_completed' field. |
| Field | `_confirmButton` | Cached name for the '_confirmButton' field. |
| Field | `_messageLabel` | Cached name for the '_messageLabel' field. |
| Field | `_panel` | Cached name for the '_panel' field. |
| Field | `_secondaryButton` | Cached name for the '_secondaryButton' field. |
| Field | `_submitting` | Cached name for the '_submitting' field. |

### `GodotConfirmDialog.SignalName` {#type-gframework-godot-ui-godotconfirmdialog-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotConfirmDialogOptions` {#type-gframework-godot-ui-godotconfirmdialogoptions}

配置 `GodotConfirmDialog` 的主题样式、主题变体与尺寸约束。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CancelButtonThemeTypeVariation` | 获取或设置取消按钮的主题类型变体名称。 |
| Property | `ConfirmButtonThemeTypeVariation` | 获取或设置普通确认按钮的主题类型变体名称。 |
| Property | `CustomizeControls` | 获取或设置可选的自定义控件装饰回调，在控件树构建完成后触发。 |
| Property | `DestructiveButtonThemeTypeVariation` | 获取或设置危险确认按钮的主题类型变体名称。 |
| Property | `MaxWidth` | 获取或设置对话框面板最大宽度（像素，默认 `560f`）。 |
| Property | `MessageThemeTypeVariation` | 获取或设置正文标签的主题类型变体名称（默认 `"ConfirmDialogMessage"`）。 |
| Property | `MinWidth` | 获取或设置对话框面板最小宽度（像素，默认 `420f`）。 |
| Property | `PanelStyle` | 获取或设置可选面板背景样式；为空时使用内置深色卡片样式。 |
| Property | `SecondaryButtonThemeTypeVariation` | 获取或设置三态对话框次级操作按钮的主题类型变体名称。 |
| Property | `TitleThemeTypeVariation` | 获取或设置标题标签的主题类型变体名称（默认 `"ConfirmDialogTitle"`）。 |

### `GodotControllerFamily` {#type-gframework-godot-ui-godotcontrollerfamily}

标识当前活跃的 UI 与游戏控制输入设备家族，用于驱动动态按键图标（Glyph）切换与提示文案。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `GenericGamepad` | 其他未归类的通用手柄。 |
| Field | `KeyboardMouse` | 键盘与鼠标。 |
| Field | `Nintendo` | Nintendo Switch / Pro / Joy-Con 布局手柄。 |
| Field | `PlayStation` | PlayStation DualShock / DualSense 布局手柄。 |
| Field | `SteamDeck` | Steam Deck 内置或 Steam 虚拟手柄布局。 |
| Field | `Xbox` | Xbox / XInput 布局手柄。 |

### `GodotControllerFamilyChangedEventArgs` {#type-gframework-godot-ui-godotcontrollerfamilychangedeventargs}

当活跃输入控制器家族发生变化时发布的事件参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotControllerFamilyChangedEventArgs(GodotControllerFamily previousFamily, GodotControllerFamily currentFamily, int? deviceIndex, string deviceName)` | 当活跃输入控制器家族发生变化时发布的事件参数。 |
| Property | `CurrentFamily` | 获取切换后的控制器家族。 |
| Property | `DeviceIndex` | 获取当前手柄设备索引；键盘鼠标输入时为 `null`。 |
| Property | `DeviceName` | 获取宿主报告的设备名称。 |
| Property | `PreviousFamily` | 获取切换前的控制器家族。 |

### `GodotControllerFamilyDetector` {#type-gframework-godot-ui-godotcontrollerfamilydetector}

根据 Godot `Input.GetJoyName` 与 `Input.GetJoyGuid` 返回的设备信息识别控制器家族。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `DetectFromJoyName(string joyName, string joyGuid)` | 根据手柄名称与可选 GUID 推断所属的 `GodotControllerFamily`。 Returns: 识别到的控制器家族；无法匹配时返回 `GodotControllerFamily.GenericGamepad`。 |

### `GodotFpsOverlay` {#type-gframework-godot-ui-godotfpsoverlay}

轻量级顶层帧率角标浮层（`CanvasLayer`），隐藏时不执行每帧文本分配， 可供宿主直接挂载并绑定到设置项中的帧率显示开关。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CornerPreset` | 获取或设置角标停靠预设（默认 `LayoutPreset.TopRight`）；修改后自动同步锚点与生长方向。 |
| Property | `CustomFormatter` | 获取或设置可选的自定义文本格式化器（参数为 FPS、性能快照与详细指标开关）。 |
| Property | `FontColor` | 获取或设置角标文本颜色。 |
| Property | `FontSize` | 获取或设置角标文本字号（默认 `13`）。 |
| Property | `IsOverlayVisible` | 获取或设置浮层显隐状态；隐藏时自动停止 `_Process` 轮询。 |
| Property | `Margin` | 获取或设置角标距屏幕边缘的像素外边距（默认 `(10, 10)`）。 |
| Property | `PanelStyle` | 获取或设置自定义角标背景样式；为空时使用内置深色半透明圆角样式。 |
| Property | `UpdateIntervalSeconds` | 获取或设置帧率文本刷新周期（秒），默认 `0.25` 秒。 |
| Method | `_Process(double)` | Inherited documentation. |
| Method | `_Ready()` | Inherited documentation. |
| Method | `AttachPerformanceMonitor(IRuntimePerformanceMonitor monitor, bool showDetailedMetrics)` | 可选绑定运行时性能监控器以在角标上追加精简帧耗时与告警计数；未绑定或关闭详情时保持原有纯 FPS 输出。 |
| Method | `FormatDiagnosticFps(double framesPerSecond, RuntimePerformanceSnapshot snapshot, bool showDetails)` | 结合可选性能快照格式化精简诊断帧率文本；未启用详细指标或快照为空时退回 `GodotFpsOverlay.FormatFps(double)`。 Returns: 格式化后的显示文本。 |
| Method | `FormatFps(double framesPerSecond)` | 格式化帧率显示字符串（纯托管辅助方法，便于测试与一致呈现）。 Returns: 格式化后的显示文本。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `GodotFpsOverlay.MethodName` {#type-gframework-godot-ui-godotfpsoverlay-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `ApplyLabelTheme` | Cached name for the 'ApplyLabelTheme' method. |
| Field | `ApplyPanelLayout` | Cached name for the 'ApplyPanelLayout' method. |
| Field | `ApplyPanelTheme` | Cached name for the 'ApplyPanelTheme' method. |
| Field | `CreateDefaultPanelStyle` | Cached name for the 'CreateDefaultPanelStyle' method. |
| Field | `EnsureLabel` | Cached name for the 'EnsureLabel' method. |
| Field | `FormatFps` | Cached name for the 'FormatFps' method. |
| Field | `IsBottomAligned` | Cached name for the 'IsBottomAligned' method. |
| Field | `IsRightAligned` | Cached name for the 'IsRightAligned' method. |
| Field | `RefreshDisplay` | Cached name for the 'RefreshDisplay' method. |
| Field | `SetLabelTextAndResize` | Cached name for the 'SetLabelTextAndResize' method. |

### `GodotFpsOverlay.PropertyName` {#type-gframework-godot-ui-godotfpsoverlay-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_cornerPreset` | Cached name for the '_cornerPreset' field. |
| Field | `_elapsed` | Cached name for the '_elapsed' field. |
| Field | `_fontColor` | Cached name for the '_fontColor' field. |
| Field | `_fontSize` | Cached name for the '_fontSize' field. |
| Field | `_label` | Cached name for the '_label' field. |
| Field | `_lastDisplayedFps` | Cached name for the '_lastDisplayedFps' field. |
| Field | `_margin` | Cached name for the '_margin' field. |
| Field | `_overlayVisible` | Cached name for the '_overlayVisible' field. |
| Field | `_panel` | Cached name for the '_panel' field. |
| Field | `_panelStyle` | Cached name for the '_panelStyle' field. |
| Field | `_showDetailedMetrics` | Cached name for the '_showDetailedMetrics' field. |
| Field | `CornerPreset` | Cached name for the 'CornerPreset' property. |
| Field | `FontColor` | Cached name for the 'FontColor' property. |
| Field | `FontSize` | Cached name for the 'FontSize' property. |
| Field | `IsOverlayVisible` | Cached name for the 'IsOverlayVisible' property. |
| Field | `Margin` | Cached name for the 'Margin' property. |
| Field | `PanelStyle` | Cached name for the 'PanelStyle' property. |
| Field | `UpdateIntervalSeconds` | Cached name for the 'UpdateIntervalSeconds' property. |

### `GodotFpsOverlay.SignalName` {#type-gframework-godot-ui-godotfpsoverlay-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotInputGlyphResolver` {#type-gframework-godot-ui-godotinputglyphresolver}

按动作名称与当前控制器家族动态解析按键提示图标键（Glyph Key），支持按家族显式覆写、默认动作回退及规范化前缀回退。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetFamilyPrefix(GodotControllerFamily family)` | 获取控制器家族对应的规范化图标键前缀。 Returns: 小写 ASCII 前缀标识。 |
| Method | `RegisterDefaultGlyph(string actionName, string glyphKey)` | 为指定动作注册跨家族通用回退图标键（当未配置具体家族覆写时使用）。 Returns: 当前解析器实例，便于链式配置。 |
| Method | `RegisterGlyph(string actionName, GodotControllerFamily family, string glyphKey)` | 为指定动作和控制器家族注册显式图标键覆写。 Returns: 当前解析器实例，便于链式配置。 |
| Method | `ResolveGlyphKey(string actionName, GodotControllerFamily family)` | 解析指定输入动作在给定控制器家族下的图标键。 Returns: 优先返回精确的家族覆写键；其次返回通用默认覆写键；否则返回规范化格式 `"{familyPrefix}.{actionName}"`（例如 `"ps.ui_accept"`）。 |

### `GodotSafeAreaCalculator` {#type-gframework-godot-ui-godotsafeareacalculator}

提供纯托管的屏幕安全区（刘海、圆角、状态栏与手势条）边距计算与视口缩放辅助方法。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CalculateInsets(Rect2I safeArea, Vector2I displaySize, SafeAreaInsets extraPadding, bool applyLeft, bool applyTop, bool applyRight, bool applyBottom)` | 根据物理屏幕尺寸与 `DisplayServer.GetDisplaySafeArea()` 返回的安全矩形计算四边安全边距， 并叠加可选的附加内边距。 Returns: 计算并钳制为非负值后的最终四边边距。 |
| Method | `CalculateScaledInsets(Rect2I safeArea, Vector2I displaySize, Vector2 viewportSize, SafeAreaInsets extraPadding, bool applyLeft, bool applyTop, bool applyRight, bool applyBottom)` | 计算屏幕安全边距，并在显示分辨率与逻辑视口尺寸不一致时按比例缩放到视口坐标系后再叠加附加内边距。 Returns: 按视口比例缩放并叠加附加内边距后的四边边距。 |

### `GodotSafeAreaContainer` {#type-gframework-godot-ui-godotsafeareacontainer}

基于 `MarginContainer` 的安全区自适应容器，自动读取 `DisplayServer.GetDisplaySafeArea()` 并叠加可选的自定义内边距，响应视口尺寸变化实时刷新四边外扩留白。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ApplyBottom` | 获取或设置是否应用底部安全区边距，默认 `true`。 |
| Property | `ApplyLeft` | 获取或设置是否应用左侧安全区边距，默认 `true`。 |
| Property | `ApplyRight` | 获取或设置是否应用右侧安全区边距，默认 `true`。 |
| Property | `ApplyTop` | 获取或设置是否应用顶部安全区边距，默认 `true`。 |
| Property | `CurrentInsets` | 获取最近一次应用到容器上的最终四边边距。 |
| Property | `ExtraPadding` | 获取或设置在屏幕安全区之上额外叠加的四边自定义内边距。 |
| Property | `ScaleToViewport` | 获取或设置是否将物理像素安全区按比例缩放到当前视口逻辑坐标，默认 `true`。 |
| Method | `_EnterTree()` | 进入或重新加入场景树时幂等订阅当前视口尺寸变化并立即刷新安全区边距。 |
| Method | `_ExitTree()` | 离开场景树时解绑视口尺寸变化信号，防止悬空委托。 |
| Method | `_Ready()` | 进入场景树并就绪后确保视口已订阅并立即应用安全区边距。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RefreshSafeArea()` | 立即重新采样当前显示安全区并更新 `MarginContainer` 的四边主题常量覆盖值。 |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `GodotSafeAreaContainer.MethodName` {#type-gframework-godot-ui-godotsafeareacontainer-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `DisconnectViewport` | Cached name for the 'DisconnectViewport' method. |
| Field | `EnsureViewportConnected` | Cached name for the 'EnsureViewportConnected' method. |
| Field | `RefreshSafeArea` | Cached name for the 'RefreshSafeArea' method. |

### `GodotSafeAreaContainer.PropertyName` {#type-gframework-godot-ui-godotsafeareacontainer-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_applyBottom` | Cached name for the '_applyBottom' field. |
| Field | `_applyLeft` | Cached name for the '_applyLeft' field. |
| Field | `_applyRight` | Cached name for the '_applyRight' field. |
| Field | `_applyTop` | Cached name for the '_applyTop' field. |
| Field | `_scaleToViewport` | Cached name for the '_scaleToViewport' field. |
| Field | `_subscribedViewport` | Cached name for the '_subscribedViewport' field. |
| Field | `ApplyBottom` | Cached name for the 'ApplyBottom' property. |
| Field | `ApplyLeft` | Cached name for the 'ApplyLeft' property. |
| Field | `ApplyRight` | Cached name for the 'ApplyRight' property. |
| Field | `ApplyTop` | Cached name for the 'ApplyTop' property. |
| Field | `ScaleToViewport` | Cached name for the 'ScaleToViewport' property. |

### `GodotSafeAreaContainer.SignalName` {#type-gframework-godot-ui-godotsafeareacontainer-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotStickDeadzoneShaper` {#type-gframework-godot-ui-godotstickdeadzoneshaper}

提供摇杆单轴与二维径向死区整形、外圈饱和重映射与非线性响应曲线计算。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ShapeAxis(float rawValue, float innerDeadzone, float outerThreshold, float responseExponent)` | 对单个摇杆或扳机输入轴执行对称死区裁剪、范围重映射与响应曲线整形。 Returns: 整形后的有符号轴值，范围 `[-1, 1]`；非有限输入返回 `0`。 |
| Method | `ShapeStick(Vector2 rawInput, float innerDeadzone, float outerThreshold, float responseExponent)` | 对二维摇杆向量执行径向（圆形）死区裁剪、外圈饱和归一化与响应曲线整形，同时保留方向角精度。 Returns: 整形后的二维摇杆向量，模长不超过 `1`；非有限输入返回 `Vector2.Zero`。 |
| Field | `DefaultInnerDeadzone` | 默认内圈死区阈值。 |
| Field | `DefaultOuterThreshold` | 默认外圈饱和阈值。 |
| Field | `DefaultResponseExponent` | 默认响应曲线指数（1.0 表示线性）。 |

### `GodotStyleBoxFactory` {#type-gframework-godot-ui-godotstyleboxfactory}

基于 `GodotThemeTokens` 构造一致的 `StyleBoxFlat` 与运行期 `Theme` 的样式工厂。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `BuildTheme(GodotThemeTokens tokens, Font defaultFont)` | 根据主题令牌与可选默认字体生成可直接挂载到根控件的 `Theme`。 Returns: 配置好面板、按钮、标签与输入框样式的 `Theme`。 |
| Method | `CreateButtonDisabled(GodotThemeTokens tokens)` | 根据主题令牌创建按钮禁用态样式。 Returns: 按钮禁用态 `StyleBoxFlat`。 |
| Method | `CreateButtonHover(GodotThemeTokens tokens, bool accent)` | 根据主题令牌创建按钮悬停态样式。 Returns: 按钮悬停态 `StyleBoxFlat`。 |
| Method | `CreateButtonNormal(GodotThemeTokens tokens, bool accent)` | 根据主题令牌创建默认按钮样式。 Returns: 按钮常规态 `StyleBoxFlat`。 |
| Method | `CreateButtonPressed(GodotThemeTokens tokens, bool accent)` | 根据主题令牌创建按钮按下态样式。 Returns: 按钮按下态 `StyleBoxFlat`。 |
| Method | `CreateCard(GodotThemeTokens tokens)` | 根据主题令牌创建浮层卡片/弹窗样式。 Returns: 浮层卡片 `StyleBoxFlat`。 |
| Method | `CreateFlat(Color background, Color border, int borderWidth, int cornerRadius, float padX, float padY)` | 创建带边框、圆角与内容内边距的扁平样式盒。 Returns: 配置完成的 `StyleBoxFlat` 实例。 |
| Method | `CreateFocusRing(GodotThemeTokens tokens)` | 根据主题令牌创建聚焦外环样式（透明填充 + 高亮描边）。 Returns: 聚焦环 `StyleBoxFlat`。 |
| Method | `CreateInputField(GodotThemeTokens tokens)` | 根据主题令牌创建文本输入框样式。 Returns: 输入框常规态 `StyleBoxFlat`。 |
| Method | `CreatePanel(GodotThemeTokens tokens)` | 根据主题令牌创建标准面板样式。 Returns: 面板 `StyleBoxFlat`。 |

### `GodotSurfaceMotion` {#type-gframework-godot-ui-godotsurfacemotion}

控件的独立扫光和悬停轨道。仅借用材质，退出场景树后断开引用。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSurfaceMotion(Control owner)` | 绑定当前场景树生命周期。重新进入时重新创建。 |
| Method | `Cancel()` | 停止所有表面动效。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `StartSweep(ShaderMaterial material, double seconds, bool reducedMotion, string parameter)` | 重新开始材质扫光。减少动态时使用静止相位。 |
| Method | `TweenHover(float from, float to, double seconds, Action<float> apply, bool reducedMotion)` | 从当前显示值插值到悬停目标；关闭动效时立即落位。 |

### `GodotThemeTokens` {#type-gframework-godot-ui-godotthemetokens}

通用 Godot UI 主题设计令牌集合：统一描述语义配色、间距、圆角、描边与字号阶梯， 供 `GodotStyleBoxFactory` 与业务控件共享，避免硬编码散落的颜色与边距常量。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Accent` | 获取或设置主强调色。 |
| Property | `AccentHover` | 获取或设置主强调色悬停态。 |
| Property | `AccentPressed` | 获取或设置主强调色按下态。 |
| Property | `Border` | 获取或设置常规边框色。 |
| Property | `BorderFocused` | 获取或设置聚焦高亮边框色。 |
| Property | `BorderWidth` | 获取或设置常规边框宽度（像素）。 |
| Property | `Danger` | 获取或设置危险/错误语义色。 |
| Property | `FocusBorderWidth` | 获取或设置聚焦态边框宽度（像素）。 |
| Property | `FontSizeBody` | 获取或设置正文字号（像素）。 |
| Property | `FontSizeCaption` | 获取或设置说明小字号（像素）。 |
| Property | `FontSizeSubtitle` | 获取或设置副标题字号（像素）。 |
| Property | `FontSizeTitle` | 获取或设置主标题字号（像素）。 |
| Property | `OverlayScrim` | 获取或设置模态遮罩背景色。 |
| Property | `PaddingLg` | 获取或设置宽松内边距（像素）。 |
| Property | `PaddingMd` | 获取或设置标准内边距（像素）。 |
| Property | `PaddingSm` | 获取或设置紧凑内边距（像素）。 |
| Property | `RadiusLg` | 获取或设置大圆角半径（像素）。 |
| Property | `RadiusMd` | 获取或设置标准圆角半径（像素）。 |
| Property | `RadiusSm` | 获取或设置小圆角半径（像素）。 |
| Property | `Success` | 获取或设置成功语义色。 |
| Property | `Surface` | 获取或设置主面板背景色。 |
| Property | `SurfaceElevated` | 获取或设置次级浮层/卡片背景色。 |
| Property | `SurfaceSunken` | 获取或设置输入框或凹陷区域背景色。 |
| Property | `TextDisabled` | 获取或设置禁用态文本色。 |
| Property | `TextMuted` | 获取或设置次级辅助文本色。 |
| Property | `TextPrimary` | 获取或设置主正文文本色。 |
| Property | `Warning` | 获取或设置警告语义色。 |
| Method | `CreateDefaultDark()` | 创建内置深色主题默认令牌。 Returns: 默认深色主题令牌实例。 |
| Method | `CreateHighContrast()` | 创建内置高对比度无障碍主题令牌（强化边框与文字对比度）。 Returns: 高对比度主题令牌实例。 |
| Method | `WithTextScale(float textScale)` | 返回按指定字号缩放倍率派生的令牌副本。 Returns: 缩放后的令牌副本。 |

### `GodotToastStack` {#type-gframework-godot-ui-godottoaststack}

基于 `ToastQueueController` 与 `GodotThemeTokens` 的非阻塞轻提示栈覆盖层（`CanvasLayer`）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotToastStack()` | 使用默认容量与默认时长初始化轻提示栈。 |
| Constructor | `GodotToastStack(int maxVisible, double defaultDurationSeconds)` | 使用指定最大可见条数与默认展示时长初始化轻提示栈。 |
| Property | `Controller` | 获取底层纯托管队列控制器。 |
| Method | `_EnterTree()` | Inherited documentation. |
| Method | `_ExitTree()` | Inherited documentation. |
| Method | `_Process(double)` | Inherited documentation. |
| Method | `_Ready()` | Inherited documentation. |
| Method | `ClearAll()` | 清空全部当前显示的轻提示。 |
| Method | `Dismiss(long id)` | 按消息 ID 关闭指定轻提示并刷新卡片。 Returns: 找到并关闭返回 `true`。 |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SetTokens(GodotThemeTokens tokens)` | 配置主题令牌并刷新后续提示卡片外观。 |
| Method | `Show(string text, ToastSeverity severity, double? durationSeconds, string deduplicationKey)` | 显示一条轻提示消息。 Returns: 创建或刷新的消息对象。 |
| Field | `CachedNames.FontColor` | 字体颜色主题名。 |
| Field | `CachedNames.MarginRight` | 右侧边距主题常量名。 |
| Field | `CachedNames.MarginTop` | 顶部边距主题常量名。 |
| Field | `CachedNames.Panel` | 面板样式盒主题名。 |
| Field | `CachedNames.Separation` | 卡片间距主题常量名。 |

### `GodotToastStack.MethodName` {#type-gframework-godot-ui-godottoaststack-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `_ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `_Process` | Cached name for the '_Process' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `ClearAll` | Cached name for the 'ClearAll' method. |
| Field | `Dismiss` | Cached name for the 'Dismiss' method. |
| Field | `RebuildCards` | Cached name for the 'RebuildCards' method. |

### `GodotToastStack.PropertyName` {#type-gframework-godot-ui-godottoaststack-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_stackContainer` | Cached name for the '_stackContainer' field. |
| Field | `_subscribed` | Cached name for the '_subscribed' field. |

### `GodotToastStack.SignalName` {#type-gframework-godot-ui-godottoaststack-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotUiAffordance` {#type-gframework-godot-ui-godotuiaffordance}

通用的交互控件反馈与可访问性提示装饰工具（悬停缩放、聚焦高光、禁用态视觉降权与指针形态）。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ApplyDisabledState(BaseButton button, bool disabled, float disabledAlpha)` | 统一设置按钮禁用态、鼠标指针形态与半透明视觉权重。 |
| Method | `AttachInteractiveHover(Control control, float hoverScale, float durationSeconds)` | 为交互控件幂等绑定悬停/聚焦微缩放与手形光标反馈（在 `GodotUiMotion.GlobalReducedMotion` 开启时跳过缩放补间）。 |

### `GodotUiInputBridge` {#type-gframework-godot-ui-godotuiinputbridge}

Connects native Godot input to UI navigation, focus recovery, controller-family detection, dynamic glyph resolution, stick deadzone shaping, and decoupled buffering/coyote action hooks.

> The host supplies its observed asynchronous action boundary; all action failures remain visible to that host.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BufferedActions` | Gets or sets optional action names forwarded to `GodotUiInputBridge.RecordBufferedInput` on non-echo press. |
| Property | `CancelAction` | Gets or sets the native action name used for Back. |
| Property | `Controller` | Gets the underlying pure controller owning device state, glyph resolution, and action hooks. |
| Property | `CurrentControllerFamily` | Gets the currently detected controller family. |
| Property | `CurrentDevice` | Inherited documentation. |
| Property | `EnableFocusRecovery` | Gets or sets whether navigation input automatically recovers focus when the viewport has no focused control. |
| Property | `FocusRecoveryFallback` | Gets or sets an optional fallback control resolver used when the previously focused control is unavailable. |
| Property | `GlyphResolver` | Gets the dynamic glyph key resolver bound to this bridge. |
| Property | `RecordBufferedInput` | Gets or sets the decoupled callback invoked to record a buffered input action. |
| Property | `RunAction` | Gets or sets the host's action boundary, which must observe the supplied task. |
| Property | `Service` | Gets or sets the service belonging to this scene tree. |
| Property | `ShouldAllowCoyoteAction` | Gets or sets the decoupled coyote/window gate evaluated before dispatching actions. |
| Property | `StickInnerDeadzone` | Gets or sets the radial/axial stick inner deadzone threshold. |
| Property | `StickOuterThreshold` | Gets or sets the stick outer saturation threshold. |
| Property | `StickResponseExponent` | Gets or sets the stick response curve exponent. |
| Property | `UnhandledCancelAsync` | Gets or sets the observed fallback when no UI owns Cancel, for example opening a gameplay pause menu. |
| Method | `_Input(InputEvent inputEvent)` | Tracks active input device family, remembers focus ownership, and forwards buffered/recovery input. |
| Method | `_Ready()` | Keeps UI navigation available while gameplay is paused. |
| Method | `_UnhandledInput(InputEvent inputEvent)` | Dispatches one non-repeated Cancel after native GUI controls have had their turn. |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GetGodotPropertyList()` | Get the property information for all the properties declared in this class. This method is used by Godot to register the available properties in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `ResolveGlyphKey(string actionName)` | Resolves the glyph key for `actionName` using the currently active controller family. Returns: Resolved glyph key. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `ShapeAxis(float rawValue)` | Applies the configured deadzone and response curve to a single stick axis. Returns: Shaped axis value. |
| Method | `ShapeStick(Vector2 rawInput)` | Applies the configured radial deadzone and response curve to a 2D stick vector. Returns: Shaped 2D stick vector. |
| Method | `TryRecoverFocus()` | Attempts to restore GUI focus when the viewport currently has no active focus owner. Returns: `true` if focus was recovered to a valid control; otherwise `false`. |
| Event | `ControllerFamilyChanged` | Occurs when the active controller family transitions between input devices. |

### `GodotUiInputBridge.ActionPressCoordinator` {#type-gframework-godot-ui-godotuiinputbridge-actionpresscoordinator}

协调单次物理输入事件在 `_Input`（缓冲动作转发）与 `_UnhandledInput`（取消动作分发）之间的去重， 确保同一物理按下不会重复触发 `GodotUiInputBridgeController.NotifyActionPressed(string, double)`。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ForwardBufferedActions(GodotUiInputBridgeController controller, object eventToken, IReadOnlyCollection<string> bufferedActions, Func<string, bool> isActionPressed, double timestampSeconds)` | 在 `_Input` 阶段处理已配置的缓冲动作集合，对同一物理事件中的重复动作只通知一次并缓存准入结果。 |
| Method | `ShouldDispatchUnhandledAction(GodotUiInputBridgeController controller, object eventToken, string actionName, double timestampSeconds)` | 在 `_UnhandledInput` 阶段判定取消动作是否允许分发：若同一物理事件已在 `_Input` 阶段通知过该动作， 则复用已缓存的准入结果而不再重复调用 `GodotUiInputBridgeController.NotifyActionPressed(string, double)`。 Returns: 允许继续分发取消动作时返回 `true`；否则返回 `false`。 |

### `GodotUiInputBridge.MethodName` {#type-gframework-godot-ui-godotuiinputbridge-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_Input` | Cached name for the '_Input' method. |
| Field | `_Ready` | Cached name for the '_Ready' method. |
| Field | `_UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `CaptureCurrentFocusOwner` | Cached name for the 'CaptureCurrentFocusOwner' method. |
| Field | `ForwardBufferedActions` | Cached name for the 'ForwardBufferedActions' method. |
| Field | `IsFocusableControl` | Cached name for the 'IsFocusableControl' method. |
| Field | `IsFocusRecoveryTrigger` | Cached name for the 'IsFocusRecoveryTrigger' method. |
| Field | `ResolveGlyphKey` | Cached name for the 'ResolveGlyphKey' method. |
| Field | `ShapeAxis` | Cached name for the 'ShapeAxis' method. |
| Field | `ShapeStick` | Cached name for the 'ShapeStick' method. |
| Field | `TrackControllerFamily` | Cached name for the 'TrackControllerFamily' method. |
| Field | `TryGrabFallbackFocusControl` | Cached name for the 'TryGrabFallbackFocusControl' method. |
| Field | `TryGrabLastFocusedControl` | Cached name for the 'TryGrabLastFocusedControl' method. |
| Field | `TryRecoverFocus` | Cached name for the 'TryRecoverFocus' method. |

### `GodotUiInputBridge.PropertyName` {#type-gframework-godot-ui-godotuiinputbridge-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `_cachedCancelAction` | Cached name for the '_cachedCancelAction' field. |
| Field | `_cachedCancelActionName` | Cached name for the '_cachedCancelActionName' field. |
| Field | `CancelAction` | Cached name for the 'CancelAction' property. |
| Field | `CurrentControllerFamily` | Cached name for the 'CurrentControllerFamily' property. |
| Field | `EnableFocusRecovery` | Cached name for the 'EnableFocusRecovery' property. |
| Field | `StickInnerDeadzone` | Cached name for the 'StickInnerDeadzone' property. |
| Field | `StickOuterThreshold` | Cached name for the 'StickOuterThreshold' property. |
| Field | `StickResponseExponent` | Cached name for the 'StickResponseExponent' property. |

### `GodotUiInputBridge.SignalName` {#type-gframework-godot-ui-godotuiinputbridge-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotUiInputBridgeController` {#type-gframework-godot-ui-godotuiinputbridgecontroller}

`GodotUiInputBridge` 的纯托管状态与策略控制器：管理活跃控制器家族检测、动态图标键解析、 UI 焦点丢失恢复策略、摇杆死区参数以及与输入缓冲/土狼时间系统解耦的轻量桥接回调。

> 使用可选图标解析器初始化控制器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiInputBridgeController(GodotInputGlyphResolver glyphResolver)` | `GodotUiInputBridge` 的纯托管状态与策略控制器：管理活跃控制器家族检测、动态图标键解析、 UI 焦点丢失恢复策略、摇杆死区参数以及与输入缓冲/土狼时间系统解耦的轻量桥接回调。 |
| Property | `CurrentControllerFamily` | 获取当前活跃的控制器家族。 |
| Property | `CurrentDevice` | Inherited documentation. |
| Property | `GlyphResolver` | 获取关联的动态按键图标键解析器。 |
| Property | `OnActionDispatched` | 获取或设置动作通过准入检查并分发后的观察回调。 |
| Property | `RecordBufferedInput` | 获取或设置输入缓冲记录回调（参数依次为动作名与单调时间戳秒数）， 用于在无需引入额外包依赖的前提下桥接外部输入缓冲队列。 |
| Property | `ShouldAllowCoyoteAction` | 获取或设置土狼时间（Coyote Timing）或动作窗口准入判定钩子；返回 `false` 时跳过本次动作分发。 |
| Property | `StickInnerDeadzone` | 获取或设置摇杆内圈死区阈值，默认 `0.2`。 |
| Property | `StickOuterThreshold` | 获取或设置摇杆外圈饱和阈值，默认 `1.0`。 |
| Property | `StickResponseExponent` | 获取或设置摇杆响应曲线指数，默认 `1.0`。 |
| Method | `NotifyActionPressed(string actionName, double timestampSeconds)` | 处理一次非重复动作按下：先记录到可选的输入缓冲钩子，再经可选的土狼时间/窗口准入钩子判定是否分发动作。 Returns: 动作被允许分发时返回 `true`；被土狼/窗口准入钩子拒绝时返回 `false`。 |
| Method | `NotifyGamepadInput(int deviceIndex, string joyName, string joyGuid)` | 记录一次手柄输入，根据设备名称与 GUID 识别控制器家族并在变化时触发 `GodotUiInputBridgeController.ControllerFamilyChanged`。 Returns: 若控制器家族实际发生变化返回 `true`。 |
| Method | `NotifyKeyboardMouseInput()` | 记录一次键盘或鼠标输入，并在控制器家族切换时触发 `GodotUiInputBridgeController.ControllerFamilyChanged`。 Returns: 若控制器家族实际发生变化返回 `true`。 |
| Method | `ResolveGlyphKey(string actionName)` | 按当前活跃控制器家族解析指定动作的按键图标键。 Returns: 解析得到的图标键。 |
| Method | `ShapeAxis(float rawValue)` | 使用当前配置的死区与响应曲线参数整形单轴摇杆输入。 Returns: 整形后的轴值。 |
| Method | `ShapeStick(Vector2 rawInput)` | 使用当前配置的死区与响应曲线参数整形二维摇杆向量。 Returns: 整形后的二维摇杆向量。 |
| Method | `TryRecoverFocus(bool hasActiveFocus, Func<bool> tryFocusPreferred, Func<bool> tryFocusFallback)` | 在当前视口失去焦点时执行确定性焦点恢复：先尝试恢复首选目标（如最近聚焦控件），失败时再尝试回退目标。 Returns: 成功执行焦点恢复返回 `true`；已有焦点或无可用目标时返回 `false`。 |
| Event | `ControllerFamilyChanged` | 当活跃控制器家族发生变化时触发。 |

### `GodotUiLayoutMeasure` {#type-gframework-godot-ui-godotuilayoutmeasure}

Godot 4 自动换行标签与容器的同步布局测量工具： 在调用 `Control.GetCombinedMinimumSize()` 之前按目标可用宽度预热子树内所有启用自动换行的 `Label`， 规避隐藏态首次显示或宽度变化时容器延后排布导致的单字符竖条高度爆炸。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ComputeCenteredModalRect(Vector2 viewportSize, Vector2 preferredSize, float margin)` | 计算在视口内居中且受安全留白约束的模态弹窗矩形（纯托管数学函数）。 Returns: 居中并夹取后的模态弹窗矩形。 |
| Method | `ComputeClampedPopoverRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, float margin, float gap)` | 计算锚定在目标控件矩形旁的浮层矩形，优先置于下方（空间不足时自动翻转至上方），并夹取在视口安全边距内（纯托管数学函数）。 Returns: 位于视口安全区内的浮层矩形。 |
| Method | `MeasurePanelHeightForWidth(PanelContainer panel, float panelWidth, float minHeight)` | 按目标面板总宽度同步预热面板子树内自动换行标签，并返回不小于 `minHeight` 的精确容器高度。 Returns: 预热后的面板最小高度（像素）。 |
| Method | `MeasureRichTextHeightForWidth(RichTextLabel label, float width, float minHeight)` | 按目标宽度同步测量 `RichTextLabel` 的内容高度，避免隐藏或刚赋值时取到过期高度。 Returns: 不小于 `minHeight` 的内容高度（像素）。 |
| Method | `SyncWrappedLabelWidth(Label label, float targetWidth)` | 将单个启用自动换行的 `Label` 同步重排至目标宽度，避免因旧宽度（常见为 0/1px）导致按单字符折行撑爆高度。 |
| Method | `SyncWrappedLabelWidths(Control root, float availableWidth)` | 按指定可用宽度递归同步控件子树中可见自动换行 `Label` 的排版宽度，使父容器最小尺寸缓存立即生效。 |

### `GodotUiMotion` {#type-gframework-godot-ui-godotuimotion}

提供尊重无障碍 `ReducedMotion` 偏好的 Godot UI 通用轻量级补间动效辅助（入场、弹出、交错揭示与高亮闪烁）。

> 所有动效均在修改控件前校验 `GodotObject.IsInstanceValid(GodotObject)` 与 `Node.IsInsideTree()`； 当 `reducedMotion` 为 `true` 或有效时长不大于 0 时，不创建任何 `Tween`， 直接将控件置为清晰可见的终态以保证无障碍可读性与冒烟测试确定性。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `GlobalReducedMotion` | 获取或设置全局无障碍减少动态偏好；启用后所有 `GodotUiMotion` 动效入口自动跳过补间并直接落位至终态， 无需调用方在每处重复传递 `reducedMotion` 参数。 |
| Method | `AnimateCollapsible(Node owner, Control clipHost, Control content, bool expand, ref Tween activeTween, bool reducedMotion, float slideOffsetY, Control settleBounceTarget, Action onCompleted)` | 为支持折叠/展开的裁剪面板执行弹性弹簧展开或收起动画（自动同步自动换行标签宽度并尊重减少动态偏好）。 Returns: 创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| Method | `AnimateEntrance(Control control, bool reducedMotion, float offsetY, double durationSeconds, float initialAlpha)` | 为面板或页面容器执行淡入与微幅垂直位移动画；在减少动态模式下直接落位至终态。 Returns: 创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| Method | `AnimateEntrance(Control control, GodotUiMotionOptions options)` | 为面板或页面容器执行淡入与微幅垂直位移动画；在减少动态模式下直接落位至终态。 Returns: 创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| Method | `AnimatePopup(Control panel, bool reducedMotion, double durationSeconds, float initialScale, float initialAlpha)` | 为弹窗或卡片面板执行居中微缩放弹出与淡入动画；在减少动态模式下直接落位至终态。 Returns: 创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| Method | `AnimatePopup(Control panel, GodotUiMotionOptions options)` | 为弹窗或卡片面板执行居中微缩放弹出与淡入动画；在减少动态模式下直接落位至终态。 Returns: 创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| Method | `CancelAndRestore(Control)` | 停止未完成的补间并恢复控件初始状态。 |
| Method | `ClampAlpha(float alpha)` | 将透明度值规范化至 `[0, 1]` 合法区间；`float.NaN` 归零。 Returns: 钳制后的透明度值。 |
| Method | `ComputeRestingModulate(Color currentModulate)` | 保留控件当前的 RGB 调制色并计算清晰可见的终态颜色（若当前透明度不大于 0 则恢复为 `1f`）。 Returns: 终态颜色。 |
| Method | `ComputeStaggerDelay(int index, double stepSeconds, bool reducedMotion)` | 计算交错揭示中指定索引条目的延迟时长（秒）。 Returns: 非负有限的延迟时长（秒）。 |
| Method | `CreateCompletionCallback(GodotUiMotionTrackState state, long generation)` | 创建仅捕获追踪状态与值类型代次编号的完成回调，确保原生信号表持有该委托时不会强引用任何补间实例。 Returns: 用于绑定到 `SignalName.Finished` 的无环完成委托。 |
| Method | `NormalizeScale(float scale)` | 规范化缩放比例；非法或非正值回退为 `1f`。 Returns: 大于 0 的有限缩放比例。 |
| Method | `PulseHighlight(Control control, Color flashColor, Color baseColor, bool reducedMotion, double durationSeconds)` | 为数值标签或状态控件执行一次简短的高亮颜色闪烁并回落至基准色；减少动态模式下直接应用基准色。 Returns: 创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| Method | `ResolveEffectiveDuration(double durationSeconds, bool reducedMotion)` | 解析考虑减少动态偏好后的有效动画持续时长；启用减少动态或输入非法/非正时返回 `0`。 Returns: 非负有限的有效时长（秒）。 |
| Method | `StaggerReveal(IEnumerable<Control> items, bool reducedMotion, double stepSeconds, double durationSeconds, float initialScale, float initialAlpha, Action<Control> onItemRevealed)` | 按序交错揭示一组卡片或列表控件，并在减少动态模式下立即落位并同步触发可选回调。 Returns: 已创建的补间列表；减少动态模式或无有效入树控件时为空集合。 |
| Method | `StaggerReveal(IEnumerable<Control> items, GodotUiMotionOptions options, Action<Control> onItemRevealed)` | 按指定动效选项交错揭示一组卡片或列表控件，并在减少动态模式下立即落位并同步触发可选回调。 Returns: 已创建的补间列表；减少动态模式或无有效入树控件时为空集合。 |

### `GodotUiMotion.ActiveTweenHandle` {#type-gframework-godot-ui-godotuimotion-activetweenhandle}

追踪运行期补间的弱引用句柄与完成信号回调，避免原生 `Tween` 信号表与托管状态形成强引用环。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActiveTweenHandle(WeakReference<Tween> TweenRef, Callable FinishedCallable, long Generation)` | 追踪运行期补间的弱引用句柄与完成信号回调，避免原生 `Tween` 信号表与托管状态形成强引用环。 |
| Property | `FinishedCallable` | 已连接到 `SignalName.Finished` 的一次性回调。 |
| Property | `Generation` | 本次动效对应的单调递增代次编号。 |
| Property | `TweenRef` | 指向活动补间的弱引用（活动期由 Godot 场景树持有原生引用）。 |

### `GodotUiMotionOptions` {#type-gframework-godot-ui-godotuimotionoptions}

配置 `GodotUiMotion` 的可复用 UI 动效参数与无障碍减少动态偏好。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DurationSeconds` | 补间持续时长（秒），默认 `0.20`。 |
| Property | `Ease` | 补间缓动方向，默认 `EaseType.Out`。 |
| Property | `InitialAlpha` | 入场或弹出动画的初始透明度（`0..1`），默认 `0f`。 |
| Property | `InitialScale` | 弹出或交错入场动画的初始缩放比例，默认 `0.94f`。 |
| Property | `OffsetY` | 入场动画的垂直位移起始偏移量（像素），默认 `14f`。 |
| Property | `ReducedMotion` | 指示是否启用“减少动态”模式；为 `true` 时跳过补间动画并立即落位至清晰终态。 |
| Property | `StaggerStepSeconds` | 交错揭示动画相邻条目之间的步进延迟（秒），默认 `0.035`。 |
| Property | `Transition` | 补间过渡曲线类型，默认 `TransitionType.Cubic`。 |

### `GodotUiMotionTrackState` {#type-gframework-godot-ui-godotuimotiontrackstate}

追踪单个 UI 控件的活动动效令牌与原始静止终态，确保重叠调用不会将半透明或偏移中的中间状态误捕获为终态。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ActiveGeneration` | 获取当前活动动效对应的单调递增代次编号；无活动动效时为 `0`。 |
| Property | `ActiveToken` | 获取当前正在执行的动效令牌（运行期为内部弱引用补间句柄）。 |
| Property | `RestingModulate` | 获取当前记录的原始静止调制色。 |
| Property | `RestingPosition` | 获取当前记录的原始静止位置。 |
| Property | `RestingScale` | 获取当前记录的原始静止缩放比例。 |
| Method | `AttachActive(object token)` | 绑定当前启动的动效令牌并自动分配新代次编号。 |
| Method | `AttachActive(object token, long generation)` | 使用指定代次编号绑定当前启动的动效令牌。 |
| Method | `BeginCollapsible(Color currentModulate, Action<object> cancelActive)` | 准备折叠/展开动效：先终止旧活动动效，保留已记录的原始静止调制色，并返回需要同步归位的残留缩放（若有）， 防止中途反向切换时将半透明中间态固化为终态，或取消缩放动效后留下缩小状态。 Returns: 应作为展开终态及收起复原目标的静止调制色，以及需要同步恢复的残留缩放。 |
| Method | `BeginEntrance(Color currentModulate, Vector2 currentPosition, Action<object> cancelActive)` | 准备入场动效：先终止旧活动动效，再保留已记录的原始终态或捕获当前控件终态。 Returns: 本次入场动效的目标调制色、目标位置以及需要同步归位的残留缩放（若有）。 |
| Method | `BeginPopupOrStagger(Color currentModulate, Action<object> cancelActive)` | 准备弹出或交错揭示动效：先终止旧活动动效，保留原始终态调制色并归位任何残留位移。 Returns: 目标调制色、目标缩放以及需要同步归位的残留位移（若有）。 |
| Method | `BeginPulse(Color baseColor, Action<object> cancelActive)` | 准备高亮闪烁动效：先终止旧活动动效并返回需要归位的残留位置与缩放。 Returns: 需要归位的残留位置与缩放。 |
| Method | `CompleteIfCurrent(long generation)` | 仅当指定代次编号仍匹配当前活动动效时清空状态，避免过期回调误清后续新动效的终态记录。 |
| Method | `CompleteIfCurrent(object token)` | 仅当指定令牌仍为当前活动动效时清空状态，避免过期回调误清后续新动效的终态记录。 |
| Method | `NextGeneration()` | 分配下一次动效追踪的单调递增代次编号，供完成回调以值类型代次校验避免闭包捕获补间对象。 Returns: 新的正整数代次编号。 |
| Method | `Reset()` | 清空活动动效与原始静止终态记录（用于减少动态立即落位或动效正常完成）。 |

### `GodotUiRegistrationExtensions` {#type-gframework-godot-ui-godotuiregistrationextensions}

Registers ordinary Control factories and PackedScene resources without generated page-provider code.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `RegisterGodot(UiRegistry registry, UiRoute route, Func<UiViewContext, Control> create)` | Registers a parameterless native view factory without placeholder route arguments. |
| Method | `RegisterGodot(UiRegistry registry, UiRoute route, IServiceProvider services, Func<IServiceProvider, UiViewContext, Control> create)` | Registers a DI-backed parameterless native view factory. |
| Method | `RegisterGodot<TArgs>(UiRegistry registry, UiRoute<TArgs> route, Func<TArgs, UiViewContext, Control> create)` | Registers a native view factory with strongly typed route arguments and instance actions. |
| Method | `RegisterGodot<TArgs>(UiRegistry registry, UiRoute<TArgs> route, IServiceProvider services, Func<IServiceProvider, TArgs, UiViewContext, Control> create)` | Registers a DI-backed native view factory with strongly typed route arguments. |
| Method | `RegisterGodotConfirmDialog(UiRegistry registry, UiDialogRoute<ConfirmDialogArgs, bool> route, GodotConfirmDialogOptions options)` | 注册内置的纯 `Control` 主题确认对话框路由，通过 `IUiService.ShowDialogAsync<T1, T2>(UiDialogRoute<TMethod, TMethod2>, TMethod, CancellationToken)` 返回布尔确认结果。 |
| Method | `RegisterGodotDialog<TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, Func<TArgs, UiDialogContext<TResult>, Control> create)` | Registers a typed native dialog. |
| Method | `RegisterGodotDialog<TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, IServiceProvider services, Func<IServiceProvider, TArgs, UiDialogContext<TResult>, Control> create)` | Registers a DI-backed typed native dialog factory. |
| Method | `RegisterGodotDialog<TResult>(UiRegistry registry, UiDialogRoute<TResult> route, Func<UiDialogContext<TResult>, Control> create)` | Registers a parameterless typed native dialog. |
| Method | `RegisterGodotDialogScene<TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, PackedScene scene, Action<Control, TArgs, UiDialogContext<TResult>> bind)` | Registers a dialog scene with a `Control` root and optional binding. |
| Method | `RegisterGodotDialogScene<TControl, TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, PackedScene scene, Action<TControl, TArgs, UiDialogContext<TResult>> bind)` | Registers a dialog scene with a typed `Control` root and required binding. |
| Method | `RegisterGodotDialogScene<TControl, TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, PackedScene scene, IServiceProvider services, Action<TControl, IServiceProvider, TArgs, UiDialogContext<TRes...` | Registers a DI-backed dialog scene with a typed `Control` root. |
| Method | `RegisterGodotDialogScene<TControl, TResult>(UiRegistry registry, UiDialogRoute<TResult> route, PackedScene scene, Action<TControl, UiDialogContext<TResult>> bind)` | Registers a parameterless dialog scene with a typed `Control` root and required binding. |
| Method | `RegisterGodotDialogScene<TResult>(UiRegistry registry, UiDialogRoute<TResult> route, PackedScene scene, Action<Control, UiDialogContext<TResult>> bind)` | Registers a parameterless dialog scene with a `Control` root and optional binding. |
| Method | `RegisterGodotScene(UiRegistry registry, UiRoute route, PackedScene scene, Action<Control, UiViewContext> bind)` | Registers a parameterless scene with a `Control` root and optional binding. |
| Method | `RegisterGodotScene<TArgs>(UiRegistry registry, UiRoute<TArgs> route, PackedScene scene, Action<Control, TArgs, UiViewContext> bind)` | Registers a scene with a `Control` root and optional binding. |
| Method | `RegisterGodotScene<TControl, TArgs>(UiRegistry registry, UiRoute<TArgs> route, PackedScene scene, Action<TControl, TArgs, UiViewContext> bind)` | Registers a scene with a typed `Control` root and required binding. |
| Method | `RegisterGodotScene<TControl, TArgs>(UiRegistry registry, UiRoute<TArgs> route, PackedScene scene, IServiceProvider services, Action<TControl, IServiceProvider, TArgs, UiViewContext> bind)` | Registers a DI-backed scene with a typed `Control` root and binding callback. |
| Method | `RegisterGodotScene<TControl>(UiRegistry registry, UiRoute route, PackedScene scene, Action<TControl, UiViewContext> bind)` | Registers a parameterless scene with a typed `Control` root and required binding. |
| Method | `RegisterGodotScene<TControl>(UiRegistry registry, UiRoute route, PackedScene scene, IServiceProvider services, Action<TControl, IServiceProvider, UiViewContext> bind)` | Registers a DI-backed parameterless scene with a typed `Control` root. |

### `GodotUiRoot` {#type-gframework-godot-ui-godotuiroot}

Default native UI host. Visual layers, modal shields and focus are mounted beneath this node.

> Attach it before constructing UiService. Stop the service before freeing this root.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Options` | 获取或设置模态遮罩样式与点击关闭策略配置。 |
| Property | `UiService` | 获取或设置可选关联的 `IUiService`；当 `GodotUiRootOptions.ClickShieldToDismissModal` 开启且未设置自定义回调时用于执行返回关闭。 |
| Method | `Attach(IUiView, int, long)` | Inherited documentation. |
| Method | `CaptureFocus()` | Inherited documentation. |
| Method | `Detach(IUiView)` | Inherited documentation. |
| Method | `Focus(IUiView)` | Inherited documentation. |
| Method | `GetGodotMethodList()` | Get the method information for all the methods declared in this class. This method is used by Godot to register the available methods in the editor. Do not call this method. |
| Method | `GodotInternal.GetGodotClassTrampolines(TrampolineCollectors, TrampolineCollectionOptions)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `RestoreFocus(object)` | Inherited documentation. |
| Method | `RestoreGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |
| Method | `SaveGodotObjectData(GodotSerializationInfo)` | Inherited documentation. |

### `GodotUiRoot.MethodName` {#type-gframework-godot-ui-godotuiroot-methodname}

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `CanReceiveFocus` | Cached name for the 'CanReceiveFocus' method. |

### `GodotUiRoot.PropertyName` {#type-gframework-godot-ui-godotuiroot-propertyname}

Cached StringNames for the properties and fields contained in this class, for fast lookup.

### `GodotUiRoot.SignalName` {#type-gframework-godot-ui-godotuiroot-signalname}

Cached StringNames for the signals contained in this class, for fast lookup.

### `GodotUiRootOptions` {#type-gframework-godot-ui-godotuirootoptions}

配置 `GodotUiRoot` 的模态遮罩颜色与点击遮罩关闭行为。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ClickShieldToDismissModal` | 获取或设置点击模态遮罩背景时是否自动触发关闭回调或返回导航（默认 `false`）。 |
| Property | `ModalShieldColor` | 获取或设置模态遮罩层的默认背景色（默认半透明黑 `(0, 0, 0, 0.55)`）。 |
| Property | `OnModalShieldClicked` | 获取或设置点击模态遮罩时的自定义回调；未设置且绑定了 `GodotUiRoot.UiService` 时将调用 `IUiService.BackAsync(CancellationToken)`。 |

### `GodotUiView` {#type-gframework-godot-ui-godotuiview}

Owns a Godot Control instance and preserves its authored input settings across activation changes.

> The UI service disposes this lease on the Godot thread. Scene scripts never need a page-provider interface.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiView(Control control, UiRouteOptions options)` | Creates an owned lease around a detached scene. |
| Property | `Control` | Gets the owned native view for mounting and native focus handling. |
| Property | `IsAlive` | Inherited documentation. |
| Property | `Mount` | Gets or sets the host-owned mount, including any modal shield. |
| Property | `Options` | Gets the route policy shared with the service. |
| Method | `ApplyEffectiveOptions(UiRouteOptions)` | Inherited documentation. |
| Method | `CloseAsync(CancellationToken)` | Inherited documentation. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `EnumerateControls(Node)` | Visits native controls in pre-order using an explicit stack without recursive iterator allocations. |
| Method | `HandleActionAsync(UiInputAction, CancellationToken)` | Inherited documentation. |
| Method | `OpenAsync(CancellationToken)` | Inherited documentation. |
| Method | `ResolveProcessMode(ProcessModeEnum authoredMode, bool continueWhenPaused)` | Prevents an inherited mode from adopting the Always-processing UI mount while preserving explicit authored modes. Returns: The effective root mode used while the view is open. |
| Method | `SetActive(bool)` | Inherited documentation. |
| Method | `SetVisible(bool)` | Inherited documentation. |

### `IGodotUiActivation` {#type-gframework-godot-ui-igodotuiactivation}

Optional interaction notifications, independent of opening, visibility, and gameplay pause.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `OnActivated()` | Called when this view becomes eligible for interaction. |
| Method | `OnDeactivated()` | Called when a modal or navigation removes interaction eligibility. |

### `IGodotUiInitialFocus` {#type-gframework-godot-ui-igodotuiinitialfocus}

可选的 Godot UI 初始焦点提供契约：允许弹窗或页面向 `GodotUiRoot` 声明首次聚焦或重新激活时应优先获得焦点的控件。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetInitialFocusControl()` | 获取该视图激活时应优先获得键盘/手柄焦点的控件；返回 `null` 或不可聚焦控件时回退至默认控件遍历顺序。 Returns: 首选初始焦点控件，或 `null`。 |

### `IGodotUiLifecycle` {#type-gframework-godot-ui-igodotuilifecycle}

Optional business lifecycle implemented by an ordinary Control scene.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CloseAsync(CancellationToken cancellationToken)` | Unsubscribes business events before the host detaches the scene. Returns: Cleanup completion. |
| Method | `OpenAsync(CancellationToken cancellationToken)` | Prepares a mounted, hidden scene. Subscribe to business events here. Returns: Preparation completion. |

### `SafeAreaInsets` {#type-gframework-godot-ui-safeareainsets}

表示四边像素级安全区边距或附加内边距（左、上、右、下）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SafeAreaInsets(int Left, int Top, int Right, int Bottom)` | 表示四边像素级安全区边距或附加内边距（左、上、右、下）。 |
| Property | `Bottom` | 底部边距（像素）。 |
| Property | `Left` | 左侧边距（像素）。 |
| Property | `Right` | 右侧边距（像素）。 |
| Property | `Top` | 顶部边距（像素）。 |
| Property | `Zero` | 获取四边均为 0 的空边距。 |
| Method | `Add(SafeAreaInsets other)` | 将当前边距与另一组边距逐边相加，并将每一边钳制为非负值。 Returns: 叠加并钳制后的新边距。 |
| Method | `Uniform(int all)` | 创建四边相等的统一边距。 Returns: 统一的 `SafeAreaInsets`。 |

### `ToastMessage` {#type-gframework-godot-ui-toastmessage}

表示一条轻提示（Toast）消息的数据载荷。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ToastMessage(long Id, string Text, ToastSeverity Severity, double DurationSeconds, double RemainingSeconds, string DeduplicationKey, int RepeatCount)` | 表示一条轻提示（Toast）消息的数据载荷。 |
| Property | `DeduplicationKey` | 可选去重键；相同键再次入队时会刷新文本与剩余时长。 |
| Property | `DurationSeconds` | 总展示时长（秒）。 |
| Property | `Id` | 队列分配的单调递增唯一标识。 |
| Property | `RemainingSeconds` | 当前剩余展示时长（秒）。 |
| Property | `RepeatCount` | 同一去重键被合并触发的累计次数（至少为 1）。 |
| Property | `Severity` | 语义级别。 |
| Property | `Text` | 展示文本内容。 |

### `ToastQueueController` {#type-gframework-godot-ui-toastqueuecontroller}

纯托管轻提示队列控制器：支持最大同时展示上限、按可选去重键刷新合并、FIFO 淘汰与确定性时间步进， 可供 `GodotToastStack` 或无头单元测试独立使用。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ToastQueueController(int maxVisible, double defaultDurationSeconds)` | 初始化轻提示队列控制器。 |
| Property | `ActiveMessages` | 获取当前活跃轻提示列表只读视图（按入队顺序排列）。 |
| Method | `Clear()` | 清空全部活跃轻提示。 |
| Method | `Dismiss(long id)` | 按消息 ID 主动关闭指定轻提示。 Returns: 找到并移除返回 `true`。 |
| Method | `Enqueue(string text, ToastSeverity severity, double? durationSeconds, string deduplicationKey)` | 向队列推送一条轻提示；若提供 `deduplicationKey` 且已存在相同键，则刷新文案与倒计时并递增重复计数。 Returns: 新增或刷新后的 `ToastMessage`；文本为空白时返回 `null`。 |
| Method | `Update(double deltaSeconds)` | 按帧时间推进所有活跃提示倒计时并移除已过期条目。 Returns: 本帧是否有条目过期移除。 |
| Event | `Changed` | 当活跃消息列表发生新增、刷新、过期、关闭或清空时触发。 |

### `ToastSeverity` {#type-gframework-godot-ui-toastseverity}

轻提示（Toast）消息的语义级别。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Error` | 错误或失败提示。 |
| Field | `Info` | 普通信息提示。 |
| Field | `Success` | 操作成功提示。 |
| Field | `Warning` | 警示或降级提示。 |
