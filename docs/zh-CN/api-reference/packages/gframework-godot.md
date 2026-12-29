---
title: "GFramework.Godot API 参考"
description: "GeWuYou.GFramework.Godot 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Godot"
doc_type: "reference"
generated: true
---

# GFramework.Godot API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Godot` |
| 程序集 | `GFramework.Godot` |
| 目标框架 | `net10.0` |
| 命名空间数 | 27 |
| 已记录类型数 | 377 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-godot)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Godot.Architectures`](#ns-gframework-godot-architectures) | 8 |
| [`GFramework.Godot.Audio`](#ns-gframework-godot-audio) | 39 |
| [`GFramework.Godot.Camera`](#ns-gframework-godot-camera) | 6 |
| [`GFramework.Godot.Content`](#ns-gframework-godot-content) | 4 |
| [`GFramework.Godot.Coroutine`](#ns-gframework-godot-coroutine) | 9 |
| [`GFramework.Godot.Data`](#ns-gframework-godot-data) | 10 |
| [`GFramework.Godot.Diagnostics`](#ns-gframework-godot-diagnostics) | 11 |
| [`GFramework.Godot.Extensions`](#ns-gframework-godot-extensions) | 3 |
| [`GFramework.Godot.Extensions.Signal`](#ns-gframework-godot-extensions-signal) | 2 |
| [`GFramework.Godot.Host`](#ns-gframework-godot-host) | 11 |
| [`GFramework.Godot.Input`](#ns-gframework-godot-input) | 6 |
| [`GFramework.Godot.Localization`](#ns-gframework-godot-localization) | 5 |
| [`GFramework.Godot.Logging`](#ns-gframework-godot-logging) | 5 |
| [`GFramework.Godot.Pause`](#ns-gframework-godot-pause) | 1 |
| [`GFramework.Godot.Pool`](#ns-gframework-godot-pool) | 2 |
| [`GFramework.Godot.Rendering`](#ns-gframework-godot-rendering) | 10 |
| [`GFramework.Godot.Scene`](#ns-gframework-godot-scene) | 29 |
| [`GFramework.Godot.Setting`](#ns-gframework-godot-setting) | 8 |
| [`GFramework.Godot.Setting.Data`](#ns-gframework-godot-setting-data) | 3 |
| [`GFramework.Godot.Storage`](#ns-gframework-godot-storage) | 1 |
| [`GFramework.Godot.Testing`](#ns-gframework-godot-testing) | 26 |
| [`GFramework.Godot.Text`](#ns-gframework-godot-text) | 21 |
| [`GFramework.Godot.Text.Effects`](#ns-gframework-godot-text-effects) | 45 |
| [`GFramework.Godot.Typography`](#ns-gframework-godot-typography) | 5 |
| [`GFramework.Godot.UI`](#ns-gframework-godot-ui) | 78 |
| [`GFramework.Godot.UI.Settings`](#ns-gframework-godot-ui-settings) | 28 |
| [`GFramework.Godot.Versioning`](#ns-gframework-godot-versioning) | 1 |

## `GFramework.Godot.Architectures` {#ns-gframework-godot-architectures}

### `AbstractArchitecture` {#type-gframework-godot-architectures-abstractarchitecture}

`public abstract class AbstractArchitecture`

抽象架构类，为特定类型的架构提供基础实现框架。 此类负责管理架构的初始化、生命周期绑定以及扩展模块的安装与销毁。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AbstractArchitecture(IArchitectureConfiguration? configuration)` | 抽象架构类，为特定类型的架构提供基础实现框架。 此类负责管理架构的初始化、生命周期绑定以及扩展模块的安装与销毁。 |
| 属性 | `Node ArchitectureRoot { get; }` | 获取架构根节点。如果尚未初始化或已被销毁，则抛出异常。 |
| 方法 | `ValueTask OnStartedAsync(CancellationToken cancellationToken)` | 将所有节点操作显式派发回 Godot 主线程，并等待注册模块完成附加后才允许 Ready。 返回：宿主锚点与模块附加完成的值任务。 |
| 方法 | `ValueTask OnStoppedAsync()` | 核心已等待组件和服务模块停止后，才分离本实例宿主节点。 异步场景退出和 UI 清理期间，模块根节点及锚点仍然存活；分离和并发销毁由核心唯一清理任务负责。 返回：宿主分离完成的值任务。 |
| 方法 | `void ConfigureServices(IServiceCollection services)` | 只声明模块和组件，不访问场景树；正式 provider 由核心随后构建。 |
| 方法 | `void InstallGodotModule<TModule>(IServiceCollection services, TModule module)` | 在配置期声明 Godot 模块，模块只在异步启动阶段访问节点并附加到场景树。 |
| 方法 | `void InstallModules(IServiceCollection services)` | 安装模块抽象方法，由子类实现具体的模块注册逻辑。 子类应在此方法中完成所有模型、系统及工具的注册工作。 |

### `AbstractGodotModule` {#type-gframework-godot-architectures-abstractgodotmodule}

`public abstract class AbstractGodotModule`

抽象的Godot模块基类，用于定义Godot框架中的模块行为

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AbstractGodotModule()` | — |
| 属性 | `Node Node { get; }` | 获取模块关联的Godot节点 |
| 方法 | `void ConfigureServices(IServiceCollection services)` | 安装模块到指定架构中 |
| 方法 | `void OnAttach(Architecture architecture)` | 当模块被附加到架构时调用此方法 |
| 方法 | `void OnDetach()` | 当模块从架构中分离时调用此方法 |

### `ArchitectureAnchor` {#type-gframework-godot-architectures-architectureanchor}

`public class ArchitectureAnchor`

架构锚点节点类，用于在Godot场景树中作为架构组件的根节点 该类提供了退出时的回调绑定功能，可以在节点从场景树中移除时执行清理操作

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchitectureAnchor()` | — |
| 方法 | `void _ExitTree()` | 当节点从场景树中移除时调用此方法 执行绑定的退出回调并清理引用 |
| 方法 | `void Bind(Action onExit)` | 绑定节点退出时的回调动作 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `ArchitectureAnchor.GodotInternal` {#type-gframework-godot-architectures-architectureanchor-godotinternal}

`protected static class ArchitectureAnchor.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `ArchitectureAnchor.MethodName` {#type-gframework-godot-architectures-architectureanchor-methodname}

`public class ArchitectureAnchor.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ExitTree` | — |

### `ArchitectureAnchor.PropertyName` {#type-gframework-godot-architectures-architectureanchor-propertyname}

`public class ArchitectureAnchor.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |

### `ArchitectureAnchor.SignalName` {#type-gframework-godot-architectures-architectureanchor-signalname}

`public class ArchitectureAnchor.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `IGodotModule` {#type-gframework-godot-architectures-igodotmodule}

`public interface IGodotModule`

Godot模块接口，定义了Godot引擎中模块的基本行为和属性

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Node Node { get; }` | 获取模块关联的Godot节点 |
| 方法 | `void OnAttach(Architecture architecture)` | 当模块被附加到架构时调用 |
| 方法 | `void OnDetach()` | 当模块从架构分离时调用 |

## `GFramework.Godot.Audio` {#ns-gframework-godot-audio}

### `AudioAmbientFader` {#type-gframework-godot-audio-audioambientfader}

`public sealed class AudioAmbientFader`

单声道环境音铺底平滑切轨控制器：切轨时先线性淡出当前音轨，静音后切换流再平滑淡入。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioAmbientFader(IAudioAmbientVoiceSink sink, float silentDb, float fadeOutRate, float fadeInRate)` | 单声道环境音铺底平滑切轨控制器：切轨时先线性淡出当前音轨，静音后切换流再平滑淡入。 |
| 属性 | `float CurrentLevel { get; }` | 获取当前归一化淡入淡出增益（`0..1`）。 |
| 属性 | `string? ActiveTrack { get; }` | 获取当前正在播放的环境音轨。 |
| 属性 | `string? RequestedTrack { get; }` | 获取调用方最新请求的环境音轨。 |
| 方法 | `void Reset()` | 立即停止环境音播放并清空状态。 |
| 方法 | `void SetTrack(string? trackId, float targetGainDb)` | 设置目标环境音轨与稳态分贝增益；传入 `null` 或空白将平滑淡出至静音。 |
| 方法 | `void Update(float deltaSeconds)` | 按帧推进环境音淡出、切轨与淡入流程。 |

### `AudioBusDuckingState` {#type-gframework-godot-audio-audiobusduckingstate}

`public sealed class AudioBusDuckingState`

纯托管音频总线增益闪避（Ducking）平滑插值状态机（驱动 `AudioEffectAmplify` 音量衰减， 适用于语音播报、过场或大招触发时压低背景音乐音量，回归 0 dB 时自动旁路）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioBusDuckingState(float smoothingRate)` | 纯托管音频总线增益闪避（Ducking）平滑插值状态机（驱动 `AudioEffectAmplify` 音量衰减， 适用于语音播报、过场或大招触发时压低背景音乐音量，回归 0 dB 时自动旁路）。 |
| 属性 | `bool ShouldEnableEffect { get; }` | 获取是否应启用放大/衰减效果（增益偏离 `0 dB` 超过 `0.05 dB` 时启用，否则旁路）。 |
| 属性 | `float CurrentGainDb { get; }` | 获取当前生效增益（dB，常规态为 `0f`）。 |
| 属性 | `float SmoothingRate { get; }` | 获取指数平滑逼近速率。 |
| 属性 | `float TargetGainDb { get; }` | 获取目标增益（dB）。 |
| 方法 | `bool Update(float deltaSeconds)` | 按帧增量平滑推进当前增益。 返回：增益发生有效变化时返回 `true`。 |
| 方法 | `void SetDucked(bool ducked, float duckGainDb)` | 切换标准闪避状态。 |
| 方法 | `void SetTargetGainDb(float gainDb)` | 设置自定义目标增益（dB，夹取至 `[-80, 24]`）。 |
| 方法 | `void SnapToTarget()` | 立即跳转至目标增益而不经过插值过渡。 |

### `AudioBusEffectState` {#type-gframework-godot-audio-audiobuseffectstate}

`public sealed class AudioBusEffectState`

纯托管音频总线滤波/闷音效果平滑插值状态机（适用于暂停、水下、受击耳鸣等低通滤波过渡）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioBusEffectState(float openCutoffHz, float muffledCutoffHz, float smoothingRate)` | 初始化总线低通滤波状态机。 |
| 属性 | `bool ShouldEnableEffect { get; }` | 获取效果是否应处于启用状态（当前截止频率显著低于开放频率）。 |
| 属性 | `float CurrentCutoffHz { get; }` | 获取当前生效截止频率（Hz）。 |
| 属性 | `float MuffledCutoffHz { get; }` | 获取闷音目标截止频率（Hz）。 |
| 属性 | `float OpenCutoffHz { get; }` | 获取常规未闷音截止频率（Hz）。 |
| 属性 | `float SmoothingRate { get; }` | 获取指数平滑逼近速率。 |
| 属性 | `float TargetCutoffHz { get; }` | 获取当前目标截止频率（Hz）。 |
| 方法 | `bool Update(float deltaSeconds)` | 按帧增量平滑推进截止频率。 返回：频率发生有效变化时返回 `true`。 |
| 方法 | `void SetMuffled(bool muffled)` | 切换标准闷音态（例如游戏暂停或进入菜单）。 |
| 方法 | `void SetTargetCutoffHz(float cutoffHz)` | 设置自定义目标截止频率（Hz）。 |
| 方法 | `void SnapToTarget()` | 立即跳转至目标截止频率而不经过过渡插值。 |

### `AudioBusEq6State` {#type-gframework-godot-audio-audiobuseq6state}

`public sealed class AudioBusEq6State`

纯托管 6 段均衡器（`AudioEffectEQ6`）平滑插值状态机： 管理 6 个频段（32 Hz / 100 Hz / 320 Hz / 1000 Hz / 3200 Hz / 10000 Hz）的当前与目标分贝增益， 所有频段均回归平直（`0 dB`）时自动旁路以保持零开销干声路径。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioBusEq6State(float smoothingRate)` | 纯托管 6 段均衡器（`AudioEffectEQ6`）平滑插值状态机： 管理 6 个频段（32 Hz / 100 Hz / 320 Hz / 1000 Hz / 3200 Hz / 10000 Hz）的当前与目标分贝增益， 所有频段均回归平直（`0 dB`）时自动旁路以保持零开销干声路径。 |
| 属性 | `bool ShouldEnableEffect { get; }` | 获取是否应启用 6 段均衡器效果（任一频段绝对增益超过 `0.05 dB` 时启用）。 |
| 属性 | `float SmoothingRate { get; }` | 获取指数平滑逼近速率。 |
| 方法 | `bool Update(float deltaSeconds)` | 按帧增量平滑推进全部 6 个频段增益。 返回：任意频段发生有效变化时返回 `true`。 |
| 方法 | `float GetBandGainDb(int bandIndex)` | 获取指定频段的当前生效分贝增益。 返回：当前增益（dB）。 |
| 方法 | `float GetTargetBandGainDb(int bandIndex)` | 获取指定频段的目标分贝增益。 返回：目标增益（dB）。 |
| 方法 | `void ResetFlat()` | 将全部 6 个频段目标增益重置为平直（`0 dB`）。 |
| 方法 | `void SetBandGainDb(int bandIndex, float gainDb)` | 设置单个频段的目标增益（夹取至 `[-60, 24]` dB）。 |
| 方法 | `void SetBandGainsDb(ReadOnlySpan<float> gainsDb)` | 一次性设置全部 6 个频段的目标增益（dB）。 |
| 方法 | `void SnapToTarget()` | 立即将全部频段当前增益跳转至目标值。 |
| 字段 | `const int BandCount` | 6 段均衡器固定频段数量。 |

### `AudioCueAdmittedEventArgs` {#type-gframework-godot-audio-audiocueadmittedeventargs}

`public sealed class AudioCueAdmittedEventArgs`

表示一次音效请求通过限流与声道分配后的准入事件参数（包含无头/冒烟抑制输出模式下的准入记录）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioCueAdmittedEventArgs(string cueId, string voiceGroup, int channelIndex, float gainDb, float pitchScale, bool playbackSuppressed, float pan)` | 表示一次音效请求通过限流与声道分配后的准入事件参数（包含无头/冒烟抑制输出模式下的准入记录）。 |
| 属性 | `bool PlaybackSuppressed { get; }` | 获取一个值，指示此次准入是否抑制了实际播放器输出。 |
| 属性 | `float GainDb { get; }` | 获取应用的分贝增益（dB）。 |
| 属性 | `float Pan { get; }` | 获取此次准入请求的归一化立体声声像偏移（`-1..+1`）。 |
| 属性 | `float PitchScale { get; }` | 获取应用的音高倍率。 |
| 属性 | `int ChannelIndex { get; }` | 获取分配到的音效槽索引。 |
| 属性 | `string CueId { get; }` | 获取准入的音效标识键。 |
| 属性 | `string VoiceGroup { get; }` | 获取命中的声道组名称。 |

### `AudioCueCatalog` {#type-gframework-godot-audio-audiocuecatalog}

`public sealed class AudioCueCatalog`

纯托管音效清单目录与确定性无连续重复变体选择器：负责解析 `audio_manifest.json`、 存储每条音效的默认播放策略，并为多变体音效提供可复现的洗牌索引选择。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioCueCatalog(uint seed)` | 使用可选确定性随机种子初始化音效清单目录。 |
| 属性 | `IEnumerable<AudioCueDefinition> Definitions { get; }` | 获取当前已注册的全部音效定义枚举。 |
| 属性 | `int Count { get; }` | 获取已注册音效定义数量。 |
| 属性 | `int SampleRate { get; }` | 获取清单声明的统一采样率（Hz）；未从清单加载时为 `0`。 |
| 方法 | `AudioCueCatalog LoadFromJson(string json, uint seed)` | 从 JSON 文本解析并构建一个新的 `AudioCueCatalog` 实例。 返回：包含清单内所有音效定义的目录实例。 |
| 方法 | `bool TryGetDefinition(string cueId, out AudioCueDefinition? definition)` | 尝试按标识获取音效定义。 返回：存在该定义时返回 `true`。 |
| 方法 | `int SelectNextVariantIndex(string cueId, int variantCount)` | 为指定音效选择一个确定性变体下标；当 `variantCount` 大于 1 时避免连续两次选中同一变体。 返回：选中的零基变体下标。 |
| 方法 | `IReadOnlyList<AudioCueDefinition> MergeJson(string json)` | 将 JSON 清单内容合并注册到当前目录中；重复的 `cueId` 将覆盖旧定义。 返回：本次调用解析并合并的音效定义列表。 |
| 方法 | `void Register(AudioCueDefinition definition)` | 以代码方式注册或更新一条音效定义。 |
| 方法 | `void ResetSelectionState()` | 将变体选择历史与随机数发生器重置为初始状态。 |

### `AudioCueDefinition` {#type-gframework-godot-audio-audiocuedefinition}

`public sealed class AudioCueDefinition`

描述清单中单条音效的变体资源路径、默认播放策略与可选程序化回退配方。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioCueDefinition()` | — |
| 属性 | `bool Loop { get; init; }` | 获取或设置是否为循环音轨。 |
| 属性 | `float GainDb { get; init; }` | 获取或设置默认分贝增益偏移（dB）。 |
| 属性 | `float PitchJitter { get; init; }` | 获取或设置默认音高对称抖动幅度。 |
| 属性 | `float VolumeJitterDb { get; init; }` | 获取或设置默认分贝增益对称抖动幅度（dB）。 |
| 属性 | `int MaxConcurrentSameCue { get; init; }` | 获取或设置默认同音效并发播放上限（小于等于 0 表示不限制）。 |
| 属性 | `int Priority { get; init; }` | 获取或设置默认抢占优先级。 |
| 属性 | `IReadOnlyList<string> VariantPaths { get; init; }` | 获取或设置候选音频变体资源路径列表（如 `res://...`）。 |
| 属性 | `ProceduralSfxRecipe? FallbackRecipe { get; init; }` | 获取或设置当所有外部变体文件缺失时的可选程序化合成回退配方。 |
| 属性 | `string Category { get; init; }` | 获取或设置可选语义分类标签（如 `explosion`、`impact`、`ui`）。 |
| 属性 | `string CueId { get; init; }` | 获取或设置音效唯一标识键。 |
| 属性 | `string VoiceGroup { get; init; }` | 获取或设置默认目标声道组名称，默认 `AudioVoiceGroups.Combat`。 |
| 属性 | `string? BusOverride { get; init; }` | 获取或设置可选默认音频总线覆写。 |
| 属性 | `ulong MinIntervalMsec { get; init; }` | 获取或设置默认最小限流间隔（毫秒）。 |

### `AudioCuePlayRequest` {#type-gframework-godot-audio-audiocueplayrequest}

`public readonly struct AudioCuePlayRequest`

描述一次音效播放请求及其声道组归属、优先级、限流间隔、增益偏移与音高抖动参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioCuePlayRequest(string CueId, string VoiceGroup, int Priority, ulong MinIntervalMsec, float GainDb, float PitchJitter, string? BusOverride)` | 描述一次音效播放请求及其声道组归属、优先级、限流间隔、增益偏移与音高抖动参数。 |
| 属性 | `float GainDb { get; init; }` | 附加分贝增益偏移（dB）。 |
| 属性 | `float Pan { get; init; }` | 可选的归一化立体声声像偏移（`-1` 最左，`0` 居中，`+1` 最右）；默认 `0f`。 |
| 属性 | `float PitchJitter { get; init; }` | 音高对称抖动幅度（例如 `0.07f` 表示 `[0.93, 1.07]`）。 |
| 属性 | `float VolumeJitterDb { get; init; }` | 可选的分贝增益对称随机抖动幅度（例如 `1.2f` 表示 `[-1.2, +1.2]` dB）；默认 `0f` 不抖动。 |
| 属性 | `int MaxConcurrentSameCue { get; init; }` | 可选的同声道组内相同 `AudioCuePlayRequest.CueId` 并发播放上限；小于等于 `0` 表示不限制。 |
| 属性 | `int Priority { get; init; }` | 同组全忙时的抢占优先级；值越大越不易被抢占。 |
| 属性 | `string CueId { get; init; }` | 音效资源标识键。 |
| 属性 | `string VoiceGroup { get; init; }` | 目标声道组名称，默认 `AudioVoiceGroups.Interface`。 |
| 属性 | `string? BusOverride { get; init; }` | 可选的单次播放音频总线覆写；为空时使用声道组默认总线。 |
| 属性 | `ulong MinIntervalMsec { get; init; }` | 同一 `CueId` 两次播放之间的最小限流间隔（毫秒）。 |

### `AudioDualVoiceCrossfader` {#type-gframework-godot-audio-audiodualvoicecrossfader}

`public sealed class AudioDualVoiceCrossfader`

双声道等功率（equal-power）背景音乐交叉淡入淡出状态机： 支持反向切换时平滑复用仍在播放的旧声道，以及双槽占满时挂起最新目标并在当前过渡结束后自动续切。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioDualVoiceCrossfader(IAudioMusicVoiceSink sink, float silentDb, float defaultCrossfadeSeconds, float defaultStopFadeSeconds)` | 初始化双声道交叉淡入淡出控制器。 |
| 属性 | `bool IsTransitioning { get; }` | 获取一个值，指示当前是否正在进行交叉淡入淡出或静默留白过渡。 |
| 属性 | `string? ActiveTargetTrack { get; }` | 获取当前正在过渡或已稳定的混音目标音轨。 |
| 属性 | `string? PendingGapTrack { get; }` | 获取当前三拍式过渡中挂起等待静默留白结束后切入的音轨键；无挂起音轨时为 `null`。 |
| 属性 | `string? RequestedTrack { get; }` | 获取调用方最新请求的目标音轨（即使双槽占满尚未开始过渡也会保留最新目标）。 |
| 方法 | `void RequestTrack(string? trackId, float targetGainDb, float? fadeSeconds)` | 请求切换到目标音轨或淡出至静音（`trackId` 为 `null` 或空白）。 |
| 方法 | `void RequestTrack(string? trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | 按指定过渡模式请求切换音轨；选择 `BgmTransitionMode.FadeOutGapFadeIn` 时将先淡出旧曲并留出静默间隙，再平滑淡入目标曲目。 |
| 方法 | `void Reset()` | 立即停止全部背景音乐声道并清空过渡状态。 |
| 方法 | `void Update(float deltaSeconds)` | 推进交叉淡入淡出与静默留白进度并向接收端输出等功率分贝音量，必要时停止淡出完成的声道并续切挂起目标。 |

### `AudioMuteChangedEventArgs` {#type-gframework-godot-audio-audiomutechangedeventargs}

`public sealed class AudioMuteChangedEventArgs`

包含全局静音状态变更通知的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioMuteChangedEventArgs(bool isMuted)` | 包含全局静音状态变更通知的事件参数。 |
| 属性 | `bool IsMuted { get; }` | 获取当前是否处于全局静音状态。 |

### `AudioPlaybackTelemetry` {#type-gframework-godot-audio-audioplaybacktelemetry}

`public sealed class AudioPlaybackTelemetry`

纯托管音频播放遥测计数器：记录音效准入/拒绝、按声道组计数与并发声道峰值，用于性能监控与诊断包导出。

> 线程安全约定：本类型非线程安全，所有记录（`AudioPlaybackTelemetry.RecordAdmitted(string, int)` / `AudioPlaybackTelemetry.RecordRejected()`）、 快照捕获（`AudioPlaybackTelemetry.CaptureSnapshot()`）与重置（`AudioPlaybackTelemetry.Reset()`）操作须在 Godot 主线程或由调用方通过外部同步串行调用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioPlaybackTelemetry()` | — |
| 属性 | `int PeakConcurrentVoices { get; }` | 获取观测到的峰值同时活跃声道数。 |
| 属性 | `long TotalAdmitted { get; }` | 获取累计准入播放总次数。 |
| 属性 | `long TotalRejected { get; }` | 获取累计被限流、并发上限或抢占失败拒绝的次数。 |
| 方法 | `AudioPlaybackTelemetrySnapshot CaptureSnapshot()` | 捕获当前遥测计数器的不可变快照。 返回：遥测快照。 |
| 方法 | `void RecordAdmitted(string voiceGroup, int activeVoices)` | 记录一次准入播放与当前估算活跃声道数。 |
| 方法 | `void RecordRejected()` | 记录一次播放请求被拒绝（限流、缺失、并发上限或空间剔除）。 |
| 方法 | `void Reset()` | 重置所有遥测计数。 |

### `AudioPlaybackTelemetrySnapshot` {#type-gframework-godot-audio-audioplaybacktelemetrysnapshot}

`public sealed class AudioPlaybackTelemetrySnapshot`

音频播放遥测不可变快照：汇总累计准入次数、被限流/拒绝次数、峰值并发声道数与按组统计。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioPlaybackTelemetrySnapshot(long TotalAdmitted, long TotalRejected, int PeakConcurrentVoices, IReadOnlyDictionary<string, long> AdmittedByGroup)` | 音频播放遥测不可变快照：汇总累计准入次数、被限流/拒绝次数、峰值并发声道数与按组统计。 |
| 属性 | `int PeakConcurrentVoices { get; init; }` | 观测到的同时活跃声道峰值。 |
| 属性 | `IReadOnlyDictionary<string, long> AdmittedByGroup { get; init; }` | 按声道组名称汇总的累计准入次数。 |
| 属性 | `long TotalAdmitted { get; init; }` | 累计准入播放总次数。 |
| 属性 | `long TotalRejected { get; init; }` | 累计因限流、并发上限或槽满被拒绝的次数。 |

### `AudioSpatialCalculator` {#type-gframework-godot-audio-audiospatialcalculator}

`public static class AudioSpatialCalculator`

纯托管 2D 空间声像与距离衰减计算器：将声源与听者坐标映射为分贝偏移与立体声声像，不依赖引擎节点。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `AudioSpatialResult Compute(float sourceX, float sourceY, float listenerX, float listenerY, AudioSpatialOptions? options)` | 根据声源坐标与听者坐标计算 2D 距离衰减与水平立体声声像。 返回：包含增益偏移、声像与剔除标记的计算结果。 |

### `AudioSpatialOptions` {#type-gframework-godot-audio-audiospatialoptions}

`public sealed class AudioSpatialOptions`

配置 2D 空间声像与距离衰减计算参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioSpatialOptions()` | — |
| 属性 | `bool CullBeyondMaxDistance { get; init; }` | 获取或设置超过 `AudioSpatialOptions.MaxDistance` 后是否标记为不可听见以跳过播放。 |
| 属性 | `float MaxAttenuationDb { get; init; }` | 获取或设置在 `AudioSpatialOptions.MaxDistance` 处的最大分贝衰减幅度（正值 dB），默认 `14f`。 |
| 属性 | `float MaxDistance { get; init; }` | 获取或设置达到最大衰减的距离上限（世界单位），默认 `1600f`。 |
| 属性 | `float PanHalfWidth { get; init; }` | 获取或设置对应满左/满右声像的水平半宽距离（世界单位），默认 `800f`。 |
| 属性 | `float ReferenceDistance { get; init; }` | 获取或设置不产生距离衰减的参考半径（世界单位），默认 `240f`。 |

### `AudioSpatialResult` {#type-gframework-godot-audio-audiospatialresult}

`public readonly struct AudioSpatialResult`

表示一次 2D 空间音效定位计算的结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioSpatialResult(float GainDbOffset, float Pan, bool IsCulled)` | 表示一次 2D 空间音效定位计算的结果。 |
| 属性 | `bool IsCulled { get; init; }` | 当距离超限且启用剔除时为 `true`。 |
| 属性 | `float GainDbOffset { get; init; }` | 因距离产生的非正分贝增益偏移（dB）。 |
| 属性 | `float Pan { get; init; }` | 归一化立体声声像（`-1` 最左，`0` 居中，`+1` 最右）。 |

### `AudioStemBlendState` {#type-gframework-godot-audio-audiostemblendstate}

`public sealed class AudioStemBlendState`

纯托管多轨同步分轨（Stem）权重平滑过渡状态机： 驱动各同步音频层在静默分贝与激活分贝之间按独立的淡入/淡出速率平滑插值，适用于战斗紧张度、阶段叠加等动态配乐控制。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioStemBlendState(int stemCount, float silentDb, float defaultActiveDb, float riseSeconds, float fallSeconds)` | 初始化同步分轨权重状态机。 |
| 属性 | `int StemCount { get; }` | 获取托管的同步分轨总数。 |
| 方法 | `bool Update(float deltaSeconds)` | 按增量时间推进所有分轨的混合权重平滑过渡。 返回：任一分轨权重发生变化时返回 `true`。 |
| 方法 | `float GetStemBlend(int stemIndex)` | 获取指定分轨当前的归一化混合权重（`[0, 1]`）。 返回：当前混合权重。 |
| 方法 | `float GetStemVolumeDb(int stemIndex)` | 获取指定分轨当前对应的分贝音量（dB）。 返回：当前音量（dB）。 |
| 方法 | `void SetStemActive(int stemIndex, bool active, bool immediate)` | 以开关语义设置指定分轨目标权重（0 或 1）。 |
| 方法 | `void SetStemActiveDb(int stemIndex, float activeDb)` | 配置指定分轨满激活时的目标分贝增益。 |
| 方法 | `void SetStemTarget(int stemIndex, float target, bool immediate)` | 设置指定分轨的连续目标权重（夹取至 `[0, 1]`）。 |

### `AudioVoiceGroupConfig` {#type-gframework-godot-audio-audiovoicegroupconfig}

`public sealed class AudioVoiceGroupConfig`

描述单个独立音效声道组的名称、并发声道数与首选 Godot 音频总线名称。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioVoiceGroupConfig(string name, int voiceCount, string preferredBusName)` | 初始化单个独立音效声道组配置并校验参数合法性。 |
| 属性 | `int VoiceCount { get; }` | 获取该声道组独占的并发播放槽数量。 |
| 属性 | `string Name { get; }` | 获取声道组唯一名称。 |
| 属性 | `string PreferredBusName { get; }` | 获取首选 Godot 音频总线名称。 |

### `AudioVoiceGroups` {#type-gframework-godot-audio-audiovoicegroups}

`public static class AudioVoiceGroups`

定义 `GodotAudioService` 默认提供的标准音效声道组名称常量。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `const string Combat` | 高频战斗或环境交互音效组。 |
| 字段 | `const string Interface` | 用户界面悬停、点击与反馈音效组。 |
| 字段 | `const string Priority` | 高优先级提示、警报或结算事件音效组。 |

### `AudioVoicePool` {#type-gframework-godot-audio-audiovoicepool}

`public sealed class AudioVoicePool`

纯托管音效声道池调度器：按独立声道组隔离并发槽、执行按音效限流、空闲优先轮询、 满载优先级抢占与确定性音高微抖动。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioVoicePool(IEnumerable<AudioVoiceGroupConfig> groups, Func<ulong> getTicksMsec, Func<int, bool> isChannelPlaying, uint pitchRngSeed)` | 使用声道组配置、时钟源与播放状态查询委托初始化声道池调度器。 |
| 属性 | `int TotalChannels { get; }` | 获取所有声道组合计分配的总槽位数量。 |
| 方法 | `bool TryAcquireChannel(AudioCuePlayRequest request, out int channelIndex, out float pitchScale)` | 尝试为一次音效播放请求分配声道槽并计算音高倍率。 返回：成功准入并分配声道时返回 `true`；被限流、声道组未知、超出同音效并发上限或高优先级占满时返回 `false`。 |
| 方法 | `bool TryAcquireChannel(AudioCuePlayRequest request, out int channelIndex, out float pitchScale, out float gainDbOffset)` | 尝试为一次音效播放请求分配声道槽，并计算音高倍率与确定性分贝增益抖动偏移。 返回：成功准入并分配声道时返回 `true`；被限流、声道组未知、超出同音效并发上限或高优先级占满时返回 `false`。 |
| 方法 | `bool TryGetGroupChannelRange(string voiceGroup, out int startChannel, out int channelCount)` | 获取指定声道组在总池中的起始槽位索引与槽位数量。 返回：找到对应声道组返回 `true`。 |
| 方法 | `string GetChannelDefaultBus(int channelIndex)` | 获取指定槽位配置的默认 Godot 音频总线名称。 返回：首选总线名称。 |
| 方法 | `void Reset()` | 重置限流记录、轮询游标、声道优先级、音效标识与随机序列状态。 |

### `BgmTransitionMode` {#type-gframework-godot-audio-bgmtransitionmode}

`public enum BgmTransitionMode`

背景音乐音轨切换过渡模式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Crossfade` | 双声道等功率交叉淡入淡出（旧曲淡出的同时新曲淡入）。 |
| 字段 | `FadeOutGapFadeIn` | 三拍式过渡：先将旧曲淡出至静音，静默留白指定间隙后再淡入目标新曲。 |

### `GodotAudioBusEffectsController` {#type-gframework-godot-audio-godotaudiobuseffectscontroller}

`public sealed class GodotAudioBusEffectsController`

Godot 音频总线动态效果控制器：统一驱动指定总线上的低通滤波（`AudioEffectLowPassFilter`）、 增益闪避（`AudioEffectAmplify`）与 6 段均衡器（`AudioEffectEQ6`）平滑过渡， 按需惰性绑定效果器并在回归常规态时自动旁路以保持零成本干声质量。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAudioBusEffectsController(string busName, float openCutoffHz, float muffledCutoffHz, float smoothingRate)` | 初始化指定音频总线的效果控制器。 |
| 属性 | `AudioBusDuckingState DuckingState { get; }` | 获取底层纯托管增益闪避插值状态机。 |
| 属性 | `AudioBusEffectState State { get; }` | 获取底层纯托管低通滤波插值状态机。 |
| 属性 | `AudioBusEq6State Eq6State { get; }` | 获取底层纯托管 6 段均衡器插值状态机。 |
| 方法 | `void ResetEq6(bool immediate)` | 将 6 段均衡器全部频段恢复为平直（`0 dB`）。 |
| 方法 | `void SetDucked(bool ducked, float duckGainDb, bool immediate)` | 切换总线闪避开关状态。 |
| 方法 | `void SetDucking(float targetGainDb, bool immediate)` | 设置总线目标增益闪避分贝值（通过 `AudioEffectAmplify` 驱动）。 |
| 方法 | `void SetEq6GainsDb(ReadOnlySpan<float> gainsDb, bool immediate)` | 一次性设置 6 段均衡器全部频段的目标增益（dB）。 |
| 方法 | `void SetEqBandGainDb(int bandIndex, float gainDb, bool immediate)` | 设置 6 段均衡器指定频段的目标增益（通过 `AudioEffectEQ6` 驱动）。 |
| 方法 | `void SetMuffled(bool muffled, bool immediate)` | 切换总线闷音目标状态。 |
| 方法 | `void Update(float deltaSeconds)` | 每帧推进低通滤波、增益闪避与 6 段均衡器平滑过渡并按需同步到 `AudioServer`。 |

### `GodotAudioService` {#type-gframework-godot-audio-godotaudioservice}

`public class GodotAudioService`

Godot 运行期全局音频服务节点：提供按组隔离的 SFX 声道池（含限流、优先级抢占、确定性音高抖动）、 清单驱动的多变体音效库、双声道等功率 BGM 交叉淡入淡出、可选环境音铺底、全局主总线静音与无头/冒烟抑制模式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAudioService()` | 使用默认配置初始化 Godot 运行期音频服务节点。 |
| 构造函数 | `GodotAudioService(GodotAudioServiceOptions options)` | Godot 运行期全局音频服务节点：提供按组隔离的 SFX 声道池（含限流、优先级抢占、确定性音高抖动）、 清单驱动的多变体音效库、双声道等功率 BGM 交叉淡入淡出、可选环境音铺底、全局主总线静音与无头/冒烟抑制模式。 |
| 属性 | `AudioCueCatalog Catalog { get; }` | 获取当前音频服务关联的音效清单目录（用于查询定义或注册多变体策略）。 |
| 属性 | `AudioPlaybackTelemetry Telemetry { get; }` | 获取音效播放遥测计数器（准入/拒绝次数、按组统计与峰值并发声道数）。 |
| 属性 | `AudioStreamPlayer? AmbientPlayer { get; }` | 获取底层环境音铺底播放器实例（供派生子类进行频谱探测、自定义总线或混音钩子扩展）。 |
| 属性 | `bool IsMuted { get; }` | 获取当前主总线是否处于静音状态。 |
| 属性 | `bool IsPlaybackSuppressed { get; set; }` | 获取或设置是否抑制硬件播放输出（无头/冒烟模式下仍运行限流、准入事件与混音状态机）。 |
| 属性 | `bool IsPlaybackSuspended { get; }` | 获取当前是否处于窗口失焦/挂起暂停状态（通过 `GodotAudioService.SetPlaybackSuspended(bool)` 切换全部活跃播放器的 `StreamPaused`）。 |
| 属性 | `int AdmittedCueCount { get; }` | 获取累计通过限流与声道分配的音效播放次数。 |
| 属性 | `IReadOnlyList<AudioStreamPlayer> BgmPlayers { get; }` | 获取底层双声道背景音乐播放器只读列表（供派生子类同步播放进度、状态或自定义混音）。 |
| 属性 | `string? RequestedAmbient { get; }` | 获取最新请求的环境音轨键。 |
| 属性 | `string? RequestedBgm { get; }` | 获取最新请求的背景音乐音轨键。 |
| 方法 | `bool HasAmbient(string trackId)` | 检查环境音库是否已注册指定音轨键。 返回：已注册时返回 `true`。 |
| 方法 | `bool HasBgm(string trackId)` | 检查背景音乐库是否已注册指定音轨键。 返回：已注册时返回 `true`。 |
| 方法 | `bool HasSfx(string cueId)` | 检查音效库是否已注册指定音效键。 返回：已注册时返回 `true`。 |
| 方法 | `bool PlayCue(string cueId, AudioCueOptions? options)` | 按音效清单目录中的默认策略播放音效，并合并可选单次覆写参数（不与旧版 `GodotAudioService.PlaySfx(string, string, ulong, float, float, int, string)` 产生单参重载冲突）。 返回：成功准入时返回 `true`。 |
| 方法 | `bool PlayCue(string cueId, float gainDbOffset, ulong? minIntervalOverride, string? busOverride)` | 使用清单默认策略播放指定标识音效，并显式传入附加增益偏移与可选限流/总线覆写。 返回：成功准入时返回 `true`。 |
| 方法 | `bool PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialOptions? spatialOptions, AudioCueOptions? cueOptions)` | 基于 2D 声源与听者坐标计算距离衰减与声像，并合并可选 `AudioCueOptions` 后播放音效。 返回：未被空间剔除且成功准入时返回 `true`。 |
| 方法 | `bool PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialOptions? spatialOptions, float gainDbOffset)` | 基于 2D 声源与听者坐标计算距离衰减与声像后，按清单策略播放音效。 默认池化播放器将应用距离分贝衰减，同时把夹取后的立体声声像通过 `GodotAudioService.CueAdmitted` 与 `GodotAudioService.OnVoiceDispatched(AudioStreamPlayer, AudioCuePlayRequest)` 透传给自定义空间混音子类。 返回：未被空间剔除且成功准入时返回 `true`。 |
| 方法 | `bool PlaySfx(AudioCuePlayRequest request)` | 通过完整请求对象在对应声道组中播放一条已注册音效（多变体音效自动无连续重复轮选）。 返回：通过限流与声道分配时返回 `true`；未注册、被限流或被高优先级占满时返回 `false`。 |
| 方法 | `bool PlaySfx(string cueId, string voiceGroup, ulong minIntervalMsec, float gainDb, float pitchJitter, int priority, string? busOverride)` | 使用便捷参数在指定声道组中播放一条已注册音效。 返回：成功准入时返回 `true`。 |
| 方法 | `bool RegisterCueDefinition(AudioCueDefinition definition, Func<string, AudioStream?>? streamLoader, int fallbackSampleRate)` | 注册单条清单音效定义并尝试加载其变体资源；全部资源缺失时按需使用 `AudioCueDefinition.FallbackRecipe` 合成回退流。 返回：成功注册至少一条可用音频流时返回 `true`。 |
| 方法 | `bool RegisterSfxWithFallback(string cueId, string? path, Func<AudioStream> fallback)` | 优先注册可选外部音效，缺失时才创建回退流。 返回：是否成功使用外部资源。 |
| 方法 | `bool RegisterSfxWithFallback(string cueId, string? path, Func<AudioStream> fallback, out AudioStream selected)` | 返回实际登记的音频流；返回值指示是否使用外部资源。 返回：是否成功使用外部资源。 |
| 方法 | `bool TryLoadAmbient(string trackId, bool enableLoop, params string[] candidatePaths)` | 按顺序尝试从候选资源路径加载一条环境底噪音轨并注册到环境音库（可选自动开启 OGG/WAV 循环）。 返回：成功加载并注册时返回 `true`。 |
| 方法 | `bool TryLoadBgm(string trackId, bool enableLoop, params string[] candidatePaths)` | 按顺序尝试从候选资源路径加载一条背景音乐流并注册到音轨库（可选自动开启 OGG/WAV 循环）。 返回：成功加载并注册时返回 `true`。 |
| 方法 | `int FadeOutVoiceGroup(string voiceGroup, float fadeSeconds)` | 平滑淡出并停止指定声道组中所有正在播放的音效通道（含匹配的 2D 空间音效声道，适用于切场或跳过过场时消除突兀截断）。 返回：受到淡出或停止影响的活跃通道数量。 |
| 方法 | `int LoadAudioManifest(string json, Func<string, AudioStream?>? streamLoader)` | 从 `audio_manifest.json` 文本批量注册本次清单中的多变体音效与默认播放策略（不重复加载先前已合并的清单条目）。 返回：本次清单中成功注册至少一条音频流的音效条目数量。 |
| 方法 | `int LoadAudioManifestFromPath(string manifestPath, Func<string, AudioStream?>? streamLoader)` | 从指定 Godot 资源路径（如 `res://audio/audio_manifest.json`）读取清单文本并批量注册音效定义。 返回：成功注册的音效条目数；文件缺失或读取失败返回 `0`。 |
| 方法 | `string ResolveBus(string preferredBus)` | 将首选总线名称解析为当前 Godot 音频布局中存在的总线，不存在时回退至主总线。 返回：解析后的可用总线名称。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void ConfigureOptions(GodotAudioServiceOptions options)` | 在节点进入场景树前替换音频服务配置。 |
| 方法 | `void EnsureActiveStreamsAlive()` | 检查当前期望处于播放状态的背景音乐与环境音播放器；若因音频设备切换或驱动中断意外停止， 则在非抑制、非挂起且音轨配置为循环播放时自动拉起对应音频流。 |
| 方法 | `void OnAudioProcess(double delta)` | 子类可扩展钩子：在基础 BGM 与环境音混音更新后执行自定义动态混音逻辑（例如战斗紧张度 EQ）。 |
| 方法 | `void OnAudioReady()` | 子类可扩展钩子：在基础声道池创建完成后注册游戏专属音效库或配置总线效果。 |
| 方法 | `void OnVoiceDispatched(AudioStreamPlayer player, AudioCuePlayRequest request)` | 子类可扩展钩子：在单条音效开始于池化播放器上播放后触发，可用于应用自定义立体声声像或空间总线路由。 |
| 方法 | `void RegisterAmbient(string trackId, AudioStream stream)` | 向环境音库注册一条音频流。 |
| 方法 | `void RegisterBgm(string trackId, AudioStream stream)` | 向背景音乐库注册一条音频流。 |
| 方法 | `void RegisterSfx(string cueId, AudioStream stream)` | 向音效库注册一条已加载或程序化生成的音效流。 |
| 方法 | `void RegisterSfxVariants(string cueId, IReadOnlyList<AudioStream> streams)` | 向音效库注册同一标识的多个音频变体，播放时自动按确定性无连续重复策略轮选。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SetAmbient(string? trackId, float targetGainDb)` | 平滑切换背景环境音铺底；传入 `null` 或未注册音轨将淡出至静音。 |
| 方法 | `void SetBgm(string? trackId, float targetGainDb, float? fadeSeconds)` | 平滑交叉淡入淡出切换到目标背景音乐；传入 `null` 或未注册音轨将淡出至静音。 |
| 方法 | `void SetBgm(string? trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | 按指定过渡模式切换背景音乐（支持等功率交叉淡入或淡出-静默留白-淡入三拍式过渡）。 |
| 方法 | `void SetMuted(bool muted)` | 设置全局主总线静音状态并在变化时触发 `GodotAudioService.MuteChanged`。 |
| 方法 | `void SetPlaybackSuspended(bool suspended)` | 切换全部池化音频播放器的 `AudioStreamPlayer.StreamPaused` 挂起状态（适用于应用失焦/后台挂起与恢复）， 保留音轨播放位置与淡入淡出状态机而不强制停止音频流。 |
| 方法 | `void Shutdown()` | 停止全部播放器并释放音频流引用，供宿主在优雅关闭前调用。 |
| 方法 | `void ToggleMute()` | 切换全局主总线静音状态。 |
| 事件 | `event EventHandler<AudioCueAdmittedEventArgs>? CueAdmitted` | 当某条音效请求通过限流与声道分配时触发（包括抑制播放模式）。 |
| 事件 | `event EventHandler<AudioMuteChangedEventArgs>? MuteChanged` | 当全局静音状态变化时触发。 |

### `GodotAudioService.GodotInternal` {#type-gframework-godot-audio-godotaudioservice-godotinternal}

`protected static class GodotAudioService.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotAudioService.MethodName` {#type-gframework-godot-audio-godotaudioservice-methodname}

`public class GodotAudioService.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ApplyInitialSuspensionState` | — |
| 字段 | `static readonly StringName CancelVoiceFadeForChannel` | — |
| 字段 | `static readonly StringName CountActiveSfxVoices` | — |
| 字段 | `static readonly StringName DispatchSpatial2DVoice` | — |
| 字段 | `static readonly StringName EnableLoopIfSupported` | — |
| 字段 | `static readonly StringName EnsureActiveStreamsAlive` | — |
| 字段 | `static readonly StringName FadeOutSpatial2DVoiceGroup` | — |
| 字段 | `static readonly StringName FadeOutStandardVoiceGroup` | — |
| 字段 | `static readonly StringName FadeOutVoiceGroup` | — |
| 字段 | `static readonly StringName GetOrCreateBusStringName` | — |
| 字段 | `static readonly StringName HasAmbient` | — |
| 字段 | `static readonly StringName HasBgm` | — |
| 字段 | `static readonly StringName HasSfx` | — |
| 字段 | `static readonly StringName InitializeAmbientChannel` | — |
| 字段 | `static readonly StringName InitializePools` | — |
| 字段 | `static readonly StringName InitializeSpatial2DPool` | — |
| 字段 | `static readonly StringName IsStreamLooping` | — |
| 字段 | `static readonly StringName OnAudioProcess` | — |
| 字段 | `static readonly StringName OnAudioReady` | — |
| 字段 | `static readonly StringName PlaySfx` | — |
| 字段 | `static readonly StringName RegisterAmbient` | — |
| 字段 | `static readonly StringName RegisterBgm` | — |
| 字段 | `static readonly StringName RegisterSfx` | — |
| 字段 | `static readonly StringName ResolveBus` | — |
| 字段 | `static readonly StringName ResolveBusName` | — |
| 字段 | `static readonly StringName ResumeSuspendedPlayers` | — |
| 字段 | `static readonly StringName SetAmbient` | — |
| 字段 | `static readonly StringName SetMuted` | — |
| 字段 | `static readonly StringName SetPlaybackSuspended` | — |
| 字段 | `static readonly StringName ShouldReviveStream` | — |
| 字段 | `static readonly StringName Shutdown` | — |
| 字段 | `static readonly StringName SuspendActivePlayers` | — |
| 字段 | `static readonly StringName SuspendActiveSpatialPlayers` | — |
| 字段 | `static readonly StringName ToggleMute` | — |
| 字段 | `static readonly StringName TryLoadAmbient` | — |
| 字段 | `static readonly StringName TryLoadBgm` | — |
| 字段 | `static readonly StringName UpdateStreamLivenessWatchdog` | — |
| 字段 | `static readonly StringName UpdateVoiceFades` | — |

### `GodotAudioService.PropertyName` {#type-gframework-godot-audio-godotaudioservice-propertyname}

`public class GodotAudioService.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _ambientPlayer` | — |
| 字段 | `static readonly StringName _initialized` | — |
| 字段 | `static readonly StringName _livenessWatchdogElapsed` | — |
| 字段 | `static readonly StringName _musicPlayers` | — |
| 字段 | `static readonly StringName _sfxPool` | — |
| 字段 | `static readonly StringName _spatial2DChannelGroups` | — |
| 字段 | `static readonly StringName _spatial2DPool` | — |
| 字段 | `static readonly StringName AdmittedCueCount` | — |
| 字段 | `static readonly StringName AmbientPlayer` | — |
| 字段 | `static readonly StringName IsMuted` | — |
| 字段 | `static readonly StringName IsPlaybackSuppressed` | — |
| 字段 | `static readonly StringName IsPlaybackSuspended` | — |
| 字段 | `static readonly StringName RequestedAmbient` | — |
| 字段 | `static readonly StringName RequestedBgm` | — |

### `GodotAudioService.SignalName` {#type-gframework-godot-audio-godotaudioservice-signalname}

`public class GodotAudioService.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotAudioServiceOptions` {#type-gframework-godot-audio-godotaudioserviceoptions}

`public sealed class GodotAudioServiceOptions`

配置 `GodotAudioService` 的声道组布局、音频总线名称、淡入淡出时长与音高随机种子。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAudioServiceOptions()` | — |
| 属性 | `bool EnableAmbientChannel { get; set; }` | 获取或设置是否启用独立环境音铺底播放器，默认 `true`。 |
| 属性 | `bool EnableSpatial2DPool { get; set; }` | 获取或设置是否启用 2D 立体声声像池（基于 `AudioStreamPlayer2D`），开启后 `GodotAudioService.PlayCueAt(string, Vector2, Vector2, AudioSpatialOptions, float)` 将在世界坐标处渲染左右声像。 默认为 `false`。 |
| 属性 | `float AmbientFadeInRate { get; set; }` | 获取或设置环境音进入时的淡入速率（每秒线性增益增长量），默认 `1.4f`。 |
| 属性 | `float AmbientFadeOutRate { get; set; }` | 获取或设置环境音切轨时的淡出速率（每秒线性增益衰减量），默认 `2.2f`。 |
| 属性 | `float DefaultCrossfadeSeconds { get; set; }` | 获取或设置双声道 BGM 默认交叉淡入淡出时长（秒），默认 `0.85f`。 |
| 属性 | `float DefaultStopFadeSeconds { get; set; }` | 获取或设置 BGM 淡出至静音的默认时长（秒），默认 `0.25f`。 |
| 属性 | `float SilentDb { get; set; }` | 获取或设置静音底噪分贝下限（dB），默认 `-72f`。 |
| 属性 | `float Spatial2DMaxDistance { get; set; }` | 获取或设置 2D 空间音效池播放器的最大听距（像素，默认 `2000f`）。 |
| 属性 | `float Spatial2DPanningStrength { get; set; }` | 获取或设置 2D 空间音效池播放器的立体声声像强度（默认 `1f`）。 |
| 属性 | `float StreamLivenessWatchdogIntervalSeconds { get; set; }` | 获取或设置活跃 BGM / 环境音流保活看门狗巡检周期（秒）；不大于 `0f` 时禁用自动巡检（默认 `0f`）。 |
| 属性 | `IList<AudioVoiceGroupConfig> VoiceGroups { get; set; }` | 获取或设置音效声道组配置列表；默认包含 `AudioVoiceGroups.Combat`(8)、 `AudioVoiceGroups.Interface`(2) 与 `AudioVoiceGroups.Priority`(2)。 |
| 属性 | `int Spatial2DPoolSize { get; set; }` | 获取或设置 2D 空间音效池容量（默认 `8`）。 |
| 属性 | `string AmbientBusName { get; set; }` | 获取或设置环境音铺底总线名称，默认 `"Ambient"`。 |
| 属性 | `string MasterBusName { get; set; }` | 获取或设置主总线名称，默认 `"Master"`。 |
| 属性 | `string MusicBusName { get; set; }` | 获取或设置背景音乐总线名称，默认 `"Music"`。 |
| 属性 | `string Spatial2DBusName { get; set; }` | 获取或设置 2D 空间音效池默认路由总线（默认 `"SFX"`）。 |
| 属性 | `uint PitchRngSeed { get; set; }` | 获取或设置确定性音高抖动随机发生器的非零种子，默认 `0x13579BDFu`。 |

### `GodotSynchronizedMusicController` {#type-gframework-godot-audio-godotsynchronizedmusiccontroller}

`public sealed class GodotSynchronizedMusicController`

驱动 Godot `AudioStreamSynchronized` 多分轨动态配乐的轻量控制器： 内部复用 `AudioStemBlendState` 管理各分轨目标权重与平滑升降，自动同步写入各同步流音量。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSynchronizedMusicController(AudioStreamSynchronized stream, float silentDb, float defaultActiveDb, float riseSeconds, float fallSeconds)` | 使用同步音频流与分轨渐变参数初始化动态分轨音乐控制器。 |
| 属性 | `AudioStemBlendState State { get; }` | 获取托管的纯逻辑分轨权重状态机。 |
| 属性 | `AudioStreamSynchronized Stream { get; }` | 获取底层同步音频流资源。 |
| 方法 | `bool Update(float deltaSeconds)` | 每帧推进分轨权重过渡，并在有变化时同步更新 `AudioStreamSynchronized` 音量。 返回：本帧有分轨音量变更时返回 `true`。 |
| 方法 | `void ApplyAllVolumes()` | 立即将所有分轨当前状态机计算的分贝音量写入底层同步音频流。 |
| 方法 | `void SetStemActive(int stemIndex, bool active, bool immediate)` | 设置指定分轨的激活开关状态。 |
| 方法 | `void SetStemActiveDb(int stemIndex, float activeDb)` | 配置指定分轨满激活时的分贝增益并立即刷新当前音量。 |
| 方法 | `void SetStemTarget(int stemIndex, float target, bool immediate)` | 设置指定分轨的连续目标混合权重（`[0, 1]`）。 |

### `GodotUiAudioBinder` {#type-gframework-godot-audio-godotuiaudiobinder}

`public static class GodotUiAudioBinder`

递归为 Godot UI 节点树中的 `BaseButton` 幂等绑定悬停、焦点进入（`Control.FocusEntered`）与默认点击音效， 并支持保留自定义点击音效标记及处理禁用按钮点击反馈。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryHandleDisabledButtonClick(InputEvent? inputEvent, Viewport? viewport, Action<string, ulong> playCue, GodotUiAudioOptions? options)` | 使用自定义播放委托检测鼠标左键点击禁用按钮并播放反馈音效。 返回：命中禁用按钮并触发反馈时返回 `true`。 |
| 方法 | `bool TryHandleDisabledButtonClick(InputEvent? inputEvent, Viewport? viewport, GodotAudioService? audio, GodotUiAudioOptions? options)` | 在根宿主 `_Input` 中检测鼠标左键点击处于禁用状态的悬停按钮并播放禁用反馈音效。 返回：命中禁用按钮并触发反馈时返回 `true`。 |
| 方法 | `void AttachButton(BaseButton button, Action<string, ulong> playCue, string? clickCueId, GodotUiAudioOptions? options)` | 使用自定义播放委托为单个按钮幂等绑定悬停与点击音效。 |
| 方法 | `void AttachButton(BaseButton button, GodotAudioService? audio, string? clickCueId, GodotUiAudioOptions? options)` | 为单个按钮幂等绑定悬停与可选点击音效（传入非默认 `clickCueId` 时自动标记自定义点击）。 |
| 方法 | `void AttachTree(Node root, Action<string, ulong> playCue, GodotUiAudioOptions? options)` | 使用自定义播放委托递归为节点树中的所有 `BaseButton` 幂等绑定悬停与默认点击音效。 |
| 方法 | `void AttachTree(Node root, GodotAudioService? audio, GodotUiAudioOptions? options)` | 递归为节点树中的所有 `BaseButton` 幂等绑定悬停与默认点击音效。 |
| 方法 | `void MarkCustomClick(BaseButton button, GodotUiAudioOptions? options)` | 标记指定按钮使用独立自定义点击音效，避免递归绑树时叠加播放默认点击音效。 |

### `GodotUiAudioOptions` {#type-gframework-godot-audio-godotuiaudiooptions}

`public sealed class GodotUiAudioOptions`

配置 `GodotUiAudioBinder` 的默认 UI 音效键名、限流间隔、声道组与节点元数据标记键。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiAudioOptions()` | — |
| 属性 | `bool EnableFocusAudio { get; set; }` | 获取或设置是否启用控件获得焦点音效，默认 `true`。 |
| 属性 | `string BoundMetaKey { get; set; }` | 获取或设置防止重复绑定信号的节点元数据键，默认 `"_gf_audio_bound"`。 |
| 属性 | `string ClickCueId { get; set; }` | 获取或设置默认按钮点击音效键，默认 `"ui.click"`。 |
| 属性 | `string CustomClickMetaKey { get; set; }` | 获取或设置标识按钮拥有自定义点击音效的节点元数据键，默认 `"_gf_custom_audio_click"`。 |
| 属性 | `string DisabledClickCueId { get; set; }` | 获取或设置禁用按钮被点击时的提示音效键，默认 `"ui.disabled"`。 |
| 属性 | `string FocusCueId { get; set; }` | 获取或设置默认控件获得焦点（`Control.FocusEntered`）时的音效键，默认 `"ui.focus"`。 |
| 属性 | `string HoverCueId { get; set; }` | 获取或设置默认按钮悬停音效键，默认 `"ui.hover"`。 |
| 属性 | `string VoiceGroup { get; set; }` | 获取或设置 UI 音效使用的声道组名称，默认 `AudioVoiceGroups.Interface`。 |
| 属性 | `ulong ClickMinIntervalMsec { get; set; }` | 获取或设置点击音效的最小限流间隔（毫秒），默认 `45`。 |
| 属性 | `ulong DisabledClickMinIntervalMsec { get; set; }` | 获取或设置禁用按钮点击音效的最小限流间隔（毫秒），默认 `120`。 |
| 属性 | `ulong FocusMinIntervalMsec { get; set; }` | 获取或设置焦点音效的最小限流间隔（毫秒），默认 `70`。 |
| 属性 | `ulong HoverMinIntervalMsec { get; set; }` | 获取或设置悬停音效的最小限流间隔（毫秒），默认 `70`。 |

### `IAudioAmbientVoiceSink` {#type-gframework-godot-audio-iaudioambientvoicesink}

`public interface IAudioAmbientVoiceSink`

抽象单声道环境音铺底淡入淡出控制器对底层播放器的最小操作接口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void SetAmbientVolumeDb(float volumeDb)` | 更新环境音播放器的当前分贝音量。 |
| 方法 | `void StartAmbient(string trackId, float initialVolumeDb)` | 启动指定环境音轨并应用初始分贝音量。 |
| 方法 | `void StopAmbient()` | 停止并清空当前环境音播放器。 |

### `IAudioMusicVoiceSink` {#type-gframework-godot-audio-iaudiomusicvoicesink}

`public interface IAudioMusicVoiceSink`

抽象双声道背景音乐交叉淡入淡出控制器对底层播放槽（0 / 1）的最小操作接口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void SetVoiceVolumeDb(int slot, float volumeDb)` | 更新指定播放槽的当前分贝音量。 |
| 方法 | `void StartVoice(int slot, string trackId, float initialVolumeDb)` | 在指定播放槽启动目标音轨并设置初始分贝音量。 |
| 方法 | `void StopVoice(int slot)` | 停止并清空指定播放槽。 |

### `ModalPartial` {#type-gframework-godot-audio-modalpartial}

`public readonly struct ModalPartial`

描述模态共振合成中的单个谐波分音。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ModalPartial(float FrequencyHz, float Gain, float DecaySeconds, float PitchDropHz)` | 描述模态共振合成中的单个谐波分音。 |
| 属性 | `float DecaySeconds { get; init; }` | 指数衰减时间常数（秒）。 |
| 属性 | `float FrequencyHz { get; init; }` | 基频（Hz）。 |
| 属性 | `float Gain { get; init; }` | 分音线性权重。 |
| 属性 | `float PitchDropHz { get; init; }` | 可选的起音瞬间频降偏移（Hz）。 |

### `ProceduralAudio` {#type-gframework-godot-audio-proceduralaudio}

`public sealed class ProceduralAudio`

按给定采样率构造单声道 PCM16，原生音频流须在 Godot 中创建。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ProceduralAudio(int sampleRate)` | 初始化采样率（Hz）。 |
| 属性 | `int SampleRate { get; }` | 每秒采样数。 |
| 方法 | `AudioStreamWav CreateBurst(float duration, float startFreq, float endFreq, float gain, float noiseMix)` | 合成指数衰减的短音。 返回：在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| 方法 | `AudioStreamWav CreateSweep(float duration, float startFreq, float endFreq, float gain, float noiseMix, float squareMix)` | 合成线性扫频和噪声。 返回：在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| 方法 | `AudioStreamWav CreateToneSequence(float totalDuration, ValueTuple<float, float, float>[] notes, float squareMix)` | 按序合成音符，可混入方波。 返回：新建的小端单声道 PCM16 流，采样率由构造函数指定。调用方负责释放不再使用的流。 |
| 方法 | `AudioStreamWav EncodeWav(float[] samples)` | 编码为单声道音频。 返回：在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| 方法 | `AudioStreamWav EncodeWav(float[] samples, bool loop)` | 编码为单声道音频并按需配置前向循环播放边界。 返回：在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| 方法 | `AudioStreamWav PackWav(byte[] pcm)` | 封装小端单声道 PCM16 数据。 返回：在 Godot 主线程以当前采样率封装的流。播放结束且不再使用后由调用方释放。 |
| 方法 | `AudioStreamWav PackWav(byte[] pcm, bool stereo, bool loop)` | 封装小端单声道或立体声 PCM16 数据，并按需配置前向循环模式。 返回：在 Godot 主线程以当前采样率封装的流。播放结束且不再使用后由调用方释放。 |
| 方法 | `AudioStreamWav SynthesizeChord(double duration, double[] freqs, double gain)` | 合成逐音延迟的和弦。 返回：在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| 方法 | `AudioStreamWav SynthesizeRecipe(ProceduralSfxRecipe recipe)` | 按分层配方在纯托管合成器中生成 PCM16 音频流（含非零声像层时自动输出立体声）。 返回：在 Godot 主线程创建的 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| 方法 | `AudioStreamWav SynthesizeRecipe(ProceduralSfxRecipe recipe, bool loop)` | 按分层配方在纯托管合成器中生成 PCM16 音频流，支持按需启用循环播放（含非零声像层时自动输出立体声）。 返回：在 Godot 主线程创建的 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| 方法 | `AudioStreamWav SynthesizeRustle(double duration, double gain, double cutoff)` | 合成带通噪声。 返回：在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| 方法 | `AudioStreamWav SynthesizeTone(double duration, double fStart, double fEnd, double gain, double noiseMix)` | 合成带包络的正弦音。 返回：在 Godot 主线程创建的单声道 PCM16 流。调用方须在播放结束且不再使用后释放。 |
| 方法 | `byte[] EncodePcm(float[] samples)` | 限制峰值并编码为单声道音频。 返回：小端 PCM16 字节。 |
| 方法 | `float NextNoise(ref uint state)` | 生成确定性的有符号噪声。 返回：范围为 [-1,1) 的噪声采样。 |
| 方法 | `void WriteSample(byte[] bytes, int index, double value)` | 将单个采样编码为小端 PCM16。 |

### `ProceduralFilterType` {#type-gframework-godot-audio-proceduralfiltertype}

`public enum ProceduralFilterType`

二阶 Biquad 滤波器类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `BandPass` | 带通滤波。 |
| 字段 | `HighPass` | 高通滤波。 |
| 字段 | `LowPass` | 低通滤波。 |
| 字段 | `None` | 禁用滤波。 |

### `ProceduralPcmSynth` {#type-gframework-godot-audio-proceduralpcmsynth}

`public sealed class ProceduralPcmSynth`

纯托管、确定性的分层程序化 PCM 音频合成器：支持 PolyBLEP 振荡器、FM、带滤波噪声、 模态共振体与 Karplus-Strong 拨弦叠加，不依赖 Godot 原生运行时，可直接用于单元测试或离线烘焙。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ProceduralPcmSynth(int sampleRate)` | 以指定采样率初始化纯托管合成器。 |
| 属性 | `int SampleRate { get; }` | 获取合成器采样率（Hz）。 |
| 方法 | `bool RequiresStereo(ProceduralSfxRecipe recipe)` | 判断配方中是否存在配置了非零立体声声像（`ProceduralSfxLayer.Pan`）的声学层。 返回：需要立体声渲染时返回 `true`。 |
| 方法 | `byte[] RenderPcm16(ProceduralSfxRecipe recipe)` | 按给定配方确定性渲染并编码为小端单声道 PCM16 字节数组（保留配方 `ProceduralSfxRecipe.PeakCeiling` 内的完整动态范围）。 返回：小端 PCM16 字节序列。 |
| 方法 | `byte[] RenderStereoPcm16(ProceduralSfxRecipe recipe)` | 按给定配方确定性渲染并编码为交错小端立体声 PCM16 字节数组（每帧 4 字节：左声道 16 位 + 右声道 16 位）。 返回：交错小端立体声 PCM16 字节序列。 |
| 方法 | `float[] RenderSamples(ProceduralSfxRecipe recipe)` | 按给定配方确定性渲染归一化浮点单声道采样缓冲区。 返回：归一化单声道浮点采样数组。 |
| 方法 | `float[] RenderStereoSamples(ProceduralSfxRecipe recipe)` | 按给定配方确定性渲染交错排列的归一化浮点立体声采样缓冲区（`[L0, R0, L1, R1, ...]`）， 并按等功率声像律将每层的 `ProceduralSfxLayer.Pan` 分配至左右声道。 返回：长度为 `帧数 * 2` 的交错立体声浮点采样数组。 |

### `ProceduralSfxLayer` {#type-gframework-godot-audio-proceduralsfxlayer}

`public sealed class ProceduralSfxLayer`

描述程序化音效中的一个独立声学层（起音、主体、低频配重或尾音）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ProceduralSfxLayer()` | — |
| 属性 | `float AttackSeconds { get; init; }` | 获取或设置起音包络时长（秒），默认 `0.004f`。 |
| 属性 | `float DecaySeconds { get; init; }` | 获取或设置指数衰减时长（秒），默认 `0.09f`。 |
| 属性 | `float DelaySeconds { get; init; }` | 获取或设置层起始延迟（秒），默认 `0f`。 |
| 属性 | `float DurationSeconds { get; init; }` | 获取或设置层持续时长（秒）；非正数时自动填充至配方剩余时长。 |
| 属性 | `float EndFrequencyHz { get; init; }` | 获取或设置结束频率（Hz）；非正数时保持 `ProceduralSfxLayer.StartFrequencyHz`。 |
| 属性 | `float FilterFrequencyHz { get; init; }` | 获取或设置滤波器截止或中心频率（Hz），默认 `2000f`。 |
| 属性 | `float FilterQ { get; init; }` | 获取或设置滤波器品质因数 Q，默认 `0.707f`。 |
| 属性 | `float Gain { get; init; }` | 获取或设置层线性增益权重，默认 `0.5f`。 |
| 属性 | `float ModulationIndex { get; init; }` | 获取或设置 FM 调制深度指数，默认 `2.5f`。 |
| 属性 | `float ModulatorFrequencyHz { get; init; }` | 获取或设置 FM 调制器频率（Hz）；非正数时取载波频率的 1.5 倍。 |
| 属性 | `float Pan { get; init; }` | 获取或设置层立体声声像位置（`-1f` 全左，`0f` 居中，`+1f` 全右，默认 `0f`）。 |
| 属性 | `float PluckDamping { get; init; }` | 获取或设置拨弦阻尼系数（`0.85..0.999`），默认 `0.985f`。 |
| 属性 | `float ReleaseSeconds { get; init; }` | 获取或设置释音包络时长（秒），默认 `0.02f`。 |
| 属性 | `float StartFrequencyHz { get; init; }` | 获取或设置起始频率（Hz），默认 `440f`。 |
| 属性 | `float SustainLevel { get; init; }` | 获取或设置持续电平比例（`0..1`），默认 `0f`（纯冲击衰减）。 |
| 属性 | `IReadOnlyList<ModalPartial> ModalPartials { get; init; }` | 获取或设置模态敲击分音列表（当 `ProceduralSfxLayer.Waveform` 为 `ProceduralWaveform.Modal` 时使用）。 |
| 属性 | `ProceduralFilterType FilterType { get; init; }` | 获取或设置可选二阶 Biquad 滤波器类型。 |
| 属性 | `ProceduralWaveform Waveform { get; init; }` | 获取或设置该层的波形或发声模式。 |

### `ProceduralSfxRecipe` {#type-gframework-godot-audio-proceduralsfxrecipe}

`public sealed class ProceduralSfxRecipe`

描述一条完整的可复现分层程序化音效配方，供 `ProceduralPcmSynth` 在纯托管环境中确定性渲染。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ProceduralSfxRecipe()` | — |
| 属性 | `float DurationSeconds { get; init; }` | 获取或设置总时长（秒），必须为有限正数。 |
| 属性 | `float GlobalHighPassHz { get; init; }` | 获取或设置全局高通滤波截止频率（Hz，默认 `35f` 用于去除次声直流偏移）。 |
| 属性 | `float PeakCeiling { get; init; }` | 获取或设置目标输出峰值上限（线性 `(0, 0.98]`），默认 `0.85f`。 |
| 属性 | `float TargetRms { get; init; }` | 获取或设置可选的目标归一化 RMS（线性；非正数时不按 RMS 拉伸仅限幅）。 |
| 属性 | `IReadOnlyList<ProceduralSfxLayer> Layers { get; init; }` | 获取或设置组成该音效的声学层集合。 |
| 属性 | `uint Seed { get; init; }` | 获取或设置确定性伪随机种子，默认 `0x517CC1B7u`。 |

### `ProceduralWaveform` {#type-gframework-godot-audio-proceduralwaveform}

`public enum ProceduralWaveform`

程序化分层合成器支持的振荡或物理发声类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Fm` | 双算子频率调制（FM）合成。 |
| 字段 | `Modal` | 模态敲击共振体（多谐波指数衰减，适合金属、石材与木质打击）。 |
| 字段 | `Noise` | 确定性白噪声。 |
| 字段 | `Pluck` | Karplus-Strong 拨弦波导合成。 |
| 字段 | `Saw` | 带 PolyBLEP 抗混叠的锯齿波。 |
| 字段 | `Sine` | 正弦波。 |
| 字段 | `Square` | 带 PolyBLEP 抗混叠的方波。 |
| 字段 | `Triangle` | 三角波。 |

## `GFramework.Godot.Camera` {#ns-gframework-godot-camera}

### `GodotTopDownCamera2D` {#type-gframework-godot-camera-godottopdowncamera2d}

`public class GodotTopDownCamera2D`

通用 2D 俯视策略相机控制器：支持滚轮缩放、中键/右键拖拽（区分短按与拖拽阈值）、方向键平移、 窗口焦点感知的边缘滚动、自适应世界边界夹取、屏幕震动偏移与电影式平滑运镜。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTopDownCamera2D()` | — |
| 属性 | `bool EdgePanEnabled { get; set; }` | 获取或设置是否启用屏幕边缘滚动。 |
| 属性 | `bool EdgePanSuppressed { get; set; }` | 获取或设置是否临时抑制边缘滚动（例如鼠标悬停在 HUD 面板上时）。 |
| 属性 | `bool HasSmoothPanTween { get; }` | 获取当前是否存在正在运行的平滑运镜补间（只读探测属性）。 |
| 属性 | `bool IsDragging { get; }` | 获取当前是否正处于中键或右键拖拽平移状态（只读探测属性）。 |
| 属性 | `bool IsInputBlocked { get; }` | 获取当前相机输入是否处于阻塞状态（只读探测属性）。 |
| 属性 | `bool IsMouseInWindow { get; }` | 获取指针当前是否位于窗口内（只读探测属性）。 |
| 属性 | `float CurrentMinZoom { get; }` | 获取当前世界边界对应的自适应最小缩放倍率。 |
| 属性 | `float EdgePanCooldownRemaining { get; }` | 获取跳转聚焦后剩余的边缘滚动冷却时间（秒，只读探测属性）。 |
| 属性 | `float EdgePanHoldTime { get; }` | 获取当前边缘滚动连续驻留坡道计时（秒，只读探测属性）。 |
| 属性 | `float PanSpeedScale { get; }` | 获取当前生效的平移速度倍率（只读探测属性，便于测试与诊断）。 |
| 属性 | `float ZoomSpeedScale { get; }` | 获取当前生效的缩放速度倍率（只读探测属性，便于测试与诊断）。 |
| 属性 | `GodotTopDownCameraOptions Options { get; set; }` | 获取或设置相机行为参数选项。 |
| 属性 | `Rect2 WorldBounds { get; }` | 获取当前世界边界矩形。 |
| 方法 | `float ComputeMinZoomForExtent(float maxWorldExtentPx, GodotTopDownCameraOptions? options)` | 按世界像素跨度计算自适应最小缩放下限（纯托管静态方法，便于单元测试）。 返回：位于 `[AbsoluteMinZoom, DefaultMinZoom]` 之间的缩放下限。 |
| 方法 | `float ComputePostJumpCooldownRemaining(float currentCooldownSeconds, float deltaSeconds)` | 计算推进 `deltaSeconds` 后的剩余跳转后边缘滚动冷却时间（纯托管静态方法，便于单元测试）。 返回：推进后的剩余冷却秒数（不小于 `0f`）。 |
| 方法 | `Rect2 GetVisibleWorldRect()` | 获取当前相机在世界坐标系中的可见矩形。 返回：世界坐标系可见矩形。 |
| 方法 | `Vector2 ClampPosition(Vector2 position, Rect2 worldBounds, float paddingPx)` | 将世界坐标夹取到含留白的世界边界内（纯托管静态方法，便于单元测试）。 返回：夹取后的世界坐标。 |
| 方法 | `Vector2 ComputeCursorAnchoredZoomPosition(Vector2 cameraPosition, Vector2 viewportSize, Vector2 cursorScreenPosition, float oldZoom, float newZoom)` | 计算以屏幕光标为锚点从 `oldZoom` 缩放到 `newZoom` 后的新相机中心世界坐标， 使光标指向的世界点在缩放前后保持同一屏幕位置（纯托管静态方法，便于单元测试）。 返回：保持光标世界锚点不变的新相机世界坐标。 |
| 方法 | `Vector2 ComputeEdgePanVector(Vector2 mousePosition, Vector2 viewportSize, float marginPx)` | 根据鼠标位置与视口尺寸计算归一化边缘滚动方向向量（纯托管静态方法，便于单元测试）。 返回：各分量在 `[-1, 1]` 范围内的边缘推力向量。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void _UnhandledInput(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void ApplyShake(Vector2 offset, float rotationRadians)` | 应用外部屏幕震动像素偏移与可选旋转弧度（可直接消费 `CameraShakeSample`）。 |
| 方法 | `void ApplyShakeOffset(Vector2 offset)` | 应用外部屏幕震动偏移量（仅更新 `Camera2D.Offset`，不修改旋转角）。 |
| 方法 | `void CancelSmoothPan()` | 立即取消正在进行的平滑运镜或缩放补间。 |
| 方法 | `void CenterAtWorld(Vector2 worldPos)` | 将相机瞬间移动至目标世界坐标并夹取到边界内。 |
| 方法 | `void CenterAtWorld(Vector2 worldPos, float edgePanCooldownSeconds)` | 将相机瞬间移动至目标世界坐标并夹取到边界内，同时可选触发一段跳转后边缘滚动冷却时间， 防止点击小地图或快捷键跳转时因指针停留在屏幕边缘而立即漂移。 |
| 方法 | `void FrameMap(Rect2 worldBounds, Vector2 focusWorld, float? initialZoom)` | 按新世界边界初始化相机位置与默认缩放。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SetCameraImmediate(Vector2 worldPos, float zoom)` | 立即设置相机世界坐标与缩放倍率。 |
| 方法 | `void SetInputBlocked(bool blocked)` | 设置是否阻塞所有相机输入（阻塞时立即清除拖拽状态）。 |
| 方法 | `void SetSpeedScales(float panSpeedScale, float zoomSpeedScale)` | 设置平移与缩放速度倍率（夹取至 `[0.5, 2.0]`）。 |
| 方法 | `void SmoothMoveAndZoom(Vector2 worldPos, float targetZoom, float durationSeconds)` | 平滑同步平移并缩放至目标世界坐标与缩放倍率。 |
| 方法 | `void SmoothPanToWorld(Vector2 worldPos, float durationSeconds)` | 平滑缓动平移至目标世界坐标（玩家手动平移或拖拽会自动中止）。 |
| 方法 | `void TriggerEdgePanCooldown(float cooldownSeconds)` | 手动触发一段边缘滚动抑制冷却并重置边缘坡道计时。 |
| 方法 | `void UpdateWorldBounds(Rect2 worldBounds)` | 动态更新世界边界与自适应最小缩放，不重置当前视角位置与缩放比例。 |

### `GodotTopDownCamera2D.GodotInternal` {#type-gframework-godot-camera-godottopdowncamera2d-godotinternal}

`protected static class GodotTopDownCamera2D.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotTopDownCamera2D.MethodName` {#type-gframework-godot-camera-godottopdowncamera2d-methodname}

`public class GodotTopDownCamera2D.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName _UnhandledInput` | — |
| 字段 | `static readonly StringName AdjustZoom` | — |
| 字段 | `static readonly StringName ApplyShake` | — |
| 字段 | `static readonly StringName ApplyShakeOffset` | — |
| 字段 | `static readonly StringName BindWindow` | — |
| 字段 | `static readonly StringName CancelSmoothPan` | — |
| 字段 | `static readonly StringName CenterAtWorld` | — |
| 字段 | `static readonly StringName ClampPosition` | — |
| 字段 | `static readonly StringName ClampToBounds` | — |
| 字段 | `static readonly StringName ComputeCursorAnchoredZoomPosition` | — |
| 字段 | `static readonly StringName ComputeEdgePanVector` | — |
| 字段 | `static readonly StringName ComputePostJumpCooldownRemaining` | — |
| 字段 | `static readonly StringName GetCachedActionName` | — |
| 字段 | `static readonly StringName GetVisibleWorldRect` | — |
| 字段 | `static readonly StringName HandleMouseButton` | — |
| 字段 | `static readonly StringName HandleMouseMotion` | — |
| 字段 | `static readonly StringName IsPanInputPressed` | — |
| 字段 | `static readonly StringName OnWindowMouseEntered` | — |
| 字段 | `static readonly StringName OnWindowMouseExited` | — |
| 字段 | `static readonly StringName ReadArrowPanDirection` | — |
| 字段 | `static readonly StringName SetCameraImmediate` | — |
| 字段 | `static readonly StringName SetInputBlocked` | — |
| 字段 | `static readonly StringName SetSpeedScales` | — |
| 字段 | `static readonly StringName ShouldIgnoreWheelInput` | — |
| 字段 | `static readonly StringName SmoothMoveAndZoom` | — |
| 字段 | `static readonly StringName SmoothPanToWorld` | — |
| 字段 | `static readonly StringName TriggerEdgePanCooldown` | — |
| 字段 | `static readonly StringName UnbindWindow` | — |
| 字段 | `static readonly StringName UpdateEdgePan` | — |
| 字段 | `static readonly StringName UpdateWorldBounds` | — |

### `GodotTopDownCamera2D.PropertyName` {#type-gframework-godot-camera-godottopdowncamera2d-propertyname}

`public class GodotTopDownCamera2D.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _boundWindow` | — |
| 字段 | `static readonly StringName _edgePanCooldownRemaining` | — |
| 字段 | `static readonly StringName _edgePanEnabled` | — |
| 字段 | `static readonly StringName _edgePanHoldTime` | — |
| 字段 | `static readonly StringName _edgePanSuppressed` | — |
| 字段 | `static readonly StringName _hasMouseMovedInViewport` | — |
| 字段 | `static readonly StringName _inputBlocked` | — |
| 字段 | `static readonly StringName _lastMouseScreen` | — |
| 字段 | `static readonly StringName _middleDragging` | — |
| 字段 | `static readonly StringName _minZoom` | — |
| 字段 | `static readonly StringName _mouseInWindow` | — |
| 字段 | `static readonly StringName _panSpeedScale` | — |
| 字段 | `static readonly StringName _panTween` | — |
| 字段 | `static readonly StringName _rightDownScreen` | — |
| 字段 | `static readonly StringName _rightDragging` | — |
| 字段 | `static readonly StringName _rightPending` | — |
| 字段 | `static readonly StringName _worldBounds` | — |
| 字段 | `static readonly StringName _zoomSpeedScale` | — |
| 字段 | `static readonly StringName CurrentMinZoom` | — |
| 字段 | `static readonly StringName EdgePanCooldownRemaining` | — |
| 字段 | `static readonly StringName EdgePanEnabled` | — |
| 字段 | `static readonly StringName EdgePanHoldTime` | — |
| 字段 | `static readonly StringName EdgePanSuppressed` | — |
| 字段 | `static readonly StringName HasSmoothPanTween` | — |
| 字段 | `static readonly StringName IsDragging` | — |
| 字段 | `static readonly StringName IsInputBlocked` | — |
| 字段 | `static readonly StringName IsMouseInWindow` | — |
| 字段 | `static readonly StringName PanSpeedScale` | — |
| 字段 | `static readonly StringName WorldBounds` | — |
| 字段 | `static readonly StringName ZoomSpeedScale` | — |

### `GodotTopDownCamera2D.SignalName` {#type-gframework-godot-camera-godottopdowncamera2d-signalname}

`public class GodotTopDownCamera2D.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotTopDownCameraOptions` {#type-gframework-godot-camera-godottopdowncameraoptions}

`public sealed class GodotTopDownCameraOptions`

配置 `GodotTopDownCamera2D` 的缩放上下限、平移速率、边缘滚动与边界留白参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTopDownCameraOptions()` | — |
| 属性 | `bool IgnoreWheelOverGui { get; set; }` | 获取或设置当鼠标悬停在任意可交互 GUI 控件上时是否忽略滚轮缩放（默认 `true`）。 |
| 属性 | `bool ZoomTowardCursor { get; set; }` | 获取或设置滚轮缩放时是否以鼠标光标所在世界坐标为锚点进行缩放（默认 `false` 以保持既有中心缩放行为）。 |
| 属性 | `float AbsoluteMinZoom { get; set; }` | 获取或设置超大世界尺寸时的绝对最小缩放下限（默认 `0.25f`）。 |
| 属性 | `float BoundsPaddingPx { get; set; }` | 获取或设置世界边界外允许相机中心继续越界留白的像素宽度（默认 `140f`）。 |
| 属性 | `float DefaultFrameZoom { get; set; }` | 获取或设置调用 `GodotTopDownCamera2D.FrameMap(Rect2, Vector2, float?)` 时的默认初始缩放倍率（默认 `1.55f`）。 |
| 属性 | `float DefaultMinZoom { get; set; }` | 获取或设置基准地图尺寸下的默认最小缩放倍率（默认 `0.50f`）。 |
| 属性 | `float EdgePanMarginPx { get; set; }` | 获取或设置触发边缘滚动的视口边距厚度（像素，默认 `22f`）。 |
| 属性 | `float EdgePanRampSeconds { get; set; }` | 获取或设置边缘滚动从起步加速到全速的坡道时长（秒，默认 `0.10f`）。 |
| 属性 | `float EdgePanSpeed { get; set; }` | 获取或设置屏幕边缘滚动基准速度（像素/秒，默认 `680f`）。 |
| 属性 | `float KeyboardPanSpeed { get; set; }` | 获取或设置方向键平移基准速度（像素/秒，默认 `620f`）。 |
| 属性 | `float MaxZoom { get; set; }` | 获取或设置最大放大倍率（默认 `2.0f`）。 |
| 属性 | `float RightDragThresholdPx { get; set; }` | 获取或设置右键按下后判定为拖拽（而非短按取消）的屏幕像素位移阈值（默认 `6f`）。 |
| 属性 | `float ZoomScaleReferenceExtentPx { get; set; }` | 获取或设置自适应最小缩放的参考世界跨度（像素，默认 `2048f`）。 |
| 属性 | `float ZoomStep { get; set; }` | 获取或设置单次滚轮步进缩放系数（默认 `0.12f`）。 |
| 属性 | `string? PanDownAction { get; set; }` | 获取或设置可选的可重绑向下平移输入动作名；为空时回退至方向键下。 |
| 属性 | `string? PanLeftAction { get; set; }` | 获取或设置可选的可重绑向左平移输入动作名；为空时回退至方向键左。 |
| 属性 | `string? PanRightAction { get; set; }` | 获取或设置可选的可重绑向右平移输入动作名；为空时回退至方向键右。 |
| 属性 | `string? PanUpAction { get; set; }` | 获取或设置可选的可重绑向上平移输入动作名；为空时回退至方向键上。 |

## `GFramework.Godot.Content` {#ns-gframework-godot-content}

### `GodotContentFileResolver` {#type-gframework-godot-content-godotcontentfileresolver}

`public sealed class GodotContentFileResolver`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotContentFileResolver(string rootDirectory)` | — |
| 方法 | `string Resolve(string relativePath)` | — |

### `GodotContentPackDescriptor` {#type-gframework-godot-content-godotcontentpackdescriptor}

`public sealed class GodotContentPackDescriptor`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotContentPackDescriptor(string packId, string packageDirectory, string relativePackPath)` | — |
| 属性 | `string FilePath { get; }` | — |
| 属性 | `string PackId { get; }` | — |
| 属性 | `string ResourceRoot { get; }` | — |

### `GodotContentPackMounter` {#type-gframework-godot-content-godotcontentpackmounter}

`public sealed class GodotContentPackMounter`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotContentPackMounter(Func<GodotContentPackDescriptor, string, bool>? trustPolicy)` | — |
| 属性 | `bool RequiresRestart { get; }` | — |
| 方法 | `string GetResourcePath(string packId, string relativePath)` | — |
| 方法 | `void MountAll(IReadOnlyList<GodotContentPackDescriptor> packs)` | — |

### `GodotLooseContentAssets` {#type-gframework-godot-content-godotloosecontentassets}

`public sealed class GodotLooseContentAssets`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLooseContentAssets(string rootDirectory)` | — |
| 方法 | `AudioStream LoadAudio(string relativePath)` | — |
| 方法 | `ImageTexture LoadTexture(string relativePath)` | — |

## `GFramework.Godot.Coroutine` {#ns-gframework-godot-coroutine}

### `CoroutineNodeExtensions` {#type-gframework-godot-coroutine-coroutinenodeextensions}

`public static class CoroutineNodeExtensions`

提供协程相关的扩展方法，用于在Godot环境中管理协程的生命周期。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CoroutineHandle RunCoroutine(IEnumerator<IYieldInstruction> coroutine, Segment segment, string? tag)` | 启动协程的扩展方法。 返回：返回协程的句柄，可用于后续操作（如停止协程）。 |
| 方法 | `CoroutineHandle RunCoroutine(Node owner, Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string? tag, CancellationToken cancellationToken)` | — |
| 方法 | `CoroutineHandle RunCoroutine(Node owner, IEnumerator<IYieldInstruction> coroutine, Segment segment, string? tag, CancellationToken cancellationToken)` | 以指定节点作为生命周期所有者运行协程。 返回：返回协程句柄。 |
| 方法 | `CoroutineScope CreateCoroutineScope(Node owner, CoroutineFailurePolicy policy)` | — |
| 方法 | `IEnumerator<IYieldInstruction> CancelWith(IEnumerator<IYieldInstruction> coroutine, Node node)` | 让协程在指定节点被销毁时自动取消。 返回：包装后的协程枚举器。 |
| 方法 | `IEnumerator<IYieldInstruction> CancelWith(IEnumerator<IYieldInstruction> coroutine, Node node1, Node node2)` | 让协程在任一节点被销毁时自动取消。 返回：包装后的协程枚举器。 |
| 方法 | `IEnumerator<IYieldInstruction> CancelWith(IEnumerator<IYieldInstruction> coroutine, params Node[] nodes)` | 让协程在任一绑定节点退出场景树时取消，包括当前等待尚未结束的情况。 返回：包装后的协程枚举器。 |

### `GodotCoroutineAsyncExtensions` {#type-gframework-godot-coroutine-godotcoroutineasyncextensions}

`public static class GodotCoroutineAsyncExtensions`

为 Godot `Node` 提供基于离树令牌与池化 `ValueTask<T>` 的零/低分配信号及生命周期异步扩展。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CancellationToken GetTreeExitCancellationToken(Node node)` | 获取与当前节点场景树生命周期绑定的取消令牌；节点离开场景树时自动取消并在 `Node.TreeExited` 时释放。 返回：若节点仍在树内且未排队删除则返回其缓存令牌，否则返回已取消令牌。 |
| 方法 | `ValueTask<Variant[]> WaitForSignalAsync(Node node, StringName signal, CancellationToken cancellationToken)` | 使用 `ConnectFlags.OneShot` 与池化 `IValueTaskSource<T>` 异步等待节点上的指定信号，在取消令牌触发或节点退出场景树时自动断开连接。 返回：信号触发时的参数数组；节点无效或等待被取消时抛出 `OperationCanceledException`。 |

### `GodotTimeSource` {#type-gframework-godot-coroutine-godottimesource}

`public sealed class GodotTimeSource`

Godot 时间源实现，用于为协程调度器提供缩放时间或真实时间数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTimeSource(Func<double> timeProvider, bool useAbsoluteTime)` | Godot 时间源实现，用于为协程调度器提供缩放时间或真实时间数据。 |
| 属性 | `double CurrentTime { get; }` | 获取当前累计时间。 |
| 属性 | `double DeltaTime { get; }` | 获取上一帧的时间增量。 |
| 方法 | `GodotTimeSource CreateRealtime()` | 创建基于 Godot 单调时钟的真实时间源。 返回：返回一个不受场景暂停与时间缩放影响的时间源实例。 |
| 方法 | `void Reset()` | 重置时间源到初始状态。 |
| 方法 | `void Update()` | 更新时间源，计算新的时间增量与累计时间。 |

### `Segment` {#type-gframework-godot-coroutine-segment}

`public enum Segment`

定义协程执行的不同时间段枚举

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `DeferredProcess` | Godot 的延迟调用阶段；表示 idle dispatch，不保证渲染已经结束。 |
| 字段 | `PhysicsProcess` | 物理处理阶段，在物理更新循环中执行，通常用于需要与物理引擎同步的操作 |
| 字段 | `Process` | 普通处理阶段，在每一帧的常规处理过程中执行（默认用于游戏级协程） |
| 字段 | `ProcessIgnorePause` | 在暂停状态下仍然执行的处理阶段，适合暂停菜单等需要继续更新的UI级协程 |

### `Timing` {#type-gframework-godot-coroutine-timing}

`public class Timing`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `Timing()` | — |
| 属性 | `int DeferredCoroutines { get; }` | — |
| 属性 | `int PhysicsCoroutines { get; }` | — |
| 属性 | `int ProcessCoroutines { get; }` | — |
| 属性 | `int ProcessIgnorePauseCoroutines { get; }` | — |
| 属性 | `Timing Instance { get; }` | — |
| 方法 | `bool IsNodeAlive(Node? node)` | — |
| 方法 | `bool KillCoroutine(CoroutineHandle handle)` | — |
| 方法 | `bool PauseCoroutine(CoroutineHandle handle)` | — |
| 方法 | `bool ResumeCoroutine(CoroutineHandle handle)` | — |
| 方法 | `bool TryGetCoroutineResult(CoroutineHandle handle, out CoroutineResult result)` | — |
| 方法 | `bool TryGetCoroutineSnapshot(CoroutineHandle handle, out CoroutineSnapshot snapshot)` | — |
| 方法 | `CancellationToken GetTreeExitCancellationToken(Node owner)` | 获取与节点场景树退出绑定的缓存取消令牌；节点不在树内或已排队删除时返回已取消令牌。 返回：节点离树时自动取消的令牌。 |
| 方法 | `CancellationToken GetTreeExitCancellationTokenOnInstance(Node owner)` | 在当前宿主实例上获取或创建节点绑定的离树取消令牌。 返回：节点离树时自动取消的令牌。 |
| 方法 | `CoroutineHandle CallDelayed(double delay, Action? action, Node cancelWith, Segment segment)` | — |
| 方法 | `CoroutineHandle CallDelayed(double delay, Action? action, Segment segment)` | — |
| 方法 | `CoroutineHandle RunCoroutine(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string? tag, CancellationToken cancellationToken)` | — |
| 方法 | `CoroutineHandle RunCoroutine(IEnumerator<IYieldInstruction> coroutine, Segment segment, string? tag, CancellationToken cancellationToken)` | — |
| 方法 | `CoroutineHandle RunCoroutineOnInstance(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string? tag, CancellationToken cancellationToken)` | — |
| 方法 | `CoroutineHandle RunCoroutineOnInstance(IEnumerator<IYieldInstruction>? coroutine, Segment segment, string? tag, CancellationToken cancellationToken)` | — |
| 方法 | `CoroutineHandle RunGameCoroutine(IEnumerator<IYieldInstruction> coroutine, string? tag)` | — |
| 方法 | `CoroutineHandle RunOwnedCoroutine(Node owner, Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string? tag, CancellationToken cancellationToken)` | — |
| 方法 | `CoroutineHandle RunOwnedCoroutine(Node owner, IEnumerator<IYieldInstruction> coroutine, Segment segment, string? tag, CancellationToken cancellationToken)` | — |
| 方法 | `CoroutineHandle RunOwnedCoroutineOnInstance(Node? owner, Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string? tag, CancellationToken cancellationToken)` | — |
| 方法 | `CoroutineHandle RunOwnedCoroutineOnInstance(Node? owner, IEnumerator<IYieldInstruction>? coroutine, Segment segment, string? tag, CancellationToken cancellationToken)` | — |
| 方法 | `CoroutineHandle RunUiCoroutine(IEnumerator<IYieldInstruction> coroutine, string? tag)` | — |
| 方法 | `CoroutineScope CreateScope(Node owner, CoroutineFailurePolicy policy)` | — |
| 方法 | `CoroutineScope CreateScopeOnInstance(Node owner, CoroutineFailurePolicy policy)` | — |
| 方法 | `double GetGroupTimeScale(string group)` | 获取默认宿主上指定协程分组当前的时间缩放倍率。 返回：分组时间缩放倍率；未配置时返回 `1.0`。 |
| 方法 | `double GetGroupTimeScaleOnInstance(string group)` | 在当前宿主实例上获取指定协程分组当前的时间缩放倍率。 返回：分组时间缩放倍率；未配置时返回 `1.0`。 |
| 方法 | `int GetOwnedCoroutineCount(Node owner)` | — |
| 方法 | `int KillAllCoroutines()` | — |
| 方法 | `int KillCoroutines(Node owner)` | — |
| 方法 | `int KillCoroutines(string tag)` | — |
| 方法 | `Task<CoroutineResult> WaitForResultAsync(CoroutineHandle handle)` | — |
| 方法 | `Timing? GetInstance(long schedulerId)` | — |
| 方法 | `ValueTask DelayAsync(double seconds, Segment segment, bool realtime, CancellationToken ct)` | 异步等待默认宿主指定阶段的缩放或真实时间延迟。 返回：在目标单调时钟到达后完成的 `ValueTask`。 |
| 方法 | `ValueTask DelayOnInstanceAsync(double seconds, Segment segment, bool realtime, CancellationToken ct)` | 在当前宿主实例上异步等待指定阶段的缩放或真实时间延迟。 返回：在目标单调时钟到达后完成的 `ValueTask`。 |
| 方法 | `ValueTask WaitFramesAsync(int frames, Segment segment, CancellationToken ct)` | 异步等待默认宿主指定阶段经过给定帧数。 返回：在指定帧数推进完成后完成的 `ValueTask`。 |
| 方法 | `ValueTask WaitFramesOnInstanceAsync(int frames, Segment segment, CancellationToken ct)` | 在当前宿主实例上异步等待指定阶段经过给定帧数。 返回：在指定帧数推进完成后完成的 `ValueTask`。 |
| 方法 | `ValueTask WaitNextFrameAsync(Segment segment, CancellationToken ct)` | 异步等待默认宿主指定阶段的下一帧，稳态复用池化等待源而不分配协程枚举器。 返回：在目标阶段下一帧完成的 `ValueTask`。 |
| 方法 | `ValueTask WaitNextFrameOnInstanceAsync(Segment segment, CancellationToken ct)` | 在当前宿主实例上异步等待指定阶段的下一帧。 返回：在目标阶段下一帧完成的 `ValueTask`。 |
| 方法 | `void _EnterTree()` | — |
| 方法 | `void _ExitTree()` | — |
| 方法 | `void _PhysicsProcess(double delta)` | — |
| 方法 | `void _Process(double delta)` | — |
| 方法 | `void _Ready()` | — |
| 方法 | `void Prewarm()` | — |
| 方法 | `void ResetGroupTimeScale(string group)` | 将默认宿主上指定协程分组的时间缩放倍率重置为 `1.0`。 |
| 方法 | `void ResetGroupTimeScaleOnInstance(string group)` | 在当前宿主实例上将指定协程分组的时间缩放倍率重置为 `1.0`。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SetGroupTimeScale(string group, double timeScale)` | 在默认宿主上设置指定协程分组的时间缩放倍率。 |
| 方法 | `void SetGroupTimeScaleOnInstance(string group, double timeScale)` | 在当前宿主实例上设置指定协程分组的时间缩放倍率。 |

### `Timing.GodotInternal` {#type-gframework-godot-coroutine-timing-godotinternal}

`protected static class Timing.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `Timing.MethodName` {#type-gframework-godot-coroutine-timing-methodname}

`public class Timing.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _PhysicsProcess` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName AdvancePhysicsFrameForTests` | — |
| 字段 | `static readonly StringName AdvanceProcessFrameForTests` | — |
| 字段 | `static readonly StringName CancelOwnedScopes` | — |
| 字段 | `static readonly StringName DefaultDeltaProvider` | — |
| 字段 | `static readonly StringName DisposeForTests` | — |
| 字段 | `static readonly StringName DisposeOwnedScopes` | — |
| 字段 | `static readonly StringName DisposeScheduler` | — |
| 字段 | `static readonly StringName EnumerateActiveInstances` | — |
| 字段 | `static readonly StringName GetGroupTimeScale` | — |
| 字段 | `static readonly StringName GetGroupTimeScaleOnInstance` | — |
| 字段 | `static readonly StringName GetInstance` | — |
| 字段 | `static readonly StringName GetOwnedCoroutineCount` | — |
| 字段 | `static readonly StringName GetStage` | — |
| 字段 | `static readonly StringName HandleOwnerExited` | — |
| 字段 | `static readonly StringName HandleOwnerExiting` | — |
| 字段 | `static readonly StringName InitializeScheduler` | — |
| 字段 | `static readonly StringName IsNodeAlive` | — |
| 字段 | `static readonly StringName KillAllCoroutines` | — |
| 字段 | `static readonly StringName KillCoroutines` | — |
| 字段 | `static readonly StringName MountDefaultHost` | — |
| 字段 | `static readonly StringName Prewarm` | — |
| 字段 | `static readonly StringName ProcessDeferred` | — |
| 字段 | `static readonly StringName ResetGroupTimeScale` | — |
| 字段 | `static readonly StringName ResetGroupTimeScaleOnInstance` | — |
| 字段 | `static readonly StringName SetGroupTimeScale` | — |
| 字段 | `static readonly StringName SetGroupTimeScaleOnInstance` | — |

### `Timing.PropertyName` {#type-gframework-godot-coroutine-timing-propertyname}

`public class Timing.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _deferredPending` | — |
| 字段 | `static readonly StringName _isStopping` | — |
| 字段 | `static readonly StringName _processDelta` | — |
| 字段 | `static readonly StringName DeferredCoroutines` | — |
| 字段 | `static readonly StringName PhysicsCoroutines` | — |
| 字段 | `static readonly StringName ProcessCoroutines` | — |
| 字段 | `static readonly StringName ProcessIgnorePauseCoroutines` | — |

### `Timing.SignalName` {#type-gframework-godot-coroutine-timing-signalname}

`public class Timing.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

## `GFramework.Godot.Data` {#ns-gframework-godot-data}

### `GodotAssetCache` {#type-gframework-godot-data-godotassetcache}

`public sealed class GodotAssetCache`

支持负缓存（缺失资源记忆）与派生变体缓存的 Godot 懒加载资产缓存器； 可在渲染热路径安全重复查询可选资产，并在宿主退出时通过 `GodotAssetCache.Clear()` 或 `GodotAssetCache.Dispose()` 统一释放引用。

> 线程安全与并发约定：内部缓存字典的读写受互斥锁保护，但底层 `IGodotResourceLoaderBackend` 加载与 `GodotAssetCache.TryGetOrAddVariant<T1, T2>(TMethod, Func<TMethod, TMethod2>, ref TMethod2)` 的工厂委托在锁外执行，以便派生工厂安全重入 `GodotAssetCache.TryGet<T>(string, ref TMethod)` 而不发生死锁。因此，同一键发生并发缓存未命中时，加载器或工厂可能被重复调用，且最先回写锁内的实例将胜出（工厂应保持幂等且无外部副作用）。
> 生命周期与清理边界：每次调用 `GodotAssetCache.Clear()` 或 `GodotAssetCache.Dispose()` 都会撤销未完成的加载票据， 使清理之前发起的在途加载/工厂结果不会在 `GodotAssetCache.Clear()` 返回后重新回填缓存；使用默认 Godot `ResourceLoader` 后端时仍应在 Godot 主线程执行查询，并在宿主停止消费方后再执行最终清理。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAssetCache(IGodotResourceLoaderBackend? backend, bool cacheMissing)` | 支持负缓存（缺失资源记忆）与派生变体缓存的 Godot 懒加载资产缓存器； 可在渲染热路径安全重复查询可选资产，并在宿主退出时通过 `GodotAssetCache.Clear()` 或 `GodotAssetCache.Dispose()` 统一释放引用。 |
| 属性 | `int CachedResourceCount { get; }` | 获取当前资源缓存表中的条目数量（含负缓存条目）。 |
| 属性 | `int CachedVariantCount { get; }` | 获取当前派生变体缓存表中的条目数量（含负缓存条目）。 |
| 方法 | `bool Invalidate(string resourcePath)` | 失效指定资源路径对应的全部已缓存资源条目（不限于单一资源类型）。 返回：移除了至少一条缓存记录时返回 `true`。 |
| 方法 | `bool InvalidateMetadata<TKey, TValue>(TKey key)` | 使指定的值类型元数据及未完成的创建操作失效。 返回：是否移除了既有条目。 |
| 方法 | `bool InvalidateVariant<TKey, TValue>(TKey key)` | 失效指定变体键与值类型对应的缓存条目。 返回：成功移除条目时返回 `true`。 |
| 方法 | `bool TryGet<TResource>(string resourcePath, out TResource? resource)` | 尝试懒加载并缓存指定路径与类型的资源。 返回：成功获取到资源时返回 `true`。 |
| 方法 | `bool TryGetAudioStream(string resourcePath, out AudioStream? stream)` | 尝试懒加载并缓存音频流资源。 返回：加载成功时返回 `true`。 |
| 方法 | `bool TryGetFont(string resourcePath, out Font? font)` | 尝试懒加载并缓存字体资源。 返回：加载成功时返回 `true`。 |
| 方法 | `bool TryGetOrAddVariant<TKey, TValue>(TKey key, Func<TKey, TValue?> factory, out TValue? value)` | 尝试获取或按需创建派生资产变体（例如染色贴图、解析后的图集元数据或解压后的只读图像）。 工厂委托在缓存锁外执行，可安全回调同一缓存实例上的 `GodotAssetCache.TryGet<T>(string, ref TMethod)`。 返回：存在有效变体时返回 `true`。 |
| 方法 | `bool TryGetShader(string resourcePath, out Shader? shader)` | 尝试懒加载并缓存着色器资源。 返回：加载成功时返回 `true`。 |
| 方法 | `bool TryGetTexture(string resourcePath, out Texture2D? texture)` | 尝试懒加载并缓存 2D 贴图资源。 返回：加载成功时返回 `true`。 |
| 方法 | `ShaderMaterial? TryCreateShaderMaterial(string resourcePath)` | 根据缓存的着色器资源创建一个新的 `ShaderMaterial` 实例。 返回：着色器存在时返回新的材质实例；否则返回 `null`。 |
| 方法 | `TValue GetOrAddMetadata<TKey, TValue>(TKey key, Func<TKey, TValue> factory)` | 获取值类型元数据，按键和值类型隔离，默认值也是有效命中。 返回：缓存值或新创建的值。 |
| 方法 | `void Clear()` | 清空全部资源与派生变体引用（不直接 Dispose 共享的 Godot ResourceLoader 实例，由引擎引用计数安全回收）。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

### `GodotResourceLoaderBackend` {#type-gframework-godot-data-godotresourceloaderbackend}

`public sealed class GodotResourceLoaderBackend`

基于 Godot 原生 `ResourceLoader` 的默认资源加载后端实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `GodotResourceLoaderBackend Instance { get; }` | 获取无状态的默认单例实例。 |
| 方法 | `bool Exists(string resourcePath)` | 继承自基类或接口文档。 |
| 方法 | `object? Load(string resourcePath, Type resourceType)` | 继承自基类或接口文档。 |

### `GodotResourceRepository<TKey, TResource>` {#type-gframework-godot-data-godotresourcerepository-2}

`public class GodotResourceRepository<TKey, TResource>`

Godot资源仓储实现类，用于管理Godot资源的存储和加载。 实现了IResourceRepository接口，提供基于键的资源存取功能。

> 创建资源仓储实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotResourceRepository(ILogger<GodotResourceRepository<TKey, TResource>>? logger)` | Godot资源仓储实现类，用于管理Godot资源的存储和加载。 实现了IResourceRepository接口，提供基于键的资源存取功能。 |
| 方法 | `bool Contains(TKey key)` | 检查是否包含指定键的资源 返回：如果包含该键返回true，否则返回false |
| 方法 | `bool TryGet(TKey key, out TResource value)` | 尝试根据键获取资源 返回：如果找到资源返回true，否则返回false |
| 方法 | `IReadOnlyCollection<TResource> GetAll()` | 获取所有资源的只读集合 返回：包含所有资源的只读集合 |
| 方法 | `TResource Get(TKey key)` | 根据键获取资源 返回：对应的资源对象 |
| 方法 | `void Add(TKey key, TResource value)` | 向仓储中添加资源 |
| 方法 | `void Clear()` | 清空仓储中的所有资源 |
| 方法 | `void LoadFromPath(IEnumerable<string> paths)` | 从指定路径集合加载资源（非递归） |
| 方法 | `void LoadFromPath(params string[] paths)` | 从指定路径数组加载资源（非递归） |
| 方法 | `void LoadFromPathRecursive(IEnumerable<string> paths)` | 递归从指定路径集合加载资源 |
| 方法 | `void LoadFromPathRecursive(params string[] paths)` | 递归从指定路径数组加载资源 |
| 方法 | `void Remove(TKey key)` | 从仓储中移除指定键的资源 |

### `GodotThreadedLoadProgress` {#type-gframework-godot-data-godotthreadedloadprogress}

`public readonly struct GodotThreadedLoadProgress`

表示一次后台线程资源加载轮询的进度快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotThreadedLoadProgress(string ResourcePath, float Progress, GodotThreadedLoadStatus Status)` | 表示一次后台线程资源加载轮询的进度快照。 |
| 属性 | `float Progress { get; init; }` | 归一化进度值（范围 `[0, 1]`）。 |
| 属性 | `GodotThreadedLoadStatus Status { get; init; }` | 当前后台加载状态。 |
| 属性 | `string ResourcePath { get; init; }` | 正在加载的 Godot 资源路径。 |

### `GodotThreadedLoadStatus` {#type-gframework-godot-data-godotthreadedloadstatus}

`public enum GodotThreadedLoadStatus`

表示后台线程资源加载请求的当前状态，与 Godot 原生 `ThreadLoadStatus` 一一对应。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Failed` | 资源加载失败。 |
| 字段 | `InProgress` | 资源仍在后台线程加载中。 |
| 字段 | `InvalidResource` | 资源路径无效或尚未发起加载请求。 |
| 字段 | `Loaded` | 资源已完成加载，可读取实例。 |

### `GodotThreadedResourceLoader` {#type-gframework-godot-data-godotthreadedresourceloader}

`public sealed class GodotThreadedResourceLoader`

封装 Godot `ResourceLoader.LoadThreaded*` 的异步资源加载器，支持进度报告、取消控制与叠加场景（Additive Scene）加载。

> 轮询等待始终保留调用方同步上下文（不使用 `ConfigureAwait(false)`）， 确保主线程调用时 `IGodotThreadedResourceLoaderBackend.GetResource(string)` 与叠加场景节点挂载在 Godot 主线程安全执行。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotThreadedResourceLoader(IGodotThreadedResourceLoaderBackend? backend, Func<TimeSpan, CancellationToken, Task>? delayAsync, TimeSpan? pollInterval)` | 创建线程化资源加载器实例。 |
| 方法 | `Task<Node> LoadSceneAdditiveAsync(string scenePath, Node parent, IProgress<GodotThreadedLoadProgress>? progress, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | 异步加载场景资源并在取消检查通过后实例化并挂载至父节点（叠加场景加载），不替换当前主场景。 返回：已实例化并添加到 `parent` 下的场景根节点。 |
| 方法 | `Task<TNode> LoadAdditiveAsync<TScene, TNode>(string scenePath, Func<TScene, TNode> instantiate, Action<TNode> attach, IProgress<GodotThreadedLoadProgress>? progress, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | 可测试的通用叠加加载编排：异步加载资源后，仅在未取消时执行实例化与挂载回调。 返回：已实例化并完成挂载的节点。 |
| 方法 | `Task<TResource> LoadAsync<TResource>(string resourcePath, IProgress<GodotThreadedLoadProgress>? progress, string typeHint, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | 异步加载指定路径的 Godot 资源，并在加载过程中上报单调递增的归一化进度。 返回：加载完成且类型匹配的资源实例。 |
| 字段 | `static readonly TimeSpan DefaultPollInterval` | 默认后台加载状态轮询间隔（16 毫秒，约一帧）。 |

### `GodotThreadedResourceLoaderBackend` {#type-gframework-godot-data-godotthreadedresourceloaderbackend}

`public sealed class GodotThreadedResourceLoaderBackend`

基于 Godot 原生 `ResourceLoader` 线程加载 API 的默认后端实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `GodotThreadedResourceLoaderBackend Instance { get; }` | 获取无状态的默认单例实例。 |
| 方法 | `Error RequestLoad(string resourcePath, string typeHint, bool useSubThreads, ResourceLoader.CacheMode cacheMode)` | 继承自基类或接口文档。 |
| 方法 | `GodotThreadedLoadStatus GetStatus(string resourcePath, out float progress)` | 继承自基类或接口文档。 |
| 方法 | `object? GetResource(string resourcePath)` | 继承自基类或接口文档。 |

### `IGodotResourceLoaderBackend` {#type-gframework-godot-data-igodotresourceloaderbackend}

`public interface IGodotResourceLoaderBackend`

抽象 `GodotAssetCache` 依赖的最小资源探测与加载后端， 便于在无原生 Godot 引擎环境下测试懒加载、缺失负缓存与按类型隔离行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool Exists(string resourcePath)` | 检查指定路径的 Godot 资源是否存在。 返回：资源存在时返回 `true`。 |
| 方法 | `object? Load(string resourcePath, Type resourceType)` | 按期望资源类型加载指定路径的资源；类型不兼容或加载失败时返回 `null`。 返回：兼容目标类型的资源实例，或 `null`。 |

### `IGodotThreadedResourceLoaderBackend` {#type-gframework-godot-data-igodotthreadedresourceloaderbackend}

`public interface IGodotThreadedResourceLoaderBackend`

抽象 Godot 线程化资源加载（`ResourceLoader.LoadThreaded*`）的最小底层后端， 便于在无原生 Godot 引擎环境下对进度上报、取消与叠加场景挂载进行确定性单元测试。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Error RequestLoad(string resourcePath, string typeHint, bool useSubThreads, ResourceLoader.CacheMode cacheMode)` | 向底层加载器发起后台线程资源加载请求。 返回：提交请求的结果错误码；成功时返回 `Error.Ok`。 |
| 方法 | `GodotThreadedLoadStatus GetStatus(string resourcePath, out float progress)` | 查询指定资源路径的当前后台加载状态与归一化进度。 返回：当前加载状态。 |
| 方法 | `object? GetResource(string resourcePath)` | 获取已加载完成的资源对象；未就绪或加载失败时返回 `null`。 返回：加载完成的资源实例，或 `null`。 |

### `IResourceRepository<TKey, TResource>` {#type-gframework-godot-data-iresourcerepository-2}

`public interface IResourceRepository<TKey, TResource>`

定义资源仓储接口，专门用于管理Godot资源的加载和存储 继承自通用仓储接口，添加了从路径加载资源的功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void LoadFromPath(IEnumerable<string> paths)` | 从指定路径集合加载资源 |
| 方法 | `void LoadFromPath(params string[] paths)` | 从指定路径数组加载资源 |
| 方法 | `void LoadFromPathRecursive(IEnumerable<string> paths)` | 递归从指定路径集合加载资源 |
| 方法 | `void LoadFromPathRecursive(params string[] paths)` | 递归从指定路径数组加载资源 |

## `GFramework.Godot.Diagnostics` {#ns-gframework-godot-diagnostics}

### `DiagnosticLogFileSnapshot` {#type-gframework-godot-diagnostics-diagnosticlogfilesnapshot}

`public sealed class DiagnosticLogFileSnapshot`

单个引擎日志文件的读取快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticLogFileSnapshot(string FileName, string Content, DateTime LastWriteTimeUtc)` | 单个引擎日志文件的读取快照。 |
| 属性 | `DateTime LastWriteTimeUtc { get; init; }` | 日志文件的最后修改 UTC 时间。 |
| 属性 | `string Content { get; init; }` | 已剥离 UTF-8 BOM 并按需截断和脱敏的日志尾部文本。 |
| 属性 | `string FileName { get; init; }` | 日志文件名（不含目录路径）。 |

### `GodotDiagnosticEnvironmentCollector` {#type-gframework-godot-diagnostics-godotdiagnosticenvironmentcollector}

`public static class GodotDiagnosticEnvironmentCollector`

Godot 运行环境采集与通用诊断包条目装配辅助器（纯托管格式化逻辑与引擎采集分离，便于单元测试）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GodotEnvironmentSummary CollectCurrent()` | 采集当前 Godot 运行时的脱敏软硬件环境信息（不含用户名或本机绝对路径）。 返回：脱敏环境信息快照。 |
| 方法 | `IReadOnlyList<DiagnosticBundleEntry> BuildBundleEntries(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, IReadOnlyList<string>? warningLines, IEnumerable<DiagnosticBundleEntry>? extraEntries)` | 将脱敏环境信息、性能快照与告警日志装配为标准诊断包条目集合，支持追加调用方自定义条目。 返回：可直接传入 `IDiagnosticBundleWriter.WriteZip(string, IEnumerable<DiagnosticBundleEntry>)` 的条目列表。 |
| 方法 | `string FormatSummaryDocument(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot)` | 生成人类可读的脱敏运行环境与性能排查摘要正文。 返回：多行诊断摘要文本。 |
| 方法 | `string FormatWarningsDocument(IReadOnlyList<string>? warningLines)` | 将告警日志行格式化为纯文本日志内容。 返回：合并后的文本内容。 |
| 方法 | `string SanitizeSingleLine(string? raw, string fallback)` | 清洗单行文本字段，移除换行符并回退默认值。 返回：安全的单行字符串。 |

### `GodotDiagnosticExportResult` {#type-gframework-godot-diagnostics-godotdiagnosticexportresult}

`public sealed class GodotDiagnosticExportResult`

自包含诊断包或性能报告导出的结构化结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDiagnosticExportResult(bool Succeeded, string FilePath, string FileNameOrError, long ByteLength, int ExportIndex)` | 自包含诊断包或性能报告导出的结构化结果。 |
| 属性 | `bool Succeeded { get; init; }` | 是否成功写出目标文件。 |
| 属性 | `int ExportIndex { get; init; }` | 本次导出分配的单调递增导出序号。 |
| 属性 | `long ByteLength { get; init; }` | 导出成功时的文件字节大小。 |
| 属性 | `string FileNameOrError { get; init; }` | 成功时为文件名，失败时为错误描述。 |
| 属性 | `string FilePath { get; init; }` | 导出成功时的目标文件完整路径；失败时为空字符串。 |

### `GodotDiagnosticsCoordinator` {#type-gframework-godot-diagnostics-godotdiagnosticscoordinator}

`public sealed class GodotDiagnosticsCoordinator`

统一的 Godot 跨会话诊断生命周期协调器： 组合 `DiagnosticSessionJournal`、`DiagnosticEventRingBuffer`、 `DiagnosticExportWatermark`、`GodotEngineLogCollector` 与 `ZipDiagnosticBundleWriter`，统一管理会话留痕、异常退出检测、增量导出水位与后台打包写盘。

> 线程安全契约：`GodotDiagnosticsCoordinator.RecordEvent(string, string, string)`、`GodotDiagnosticsCoordinator.Events` 与 `GodotDiagnosticsCoordinator.Watermark` 均为线程安全实现； `GodotDiagnosticsCoordinator.ExportBundleAsync(string, Func<IReadOnlyList<DiagnosticBundleEntry>>, Action<GodotDiagnosticExportResult>, int, DateTime, DiagnosticBundleBudgetOptions, string)` 约定在 Godot 主线程调用以便安全采集场景/性能快照，随后将 ZIP 压缩与落盘移交后台线程池并通过 `Callable.CallDeferred` 切回主线程回调完成事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDiagnosticsCoordinator(string rootDirectory, string appVersion, bool skipEngineLogCollection, int maxRetainedSessions, int maxExportedRecentSessions, int maxEventEntries, string? sessionId, DateTime? startedUtc)` | 初始化跨会话诊断协调器并开启当前会话记录。 |
| 属性 | `DiagnosticEventRingBuffer Events { get; }` | 获取当前会话的结构化诊断事件环形缓冲区。 |
| 属性 | `DiagnosticExportWatermark Watermark { get; }` | 获取当前会话的单调导出水位游标管理器。 |
| 属性 | `DiagnosticSessionMetadata? PreviousUncleanSession { get; }` | 获取检测到的最近一次异常退出会话元数据；上次正常退出或无历史会话时为 `null`。 |
| 属性 | `string PerfLogsDirectory { get; }` | 获取默认性能告警日志目录（`{RootDirectory}/perf_logs`）的物理路径。 |
| 属性 | `string RootDirectory { get; }` | 获取诊断根目录的规范物理路径。 |
| 属性 | `string SessionDirectory { get; }` | 获取当前会话产物目录的物理路径。 |
| 属性 | `string SessionId { get; }` | 获取当前会话标识符。 |
| 方法 | `bool TryWriteArtifact(string relativeFileName, string content)` | 向当前会话目录安全写入相对文件名的文本产物。 返回：写入成功返回 `true`；已释放或发生 I/O 异常返回 `false`。 |
| 方法 | `bool WriteCrashReport(Exception? exception, string? contextSummary)` | 写入崩溃报告并同步向结构化诊断事件缓冲记录一条 Fatal 事件。 返回：成功落盘返回 `true`；协调器已释放时返回 `false`。 |
| 方法 | `DiagnosticEventEntry? RecordEvent(string category, string severity, string message)` | 记录一条自动脱敏的结构化诊断事件。 返回：入队后的事件条目；空白消息返回 `null`。 |
| 方法 | `GodotDiagnosticExportResult ExportBundle(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry> entries, int exportIndex, DateTime generatedUtc, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride)` | 同步将给定诊断条目按体积预算打包写出至 `diagnostic_bundles/`（或自定义输出目录）。 返回：结构化导出结果。 |
| 方法 | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc)` | 一站式同步导出诊断压缩包（支持基于上次已提交水位快照动态构建增量条目）： 自动预留水位、采集引擎日志增量与历史会话、按体积预算写出压缩包并在成功后提交水位游标。 返回：结构化导出结果。 |
| 方法 | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc)` | 一站式同步导出诊断压缩包：自动预留单调导出水位、采集引擎日志增量与历史会话、 按体积预算写出压缩包并在成功后内部提交水位游标（无需调用方手动维护序号与偏移量）。 返回：结构化导出结果。 |
| 方法 | `string? FormatPreviousUncleanSummaryLine()` | 将检测到的上次异常退出会话格式化为单行摘要文本；无异常会话时返回 `null`。 返回：脱敏后的单行异常退出说明或 `null`。 |
| 方法 | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, CancellationToken cancellationToken)` | 一站式异步导出诊断压缩包（支持基于上次已提交水位快照动态构建增量条目）： 自动预留水位、非阻塞采集引擎日志增量并在后台线程写出预算压缩包，成功后内部提交水位游标。 返回：结构化导出结果任务。 |
| 方法 | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, CancellationToken cancellationToken)` | 一站式异步导出诊断压缩包：自动预留水位、非阻塞刷盘性能日志并采集引擎日志增量、 在后台线程按体积预算写出压缩包，并在成功后自动提交水位游标。 返回：结构化导出结果任务。 |
| 方法 | `Task<ValueTuple<long, string>> AppendEngineAndRecentSessionEntriesAsync(ICollection<DiagnosticBundleEntry> entries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, long previousLogByteOffset, int maxCurrentLogTailBytes, int maxPreviousLogTailBytes, int maxDeltaLogSliceBytes, int flushTimeoutMs, CancellationToken cancellationToken)` | 非阻塞异步刷盘性能监控节点日志后，采集当前与前一次 Godot 引擎日志及最近历史会话产物。 返回：包含本次读取后的活动引擎日志字节总长与增量切片的结果元组。 |
| 方法 | `void AppendEngineAndRecentSessionEntries(ICollection<DiagnosticBundleEntry> entries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, long previousLogByteOffset, out long currentLogByteLength, out string logDeltaSlice, int maxCurrentLogTailBytes, int maxPreviousLogTailBytes, int maxDeltaLogSliceBytes)` | 采集当前与前一次 Godot 引擎日志尾部、自 `previousLogByteOffset` 之后的增量引擎日志切片， 以及最近历史会话产物与对应性能告警日志，并追加至目标条目列表。 在 Godot 主线程中建议优先调用非阻塞的 `GodotDiagnosticsCoordinator.AppendEngineAndRecentSessionEntriesAsync(ICollection<DiagnosticBundleEntry>, GodotPerformanceMonitorNode, string, long, int, int, int, int, CancellationToken)`。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void ExportBundleAsync(string fileNamePrefix, Func<IReadOnlyList<DiagnosticBundleEntry>> captureEntries, Action<GodotDiagnosticExportResult> onCompleted, int exportIndex, DateTime generatedUtc, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride)` | 在调用线程（通常为 Godot 主线程）执行只读快照条目构造，随后将 ZIP 压缩落盘移交后台线程池， 并在完成后通过 `Callable.CallDeferred` 回到主线程通知 `onCompleted`。 |
| 方法 | `void MarkCleanShutdown()` | 标记当前会话为正常退出，避免下次启动误判为异常崩溃。 |

### `GodotEngineLogCollector` {#type-gframework-godot-diagnostics-godotenginelogcollector}

`public static class GodotEngineLogCollector`

Godot 引擎日志文件采集器： 从日志目录读取当前活动日志（`godot.log`）与最近一次轮转日志（`godot*.log`）， 以纯托管目录逻辑与引擎路径解析分离的方式实现，便于跨平台单元测试。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string ReadSliceSince(string logsDirectory, long previousByteOffset, out long currentByteLength, int maxSliceBytes, bool sanitize)` | 从指定目录中的活动日志文件（`godot.log`）读取自 `previousByteOffset` 之后新增的增量切片， 并输出当前文件总字节长度；若文件发生截断或轮转（`previousByteOffset` 大于当前长度），则自动从头截取尾部预算。 返回：新增日志切片文本；无新增内容或文件不可读时返回空字符串。 |
| 方法 | `ValueTuple<DiagnosticLogFileSnapshot?, DiagnosticLogFileSnapshot?> CollectCurrent(int maxBytesPerFile, bool sanitize)` | 解析当前 Godot 运行时的 `user://logs` 目录并采集当前与最近一次轮转的引擎日志。 返回：包含当前日志与最近一次轮转日志快照的元组。 |
| 方法 | `ValueTuple<DiagnosticLogFileSnapshot?, DiagnosticLogFileSnapshot?> CollectFromDirectory(string logsDirectory, int maxBytesPerFile, bool sanitize)` | 从指定目录采集当前 Godot 日志（`godot.log`）及最近一次轮转日志的尾部内容。 返回：包含当前日志与最近一次轮转日志快照的元组；对应文件不存在或不可读时为 `null`。 |

### `GodotEnvironmentSummary` {#type-gframework-godot-diagnostics-godotenvironmentsummary}

`public sealed class GodotEnvironmentSummary`

脱敏后的 Godot 运行环境快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotEnvironmentSummary(string ApplicationVersion, string BuildConfiguration, string GodotVersion, string PlatformName, int ProcessorCount, string RenderingMethod, string VideoAdapterName)` | 脱敏后的 Godot 运行环境快照。 |
| 属性 | `int ProcessorCount { get; init; }` | 逻辑处理器线程数。 |
| 属性 | `string ApplicationVersion { get; init; }` | 应用版本号。 |
| 属性 | `string BuildConfiguration { get; init; }` | 构建配置（Debug / Release）。 |
| 属性 | `string GodotVersion { get; init; }` | Godot 引擎版本字符串。 |
| 属性 | `string PlatformName { get; init; }` | 操作系统名称。 |
| 属性 | `string RenderingMethod { get; init; }` | Godot 渲染后端方法名。 |
| 属性 | `string VideoAdapterName { get; init; }` | 显卡适配器名称。 |

### `GodotPerformanceMonitorNode` {#type-gframework-godot-diagnostics-godotperformancemonitornode}

`public class GodotPerformanceMonitorNode`

Godot 运行时性能监控适配节点： 驱动 `IRuntimePerformanceMonitor` 帧采样、周期拉取 `Performance` 引擎指标、 自动在窗口失焦时抑制告警，并将告警转发至 `GD.PushWarning(string)` 与可选轮转日志文件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotPerformanceMonitorNode()` | 初始化 Godot 运行时性能监控节点，并生成默认的进程级会话标识符与启动时间戳。 |
| 属性 | `bool EmitGodotWarnings { get; set; }` | 获取或设置是否将告警转发至 `GD.PushWarning(string)`（默认开启）。 |
| 属性 | `bool SuppressOnFocusLoss { get; set; }` | 获取或设置是否在窗口失焦期间自动抑制告警（默认开启）。 |
| 属性 | `DateTime ProcessStartUtc { get; }` | 获取当前性能监控节点的启动 UTC 时间戳。 |
| 属性 | `double GaugeSampleIntervalSeconds { get; set; }` | 获取或设置 Godot 引擎指标轮询周期（秒），默认 `0.5` 秒。 |
| 属性 | `Func<PerformanceAlert, RuntimePerformanceSnapshot, string>? AlertFormatter { get; set; }` | 获取或设置可选的自定义告警行格式化器；为空时使用 `RuntimePerformanceMonitor.FormatAlertLine(PerformanceAlert, RuntimePerformanceSnapshot)`。 |
| 属性 | `Func<string>? SessionLogHeaderProvider { get; set; }` | 获取或设置可选的会话日志头信息提供器；首次创建会话日志文件时追加写入于标准会话头之后。 |
| 属性 | `int MaxBufferedWarningLines { get; set; }` | 获取或设置内存保留告警行上限（默认 400）。 |
| 属性 | `int MaxRetainedLogFiles { get; set; }` | 获取或设置目录内最多保留的会话日志文件数量（默认 10）。 |
| 属性 | `int StartupWarmupFrames { get; set; }` | 获取或设置节点挂载与配置监控器时自动应用的启动预热帧数（默认 0，范围 0..600）。 |
| 属性 | `IRuntimePerformanceMonitor Monitor { get; set; }` | 获取或设置底层运行时性能监控器。 |
| 属性 | `string SessionId { get; set; }` | 获取或设置当前会话标识符（默认按 `yyyyMMdd_HHmmss_<4hex>` 自动生成）； 建议在首次写入告警日志前设置为与 `DiagnosticSessionJournal.SessionId` 一致的值。 |
| 属性 | `string? LogDirectoryPath { get; set; }` | 获取或设置可选的告警日志输出目录（物理路径）；为空时仅写入内存缓冲与引擎警告输出。 |
| 属性 | `string? SessionLogFilePath { get; }` | 获取当前会话告警日志文件的完整物理路径；在首次成功落盘前为 `null`。 |
| 方法 | `IReadOnlyList<string> GetBufferedWarningLines()` | 获取当前会话缓冲的告警日志行副本。 返回：告警日志行只读列表。 |
| 方法 | `RuntimePerformanceSnapshot CaptureSnapshotWithEngineGauges()` | 立即采样 Godot 引擎指标并返回最新性能快照。 返回：最新性能快照。 |
| 方法 | `Task<bool> FlushLogWriterAsync(int timeoutMs, CancellationToken cancellationToken)` | 非阻塞异步刷盘当前已入队的会话告警日志，避免在 Godot 主线程上同步等待磁盘 I/O。 返回：在超时前完成刷盘或队列空闲返回 `true`；超时或取消返回 `false`。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void ClearBufferedWarningLines()` | 清空当前会话的内存告警缓冲行。 |
| 方法 | `void ConfigureMonitor(Action<RuntimePerformanceOptions> configure)` | 同步配置更新、重置帧计时基准并联动每帧轮询开关。 |
| 方法 | `void FlushLogWriter(int timeoutMs)` | 在指定超时时间内安全刷盘当前已入队的会话告警日志，且保持后台写入通道持续可用（后续告警仍可正常落盘，且不会淘汰队列中的告警日志）。 若在 Godot 主线程调用，请优先使用非阻塞的 `GodotPerformanceMonitorNode.FlushLogWriterAsync(int, CancellationToken)`。 |
| 方法 | `void Reset()` | 重置底层性能监控器统计、内存告警缓冲与本地采样计时状态。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SampleEngineGauges()` | 立即从 Godot `Performance` 与 .NET 运行时拉取标准引擎、对象及内存指标。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SetMonitoringEnabled(bool enabled)` | 快捷切换底层性能监控器的启用状态，并在关闭时立即停止 `_Process` 帧轮询。 |

### `GodotPerformanceMonitorNode.GodotInternal` {#type-gframework-godot-diagnostics-godotperformancemonitornode-godotinternal}

`protected static class GodotPerformanceMonitorNode.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotPerformanceMonitorNode.MethodName` {#type-gframework-godot-diagnostics-godotperformancemonitornode-methodname}

`public class GodotPerformanceMonitorNode.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Notification` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName AppendSessionLogLine` | — |
| 字段 | `static readonly StringName ApplyFocusSuppression` | — |
| 字段 | `static readonly StringName ApplyStartupWarmupFramesIfConfigured` | — |
| 字段 | `static readonly StringName AttachAlertSubscription` | — |
| 字段 | `static readonly StringName ClearBufferedWarningLines` | — |
| 字段 | `static readonly StringName DetachAlertSubscription` | — |
| 字段 | `static readonly StringName EnqueueSessionLogLine` | — |
| 字段 | `static readonly StringName EnsureSessionHeaderCapturedOnCallerThread` | — |
| 字段 | `static readonly StringName FlushLogWriter` | — |
| 字段 | `static readonly StringName IsOnMainThread` | — |
| 字段 | `static readonly StringName PruneOldLogs` | — |
| 字段 | `static readonly StringName ReleaseFocusSuppression` | — |
| 字段 | `static readonly StringName Reset` | — |
| 字段 | `static readonly StringName SampleEngineGauges` | — |
| 字段 | `static readonly StringName SanitizeSessionId` | — |
| 字段 | `static readonly StringName SetMonitoringEnabled` | — |

### `GodotPerformanceMonitorNode.PropertyName` {#type-gframework-godot-diagnostics-godotperformancemonitornode-propertyname}

`public class GodotPerformanceMonitorNode.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _applicationFocused` | — |
| 字段 | `static readonly StringName _capturedSessionHeader` | — |
| 字段 | `static readonly StringName _focusSuppressionActive` | — |
| 字段 | `static readonly StringName _gaugeAccumulator` | — |
| 字段 | `static readonly StringName _hasPendingStartupWarmup` | — |
| 字段 | `static readonly StringName _lastProcessTimestamp` | — |
| 字段 | `static readonly StringName _mainThreadId` | — |
| 字段 | `static readonly StringName _sessionHeaderCaptured` | — |
| 字段 | `static readonly StringName _sessionId` | — |
| 字段 | `static readonly StringName _sessionLogFilePath` | — |
| 字段 | `static readonly StringName _startupWarmupFrames` | — |
| 字段 | `static readonly StringName _subscribed` | — |
| 字段 | `static readonly StringName _suppressOnFocusLoss` | — |
| 字段 | `static readonly StringName EmitGodotWarnings` | — |
| 字段 | `static readonly StringName GaugeSampleIntervalSeconds` | — |
| 字段 | `static readonly StringName LogDirectoryPath` | — |
| 字段 | `static readonly StringName MaxBufferedWarningLines` | — |
| 字段 | `static readonly StringName MaxRetainedLogFiles` | — |
| 字段 | `static readonly StringName SessionId` | — |
| 字段 | `static readonly StringName SessionLogFilePath` | — |
| 字段 | `static readonly StringName StartupWarmupFrames` | — |
| 字段 | `static readonly StringName SuppressOnFocusLoss` | — |

### `GodotPerformanceMonitorNode.SignalName` {#type-gframework-godot-diagnostics-godotperformancemonitornode-signalname}

`public class GodotPerformanceMonitorNode.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

## `GFramework.Godot.Extensions` {#ns-gframework-godot-extensions}

### `GodotPathExtensions` {#type-gframework-godot-extensions-godotpathextensions}

`public static class GodotPathExtensions`

提供对 Godot 路径相关操作的扩展方法。 包含判断路径类型的功能，例如用户数据路径（user://）和资源路径（res://）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsGodotPath(string path)` | 判断指定路径是否为 Godot 特殊路径（user:// 或 res://）。 返回：如果路径是用户数据路径或资源路径，则返回 true；否则返回 false。 |
| 方法 | `bool IsResPath(string path)` | 判断指定路径是否为 Godot 资源路径（res://）。 返回：如果路径以 "res://" 开头且不为空，则返回 true；否则返回 false。 |
| 方法 | `bool IsUserPath(string path)` | 判断指定路径是否为 Godot 用户数据路径（user://）。 返回：如果路径以 "user://" 开头且不为空，则返回 true；否则返回 false。 |

### `NodeExtensions` {#type-gframework-godot-extensions-nodeextensions}

`public static class NodeExtensions`

节点扩展方法类，提供对Godot节点的扩展功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsInvalidNode(Node? node)` | 检查节点是否无效： 1. 为 `null`，或者 2. Godot 实例已被释放，或者 3. 已加入删除队列，或者 4. 尚未加入 SceneTree 返回 `true` 表示该节点不可用。 返回：节点不可用时返回 `true`。 |
| 方法 | `bool IsValidNode(Node? node)` | 检查节点是否有效： 1. 非 `null` 2. Godot 实例仍然存在（未被释放） 3. 未加入删除队列 4. 已经加入 SceneTree 返回：节点有效且在场景树中时返回 `true`。 |
| 方法 | `Node GetRootNodeX(Node node)` | 获取场景树的根节点的第一个子节点 返回：根节点的第一个子节点 |
| 方法 | `T GetOrCreateNode<T>(Node node, string path)` | 获取指定路径的节点，如果不存在则创建一个新的节点 返回：找到的现有节点或新创建的节点 |
| 方法 | `T OfType<T>(Node? node)` | 将指定节点转换为目标类型T 返回：转换后的目标类型节点 |
| 方法 | `T? FindChildX<T>(Node node, string name, bool recursive)` | 查找指定名称的子节点并将其转换为指定类型 返回：找到的子节点转换为指定类型后的结果，如果未找到或转换失败则返回null |
| 方法 | `T? GetParentX<T>(Node node)` | 获取父节点并将其转换为指定类型 返回：父节点转换为指定类型后的结果，如果转换失败则返回null |
| 方法 | `Task AddChildXAsync(Node parent, Node child)` | 异步添加子节点并等待其准备就绪 返回：异步任务 |
| 方法 | `Task WaitUntilReadyAsync(Node node)` | 如果节点尚未完成就绪，则等待 `SignalName.Ready` 信号； 若节点已就绪、已失效、已加入删除队列或在就绪前离开场景树，则立即返回而不永久挂起。 返回：表示异步操作的任务。 |
| 方法 | `void DisableInput(Node node)` | 禁用节点所在场景树的输入处理功能 |
| 方法 | `void EnableInput(Node node)` | 启用节点所在场景树的输入处理功能 |
| 方法 | `void ForEachChild<T>(Node node, Action<T> action)` | 遍历节点的所有子节点，并对指定类型的子节点执行特定操作 |
| 方法 | `void FreeX(Node? node)` | 立即释放节点资源，不等待下一帧 |
| 方法 | `void LogNodePath(Node node)` | 打印节点的路径信息到控制台 |
| 方法 | `void Paused(Node node, bool paused)` | 设置节点所在场景树的暂停状态 |
| 方法 | `void PrintTreeX(Node node, string indent)` | 以树形结构递归打印节点及其所有子节点的名称 |
| 方法 | `void QueueFreeX(Node? node)` | 安全地将节点加入删除队列，在下一帧开始时释放节点资源 |
| 方法 | `void SafeCallDeferred(Node? node, string method)` | 安全地延迟调用指定方法，确保节点有效后再执行 |
| 方法 | `void SetInputAsHandled(Node node)` | 将当前节点的输入事件标记为已处理，防止事件继续向父节点传播。 |
| 方法 | `void WaitUntilReady(Node node, Action callback)` | 如果节点尚未完成就绪，则等待 `SignalName.Ready` 信号后执行回调函数。 若节点已就绪则立即执行回调；若节点已失效、已加入删除队列或在就绪前离开场景树，则直接跳过回调而不永久挂起。 |

### `SubscriptionExtensions` {#type-gframework-godot-extensions-subscriptionextensions}

`public static class SubscriptionExtensions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IDisposable DisposeWhenNodeExits(IDisposable subscription, Node node)` | — |

## `GFramework.Godot.Extensions.Signal` {#ns-gframework-godot-extensions-signal}

### `SignalBuilder` {#type-gframework-godot-extensions-signal-signalbuilder}

`public sealed class SignalBuilder`

信号连接构建器，用于以流畅的方式连接Godot信号

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalBuilder(GodotObject target, StringName signal)` | 信号连接构建器，用于以流畅的方式连接Godot信号 |
| 方法 | `GodotObject End()` | 显式结束，返回 Node 返回：目标节点 |
| 方法 | `SignalBuilder To(Callable callable, GodotObject.ConnectFlags? flags)` | 连接信号到指定的可调用对象 返回：当前构建器实例 |
| 方法 | `SignalBuilder ToAndCall(Callable callable, GodotObject.ConnectFlags? flags, params Variant[] args)` | 连接信号到指定的可调用对象并立即调用 返回：当前构建器实例 |
| 方法 | `SignalBuilder WithFlags(GodotObject.ConnectFlags flags)` | 设置连接标志 返回：当前构建器实例 |

### `SignalFluentExtensions` {#type-gframework-godot-extensions-signal-signalfluentextensions}

`public static class SignalFluentExtensions`

为Godot Node节点提供信号相关的流畅API扩展方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `SignalBuilder Signal(GodotObject object, StringName signal)` | 为指定节点创建信号构建器 返回：信号构建器实例 |

## `GFramework.Godot.Host` {#ns-gframework-godot-host}

### `GodotGameHost` {#type-gframework-godot-host-godotgamehost}

`public abstract class GodotGameHost`

Godot 原生应用根宿主基类：统一封装常驻处理模式、窗口主题与默认字体回退、关闭拦截、 `ISceneRoot` 场景挂载、`GodotUiRoot` 借用与回收以及 `GodotHostLifecycle` 生命周期观测。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotGameHost()` | — |
| 属性 | `bool IsApplicationFocused { get; }` | 获取宿主窗口当前是否处于应用聚焦状态（默认 `true`；在 `GodotGameHost._Ready()` 中初始化为窗口实际焦点状态）。 |
| 属性 | `bool SyncDefaultThemeFallback { get; }` | 指示在 `GodotGameHost._Ready()` 应用窗口主题时是否同步写入 Godot 默认主题回退字体，默认 `true`。 |
| 属性 | `double ReconcileFocusIntervalSeconds { get; set; }` | 获取或设置定期校正窗口焦点状态的轮询间隔（秒，默认 `0` 表示禁用）。 当运行在无头显示服务器（`DisplayServer.GetName() == "headless"`）下时自动禁用以避免无意义轮询。 |
| 属性 | `GodotHostLifecycle Lifecycle { get; }` | 获取宿主生命周期协调器。 |
| 属性 | `GodotUiRoot UiRoot { get; }` | 获取由宿主创建并借出给 UI 服务的原生 UI 挂载根节点。 |
| 属性 | `IGameDispatcher Dispatcher { get; }` | 获取绑定到 Godot 主线程的框架调度器。 |
| 属性 | `IReadOnlyCollection<StringName> HeldActionsToReleaseOnFocusLoss { get; set; }` | 获取或设置在窗口失去应用焦点时需要自动释放按住状态的输入动作集合，避免 Alt+Tab 切出导致方向键/技能键卡住。 |
| 属性 | `Node SceneMountRoot { get; }` | 获取用于挂载游戏玩法场景的暂停感知容器节点（默认 `ProcessModeEnum.Pausable`）， 使采用默认 `ProcessModeEnum.Inherit` 的玩法场景在全局暂停时自动暂停，而不受宿主常驻模式影响。 |
| 方法 | `bool RequestAction(Func<Task> action)` | 在宿主受控动作边界内发起互斥异步操作（例如页面切换、存档或场景迁移）。 返回：满足准入条件并已调度时返回 `true`。 |
| 方法 | `GodotUiRoot CreateUiRoot()` | 创建宿主借出给 UI 服务的 `GodotUiRoot` 实例；若子类返回尚未入树的节点，宿主会在启动服务前自动挂载。 返回：新的或已挂载的 `GodotUiRoot` 实例。 |
| 方法 | `IGameDispatcher CreateDispatcher()` | 创建绑定到当前 Godot 主线程 `SynchronizationContext` 的调度器。 返回：主线程框架调度器。 |
| 方法 | `Node CreateSceneMountRoot()` | 创建宿主用于承载玩法场景的暂停感知容器节点（默认 `ProcessModeEnum.Pausable`）。 返回：场景容器节点。 |
| 方法 | `Task DetachUiRootAsync(int settleFrames)` | 在框架服务与架构停止后安全回收借出的 `GodotGameHost.UiRoot` 节点，并等待若干帧让原生队列释放落地。 返回：表示回收完成的异步任务。 |
| 方法 | `Task NextFrameAsync()` | 等待场景树推进一个逻辑帧；若节点已离树则立即返回。 返回：表示下一帧到达的任务。 |
| 方法 | `Task OnHostShutdownAsync()` | 优雅关闭核心钩子：由子类销毁架构并释放音频、设置、缓存等宿主服务。 返回：表示宿主服务销毁完成的任务。 |
| 方法 | `Task OnHostStartupAsync(IGameDispatcher dispatcher)` | 由子类实现：在宿主启动阶段初始化游戏服务、设置与架构实例。 返回：表示启动完成的任务。 |
| 方法 | `Task RequestQuitAsync()` | 请求执行一次共享的优雅退出流程，并在清理完成后以最终退出码关闭场景树。 返回：表示本次退出流程完成的共享任务。 |
| 方法 | `Task<bool> ConfirmShutdownAsync()` | 关闭前确认钩子；返回 `false` 可取消本次关闭并恢复运行状态。 返回：允许继续关闭时返回 `true`。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void AddScene(ISceneBehavior scene)` | 继承自基类或接口文档。 |
| 方法 | `void ForceQuit()` | 仅在无法继续运行时跳过确认，仍等待启动、动作与清理。 |
| 方法 | `void OnApplicationFocusChanged(bool focused)` | 当应用窗口获得或失去系统焦点时调用（例如联动音频失焦静音、性能告警抑制或自动暂停）。 |
| 方法 | `void OnHostFailure(Exception exception)` | 宿主边界首次观测到未处理异常时的处理钩子；默认记录错误并延后触发优雅退出。 |
| 方法 | `void OnHostProcess(double delta)` | 宿主每帧处理钩子，在 `GodotGameHost.OnPostStartup()` 检查之后调用。 |
| 方法 | `void OnPostStartup()` | 在启动任务完成后于下一帧 `GodotGameHost._Process(double)` 触发一次，可用于启动受控冒烟或延后动作。 |
| 方法 | `void ReleaseActions(IEnumerable<StringName> actions)` | 向 Godot `Input` 主动释放指定动作集合的按住状态，常用于失焦、打开模态菜单或暂停切换时防卡键。 |
| 方法 | `void RemoveScene(ISceneBehavior scene)` | 继承自基类或接口文档。 |
| 方法 | `void RequestQuit()` | 请求以同步入口发起优雅退出（可直接绑定至窗口 `CloseRequested` 信号或退出按钮）。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<HostApplicationFocusChangedEventArgs>? ApplicationFocusChanged` | 当应用窗口获得或失去系统焦点时触发。 |

### `GodotGameHost.GodotInternal` {#type-gframework-godot-host-godotgamehost-godotinternal}

`protected static class GodotGameHost.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotGameHost.MethodName` {#type-gframework-godot-host-godotgamehost-methodname}

`public class GodotGameHost.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Notification` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName CreateSceneMountRoot` | — |
| 字段 | `static readonly StringName CreateUiRoot` | — |
| 字段 | `static readonly StringName DetachHostSubscriptions` | — |
| 字段 | `static readonly StringName ForceQuit` | — |
| 字段 | `static readonly StringName HandleWindowFocusEntered` | — |
| 字段 | `static readonly StringName HandleWindowFocusExited` | — |
| 字段 | `static readonly StringName IsHeadlessDisplayServer` | — |
| 字段 | `static readonly StringName OnApplicationFocusChanged` | — |
| 字段 | `static readonly StringName OnHostProcess` | — |
| 字段 | `static readonly StringName OnPostStartup` | — |
| 字段 | `static readonly StringName QuitTree` | — |
| 字段 | `static readonly StringName ReconcileFocusIfNeeded` | — |
| 字段 | `static readonly StringName RequestQuit` | — |
| 字段 | `static readonly StringName UpdateApplicationFocus` | — |

### `GodotGameHost.PropertyName` {#type-gframework-godot-host-godotgamehost-propertyname}

`public class GodotGameHost.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _focusReconcileElapsed` | — |
| 字段 | `static readonly StringName _hostSubscriptionsAttached` | — |
| 字段 | `static readonly StringName _postStartupTriggered` | — |
| 字段 | `static readonly StringName _subscribedWindow` | — |
| 字段 | `static readonly StringName IsApplicationFocused` | — |
| 字段 | `static readonly StringName ReconcileFocusIntervalSeconds` | — |
| 字段 | `static readonly StringName SceneMountRoot` | — |
| 字段 | `static readonly StringName SyncDefaultThemeFallback` | — |
| 字段 | `static readonly StringName UiRoot` | — |

### `GodotGameHost.SignalName` {#type-gframework-godot-host-godotgamehost-signalname}

`public class GodotGameHost.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotHostLifecycle` {#type-gframework-godot-host-godothostlifecycle}

`public sealed class GodotHostLifecycle`

协调 Godot 根宿主的单次启动、互斥异步动作观测与共享优雅关闭流程。

> 该协调器不直接依赖任何 Godot 原生节点，可在纯托管单元测试中验证所有状态迁移； 在 Godot 主线程使用时通过 `ConfigureAwait(true)` 保持回调继续运行于宿主同步上下文。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotHostLifecycle()` | — |
| 属性 | `bool HasFailed { get; }` | 获取一个值，指示生命周期边界是否已观测到至少一次未处理异常。 |
| 属性 | `bool IsActionRunning { get; }` | 获取一个值，指示当前是否仍有受控异步动作在执行。 |
| 属性 | `bool IsClosing { get; }` | 获取一个值，指示宿主是否正在执行优雅关闭流程。 |
| 属性 | `bool IsReady { get; }` | 启动成功且未进入关闭阶段。 |
| 属性 | `bool IsStarted { get; }` | 获取一个值，指示宿主启动流程是否已发起。 |
| 属性 | `bool IsStartupCompleted { get; }` | 获取一个值，指示宿主启动任务是否已发起且执行完成。 |
| 属性 | `Exception? ConfirmationError { get; }` | 最近一次普通关闭确认失败。再次请求时清除，不转入致命错误流程。 |
| 属性 | `Exception? LastError { get; }` | 获取最近一次在宿主边界捕获到的异常。 |
| 属性 | `int ExitCode { get; }` | 获取宿主退出码；发生未处理异常时自动置为非零（默认 `1`）。 |
| 属性 | `Task CurrentActionTask { get; }` | 获取当前正在执行的受控动作任务；空闲时为已完成任务。 |
| 属性 | `Task StartupTask { get; }` | 获取当前启动任务；尚未启动时为已完成任务。 |
| 方法 | `bool TryRequestAction(Func<Task> action)` | 尝试在宿主动作边界上调度一个互斥异步操作。 返回：满足准入条件并已调度时返回 `true`；若正在关闭、已失败、尚未完成启动或已有动作运行中则返回 `false`。 |
| 方法 | `Task ObserveAsync(Func<Task> action)` | 在宿主错误观测边界内执行异步委托，捕获异常、标记非零退出码并在首次失败时通知订阅方。 返回：始终正常完成的观测任务。 |
| 方法 | `Task RequestShutdownAsync(Func<Task<bool>>? confirmShutdownAsync, Func<Task> shutdownCoreAsync, Action<int>? completeQuit)` | 请求执行共享的优雅关闭流程；重复调用复用同一个关闭任务，且支持通过确认回调取消关闭。 返回：共享关闭任务。确认或最终退出回调失败时，等待者收到原异常；确认失败可重试。 |
| 方法 | `Task StartAsync(Func<Task> startupAction)` | 发起宿主单次异步启动流程并在安全边界内观测其异常。 返回：受观测的启动任务。 |
| 方法 | `Task WaitForCurrentActionAsync()` | 等待当前受控异步动作完成。 返回：表示当前动作完成的任务。 |
| 方法 | `Task WaitForStartupAsync()` | 等待宿主启动任务完成。 返回：表示启动完成的任务。 |
| 方法 | `void RequestForcedShutdown(Func<Task> shutdownCoreAsync, Action<int>? completeQuit)` | 提升当前退出请求或发起不等待确认的关闭。始终等待启动和已接纳的动作。 |
| 方法 | `void RequestShutdownAfterCallback(Func<Task<bool>>? confirmShutdownAsync, Func<Task> shutdownCoreAsync, Action<int>? completeQuit)` | 在启动或受控动作内请求退出，不等待当前回调自身。 |
| 方法 | `void SetExitCode(int exitCode)` | 显式设置宿主退出码（例如受控冒烟或命令行校验失败时）。 |
| 事件 | `event EventHandler<HostFailureEventArgs>? FailureObserved` | 当宿主边界首次捕获未处理异常时触发（仅触发一次，便于展示错误覆盖层或触发降级退出）。 |
| 事件 | `event EventHandler<HostShutdownEventArgs>? ShutdownCompleted` | 当优雅关闭流程完成并准备退出宿主进程时触发，事件参数包含最终退出码。 |
| 事件 | `event EventHandler? ShutdownStarting` | 当关闭确认通过且即将执行正式销毁回调时触发。 |

### `GodotRuntimeExtensions` {#type-gframework-godot-host-godotruntimeextensions}

`public static class GodotRuntimeExtensions`

显式组合宿主 UI、场景与可选转场，不接管业务依赖。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IServiceCollection AddGodotAcceptance(IServiceCollection services, GodotAcceptance acceptance)` | 将既有的 `GodotAcceptance` 实例及其只读契约 `IAcceptanceContext` 注册为单例服务。 返回：包含验收上下文服务的原集合。 |
| 方法 | `IServiceCollection AddGodotAcceptance(IServiceCollection services, string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)` | 使用结构化验收标志规格创建并注册 `GodotAcceptance` 及其只读契约 `IAcceptanceContext`。 返回：包含验收上下文服务的原集合。 |
| 方法 | `IServiceCollection AddGodotAcceptance(IServiceCollection services, string[] arguments, params string[] additionalFlags)` | 创建并将 `GodotAcceptance` 及其只读契约 `IAcceptanceContext` 注册为单例服务， 使下游模块可通过依赖注入读取隔离状态与命令行参数。 返回：包含验收上下文服务的原集合。 |
| 方法 | `IServiceCollection AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain, bool skipAnimation)` | 为旧版本二进制调用方保留的运行时组合重载，默认启用输入桥接与暂停处理器自动装配。 返回：包含运行时模块的原集合。 |
| 方法 | `IServiceCollection AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain, bool skipAnimation, bool wireInputBridge)` | 注册调度器及统一停止的运行时模块。传入帷幕时启用转场，并自动装配暂停处理器与可选输入桥接。 返回：包含运行时模块的原集合。 |

### `GodotThemeSync` {#type-gframework-godot-host-godotthemesync}

`public static class GodotThemeSync`

将项目主题与默认字体同步到 Godot 窗口及运行期默认主题（`ThemeDB`）， 避免 `CanvasLayer`、`SubViewport` 或脱离主主题树的弹窗回退到引擎内置字体。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool ApplyDefaultThemeFallback(Theme theme)` | 将项目主题合并至 `ThemeDB.GetDefaultTheme()`，并将未覆写的默认字体槽位统一补齐为项目默认字体。 返回：主题包含有效 `Theme.DefaultFont` 并完成同步时返回 `true`；否则返回 `false`。 |
| 方法 | `bool ApplyWindowTheme(Window window, Theme theme, bool syncDefaultThemeFallback)` | 将指定主题应用到窗口，并按需同步至 Godot 运行期默认主题回退链。 返回：当同步了默认主题回退字体时返回 `true`；未启用同步或主题缺少默认字体时返回 `false`。 |

### `HostApplicationFocusChangedEventArgs` {#type-gframework-godot-host-hostapplicationfocuschangedeventargs}

`public sealed class HostApplicationFocusChangedEventArgs`

宿主应用窗口聚焦状态变更事件参数。

> 初始化聚焦状态变更事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostApplicationFocusChangedEventArgs(bool isFocused)` | 宿主应用窗口聚焦状态变更事件参数。 |
| 属性 | `bool IsFocused { get; }` | 获取应用窗口当前是否处于聚焦状态。 |

### `HostFailureEventArgs` {#type-gframework-godot-host-hostfailureeventargs}

`public sealed class HostFailureEventArgs`

包含宿主生命周期边界捕获到的未处理异常信息的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostFailureEventArgs(Exception exception)` | 包含宿主生命周期边界捕获到的未处理异常信息的事件参数。 |
| 属性 | `Exception Exception { get; }` | 获取观测到的异常实例。 |

### `HostShutdownEventArgs` {#type-gframework-godot-host-hostshutdowneventargs}

`public sealed class HostShutdownEventArgs`

包含宿主优雅关闭完成时的最终退出码信息的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostShutdownEventArgs(int exitCode)` | 包含宿主优雅关闭完成时的最终退出码信息的事件参数。 |
| 属性 | `int ExitCode { get; }` | 获取宿主优雅关闭完成时的最终退出码。 |

## `GFramework.Godot.Input` {#ns-gframework-godot-input}

### `GodotImeKeyHelper` {#type-gframework-godot-input-godotimekeyhelper}

`public static class GodotImeKeyHelper`

IME 输入法组合态与快捷键安全过滤辅助工具：防止中文/日文/韩文等输入法选词或焦点处于文本输入控件时误触发局内单键快捷键。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsPrintableUnicode(long unicode)` | 判断给定 Unicode 码点是否为可见可打印字符（排除控制字符）。 返回：属于可打印字符返回 `true`。 |
| 方法 | `bool IsTextInputOrImeActive(Viewport? viewport)` | 检查当前视口焦点是否位于文本编辑控件或系统 IME 正在组合输入。 返回：若文本控件持有焦点或 IME 正在组合输入则返回 `true`。 |
| 方法 | `bool MatchesKey(InputEventKey keyEvent, Key expected)` | 判断原生 `InputEventKey` 是否匹配目标键码（同时兼容逻辑键码、物理键码与布局标签）。 返回：匹配时返回 `true`。 |
| 方法 | `bool MatchesKey(Key keycode, Key physicalKeycode, Key expected, Key keyLabel)` | 判断给定逻辑键码、物理键码或布局标签键码中是否存在与 `expected` 匹配的键。 返回：任一有效键码匹配期望键时返回 `true`。 |
| 方法 | `bool ShouldIgnoreShortcut(Key key, bool isEcho, bool hasCtrlOrAltOrMeta, bool isTextInputFocused, bool isImeComposing)` | 判断当前按键事件是否应被全局快捷键处理器忽略（如处于 IME 组合态、按键重复或焦点位于文本输入控件且未按功能修饰键）。 返回：应忽略快捷键触发时返回 `true`。 |
| 方法 | `bool TryGetDigitRowNumber(InputEventKey keyEvent, out int digit)` | 尝试从原生 `InputEventKey` 解析主键区顶部数字行数字（`0..9`）。 返回：属于顶部数字行按键时返回 `true`。 |
| 方法 | `bool TryGetDigitRowNumber(Key keycode, Key physicalKeycode, out int digit, long unicode, Key keyLabel)` | 尝试从主键区顶部数字行键码（`Key.Key0`..`Key.Key9`）或对应 ASCII 数字码点解析数字 `0..9`， 兼容 IME 激活导致逻辑键码退化而物理键码仍有效的情形。 返回：成功解析为顶部数字行按键时返回 `true`。 |
| 方法 | `Key ResolveEffectiveKey(InputEventKey keyEvent)` | 从原生 `InputEventKey` 解析有效键码（兼容 IME 与非拉丁键盘布局）。 返回：解析得到的有效键码。 |
| 方法 | `Key ResolveEffectiveKey(Key keycode, Key physicalKeycode, Key keyLabel)` | 按 `Keycode -> PhysicalKeycode -> KeyLabel` 优先级解析有效键码，解决 IME 开启或非拉丁键盘布局下逻辑键码为 `Key.None` 导致快捷键失灵的问题。 返回：解析得到的有效键码；全部未定义时返回 `Key.None`。 |

### `GodotInputActionLabelCache` {#type-gframework-godot-input-godotinputactionlabelcache}

`public sealed class GodotInputActionLabelCache`

动作键帽标签缓存：订阅 `IInputBindingStore.BindingsChanged` 及可选 `ILocalizationService.LocaleChanged`， 在热路径以 `O(1)` 返回格式化后的主按键与全部按键提示文本，避免每帧重复解析绑定编码与拼接字符串。

> 线程安全约定：本类型非线程安全，读取、手动失效（`GodotInputActionLabelCache.Invalidate()`）、变更回调 以及 `GodotInputActionLabelCache.Dispose()` 均须在 Godot 主线程或由调用方通过外部锁串行执行。 调用 `GodotInputActionLabelCache.Dispose()` 后继续调用读取方法将抛出 `ObjectDisposedException`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotInputActionLabelCache(IInputBindingStore store, Func<InputBindingDescriptor, string>? formatter)` | 使用输入绑定存储与可选格式化委托初始化动作标签缓存。 |
| 构造函数 | `GodotInputActionLabelCache(IInputBindingStore store, ILocalizationService? localization, Func<InputBindingDescriptor, string>? formatter, Func<Key, ILocalizationService?, string>? localizedKeyFormatter)` | 使用输入绑定存储、可选本地化服务与键帽格式化钩子初始化动作标签缓存； 语言切换时自动清空缓存并递增 `GodotInputActionLabelCache.CacheVersion`。 |
| 属性 | `int CachedCount { get; }` | 获取当前缓存的主键帽条目数量。 |
| 属性 | `long CacheVersion { get; }` | 获取单调递增的缓存版本号，每次失效（绑定变更、语言切换或手动 `GodotInputActionLabelCache.Invalidate()`）后加 1。 |
| 方法 | `IReadOnlyList<string> GetAllLabels(string actionName)` | 获取指定动作所有有效绑定格式化后的键帽标签集合（自动去重并忽略空白结果，结果按动作缓存）。 返回：格式化后的键帽标签只读列表；无绑定时返回空列表。 |
| 方法 | `string GetPrimaryLabel(string actionName, string unboundFallback)` | 获取指定动作主绑定的格式化键帽标签；未绑定时返回 `unboundFallback`。 返回：格式化键帽标签。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void Invalidate()` | 手动清空缓存、递增 `GodotInputActionLabelCache.CacheVersion` 并广播 `GodotInputActionLabelCache.Invalidated` 事件。 |
| 事件 | `event EventHandler? Invalidated` | 当底层绑定或语言变更导致缓存失效清空时触发。 |

### `GodotInputBindingStore` {#type-gframework-godot-input-godotinputbindingstore}

`public sealed class GodotInputBindingStore`

提供基于 Godot `InputMap` 的输入绑定存储实现。

> 该类型把 Godot 原生 `InputEvent` / `InputMap` 适配到 `GFramework.Game.Abstractions.Input` 契约。 项目可以直接用它做受作用域保护的重绑定、差量覆盖导入导出、变更通知，以及“当前活跃设备”识别。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotInputBindingStore()` | 初始化一个基于全局 `InputMap` 的输入绑定存储。 |
| 构造函数 | `GodotInputBindingStore(InputRebindOptions? options)` | 使用可选的重绑作用域与保留键选项初始化基于全局 `InputMap` 的输入绑定存储。 |
| 属性 | `InputDeviceContext CurrentDevice { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetLogicalKey(InputBindingDescriptor? binding, out Key key)` | 仅接受能无损写回单键字段的逻辑键，避免丢失物理键或修饰符。 返回：是否能写回单键字段。 |
| 方法 | `InputActionBinding GetBindings(string actionName)` | 继承自基类或接口文档。 |
| 方法 | `InputBindingDescriptor LogicalKey(Key key)` | 从旧配置的单个逻辑键构造绑定，不需要初始化引擎。 返回：可传给重绑存储的键盘描述。 |
| 方法 | `InputBindingDraft CreateDraft()` | 基于当前 Godot `InputMap` 状态与默认基线创建一份隔离的输入绑定事务草稿， 提交时一次性同步回底层 `InputMap` 并仅触发一次 `GodotInputBindingStore.BindingsChanged`。 返回：可编辑、提交或回滚的输入绑定草稿。 |
| 方法 | `InputBindingSnapshot ExportSnapshot()` | 继承自基类或接口文档。 |
| 方法 | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | 继承自基类或接口文档。 |
| 方法 | `void ApplyDraft(InputBindingDraft draft)` | 将输入绑定草稿的当前快照原子同步回底层 `InputMap`。 |
| 方法 | `void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | 继承自基类或接口文档。 |
| 方法 | `void ImportSnapshot(InputBindingSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `void MergeSnapshot(InputBindingSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `void ResetAction(string actionName)` | 继承自基类或接口文档。 |
| 方法 | `void ResetAll()` | 继承自基类或接口文档。 |
| 方法 | `void SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 继承自基类或接口文档。 |
| 方法 | `void UpdateDeviceFromInput(InputEvent inputEvent)` | 使用 Godot 原生输入事件更新当前活跃设备上下文。 |
| 事件 | `event EventHandler? BindingsChanged` | 继承自基类或接口文档。 |

### `GodotInputRebindOptions` {#type-gframework-godot-input-godotinputrebindoptions}

`public sealed class GodotInputRebindOptions`

Godot 输入绑定存储的重绑作用域、保留键与动作互斥策略配置（继承 `InputRebindOptions`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotInputRebindOptions()` | — |

### `GodotKeyFormatting` {#type-gframework-godot-input-godotkeyformatting}

`public static class GodotKeyFormatting`

Godot 键盘按键键帽标签格式化与常用保留/修饰键分类辅助工具。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsModifierKey(Key key)` | 判断指定键码是否为纯修饰键或锁定键（通常不允许单独作为动作主键）。 返回：是修饰键或锁定键时返回 `true`。 |
| 方法 | `bool IsStandardSystemKey(Key key)` | 判断指定键码是否为常见的系统保留键（如未定义、Escape、Meta、锁键、Print/Pause/Menu）。 返回：属于标准系统保留键时返回 `true`。 |
| 方法 | `string FormatKey(Key key, string unboundText)` | 将 Godot 逻辑键码格式化为清晰紧凑的键帽展示文本。 返回：适合展示在设置列表或局内快捷键提示中的键帽标签。 |
| 方法 | `string FormatKeyCombo(Key key, KeyModifierMask modifiers, string unboundText)` | 将键码与修饰键掩码组合格式化为快捷键展示文本（如 `"Ctrl+Shift+S"`）。 返回：格式化后的组合键标签。 |
| 方法 | `string FormatMouseButton(MouseButton button, string unboundText)` | 将 Godot 鼠标按键枚举格式化为紧凑提示标签（如 `LMB`、`RMB`、`MMB`）。 返回：鼠标按键标签。 |

### `InputBindingStoreExportExtensions` {#type-gframework-godot-input-inputbindingstoreexportextensions}

`public static class InputBindingStoreExportExtensions`

为 `IInputBindingStore`（包含 `GodotInputBindingStore`）与 `InputBindingSnapshot` 提供确定性、脱敏与零反射（NativeAOT 兼容）的 JSON 导出扩展。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string ExportSanitizedJson(IInputBindingStore store, bool indented, IReadOnlySet<string>? allowedActions)` | 从输入绑定存储导出经过排序、长度截断与控制字符净化的确定性 JSON 文本，适合诊断包与支持工单附带。 返回：脱敏后的 UTF-8 JSON 字符串。 |
| 方法 | `string ExportSanitizedJson(InputBindingSnapshot snapshot, bool indented, IReadOnlySet<string>? allowedActions)` | 将输入绑定快照序列化为经过排序、控制字符净化与上限裁剪的确定性 JSON 文本（零反射，兼容 NativeAOT）。 返回：脱敏后的 JSON 字符串。 |

## `GFramework.Godot.Localization` {#ns-gframework-godot-localization}

### `GodotLocalizationOptions` {#type-gframework-godot-localization-godotlocalizationoptions}

`public sealed class GodotLocalizationOptions`

配置 `GodotLocalizationService` 的默认语言、可用语言、映射表、区域文化解析与缺失键回退策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLocalizationOptions()` | — |
| 属性 | `Action<string>? OnMissingOrInvalidKey { get; init; }` | 获取或设置缺失或格式非法键被触发时的可选通知回调。 |
| 属性 | `Func<string, CultureInfo>? ResolveCulture { get; init; }` | 获取或设置可选的区域文化解析器；未配置时自动将 `zh_CN`/`en` 及下划线 locale 映射为对应 `CultureInfo`。 |
| 属性 | `IReadOnlyList<string>? AvailableLocales { get; init; }` | 获取或设置显式声明的可用 Godot locale 列表；为空时优先从 `GodotLocalizationOptions.LocalizationMap` 推导，否则包含默认 locale。 |
| 属性 | `LocalizationMap? LocalizationMap { get; init; }` | 获取或设置可选的 `GodotLocalizationOptions.LocalizationMap`；配置后用于将显示名与别名规范化为标准 Godot locale。 |
| 属性 | `string DefaultLocale { get; init; }` | 获取或设置默认 Godot locale 标识，默认 `"en"`。 |
| 属性 | `string? AuthoredKeyPrefix { get; init; }` | 获取或设置可选的受控本地化键前缀（例如 `"l10n."`）； 当翻译结果与带该前缀的原键完全相同时视为缺失键并触发回退与告警。 |
| 属性 | `string? MissingKeyFallbackKey { get; init; }` | 获取或设置缺失或格式化失败时查询的回退文案键（例如 `"l10n.ui.common.unavailable_text"`）。 |

### `GodotLocalizationService` {#type-gframework-godot-localization-godotlocalizationservice}

`public sealed class GodotLocalizationService`

统一的 Godot 运行期本地化服务：实现 `ILocalizationService`，负责 locale 规范化、 同步 `TranslationServer`、维护格式化 `CultureInfo`、广播 `GodotLocalizationService.LocaleChanged` 事件并递归解析 `LocalizedMessage`、单复数键与复合格式化参数。

> 同一进程内若使用默认的全局 `GodotTranslationServerBackend.Instance`，应仅由单一应用级服务实例控制语言同步； 需要多套独立语言上下文时请注入隔离的 `IGodotTranslationBackend` 实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLocalizationService(GodotLocalizationOptions? options, IGodotTranslationBackend? backend, ILogger<GodotLocalizationService>? logger)` | 初始化 Godot 运行期本地化服务。 |
| 属性 | `CultureInfo CurrentCulture { get; }` | 继承自基类或接口文档。 |
| 属性 | `IReadOnlyList<string> AvailableLocales { get; }` | 继承自基类或接口文档。 |
| 属性 | `string CurrentLocale { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool SetLocale(string? locale)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGet(string key, out string text)` | 继承自基类或接口文档。 |
| 方法 | `ILocalizationFormatter? GetFormatter(string name)` | 继承自基类或接口文档。 |
| 方法 | `string Get(LocalizedMessage? message)` | 继承自基类或接口文档。 |
| 方法 | `string Get(string? key, params object?[] arguments)` | 继承自基类或接口文档。 |
| 方法 | `string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments)` | 继承自基类或接口文档。 |
| 方法 | `string GetPluralFromKeys(string singularKey, string pluralKey, long count, params object?[] arguments)` | 从两个独立的翻译键中选取单数或复数形式，再按当前区域文化解析并格式化文本。 返回：所选键的翻译结果。只有一个非空键时使用该键，两个键均为空时返回空字符串。 |
| 方法 | `string NormalizeLocale(string? locale)` | 继承自基类或接口文档。 |
| 方法 | `void RegisterFormatter(string name, ILocalizationFormatter formatter)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<LocaleChangedEventArgs>? LocaleChanged` | 继承自基类或接口文档。 |

### `GodotLocalizedControlBinder` {#type-gframework-godot-localization-godotlocalizedcontrolbinder}

`public sealed class GodotLocalizedControlBinder`

将 Godot UI 控件（`Label`、`Button`、`RichTextLabel` 等） 或任意文本应用目标绑定到本地化键或 `LocalizedMessage`， 在语言切换（`ILocalizationService.LocaleChanged`）时自动刷新并在控件失效或离树时清理绑定。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLocalizedControlBinder(ILocalizationService localization)` | 使用指定本地化服务初始化控件本地化绑定器并订阅语言变更事件。 |
| 属性 | `int BindingCount { get; }` | 获取当前仍在追踪中的绑定条目数量。 |
| 方法 | `bool Unbind(object target)` | 解除指定目标对象的本地化绑定。 返回：存在并成功移除时返回 `true`；否则返回 `false`。 |
| 方法 | `int RefreshAll()` | 按注册顺序刷新全部存活绑定，并自动摘除已失效的目标条目。 返回：本次成功刷新文本的存活绑定数量。 |
| 方法 | `void BindButton(Button button, Func<LocalizedMessage> messageProvider)` | 将 `Button` 绑定到结构化本地化消息并在离树时自动解绑。 |
| 方法 | `void BindButton(Button button, string key, Func<object?[]>? argumentsProvider)` | 将 `Button` 绑定到本地化键并在离树时自动解绑。 |
| 方法 | `void BindControl(Control control, string key, Func<object?[]>? argumentsProvider)` | 按具体控件类型将受支持的 Godot 控件（`Label`、`Button`、 `RichTextLabel` 或 `LinkButton`）绑定到本地化键。 |
| 方法 | `void BindCustom(object target, string key, Action<string> applyText, Func<object?[]>? argumentsProvider, Func<bool>? isAlive)` | 将任意目标对象绑定到指定本地化键与文本写入委托，并立即应用一次当前语言文本。 |
| 方法 | `void BindLabel(Label label, Func<LocalizedMessage> messageProvider)` | 将 `Label` 绑定到结构化本地化消息并在离树时自动解绑。 |
| 方法 | `void BindLabel(Label label, string key, Func<object?[]>? argumentsProvider)` | 将 `Label` 绑定到本地化键并在离树时自动解绑。 |
| 方法 | `void BindMessage(object target, Func<LocalizedMessage> messageProvider, Action<string> applyText, Func<bool>? isAlive)` | 将任意目标对象绑定到动态 `LocalizedMessage` 提供器，并立即应用一次当前语言文本。 |
| 方法 | `void BindRichTextLabel(RichTextLabel label, Func<LocalizedMessage> messageProvider)` | 将 `RichTextLabel` 绑定到结构化本地化消息并在离树时自动解绑。 |
| 方法 | `void BindRichTextLabel(RichTextLabel label, string key, Func<object?[]>? argumentsProvider)` | 将 `RichTextLabel` 绑定到本地化键并在离树时自动解绑。 |
| 方法 | `void Clear()` | 清空所有已注册的控件本地化绑定。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

### `GodotTranslationServerBackend` {#type-gframework-godot-localization-godottranslationserverbackend}

`public sealed class GodotTranslationServerBackend`

基于 Godot 原生 `TranslationServer` 的默认翻译后端实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `GodotTranslationServerBackend Instance { get; }` | 获取无状态的默认单例实例。 |
| 方法 | `string GetLocale()` | 继承自基类或接口文档。 |
| 方法 | `string Translate(string key)` | 继承自基类或接口文档。 |
| 方法 | `string TranslatePlural(string singularKey, string pluralKey, int count)` | 继承自基类或接口文档。 |
| 方法 | `void SetLocale(string locale)` | 继承自基类或接口文档。 |

### `IGodotTranslationBackend` {#type-gframework-godot-localization-igodottranslationbackend}

`public interface IGodotTranslationBackend`

抽象 `GodotLocalizationService` 依赖的最小翻译服务后端， 以便在无原生 Godot 引擎的单元测试中验证语言切换、单复数解析、格式化与缺失键回退逻辑。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string GetLocale()` | 获取底层翻译服务器当前生效的 locale 标识。 返回：当前 locale 标识。 |
| 方法 | `string Translate(string key)` | 根据本地化键查询当前语言对应的翻译文本模板。 返回：翻译后的文本；未命中时通常返回原键。 |
| 方法 | `string TranslatePlural(string singularKey, string pluralKey, int count)` | 根据单数键、复数键与数量查询底层翻译服务器的单复数翻译文本模板。 返回：翻译后的文本；若底层未注册复数条目则通常返回原键。 |
| 方法 | `void SetLocale(string locale)` | 设置底层翻译服务器的活动 locale 标识。 |

## `GFramework.Godot.Logging` {#ns-gframework-godot-logging}

### `GodotLog` {#type-gframework-godot-logging-godotlog}

`public static class GodotLog`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ILoggerProvider Provider { get; }` | — |
| 属性 | `string? ConfigurationPath { get; }` | — |
| 方法 | `ILogger CreateLogger(string category)` | — |
| 方法 | `ILogger CreateLogger<T>()` | — |
| 方法 | `void Configure(Action<GodotLoggerOptions> configure)` | — |
| 方法 | `void Shutdown()` | — |

### `GodotLogAppender` {#type-gframework-godot-logging-godotlogappender}

`public sealed class GodotLogAppender`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLogAppender()` | — |
| 构造函数 | `GodotLogAppender(GodotLoggerOptions options)` | — |
| 方法 | `void Append(LogEntry entry)` | — |
| 方法 | `void Dispose()` | — |
| 方法 | `void Flush()` | — |

### `GodotLoggerMode` {#type-gframework-godot-logging-godotloggermode}

`public enum GodotLoggerMode`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Debug` | — |
| 字段 | `Release` | — |

### `GodotLoggerOptions` {#type-gframework-godot-logging-godotloggeroptions}

`public sealed class GodotLoggerOptions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLoggerOptions()` | — |
| 属性 | `Dictionary<LogLevel, string> Colors { get; set; }` | — |
| 属性 | `GodotLoggerMode Mode { get; set; }` | — |
| 属性 | `LogLevel DebugMinLevel { get; set; }` | — |
| 属性 | `LogLevel ReleaseMinLevel { get; set; }` | — |
| 属性 | `string DebugOutputTemplate { get; set; }` | — |
| 属性 | `string ReleaseOutputTemplate { get; set; }` | — |
| 方法 | `GodotLoggerOptions ForMinimumLevel(LogLevel minLevel)` | — |
| 方法 | `string GetColor(LogLevel level)` | — |

### `GodotLogProvider` {#type-gframework-godot-logging-godotlogprovider}

`public sealed class GodotLogProvider`

标准 Microsoft.Extensions.Logging provider，把标准日志调用渲染到 Godot 输出 API。

> provider 按类别缓存 `ILogger` 实例；每条日志先经过 `GodotLoggerSettings` 的类别级别（精确匹配、点号前缀匹配、默认级别合并取严）门禁，再由共享的 `GodotLogAppender` 按当前模式（Debug/Release）、模板与颜色渲染， 通过 GD.PrintRich/GD.Print/GD.PushError/GD.PushWarning 输出。
> 宿主通过 `LoggerFactory.Create(builder => builder.AddProvider(provider))` 挂接； 非依赖注入宿主可直接调用 `GodotLogProvider.CreateLogger(string)`。注意：宿主工厂自身的过滤规则 （例如默认 Information 下限）叠加在本 provider 的类别门禁之上。
> 生命周期：provider 由标准 `ILoggerFactory` 拥有并在工厂释放时调用 `GodotLogProvider.Dispose()`。释放后不再创建新记录器；已存在的记录器实例继续以最后一次发布的 设置快照输出，因此共享宿主在关闭时不会因为残余日志调用而抛出异常。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLogProvider()` | — |
| 构造函数 | `GodotLogProvider(GodotLoggerOptions options)` | — |
| 属性 | `LogLevel MinLevel { get; set; }` | — |
| 方法 | `ILogger CreateLogger(string categoryName)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | — |

## `GFramework.Godot.Pause` {#ns-gframework-godot-pause}

### `GodotPauseHandler` {#type-gframework-godot-pause-godotpausehandler}

`public class GodotPauseHandler`

Godot 引擎的暂停处理器，响应暂停栈状态变化并控制 `SceneTree.Paused`， 同时支持通过 `GodotPauseHandler.BindGroup(PauseGroup, Node, ProcessModeEnum, ProcessModeEnum?, bool)` 将任意 `PauseGroup` 映射到特定 `Node` 的 `Node.ProcessMode`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotPauseHandler(SceneTree tree)` | 创建 Godot 暂停处理器。 |
| 构造函数 | `GodotPauseHandler(SceneTree tree, ILogger<GodotPauseHandler>? logger)` | Godot 引擎的暂停处理器，响应暂停栈状态变化并控制 `SceneTree.Paused`， 同时支持通过 `GodotPauseHandler.BindGroup(PauseGroup, Node, ProcessModeEnum, ProcessModeEnum?, bool)` 将任意 `PauseGroup` 映射到特定 `Node` 的 `Node.ProcessMode`。 |
| 属性 | `int Priority { get; }` | 处理器优先级 |
| 方法 | `bool UnbindGroup(PauseGroup group, Node node)` | 解除指定节点在目标暂停组上的绑定。 返回：成功找到并解除返回 `true`。 |
| 方法 | `IDisposable BindGroup(PauseGroup group, Node node, Node.ProcessModeEnum pausedMode, Node.ProcessModeEnum? resumedMode, bool currentlyPaused)` | 将指定节点绑定到目标暂停组；当该组进入暂停态时将节点切换至 `pausedMode`，恢复时还原至 `resumedMode`。 返回：用于解除该组绑定的句柄。 |
| 方法 | `void OnPauseStateChanged(PauseGroup group, bool isPaused)` | 当暂停状态变化时调用 |
| 方法 | `void UnbindAll()` | 清除所有暂停组节点绑定。 |

## `GFramework.Godot.Pool` {#ns-gframework-godot-pool}

### `AbstractNodePoolSystem<TKey, TNode>` {#type-gframework-godot-pool-abstractnodepoolsystem-2}

`public abstract class AbstractNodePoolSystem<TKey, TNode>`

抽象节点对象池系统，用于管理Godot节点类型的对象池

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AbstractNodePoolSystem()` | — |
| 方法 | `PackedScene LoadScene(TKey key)` | 加载场景的抽象方法 返回：加载的PackedScene对象 |
| 方法 | `TNode Create(TKey key)` | 创建新节点实例的重写方法 返回：创建的新节点实例 |

### `IPoolableNode` {#type-gframework-godot-pool-ipoolablenode}

`public interface IPoolableNode`

可池化节点接口，继承自IPoolableObject接口 用于定义可以被对象池管理的Godot节点类型

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Node AsNode()` | 将当前对象转换为Node类型 返回：返回当前对象对应的Node实例 |

## `GFramework.Godot.Rendering` {#ns-gframework-godot-rendering}

### `GodotMsaaProbe` {#type-gframework-godot-rendering-godotmsaaprobe}

`public static class GodotMsaaProbe`

MSAA 抗锯齿等级兼容性探针与安全回退工具：根据渲染后端（如 `gl_compatibility` 与 `forward_plus`）及无头模式 推导安全可用的 `Msaa` 等级，避免不兼容驱动上离屏帧缓冲报错或黑屏。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ValueTuple<Viewport.Msaa, Viewport.Msaa> ApplySafeMsaa(Viewport viewport, Viewport.Msaa requested2D, Viewport.Msaa requested3D)` | 检测当前运行环境的渲染后端并安全应用 MSAA 等级到目标视口。 返回：实际应用后的 (2D, 3D) MSAA 等级。 |
| 方法 | `Viewport.Msaa ResolveSafeMsaa(Viewport.Msaa requested, string? renderingMethod, bool isHeadless)` | 根据请求的 MSAA 等级、渲染后端名称与无头模式推导安全回退后的 MSAA 等级（纯托管静态方法，便于单元测试）。 返回：安全可用的 MSAA 等级。 |

### `GodotShaderPrewarmer` {#type-gframework-godot-rendering-godotshaderprewarmer}

`public class GodotShaderPrewarmer`

着色器管线预热节点：在加载画面期间将一组 `ShaderMaterial` 分批挂载到极小不可见离屏四边形上绘制若干帧， 提前触发 GPU 着色器编译，消除首战首次触发特效时的卡顿尖峰。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotShaderPrewarmer()` | — |
| 属性 | `bool IsRunning { get; }` | 获取当前预热是否正在进行。 |
| 属性 | `int CompletedCount { get; }` | 获取已完成预热的材质数量。 |
| 属性 | `int TotalCount { get; }` | 获取本次预热队列的材质总数。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void StartPrewarm(IEnumerable<Material> materials, int framesPerMaterial)` | 启动一批材质的逐帧 GPU 预热。 |
| 事件 | `event EventHandler<ShaderPrewarmProgressEventArgs>? ProgressChanged` | 当单个材质完成预热时触发。 |
| 事件 | `event EventHandler? PrewarmCompleted` | 当队列内全部材质完成预热时触发。 |

### `GodotShaderPrewarmer.GodotInternal` {#type-gframework-godot-rendering-godotshaderprewarmer-godotinternal}

`protected static class GodotShaderPrewarmer.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotShaderPrewarmer.MethodName` {#type-gframework-godot-rendering-godotshaderprewarmer-methodname}

`public class GodotShaderPrewarmer.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName AdvancePrewarmStepDeferred` | — |
| 字段 | `static readonly StringName AttachQuadDeferred` | — |
| 字段 | `static readonly StringName EnsurePostDrawSubscribed` | — |
| 字段 | `static readonly StringName EnsureQuadAndApplyCurrentMaterial` | — |
| 字段 | `static readonly StringName OnFramePostDraw` | — |
| 字段 | `static readonly StringName StopPrewarmSubscription` | — |

### `GodotShaderPrewarmer.PropertyName` {#type-gframework-godot-rendering-godotshaderprewarmer-propertyname}

`public class GodotShaderPrewarmer.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _currentIndex` | — |
| 字段 | `static readonly StringName _framesOnCurrent` | — |
| 字段 | `static readonly StringName _framesPerMaterial` | — |
| 字段 | `static readonly StringName _quad` | — |
| 字段 | `static readonly StringName _quadAttachScheduled` | — |
| 字段 | `static readonly StringName _running` | — |
| 字段 | `static readonly StringName _stepScheduled` | — |
| 字段 | `static readonly StringName _subscribedPostDraw` | — |
| 字段 | `static readonly StringName CompletedCount` | — |
| 字段 | `static readonly StringName IsRunning` | — |
| 字段 | `static readonly StringName TotalCount` | — |

### `GodotShaderPrewarmer.SignalName` {#type-gframework-godot-rendering-godotshaderprewarmer-signalname}

`public class GodotShaderPrewarmer.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotSubViewportResolution` {#type-gframework-godot-rendering-godotsubviewportresolution}

`public static class GodotSubViewportResolution`

为手动管理渲染大小的 `SubViewport` 同步逻辑坐标和渲染像素尺寸。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void Sync(Control host, SubViewport? viewport, int minPixels, int maxPixels)` | 按宿主控件的布局大小和所在视口的拉伸比例同步子视口分辨率。 |

### `ShaderPrewarmProgressEventArgs` {#type-gframework-godot-rendering-shaderprewarmprogresseventargs}

`public sealed class ShaderPrewarmProgressEventArgs`

着色器管线预热进度变更事件参数。

> 初始化着色器预热进度事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ShaderPrewarmProgressEventArgs(int completed, int total)` | 着色器管线预热进度变更事件参数。 |
| 属性 | `int Completed { get; }` | 获取已完成预热的材质数量。 |
| 属性 | `int Total { get; }` | 获取本次预热队列的材质总数。 |

### `SubViewportBakeGate` {#type-gframework-godot-rendering-subviewportbakegate}

`public sealed class SubViewportBakeGate`

纯托管离屏 `SubViewport` 烘焙帧门控状态机： 在触发一次烘焙请求后连续允许指定预热帧渲染，随后自动转入就绪/休眠状态，避免静态子视口每帧重复重绘。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SubViewportBakeGate(int requiredFrames)` | 初始化子视口烘焙门控。 |
| 属性 | `bool IsReady { get; }` | 获取本次烘焙是否已渲染足够帧并进入就绪态。 |
| 属性 | `bool ShouldRenderThisFrame { get; }` | 获取当前帧是否仍需要触发子视口渲染。 |
| 属性 | `int RemainingFrames { get; }` | 获取当前剩余待烘焙帧数。 |
| 方法 | `bool OnFrameRendered()` | 在每次渲染帧推进后调用，递减剩余帧数并在归零时标记就绪。 返回：若本帧刚完成烘焙转入就绪态返回 `true`。 |
| 方法 | `void ApplyTo(SubViewport viewport)` | 将门控状态直接同步到指定 `SubViewport` 的更新模式。 |
| 方法 | `void RequestBake(int? framesOverride)` | 请求重新烘焙子视口（清除就绪状态并重置剩余帧数）。 |
| 方法 | `void Reset()` | 重置门控回未烘焙状态。 |

### `ThrottledSubViewportController` {#type-gframework-godot-rendering-throttledsubviewportcontroller}

`public sealed class ThrottledSubViewportController`

纯托管节流 `SubViewport` 刷新控制器：以目标刷新率（如 15/30 Hz）与按需脏标控制子视口重绘频率， 在不可见或暂停时自动停止刷新，并支持闲置/暂停时切换子节点 `Node.ProcessMode` 与进程级活跃子视口计数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ThrottledSubViewportController(double targetFps)` | 以目标刷新率初始化节流子视口控制器。 |
| 属性 | `bool IsCountedActive { get; }` | 获取当前控制器是否已计入 `ThrottledSubViewportController.ActiveViewportCount`。 |
| 属性 | `bool IsPaused { get; set; }` | 获取或设置是否暂停子视口刷新（例如所在面板隐藏或窗口失焦时）；设为 `true` 时自动递减活跃子视口计数。 |
| 属性 | `bool ToggleChildrenProcessModeWhenIdle { get; set; }` | 获取或设置在子视口处于闲置非渲染帧或暂停状态时是否自动将子节点 `Node.ProcessMode` 切换为 `ProcessModeEnum.Disabled`（默认 `false`）。 |
| 属性 | `double TargetIntervalSeconds { get; }` | 获取当前目标刷新间隔（秒）。 |
| 属性 | `int ActiveViewportCount { get; }` | 获取当前进程中处于活跃（非暂停且未释放）状态的节流子视口总数。 |
| 属性 | `Node.ProcessModeEnum ActiveChildProcessMode { get; set; }` | 获取或设置子视口处于活跃刷新帧时为子节点恢复的 `ProcessModeEnum`（默认 `ProcessModeEnum.Inherit`）。 |
| 属性 | `Node.ProcessModeEnum? LastAppliedChildProcessMode { get; }` | 获取最近一次应用到子视口子节点的 `ProcessModeEnum`；尚未切换时为 `null`。 |
| 方法 | `bool Step(double deltaSeconds)` | 按帧时间推进节流计时器并返回本帧是否应刷新子视口。 返回：需要刷新时返回 `true`。 |
| 方法 | `bool UpdateViewport(SubViewport viewport, double deltaSeconds)` | 推进一步并同步更新指定 `SubViewport` 的 `SubViewport.RenderTargetUpdateMode`、 活跃子视口计数与可选子节点 `Node.ProcessMode`。 返回：本帧触发了刷新返回 `true`。 |
| 方法 | `Node.ProcessModeEnum ResolveChildProcessMode(bool shouldRender, bool isPaused, bool toggleChildrenWhenIdle, Node.ProcessModeEnum activeMode)` | 根据当前帧是否渲染、是否暂停以及子节点处理模式开关计算目标 `ProcessModeEnum`（纯托管静态方法，便于单元测试）。 返回：应当应用到子节点的处理模式。 |
| 方法 | `void Dispose()` | 释放控制器占用的活跃子视口计数。 |
| 方法 | `void MarkDirty()` | 标记内容已变化，强制在下次非暂停帧立即触发一次刷新。 |
| 方法 | `void SetTargetFps(double targetFps)` | 更新目标刷新帧率（Hz）。 |
| 方法 | `void SetViewportActive(bool active)` | 显式更新当前控制器的活跃子视口计数状态（幂等操作，供外部生命周期管理或无头单元测试调用）。 |

## `GFramework.Godot.Scene` {#ns-gframework-godot-scene}

### `ControlSceneBehavior` {#type-gframework-godot-scene-controlscenebehavior}

`public sealed class ControlSceneBehavior`

Control 场景行为类，用于管理 UI 场景节点的生命周期。 适用于基于 Control 的 UI 场景元素。

> 初始化 ControlSceneBehavior 实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ControlSceneBehavior(Control owner, string key)` | Control 场景行为类，用于管理 UI 场景节点的生命周期。 适用于基于 Control 的 UI 场景元素。 |

### `GenericSceneBehavior` {#type-gframework-godot-scene-genericscenebehavior}

`public sealed class GenericSceneBehavior`

通用场景行为类，用于管理任意 Node 类型场景节点的生命周期。 当场景节点不属于 Node2D、Node3D 或 Control 时使用此类。

> 初始化 GenericSceneBehavior 实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GenericSceneBehavior(Node owner, string key)` | 通用场景行为类，用于管理任意 Node 类型场景节点的生命周期。 当场景节点不属于 Node2D、Node3D 或 Control 时使用此类。 |

### `GodotSceneFactory` {#type-gframework-godot-scene-godotscenefactory}

`public sealed class GodotSceneFactory`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSceneFactory(IGodotSceneRegistry registry, ILogger<GodotSceneFactory>? logger)` | — |
| 构造函数 | `GodotSceneFactory(ILogger<GodotSceneFactory>? logger)` | 初始化一个拥有独立默认 `GodotSceneRegistry` 的场景工厂， 适用于仅调用 `GodotSceneFactory.Create<T>(PackedScene, string, Action<TMethod>)` 辅助方法的宿主工厂。 |
| 方法 | `ISceneBehavior Create(string sceneKey)` | 继承自基类或接口文档。 |
| 方法 | `ISceneBehavior Create<TNode>(PackedScene scene, string sceneKey, Action<TNode> bind)` | — |

### `GodotSceneRegistry` {#type-gframework-godot-scene-godotsceneregistry}

`public class GodotSceneRegistry`

Godot 场景注册表，使用字符串键保存 `PackedScene` 资源， 并可选关联强类型根节点绑定回调以供 `GodotSceneFactory` 在挂载前校验与注入依赖。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSceneRegistry()` | Godot 场景注册表，使用字符串键保存 `PackedScene` 资源， 并可选关联强类型根节点绑定回调以供 `GodotSceneFactory` 在挂载前校验与注入依赖。 |
| 方法 | `bool Unregister(string key)` | 从注册表中注销指定场景键，并同步清理关联的强类型根节点绑定回调以释放场景与闭包引用。 返回：成功移除注册项时返回 `true`；否则返回 `false`。 |
| 方法 | `GodotSceneRegistry RegisterGodotScene<TNode>(string sceneKey, PackedScene scene, Action<TNode>? bind)` | 注册一个期望根节点类型为 `TNode` 的 Godot 场景资源与可选挂载前绑定回调。 返回：当前注册表实例，支持链式调用。 |
| 方法 | `IRegistry<string, PackedScene> Registry(string key, PackedScene value)` | 继承自基类或接口文档。 |

### `GodotSceneTransitionCurtain` {#type-gframework-godot-scene-godotscenetransitioncurtain}

`public abstract class GodotSceneTransitionCurtain`

标准转场遮罩。子类提供遮罩控件、进度渲染和可选提示内容。

> 在 Godot 主线程串行调用。子类在入树后初始化控件，成功闭幕后须揭幕；离树时调用基类清理。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSceneTransitionCurtain()` | 初始化标准转场遮罩，默认启用 `ProcessModeEnum.Always` 以保证场景树暂停期间仍可安全过渡。 |
| 属性 | `bool IsTransitionActive { get; }` | 获取转场遮罩当前是否处于活动锁输入窗口中。 |
| 属性 | `bool ReducedMotion { get; }` | 是否启用无障碍减少动态模式；启用时直接跳至起止进度而跳过补间动画与提示停留。 |
| 属性 | `Control Curtain { get; }` | 拦截输入的全屏控件。 |
| 属性 | `Control? TipLayer { get; }` | 可选的提示卡片。 |
| 属性 | `double CloseSeconds { get; }` | 闭幕时间。 |
| 属性 | `double HoldSeconds { get; }` | 提示可跳过停留时间。 |
| 属性 | `double OpenSeconds { get; }` | 开幕时间。 |
| 属性 | `string? ShaderProgressParameter { get; }` | 可选的着色器进度参数名；非空且 `GodotSceneTransitionCurtain.Curtain` 挂载 `ShaderMaterial` 时由默认 `GodotSceneTransitionCurtain.SetProgress(float)` 自动写入。 |
| 方法 | `bool PrepareTransition()` | 准备下一次遮罩，返回是否展示提示。 返回：本次是否启用提示层。 |
| 方法 | `Task CloseAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task OpenAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _ShortcutInput(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _UnhandledInput(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _UnhandledKeyInput(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void HideImmediately()` | 停止动画、解除输入拦截，并在先前处于活动转场窗口时触发 `GodotSceneTransitionCurtain.OnTransitionEnd()`。 |
| 方法 | `void OnTransitionBegin()` | 转场开始进入遮罩拦截窗口时触发；默认主动释放当前视口 GUI 焦点，防止转场期间按钮或输入框被键盘误触发。 |
| 方法 | `void OnTransitionEnd()` | 转场退出遮罩拦截窗口（正常揭幕完成、异常中止或节点离树）时成对触发，供子类恢复自定义表现状态。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SetProgress(float progress)` | 更新遮罩进度，0 表示透明，1 表示完全遮挡。 |
| 方法 | `void ShowPreview(bool showTip)` | 在静止满幕状态下展示转场与可选提示层（供自动化截图或视觉检查使用，不启动过渡动画）。 |

### `GodotSceneTransitionCurtain.GodotInternal` {#type-gframework-godot-scene-godotscenetransitioncurtain-godotinternal}

`protected static class GodotSceneTransitionCurtain.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotSceneTransitionCurtain.MethodName` {#type-gframework-godot-scene-godotscenetransitioncurtain-methodname}

`public class GodotSceneTransitionCurtain.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _ShortcutInput` | — |
| 字段 | `static readonly StringName _UnhandledInput` | — |
| 字段 | `static readonly StringName _UnhandledKeyInput` | — |
| 字段 | `static readonly StringName HideImmediately` | — |
| 字段 | `static readonly StringName OnTransitionBegin` | — |
| 字段 | `static readonly StringName OnTransitionEnd` | — |
| 字段 | `static readonly StringName PrepareTransition` | — |
| 字段 | `static readonly StringName ResolveShaderProgressParameterName` | — |
| 字段 | `static readonly StringName SetAlpha` | — |
| 字段 | `static readonly StringName SetProgress` | — |
| 字段 | `static readonly StringName ShowPreview` | — |

### `GodotSceneTransitionCurtain.PropertyName` {#type-gframework-godot-scene-godotscenetransitioncurtain-propertyname}

`public class GodotSceneTransitionCurtain.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _active` | — |
| 字段 | `static readonly StringName _cachedShaderProgressParameter` | — |
| 字段 | `static readonly StringName _cachedShaderProgressParameterName` | — |
| 字段 | `static readonly StringName _showTip` | — |
| 字段 | `static readonly StringName _skip` | — |
| 字段 | `static readonly StringName CloseSeconds` | — |
| 字段 | `static readonly StringName Curtain` | — |
| 字段 | `static readonly StringName HoldSeconds` | — |
| 字段 | `static readonly StringName IsTransitionActive` | — |
| 字段 | `static readonly StringName OpenSeconds` | — |
| 字段 | `static readonly StringName ReducedMotion` | — |
| 字段 | `static readonly StringName ShaderProgressParameter` | — |
| 字段 | `static readonly StringName TipLayer` | — |

### `GodotSceneTransitionCurtain.SignalName` {#type-gframework-godot-scene-godotscenetransitioncurtain-signalname}

`public class GodotSceneTransitionCurtain.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotSplashOverlay` {#type-gframework-godot-scene-godotsplashoverlay}

`public class GodotSplashOverlay`

通用全屏启动开屏覆盖层：在独立高优先级 `CanvasLayer` 上串行播放多张自定义幻灯片， 统一处理全屏底色防闪烁遮盖、输入隔离与任意键跳过、无障碍降级、冒烟直通及静帧截图预览。

> 所有公开成员均须在 Godot 主线程调用。启动阶段可在挂载主菜单前先调用 `GodotSplashOverlay.CoverWithBackground(Color)` 避免底层界面闪露一帧，待宿主就绪后再调用 `GodotSplashOverlay.PlayAsync(IReadOnlyList<GodotSplashSlide>, SplashPlaybackOptions, Action, CancellationToken)` 顺序播放并在最终遮罩淡出前释放输入拦截。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSplashOverlay()` | — |
| 属性 | `bool IsPlaying { get; }` | 获取一个值，指示当前是否正在播放开屏序列（包含最终底色淡出阶段）。 |
| 方法 | `Task PlayAsync(IReadOnlyList<GodotSplashSlide> slides, SplashPlaybackOptions? options, Action? onRevealStarting, CancellationToken cancellationToken)` | 按顺序异步播放指定的开屏幻灯片序列，并在结束后平滑淡出底层遮罩。 返回：完整序列与底色揭幕结束后的异步任务。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void CoverWithBackground(Color backgroundColor)` | 在主菜单或其他底层界面挂载前立即以纯色遮盖全屏并阻断输入，防止冷启动首帧闪烁。 |
| 方法 | `void HideImmediately()` | 立即停止当前播放、释放临时幻灯片节点并隐藏遮罩与提示，恢复底层界面输入。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void ShowPreviewSlide(IReadOnlyList<GodotSplashSlide> slides, int slideIndex, SplashPlaybackOptions? options, float normalizedHoldProgress)` | 同步挂载并展示指定索引幻灯片在停留期的静止画面，供无头或隔离虚拟显示截图验收使用。 |
| 字段 | `const int DefaultLayer` | 覆盖层的默认渲染层级，位于常规 UI 与场景转场帷幕之上。 |

### `GodotSplashOverlay.GodotInternal` {#type-gframework-godot-scene-godotsplashoverlay-godotinternal}

`protected static class GodotSplashOverlay.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotSplashOverlay.MethodName` {#type-gframework-godot-scene-godotsplashoverlay-methodname}

`public class GodotSplashOverlay.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName CoverWithBackground` | — |
| 字段 | `static readonly StringName DetachActiveSlide` | — |
| 字段 | `static readonly StringName EnsureVisualTree` | — |
| 字段 | `static readonly StringName HandleActiveInput` | — |
| 字段 | `static readonly StringName HideImmediately` | — |
| 字段 | `static readonly StringName HideSkipHint` | — |
| 字段 | `static readonly StringName ResetBackdropVisuals` | — |
| 字段 | `static readonly StringName UpdateSkipHintAlpha` | — |

### `GodotSplashOverlay.PropertyName` {#type-gframework-godot-scene-godotsplashoverlay-propertyname}

`public class GodotSplashOverlay.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _activeSlideControl` | — |
| 字段 | `static readonly StringName _backdrop` | — |
| 字段 | `static readonly StringName _blockInput` | — |
| 字段 | `static readonly StringName _isPlaying` | — |
| 字段 | `static readonly StringName _sessionVersion` | — |
| 字段 | `static readonly StringName _skipHintLabel` | — |
| 字段 | `static readonly StringName _stage` | — |
| 字段 | `static readonly StringName IsPlaying` | — |

### `GodotSplashOverlay.SignalName` {#type-gframework-godot-scene-godotsplashoverlay-signalname}

`public class GodotSplashOverlay.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotSplashSlide` {#type-gframework-godot-scene-godotsplashslide}

`public sealed class GodotSplashSlide`

描述交由 `GodotSplashOverlay` 顺序播放的单张启动开屏幻灯片定义。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSplashSlide()` | — |
| 属性 | `Action<Control, SplashSlideProgress>? OnUpdate { get; init; }` | 可选的每帧更新回调，用于在淡入、停留与淡出期间驱动自定义矢量绘制或着色器参数。 |
| 属性 | `Action? OnEntered { get; init; }` | 可选的入场回调，在当前幻灯片挂载入树时触发一次（例如播放开屏音效）。 |
| 属性 | `Action? OnExiting { get; init; }` | 可选的离场回调，在当前幻灯片即将卸载释放前触发一次。 |
| 属性 | `bool AllowSkip { get; init; }` | 指示是否允许玩家通过输入跳过当前幻灯片，默认 `true`。 |
| 属性 | `Func<Control> CreateContent { get; init; }` | 用于按需创建该幻灯片根控件的工厂委托；返回节点由覆盖层负责挂载与释放。 |
| 属性 | `SplashSlideTiming Timing { get; init; }` | 当前幻灯片的时间分配配置。 |

### `IGodotSceneRegistry` {#type-gframework-godot-scene-igodotsceneregistry}

`public interface IGodotSceneRegistry`

Godot场景注册表接口，用于管理PackedScene资源的注册和访问

### `Node2DSceneBehavior` {#type-gframework-godot-scene-node2dscenebehavior}

`public sealed class Node2DSceneBehavior`

Node2D 场景行为类，用于管理 2D 场景节点的生命周期。 适用于 Sprite2D、TileMap 等 2D 场景元素。

> 初始化 Node2DSceneBehavior 实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `Node2DSceneBehavior(Node2D owner, string key)` | Node2D 场景行为类，用于管理 2D 场景节点的生命周期。 适用于 Sprite2D、TileMap 等 2D 场景元素。 |

### `Node3DSceneBehavior` {#type-gframework-godot-scene-node3dscenebehavior}

`public sealed class Node3DSceneBehavior`

Node3D 场景行为类，用于管理 3D 场景节点的生命周期。 适用于 MeshInstance3D、Camera3D 等 3D 场景元素。

> 初始化 Node3DSceneBehavior 实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `Node3DSceneBehavior(Node3D owner, string key)` | Node3D 场景行为类，用于管理 3D 场景节点的生命周期。 适用于 MeshInstance3D、Camera3D 等 3D 场景元素。 |

### `SceneBehaviorBase<T>` {#type-gframework-godot-scene-scenebehaviorbase-1}

`public abstract class SceneBehaviorBase<T>`

场景行为基类，封装通用的场景生命周期管理逻辑。 提供对 Node 类型场景节点的统一管理，包括加载、进入、暂停、恢复、退出、卸载等操作。

> 初始化 SceneBehaviorBase 实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SceneBehaviorBase(T owner, string key)` | 场景行为基类，封装通用的场景生命周期管理逻辑。 提供对 Node 类型场景节点的统一管理，包括加载、进入、暂停、恢复、退出、卸载等操作。 |
| 属性 | `bool IsActive { get; }` | 获取场景是否处于活跃运行状态。 |
| 属性 | `bool IsAlive { get; }` | 获取场景节点是否有效。 |
| 属性 | `bool IsLoaded { get; }` | 获取场景是否已加载完成的状态。 |
| 属性 | `bool IsTransitioning { get; }` | 获取场景是否正在进行切换操作。 |
| 属性 | `object Original { get; }` | 获取场景的原始数据对象。 该属性返回场景的底层数据对象，通常用于序列化或反序列化操作。 |
| 属性 | `string Key { get; }` | 获取场景的唯一标识键。 该属性返回场景的唯一标识符，用于区分不同的场景实例。 |
| 方法 | `ValueTask OnEnterAsync(CancellationToken cancellationToken)` | 异步处理场景正式进入逻辑。 在资源加载完成后调用，启动场景的主要运行逻辑。 返回：表示进入操作完成的ValueTask。 |
| 方法 | `ValueTask OnExitAsync(CancellationToken cancellationToken)` | 异步处理场景退出逻辑。 在场景即将被替换或关闭时调用，执行清理工作。 返回：表示退出操作完成的ValueTask。 |
| 方法 | `ValueTask OnLoadAsync(ISceneEnterParam? param, CancellationToken cancellationToken)` | 异步加载场景所需资源。 在场景正式进入前调用，负责预加载场景所需的各类资源。 返回：表示加载操作完成的ValueTask。 |
| 方法 | `ValueTask OnPauseAsync(CancellationToken cancellationToken)` | 异步处理场景暂停逻辑。 当场景被其他场景覆盖或失去焦点时调用。 首次暂停保存节点原有的 `Node.ProcessMode` 与处理开关；重复暂停及业务回调失败保留同一快照。 返回：表示暂停操作完成的ValueTask。 |
| 方法 | `ValueTask OnResumeAsync(CancellationToken cancellationToken)` | 异步处理场景恢复逻辑。 当场景重新获得焦点或从暂停状态恢复时调用。 业务恢复成功后还原暂停前的 `Node.ProcessMode` 与处理开关；没有快照时保持当前原生设置。 返回：表示恢复操作完成的ValueTask。 |
| 方法 | `ValueTask OnUnloadAsync(CancellationToken cancellationToken)` | 异步卸载场景资源。 在场景完全退出后调用，释放占用的内存和资源。 返回：表示卸载操作完成的ValueTask。 |
| 字段 | `readonly T Owner` | 场景节点的所有者实例。 |

### `SceneBehaviorFactory` {#type-gframework-godot-scene-scenebehaviorfactory}

`public static class SceneBehaviorFactory`

场景行为工厂类，根据节点类型自动创建合适的场景行为实例。 使用模式匹配选择最适合的行为类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ISceneBehavior Create<T>(T owner, string key)` | 根据节点类型创建对应的场景行为实例。 返回：创建的场景行为实例。 |

### `SplashPlaybackOptions` {#type-gframework-godot-scene-splashplaybackoptions}

`public sealed class SplashPlaybackOptions`

配置启动开屏序列的全局播放行为、跳过防抖、无障碍降级与底色表现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SplashPlaybackOptions()` | — |
| 属性 | `bool ReducedMotion { get; init; }` | 指示是否启用无障碍减少动态偏好。 |
| 属性 | `bool SkipImmediately { get; init; }` | 指示是否立即零延迟跳过整个开屏序列（适用于无头模式、自动化冒烟测试或命令行跳过参数）。 |
| 属性 | `Color BackgroundColor { get; init; }` | 全屏遮罩底色（默认深暗中性底色）。 |
| 属性 | `double FinalBackdropFadeOutSeconds { get; init; }` | 所有幻灯片结束后，底层全屏遮罩淡出以显露底层界面的时长（秒）。 |
| 属性 | `double MaxFrameDeltaSeconds { get; init; }` | 单帧时间步长钳制上限（秒），用于避免冷启动首帧加载卡顿导致首张幻灯片被瞬间快进。 设为不大于 `0` 时不进行钳制。 |
| 属性 | `double ShowSkipHintAfterSeconds { get; init; }` | 播放经过该时长（秒）后显现可选的角落跳过提示。 |
| 属性 | `double SkipCooldownSeconds { get; init; }` | 播放开始后的跳过冷却时长（秒），用于防止冷启动瞬间的误触直接跳过首屏。 |
| 属性 | `SplashReducedMotionMode ReducedMotionMode { get; init; }` | 在 `SplashPlaybackOptions.ReducedMotion` 为 `true` 时采用的降级行为。 |
| 属性 | `string? SkipHintText { get; init; }` | 可选的本地化跳过提示文案；为空或空白时不显示角落提示标签。 |

### `SplashReducedMotionMode` {#type-gframework-godot-scene-splashreducedmotionmode}

`public enum SplashReducedMotionMode`

定义启用无障碍减少动态（Reduced Motion）偏好时启动开屏序列的降级策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ShortenAndFadeOnly` | 缩短过渡与停留时长并仅保留柔和淡入淡出，通知自定义视图关闭位移动效或强扫光。 |
| 字段 | `SkipImmediately` | 直接零延迟跳过整个开屏序列。 |

### `SplashSequenceController` {#type-gframework-godot-scene-splashsequencecontroller}

`public sealed class SplashSequenceController`

驱动多张启动开屏幻灯片状态迁移的纯托管状态机，负责阶段推进、跳过防抖、快速淡出与无障碍降级。

> 该控制器不依赖任何 Godot 原生场景树节点，可在纯托管单元测试中确定性验证所有边界条件； 宿主覆盖层（如 `GodotSplashOverlay`）只需在每帧传入帧间隔并订阅生命周期事件即可完成渲染编排。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SplashSequenceController(IReadOnlyList<SplashSlideDescriptor> slides, SplashPlaybackOptions? options)` | 使用指定幻灯片描述列表与可选播放配置初始化启动开屏序列控制器。 |
| 属性 | `bool IsCompleted { get; }` | 获取一个值，指示整个序列是否已完成。 |
| 属性 | `bool IsStarted { get; }` | 获取一个值，指示序列是否已调用 `SplashSequenceController.Start()`。 |
| 属性 | `bool ShouldShowSkipHint { get; }` | 获取一个值，指示当前是否已满足显示角落跳过提示的条件。 |
| 属性 | `double ElapsedSeconds { get; }` | 获取序列自启动以来累计推进的有效秒数。 |
| 属性 | `int CurrentSlideIndex { get; }` | 获取当前幻灯片的从零索引；未开始或已完成时为 `-1`。 |
| 属性 | `SplashSlideProgress CurrentProgress { get; }` | 获取当前帧计算出的只读播放进度快照。 |
| 方法 | `bool RequestSkip(SplashSkipMode mode)` | 请求跳过当前幻灯片或整个剩余序列。 返回：请求被接纳时返回 `true`；处于冷却期、已完成或当前幻灯片禁止跳过时返回 `false`。 |
| 方法 | `SplashSlideProgress Advance(double deltaSeconds)` | 按帧时间增量推进状态机并更新 `SplashSequenceController.CurrentProgress`。 返回：推进后的进度快照。 |
| 方法 | `SplashSlideProgress BuildPreviewSnapshot(int slideIndex, float normalizedHoldProgress)` | 构造指定幻灯片在停留阶段的静态预览快照，供自动化截图与视觉验收使用。 返回：满不透明度的停留期快照。 |
| 方法 | `SplashSlideProgress Start()` | 启动开屏序列。当幻灯片列表为空或配置为立即跳过时直接完成而不进入任何幻灯片。 返回：启动后的初始进度快照。 |
| 事件 | `event EventHandler<SplashSlideEnteredEventArgs>? SlideEntered` | 每当序列进入一张新的幻灯片时触发，事件参数包含该幻灯片的从零索引。 |
| 事件 | `event EventHandler? SequenceCompleted` | 当整个启动开屏序列自然播放结束或被跳过完成时触发（至多触发一次）。 |

### `SplashSkipMode` {#type-gframework-godot-scene-splashskipmode}

`public enum SplashSkipMode`

定义玩家在启动开屏播放期间触发跳过输入时的跳过粒度。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `SkipAll` | 快速淡出当前幻灯片并跳过所有剩余幻灯片，直接结束开屏序列。 |
| 字段 | `SkipCurrentSlide` | 仅快速淡出并跳过当前幻灯片，继续播放后续幻灯片。 |

### `SplashSlideDescriptor` {#type-gframework-godot-scene-splashslidedescriptor}

`public sealed class SplashSlideDescriptor`

描述启动开屏序列中单张幻灯片的纯托管调度元数据，供 `SplashSequenceController` 使用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SplashSlideDescriptor()` | — |
| 属性 | `bool AllowSkip { get; init; }` | 获取或初始化一个值，指示是否允许玩家通过输入跳过当前幻灯片。 |
| 属性 | `SplashSlideTiming Timing { get; init; }` | 获取或初始化当前幻灯片的时间分配配置。 |

### `SplashSlideEnteredEventArgs` {#type-gframework-godot-scene-splashslideenteredeventargs}

`public sealed class SplashSlideEnteredEventArgs`

包含启动开屏序列进入新幻灯片时的事件数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SplashSlideEnteredEventArgs(int slideIndex)` | 包含启动开屏序列进入新幻灯片时的事件数据。 |
| 属性 | `int SlideIndex { get; }` | 获取刚刚进入的幻灯片从零索引。 |

### `SplashSlidePhase` {#type-gframework-godot-scene-splashslidephase}

`public enum SplashSlidePhase`

表示启动开屏序列中当前幻灯片所处的播放阶段。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Completed` | 整个启动开屏序列已全部播放或跳过完成。 |
| 字段 | `FadeIn` | 当前幻灯片正在淡入显现。 |
| 字段 | `FadeOut` | 当前幻灯片正在淡出隐藏。 |
| 字段 | `Gap` | 相邻幻灯片之间的纯底色间隔阶段。 |
| 字段 | `Hold` | 当前幻灯片处于完整可见的停留阶段。 |
| 字段 | `Idle` | 尚未启动播放。 |

### `SplashSlideProgress` {#type-gframework-godot-scene-splashslideprogress}

`public readonly struct SplashSlideProgress`

描述启动开屏序列在某一帧的只读播放进度快照，供宿主覆盖层与自定义动画视图消费。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SplashSlideProgress(int SlideIndex, int SlideCount, SplashSlidePhase Phase, float PhaseProgress, float SlideOpacity, float SlideNormalizedTime, bool ReducedMotion)` | 描述启动开屏序列在某一帧的只读播放进度快照，供宿主覆盖层与自定义动画视图消费。 |
| 属性 | `bool ReducedMotion { get; init; }` | 指示本次播放是否处于无障碍减少动态模式。 |
| 属性 | `float PhaseProgress { get; init; }` | 当前阶段的归一化进度（`0..1`）。 |
| 属性 | `float SlideNormalizedTime { get; init; }` | 当前幻灯片在可见生命周期（淡入+停留+淡出）中的归一化进度（`0..1`）。 |
| 属性 | `float SlideOpacity { get; init; }` | 当前幻灯片应应用的缓动不透明度（`0..1`）。 |
| 属性 | `int SlideCount { get; init; }` | 序列中的幻灯片总数。 |
| 属性 | `int SlideIndex { get; init; }` | 当前幻灯片的从零索引；处于 `SplashSlidePhase.Idle` 或 `SplashSlidePhase.Completed` 时为 `-1`。 |
| 属性 | `SplashSlidePhase Phase { get; init; }` | 当前所处的播放阶段。 |

### `SplashSlideTiming` {#type-gframework-godot-scene-splashslidetiming}

`public sealed class SplashSlideTiming`

定义单张启动开屏幻灯片各阶段的时间分配（秒）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SplashSlideTiming()` | — |
| 属性 | `double FadeInSeconds { get; init; }` | 淡入阶段时长（秒）。 |
| 属性 | `double FadeOutSeconds { get; init; }` | 自然淡出阶段时长（秒）。 |
| 属性 | `double GapAfterSeconds { get; init; }` | 当前幻灯片淡出后、进入下一张幻灯片前的底色间隔时长（秒）；最后一张幻灯片自动忽略该间隔。 |
| 属性 | `double HoldSeconds { get; init; }` | 满透明度停留阶段时长（秒）。 |
| 属性 | `double SkipFadeOutSeconds { get; init; }` | 触发跳过时用于平滑收尾的快速淡出时长（秒）。 |
| 属性 | `SplashSlideTiming Default { get; }` | 获取默认节奏预设（淡入 0.45 秒、停留 1.00 秒、淡出 0.35 秒、间隔 0.12 秒）。 |
| 属性 | `SplashSlideTiming Quick { get; }` | 获取紧凑轻快节奏预设（淡入 0.28 秒、停留 0.72 秒、淡出 0.30 秒、无尾随间隔）。 |

## `GFramework.Godot.Setting` {#ns-gframework-godot-setting}

### `GodotAccessibilitySettings` {#type-gframework-godot-setting-godotaccessibilitysettings}

`public sealed class GodotAccessibilitySettings`

Godot 无障碍设置应用器：将 `AccessibilitySettings` 中的减少动态偏好同步到 `GodotUiMotion.GlobalReducedMotion`，并触发可选的宿主扩展回调（如震屏、闪光与界面缩放联动）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAccessibilitySettings(ISettingsModel model, Action<AccessibilitySettings>? onApplied)` | 使用设置模型初始化无障碍设置应用器。 |
| 属性 | `AccessibilitySettings Data { get; }` | 获取当前绑定的无障碍设置数据实例。 |
| 属性 | `Type DataType { get; }` | 继承自基类或接口文档。 |
| 方法 | `GodotAccessibilitySettings ForData(AccessibilitySettings data, Action<AccessibilitySettings>? onApplied)` | 使用独立的数据对象创建应用器（适用于轻量宿主或纯单元测试场景）。 返回：新的无障碍设置应用器实例。 |
| 方法 | `Task ApplyAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task ResetAndApplyAsync(CancellationToken cancellationToken)` | 重置为默认无障碍设置并立即应用。 返回：表示应用完成的任务。 |
| 方法 | `void Reset()` | 继承自基类或接口文档。 |

### `GodotAudioSettings` {#type-gframework-godot-setting-godotaudiosettings}

`public class GodotAudioSettings`

Godot 音频设置应用器，用于将 `AudioSettings` 应用到 Godot 音频总线。

> 支持单总线与多音效总线映射（`AudioBusMap.SfxTargets`）、每总线基准增益偏移（`AudioBusTarget.BaseDb`）、 可配置静音底噪分贝（`AudioBusMap.SilentDb`）以及通过标准 `ILogger` 记录缺失总线诊断。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAudioSettings(ISettingsModel model, AudioBusMap audioBusMap)` | 使用默认的 Godot 音频后端初始化音频设置应用器。 |
| 构造函数 | `GodotAudioSettings(ISettingsModel model, AudioBusMap audioBusMap, ILogger<GodotAudioSettings>? logger)` | 使用默认的 Godot 音频后端与可选标准日志记录器初始化音频设置应用器。 |
| 属性 | `ISettingsData Data { get; }` | 获取音频设置的数据对象。 该属性提供对音频设置数据的只读访问。 |
| 属性 | `Type DataType { get; }` | 获取音频设置数据的类型。 该属性返回音频设置数据的具体类型信息。 |
| 方法 | `Task ApplyAsync(CancellationToken cancellationToken)` | 应用音频设置到 Godot 音频系统。 返回：已完成的任务；该实现只执行同步音频总线更新。 |
| 方法 | `void Apply(AudioSettings data, AudioBusMap map)` | 在原生线程直接应用已有设置数据，无需创建设置模型。 |
| 方法 | `void Apply(AudioSettings data, AudioBusMap map, bool isWindowFocused)` | 在原生线程直接应用已有设置数据与窗口焦点状态，无需创建设置模型。 |
| 方法 | `void Reset()` | 重置音频设置为默认值。 |
| 方法 | `void SetWindowFocused(bool focused)` | 更新宿主窗口焦点状态并立即重新合成主总线静音状态（用于支持 `AudioSettings.MuteWhenUnfocused`）。 |

### `GodotGraphicsSettings` {#type-gframework-godot-setting-godotgraphicssettings}

`public class GodotGraphicsSettings`

Godot图形设置应用器

> 在 headless、编辑器嵌入式窗口或 `GodotGraphicsSettingsOptions.SkipWindowGeometry` 模式下跳过原生窗口几何修改； 在可用屏幕数为 0 时跳过窗口模式与定位操作以避免平台显示服务越界； 支持窗口化、无边框全屏（原生 `WindowMode.Fullscreen`）与独占全屏三态切换， 从窗口模式切入全屏时保存当前窗口尺寸、位置与模式，切回窗口模式且未修改目标分辨率时予以恢复。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotGraphicsSettings(ISettingsModel model)` | 使用默认的 Godot 显示后端初始化图形设置应用器。 |
| 构造函数 | `GodotGraphicsSettings(ISettingsModel model, GodotGraphicsSettingsOptions? options)` | 使用默认的 Godot 显示后端与可选缩放钩子配置初始化图形设置应用器。 |
| 属性 | `int GeometryApplyCount { get; }` | 获取已实际提交原生窗口模式或窗口几何变更的累计次数（便于诊断与测试断言幂等性）。 |
| 属性 | `ISettingsData Data { get; }` | 获取图形设置的数据对象。 该属性提供对图形设置数据的只读访问。 |
| 属性 | `Type DataType { get; }` | 获取图形设置数据的类型。 该属性返回图形设置数据的具体类型信息。 |
| 方法 | `DisplayServer.WindowMode ResolveTargetWindowMode(WindowDisplayMode mode)` | 将引擎无关的 `WindowDisplayMode` 映射为对应的 Godot 原生 `WindowMode`。 返回：对应的 Godot 原生窗口模式（无边框全屏直接使用原生 `WindowMode.Fullscreen`）。 |
| 方法 | `GodotGraphicsSettings ForAdapter(Func<GraphicsSettings> dataProvider, Action? resetAction, GodotGraphicsSettingsOptions? options)` | 使用自定义适配委托创建图形设置应用器，允许宿主将自有显示设置 DTO 直接投影为 `GraphicsSettings` 而无需维护影子副本。 返回：图形设置应用器实例。 |
| 方法 | `GodotGraphicsSettings ForData(GraphicsSettings data, GodotGraphicsSettingsOptions? options)` | 对已有显示配置使用同一窗口策略，不改变其文档格式。每个窗口应复用一个应用器。 返回：在 Godot 主线程应用的图形设置。 |
| 方法 | `int ResolveSafeScreenIndex(int currentScreen, int primaryScreen, int screenCount)` | 根据当前屏幕下标、主屏下标与可用屏幕总数解析安全的屏幕索引；无可用屏幕时返回 `-1`。 返回：位于 `[0, screenCount)` 范围内的安全屏幕索引；当 `screenCount` 小于等于 0 时返回 `-1`。 |
| 方法 | `Task ApplyAsync(CancellationToken cancellationToken)` | 将当前图形设置同步应用到 Godot 引擎。 返回：已完成的任务；该实现只执行同步引擎调用，不会启动后台异步工作。 |
| 方法 | `void Apply()` | 在 Godot 主线程同步应用本次窗口配置，保留切换全屏前的几何快照。 |
| 方法 | `void ApplyNonGeometry()` | 仅应用不触及原生窗口几何的显示参数（帧率上限、垂直同步与 UI 内容缩放/通知回调）， 适用于设置页仅调整帧率、垂直同步或缩放倍率时避免触发窗口重排。 |
| 方法 | `void InvalidateGeometryCache()` | 清除已缓存的窗口几何与恢复快照状态，使下一次 `GodotGraphicsSettings.Apply()` 强制重新应用窗口模式与分辨率。 |
| 方法 | `void Reset()` | 重置图形设置 |

### `GodotGraphicsSettingsOptions` {#type-gframework-godot-setting-godotgraphicssettingsoptions}

`public sealed class GodotGraphicsSettingsOptions`

配置 `GodotGraphicsSettings` 的可选 UI 内容缩放钩子与应用后通知行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotGraphicsSettingsOptions()` | — |
| 属性 | `Action<Vector2I, GraphicsSettings>? OnApplied { get; init; }` | 在窗口模式、分辨率或 UI 缩放更新完成后触发的可选通知回调，参数为当前有效窗口尺寸与图形设置。 |
| 属性 | `bool ApplyScaleInEmbeddedWindow { get; init; }` | 指示在嵌入式窗口（例如编辑器嵌入式运行或带嵌入式窗口的冒烟测试）中是否仍然执行 UI 内容缩放钩子与 `GodotGraphicsSettingsOptions.OnApplied`。 默认为 `false`。 |
| 属性 | `bool ApplyScaleWhenSkippingGeometry { get; init; }` | 指示在启用 `GodotGraphicsSettingsOptions.SkipWindowGeometry` 时是否仍执行 UI 内容缩放钩子与 `GodotGraphicsSettingsOptions.OnApplied` 回调。 默认为 `false`。 |
| 属性 | `bool ClampWindowSizeToUsableRect { get; init; }` | 指示在窗口化模式下是否将目标尺寸按当前安全屏幕可用区域（`ScreenGetUsableRect`）夹取后再设置尺寸与居中。 默认为 `false`，保留请求尺寸不截断的既有行为。 |
| 属性 | `bool SkipWindowGeometry { get; init; }` | 指示是否跳过原生窗口模式、无边框标志、尺寸、位置与垂直同步修改（例如在隔离冒烟或固定分辨率截图场景下）。 默认为 `false`；即使为 `true`，若配置了 `GraphicsSettings.MaxFps` 仍会应用帧率上限。 |
| 属性 | `Func<Vector2I, GraphicsSettings, float?>? ResolveContentScaleFactor { get; init; }` | 根据当前窗口像素尺寸与图形设置计算主窗口 `ContentScaleFactor` 的可选委托。 返回有限正值时写入主窗口缩放因子；返回 `null` 或非正值时跳过更新。 |
| 属性 | `Window? TargetWindow { get; init; }` | 可选显式目标窗口引用；指定后将纳入嵌入式窗口检测并作为 `ContentScaleFactor` 的读写目标。 为 `null` 时默认使用主 `SceneTree.Root`。 |

### `GodotInputBindingsSettings` {#type-gframework-godot-setting-godotinputbindingssettings}

`public sealed class GodotInputBindingsSettings`

Godot 输入绑定设置应用器，将 `InputBindingsSettings` 中的主绑定差量覆盖同步到 `IInputBindingStore`（如 `GodotInputBindingStore`），并支持反向抓取当前覆盖以供持久化。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotInputBindingsSettings(ISettingsModel model, IInputBindingStore bindingStore)` | 使用设置模型与输入绑定存储初始化输入绑定设置应用器。 |
| 属性 | `IInputBindingStore BindingStore { get; }` | 获取该应用器绑定的底层输入绑定存储。 |
| 属性 | `ISettingsData Data { get; }` | 继承自基类或接口文档。 |
| 属性 | `Type DataType { get; }` | 继承自基类或接口文档。 |
| 方法 | `Task ApplyAsync(CancellationToken cancellationToken)` | 将模型中的 `InputBindingsSettings.Overrides` 应用到关联的输入绑定存储。 返回：已完成的异步任务。 |
| 方法 | `void Reset()` | 清空模型中的输入绑定覆盖以恢复默认值。 |
| 方法 | `void SyncFromStore()` | 从底层 `IInputBindingStore` 导出当前主绑定覆盖（单键模式包含仅移除次键的修改）并回写至模型数据， 便于随后调用 `ISettingsModel.RequestSaveAsync(CancellationToken)` 或 `ISettingsModel.SaveAllAsync(CancellationToken)` 持久化。 |

### `GodotLocalizationSettings` {#type-gframework-godot-setting-godotlocalizationsettings}

`public sealed class GodotLocalizationSettings`

将持久化的语言设置同步应用到统一的 `ILocalizationService` 与可选的 Godot 引擎语言回调。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLocalizationSettings(ISettingsModel model, LocalizationMap localizationMap, ILocalizationService? localizationService, Action<string>? applyGodotLocale)` | 将持久化的语言设置同步应用到统一的 `ILocalizationService` 与可选的 Godot 引擎语言回调。 |
| 属性 | `ILocalizationService? LocalizationService { get; }` | 获取已绑定的统一本地化服务（若构造时提供）。 |
| 属性 | `ISettingsData Data { get; }` | 继承自基类或接口文档。 |
| 属性 | `Type DataType { get; }` | 继承自基类或接口文档。 |
| 方法 | `Task ApplyAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void Reset()` | 继承自基类或接口文档。 |

### `GodotSettings` {#type-gframework-godot-setting-godotsettings}

`public static class GodotSettings`

组合单文件设置与选定的原生应用器。调用方负责初始化和释放存储。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `SettingsModel<UnifiedSettingsDataRepository> CreateModel(IStorage storage, IRuntimeTypeSerializer serializer, string path, IGameDispatcher dispatcher, IDataLocationProvider? locations, AudioBusMap? audio, ValueTuple<LocalizationMap, ILocalizationService>? localization, IInputBindingStore? input, GodotGraphicsSettingsOptions? graphics)` | 仅登记显式选择的应用器，允许调用者追加领域设置后再启动系统。 返回：未初始化的模型，注册领域应用器后再初始化。 |

### `GodotSettingsRuntime` {#type-gframework-godot-setting-godotsettingsruntime}

`public sealed class GodotSettingsRuntime`

在初始化、合并写入与宿主退出之间协调单份设置，保留调用方的序列化格式。

> 在同一 Godot 主线程上下文调用，委托在该线程读取当前数据。初始化和保存委托不得等待本实例的操作。 每次修改后请求保存，在退出时等待停止；失败后可重新刷新。只释放显式移交的资源。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSettingsRuntime(Func<CancellationToken, Task> initialize, Func<Task> save, IDisposable? ownedResource)` | 在初始化、合并写入与宿主退出之间协调单份设置，保留调用方的序列化格式。 |
| 属性 | `bool IsAcceptingChanges { get; }` | 仅初始化成功且未开始关闭时允许提交更改。 |
| 方法 | `Task FlushAsync()` | 等待在途保存，或重试失败后保留的修改。没有修改时不写入。 返回：本轮保存任务。 |
| 方法 | `Task InitializeAsync(CancellationToken cancellationToken)` | 加载并应用一次。并发调用共享首次调用的取消令牌，失败后可重试。 返回：当前初始化任务。 |
| 方法 | `Task RequestSaveAsync()` | 登记修改。若已有写入，则在该写入完成后合并保存最新值。 返回：包括当前批次内追加写入的任务。委托错误传递给所有等待方。 |
| 方法 | `Task StopAsync()` | 立即停止接收新修改，等待初始化或最后一批写入。重复调用可重试保存。 返回：需要在宿主退出前等待的任务。 |
| 方法 | `ValueTask DisposeAsync()` | 停止并在成功后释放独占资源。保存失败时保留资源供调用者重试。 返回：停止与释放的异步操作。 |
| 方法 | `void DiscardPending()` | 放弃尚未落盘的挂起修改标记，使后续 `GodotSettingsRuntime.FlushAsync()` 或 `GodotSettingsRuntime.DisposeAsync()` 可在明确放弃重试时完成资源释放。 |

## `GFramework.Godot.Setting.Data` {#ns-gframework-godot-setting-data}

### `AudioBusMap` {#type-gframework-godot-setting-data-audiobusmap}

`public class AudioBusMap`

音频总线映射设置，定义了游戏中不同音频类型的 Godot 总线名称、基准增益偏移与静音阈值。

> 当 `AudioBusMap.SfxTargets` 非空时，音效滑块将同步驱动该集合中的所有总线及各自 `AudioBusTarget.BaseDb`； 否则回退到单一总线 `AudioBusMap.Sfx` 与 `AudioBusMap.SfxBaseDb`，保持与旧版配置完全兼容。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioBusMap()` | — |
| 属性 | `bool ManageAmbientBus { get; init; }` | 指示音频设置应用器是否接管 `AudioBusMap.Ambient` 总线音量，默认值为 `true`。 设为 `false` 时将静默跳过环境总线更新，不报错也不影响其他总线。 |
| 属性 | `bool MuteBusWhenSilent { get; set; }` | 当目标总线线性音量低于或等于 `AudioBusMap.SilenceLinearThreshold` 时，是否同步设置总线静音标志，默认值为 `false`（仅应用静音底噪分贝，保留游戏外部独立静音开关语义）。 |
| 属性 | `float AmbientBaseDb { get; set; }` | 独立环境底噪总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| 属性 | `float BgmBaseDb { get; set; }` | 背景音乐总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| 属性 | `float MasterBaseDb { get; set; }` | 主音频总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| 属性 | `float SfxBaseDb { get; set; }` | 默认单一音效总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| 属性 | `float SilenceLinearThreshold { get; set; }` | 判定为静音的线性音量阈值，低于或等于该值时直接钳制到 `AudioBusMap.SilentDb`，默认值为 `0.0001f`。 |
| 属性 | `float SilentDb { get; set; }` | 静音底噪分贝下限（dB），默认值为 `-80f`。 |
| 属性 | `float UiBaseDb { get; set; }` | 独立界面交互音效总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| 属性 | `IList<AudioBusTarget> BgmTargets { get; set; }` | 非空时替代单个 Bgm 总线，可同步驱动多条音乐及环境总线。 |
| 属性 | `IList<AudioBusTarget> SfxTargets { get; set; }` | 多音效总线目标列表（例如同时驱动 `UI`、`Weapons`、`Ambient` 等总线）。 为空时自动回退到单一总线 `AudioBusMap.Sfx` 与 `AudioBusMap.SfxBaseDb`。 |
| 属性 | `string Ambient { get; set; }` | 可选的独立环境底噪总线名称，默认值为 `"Ambient"`；若总线未在 Godot 音频布局中配置或已包含于 `AudioBusMap.BgmTargets` / `AudioBusMap.SfxTargets`，应用时会自动跳过。 |
| 属性 | `string Bgm { get; set; }` | 背景音乐总线名称，默认值为 `"Music"`（与 `GodotAudioServiceOptions.MusicBusName` 对齐）。 |
| 属性 | `string Master { get; set; }` | 主音频总线名称，默认值为 `"Master"`。 |
| 属性 | `string Sfx { get; set; }` | 默认单一音效总线名称，默认值为 `"SFX"`（当 `AudioBusMap.SfxTargets` 为空时生效）。 |
| 属性 | `string Ui { get; set; }` | 可选的独立界面交互音效总线名称，默认值为 `"UI"`；若总线未在 Godot 音频布局中配置或已包含于 `AudioBusMap.SfxTargets`，应用时会自动跳过。 |
| 方法 | `IReadOnlyList<AudioBusTarget> GetEffectiveBgmTargets()` | 获取本次应用的音乐总线目标。 返回：自定义目标快照或单个默认音乐总线。 |
| 方法 | `IReadOnlyList<AudioBusTarget> GetEffectiveSfxTargets()` | 获取当前生效的音效总线目标只读快照。 返回：当 `AudioBusMap.SfxTargets` 非空时返回其副本，否则返回仅包含 `AudioBusMap.Sfx` 与 `AudioBusMap.SfxBaseDb` 的单元素集合。 |
| 方法 | `void Reset()` | 重置音频总线映射设置为默认值。 |

### `AudioBusTarget` {#type-gframework-godot-setting-data-audiobustarget}

`public readonly struct AudioBusTarget`

描述一个 Godot 音频总线目标及其在线性满音量下的基准分贝偏移（dB）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioBusTarget(string Name, float BaseDb)` | 描述一个 Godot 音频总线目标及其在线性满音量下的基准分贝偏移（dB）。 |
| 属性 | `float BaseDb { get; init; }` | 线性音量为 `1.0` 时的基准增益偏移（单位 dB），默认为 `0f`。 |
| 属性 | `string Name { get; init; }` | Godot `AudioServer` 中的总线名称。 |

### `LocalizationMap` {#type-gframework-godot-setting-data-localizationmap}

`public class LocalizationMap`

本地化映射设置

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizationMap()` | 使用默认的 Godot locale 与框架语言码映射初始化本地化设置。 |
| 构造函数 | `LocalizationMap(IReadOnlyDictionary<string, string> languageMap, IReadOnlyDictionary<string, string> frameworkLanguageMap)` | 使用外部提供的映射初始化本地化设置。 构造函数会复制输入字典，避免调用方在实例创建后继续修改内部状态。 |
| 属性 | `IReadOnlyDictionary<string, string> FrameworkLanguageMap { get; }` | 获取用户语言到 GFramework 本地化语言码的只读映射表。 |
| 属性 | `IReadOnlyDictionary<string, string> LanguageMap { get; }` | 获取用户语言到 Godot locale 的只读映射表。 |
| 方法 | `string ResolveFrameworkLanguage(string? storedLanguage)` | 解析用户保存的语言值对应的框架语言码。 返回：对应的框架语言码；未知值时回退为英文。 |
| 方法 | `string ResolveFrameworkLanguage(string? storedLanguage, string? fallbackLanguage)` | 解析用户保存的语言值对应的框架语言码，并在输入为空或未知时使用调用方指定的默认语言回退。 返回：对应的框架语言码。 |
| 方法 | `string ResolveGodotLocale(string? storedLanguage)` | 解析用户保存的语言值对应的 Godot locale。 返回：对应的 Godot locale；未知值时回退为英文。 |
| 方法 | `string ResolveGodotLocale(string? storedLanguage, string? fallbackLocale)` | 解析用户保存的语言值对应的 Godot locale，并在输入为空或未知时使用调用方指定的默认 locale 回退。 返回：对应的 Godot locale。 |

## `GFramework.Godot.Storage` {#ns-gframework-godot-storage}

### `GodotFileStorage` {#type-gframework-godot-storage-godotfilestorage}

`public sealed class GodotFileStorage`

Godot 特化的文件存储实现，支持 res://、user:// 和普通文件路径 支持按 key 细粒度锁保证线程安全，持久化写入先写临时文件再替换目标文件。 res:// 只用于读取打包资源；存档和设置应使用 user://。user:// 文件操作在首次异步等待前解析路径， 因此应从 Godot 线程调用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotFileStorage(ISerializer? serializer, IAsyncKeyLockManager? lockManager)` | 初始化 Godot 文件存储。 |
| 方法 | `bool Exists(string key)` | 检查指定键对应的文件是否存在 返回：文件存在返回 true，否则返回 false |
| 方法 | `T DeserializeSnapshot<T>(StorageSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `T Read<T>(string key)` | 读取指定键对应的序列化数据并反序列化为指定类型 返回：反序列化后的对象实例 |
| 方法 | `T Read<T>(string key, T defaultValue)` | 读取指定键对应的序列化数据，如果文件不存在则返回默认值 返回：反序列化后的对象实例或默认值 |
| 方法 | `Task CreateDirectoryAsync(string path)` | 创建目录（递归创建父目录）。 返回：表示异步操作的任务。 |
| 方法 | `Task DeleteAsync(string key)` | 异步删除指定键对应的文件。文件或父目录不存在时直接返回。 返回：异步任务 |
| 方法 | `Task WriteAsync<T>(string key, T value)` | 异步将指定对象序列化并写入到指定键对应的文件中 返回：表示异步操作的任务 |
| 方法 | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> DirectoryExistsAsync(string path)` | 检查指定路径的目录是否存在。 返回：如果目录存在则返回 `true`，否则返回 `false`。 |
| 方法 | `Task<bool> ExistsAsync(string key)` | 异步检查指定键对应的文件是否存在。对物理路径保留访问权限等 I/O 错误。 返回：表示异步操作的任务，结果为布尔值表示文件是否存在 |
| 方法 | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path)` | 列举指定路径下的所有子目录名称。 返回：子目录名称列表。 |
| 方法 | `Task<IReadOnlyList<string>> ListFilesAsync(string path)` | 列举指定路径下的所有文件名称。 返回：文件名称列表。 |
| 方法 | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<T> ReadAsync<T>(string key)` | 异步读取指定键对应的序列化数据并反序列化为指定类型 返回：表示异步操作的任务，结果为反序列化后的对象实例 |
| 方法 | `void Delete(string key)` | 删除指定键对应的文件。文件或父目录不存在时直接返回。 |
| 方法 | `void Dispose()` | 释放资源 |
| 方法 | `void Write<T>(string key, T value)` | 将指定对象序列化并写入到指定键对应的文件中 |

## `GFramework.Godot.Testing` {#ns-gframework-godot-testing}

### `AcceptanceFlagSpec` {#type-gframework-godot-testing-acceptanceflagspec}

`public sealed class AcceptanceFlagSpec`

声明验收或开发命令行标志的规格，供 `IAcceptanceContext.ValidateArguments(IEnumerable<AcceptanceFlagSpec>)` 校验拼写、缺失参数值与隔离触发规则。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AcceptanceFlagSpec(string Flag, bool RequiresValue, bool TriggersIsolation)` | 声明验收或开发命令行标志的规格，供 `IAcceptanceContext.ValidateArguments(IEnumerable<AcceptanceFlagSpec>)` 校验拼写、缺失参数值与隔离触发规则。 |
| 属性 | `bool RequiresValue { get; init; }` | 指示该标志后是否必须紧跟一个非标志参数值。 |
| 属性 | `bool TriggersIsolation { get; init; }` | 指示该标志是否代表隔离验收模式。 |
| 属性 | `string Flag { get; init; }` | 完整标志名（例如 `"--smoke"` 或 `"--capture-dir"`）。 |

### `AcceptanceValidationResult` {#type-gframework-godot-testing-acceptancevalidationresult}

`public sealed class AcceptanceValidationResult`

表示验收命令行参数校验的结果，汇总未知标志、缺失必需参数值或非法孤立位置参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AcceptanceValidationResult(bool IsValid, IReadOnlyList<string> Errors)` | 表示验收命令行参数校验的结果，汇总未知标志、缺失必需参数值或非法孤立位置参数。 |
| 属性 | `bool IsValid { get; init; }` | 所有参数均符合已声明规格时为 `true`。 |
| 属性 | `IReadOnlyList<string> Errors { get; init; }` | 诊断错误消息列表；校验通过时为空集合。 |

### `GodotAcceptance` {#type-gframework-godot-testing-godotacceptance}

`public sealed class GodotAcceptance`

显式选择隔离验收环境，宿主保留场景断言与成功标记。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAcceptance(string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)` | 读取用户参数与结构化验收标志规格，使自定义标志的隔离语义在创建存储与音频前立即生效。 |
| 构造函数 | `GodotAcceptance(string[] arguments, params string[] additionalFlags)` | 读取用户参数，附加触发器用于特定工程的测试模式。 |
| 属性 | `bool IsIsolated { get; }` | 是否启用内存存档与静音。 |
| 属性 | `IReadOnlyList<string> Arguments { get; }` | 继承自基类或接口文档。 |
| 方法 | `AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs)` | 继承自基类或接口文档。 |
| 方法 | `bool Has(string flag)` | 是否提供指定参数。 返回：按大小写精确匹配的结果。 |
| 方法 | `IStorage CreateStorage()` | 创建当前模式的存储，调用者负责回收。 返回：仅处理原始快照的存储，类型化读写请使用序列化器重载。 |
| 方法 | `IStorage CreateStorage(ISerializer? serializer)` | 为类型化读写配置存储层序列化器。 返回：隔离模式的内存存储或常规文件存储，调用方负责释放。 |
| 方法 | `string? Value(string flag)` | 读取紧邻参数的值，缺少值返回空。 返回：首个匹配后的值，缺失时为空。 |
| 方法 | `Task CaptureAsync(Viewport viewport, string path, CancellationToken cancellationToken)` | 等待绘制，保存视口图像。仅适用于带渲染的隔离显示器。 返回：写入完成的任务。 |
| 方法 | `Task WaitFramesAsync(Node node, int count, CancellationToken cancellationToken)` | 等待指定数量的处理帧。 返回：指定帧数结束时完成的任务。 |
| 方法 | `Task<int> RunAsync(GodotHostLifecycle lifecycle, Func<CancellationToken, Task> test, TimeSpan timeout)` | 以超时令牌执行验收并通过宿主记录异常和非零退出码。 返回：宿主退出码，异常或超时为非零。 |
| 方法 | `void ConfigureAudio(GodotAudioService audio)` | 在音频节点挂载前配置静音。 |

### `GodotDebugConsoleLabels` {#type-gframework-godot-testing-godotdebugconsolelabels}

`public sealed class GodotDebugConsoleLabels`

配置 `GodotDebugConsoleOverlay` 的可本地化界面文案，支持宿主在语言切换时动态刷新。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDebugConsoleLabels()` | — |
| 属性 | `string ClearButton { get; init; }` | 清空日志按钮文本。 |
| 属性 | `string CloseButton { get; init; }` | 关闭控制台按钮文本。 |
| 属性 | `string CopiedMessage { get; init; }` | 复制成功提示文案。 |
| 属性 | `string CopyButton { get; init; }` | 复制日志按钮文本。 |
| 属性 | `string ExportButton { get; init; }` | 导出日志按钮文本。 |
| 属性 | `string InputPlaceholder { get; init; }` | 命令行输入框占位提示文本。 |
| 属性 | `string Title { get; init; }` | 控制台标题栏文本。 |
| 属性 | `string WelcomeMessage { get; init; }` | 初始欢迎日志行。 |

### `GodotDebugConsoleOptions` {#type-gframework-godot-testing-godotdebugconsoleoptions}

`public sealed class GodotDebugConsoleOptions`

配置 `GodotDebugConsoleOverlay` 的命令执行器、补全提供器、样式与容量限制。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDebugConsoleOptions()` | — |
| 属性 | `Control? QuickDockSlot { get; set; }` | 获取或设置可选的快捷操作停靠插槽控件，挂载于控制台标题栏与日志输出区之间。 |
| 属性 | `Func<SlashCommandDefinition, bool>? CommandVisibilityFilter { get; set; }` | 获取或设置可选的命令可见性过滤器，用于在控制台自动补全时按上下文动态过滤 `GodotDebugConsoleOptions.Registry` 中的命令。 |
| 属性 | `Func<string, IReadOnlyList<GodotDebugConsoleSuggestion>>? CompletionProvider { get; set; }` | 获取或设置可选的自定义补全建议提供器；为空时自动从 `GodotDebugConsoleOptions.Registry` 生成前缀补全。 |
| 属性 | `Func<string, string?>? ExportLogHandler { get; set; }` | 获取或设置可选的日志导出回调，接收纯文本日志并返回导出路径。 |
| 属性 | `Func<string, Task<SlashCommandResult>>? AsyncCommandExecutor { get; set; }` | 获取或设置可选的异步命令执行回调；设置后优先于 `GodotDebugConsoleOptions.Registry` 执行。 |
| 属性 | `GodotDebugConsoleLabels Labels { get; set; }` | 获取或设置初始界面文案配置。 |
| 属性 | `int Layer { get; set; }` | 获取或设置 `CanvasLayer.Layer` 层级（默认 `110`）。 |
| 属性 | `int MaxHistoryEntries { get; set; }` | 获取或设置保留的最大历史命令条数（默认 `64`）。 |
| 属性 | `int MaxLogLines { get; set; }` | 获取或设置保留的最大纯文本日志行数（默认 `256`）。 |
| 属性 | `SlashCommandRegistry? Registry { get; set; }` | 获取或设置可选的内置同步斜杠命令注册表。 |
| 属性 | `string? ToggleActionName { get; set; }` | 获取或设置呼出/关闭控制台的 Godot 动作名称（为空时默认响应 `Key.Quoteleft`、`Key.Asciitilde` 与 `Key.F10`）。 |
| 属性 | `StyleBox? PanelStyle { get; set; }` | 获取或设置可选的自定义面板背景样式；为空时使用内置深色调试面板样式。 |

### `GodotDebugConsoleOverlay` {#type-gframework-godot-testing-godotdebugconsoleoverlay}

`public class GodotDebugConsoleOverlay`

通用下拉式斜杠命令调试控制台覆盖层（`CanvasLayer`）： 原生接入 `SlashCommandRegistry` 或异步命令执行器，支持历史记录上下翻阅、Tab 前缀补全、 日志复制/导出/清空与开关焦点恢复，且不绑定任何特定游戏美术风格。

> 控制台打开时会通过全屏 `MouseFilterEnum.Stop` 透明遮罩拦截全部 GUI 与 `Node._UnhandledInput(InputEvent)` 鼠标事件，并在 `Node._Input(InputEvent)` 阶段直接消费面板区域外的鼠标按下与移动事件； 面板区域内的鼠标事件会保留进入 Godot GUI 阶段以维持按钮、输入框与日志选择交互。若游戏世界脚本在 `Node._Input(InputEvent)` 直接监听鼠标点击，应同时订阅 `GodotDebugConsoleOverlay.OpenStateChanged` 或检查 `GodotDebugConsoleOverlay.IsOpen` 暂停世界输入。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDebugConsoleOverlay()` | — |
| 属性 | `bool IsOpen { get; }` | 获取控制台当前是否处于打开状态。 |
| 属性 | `IReadOnlyList<string> CommandHistory { get; }` | 获取当前历史命令列表只读视图。 |
| 属性 | `IReadOnlyList<string> LogLines { get; }` | 获取当前缓冲的纯文本日志行只读视图。 |
| 方法 | `string GetPlainTextLog()` | 返回所有缓冲日志拼接而成的纯文本。 返回：按换行符拼接的日志文本。 |
| 方法 | `Task<SlashCommandResult> SubmitCommandAsync(string rawInput)` | 提交并执行一行斜杠命令（可由 UI 回车或自动化验收脚本直接调用）。 返回：结构化命令执行结果。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void _UnhandledInput(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void AppendLine(string message, string hexColor)` | 向控制台输出一行带十六进制颜色的文本并写入纯文本环形缓冲。 |
| 方法 | `void ApplyLabels(GodotDebugConsoleLabels labels)` | 更新控制台的可本地化文案（例如在语言切换回调中调用）。 |
| 方法 | `void ClearOutput()` | 清空控制台输出缓冲区与视图。 |
| 方法 | `void Close()` | 关闭控制台并恢复打开前的控件焦点。 |
| 方法 | `void Configure(GodotDebugConsoleOptions options)` | 使用新选项配置控制台，并刷新面板样式、快捷停靠插槽、文案与导出按钮可用状态。 |
| 方法 | `void Open()` | 打开控制台并聚焦命令行输入框。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void Toggle()` | 切换控制台显隐状态。 |
| 事件 | `event EventHandler? OpenStateChanged` | 当控制台打开或关闭状态发生变化时触发；订阅方可通过 `GodotDebugConsoleOverlay.IsOpen` 读取最新状态。 |

### `GodotDebugConsoleOverlay.GodotInternal` {#type-gframework-godot-testing-godotdebugconsoleoverlay-godotinternal}

`protected static class GodotDebugConsoleOverlay.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotDebugConsoleOverlay.MethodName` {#type-gframework-godot-testing-godotdebugconsoleoverlay-methodname}

`public class GodotDebugConsoleOverlay.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName _UnhandledInput` | — |
| 字段 | `static readonly StringName AcceptSelectedSuggestion` | — |
| 字段 | `static readonly StringName AppendLine` | — |
| 字段 | `static readonly StringName ApplyIncrementalOutputUpdate` | — |
| 字段 | `static readonly StringName ApplyPanelStyle` | — |
| 字段 | `static readonly StringName ApplyQuickDockSlot` | — |
| 字段 | `static readonly StringName BuildHeaderRow` | — |
| 字段 | `static readonly StringName BuildInputEdit` | — |
| 字段 | `static readonly StringName BuildOutputView` | — |
| 字段 | `static readonly StringName BuildSuggestionList` | — |
| 字段 | `static readonly StringName BuildVisualTree` | — |
| 字段 | `static readonly StringName ClearOutput` | — |
| 字段 | `static readonly StringName Close` | — |
| 字段 | `static readonly StringName CreateDefaultPanelStyle` | — |
| 字段 | `static readonly StringName FlushBufferedLinesToOutputView` | — |
| 字段 | `static readonly StringName FocusInputLine` | — |
| 字段 | `static readonly StringName GetPlainTextLog` | — |
| 字段 | `static readonly StringName HandleOpenKeyInput` | — |
| 字段 | `static readonly StringName HasActiveOutputSelection` | — |
| 字段 | `static readonly StringName HideSuggestions` | — |
| 字段 | `static readonly StringName IsDefaultToggleKey` | — |
| 字段 | `static readonly StringName IsPointInsideConsolePanel` | — |
| 字段 | `static readonly StringName IsToggleTriggered` | — |
| 字段 | `static readonly StringName MoveSuggestionSelection` | — |
| 字段 | `static readonly StringName NavigateHistory` | — |
| 字段 | `static readonly StringName OnCopyPressed` | — |
| 字段 | `static readonly StringName OnExportPressed` | — |
| 字段 | `static readonly StringName OnInputSubmitted` | — |
| 字段 | `static readonly StringName OnSuggestionActivated` | — |
| 字段 | `static readonly StringName Open` | — |
| 字段 | `static readonly StringName RecordHistory` | — |
| 字段 | `static readonly StringName RefreshSuggestions` | — |
| 字段 | `static readonly StringName ResolveToggleActionName` | — |
| 字段 | `static readonly StringName SetButtonText` | — |
| 字段 | `static readonly StringName ShouldConsumeMouseInInput` | — |
| 字段 | `static readonly StringName Toggle` | — |

### `GodotDebugConsoleOverlay.PropertyName` {#type-gframework-godot-testing-godotdebugconsoleoverlay-propertyname}

`public class GodotDebugConsoleOverlay.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _cachedToggleAction` | — |
| 字段 | `static readonly StringName _cachedToggleActionName` | — |
| 字段 | `static readonly StringName _clearButton` | — |
| 字段 | `static readonly StringName _closeButton` | — |
| 字段 | `static readonly StringName _copyButton` | — |
| 字段 | `static readonly StringName _exportButton` | — |
| 字段 | `static readonly StringName _historyCursor` | — |
| 字段 | `static readonly StringName _historyDraft` | — |
| 字段 | `static readonly StringName _inputEdit` | — |
| 字段 | `static readonly StringName _mountedQuickDock` | — |
| 字段 | `static readonly StringName _outputView` | — |
| 字段 | `static readonly StringName _outputViewDirty` | — |
| 字段 | `static readonly StringName _panel` | — |
| 字段 | `static readonly StringName _previousFocusOwner` | — |
| 字段 | `static readonly StringName _quickDockHost` | — |
| 字段 | `static readonly StringName _suggestionList` | — |
| 字段 | `static readonly StringName _titleLabel` | — |
| 字段 | `static readonly StringName IsOpen` | — |

### `GodotDebugConsoleOverlay.SignalName` {#type-gframework-godot-testing-godotdebugconsoleoverlay-signalname}

`public class GodotDebugConsoleOverlay.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotDebugConsoleSuggestion` {#type-gframework-godot-testing-godotdebugconsolesuggestion}

`public sealed class GodotDebugConsoleSuggestion`

表示调试控制台输入补全浮窗中的单条候选建议项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDebugConsoleSuggestion(string InsertText, string? DisplayText, string? Description, bool AppendSpaceOnAccept)` | 表示调试控制台输入补全浮窗中的单条候选建议项。 |
| 属性 | `bool AppendSpaceOnAccept { get; init; }` | 采纳后是否自动追加空格以继续输入下一个参数。 |
| 属性 | `string InsertText { get; init; }` | 采纳该建议时写入输入框的文本。 |
| 属性 | `string? Description { get; init; }` | 可选的右侧说明文案。 |
| 属性 | `string? DisplayText { get; init; }` | 展示给用户的候选标签文本（为空时默认回退到 `InsertText`）。 |

### `GodotDevCommandResult` {#type-gframework-godot-testing-godotdevcommandresult}

`public sealed class GodotDevCommandResult`

表示宿主自定义开发脚本命令的执行结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDevCommandResult(bool Succeeded, string? Message, string? ArtifactPath)` | 表示宿主自定义开发脚本命令的执行结果。 |
| 属性 | `bool Succeeded { get; init; }` | 命令是否成功执行。 |
| 属性 | `string? ArtifactPath { get; init; }` | 可选的产出物完整路径。 |
| 属性 | `string? Message { get; init; }` | 可选的状态或错误消息。 |
| 方法 | `GodotDevCommandResult Fail(string message)` | 创建失败结果。 返回：失败状态的命令结果。 |
| 方法 | `GodotDevCommandResult Ok(string? message, string? artifactPath)` | 创建成功结果。 返回：成功状态的命令结果。 |

### `GodotDevScriptCommand` {#type-gframework-godot-testing-godotdevscriptcommand}

`public sealed class GodotDevScriptCommand`

表示由 `GodotDevScriptParser` 解析出的单条开发脚本命令。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDevScriptCommand(int Index, string RawLine, string Verb, IReadOnlyList<string> Arguments)` | 表示由 `GodotDevScriptParser` 解析出的单条开发脚本命令。 |
| 属性 | `int Index { get; init; }` | 1-based 命令序号。 |
| 属性 | `IReadOnlyList<string> Arguments { get; init; }` | 命令参数列表。 |
| 属性 | `string RawLine { get; init; }` | 规范化后的原始命令文本。 |
| 属性 | `string Verb { get; init; }` | 命令动词（首个词元）。 |

### `GodotDevScriptOptions` {#type-gframework-godot-testing-godotdevscriptoptions}

`public sealed class GodotDevScriptOptions`

配置 `GodotDevScriptRunner` 的宿主回调、超时与报告输出选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDevScriptOptions()` | — |
| 属性 | `bool StopOnError { get; set; }` | 遇单步失败时是否立即中止后续步骤，默认 `true`。 注意：单步超时因底层宿主回调可能仍在运行，始终中止后续步骤以避免并发竞争。 |
| 属性 | `Func<CancellationToken, Task<string>>? DumpStateJsonAsync { get; set; }` | 宿主运行期状态 JSON 导出器，供内置 `dump-state` 命令调用。 |
| 属性 | `Func<Node>? ResolveAuditRoot { get; set; }` | 可选的 UI 审计根节点解析器；未指定时默认使用当前宿主节点。 |
| 属性 | `Func<string, IReadOnlyList<string>, CancellationToken, Task<GodotDevCommandResult>>? ExecuteCommandAsync { get; set; }` | 宿主自定义命令处理器；当命令动词非内置指令时调用。 |
| 属性 | `Func<UiReadabilityOptions>? ResolveUiReadabilityOptions { get; set; }` | 可选的 UI 可读性审计配置解析器，供内置 `ui-audit` 命令调用。 |
| 属性 | `string? ReportOutputPath { get; set; }` | 可选的结构化执行报告 JSON 输出路径。 |
| 属性 | `TimeSpan StepTimeout { get; set; }` | 单步命令的最大执行超时，默认 30 秒。 |

### `GodotDevScriptParser` {#type-gframework-godot-testing-godotdevscriptparser}

`public static class GodotDevScriptParser`

纯托管开发探测脚本词法解析器：支持分号与换行分隔、单双引号参数、转义与注释行。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryParseWaitDuration(string? token, out int frames, out int milliseconds)` | 解析 `wait` 命令的时长参数（如 `30f`、`250ms` 或裸整数帧数 `10`）。 返回：格式有效且非负时返回 `true`。 |
| 方法 | `IReadOnlyList<GodotDevScriptCommand> Parse(string? script)` | 将脚本源码解析为按序编号的命令列表。 返回：不可变命令列表；空白脚本返回空列表。 |

### `GodotDevScriptReport` {#type-gframework-godot-testing-godotdevscriptreport}

`public sealed class GodotDevScriptReport`

汇总一次 `GodotDevScriptRunner` 脚本执行的完整报告。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDevScriptReport(int SchemaVersion, bool Ok, string GeneratedAtUtc, double TotalDurationMs, int PassedSteps, int FailedSteps, IReadOnlyList<GodotDevScriptStepResult> Steps)` | 汇总一次 `GodotDevScriptRunner` 脚本执行的完整报告。 |
| 属性 | `bool Ok { get; init; }` | 是否全部步骤均成功完成。 |
| 属性 | `double TotalDurationMs { get; init; }` | 脚本总耗时（毫秒）。 |
| 属性 | `int FailedSteps { get; init; }` | 失败步骤数。 |
| 属性 | `int PassedSteps { get; init; }` | 通过步骤数。 |
| 属性 | `int SchemaVersion { get; init; }` | 报告结构版本号。 |
| 属性 | `IReadOnlyList<GodotDevScriptStepResult> Steps { get; init; }` | 各步骤执行明细。 |
| 属性 | `string GeneratedAtUtc { get; init; }` | UTC ISO-8601 生成时间。 |
| 方法 | `string ToJson()` | 使用零反射 JSON 源生成上下文序列化当前报告。 返回：格式化后的 UTF-8 JSON 字符串。 |

### `GodotDevScriptRunner` {#type-gframework-godot-testing-godotdevscriptrunner}

`public static class GodotDevScriptRunner`

在 Godot 运行时宿主线程上执行非交互式开发探测脚本：串联帧等待、视口截图、UI 可读性审计、 宿主状态导出与自定义调试命令，并输出结构化 JSON 报告。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<GodotDevScriptReport> RunAsync(Node host, Viewport viewport, string script, GodotDevScriptOptions? options, CancellationToken cancellationToken)` | 按序执行脚本中的所有命令并返回结构化报告。 返回：包含所有步骤状态与产出物路径的执行报告。 |

### `GodotDevScriptStepResult` {#type-gframework-godot-testing-godotdevscriptstepresult}

`public sealed class GodotDevScriptStepResult`

记录开发脚本单步命令的执行状态、耗时与产出物。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDevScriptStepResult(int Index, string Command, bool Succeeded, double DurationMs, string? Message, string? ArtifactPath)` | 记录开发脚本单步命令的执行状态、耗时与产出物。 |
| 属性 | `bool Succeeded { get; init; }` | 该步骤是否成功。 |
| 属性 | `double DurationMs { get; init; }` | 步骤耗时（毫秒）。 |
| 属性 | `int Index { get; init; }` | 1-based 步骤序号。 |
| 属性 | `string Command { get; init; }` | 执行的原始命令文本。 |
| 属性 | `string? ArtifactPath { get; init; }` | 可选产出物路径。 |
| 属性 | `string? Message { get; init; }` | 可选输出或失败原因。 |

### `GodotUiReadabilityProbe` {#type-gframework-godot-testing-godotuireadabilityprobe}

`public static class GodotUiReadabilityProbe`

在 Godot 场景树与渲染视口帧缓冲上执行自动化 UI 可读性审计：覆盖空屏、非祖先重叠、视口裁切、 文本截断、未本地化键名/禁用词、过小按钮目标、HUD 占屏比与 WCAG 2.1 像素对比度采样。

> 场景树遍历与视口截图读取必须在 Godot 主线程执行；内部正则表达式缓存为线程安全且带上限（128 条）的不可变只读 `Regex` 实例集合，超出上限的模式会直接按需编译且不写入缓存，避免长生命周期内存增长。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string WriteManifest(string outputDirectory, Vector2I resolution, IReadOnlyList<UiAuditScreenEntry> screens)` | 将多画面审计结果序列化并写入目标目录下的 `audit_manifest.json`。 返回：落盘后的 `audit_manifest.json` 完整路径。 |
| 方法 | `UiAuditScreenEntry InspectScreen(Node auditRoot, Viewport viewport, string screenId, string? imagePath, UiReadabilityOptions? options, string? title, Image? capturedImage, IReadOnlyDictionary<string, string>? metadata)` | 对指定节点子树与当前视口图像执行完整可读性检查并返回结构化条目。 返回：包含所有检测指标与问题列表的审计条目。 |

### `IAcceptanceContext` {#type-gframework-godot-testing-iacceptancecontext}

`public interface IAcceptanceContext`

可注入 DI 容器的只读验收与命令行上下文契约，避免业务服务直接重复解析 `OS.GetCmdlineUserArgs()`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsIsolated { get; }` | 获取当前运行是否处于隔离验收模式（内存存储、静音与隔离网络/发现）。 |
| 属性 | `IReadOnlyList<string> Arguments { get; }` | 获取启动时捕获的只读用户命令行参数副本。 |
| 方法 | `AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs)` | 按已声明的标志规格校验当前命令行参数，检测未知标志、缺失必需值及未预期的孤立位置参数。 返回：结构化校验结果。 |
| 方法 | `bool Has(string flag)` | 检查命令行参数中是否精确包含指定标志。 返回：包含时返回 `true`。 |
| 方法 | `string? Value(string flag)` | 读取紧跟在指定标志之后的非标志参数值；不存在或缺失值时返回 `null`。 返回：参数值或 `null`。 |

### `UiAuditManifest` {#type-gframework-godot-testing-uiauditmanifest}

`public sealed class UiAuditManifest`

多画面 UI 可读性审计清单根对象（落盘为 `audit_manifest.json`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiAuditManifest(int SchemaVersion, string Resolution, int ViewportWidth, int ViewportHeight, string GeneratedAtUtc, bool OverallPass, int TotalErrors, int TotalWarnings, IReadOnlyList<UiAuditScreenEntry> Screens)` | 多画面 UI 可读性审计清单根对象（落盘为 `audit_manifest.json`）。 |
| 属性 | `bool OverallPass { get; init; }` | — |
| 属性 | `int SchemaVersion { get; init; }` | — |
| 属性 | `int TotalErrors { get; init; }` | — |
| 属性 | `int TotalWarnings { get; init; }` | — |
| 属性 | `int ViewportHeight { get; init; }` | — |
| 属性 | `int ViewportWidth { get; init; }` | — |
| 属性 | `IReadOnlyList<UiAuditScreenEntry> Screens { get; init; }` | — |
| 属性 | `string GeneratedAtUtc { get; init; }` | — |
| 属性 | `string Resolution { get; init; }` | — |

### `UiAuditScreenEntry` {#type-gframework-godot-testing-uiauditscreenentry}

`public sealed class UiAuditScreenEntry`

单个审计画面的完整布局、像素、对比度与可选业务元数据条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiAuditScreenEntry(string ScreenId, string FileName, string Title, int Width, int Height, long FileSizeBytes, bool IsNonBlank, double LumaStdDev, double NonBlackRatio, int DistinctSampledColors, double HudCoveragePercent, int VisibleControls, int VisibleLabels, int VisibleButtons, int OverlapCount, int ViewportClipCount, int LabelTruncationCount, int UnlocalizedKeyCount, int SmallButtonCount, UiContrastSummary Contrast, IReadOnlyList<UiReadabilityIssue> Issues, IReadOnlyDictionary<string, string>? Metadata)` | 单个审计画面的完整布局、像素、对比度与可选业务元数据条目。 |
| 属性 | `bool IsNonBlank { get; init; }` | — |
| 属性 | `double HudCoveragePercent { get; init; }` | — |
| 属性 | `double LumaStdDev { get; init; }` | — |
| 属性 | `double NonBlackRatio { get; init; }` | — |
| 属性 | `int DistinctSampledColors { get; init; }` | — |
| 属性 | `int Height { get; init; }` | — |
| 属性 | `int LabelTruncationCount { get; init; }` | — |
| 属性 | `int OverlapCount { get; init; }` | — |
| 属性 | `int SmallButtonCount { get; init; }` | — |
| 属性 | `int UnlocalizedKeyCount { get; init; }` | — |
| 属性 | `int ViewportClipCount { get; init; }` | — |
| 属性 | `int VisibleButtons { get; init; }` | — |
| 属性 | `int VisibleControls { get; init; }` | — |
| 属性 | `int VisibleLabels { get; init; }` | — |
| 属性 | `int Width { get; init; }` | — |
| 属性 | `IReadOnlyDictionary<string, string>? Metadata { get; init; }` | — |
| 属性 | `IReadOnlyList<UiReadabilityIssue> Issues { get; init; }` | — |
| 属性 | `long FileSizeBytes { get; init; }` | — |
| 属性 | `string FileName { get; init; }` | — |
| 属性 | `string ScreenId { get; init; }` | — |
| 属性 | `string Title { get; init; }` | — |
| 属性 | `UiContrastSummary Contrast { get; init; }` | — |

### `UiContrastSummary` {#type-gframework-godot-testing-uicontrastsummary}

`public sealed class UiContrastSummary`

单帧渲染图 WCAG 2.1 对比度采样汇总。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiContrastSummary(int EvaluatedLabels, double MinContrastRatio, double MeanContrastRatio, int LowContrastCount, int CriticalContrastCount)` | 单帧渲染图 WCAG 2.1 对比度采样汇总。 |
| 属性 | `double MeanContrastRatio { get; init; }` | 采样到的平均对比度比值（无样本时为 `0`）。 |
| 属性 | `double MinContrastRatio { get; init; }` | 采样到的最低对比度比值（无样本时为 `0`）。 |
| 属性 | `int CriticalContrastCount { get; init; }` | 低于严重低对比度阈值的标签数。 |
| 属性 | `int EvaluatedLabels { get; init; }` | 参与对比度采样的可见文本标签数量。 |
| 属性 | `int LowContrastCount { get; init; }` | 低于最低可读阈值的标签数。 |

### `UiReadabilityAnalyzer` {#type-gframework-godot-testing-uireadabilityanalyzer}

`public static class UiReadabilityAnalyzer`

纯托管 UI 可读性几何与像素指标计算内核，与原生场景树解耦，便于单元测试与跨工程复用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsFontSizeTooSmall(int effectiveFontSizePx, int? minFontSizePx)` | 判定文本控件有效字号是否低于可选最小可读字号下限。 返回：低于下限时返回 `true`。 |
| 方法 | `bool IsHudCoverageExceeded(double coveragePercent, double? maxCoveragePercent)` | 判定 HUD 占屏百分比是否超过可选上限阈值。 返回：超过上限时返回 `true`。 |
| 方法 | `bool IsLineLengthExceeded(string? text, int? maxLineLengthChars)` | 判定未自动换行的单行文本是否超过可选最大行长上限。 返回：任一行超过上限时返回 `true`。 |
| 方法 | `bool IsOutsideViewport(Rect2 controlRect, Rect2 viewportRect, float tolerancePx)` | 判断控件矩形是否超出视口可见边界（允许指定像素容差）。 返回：超出任一边界时返回 `true`。 |
| 方法 | `double ComputeContrastRatio(double luminanceA, double luminanceB)` | 按 WCAG 2.1 公式计算两种相对亮度之间的对比度比值（范围 `[1, 21]`）。 返回：对比度比值。 |
| 方法 | `double ComputeHudCoveragePercent(IReadOnlyList<Rect2> hudRects, Rect2 viewportRect)` | 通过均匀网格并集采样估算一组 HUD 区域占据视口面积的百分比（避免重叠面板重复计数）。 返回：HUD 覆盖百分比（`0..100`）。 |
| 方法 | `double ComputeRelativeLuminance(Color color)` | 按 WCAG 2.1 定义将 sRGB 颜色转换为线性相对亮度（范围 `[0, 1]`）。 返回：相对亮度值。 |
| 方法 | `float ComputeOverlapRatio(Rect2 first, Rect2 second)` | 计算两个矩形的交集面积占较小矩形面积的比例（范围 `[0, 1]`）。 返回：重叠比例；任一矩形面积非正或无交集时返回 `0`。 |
| 方法 | `string? FindForbiddenTextToken(string? text, IReadOnlyList<Regex> rawKeyRegexes, IReadOnlyList<string> forbiddenSubstrings)` | 检查可见文本是否命中未本地化键名正则或禁用子串。 返回：命中的首个违规标记；未命中时返回 `null`。 |
| 方法 | `ValueTuple<bool, double, double, int> AnalyzePixelBlankness(ReadOnlySpan<Color> sampledPixels, double minLumaStdDev, double minNonBlackRatio)` | 统计抽样像素的亮度标准差、非黑像素占比与量化色数，用于判定渲染帧是否为空屏或纯黑屏。 返回：包含非空判定、亮度标准差、非黑比例与量化色数的元组。 |

### `UiReadabilityIssue` {#type-gframework-godot-testing-uireadabilityissue}

`public sealed class UiReadabilityIssue`

单条 UI 可读性或布局检测记录。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiReadabilityIssue(string Severity, string Category, string NodePath, string Message)` | 单条 UI 可读性或布局检测记录。 |
| 属性 | `string Category { get; init; }` | 问题分类（例如 `blank_frame`、`overlap`、`viewport_clip`、`truncation`、`unlocalized`、`small_target`、`contrast`）。 |
| 属性 | `string Message { get; init; }` | 简洁可诊断的问题说明。 |
| 属性 | `string NodePath { get; init; }` | 触发问题的节点路径或区域标识。 |
| 属性 | `string Severity { get; init; }` | 严重级别：`"error"` 或 `"warning"`。 |

### `UiReadabilityOptions` {#type-gframework-godot-testing-uireadabilityoptions}

`public sealed class UiReadabilityOptions`

配置 `GodotUiReadabilityProbe` 的检测阈值、作用域过滤与文本规则。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiReadabilityOptions()` | — |
| 属性 | `bool DisallowEmptyInteractiveLabels { get; set; }` | 是否禁止可见且未禁用的无图标按钮显示空白文案，默认 `false`。 |
| 属性 | `bool RequireFocusVisibleOnInteractive { get; set; }` | 是否要求所有可见且未禁用的交互按钮开启焦点模式（非 `FocusModeEnum.None`），默认 `false`。 |
| 属性 | `bool SkipScrollClippedControls { get; set; }` | 是否跳过位于 `ScrollContainer` 可视区之外的裁剪控件，默认 `true`。 |
| 属性 | `double CriticalWcagContrast { get; set; }` | 文本 WCAG 2.1 严重低对比度阈值，默认 `2.0`。 |
| 属性 | `double MinBlankLumaStdDev { get; set; }` | 判定渲染帧非纯色/非空屏的最低亮度标准差，默认 `0.008`。 |
| 属性 | `double MinNonBlackRatio { get; set; }` | 判定渲染帧非黑屏的最低非黑像素比例，默认 `0.01`。 |
| 属性 | `double MinWcagContrast { get; set; }` | 文本 WCAG 2.1 最低可读对比度告警阈值，默认 `3.0`。 |
| 属性 | `double? MaxHudCoveragePercent { get; set; }` | 可选的 HUD 最大屏幕占比阈值（百分比，如 `35.0`）；启用后若 `HudCoveragePercent` 超出该阈值将上报 `hud_coverage_exceeded` 错误。 |
| 属性 | `float MinButtonHeight { get; set; }` | 交互按钮最小建议高度（像素），默认 `22f`。 |
| 属性 | `float MinButtonWidth { get; set; }` | 交互按钮最小建议宽度（像素），默认 `24f`。 |
| 属性 | `float OverlapThreshold { get; set; }` | 非祖先控件交集面积占较小控件面积的告警阈值，默认 `0.15f`（15%）。 |
| 属性 | `float TruncationTolerancePx { get; set; }` | 标签最小尺寸超过实际尺寸的截断判定容差，默认 `2f`。 |
| 属性 | `float ViewportClipTolerancePx { get; set; }` | 视口边界裁切检测的像素容差，默认 `2f`。 |
| 属性 | `Func<Control, bool>? OverlapCandidateFilter { get; set; }` | 可选的重叠检查候选控件过滤器；非空时替代默认叶控件集合以决定参与重叠检查的可见控件。 |
| 属性 | `Func<Control, Control, bool>? OverlapExemption { get; set; }` | 可选的重叠豁免谓词；返回 `true` 时忽略指定两个控件之间的预期重叠（如容器背景与覆盖瓦片）。 |
| 属性 | `int? MaxTextLineLengthChars { get; set; }` | 可选的未换行单行标签最大字符长度上限（如 `120`）；启用后超出上限的可见标签将上报 `line_too_long` 告警。 |
| 属性 | `int? MinFontSizePx { get; set; }` | 可选的最小可见字号下限（像素，如 `12`）；启用后若可见文本控件有效字号低于该值将上报 `font_too_small` 告警。 |
| 属性 | `IReadOnlyCollection<string> HudRegionNames { get; set; }` | 用于统计 HUD 屏幕占比的顶层区域节点名称列表（为空时跳过占比统计）。 |
| 属性 | `IReadOnlyCollection<string> IgnoredControlNames { get; set; }` | 跳过重叠/裁切检查的结构性容器或全屏遮罩节点名称列表。 |
| 属性 | `IReadOnlyCollection<string> IgnoredSubtreeNames { get; set; }` | 跳过重叠/裁切检查的子树根节点名称列表（匹配节点本身及其全部后代均跳过检查）。 |
| 属性 | `IReadOnlyCollection<string> ModalScopeNames { get; set; }` | 按优先级顺序排列的模态覆盖层节点名称列表；匹配首个当前可见的模态子树，避免被遮挡底层控件产生误报。 |
| 属性 | `IReadOnlyList<string> ForbiddenSubstrings { get; set; }` | 禁止出现在玩家可见文本中的原始子串列表（例如占位符或内部开发术语）。 |
| 属性 | `IReadOnlyList<string> RawKeyRegexPatterns { get; set; }` | 用于检测未本地化原始键名的正则表达式列表（例如 `\bl10n\.[a-z0-9_.]+\b`）。 |

## `GFramework.Godot.Text` {#ns-gframework-godot-text}

### `DefaultRichTextEffectRegistry` {#type-gframework-godot-text-defaultrichtexteffectregistry}

`public sealed class DefaultRichTextEffectRegistry`

默认的富文本效果注册表。 该实现仅负责内置效果键的解析，不处理业务层文本构建或配置持久化。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DefaultRichTextEffectRegistry()` | — |
| 方法 | `IReadOnlyList<RichTextEffect> CreateEffects(RichTextProfile profile, bool animatedEffectsEnabled)` | 创建当前配置对应的全部效果实例。 返回：内置效果实例集合。 |
| 方法 | `RichTextEffect? CreateEffect(string key, bool animatedEffectsEnabled)` | 根据效果键创建单个效果实例。 返回：解析成功时返回效果实例；否则返回 `null`。 |

### `GfRichTextLabel` {#type-gframework-godot-text-gfrichtextlabel}

`public class GfRichTextLabel`

GFramework 提供的组合式富文本标签宿主。 该类型只负责桥接 Godot 的 `RichTextLabel` 与框架的效果装配逻辑，不承载具体效果实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GfRichTextLabel()` | — |
| 属性 | `bool AnimatedEffectsEnabled { get; set; }` | 获取或设置是否允许字符级动态效果实际生效。 关闭后仍然会安装对应标签，使富文本内容保持可解析。 |
| 属性 | `bool EnableFrameworkEffects { get; set; }` | 获取或设置是否启用框架管理的富文本效果装配。 关闭后只会停止框架效果安装，不会覆盖调用方手动维护的其他 BBCode 解析状态。 |
| 属性 | `RichTextProfile? Profile { get; set; }` | 获取或设置当前标签使用的效果配置。 为空时将回退到内置默认配置。 |
| 方法 | `void _Ready()` | 节点就绪时初始化控制器并安装效果集合。 |
| 方法 | `void RefreshFrameworkEffects()` | 手动刷新框架效果集合。 当调用方在运行时替换配置或切换动画开关时，可通过该方法同步宿主状态。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `GfRichTextLabel.GodotInternal` {#type-gframework-godot-text-gfrichtextlabel-godotinternal}

`protected static class GfRichTextLabel.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GfRichTextLabel.MethodName` {#type-gframework-godot-text-gfrichtextlabel-methodname}

`public class GfRichTextLabel.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName RefreshFrameworkEffects` | — |

### `GfRichTextLabel.PropertyName` {#type-gframework-godot-text-gfrichtextlabel-propertyname}

`public class GfRichTextLabel.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName AnimatedEffectsEnabled` | — |
| 字段 | `static readonly StringName EnableFrameworkEffects` | — |
| 字段 | `static readonly StringName Profile` | — |

### `GfRichTextLabel.SignalName` {#type-gframework-godot-text-gfrichtextlabel-signalname}

`public class GfRichTextLabel.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotTypewriterReveal` {#type-gframework-godot-text-godottypewriterreveal}

`public sealed class GodotTypewriterReveal`

将 `TypewriterRevealState` 绑定到 `RichTextLabel` 或 `Label` 的轻薄逐字揭示驱动器， 自动尊重 `GodotUiMotion.GlobalReducedMotion` 并在揭示完成时触发事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTypewriterReveal()` | — |
| 属性 | `TypewriterRevealState State { get; }` | 获取底层纯托管打字机状态机。 |
| 方法 | `void Bind(Label label)` | 绑定目标 `Label` 控件。 |
| 方法 | `void Bind(RichTextLabel label)` | 绑定目标 `RichTextLabel` 控件。 |
| 方法 | `void Play(string text, bool? instantOverride)` | 向已绑定标签写入文本并开始逐字揭示（减少动态开启时瞬间完整展示）。 |
| 方法 | `void Skip()` | 立即跳过剩余打字机动画并显示完整文本。 |
| 方法 | `void Update(double deltaSeconds)` | 在 `_Process` 中推进逐字揭示。 |
| 事件 | `event EventHandler<TypewriterCharactersRevealedEventArgs>? CharactersRevealed` | 当新字符被揭示时触发（可用于触发打字音效）。 |
| 事件 | `event EventHandler? Completed` | 当文本全部揭示完成时触发（每次 `GodotTypewriterReveal.Play(string, bool?)` 至多触发一次）。 |

### `IRichTextEffectRegistry` {#type-gframework-godot-text-irichtexteffectregistry}

`public interface IRichTextEffectRegistry`

富文本效果注册表，负责把配置中的效果键解析为可安装的 `RichTextEffect` 实例。

> `RichTextEffectsController` 会在 `GfRichTextLabel` 就绪或显式刷新时调用该注册表，重建 `RichTextLabel.CustomEffects`。 该抽象存在的目的，是把“配置里声明了哪些效果”与“这些效果如何实例化”解耦，使宿主节点、配置资源和测试替身都不必 直接依赖具体内置效果类型。 当项目只需要组合现有标签时，应优先使用 `RichTextProfile`；当项目需要替换内置映射、注入自定义 `RichTextEffect`，或按“动态效果是否启用”的边界切换效果实现时，应实现该接口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadOnlyList<RichTextEffect> CreateEffects(RichTextProfile profile, bool animatedEffectsEnabled)` | 根据指定配置创建完整的效果实例集合。 该方法会在每次宿主刷新时执行，因此实现应保持可重复、确定且与宿主生命周期兼容。 返回：可直接写入 `RichTextLabel.CustomEffects` 的效果实例集合。 |
| 方法 | `RichTextEffect? CreateEffect(string key, bool animatedEffectsEnabled)` | 根据单个效果键创建对应效果实例。 该方法主要用于将配置声明的 key 映射为宿主可安装的单个效果对象。 返回：解析成功时返回效果实例；否则返回 `null`。 |

### `RichTextEffectEntry` {#type-gframework-godot-text-richtexteffectentry}

`public class RichTextEffectEntry`

描述一条富文本效果配置项。 该资源只负责声明需要启用的效果键与开关状态，不承担实例创建逻辑。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextEffectEntry()` | — |
| 属性 | `bool Enabled { get; set; }` | 获取或设置该配置项是否启用。 |
| 属性 | `string Key { get; set; }` | 获取或设置效果键。 键值由 `IRichTextEffectRegistry` 解析为具体的 `RichTextEffect` 实例。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextEffectEntry.GodotInternal` {#type-gframework-godot-text-richtexteffectentry-godotinternal}

`protected static class RichTextEffectEntry.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextEffectEntry.MethodName` {#type-gframework-godot-text-richtexteffectentry-methodname}

`public class RichTextEffectEntry.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |

### `RichTextEffectEntry.PropertyName` {#type-gframework-godot-text-richtexteffectentry-propertyname}

`public class RichTextEffectEntry.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName Enabled` | — |
| 字段 | `static readonly StringName Key` | — |

### `RichTextEffectEntry.SignalName` {#type-gframework-godot-text-richtexteffectentry-signalname}

`public class RichTextEffectEntry.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `RichTextMarkup` {#type-gframework-godot-text-richtextmarkup}

`public static class RichTextMarkup`

提供语义化的富文本标签构建辅助方法。 该工具层用于减少业务代码直接手写原始 BBCode 字符串的重复工作。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string Blue(string text)` | 使用 `blue` 标签包裹文本。 返回：包裹后的 BBCode 文本。 |
| 方法 | `string Color(string text, string tag)` | 使用指定标签包裹文本。 返回：包裹后的 BBCode 文本。 |
| 方法 | `string Effect(string text, string tag, IReadOnlyDictionary<string, object?>? env)` | 使用指定效果标签包裹文本，并可附带参数环境。 环境参数会按键名进行稳定排序，避免不同字典实现导致输出顺序漂移。 返回：包裹后的 BBCode 文本。 |
| 方法 | `string EscapeBbcode(string? text)` | 转义任意文本中的 BBCode 左方括号（`[` -&gt; `[lb]`），防止玩家昵称、聊天消息或外部数据注入意外的富文本标签。 返回：可安全嵌入 Godot `RichTextLabel` BBCode 的转义文本。 |
| 方法 | `string Gold(string text)` | 使用 `gold` 标签包裹文本。 返回：包裹后的 BBCode 文本。 |
| 方法 | `string Green(string text)` | 使用 `green` 标签包裹文本。 返回：包裹后的 BBCode 文本。 |
| 方法 | `string Red(string text)` | 使用 `red` 标签包裹文本。 返回：包裹后的 BBCode 文本。 |

### `RichTextProfile` {#type-gframework-godot-text-richtextprofile}

`public class RichTextProfile`

描述一个富文本效果组合配置。 该资源是 Godot 编辑器与场景系统使用的配置载体；运行时控制器会先把它转换为 `RichTextEffectPlan`，再在纯托管边界内完成刷新决策。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextProfile()` | — |
| 属性 | `RichTextEffectEntry[] Effects { get; set; }` | 获取或设置当前配置启用的效果条目集合。 |
| 方法 | `RichTextProfile CreateBuiltInDefault()` | 创建包含全部内置效果的默认配置。 该方法为第一阶段提供零配置可用的回退组合。 返回：包含全部内置效果键的默认配置。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextProfile.GodotInternal` {#type-gframework-godot-text-richtextprofile-godotinternal}

`protected static class RichTextProfile.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextProfile.MethodName` {#type-gframework-godot-text-richtextprofile-methodname}

`public class RichTextProfile.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName CreateBuiltInDefault` | — |

### `RichTextProfile.PropertyName` {#type-gframework-godot-text-richtextprofile-propertyname}

`public class RichTextProfile.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName Effects` | — |

### `RichTextProfile.SignalName` {#type-gframework-godot-text-richtextprofile-signalname}

`public class RichTextProfile.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `TypewriterCharactersRevealedEventArgs` {#type-gframework-godot-text-typewritercharactersrevealedeventargs}

`public sealed class TypewriterCharactersRevealedEventArgs`

逐字揭示新增可见字符时的事件参数。

> 初始化新增字符揭示事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TypewriterCharactersRevealedEventArgs(int revealedCount)` | 逐字揭示新增可见字符时的事件参数。 |
| 属性 | `int RevealedCount { get; }` | 获取本帧新增揭示的字符数。 |

### `TypewriterRevealState` {#type-gframework-godot-text-typewriterrevealstate}

`public sealed class TypewriterRevealState`

纯托管逐字打字机揭示状态机：按 Unicode 标量值（`Rune`）速率与中英文标点停顿推进可见字符计数， 与 Godot `VisibleCharacters` 口径保持一致，并支持无障碍减少动态瞬间揭示与手动快进跳过。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TypewriterRevealState()` | — |
| 属性 | `bool IsCompleted { get; }` | 获取当前文本是否已全部揭示完毕。 |
| 属性 | `double CharactersPerSecond { get; set; }` | 获取或设置每秒揭示字符速率（默认 `42.0` 字符/秒）。 |
| 属性 | `double ClausePauseSeconds { get; set; }` | 获取或设置句中停顿标点（如 `, ; : ， ； ：`）额外停顿秒数（默认 `0.08` 秒）。 |
| 属性 | `double SentencePauseSeconds { get; set; }` | 获取或设置句末标点（如 `. ! ? 。 ！ ？`）额外停顿秒数（默认 `0.18` 秒）。 |
| 属性 | `float Progress { get; }` | 获取当前揭示进度（`[0, 1]`）。 |
| 属性 | `int TotalCharacters { get; }` | 获取当前纯文本总 Unicode 字符数。 |
| 属性 | `int VisibleCharacters { get; }` | 获取当前已揭示的可见字符数。 |
| 方法 | `bool Skip()` | 立即跳过剩余动画并展示全部字符。 返回：若本次调用导致可见字符数变化返回 `true`。 |
| 方法 | `int Advance(double deltaSeconds)` | 按帧时间推进逐字揭示状态。 返回：本帧新增揭示的字符数（0 表示无变化）。 |
| 方法 | `void Start(string? plainText, bool instant)` | 开启一段新文本的逐字揭示；若 `instant` 为 `true`（如减少动态开启）则立即全部显示。 |

## `GFramework.Godot.Text.Effects` {#ns-gframework-godot-text-effects}

### `RichTextBlueEffect` {#type-gframework-godot-text-effects-richtextblueeffect}

`public class RichTextBlueEffect`

为文本应用蓝色语义高亮。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextBlueEffect()` | — |
| 属性 | `string TagName { get; }` | 获取标签名。 |
| 方法 | `bool _ProcessCustomFX(CharFXTransform charFx)` | 应用蓝色颜色效果。 返回：始终返回 `true`。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextBlueEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextblueeffect-godotinternal}

`protected static class RichTextBlueEffect.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextBlueEffect.MethodName` {#type-gframework-godot-text-effects-richtextblueeffect-methodname}

`public class RichTextBlueEffect.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ProcessCustomFX` | — |

### `RichTextBlueEffect.PropertyName` {#type-gframework-godot-text-effects-richtextblueeffect-propertyname}

`public class RichTextBlueEffect.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName TagName` | — |

### `RichTextBlueEffect.SignalName` {#type-gframework-godot-text-effects-richtextblueeffect-signalname}

`public class RichTextBlueEffect.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `RichTextEffectBase` {#type-gframework-godot-text-effects-richtexteffectbase}

`public abstract class RichTextEffectBase`

富文本效果基类，提供统一的标签命名和环境参数读取辅助逻辑。 该基类只负责 Godot 适配细节，不承载业务语义分层。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextEffectBase()` | — |
| 属性 | `string bbcode { get; }` | 获取 Godot 识别当前效果所需的 `bbcode` 属性。 属性名使用小写是 Godot `RichTextEffect` 的约定，不是框架对公共成员命名的放宽。 |
| 属性 | `string TagName { get; }` | 获取当前效果对应的 BBCode 标签名。 |
| 方法 | `bool GetBool(CharFXTransform transform, string key, bool defaultValue)` | 尝试从字符环境参数中读取布尔值。 返回：最终布尔值；当环境参数不存在或类型不是 `Type.Bool` 时返回默认值。 |
| 方法 | `Color GetColor(CharFXTransform transform, string key, Color defaultValue)` | 尝试从字符环境参数中读取颜色值。 返回：最终颜色值。 |
| 方法 | `float GetFloat(CharFXTransform transform, string key, float defaultValue)` | 尝试从字符环境参数中读取浮点值。 返回：最终浮点值；当环境参数不存在，或类型既不是 `Type.Float` 也不是 `Type.Int` 时返回默认值。 |
| 方法 | `void ApplyVisibility(CharFXTransform transform, bool defaultValue)` | 从字符环境参数中应用可见性开关。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextEffectBase.GodotInternal` {#type-gframework-godot-text-effects-richtexteffectbase-godotinternal}

`protected static class RichTextEffectBase.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextEffectBase.MethodName` {#type-gframework-godot-text-effects-richtexteffectbase-methodname}

`public class RichTextEffectBase.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName ApplyVisibility` | — |
| 字段 | `static readonly StringName GetBool` | — |
| 字段 | `static readonly StringName GetColor` | — |
| 字段 | `static readonly StringName GetFloat` | — |

### `RichTextEffectBase.PropertyName` {#type-gframework-godot-text-effects-richtexteffectbase-propertyname}

`public class RichTextEffectBase.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName bbcode` | — |
| 字段 | `static readonly StringName TagName` | — |

### `RichTextEffectBase.SignalName` {#type-gframework-godot-text-effects-richtexteffectbase-signalname}

`public class RichTextEffectBase.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `RichTextFadeInEffect` {#type-gframework-godot-text-effects-richtextfadeineffect}

`public class RichTextFadeInEffect`

为文本提供逐字符淡入效果。

> 初始化淡入效果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextFadeInEffect(bool animatedEffectsEnabled)` | 为文本提供逐字符淡入效果。 |
| 属性 | `string TagName { get; }` | 获取标签名。 |
| 方法 | `bool _ProcessCustomFX(CharFXTransform charFx)` | 应用淡入动画。 返回：始终返回 `true`。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextFadeInEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextfadeineffect-godotinternal}

`protected static class RichTextFadeInEffect.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextFadeInEffect.MethodName` {#type-gframework-godot-text-effects-richtextfadeineffect-methodname}

`public class RichTextFadeInEffect.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ProcessCustomFX` | — |

### `RichTextFadeInEffect.PropertyName` {#type-gframework-godot-text-effects-richtextfadeineffect-propertyname}

`public class RichTextFadeInEffect.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _animatedEffectsEnabled` | — |
| 字段 | `static readonly StringName TagName` | — |

### `RichTextFadeInEffect.SignalName` {#type-gframework-godot-text-effects-richtextfadeineffect-signalname}

`public class RichTextFadeInEffect.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `RichTextFlyInEffect` {#type-gframework-godot-text-effects-richtextflyineffect}

`public class RichTextFlyInEffect`

为文本提供逐字符飞入效果。

> 初始化飞入效果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextFlyInEffect(bool animatedEffectsEnabled)` | 为文本提供逐字符飞入效果。 |
| 属性 | `string TagName { get; }` | 获取标签名。 |
| 方法 | `bool _ProcessCustomFX(CharFXTransform charFx)` | 应用飞入动画。 返回：始终返回 `true`。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextFlyInEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextflyineffect-godotinternal}

`protected static class RichTextFlyInEffect.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextFlyInEffect.MethodName` {#type-gframework-godot-text-effects-richtextflyineffect-methodname}

`public class RichTextFlyInEffect.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ProcessCustomFX` | — |
| 字段 | `static readonly StringName EaseOutQuad` | — |

### `RichTextFlyInEffect.PropertyName` {#type-gframework-godot-text-effects-richtextflyineffect-propertyname}

`public class RichTextFlyInEffect.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _animatedEffectsEnabled` | — |
| 字段 | `static readonly StringName TagName` | — |

### `RichTextFlyInEffect.SignalName` {#type-gframework-godot-text-effects-richtextflyineffect-signalname}

`public class RichTextFlyInEffect.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `RichTextGoldEffect` {#type-gframework-godot-text-effects-richtextgoldeffect}

`public class RichTextGoldEffect`

为文本应用金色语义高亮。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextGoldEffect()` | — |
| 属性 | `string TagName { get; }` | 获取标签名。 |
| 方法 | `bool _ProcessCustomFX(CharFXTransform charFx)` | 应用金色颜色效果。 返回：始终返回 `true`。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextGoldEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextgoldeffect-godotinternal}

`protected static class RichTextGoldEffect.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextGoldEffect.MethodName` {#type-gframework-godot-text-effects-richtextgoldeffect-methodname}

`public class RichTextGoldEffect.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ProcessCustomFX` | — |

### `RichTextGoldEffect.PropertyName` {#type-gframework-godot-text-effects-richtextgoldeffect-propertyname}

`public class RichTextGoldEffect.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName TagName` | — |

### `RichTextGoldEffect.SignalName` {#type-gframework-godot-text-effects-richtextgoldeffect-signalname}

`public class RichTextGoldEffect.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `RichTextGreenEffect` {#type-gframework-godot-text-effects-richtextgreeneffect}

`public class RichTextGreenEffect`

为文本应用绿色语义高亮。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextGreenEffect()` | — |
| 属性 | `string TagName { get; }` | 获取标签名。 |
| 方法 | `bool _ProcessCustomFX(CharFXTransform charFx)` | 应用绿色颜色效果。 返回：始终返回 `true`。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextGreenEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextgreeneffect-godotinternal}

`protected static class RichTextGreenEffect.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextGreenEffect.MethodName` {#type-gframework-godot-text-effects-richtextgreeneffect-methodname}

`public class RichTextGreenEffect.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ProcessCustomFX` | — |

### `RichTextGreenEffect.PropertyName` {#type-gframework-godot-text-effects-richtextgreeneffect-propertyname}

`public class RichTextGreenEffect.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName TagName` | — |

### `RichTextGreenEffect.SignalName` {#type-gframework-godot-text-effects-richtextgreeneffect-signalname}

`public class RichTextGreenEffect.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `RichTextJitterEffect` {#type-gframework-godot-text-effects-richtextjittereffect}

`public class RichTextJitterEffect`

为文本提供抖动效果。

> 默认注册表会在每次宿主刷新时为该效果创建独立实例。 `RichTextJitterEffect._ProcessCustomFX(CharFXTransform)` 内部会复用并修改 `RichTextJitterEffect._noise` 的 Seed，因此该类型假定 Godot 在主线程顺序 执行字符效果，不支持跨多个 `RichTextLabel` 共享同一实例，也不保证并发调用下的线程安全。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextJitterEffect(bool animatedEffectsEnabled)` | 初始化抖动效果。 |
| 属性 | `string TagName { get; }` | 获取标签名。 |
| 方法 | `bool _ProcessCustomFX(CharFXTransform charFx)` | 应用抖动位移。 返回：始终返回 `true`。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextJitterEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextjittereffect-godotinternal}

`protected static class RichTextJitterEffect.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextJitterEffect.MethodName` {#type-gframework-godot-text-effects-richtextjittereffect-methodname}

`public class RichTextJitterEffect.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ProcessCustomFX` | — |

### `RichTextJitterEffect.PropertyName` {#type-gframework-godot-text-effects-richtextjittereffect-propertyname}

`public class RichTextJitterEffect.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _animatedEffectsEnabled` | — |
| 字段 | `static readonly StringName _noise` | — |
| 字段 | `static readonly StringName TagName` | — |

### `RichTextJitterEffect.SignalName` {#type-gframework-godot-text-effects-richtextjittereffect-signalname}

`public class RichTextJitterEffect.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `RichTextRedEffect` {#type-gframework-godot-text-effects-richtextredeffect}

`public class RichTextRedEffect`

为文本应用红色语义高亮。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextRedEffect()` | — |
| 属性 | `string TagName { get; }` | 获取标签名。 |
| 方法 | `bool _ProcessCustomFX(CharFXTransform charFx)` | 应用红色颜色效果。 返回：始终返回 `true`。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextRedEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextredeffect-godotinternal}

`protected static class RichTextRedEffect.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextRedEffect.MethodName` {#type-gframework-godot-text-effects-richtextredeffect-methodname}

`public class RichTextRedEffect.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ProcessCustomFX` | — |

### `RichTextRedEffect.PropertyName` {#type-gframework-godot-text-effects-richtextredeffect-propertyname}

`public class RichTextRedEffect.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName TagName` | — |

### `RichTextRedEffect.SignalName` {#type-gframework-godot-text-effects-richtextredeffect-signalname}

`public class RichTextRedEffect.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `RichTextSineEffect` {#type-gframework-godot-text-effects-richtextsineeffect}

`public class RichTextSineEffect`

为文本提供正弦波形的上下漂浮效果。

> 初始化正弦效果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RichTextSineEffect(bool animatedEffectsEnabled)` | 为文本提供正弦波形的上下漂浮效果。 |
| 属性 | `string TagName { get; }` | 获取标签名。 |
| 方法 | `bool _ProcessCustomFX(CharFXTransform charFx)` | 应用正弦位移。 返回：始终返回 `true`。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `RichTextSineEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextsineeffect-godotinternal}

`protected static class RichTextSineEffect.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextSineEffect.MethodName` {#type-gframework-godot-text-effects-richtextsineeffect-methodname}

`public class RichTextSineEffect.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ProcessCustomFX` | — |

### `RichTextSineEffect.PropertyName` {#type-gframework-godot-text-effects-richtextsineeffect-propertyname}

`public class RichTextSineEffect.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _animatedEffectsEnabled` | — |
| 字段 | `static readonly StringName TagName` | — |

### `RichTextSineEffect.SignalName` {#type-gframework-godot-text-effects-richtextsineeffect-signalname}

`public class RichTextSineEffect.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

## `GFramework.Godot.Typography` {#ns-gframework-godot-typography}

### `GodotFontRole` {#type-gframework-godot-typography-godotfontrole}

`public enum GodotFontRole`

内置默认语义字号角色枚举，供未定义自定义角色枚举的宿主直接配合 `GodotTextScaleCoordinator` 使用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Body` | 标准正文与按钮文本。 |
| 字段 | `Caption` | 辅助说明或脚注小字。 |
| 字段 | `Display` | 横幅与主视觉展示大字。 |
| 字段 | `NumericHud` | HUD 数值与等宽计数显示。 |
| 字段 | `Subtitle` | 次级标题或分区标题。 |
| 字段 | `Title` | 主标题或弹窗标题。 |

### `GodotLocaleFontStack` {#type-gframework-godot-typography-godotlocalefontstack}

`public sealed class GodotLocaleFontStack`

语言感知的 Godot 字体回退栈协调器： 按当前语言代码重排 `FontVariation` 的主字体与回退链顺序（就地更新而不破坏已绑定主题引用与 OpenType 字重轴）， 并可选订阅 `ILocalizationService.LocaleChanged` 自动同步。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLocaleFontStack()` | — |
| 属性 | `float CurrentTextScale { get; }` | 获取最近一次应用的文字缩放倍率（默认 `1.0f`）。 |
| 属性 | `string CurrentLocale { get; }` | 获取最近一次应用的语言代码。 |
| 方法 | `int ComputeScaledFontSize(int baseSize, float scale, int minSize, int maxSize)` | 按基字号与缩放倍率计算夹取后的整数像素字号（纯托管静态方法，便于单元测试）。 返回：夹取后的目标整数像素字号。 |
| 方法 | `IReadOnlyList<string> ResolveFallbackOrder(string? locale, IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides)` | 根据语言代码解析匹配的字体键顺序：先尝试完整语言码（如 `zh-CN` / `zh_CN`），再尝试主语言前缀（如 `zh`），最后回退至默认顺序。 返回：按优先级排列的字体键列表。 |
| 方法 | `string ResolveLocaleFamily(string? locale)` | 将语言代码归一为规范的主语言家族标识（如 `zh_CN` -&gt; `zh`，`en-US` -&gt; `en`）。 返回：小写主语言家族标识；空白时返回空字符串。 |
| 方法 | `void ApplyTextScale(float textScale)` | 按给定缩放倍率同步更新所有已注册控件的字号覆写。 |
| 方法 | `void Bind(ILocalizationService localization)` | 绑定到统一本地化服务，立即按当前语言同步所有已注册字体槽位，并在后续语言切换时自动刷新。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void RegisterFontScaleTarget(Control control, int baseFontSize)` | 注册一个接受统一文字缩放管理的控件及其基准字号，后续调用 `GodotLocaleFontStack.ApplyTextScale(float)` 时自动更新其 `font_size` 主题覆写。 |
| 方法 | `void RegisterVariation(FontVariation variation, IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides, Func<string, Font?>? fontLoader)` | 注册一个由本栈托管的 `FontVariation` 槽位，每次语言切换时自动按解析出的字体顺序就地刷新其主字体与回退链。 |
| 方法 | `void SyncLocale(string locale)` | 按指定语言代码立即同步所有已注册字体槽位；对尚未成功应用的槽位保留同语言重试能力。 |
| 方法 | `void Unbind()` | 解除与本地化服务的语言变更事件订阅。 |

### `GodotTextScaleCoordinator` {#type-gframework-godot-typography-godottextscalecoordinator}

`public static class GodotTextScaleCoordinator`

非泛型静态入口与默认工厂，提供开箱即用的内置语义字号表以及画布绘制字号钳制工具。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GodotTextScaleCoordinator<GodotFontRole, GodotTextScalePreset> CreateDefault(GodotTextScalePreset initialPreset, Func<GodotFontRole, Font?>? roleFontResolver, Func<Font?>? defaultFontResolver, IReadOnlyList<StringName>? regularFontThemeTypes, IReadOnlyList<ValueTuple<StringName, GodotFontRole>>? scaledThemeTypes)` | 使用内置 `GodotFontRole` 与 `GodotTextScalePreset` 枚举创建默认文字缩放协调器。 返回：配置完成的默认协调器实例。 |
| 方法 | `GodotTextScalePreset NormalizeDefaultPreset(GodotTextScalePreset preset)` | 规范化默认字号档位枚举值，防止越界反序列化值。 返回：合法档位枚举值。 |
| 方法 | `int ResolveCanvasSize(int baseSize, float scale, int minSize, int maxSize)` | 将画布绘制字号按指定倍率缩放后安全钳制到 `[minSize, maxSize]`。 返回：缩放并钳制后的像素字号。 |
| 方法 | `int ResolveCanvasSize(int baseSize, int minSize, int maxSize)` | 将画布绘制字号安全钳制到合法像素区间 `[minSize, maxSize]`（当区间反转时自动对齐上界）。 返回：安全钳制后的像素字号。 |
| 方法 | `int ResolveDefaultSize(GodotFontRole role, GodotTextScalePreset preset)` | 按内置默认语义阶梯解析指定角色与档位的像素字号。 返回：像素字号。 |

### `GodotTextScaleCoordinator<TRole, TPreset>` {#type-gframework-godot-typography-godottextscalecoordinator-2}

`public sealed class GodotTextScaleCoordinator<TRole, TPreset>`

泛型 UI 语义字号与实时档位缩放协调器： 统一驱动活跃 `Theme` 的默认控件字号与已注册 `Control` 实例的语义角色字号/字体覆写， 并在控件退出场景树时自动注销追踪以避免句柄泄漏。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTextScaleCoordinator(TPreset initialPreset, TRole defaultBodyRole, Func<TRole, TPreset, int> sizeResolver, Func<TPreset, TPreset>? presetNormalizer, Func<TRole, Font?>? roleFontResolver, Func<Font?>? defaultFontResolver, IReadOnlyList<StringName>? regularFontThemeTypes, IReadOnlyList<ValueTuple<StringName, TRole>>? scaledThemeTypes)` | 初始化 UI 文字缩放协调器。 |
| 属性 | `TPreset CurrentPreset { get; }` | 获取当前生效的全局文字字号档位。 |
| 方法 | `int ResolveCanvasSize(int baseSize, int minSize, int maxSize)` | 根据当前档位相对于初始基准档位的正文缩放倍率，为画布绘制（如 `CanvasItem.DrawString`）解析并钳制像素字号。 返回：按当前文字档位缩放并钳制至 `[minSize, maxSize]` 的像素字号。 |
| 方法 | `int ResolveSize(TRole role)` | 解析当前档位下指定语义角色的像素字号。 返回：解析后的像素字号。 |
| 方法 | `int ResolveSize(TRole role, TPreset preset)` | 解析指定档位与语义角色的像素字号。 返回：解析后的像素字号。 |
| 方法 | `void Apply(Control control, TRole role)` | 为单个控件应用语义字号与可选角色字体，并登记安全的 `Node.TreeExiting` 自动注销追踪。 |
| 方法 | `void RefreshSceneTree()` | 立即按当前档位刷新活跃主题与所有已追踪控件（例如语言字体栈变更后）。 |
| 方法 | `void SetPreset(TPreset preset, bool applyToSceneTree)` | 切换全局文字缩放档位，同步更新所有活跃主题与已追踪控件，并在档位变化时触发 `GodotTextScaleCoordinator<T1, T2>.TextSizeChanged`。 |
| 事件 | `event EventHandler? TextSizeChanged` | 当全局文字档位发生实际变更后触发。 |

### `GodotTextScalePreset` {#type-gframework-godot-typography-godottextscalepreset}

`public enum GodotTextScalePreset`

内置默认全局文字缩放档位枚举。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Compact` | 紧凑档位（约 0.90x）。 |
| 字段 | `ExtraLarge` | 特大号无障碍档位（约 1.30x）。 |
| 字段 | `Large` | 大号无障碍档位（约 1.15x）。 |
| 字段 | `Standard` | 标准默认档位（1.00x）。 |

## `GFramework.Godot.UI` {#ns-gframework-godot-ui}

### `ConfirmDialogArgs` {#type-gframework-godot-ui-confirmdialogargs}

`public sealed class ConfirmDialogArgs`

内置确认对话框的打开参数（标题、正文、按钮文案与危险操作语义）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ConfirmDialogArgs(string Title, string Message, string ConfirmText, string CancelText, bool IsDestructive, string? SecondaryText)` | 内置确认对话框的打开参数（标题、正文、按钮文案与危险操作语义）。 |
| 属性 | `bool IsDestructive { get; init; }` | 指示确认操作是否具有破坏性（如重置存档、放弃进度），开启后默认聚焦取消按钮并应用警示样式。 |
| 属性 | `string CancelText { get; init; }` | 取消按钮显示文本（默认 `"Cancel"`）。 |
| 属性 | `string ConfirmText { get; init; }` | 确认按钮显示文本（默认 `"OK"`）。 |
| 属性 | `string Message { get; init; }` | 对话框正文提示内容。 |
| 属性 | `string Title { get; init; }` | 对话框标题。 |
| 属性 | `string? SecondaryText { get; init; }` | 可选的第三按钮文案（如三态对话框中的“放弃更改”）；为空时渲染标准双按钮确认框。 |

### `ConfirmDialogChoice` {#type-gframework-godot-ui-confirmdialogchoice}

`public enum ConfirmDialogChoice`

表示三态确认对话框（如“保存 / 放弃 / 取消”）的玩家选择结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Cancelled` | 取消或通过 Escape 关闭对话框。 |
| 字段 | `Confirmed` | 点击主确认按钮。 |
| 字段 | `Secondary` | 点击次级第三按钮（如“不保存直接退出”）。 |

### `ControlAnchorLayout` {#type-gframework-godot-ui-controlanchorlayout}

`public readonly struct ControlAnchorLayout`

表示控件四角锚定所需的四组锚点与偏移量（纯托管数学结构）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ControlAnchorLayout(float AnchorLeft, float AnchorTop, float AnchorRight, float AnchorBottom, float OffsetLeft, float OffsetTop, float OffsetRight, float OffsetBottom)` | 表示控件四角锚定所需的四组锚点与偏移量（纯托管数学结构）。 |
| 属性 | `float AnchorBottom { get; init; }` | 下锚点。 |
| 属性 | `float AnchorLeft { get; init; }` | 左锚点。 |
| 属性 | `float AnchorRight { get; init; }` | 右锚点。 |
| 属性 | `float AnchorTop { get; init; }` | 上锚点。 |
| 属性 | `float OffsetBottom { get; init; }` | 下偏移。 |
| 属性 | `float OffsetLeft { get; init; }` | 左偏移。 |
| 属性 | `float OffsetRight { get; init; }` | 右偏移。 |
| 属性 | `float OffsetTop { get; init; }` | 上偏移。 |

### `GodotAnchoredPopover` {#type-gframework-godot-ui-godotanchoredpopover}

`public class GodotAnchoredPopover`

锚定于目标控件矩形旁的自动防越界浮层容器（`PanelContainer`）： 使用 `GodotUiLayoutMeasure.ComputeClampedPopoverRect(Rect2, Vector2, Rect2, float, float)` 自动翻转上下位置并夹取在视口边界内， 支持点击外部区域或按 Escape 自动关闭。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAnchoredPopover()` | — |
| 属性 | `bool DismissOnOutsideClick { get; set; }` | 获取或设置是否在点击浮层外部或按下 Escape 时自动关闭（默认 `true`）。 |
| 属性 | `float AnchorGap { get; set; }` | 获取或设置浮层与锚点控件之间的间距（像素，默认 `6f`）。 |
| 属性 | `float ViewportMargin { get; set; }` | 获取或设置浮层与视口边缘之间的安全留白（像素，默认 `8f`）。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void Dismiss()` | 隐藏浮层并触发 `GodotAnchoredPopover.Dismissed` 事件。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void ShowAnchoredTo(Control anchor)` | 相对于指定锚点控件显示并自动定位浮层。 |
| 方法 | `void ShowAtAnchorRect(Rect2 anchorRect)` | 相对于指定全局矩形显示并自动定位浮层。 |
| 事件 | `event EventHandler? Dismissed` | 当浮层被关闭隐藏时触发。 |

### `GodotAnchoredPopover.GodotInternal` {#type-gframework-godot-ui-godotanchoredpopover-godotinternal}

`protected static class GodotAnchoredPopover.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotAnchoredPopover.MethodName` {#type-gframework-godot-ui-godotanchoredpopover-methodname}

`public class GodotAnchoredPopover.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName Dismiss` | — |
| 字段 | `static readonly StringName ShowAnchoredTo` | — |
| 字段 | `static readonly StringName ShowAtAnchorRect` | — |

### `GodotAnchoredPopover.PropertyName` {#type-gframework-godot-ui-godotanchoredpopover-propertyname}

`public class GodotAnchoredPopover.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName AnchorGap` | — |
| 字段 | `static readonly StringName DismissOnOutsideClick` | — |
| 字段 | `static readonly StringName ViewportMargin` | — |

### `GodotAnchoredPopover.SignalName` {#type-gframework-godot-ui-godotanchoredpopover-signalname}

`public class GodotAnchoredPopover.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotButtonFeedback` {#type-gframework-godot-ui-godotbuttonfeedback}

`public sealed class GodotButtonFeedback`

单个按钮的交互反馈绑定。重复绑定复用同一实例，节点退出时复位。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GodotButtonFeedback Attach(BaseButton button, float hoverScale, float pressedScale, Func<bool>? reducedMotion, Action<bool, bool, bool>? render)` | 绑定悬停、聚焦与按压。提供 render 时仅报告三种状态，不改动控件布局。 返回：已有或新建的绑定，调用 Dispose 解除绑定。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void Reset()` | 立即取消按压反馈，可在切换减少动态选项时调用。 |

### `GodotConfirmDialog` {#type-gframework-godot-ui-godotconfirmdialog}

`public class GodotConfirmDialog`

基于纯 `Control` 的可主题化确认对话框，避免原生 `ConfirmationDialog` 弹出子窗口破坏全屏样式与聚焦。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotConfirmDialog(ConfirmDialogArgs args, UiDialogContext<bool> context, GodotConfirmDialogOptions? options)` | 使用打开参数、布尔结果上下文与可选样式选项初始化双态确认对话框。 |
| 构造函数 | `GodotConfirmDialog(ConfirmDialogArgs args, UiDialogContext<ConfirmDialogChoice> context, GodotConfirmDialogOptions? options)` | 使用打开参数、三态选择上下文与可选样式选项初始化三态确认对话框（支持确认 / 次级操作 / 取消）。 |
| 方法 | `bool IsConfirmDebounced(ulong openedAtMsec, ulong nowMsec, int debounceMs)` | 判定当前时间戳是否仍处于打开后的确认防抖保护期内（纯托管可测试辅助）。 返回：仍处于防抖期内应忽略确认点击时返回 `true`。 |
| 方法 | `Control? GetInitialFocusControl()` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<ConfirmDialogChoice> ShowStandaloneAsync(Node parent, ConfirmDialogArgs args, GodotConfirmDialogOptions? options, CancellationToken cancellationToken)` | 无需通过 `IUiService` 路由注册，直接在指定父节点下弹出带半透明遮罩与焦点陷阱的独立确认对话框， 等待玩家选择（确认 / 次级 / 取消）并自动清理节点与恢复先前焦点。 返回：玩家选择的 `ConfirmDialogChoice`。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `GodotConfirmDialog.GodotInternal` {#type-gframework-godot-ui-godotconfirmdialog-godotinternal}

`protected static class GodotConfirmDialog.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotConfirmDialog.MethodName` {#type-gframework-godot-ui-godotconfirmdialog-methodname}

`public class GodotConfirmDialog.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Notification` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName BuildVisualTree` | — |
| 字段 | `static readonly StringName CreateActionButton` | — |
| 字段 | `static readonly StringName CreateDefaultPanelStyle` | — |
| 字段 | `static readonly StringName CreateMessageLabel` | — |
| 字段 | `static readonly StringName CreateTitleLabel` | — |
| 字段 | `static readonly StringName GetInitialFocusControl` | — |
| 字段 | `static readonly StringName IsConfirmDebounced` | — |
| 字段 | `static readonly StringName PlayOptionalCue` | — |
| 字段 | `static readonly StringName UpdateResponsiveWidth` | — |

### `GodotConfirmDialog.PropertyName` {#type-gframework-godot-ui-godotconfirmdialog-propertyname}

`public class GodotConfirmDialog.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _cancelButton` | — |
| 字段 | `static readonly StringName _completed` | — |
| 字段 | `static readonly StringName _confirmButton` | — |
| 字段 | `static readonly StringName _messageLabel` | — |
| 字段 | `static readonly StringName _openedAtTicksMsec` | — |
| 字段 | `static readonly StringName _panel` | — |
| 字段 | `static readonly StringName _secondaryButton` | — |
| 字段 | `static readonly StringName _submitting` | — |

### `GodotConfirmDialog.SignalName` {#type-gframework-godot-ui-godotconfirmdialog-signalname}

`public class GodotConfirmDialog.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotConfirmDialogControls` {#type-gframework-godot-ui-godotconfirmdialogcontrols}

`public sealed class GodotConfirmDialogControls`

暴露 `GodotConfirmDialog` 构建完成后的核心控件引用集合（含可选次级按钮），供外部自定义样式与辅助功能装饰。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotConfirmDialogControls(PanelContainer Panel, Label TitleLabel, Label MessageLabel, Button PrimaryButton, Button? SecondaryButton, Button CancelButton)` | 暴露 `GodotConfirmDialog` 构建完成后的核心控件引用集合（含可选次级按钮），供外部自定义样式与辅助功能装饰。 |
| 属性 | `Button CancelButton { get; init; }` | 取消按钮。 |
| 属性 | `Button PrimaryButton { get; init; }` | 主确认按钮。 |
| 属性 | `Button? SecondaryButton { get; init; }` | 可选三态次级按钮；双态对话框下为 `null`。 |
| 属性 | `Label MessageLabel { get; init; }` | 正文提示标签。 |
| 属性 | `Label TitleLabel { get; init; }` | 标题标签。 |
| 属性 | `PanelContainer Panel { get; init; }` | 对话框根面板容器。 |

### `GodotConfirmDialogOptions` {#type-gframework-godot-ui-godotconfirmdialogoptions}

`public sealed class GodotConfirmDialogOptions`

配置 `GodotConfirmDialog` 的主题样式、主题变体、尺寸约束、确认防抖、弹出动效与音效反馈。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotConfirmDialogOptions()` | — |
| 属性 | `Action<GodotConfirmDialogControls>? CustomizeDialogControls { get; init; }` | 获取或设置结构化控件装饰回调（暴露主确认、可选次级按钮、取消按钮与面板），在控件树构建完成后触发。 |
| 属性 | `Action<PanelContainer, Label, Label, Button, Button>? CustomizeControls { get; set; }` | 获取或设置兼容旧版五参数签名的自定义控件装饰回调，在控件树构建完成后触发。 |
| 属性 | `bool AnimatePopup { get; init; }` | 获取或设置对话框弹出时是否播放微缩放弹出动效（默认 `true`，自动尊重 `GodotUiMotion.GlobalReducedMotion`）。 |
| 属性 | `float MaxWidth { get; set; }` | 获取或设置对话框面板最大宽度（像素，默认 `560f`）。 |
| 属性 | `float MinWidth { get; set; }` | 获取或设置对话框面板最小宽度（像素，默认 `420f`）。 |
| 属性 | `IAudioCuePlayer? AudioCuePlayer { get; init; }` | 获取或设置可选的音效播放器，用于在打开、确认或取消时播放已注册提示音。 |
| 属性 | `int ConfirmDebounceMs { get; init; }` | 获取或设置确认/次级按钮打开后的防误触防抖时长（毫秒，默认 `300`；设为 `0` 可禁用）。 |
| 属性 | `string MessageThemeTypeVariation { get; set; }` | 获取或设置正文标签的主题类型变体名称（默认 `"ConfirmDialogMessage"`）。 |
| 属性 | `string TitleThemeTypeVariation { get; set; }` | 获取或设置标题标签的主题类型变体名称（默认 `"ConfirmDialogTitle"`）。 |
| 属性 | `string? CancelButtonThemeTypeVariation { get; set; }` | 获取或设置取消按钮的主题类型变体名称。 |
| 属性 | `string? CancelCueId { get; init; }` | 获取或设置取消操作时播放的可选音效键。 |
| 属性 | `string? ConfirmButtonThemeTypeVariation { get; set; }` | 获取或设置普通确认按钮的主题类型变体名称。 |
| 属性 | `string? ConfirmCueId { get; init; }` | 获取或设置确认/次级操作时播放的可选音效键。 |
| 属性 | `string? DestructiveButtonThemeTypeVariation { get; set; }` | 获取或设置危险确认按钮的主题类型变体名称。 |
| 属性 | `string? OpenCueId { get; init; }` | 获取或设置打开对话框时播放的可选音效键。 |
| 属性 | `string? PanelThemeTypeVariation { get; init; }` | 获取或设置对话框面板的主题类型变体名称；非空且未显式提供 `GodotConfirmDialogOptions.PanelStyle` 时交由主题变体渲染。 |
| 属性 | `string? SecondaryButtonThemeTypeVariation { get; set; }` | 获取或设置三态对话框次级操作按钮的主题类型变体名称。 |
| 属性 | `StyleBox? PanelStyle { get; set; }` | 获取或设置可选面板背景样式；为空时使用主题变体或内置深色卡片样式。 |

### `GodotControlAnchors` {#type-gframework-godot-ui-godotcontrolanchors}

`public static class GodotControlAnchors`

原子化四角固定锚点辅助工具：一步同步写入全部四个锚点与偏移量， 彻底避免裸调用 `Control.SetAnchorsPreset` 遗留过期偏移量导致的控件坍缩或错位。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ControlAnchorLayout ComputeBottomLeft(Vector2 size, float marginX, float marginY)` | 计算锚定到左下角所需的锚点与偏移量（纯托管数学函数）。 返回：完整锚点与偏移布局。 |
| 方法 | `ControlAnchorLayout ComputeBottomRight(Vector2 size, float marginX, float marginY)` | 计算锚定到右下角所需的锚点与偏移量（纯托管数学函数）。 返回：完整锚点与偏移布局。 |
| 方法 | `ControlAnchorLayout ComputeTopLeft(Vector2 size, float marginX, float marginY)` | 计算锚定到左上角所需的锚点与偏移量（纯托管数学函数）。 返回：完整锚点与偏移布局。 |
| 方法 | `ControlAnchorLayout ComputeTopRight(Vector2 size, float marginX, float marginY)` | 计算锚定到右上角所需的锚点与偏移量（纯托管数学函数）。 返回：完整锚点与偏移布局。 |
| 方法 | `void PinBottomLeft(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器左下角并同步设置偏移量与增长方向。 |
| 方法 | `void PinBottomRight(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器右下角并同步设置偏移量与增长方向。 |
| 方法 | `void PinTopLeft(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器左上角并同步设置偏移量与增长方向。 |
| 方法 | `void PinTopRight(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器右上角并同步设置偏移量与增长方向。 |

### `GodotControllerFamily` {#type-gframework-godot-ui-godotcontrollerfamily}

`public enum GodotControllerFamily`

标识当前活跃的 UI 与游戏控制输入设备家族，用于驱动动态按键图标（Glyph）切换与提示文案。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `GenericGamepad` | 其他未归类的通用手柄。 |
| 字段 | `KeyboardMouse` | 键盘与鼠标。 |
| 字段 | `Nintendo` | Nintendo Switch / Pro / Joy-Con 布局手柄。 |
| 字段 | `PlayStation` | PlayStation DualShock / DualSense 布局手柄。 |
| 字段 | `SteamDeck` | Steam Deck 内置或 Steam 虚拟手柄布局。 |
| 字段 | `Xbox` | Xbox / XInput 布局手柄。 |

### `GodotControllerFamilyChangedEventArgs` {#type-gframework-godot-ui-godotcontrollerfamilychangedeventargs}

`public sealed class GodotControllerFamilyChangedEventArgs`

当活跃输入控制器家族发生变化时发布的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotControllerFamilyChangedEventArgs(GodotControllerFamily previousFamily, GodotControllerFamily currentFamily, int? deviceIndex, string? deviceName)` | 当活跃输入控制器家族发生变化时发布的事件参数。 |
| 属性 | `GodotControllerFamily CurrentFamily { get; }` | 获取切换后的控制器家族。 |
| 属性 | `GodotControllerFamily PreviousFamily { get; }` | 获取切换前的控制器家族。 |
| 属性 | `int? DeviceIndex { get; }` | 获取当前手柄设备索引；键盘鼠标输入时为 `null`。 |
| 属性 | `string DeviceName { get; }` | 获取宿主报告的设备名称。 |

### `GodotControllerFamilyDetector` {#type-gframework-godot-ui-godotcontrollerfamilydetector}

`public static class GodotControllerFamilyDetector`

根据 Godot `Input.GetJoyName` 与 `Input.GetJoyGuid` 返回的设备信息识别控制器家族。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GodotControllerFamily DetectFromJoyName(string? joyName, string? joyGuid)` | 根据手柄名称与可选 GUID 推断所属的 `GodotControllerFamily`。 返回：识别到的控制器家族；无法匹配时返回 `GodotControllerFamily.GenericGamepad`。 |

### `GodotFocusHelper` {#type-gframework-godot-ui-godotfocushelper}

`public static class GodotFocusHelper`

Godot 模态焦点陷阱与焦点保存/恢复辅助工具： 支持在活动模态子树内循环 Tab / Shift+Tab 焦点、在打开前保存当前焦点控件， 并在关闭时按“先前焦点 -&gt; 下层活动 UI -&gt; `SceneMountRoot` 下 HUD 控件”顺序安全恢复焦点。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool CanReceiveFocus(Control? control)` | 判断控件当前是否有效、在场景树内可见、未被禁用且允许接收焦点。 返回：可安全调用 `Control.GrabFocus()` 时返回 `true`。 |
| 方法 | `bool FocusFirstControl(Node root)` | 将焦点聚焦到指定子树的首选初始控件或首个可聚焦控件。 返回：成功聚焦到某个控件返回 `true`。 |
| 方法 | `bool HandleFocusTrapInput(Node modalRoot, InputEvent inputEvent)` | 拦截模态子树内的 Tab / Shift+Tab（或 `ui_focus_next` / `ui_focus_prev`）输入事件并执行焦点陷阱循环。 返回：已消费该事件并在模态内循环焦点时返回 `true`。 |
| 方法 | `bool RestoreFocusOrFallback(Control? previousOwner, Node? fallbackRoot, Node? sceneMountRoot, Node? viewportContext)` | 在模态关闭后尝试恢复先前焦点；若原焦点已失效或不可见，依次回退至 `fallbackRoot` 与 `sceneMountRoot`（例如挂载于玩法场景根节点下的 HUD 控件），全部不可用时释放残留无效焦点。 返回：成功恢复到有效焦点控件返回 `true`。 |
| 方法 | `bool TryCycleFocusInSubtree(Node modalRoot, bool backwards)` | 在模态子树内将焦点向前（Tab）或向后（Shift+Tab）循环移动一个位置；若当前焦点落在子树外则强制拉回子树首/末控件。 返回：成功将焦点移动至子树内有效控件时返回 `true`。 |
| 方法 | `Control? CaptureFocusOwner(Node? contextNode)` | 捕获当前视口中有效的焦点持有控件，供模态打开前保存。 返回：当前有效焦点控件；无焦点或未入树时返回 `null`。 |
| 方法 | `int ComputeNextFocusIndex(int currentIndex, int count, bool backwards)` | 计算循环焦点列表中下一个焦点目标的索引（纯托管数学函数）。 返回：下一个焦点索引；候选列表为空时返回 `-1`。 |
| 方法 | `IReadOnlyList<Control> CollectFocusableControls(Node root, bool includeClickOnly)` | 按前序遍历收集子树内所有可键盘聚焦的控件列表。 返回：可聚焦控件只读列表。 |
| 方法 | `TControl? SelectRestorableFocusTarget<TControl>(TControl? previousOwner, IEnumerable<TControl>? fallbackControls, IEnumerable<TControl>? sceneHudControls, Func<TControl, bool> canFocus)` | 从一组候选焦点索引中选出首个仍可接收焦点的项，体现“先前焦点 -&gt; 回退视图 -&gt; SceneMountRoot HUD”的确定性优先级（纯托管辅助）。 返回：选中的焦点目标；无可用目标时返回 `null`。 |

### `GodotFpsOverlay` {#type-gframework-godot-ui-godotfpsoverlay}

`public class GodotFpsOverlay`

轻量级顶层帧率角标浮层（`CanvasLayer`），隐藏时不执行每帧文本分配， 可供宿主直接挂载并绑定到设置项中的帧率显示开关。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotFpsOverlay()` | — |
| 属性 | `bool IsOverlayVisible { get; set; }` | 获取或设置浮层显隐状态；隐藏时自动停止 `_Process` 轮询。 |
| 属性 | `Color FontColor { get; set; }` | 获取或设置角标文本颜色。 |
| 属性 | `Control.LayoutPreset CornerPreset { get; set; }` | 获取或设置角标停靠预设（默认 `LayoutPreset.TopRight`）；修改后自动同步锚点与生长方向。 |
| 属性 | `double UpdateIntervalSeconds { get; set; }` | 获取或设置帧率文本刷新周期（秒），默认 `0.25` 秒。 |
| 属性 | `Func<double, RuntimePerformanceSnapshot?, bool, string>? CustomFormatter { get; set; }` | 获取或设置可选的自定义文本格式化器（参数为 FPS、性能快照与详细指标开关）。 |
| 属性 | `Func<string?>? ExtraLinesProvider { get; set; }` | 获取或设置可选的附加诊断行提供器；当返回非空白文本时将自动以换行方式追加在帧率文本下方。 修改或清空该属性会自动失效文本缓存并刷新显示。 |
| 属性 | `int FontSize { get; set; }` | 获取或设置角标文本字号（默认 `13`）。 |
| 属性 | `StyleBox? PanelStyle { get; set; }` | 获取或设置自定义角标背景样式；为空时使用内置深色半透明圆角样式。 |
| 属性 | `Vector2 Margin { get; set; }` | 获取或设置角标距屏幕边缘的像素外边距（默认 `(10, 10)`）。 |
| 方法 | `string FormatDiagnosticFps(double framesPerSecond, RuntimePerformanceSnapshot? snapshot, bool showDetails)` | 结合可选性能快照格式化精简诊断帧率文本；未启用详细指标或快照为空时退回 `GodotFpsOverlay.FormatFps(double)`。 返回：格式化后的显示文本。 |
| 方法 | `string FormatFps(double framesPerSecond)` | 格式化帧率显示字符串（纯托管辅助方法，便于测试与一致呈现）。 返回：格式化后的显示文本。 |
| 方法 | `string FormatOverlayText(double framesPerSecond, RuntimePerformanceSnapshot? snapshot, bool showDetails, Func<double, RuntimePerformanceSnapshot?, bool, string>? customFormatter, string? extraLines)` | 组合主帧率文本（可选使用自定义格式化器）与可选附加诊断行（纯托管辅助方法，便于单元测试）。 返回：最终用于展示的角标文本。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void AttachPerformanceMonitor(IRuntimePerformanceMonitor? monitor, bool showDetailedMetrics)` | 可选绑定运行时性能监控器以在角标上追加精简帧耗时与告警计数；未绑定或关闭详情时保持原有纯 FPS 输出。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `GodotFpsOverlay.GodotInternal` {#type-gframework-godot-ui-godotfpsoverlay-godotinternal}

`protected static class GodotFpsOverlay.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotFpsOverlay.MethodName` {#type-gframework-godot-ui-godotfpsoverlay-methodname}

`public class GodotFpsOverlay.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ApplyLabelTheme` | — |
| 字段 | `static readonly StringName ApplyPanelLayout` | — |
| 字段 | `static readonly StringName ApplyPanelTheme` | — |
| 字段 | `static readonly StringName CreateDefaultPanelStyle` | — |
| 字段 | `static readonly StringName EnsureLabel` | — |
| 字段 | `static readonly StringName FormatFps` | — |
| 字段 | `static readonly StringName IsBottomAligned` | — |
| 字段 | `static readonly StringName IsRightAligned` | — |
| 字段 | `static readonly StringName RefreshDisplay` | — |
| 字段 | `static readonly StringName SetLabelTextAndResize` | — |

### `GodotFpsOverlay.PropertyName` {#type-gframework-godot-ui-godotfpsoverlay-propertyname}

`public class GodotFpsOverlay.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _cornerPreset` | — |
| 字段 | `static readonly StringName _elapsed` | — |
| 字段 | `static readonly StringName _fontColor` | — |
| 字段 | `static readonly StringName _fontSize` | — |
| 字段 | `static readonly StringName _label` | — |
| 字段 | `static readonly StringName _lastDisplayedFps` | — |
| 字段 | `static readonly StringName _lastDisplayedText` | — |
| 字段 | `static readonly StringName _margin` | — |
| 字段 | `static readonly StringName _overlayVisible` | — |
| 字段 | `static readonly StringName _panel` | — |
| 字段 | `static readonly StringName _panelStyle` | — |
| 字段 | `static readonly StringName _showDetailedMetrics` | — |
| 字段 | `static readonly StringName CornerPreset` | — |
| 字段 | `static readonly StringName FontColor` | — |
| 字段 | `static readonly StringName FontSize` | — |
| 字段 | `static readonly StringName IsOverlayVisible` | — |
| 字段 | `static readonly StringName Margin` | — |
| 字段 | `static readonly StringName PanelStyle` | — |
| 字段 | `static readonly StringName UpdateIntervalSeconds` | — |

### `GodotFpsOverlay.SignalName` {#type-gframework-godot-ui-godotfpsoverlay-signalname}

`public class GodotFpsOverlay.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotInputGlyphResolver` {#type-gframework-godot-ui-godotinputglyphresolver}

`public sealed class GodotInputGlyphResolver`

按动作名称与当前控制器家族动态解析按键提示图标键（Glyph Key），支持按家族显式覆写、默认动作回退及规范化前缀回退。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotInputGlyphResolver()` | — |
| 方法 | `GodotInputGlyphResolver RegisterDefaultGlyph(string actionName, string glyphKey)` | 为指定动作注册跨家族通用回退图标键（当未配置具体家族覆写时使用）。 返回：当前解析器实例，便于链式配置。 |
| 方法 | `GodotInputGlyphResolver RegisterGlyph(string actionName, GodotControllerFamily family, string glyphKey)` | 为指定动作和控制器家族注册显式图标键覆写。 返回：当前解析器实例，便于链式配置。 |
| 方法 | `string GetFamilyPrefix(GodotControllerFamily family)` | 获取控制器家族对应的规范化图标键前缀。 返回：小写 ASCII 前缀标识。 |
| 方法 | `string ResolveGlyphKey(string actionName, GodotControllerFamily family)` | 解析指定输入动作在给定控制器家族下的图标键。 返回：优先返回精确的家族覆写键；其次返回通用默认覆写键；否则返回规范化格式 `"{familyPrefix}.{actionName}"`（例如 `"ps.ui_accept"`）。 |

### `GodotSafeAreaCalculator` {#type-gframework-godot-ui-godotsafeareacalculator}

`public static class GodotSafeAreaCalculator`

提供纯托管的屏幕安全区（刘海、圆角、状态栏与手势条）边距计算与视口缩放辅助方法。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `SafeAreaInsets CalculateInsets(Rect2I safeArea, Vector2I displaySize, SafeAreaInsets extraPadding, bool applyLeft, bool applyTop, bool applyRight, bool applyBottom)` | 根据物理屏幕尺寸与 `DisplayServer.GetDisplaySafeArea()` 返回的安全矩形计算四边安全边距， 并叠加可选的附加内边距。 返回：计算并钳制为非负值后的最终四边边距。 |
| 方法 | `SafeAreaInsets CalculateScaledInsets(Rect2I safeArea, Vector2I displaySize, Vector2 viewportSize, SafeAreaInsets extraPadding, bool applyLeft, bool applyTop, bool applyRight, bool applyBottom)` | 计算屏幕安全边距，并在显示分辨率与逻辑视口尺寸不一致时按比例缩放到视口坐标系后再叠加附加内边距。 返回：按视口比例缩放并叠加附加内边距后的四边边距。 |

### `GodotSafeAreaContainer` {#type-gframework-godot-ui-godotsafeareacontainer}

`public class GodotSafeAreaContainer`

基于 `MarginContainer` 的安全区自适应容器，自动读取 `DisplayServer.GetDisplaySafeArea()` 并叠加可选的自定义内边距，响应视口尺寸变化实时刷新四边外扩留白。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSafeAreaContainer()` | — |
| 属性 | `bool ApplyBottom { get; set; }` | 获取或设置是否应用底部安全区边距，默认 `true`。 |
| 属性 | `bool ApplyLeft { get; set; }` | 获取或设置是否应用左侧安全区边距，默认 `true`。 |
| 属性 | `bool ApplyRight { get; set; }` | 获取或设置是否应用右侧安全区边距，默认 `true`。 |
| 属性 | `bool ApplyTop { get; set; }` | 获取或设置是否应用顶部安全区边距，默认 `true`。 |
| 属性 | `bool ScaleToViewport { get; set; }` | 获取或设置是否将物理像素安全区按比例缩放到当前视口逻辑坐标，默认 `true`。 |
| 属性 | `SafeAreaInsets CurrentInsets { get; }` | 获取最近一次应用到容器上的最终四边边距。 |
| 属性 | `SafeAreaInsets ExtraPadding { get; set; }` | 获取或设置在屏幕安全区之上额外叠加的四边自定义内边距。 |
| 方法 | `void _EnterTree()` | 进入或重新加入场景树时幂等订阅当前视口尺寸变化并立即刷新安全区边距。 |
| 方法 | `void _ExitTree()` | 离开场景树时解绑视口尺寸变化信号，防止悬空委托。 |
| 方法 | `void _Ready()` | 进入场景树并就绪后确保视口已订阅并立即应用安全区边距。 |
| 方法 | `void RefreshSafeArea()` | 立即重新采样当前显示安全区并更新 `MarginContainer` 的四边主题常量覆盖值。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `GodotSafeAreaContainer.GodotInternal` {#type-gframework-godot-ui-godotsafeareacontainer-godotinternal}

`protected static class GodotSafeAreaContainer.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotSafeAreaContainer.MethodName` {#type-gframework-godot-ui-godotsafeareacontainer-methodname}

`public class GodotSafeAreaContainer.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName DisconnectViewport` | — |
| 字段 | `static readonly StringName EnsureViewportConnected` | — |
| 字段 | `static readonly StringName RefreshSafeArea` | — |

### `GodotSafeAreaContainer.PropertyName` {#type-gframework-godot-ui-godotsafeareacontainer-propertyname}

`public class GodotSafeAreaContainer.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _applyBottom` | — |
| 字段 | `static readonly StringName _applyLeft` | — |
| 字段 | `static readonly StringName _applyRight` | — |
| 字段 | `static readonly StringName _applyTop` | — |
| 字段 | `static readonly StringName _scaleToViewport` | — |
| 字段 | `static readonly StringName _subscribedViewport` | — |
| 字段 | `static readonly StringName ApplyBottom` | — |
| 字段 | `static readonly StringName ApplyLeft` | — |
| 字段 | `static readonly StringName ApplyRight` | — |
| 字段 | `static readonly StringName ApplyTop` | — |
| 字段 | `static readonly StringName ScaleToViewport` | — |

### `GodotSafeAreaContainer.SignalName` {#type-gframework-godot-ui-godotsafeareacontainer-signalname}

`public class GodotSafeAreaContainer.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotStickDeadzoneShaper` {#type-gframework-godot-ui-godotstickdeadzoneshaper}

`public static class GodotStickDeadzoneShaper`

提供摇杆单轴与二维径向死区整形、外圈饱和重映射与非线性响应曲线计算。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `float ShapeAxis(float rawValue, float innerDeadzone, float outerThreshold, float responseExponent)` | 对单个摇杆或扳机输入轴执行对称死区裁剪、范围重映射与响应曲线整形。 返回：整形后的有符号轴值，范围 `[-1, 1]`；非有限输入返回 `0`。 |
| 方法 | `Vector2 ShapeStick(Vector2 rawInput, float innerDeadzone, float outerThreshold, float responseExponent)` | 对二维摇杆向量执行径向（圆形）死区裁剪、外圈饱和归一化与响应曲线整形，同时保留方向角精度。 返回：整形后的二维摇杆向量，模长不超过 `1`；非有限输入返回 `Vector2.Zero`。 |
| 字段 | `const float DefaultInnerDeadzone` | 默认内圈死区阈值。 |
| 字段 | `const float DefaultOuterThreshold` | 默认外圈饱和阈值。 |
| 字段 | `const float DefaultResponseExponent` | 默认响应曲线指数（1.0 表示线性）。 |

### `GodotStyleBoxCache` {#type-gframework-godot-ui-godotstyleboxcache}

`public sealed class GodotStyleBoxCache`

有界量化 `StyleBoxFlat` 缓存（默认上限 `GodotStyleBoxCache.DefaultCapacity` = 512 条）： 将颜色按 8-bit RGBA、内边距与阴影偏移按 0.5px 量化后复用样式盒实例，消除高频 UI 刷新中的重复对象分配， 超出上限时按 FIFO 顺序淘汰最早条目并支持 `GodotStyleBoxCache.Clear()` 显式清空。

> 线程安全约定：本缓存供 Godot 主线程串行访问；多线程场景需由调用方外部同步。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotStyleBoxCache(int capacity)` | 初始化有界量化样式盒缓存。 |
| 属性 | `int Capacity { get; }` | 获取缓存最大容量上限。 |
| 属性 | `int Count { get; }` | 获取当前已缓存的样式盒数量。 |
| 属性 | `long Hits { get; }` | 获取累计命中次数。 |
| 属性 | `long Misses { get; }` | 获取累计未命中（新建）次数。 |
| 方法 | `StyleBoxFlat GetOrCreate(in GodotStyleBoxSpec spec)` | 按样式规格获取或创建量化缓存的 `StyleBoxFlat`。 返回：复用或新建的 `StyleBoxFlat` 实例。 |
| 方法 | `void Clear()` | 清空全部缓存条目并重置统计计数。 |
| 字段 | `const int DefaultCapacity` | 默认缓存上限条目数（512）。 |

### `GodotStyleBoxFactory` {#type-gframework-godot-ui-godotstyleboxfactory}

`public static class GodotStyleBoxFactory`

基于 `GodotThemeTokens` 构造一致的 `StyleBoxFlat` 与运行期 `Theme` 的样式工厂。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `float ApplyPaddingFloor(float padding, int borderWidth, float minClearance)` | 对单边内容内边距施加边框安全下限（`padding >= borderWidth + minClearance`）， 防止粗描边在运行时挤占或裁切容器内部文本与图标（纯托管数学函数）。 返回：满足边框安全下限后的最终内边距。 |
| 方法 | `StyleBoxFlat CreateButtonDisabled(GodotThemeTokens tokens)` | 根据主题令牌创建按钮禁用态样式。 返回：按钮禁用态 `StyleBoxFlat`。 |
| 方法 | `StyleBoxFlat CreateButtonHover(GodotThemeTokens tokens, bool accent)` | 根据主题令牌创建按钮悬停态样式。 返回：按钮悬停态 `StyleBoxFlat`。 |
| 方法 | `StyleBoxFlat CreateButtonNormal(GodotThemeTokens tokens, bool accent)` | 根据主题令牌创建默认按钮样式。 返回：按钮常规态 `StyleBoxFlat`。 |
| 方法 | `StyleBoxFlat CreateButtonPressed(GodotThemeTokens tokens, bool accent)` | 根据主题令牌创建按钮按下态样式。 返回：按钮按下态 `StyleBoxFlat`。 |
| 方法 | `StyleBoxFlat CreateCard(GodotThemeTokens tokens)` | 根据主题令牌创建浮层卡片/弹窗样式。 返回：浮层卡片 `StyleBoxFlat`。 |
| 方法 | `StyleBoxFlat CreateFlat(Color background, Color border, int borderWidth, int cornerRadius, float padX, float padY)` | 创建带边框、圆角与内容内边距的扁平样式盒。 返回：配置完成的 `StyleBoxFlat` 实例。 |
| 方法 | `StyleBoxFlat CreateFlat(in GodotStyleBoxSpec spec)` | 根据结构化 `GodotStyleBoxSpec` 构造支持逐边描边、阴影与内边距安全下限（`padding >= border + 2`）的 `StyleBoxFlat`。 返回：配置完成的 `StyleBoxFlat` 实例。 |
| 方法 | `StyleBoxFlat CreateFocusRing(GodotThemeTokens tokens)` | 根据主题令牌创建聚焦外环样式（透明填充 + 高亮描边）。 返回：聚焦环 `StyleBoxFlat`。 |
| 方法 | `StyleBoxFlat CreateInputField(GodotThemeTokens tokens)` | 根据主题令牌创建文本输入框样式。 返回：输入框常规态 `StyleBoxFlat`。 |
| 方法 | `StyleBoxFlat CreatePanel(GodotThemeTokens tokens)` | 根据主题令牌创建标准面板样式。 返回：面板 `StyleBoxFlat`。 |
| 方法 | `Theme BuildTheme(GodotThemeTokens tokens, Font? defaultFont)` | 根据主题令牌与可选默认字体生成可直接挂载到根控件的 `Theme`。 返回：配置好面板、按钮、标签与输入框样式的 `Theme`。 |

### `GodotStyleBoxSpec` {#type-gframework-godot-ui-godotstyleboxspec}

`public readonly struct GodotStyleBoxSpec`

描述支持逐边边框、圆角、内边距（带可选 `padding >= border + 2` 下限保护）与投影的扁平样式盒规格。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotStyleBoxSpec()` | 初始化默认规格（启用 `GodotStyleBoxSpec.EnforcePaddingFloor`）。 |
| 属性 | `bool EnforcePaddingFloor { get; init; }` | 获取或初始化是否对存在边框的各边强制应用 `padding >= border + 2` 安全下限（默认 `true`）。 |
| 属性 | `Color Background { get; init; }` | 获取或初始化填充背景色。 |
| 属性 | `Color Border { get; init; }` | 获取或初始化边框色。 |
| 属性 | `Color ShadowColor { get; init; }` | 获取或初始化阴影颜色（默认透明）。 |
| 属性 | `float PadBottom { get; init; }` | 获取或初始化底部内容内边距（像素）。 |
| 属性 | `float PadLeft { get; init; }` | 获取或初始化左侧内容内边距（像素）。 |
| 属性 | `float PadRight { get; init; }` | 获取或初始化右侧内容内边距（像素）。 |
| 属性 | `float PadTop { get; init; }` | 获取或初始化顶部内容内边距（像素）。 |
| 属性 | `int BorderBottom { get; init; }` | 获取或初始化下边框宽度（像素）。 |
| 属性 | `int BorderLeft { get; init; }` | 获取或初始化左边框宽度（像素）。 |
| 属性 | `int BorderRight { get; init; }` | 获取或初始化右边框宽度（像素）。 |
| 属性 | `int BorderTop { get; init; }` | 获取或初始化上边框宽度（像素）。 |
| 属性 | `int CornerRadius { get; init; }` | 获取或初始化四角圆角半径（像素）。 |
| 属性 | `int ShadowSize { get; init; }` | 获取或初始化阴影模糊半径（像素，默认 `0`）。 |
| 属性 | `Vector2 ShadowOffset { get; init; }` | 获取或初始化阴影偏移量（像素）。 |
| 方法 | `GodotStyleBoxSpec Normalize()` | 返回已对四边应用 `padding >= border + 2` 下限规范化后的副本。 返回：规范化后的样式规格。 |
| 方法 | `GodotStyleBoxSpec Uniform(Color background, Color border, int borderWidth, int cornerRadius, float padX, float padY, bool enforcePaddingFloor)` | 使用四边统一边框与对称内边距快速构造样式规格。 返回：构造好的 `GodotStyleBoxSpec`。 |

### `GodotSurfaceMotion` {#type-gframework-godot-ui-godotsurfacemotion}

`public sealed class GodotSurfaceMotion`

控件的独立扫光和悬停轨道。仅借用材质，退出场景树后断开引用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSurfaceMotion(Control owner)` | 绑定当前场景树生命周期。重新进入时重新创建。 |
| 方法 | `void Cancel()` | 停止所有表面动效。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void StartSweep(ShaderMaterial material, double seconds, bool reducedMotion, string parameter)` | 重新开始材质扫光。减少动态时使用静止相位。 |
| 方法 | `void TweenHover(float from, float to, double seconds, Action<float> apply, bool reducedMotion)` | 从当前显示值插值到悬停目标；关闭动效时立即落位。 |

### `GodotThemeTokenReader` {#type-gframework-godot-ui-godotthemetokenreader}

`public sealed class GodotThemeTokenReader`

从 Godot `Theme` 资源（如 `.tres` 主题文件）或可测试的抽象数据源安全读取强类型设计令牌的读取器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotThemeTokenReader(Theme theme, string defaultThemeType)` | 使用 Godot `Theme` 资源与默认令牌类型段名称初始化读取器。 |
| 属性 | `int DefaultFontSize { get; }` | 获取主题的默认字号（未设置或小于等于 0 时返回 `0`）。 |
| 方法 | `bool TryGetColor(string name, out Color value, string? themeType)` | 尝试读取指定名称的颜色令牌。 返回：命中有效令牌返回 `true`。 |
| 方法 | `bool TryGetConstant(string name, out int value, string? themeType)` | 尝试读取指定名称的整型常量令牌。 返回：命中有效令牌返回 `true`。 |
| 方法 | `bool TryGetFontSize(string name, out int value, string? themeType)` | 尝试读取指定名称的字号令牌。 返回：命中且大于 0 时返回 `true`。 |
| 方法 | `Color GetColor(string name, Color fallback, string? themeType)` | 读取指定名称的颜色令牌，缺失时返回 `fallback`。 返回：解析到的颜色或回退值。 |
| 方法 | `Font? GetFont(string name, string? themeType)` | 读取指定名称的字体令牌；不存在时返回 `null`。 返回：命中的 `Font` 或 `null`。 |
| 方法 | `int GetConstant(string name, int fallback, string? themeType)` | 读取指定名称的整型常量令牌，缺失时返回 `fallback`。 返回：解析到的常量或回退值。 |
| 方法 | `int GetFontSize(string name, int fallback, string? themeType)` | 读取指定名称的字号令牌，缺失或非正时返回 `fallback`。 返回：解析到的字号或回退值。 |
| 方法 | `StyleBox? GetStylebox(string name, string? themeType)` | 读取指定名称的样式盒令牌；不存在时返回 `null`。 返回：命中的 `StyleBox` 或 `null`。 |

### `GodotThemeTokens` {#type-gframework-godot-ui-godotthemetokens}

`public sealed class GodotThemeTokens`

通用 Godot UI 主题设计令牌集合：统一描述语义配色、间距、圆角、描边与字号阶梯， 供 `GodotStyleBoxFactory` 与业务控件共享，避免硬编码散落的颜色与边距常量。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotThemeTokens()` | — |
| 属性 | `Color Accent { get; init; }` | 获取或设置主强调色。 |
| 属性 | `Color AccentHover { get; init; }` | 获取或设置主强调色悬停态。 |
| 属性 | `Color AccentPressed { get; init; }` | 获取或设置主强调色按下态。 |
| 属性 | `Color Border { get; init; }` | 获取或设置常规边框色。 |
| 属性 | `Color BorderFocused { get; init; }` | 获取或设置聚焦高亮边框色。 |
| 属性 | `Color Danger { get; init; }` | 获取或设置危险/错误语义色。 |
| 属性 | `Color OverlayScrim { get; init; }` | 获取或设置模态遮罩背景色。 |
| 属性 | `Color Success { get; init; }` | 获取或设置成功语义色。 |
| 属性 | `Color Surface { get; init; }` | 获取或设置主面板背景色。 |
| 属性 | `Color SurfaceElevated { get; init; }` | 获取或设置次级浮层/卡片背景色。 |
| 属性 | `Color SurfaceSunken { get; init; }` | 获取或设置输入框或凹陷区域背景色。 |
| 属性 | `Color TextDisabled { get; init; }` | 获取或设置禁用态文本色。 |
| 属性 | `Color TextMuted { get; init; }` | 获取或设置次级辅助文本色。 |
| 属性 | `Color TextPrimary { get; init; }` | 获取或设置主正文文本色。 |
| 属性 | `Color Warning { get; init; }` | 获取或设置警告语义色。 |
| 属性 | `int BorderWidth { get; init; }` | 获取或设置常规边框宽度（像素）。 |
| 属性 | `int FocusBorderWidth { get; init; }` | 获取或设置聚焦态边框宽度（像素）。 |
| 属性 | `int FontSizeBody { get; init; }` | 获取或设置正文字号（像素）。 |
| 属性 | `int FontSizeCaption { get; init; }` | 获取或设置说明小字号（像素）。 |
| 属性 | `int FontSizeSubtitle { get; init; }` | 获取或设置副标题字号（像素）。 |
| 属性 | `int FontSizeTitle { get; init; }` | 获取或设置主标题字号（像素）。 |
| 属性 | `int PaddingLg { get; init; }` | 获取或设置宽松内边距（像素）。 |
| 属性 | `int PaddingMd { get; init; }` | 获取或设置标准内边距（像素）。 |
| 属性 | `int PaddingSm { get; init; }` | 获取或设置紧凑内边距（像素）。 |
| 属性 | `int RadiusLg { get; init; }` | 获取或设置大圆角半径（像素）。 |
| 属性 | `int RadiusMd { get; init; }` | 获取或设置标准圆角半径（像素）。 |
| 属性 | `int RadiusSm { get; init; }` | 获取或设置小圆角半径（像素）。 |
| 方法 | `GodotThemeTokens CreateDefaultDark()` | 创建内置深色主题默认令牌。 返回：默认深色主题令牌实例。 |
| 方法 | `GodotThemeTokens CreateHighContrast()` | 创建内置高对比度无障碍主题令牌（强化边框与文字对比度）。 返回：高对比度主题令牌实例。 |
| 方法 | `GodotThemeTokens FromReader(GodotThemeTokenReader reader, GodotThemeTokens? fallback)` | 通过强类型 `GodotThemeTokenReader` 解析并合成 `GodotThemeTokens`（纯托管可测试入口）。 返回：解析合并后的 `GodotThemeTokens` 实例。 |
| 方法 | `GodotThemeTokens FromTheme(Theme theme, string tokenThemeType, GodotThemeTokens? fallback)` | 从 Godot `Theme` 资源（如 `.tres` 主题文件）解析设计令牌； 未在资源中显式定义的令牌按回退令牌或默认深色主题补齐。 返回：解析合并后的 `GodotThemeTokens` 实例。 |
| 方法 | `GodotThemeTokens WithTextScale(float textScale)` | 返回按指定字号缩放倍率派生的令牌副本。 返回：缩放后的令牌副本。 |

### `GodotToastStack` {#type-gframework-godot-ui-godottoaststack}

`public class GodotToastStack`

基于 `ToastQueueController` 与 `GodotThemeTokens` 的非阻塞轻提示栈覆盖层（`CanvasLayer`）， 支持自定义卡片工厂、挂载至外部 `Control` 容器以及避让 HUD 的四边走廊留白（`GodotToastStack.CorridorInsets`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotToastStack()` | 使用默认容量与默认时长初始化轻提示栈。 |
| 构造函数 | `GodotToastStack(int maxVisible, double defaultDurationSeconds)` | 使用指定最大可见条数与默认展示时长初始化轻提示栈。 |
| 属性 | `Control? HostControl { get; set; }` | 获取或设置可选的外部 `Control` 挂载宿主； 设置后提示栈容器将挂载到该 `Control` 下，而非直接挂载在本 `CanvasLayer` 下。 |
| 属性 | `Func<ToastMessage, GodotThemeTokens, Control>? CardFactory { get; set; }` | 获取或设置可选自定义轻提示卡片工厂；为空时使用默认主题卡片。 |
| 属性 | `SafeAreaInsets CorridorInsets { get; set; }` | 获取或设置用于避让顶栏/边栏 HUD 的四边走廊安全边距（像素）。 |
| 属性 | `ToastQueueController Controller { get; }` | 获取底层纯托管队列控制器。 |
| 方法 | `bool Dismiss(long id)` | 按消息 ID 关闭指定轻提示并刷新卡片。 返回：找到并关闭返回 `true`。 |
| 方法 | `bool PauseExpiration(long id, bool paused)` | 暂停或恢复指定轻提示的自动过期倒计时。 返回：找到对应活跃消息返回 `true`。 |
| 方法 | `ToastMessage? Show(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey)` | 为旧版本二进制调用方保留的四参数显示轻提示重载。 返回：创建或刷新的消息对象。 |
| 方法 | `ToastMessage? Show(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey, ToastPriority priority)` | 显示一条轻提示消息。 返回：创建或刷新的消息对象。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void ClearAll()` | 清空全部当前显示的轻提示。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SetTokens(GodotThemeTokens tokens)` | 配置主题令牌并刷新后续提示卡片外观。 |

### `GodotToastStack.GodotInternal` {#type-gframework-godot-ui-godottoaststack-godotinternal}

`protected static class GodotToastStack.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotToastStack.MethodName` {#type-gframework-godot-ui-godottoaststack-methodname}

`public class GodotToastStack.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ApplyCorridorInsets` | — |
| 字段 | `static readonly StringName AttachMarginContainerToHost` | — |
| 字段 | `static readonly StringName ClearAll` | — |
| 字段 | `static readonly StringName Dismiss` | — |
| 字段 | `static readonly StringName PauseExpiration` | — |
| 字段 | `static readonly StringName RebuildCards` | — |

### `GodotToastStack.PropertyName` {#type-gframework-godot-ui-godottoaststack-propertyname}

`public class GodotToastStack.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _hostControl` | — |
| 字段 | `static readonly StringName _marginContainer` | — |
| 字段 | `static readonly StringName _stackContainer` | — |
| 字段 | `static readonly StringName _subscribed` | — |
| 字段 | `static readonly StringName HostControl` | — |

### `GodotToastStack.SignalName` {#type-gframework-godot-ui-godottoaststack-signalname}

`public class GodotToastStack.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotTooltipOverlay` {#type-gframework-godot-ui-godottooltipoverlay}

`public class GodotTooltipOverlay`

基于 `CanvasLayer` 的非阻塞悬停提示覆盖层： 支持悬停延迟与连续切项短延迟、通过 `GodotUiLayoutMeasure.ComputeClampedPopoverRect(Rect2, Vector2, Rect2, float, float)` 整像素防越界定位以及 `ThemeTypeVariation` 主题变体定制。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTooltipOverlay()` | 初始化悬停提示覆盖层（默认层级 `100`，常驻处理模式）。 |
| 属性 | `double HoverDelaySeconds { get; set; }` | 获取或设置首次悬停延迟（秒，默认 `0.35`）。 |
| 属性 | `double SwitchDelaySeconds { get; set; }` | 获取或设置连续切项短延迟（秒，默认 `0.08`）。 |
| 属性 | `float AnchorGap { get; set; }` | 获取或设置提示框与锚点控件之间的间距（像素，默认 `6f`）。 |
| 属性 | `float MaxWidth { get; set; }` | 获取或设置提示面板最大排版宽度（像素，默认 `320f`）。 |
| 属性 | `float ViewportMargin { get; set; }` | 获取或设置提示框距视口边缘的最小留白（像素，默认 `8f`）。 |
| 属性 | `string? BodyThemeTypeVariation { get; set; }` | 获取或设置正文标签主题类型变体名称。 |
| 属性 | `string? PanelThemeTypeVariation { get; set; }` | 获取或设置面板主题类型变体名称。 |
| 属性 | `string? TitleThemeTypeVariation { get; set; }` | 获取或设置标题标签主题类型变体名称。 |
| 属性 | `TooltipHoverStateMachine StateMachine { get; }` | 获取底层纯托管悬停状态机。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void HideTooltip(object? targetKey)` | 隐藏悬停提示；提供 `targetKey` 时仅当目标匹配才隐藏。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void ShowAtRect(object targetKey, string body, Rect2 anchorRect, string? title)` | 请求在指定全局矩形旁展示悬停提示。 |
| 方法 | `void ShowForControl(Control anchor, string body, string? title)` | 请求为指定控件展示悬停提示。 |

### `GodotTooltipOverlay.GodotInternal` {#type-gframework-godot-ui-godottooltipoverlay-godotinternal}

`protected static class GodotTooltipOverlay.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotTooltipOverlay.MethodName` {#type-gframework-godot-ui-godottooltipoverlay-methodname}

`public class GodotTooltipOverlay.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ShowForControl` | — |
| 字段 | `static readonly StringName SyncVisualState` | — |

### `GodotTooltipOverlay.PropertyName` {#type-gframework-godot-ui-godottooltipoverlay-propertyname}

`public class GodotTooltipOverlay.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _bodyLabel` | — |
| 字段 | `static readonly StringName _panel` | — |
| 字段 | `static readonly StringName _titleLabel` | — |
| 字段 | `static readonly StringName AnchorGap` | — |
| 字段 | `static readonly StringName BodyThemeTypeVariation` | — |
| 字段 | `static readonly StringName HoverDelaySeconds` | — |
| 字段 | `static readonly StringName MaxWidth` | — |
| 字段 | `static readonly StringName PanelThemeTypeVariation` | — |
| 字段 | `static readonly StringName SwitchDelaySeconds` | — |
| 字段 | `static readonly StringName TitleThemeTypeVariation` | — |
| 字段 | `static readonly StringName ViewportMargin` | — |

### `GodotTooltipOverlay.SignalName` {#type-gframework-godot-ui-godottooltipoverlay-signalname}

`public class GodotTooltipOverlay.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotUiAffordance` {#type-gframework-godot-ui-godotuiaffordance}

`public static class GodotUiAffordance`

通用的交互控件反馈与可访问性提示装饰工具（悬停缩放、聚焦高光、禁用态视觉降权与指针形态）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void ApplyDisabledState(BaseButton button, bool disabled, float disabledAlpha)` | 统一设置按钮禁用态、鼠标指针形态与半透明视觉权重。 |
| 方法 | `void AttachInteractiveHover(Control control, float hoverScale, float durationSeconds)` | 为交互控件幂等绑定悬停/聚焦微缩放与手形光标反馈（在 `GodotUiMotion.GlobalReducedMotion` 开启时跳过缩放补间）。 |

### `GodotUiInputBridge` {#type-gframework-godot-ui-godotuiinputbridge}

`public class GodotUiInputBridge`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiInputBridge()` | — |
| 属性 | `Action<Func<Task>> RunAction { get; set; }` | — |
| 属性 | `Action<string, double>? RecordBufferedInput { get; set; }` | — |
| 属性 | `bool DispatchInInputPhase { get; set; }` | — |
| 属性 | `bool EnableFocusRecovery { get; set; }` | — |
| 属性 | `bool GateWorldInput { get; set; }` | — |
| 属性 | `bool IsWorldActionInputBlocked { get; }` | — |
| 属性 | `bool IsWorldPointerInputBlocked { get; }` | — |
| 属性 | `float StickInnerDeadzone { get; set; }` | — |
| 属性 | `float StickOuterThreshold { get; set; }` | — |
| 属性 | `float StickResponseExponent { get; set; }` | — |
| 属性 | `Func<Control?>? FocusRecoveryFallback { get; set; }` | — |
| 属性 | `Func<string, bool>? ShouldAllowCoyoteAction { get; set; }` | — |
| 属性 | `Func<Task>? UnhandledCancelAsync { get; set; }` | — |
| 属性 | `GodotControllerFamily CurrentControllerFamily { get; }` | — |
| 属性 | `GodotInputGlyphResolver GlyphResolver { get; }` | — |
| 属性 | `GodotUiInputBridgeController Controller { get; }` | — |
| 属性 | `InputDeviceContext CurrentDevice { get; }` | 继承自基类或接口文档。 |
| 属性 | `IReadOnlyCollection<string>? BufferedActions { get; set; }` | — |
| 属性 | `IUiService Service { get; set; }` | — |
| 属性 | `string CancelAction { get; set; }` | — |
| 属性 | `string ConfirmAction { get; set; }` | — |
| 方法 | `bool HasCapturingView(UiSnapshot? snapshot, UiInputAction action)` | 判定当前 UI 快照中是否存在可接收指定语义动作的活动可见视图（纯托管可测试辅助）。 返回：存在捕获该动作的活动视图返回 `true`。 |
| 方法 | `bool ShouldBlockWorldActionInput(UiSnapshot? snapshot)` | 判定当前 UI 快照中是否存在阻断世界玩法动作输入的可见视图（纯托管可测试辅助）。 返回：需要阻断世界动作输入时返回 `true`。 |
| 方法 | `bool ShouldBlockWorldPointerInput(UiSnapshot? snapshot)` | 判定当前 UI 快照中是否存在阻断世界指针输入的可见视图（纯托管可测试辅助）。 返回：需要阻断世界指针输入时返回 `true`。 |
| 方法 | `bool TryRecoverFocus()` | — |
| 方法 | `float ShapeAxis(float rawValue)` | — |
| 方法 | `string ResolveGlyphKey(string actionName)` | — |
| 方法 | `Vector2 ShapeStick(Vector2 rawInput)` | — |
| 方法 | `void _Input(InputEvent inputEvent)` | — |
| 方法 | `void _Ready()` | — |
| 方法 | `void _UnhandledInput(InputEvent inputEvent)` | — |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged` | — |

### `GodotUiInputBridge.GodotInternal` {#type-gframework-godot-ui-godotuiinputbridge-godotinternal}

`protected static class GodotUiInputBridge.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotUiInputBridge.MethodName` {#type-gframework-godot-ui-godotuiinputbridge-methodname}

`public class GodotUiInputBridge.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName _UnhandledInput` | — |
| 字段 | `static readonly StringName CaptureCurrentFocusOwner` | — |
| 字段 | `static readonly StringName ForwardBufferedActions` | — |
| 字段 | `static readonly StringName IsFocusableControl` | — |
| 字段 | `static readonly StringName IsFocusRecoveryTrigger` | — |
| 字段 | `static readonly StringName ResolveGlyphKey` | — |
| 字段 | `static readonly StringName ShapeAxis` | — |
| 字段 | `static readonly StringName ShapeStick` | — |
| 字段 | `static readonly StringName ShouldDeferConfirmToFocusedControl` | — |
| 字段 | `static readonly StringName ShouldSwallowWorldEvent` | — |
| 字段 | `static readonly StringName TrackControllerFamily` | — |
| 字段 | `static readonly StringName TryDispatchSemanticUiAction` | — |
| 字段 | `static readonly StringName TryGrabFallbackFocusControl` | — |
| 字段 | `static readonly StringName TryGrabLastFocusedControl` | — |
| 字段 | `static readonly StringName TryRecoverFocus` | — |

### `GodotUiInputBridge.PropertyName` {#type-gframework-godot-ui-godotuiinputbridge-propertyname}

`public class GodotUiInputBridge.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _cachedCancelAction` | — |
| 字段 | `static readonly StringName _cachedCancelActionName` | — |
| 字段 | `static readonly StringName _cachedConfirmAction` | — |
| 字段 | `static readonly StringName _cachedConfirmActionName` | — |
| 字段 | `static readonly StringName CancelAction` | — |
| 字段 | `static readonly StringName ConfirmAction` | — |
| 字段 | `static readonly StringName CurrentControllerFamily` | — |
| 字段 | `static readonly StringName DispatchInInputPhase` | — |
| 字段 | `static readonly StringName EnableFocusRecovery` | — |
| 字段 | `static readonly StringName GateWorldInput` | — |
| 字段 | `static readonly StringName IsWorldActionInputBlocked` | — |
| 字段 | `static readonly StringName IsWorldPointerInputBlocked` | — |
| 字段 | `static readonly StringName StickInnerDeadzone` | — |
| 字段 | `static readonly StringName StickOuterThreshold` | — |
| 字段 | `static readonly StringName StickResponseExponent` | — |

### `GodotUiInputBridge.SignalName` {#type-gframework-godot-ui-godotuiinputbridge-signalname}

`public class GodotUiInputBridge.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotUiInputBridgeController` {#type-gframework-godot-ui-godotuiinputbridgecontroller}

`public sealed class GodotUiInputBridgeController`

`GodotUiInputBridge` 的纯托管状态与策略控制器：管理活跃控制器家族检测、动态图标键解析、 UI 焦点丢失恢复策略、摇杆死区参数以及与输入缓冲/土狼时间系统解耦的轻量桥接回调。

> 使用可选图标解析器初始化控制器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiInputBridgeController(GodotInputGlyphResolver? glyphResolver)` | `GodotUiInputBridge` 的纯托管状态与策略控制器：管理活跃控制器家族检测、动态图标键解析、 UI 焦点丢失恢复策略、摇杆死区参数以及与输入缓冲/土狼时间系统解耦的轻量桥接回调。 |
| 属性 | `Action<string, double>? RecordBufferedInput { get; set; }` | 获取或设置输入缓冲记录回调（参数依次为动作名与单调时间戳秒数）， 用于在无需引入额外包依赖的前提下桥接外部输入缓冲队列。 |
| 属性 | `Action<string, GodotControllerFamily>? OnActionDispatched { get; set; }` | 获取或设置动作通过准入检查并分发后的观察回调。 |
| 属性 | `float StickInnerDeadzone { get; set; }` | 获取或设置摇杆内圈死区阈值，默认 `0.2`。 |
| 属性 | `float StickOuterThreshold { get; set; }` | 获取或设置摇杆外圈饱和阈值，默认 `1.0`。 |
| 属性 | `float StickResponseExponent { get; set; }` | 获取或设置摇杆响应曲线指数，默认 `1.0`。 |
| 属性 | `Func<string, bool>? ShouldAllowCoyoteAction { get; set; }` | 获取或设置土狼时间（Coyote Timing）或动作窗口准入判定钩子；返回 `false` 时跳过本次动作分发。 |
| 属性 | `GodotControllerFamily CurrentControllerFamily { get; }` | 获取当前活跃的控制器家族。 |
| 属性 | `GodotInputGlyphResolver GlyphResolver { get; }` | 获取关联的动态按键图标键解析器。 |
| 属性 | `InputDeviceContext CurrentDevice { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool NotifyActionPressed(string actionName, double timestampSeconds)` | 处理一次非重复动作按下：先记录到可选的输入缓冲钩子，再经可选的土狼时间/窗口准入钩子判定是否分发动作。 返回：动作被允许分发时返回 `true`；被土狼/窗口准入钩子拒绝时返回 `false`。 |
| 方法 | `bool NotifyGamepadInput(int deviceIndex, string? joyName, string? joyGuid)` | 记录一次手柄输入，根据设备名称与 GUID 识别控制器家族并在变化时触发 `GodotUiInputBridgeController.ControllerFamilyChanged`。 返回：若控制器家族实际发生变化返回 `true`。 |
| 方法 | `bool NotifyKeyboardMouseInput()` | 记录一次键盘或鼠标输入，并在控制器家族切换时触发 `GodotUiInputBridgeController.ControllerFamilyChanged`。 返回：若控制器家族实际发生变化返回 `true`。 |
| 方法 | `bool TryRecoverFocus(bool hasActiveFocus, Func<bool> tryFocusPreferred, Func<bool>? tryFocusFallback)` | 在当前视口失去焦点时执行确定性焦点恢复：先尝试恢复首选目标（如最近聚焦控件），失败时再尝试回退目标。 返回：成功执行焦点恢复返回 `true`；已有焦点或无可用目标时返回 `false`。 |
| 方法 | `float ShapeAxis(float rawValue)` | 使用当前配置的死区与响应曲线参数整形单轴摇杆输入。 返回：整形后的轴值。 |
| 方法 | `string ResolveGlyphKey(string actionName)` | 按当前活跃控制器家族解析指定动作的按键图标键。 返回：解析得到的图标键。 |
| 方法 | `Vector2 ShapeStick(Vector2 rawInput)` | 使用当前配置的死区与响应曲线参数整形二维摇杆向量。 返回：整形后的二维摇杆向量。 |
| 事件 | `event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged` | 当活跃控制器家族发生变化时触发。 |

### `GodotUiLayoutMeasure` {#type-gframework-godot-ui-godotuilayoutmeasure}

`public static class GodotUiLayoutMeasure`

Godot 4 自动换行标签与容器的同步布局测量工具： 在调用 `Control.GetCombinedMinimumSize()` 之前按目标可用宽度预热子树内所有启用自动换行的 `Label`， 规避隐藏态首次显示或宽度变化时容器延后排布导致的单字符竖条高度爆炸。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `float ComputePreservedHeight(float currentHeight, float customMinHeight, float combinedMinHeight)` | 计算在宽度同步重排期间应保留的有效非零高度，避免设置 `Size.Y = 0` 导致首帧坍缩（纯托管数学函数）。 返回：不小于 `1f` 的安全保留高度。 |
| 方法 | `float ComputeWrappedWidth(float targetWidth, float customMinWidth, float scaleX)` | 根据目标可用宽度、自定义最小宽度与局部水平缩放计算安全的自动换行标签局部宽度（纯托管数学函数）。 返回：不小于 `1f` 的目标局部宽度。 |
| 方法 | `float MeasurePanelHeightForWidth(PanelContainer panel, float panelWidth, float minHeight)` | 按目标面板总宽度同步预热面板子树内自动换行标签，并返回不小于 `minHeight` 的精确容器高度。 返回：预热后的面板最小高度（像素）。 |
| 方法 | `float MeasureRichTextHeightForWidth(RichTextLabel label, float width, float minHeight)` | 按目标宽度同步测量 `RichTextLabel` 的内容高度，避免隐藏或刚赋值时取到过期高度。 返回：不小于 `minHeight` 的内容高度（像素）。 |
| 方法 | `Rect2 ClampAndResetModal(Control modal, float margin, bool center)` | 使用控件当前组合最小尺寸/现有尺寸将模态面板夹取至逻辑视口安全区并复位变换。 返回：应用后的逻辑模态矩形。 |
| 方法 | `Rect2 ClampAndResetModal(Control modal, Vector2 preferredSize, float margin, bool center)` | 将模态面板夹取至当前逻辑视口安全区内，复位缩放/枢轴，并同步重排内部自动换行标签与父容器布局。 返回：应用后的逻辑模态矩形；控件未入树或视口无效时返回空矩形。 |
| 方法 | `Rect2 ComputeCenteredModalRect(Vector2 viewportSize, Vector2 preferredSize, float margin)` | 计算在视口内居中且受安全留白约束的模态弹窗矩形（纯托管数学函数）。 返回：居中并夹取后的模态弹窗矩形。 |
| 方法 | `Rect2 ComputeClampedModalRect(Vector2 viewportSize, Vector2 preferredSize, Vector2 currentPosition, float margin, bool center)` | 计算受逻辑视口安全区约束的模态矩形（支持居中或保持当前位置夹取，纯托管数学函数）。 返回：夹取后的模态矩形。 |
| 方法 | `Rect2 ComputeClampedPopoverRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, float margin, float gap)` | 计算锚定在目标控件矩形旁的浮层矩形，优先置于下方（空间不足时自动翻转至上方），并夹取在视口安全边距内（纯托管数学函数）。 返回：位于视口安全区内的浮层矩形。 |
| 方法 | `Vector2 ComputeLogicalViewportSize(Vector2 visibleRectSize, Vector2I windowSize, float contentScaleFactor)` | 根据视口可见矩形、窗口物理尺寸与内容缩放因子计算逻辑 UI 视口尺寸（纯托管数学函数）。 返回：逻辑 UI 视口尺寸。 |
| 方法 | `Vector2 ResolveLogicalViewportSize(Control control)` | 解析控件所在视口的逻辑 UI 尺寸（自动考虑 `Window.ContentScaleFactor`，避免物理像素与逻辑像素混用）。 返回：逻辑视口尺寸；未入树或不可用时返回 `Vector2.Zero`。 |
| 方法 | `void SyncWrappedLabelWidth(Label label, float targetWidth)` | 将单个启用自动换行的 `Label` 同步重排至目标宽度，同时保留有效高度且不清空文本， 避免首帧 Y 轴坍缩与抖动；更新后调用 `Control.UpdateMinimumSize()` 并向上游祖先容器传播 `Container.QueueSort()`。 |
| 方法 | `void SyncWrappedLabelWidths(Control root, float availableWidth)` | 按指定可用宽度递归同步控件子树中可见自动换行 `Label` 的排版宽度，使父容器最小尺寸缓存立即生效。 |

### `GodotUiMotion` {#type-gframework-godot-ui-godotuimotion}

`public static class GodotUiMotion`

提供尊重无障碍 `ReducedMotion` 偏好的 Godot UI 通用轻量级补间动效辅助（入场、弹出、交错揭示与高亮闪烁）。

> 所有动效均在修改控件前校验 `GodotObject.IsInstanceValid(GodotObject)` 与 `Node.IsInsideTree()`； 当 `reducedMotion` 为 `true` 或有效时长不大于 0 时，不创建任何 `Tween`， 直接将控件置为清晰可见的终态以保证无障碍可读性与冒烟测试确定性。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool GlobalReducedMotion { get; set; }` | 获取或设置全局无障碍减少动态偏好；启用后所有 `GodotUiMotion` 动效入口自动跳过补间并直接落位至终态， 无需调用方在每处重复传递 `reducedMotion` 参数。 |
| 方法 | `Color ComputeRestingModulate(Color currentModulate)` | 保留控件当前的 RGB 调制色并计算清晰可见的终态颜色（若当前透明度不大于 0 则恢复为 `1f`）。 返回：终态颜色。 |
| 方法 | `double ComputeStaggerDelay(int index, double stepSeconds, bool reducedMotion)` | 计算交错揭示中指定索引条目的延迟时长（秒）。 返回：非负有限的延迟时长（秒）。 |
| 方法 | `double ResolveEffectiveDuration(double durationSeconds, bool reducedMotion)` | 解析考虑减少动态偏好后的有效动画持续时长；启用减少动态或输入非法/非正时返回 `0`。 返回：非负有限的有效时长（秒）。 |
| 方法 | `float ClampAlpha(float alpha)` | 将透明度值规范化至 `[0, 1]` 合法区间；`float.NaN` 归零。 返回：钳制后的透明度值。 |
| 方法 | `float NormalizeScale(float scale)` | 规范化缩放比例；非法或非正值回退为 `1f`。 返回：大于 0 的有限缩放比例。 |
| 方法 | `IReadOnlyList<Tween> StaggerReveal(IEnumerable<Control> items, bool reducedMotion, double stepSeconds, double durationSeconds, float initialScale, float initialAlpha, Action<Control>? onItemRevealed)` | 按序交错揭示一组卡片或列表控件，并在减少动态模式下立即落位并同步触发可选回调。 返回：已创建的补间列表；减少动态模式或无有效入树控件时为空集合。 |
| 方法 | `IReadOnlyList<Tween> StaggerReveal(IEnumerable<Control> items, GodotUiMotionOptions options, Action<Control>? onItemRevealed)` | 按指定动效选项交错揭示一组卡片或列表控件，并在减少动态模式下立即落位并同步触发可选回调。 返回：已创建的补间列表；减少动态模式或无有效入树控件时为空集合。 |
| 方法 | `Tween? AnimateCollapsible(Node owner, Control clipHost, Control content, bool expand, ref Tween? activeTween, bool reducedMotion, float slideOffsetY, Control? settleBounceTarget, Action? onCompleted)` | 为支持折叠/展开的裁剪面板执行弹性弹簧展开或收起动画（自动同步自动换行标签宽度并尊重减少动态偏好）。 返回：创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| 方法 | `Tween? AnimateEntrance(Control control, bool reducedMotion, float offsetY, double durationSeconds, float initialAlpha)` | 为面板或页面容器执行淡入与微幅垂直位移动画；在减少动态模式下直接落位至终态。 返回：创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| 方法 | `Tween? AnimateEntrance(Control control, GodotUiMotionOptions options)` | 为面板或页面容器执行淡入与微幅垂直位移动画；在减少动态模式下直接落位至终态。 返回：创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| 方法 | `Tween? AnimatePopup(Control panel, bool reducedMotion, double durationSeconds, float initialScale, float initialAlpha)` | 为弹窗或卡片面板执行居中微缩放弹出与淡入动画；在减少动态模式下直接落位至终态。 返回：创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| 方法 | `Tween? AnimatePopup(Control panel, GodotUiMotionOptions options)` | 为弹窗或卡片面板执行居中微缩放弹出与淡入动画；在减少动态模式下直接落位至终态。 返回：创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| 方法 | `Tween? PulseHighlight(Control control, Color flashColor, Color baseColor, bool reducedMotion, double durationSeconds)` | 为数值标签或状态控件执行一次简短的高亮颜色闪烁并回落至基准色；减少动态模式下直接应用基准色。 返回：创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
| 方法 | `void CancelAndRestore(Control control)` | 停止未完成的补间并恢复控件初始状态。 |

### `GodotUiMotionOptions` {#type-gframework-godot-ui-godotuimotionoptions}

`public sealed class GodotUiMotionOptions`

配置 `GodotUiMotion` 的可复用 UI 动效参数与无障碍减少动态偏好。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiMotionOptions()` | — |
| 属性 | `bool ReducedMotion { get; init; }` | 指示是否启用“减少动态”模式；为 `true` 时跳过补间动画并立即落位至清晰终态。 |
| 属性 | `double DurationSeconds { get; init; }` | 补间持续时长（秒），默认 `0.20`。 |
| 属性 | `double StaggerStepSeconds { get; init; }` | 交错揭示动画相邻条目之间的步进延迟（秒），默认 `0.035`。 |
| 属性 | `float InitialAlpha { get; init; }` | 入场或弹出动画的初始透明度（`0..1`），默认 `0f`。 |
| 属性 | `float InitialScale { get; init; }` | 弹出或交错入场动画的初始缩放比例，默认 `0.94f`。 |
| 属性 | `float OffsetY { get; init; }` | 入场动画的垂直位移起始偏移量（像素），默认 `14f`。 |
| 属性 | `Tween.EaseType Ease { get; init; }` | 补间缓动方向，默认 `EaseType.Out`。 |
| 属性 | `Tween.TransitionType Transition { get; init; }` | 补间过渡曲线类型，默认 `TransitionType.Cubic`。 |

### `GodotUiRegistrationExtensions` {#type-gframework-godot-ui-godotuiregistrationextensions}

`public static class GodotUiRegistrationExtensions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `UiRoute RegisterGodotRetained(UiRegistry registry, string routeKey, Control instance, UiRouteOptions? options)` | 注册一个保留实例的常驻 Godot 控件路由：关闭/弹出时仅隐藏并暂停交互而不执行 `Node.QueueFree()`， 再次打开时复用同一控件实例。 返回：已注册的无参 `UiRoute` 定义，可直接传入 `IUiService` 打开。 |
| 方法 | `void RegisterGodot(UiRegistry registry, UiRoute route, Func<UiViewContext, Control> create)` | — |
| 方法 | `void RegisterGodot(UiRegistry registry, UiRoute route, IServiceProvider services, Func<IServiceProvider, UiViewContext, Control> create)` | — |
| 方法 | `void RegisterGodot<TArgs>(UiRegistry registry, UiRoute<TArgs> route, Func<TArgs, UiViewContext, Control> create)` | — |
| 方法 | `void RegisterGodot<TArgs>(UiRegistry registry, UiRoute<TArgs> route, IServiceProvider services, Func<IServiceProvider, TArgs, UiViewContext, Control> create)` | — |
| 方法 | `void RegisterGodotConfirmDialog(UiRegistry registry, UiDialogRoute<ConfirmDialogArgs, bool> route, GodotConfirmDialogOptions? options)` | 注册内置的纯 `Control` 主题确认对话框路由，通过 `IUiService.ShowDialogAsync<T1, T2>(UiDialogRoute<TMethod, TMethod2>, TMethod, CancellationToken)` 返回布尔确认结果。 |
| 方法 | `void RegisterGodotConfirmDialog(UiRegistry registry, UiDialogRoute<ConfirmDialogArgs, ConfirmDialogChoice> route, GodotConfirmDialogOptions? options)` | 注册内置的纯 `Control` 三态确认对话框路由（确认 / 次级操作 / 取消）， 通过 `IUiService.ShowDialogAsync<T1, T2>(UiDialogRoute<TMethod, TMethod2>, TMethod, CancellationToken)` 返回 `ConfirmDialogChoice`。 |
| 方法 | `void RegisterGodotDialog<TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, Func<TArgs, UiDialogContext<TResult>, Control> create)` | — |
| 方法 | `void RegisterGodotDialog<TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, IServiceProvider services, Func<IServiceProvider, TArgs, UiDialogContext<TResult>, Control> create)` | — |
| 方法 | `void RegisterGodotDialog<TResult>(UiRegistry registry, UiDialogRoute<TResult> route, Func<UiDialogContext<TResult>, Control> create)` | — |
| 方法 | `void RegisterGodotDialogScene<TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, PackedScene scene, Action<Control, TArgs, UiDialogContext<TResult>>? bind)` | — |
| 方法 | `void RegisterGodotDialogScene<TControl, TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, PackedScene scene, Action<TControl, TArgs, UiDialogContext<TResult>> bind)` | — |
| 方法 | `void RegisterGodotDialogScene<TControl, TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, PackedScene scene, IServiceProvider services, Action<TControl, IServiceProvider, TArgs, UiDialogContext<TResult>> bind)` | — |
| 方法 | `void RegisterGodotDialogScene<TControl, TResult>(UiRegistry registry, UiDialogRoute<TResult> route, PackedScene scene, Action<TControl, UiDialogContext<TResult>> bind)` | — |
| 方法 | `void RegisterGodotDialogScene<TResult>(UiRegistry registry, UiDialogRoute<TResult> route, PackedScene scene, Action<Control, UiDialogContext<TResult>>? bind)` | — |
| 方法 | `void RegisterGodotRetained(UiRegistry registry, UiRoute route, Control instance, Action<UiViewContext>? onBind)` | 将现成 `Control` 实例注册到指定的无参保留路由上；关闭/弹出时仅隐藏而不销毁。 |
| 方法 | `void RegisterGodotRetained<TArgs>(UiRegistry registry, UiRoute<TArgs> route, Control instance, Action<TArgs, UiViewContext>? onBind)` | 将现成 `Control` 实例注册到指定的强类型参数保留路由上；关闭/弹出时仅隐藏而不销毁。 |
| 方法 | `void RegisterGodotScene(UiRegistry registry, UiRoute route, PackedScene scene, Action<Control, UiViewContext>? bind)` | — |
| 方法 | `void RegisterGodotScene<TArgs>(UiRegistry registry, UiRoute<TArgs> route, PackedScene scene, Action<Control, TArgs, UiViewContext>? bind)` | — |
| 方法 | `void RegisterGodotScene<TControl, TArgs>(UiRegistry registry, UiRoute<TArgs> route, PackedScene scene, Action<TControl, TArgs, UiViewContext> bind)` | — |
| 方法 | `void RegisterGodotScene<TControl, TArgs>(UiRegistry registry, UiRoute<TArgs> route, PackedScene scene, IServiceProvider services, Action<TControl, IServiceProvider, TArgs, UiViewContext> bind)` | — |
| 方法 | `void RegisterGodotScene<TControl>(UiRegistry registry, UiRoute route, PackedScene scene, Action<TControl, UiViewContext> bind)` | — |
| 方法 | `void RegisterGodotScene<TControl>(UiRegistry registry, UiRoute route, PackedScene scene, IServiceProvider services, Action<TControl, IServiceProvider, UiViewContext> bind)` | — |

### `GodotUiRoot` {#type-gframework-godot-ui-godotuiroot}

`public class GodotUiRoot`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiRoot()` | — |
| 属性 | `bool EnableModalFocusTrap { get; set; }` | 获取或设置是否在存在活动可见模态视图时启用 Tab / Shift+Tab 模态焦点陷阱（默认 `true`）。 |
| 属性 | `GodotUiRootOptions Options { get; set; }` | 获取或设置模态遮罩样式与点击关闭策略配置。 |
| 属性 | `IUiService? UiService { get; set; }` | 获取或设置可选关联的 `IUiService`；当遮罩点击关闭开启且未设置自定义回调时用于执行返回关闭。 |
| 属性 | `Node? SceneMountRoot { get; set; }` | 获取或设置可选的场景挂载根节点（例如 `GodotGameHost` 的 `SceneMountRoot`）， 用于在所有模态关闭且原焦点失效时安全回退恢复玩法 HUD 焦点。 |
| 方法 | `bool ClearRouteScrim(string routeKey)` | 移除指定路由的独立遮罩配置。 返回：成功移除返回 `true`。 |
| 方法 | `object? CaptureFocus()` | 继承自基类或接口文档。 |
| 方法 | `ValueTuple<bool, Color, bool> ResolveScrimPolicy(UiRouteOptions routeOptions, GodotUiRootOptions? rootOptions, GodotUiRouteScrimOptions? routeScrim)` | 按“路由显式覆盖 -&gt; Options.RouteScrims -&gt; UiRouteOptions -&gt; 全局默认”顺序解析最终遮罩策略（纯托管可测试辅助）。 返回：解析后的遮罩显隐、颜色与点击关闭策略。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void Attach(IUiView view, int layer, long order)` | 继承自基类或接口文档。 |
| 方法 | `void ConfigureRouteScrim(string routeKey, Color? scrimColor, bool? dismissOnClick, bool? enabled)` | 为指定路由配置独立的遮罩背景色、点击关闭开关与显隐状态。 |
| 方法 | `void ConfigureRouteScrim(string routeKey, GodotUiRouteScrimOptions scrimOptions)` | 为指定路由配置独立的遮罩背景色、显隐与点击关闭策略。 |
| 方法 | `void Detach(IUiView view)` | 继承自基类或接口文档。 |
| 方法 | `void Focus(IUiView view)` | 继承自基类或接口文档。 |
| 方法 | `void RestoreFocus(object? bookmark)` | 继承自基类或接口文档。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |

### `GodotUiRoot.GodotInternal` {#type-gframework-godot-ui-godotuiroot-godotinternal}

`protected static class GodotUiRoot.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotUiRoot.MethodName` {#type-gframework-godot-ui-godotuiroot-methodname}

`public class GodotUiRoot.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ClearRouteScrim` | — |
| 字段 | `static readonly StringName FindTopVisibleControl` | — |
| 字段 | `static readonly StringName FindTopVisibleModalControl` | — |
| 字段 | `static readonly StringName GetOrCreateLayer` | — |

### `GodotUiRoot.PropertyName` {#type-gframework-godot-ui-godotuiroot-propertyname}

`public class GodotUiRoot.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName EnableModalFocusTrap` | — |
| 字段 | `static readonly StringName SceneMountRoot` | — |

### `GodotUiRoot.SignalName` {#type-gframework-godot-ui-godotuiroot-signalname}

`public class GodotUiRoot.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotUiRootOptions` {#type-gframework-godot-ui-godotuirootoptions}

`public sealed class GodotUiRootOptions`

配置 `GodotUiRoot` 的模态遮罩颜色与点击遮罩关闭行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiRootOptions()` | — |
| 属性 | `Action<IUiView>? OnModalShieldClicked { get; set; }` | 获取或设置点击模态遮罩时的自定义回调；未设置且绑定了 `GodotUiRoot.UiService` 时将调用 `IUiService.BackAsync(CancellationToken)`。 |
| 属性 | `bool ClickShieldToDismissModal { get; set; }` | 获取或设置点击模态遮罩背景时是否自动触发关闭回调或返回导航（默认 `false`）。 |
| 属性 | `Color ModalShieldColor { get; set; }` | 获取或设置模态遮罩层的默认背景色（默认半透明黑 `(0, 0, 0, 0.55)`）。 |
| 属性 | `IDictionary<string, GodotUiRouteScrimOptions> RouteScrims { get; }` | 获取按路由键配置的模态遮罩覆盖映射表。 |

### `GodotUiRouteScrimOptions` {#type-gframework-godot-ui-godotuiroutescrimoptions}

`public sealed class GodotUiRouteScrimOptions`

单路由模态遮罩覆盖配置：允许为特定路由定制遮罩颜色、是否启用遮罩以及点击遮罩是否自动关闭。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiRouteScrimOptions(Color? ScrimColor, bool? DismissOnClick, bool? Enabled)` | 单路由模态遮罩覆盖配置：允许为特定路由定制遮罩颜色、是否启用遮罩以及点击遮罩是否自动关闭。 |
| 属性 | `bool? DismissOnClick { get; init; }` | 可选的点击遮罩关闭开关；为空时沿用路由或全局设置。 |
| 属性 | `bool? Enabled { get; init; }` | 可选的遮罩显隐覆盖；为空时沿用路由的 `UiRouteOptions.ShowScrim` 或 `UiRouteOptions.Modal`。 |
| 属性 | `Color? ScrimColor { get; init; }` | 可选的路由专属遮罩背景色；为空时沿用全局 `GodotUiRootOptions.ModalShieldColor`。 |

### `GodotUiView` {#type-gframework-godot-ui-godotuiview}

`public sealed class GodotUiView`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiView(Control control, UiRouteOptions options)` | — |
| 构造函数 | `GodotUiView(Control control, UiRouteOptions options, bool ownsControl, string? routeKey)` | — |
| 属性 | `bool IsAlive { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool RetainInstance { get; }` | — |
| 属性 | `Control Control { get; }` | — |
| 属性 | `string? RouteKey { get; }` | — |
| 属性 | `UiRouteOptions Options { get; }` | — |
| 方法 | `Task CloseAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task OpenAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `void ApplyEffectiveOptions(UiRouteOptions options)` | 继承自基类或接口文档。 |
| 方法 | `void SetActive(bool active)` | 继承自基类或接口文档。 |
| 方法 | `void SetVisible(bool visible)` | 继承自基类或接口文档。 |

### `IGodotUiActivation` {#type-gframework-godot-ui-igodotuiactivation}

`public interface IGodotUiActivation`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void OnActivated()` | — |
| 方法 | `void OnDeactivated()` | — |

### `IGodotUiInitialFocus` {#type-gframework-godot-ui-igodotuiinitialfocus}

`public interface IGodotUiInitialFocus`

可选的 Godot UI 初始焦点提供契约：允许弹窗或页面向 `GodotUiRoot` 声明首次聚焦或重新激活时应优先获得焦点的控件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Control? GetInitialFocusControl()` | 获取该视图激活时应优先获得键盘/手柄焦点的控件；返回 `null` 或不可聚焦控件时回退至默认控件遍历顺序。 返回：首选初始焦点控件，或 `null`。 |

### `IGodotUiLifecycle` {#type-gframework-godot-ui-igodotuilifecycle}

`public interface IGodotUiLifecycle`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task CloseAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task OpenAsync(CancellationToken cancellationToken)` | — |

### `SafeAreaInsets` {#type-gframework-godot-ui-safeareainsets}

`public readonly struct SafeAreaInsets`

表示四边像素级安全区边距或附加内边距（左、上、右、下）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SafeAreaInsets(int Left, int Top, int Right, int Bottom)` | 表示四边像素级安全区边距或附加内边距（左、上、右、下）。 |
| 属性 | `int Bottom { get; init; }` | 底部边距（像素）。 |
| 属性 | `int Left { get; init; }` | 左侧边距（像素）。 |
| 属性 | `int Right { get; init; }` | 右侧边距（像素）。 |
| 属性 | `int Top { get; init; }` | 顶部边距（像素）。 |
| 属性 | `SafeAreaInsets Zero { get; }` | 获取四边均为 0 的空边距。 |
| 方法 | `SafeAreaInsets Add(SafeAreaInsets other)` | 将当前边距与另一组边距逐边相加，并将每一边钳制为非负值。 返回：叠加并钳制后的新边距。 |
| 方法 | `SafeAreaInsets Uniform(int all)` | 创建四边相等的统一边距。 返回：统一的 `SafeAreaInsets`。 |

### `ToastMessage` {#type-gframework-godot-ui-toastmessage}

`public sealed class ToastMessage`

表示一条轻提示（Toast）消息的数据载荷。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ToastMessage(long Id, string Text, ToastSeverity Severity, double DurationSeconds, double RemainingSeconds, string? DeduplicationKey, int RepeatCount)` | 表示一条轻提示（Toast）消息的数据载荷。 |
| 属性 | `bool IsExpirationPaused { get; init; }` | 获取该消息当前是否暂停过期倒计时（例如鼠标悬停阅读时）。 |
| 属性 | `double DurationSeconds { get; init; }` | 总展示时长（秒）。 |
| 属性 | `double RemainingSeconds { get; init; }` | 当前剩余展示时长（秒）。 |
| 属性 | `int RepeatCount { get; init; }` | 同一去重键被合并触发的累计次数（至少为 1）。 |
| 属性 | `long Id { get; init; }` | 队列分配的单调递增唯一标识。 |
| 属性 | `string Text { get; init; }` | 展示文本内容。 |
| 属性 | `string? DeduplicationKey { get; init; }` | 可选去重键；相同键再次入队时会刷新文本与剩余时长。 |
| 属性 | `ToastPriority Priority { get; init; }` | 获取消息优先级（默认 `ToastPriority.Normal`），用于满载时的淘汰判定。 |
| 属性 | `ToastSeverity Severity { get; init; }` | 语义级别。 |

### `ToastPriority` {#type-gframework-godot-ui-toastpriority}

`public enum ToastPriority`

轻提示消息的优先级，用于队列满载时决定保留或淘汰顺序。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Critical` | 关键提示（如连接中断、数据保护警告），不会被低优先级提示挤出。 |
| 字段 | `High` | 高优先级重要提示（如奖励、存档结果）。 |
| 字段 | `Low` | 低优先级辅助提示，满载时最先被淘汰。 |
| 字段 | `Normal` | 常规默认优先级。 |

### `ToastQueueController` {#type-gframework-godot-ui-toastqueuecontroller}

`public sealed class ToastQueueController`

纯托管轻提示队列控制器：支持最大同时展示上限、按可选去重键刷新合并、按优先级淘汰、单条过期暂停与确定性时间步进， 可供 `GodotToastStack` 或无头单元测试独立使用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ToastQueueController(int maxVisible, double defaultDurationSeconds)` | 初始化轻提示队列控制器。 |
| 属性 | `IReadOnlyList<ToastMessage> ActiveMessages { get; }` | 获取当前活跃轻提示列表只读视图（按入队顺序排列）。 |
| 方法 | `bool Dismiss(long id)` | 按消息 ID 主动关闭指定轻提示。 返回：找到并移除返回 `true`。 |
| 方法 | `bool PauseExpiration(long id, bool paused)` | 暂停或恢复指定轻提示的自动过期倒计时（例如玩家将鼠标悬停在卡片上阅读时）。 返回：找到对应活跃消息返回 `true`；未找到返回 `false`。 |
| 方法 | `bool Update(double deltaSeconds)` | 按帧时间推进所有未暂停的活跃提示倒计时并移除已过期条目。 返回：本帧是否有条目过期移除。 |
| 方法 | `ToastMessage? Enqueue(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey)` | 为旧版本二进制调用方保留的四参数入队重载，默认使用 `ToastPriority.Normal`。 返回：新增或刷新后的 `ToastMessage`；文本为空白或被更高优先级队列满载丢弃时返回 `null`。 |
| 方法 | `ToastMessage? Enqueue(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey, ToastPriority priority)` | 向队列推送一条轻提示；若提供 `deduplicationKey` 且已存在相同键，则刷新文案、取较高优先级与倒计时并递增重复计数； 当队列已满时按优先级淘汰最早的最低优先级条目（若所有活跃消息均严格高于新消息优先级，则忽略新消息并返回 `null`）。 返回：新增或刷新后的 `ToastMessage`；文本为空白或被满载高优先级队列丢弃时返回 `null`。 |
| 方法 | `void Clear()` | 清空全部活跃轻提示。 |
| 事件 | `event EventHandler? Changed` | 当活跃消息列表发生新增、刷新、过期、淘汰、关闭或清空时触发。 |

### `ToastSeverity` {#type-gframework-godot-ui-toastseverity}

`public enum ToastSeverity`

轻提示（Toast）消息的语义级别。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Error` | 错误或失败提示。 |
| 字段 | `Info` | 普通信息提示。 |
| 字段 | `Success` | 操作成功提示。 |
| 字段 | `Warning` | 警示或降级提示。 |

### `TooltipHoverStateMachine` {#type-gframework-godot-ui-tooltiphoverstatemachine}

`public sealed class TooltipHoverStateMachine`

纯托管的悬停提示状态机：管理首次悬停延迟、连续切换短延迟（快速切项宽限期）与整像素对齐矩形计算， 可供 `GodotTooltipOverlay` 与无头单元测试复用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TooltipHoverStateMachine(double hoverDelaySeconds, double switchDelaySeconds, double switchGraceSeconds)` | 初始化悬停提示状态机。 |
| 属性 | `bool IsVisible { get; }` | 获取当前提示框是否处于可见状态。 |
| 属性 | `double HoverDelaySeconds { get; set; }` | 获取或设置首次悬停延迟（秒）。 |
| 属性 | `double SwitchDelaySeconds { get; set; }` | 获取或设置连续切换目标时的短延迟（秒）。 |
| 属性 | `double SwitchGraceSeconds { get; set; }` | 获取或设置隐藏后保留快速切换语义的宽限期（秒）。 |
| 属性 | `object? ActiveTarget { get; }` | 获取当前可见目标键。 |
| 属性 | `Rect2 ActiveAnchor { get; }` | 获取当前可见锚点矩形。 |
| 属性 | `string ActiveBody { get; }` | 获取当前可见正文文本。 |
| 属性 | `string ActiveTitle { get; }` | 获取当前可见标题文本。 |
| 方法 | `bool RequestHide(object? targetKey)` | 请求隐藏提示；若提供 `targetKey`，仅在当前活动或待显示目标匹配时隐藏。 返回：可见状态发生变化返回 `true`。 |
| 方法 | `bool RequestShow(object targetKey, string body, Rect2 anchorRect, string? title)` | 请求展示指定目标的提示；若目标文本与标题均为空则隐藏。 若当前正在展示或处于宽限期，则按 `TooltipHoverStateMachine.SwitchDelaySeconds` 切换；否则按 `TooltipHoverStateMachine.HoverDelaySeconds` 等待。 返回：若立即导致可见状态或内容变化返回 `true`。 |
| 方法 | `bool Update(double deltaSeconds)` | 按帧时间推进延迟计时器与切换宽限期。 返回：本帧触发了提示显示或切换返回 `true`。 |
| 方法 | `Rect2 ComputeSnappedRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, float margin, float gap)` | 基于 `GodotUiLayoutMeasure.ComputeClampedPopoverRect(Rect2, Vector2, Rect2, float, float)` 计算整像素对齐且防越界的提示框矩形（纯托管数学函数）。 返回：坐标与尺寸均已对齐至整像素的视口内矩形。 |

## `GFramework.Godot.UI.Settings` {#ns-gframework-godot-ui-settings}

### `ActiveSettingsSectionChangedEventArgs` {#type-gframework-godot-ui-settings-activesettingssectionchangedeventargs}

`public sealed class ActiveSettingsSectionChangedEventArgs`

当 `SettingsShellController` 切换当前激活设置分组时传递的事件参数。

> 初始化激活分组变更事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ActiveSettingsSectionChangedEventArgs(IGameSettingsSection? activeSection)` | 当 `SettingsShellController` 切换当前激活设置分组时传递的事件参数。 |
| 属性 | `IGameSettingsSection? ActiveSection { get; }` | 获取新的当前激活设置分组。 |

### `GodotRebindRow` {#type-gframework-godot-ui-settings-godotrebindrow}

`public class GodotRebindRow`

交互式 Godot 键位/手柄按钮改键行控件： 支持点击进入监听态、按 `Esc` 取消、自动过滤纯修饰键、内联冲突确认与键位互换以及单项恢复默认。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotRebindRow(string actionName, string displayLabel, IInputBindingStore store, GodotRebindRowOptions? options)` | 使用 `IInputBindingStore` 初始化交互式改键行控件。 |
| 构造函数 | `GodotRebindRow(string actionName, string displayLabel, InputBindingDraft draft, GodotRebindRowOptions? options)` | 使用 `InputBindingDraft` 初始化交互式改键行控件。 |
| 属性 | `bool IsListening { get; }` | 获取当前是否处于监听输入状态。 |
| 属性 | `RebindConflictInfo? PendingConflict { get; }` | 获取当前等待用户确认的键位冲突信息。 |
| 属性 | `RebindRowController Controller { get; }` | 获取内部纯逻辑改键控制器。 |
| 属性 | `string ActionName { get; }` | 获取目标动作名称。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void BeginListening()` | 进入监听状态等待下一次输入。 |
| 方法 | `void CancelConflict()` | 取消挂起的冲突提示。 |
| 方法 | `void CancelListening()` | 取消当前监听状态。 |
| 方法 | `void ConfirmConflictSwap()` | 确认冲突并互换两个动作的键位。 |
| 方法 | `void RefreshDisplay()` | 刷新绑定按钮文案与冲突提示栏可见性。 |
| 方法 | `void ResetToDefault()` | 将当前动作恢复为默认绑定。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<RebindCommittedEventArgs>? RebindCommitted` | 当键位变更成功提交时触发。 |
| 事件 | `event EventHandler<RebindConflictEventArgs>? ConflictDetected` | 当检测到需要确认的键位冲突时触发。 |

### `GodotRebindRow.GodotInternal` {#type-gframework-godot-ui-settings-godotrebindrow-godotinternal}

`protected static class GodotRebindRow.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotRebindRow.MethodName` {#type-gframework-godot-ui-settings-godotrebindrow-methodname}

`public class GodotRebindRow.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Notification` | — |
| 字段 | `static readonly StringName BeginListening` | — |
| 字段 | `static readonly StringName BuildMainRow` | — |
| 字段 | `static readonly StringName CancelConflict` | — |
| 字段 | `static readonly StringName CancelListening` | — |
| 字段 | `static readonly StringName ConfirmConflictSwap` | — |
| 字段 | `static readonly StringName IsCaptureCandidate` | — |
| 字段 | `static readonly StringName OnBindingButtonPressed` | — |
| 字段 | `static readonly StringName OnVisibilityChanged` | — |
| 字段 | `static readonly StringName RefreshDisplay` | — |
| 字段 | `static readonly StringName ResetToDefault` | — |

### `GodotRebindRow.PropertyName` {#type-gframework-godot-ui-settings-godotrebindrow-propertyname}

`public class GodotRebindRow.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _bindingButton` | — |
| 字段 | `static readonly StringName _conflictBar` | — |
| 字段 | `static readonly StringName _conflictLabel` | — |
| 字段 | `static readonly StringName ActionName` | — |
| 字段 | `static readonly StringName IsListening` | — |

### `GodotRebindRow.SignalName` {#type-gframework-godot-ui-settings-godotrebindrow-signalname}

`public class GodotRebindRow.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotRebindRowOptions` {#type-gframework-godot-ui-settings-godotrebindrowoptions}

`public sealed class GodotRebindRowOptions`

配置 `GodotRebindRow` 的展示文案与交互行为选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotRebindRowOptions()` | — |
| 属性 | `bool PromptOnConflict { get; init; }` | 获取或设置发生冲突时是否弹出内联确认条（默认 `true`）。 |
| 属性 | `Func<InputBindingDescriptor, string>? BindingDisplayFormatter { get; init; }` | 获取或设置绑定展示标签自定义格式化委托。 |
| 属性 | `Func<RebindConflictInfo, string>? ConflictPromptFormatter { get; init; }` | 获取或设置冲突提示文案格式化委托。 |
| 属性 | `string CancelText { get; init; }` | 获取或设置冲突取消按钮文本。 |
| 属性 | `string ListeningPromptText { get; init; }` | 获取或设置监听按键时按钮上的提示文本。 |
| 属性 | `string ResetButtonText { get; init; }` | 获取或设置恢复默认按钮文本。 |
| 属性 | `string SwapConfirmText { get; init; }` | 获取或设置冲突确认按钮文本。 |
| 属性 | `string UnboundText { get; init; }` | 获取或设置动作未绑定时的展示文本。 |

### `GodotSettingsShell` {#type-gframework-godot-ui-settings-godotsettingsshell}

`public class GodotSettingsShell`

可复用的标签页式 Godot 设置弹窗外壳容器： 通过 `IGameSettingsSection` 插件化承载音频、画面、键位、无障碍等分组， 并提供统一滚动内容区与底部 `Apply / Cancel / Reset Section` 事务操作栏。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSettingsShell(GodotSettingsShellOptions? options)` | 使用可选配置初始化标签页式 Godot 设置外壳。 |
| 属性 | `SettingsRowFactory RowFactory { get; }` | 获取外壳用于构建行控件的共享工厂。 |
| 属性 | `SettingsShellController Controller { get; }` | 获取内部纯逻辑设置外壳协调器。 |
| 方法 | `bool UnregisterSection(string sectionId)` | 按分组标识移除设置分组并销毁其缓存视图。 返回：成功移除返回 `true`。 |
| 方法 | `Task RevertAllAsync(CancellationToken cancellationToken)` | 异步回滚所有未保存草稿。 返回：表示回滚完成的异步任务。 |
| 方法 | `Task<int> ApplyAllAsync(CancellationToken cancellationToken)` | 异步提交所有脏分组变更。 返回：实际提交的分组数量。 |
| 方法 | `void RefreshAll()` | 刷新全部已注册设置分组的数据与页签显示。 |
| 方法 | `void RegisterSection(IGameSettingsSection section)` | 向设置外壳注册新的设置分组并立即刷新页签。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed` | 当底部 Apply、Revert 或 Reset 操作因底层异常失败时触发（草稿保留可供重试）。 |

### `GodotSettingsShell.GodotInternal` {#type-gframework-godot-ui-settings-godotsettingsshell-godotinternal}

`protected static class GodotSettingsShell.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotSettingsShell.MethodName` {#type-gframework-godot-ui-settings-godotsettingsshell-methodname}

`public class GodotSettingsShell.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName OnApplyPressed` | — |
| 字段 | `static readonly StringName OnResetPressed` | — |
| 字段 | `static readonly StringName OnRevertPressed` | — |
| 字段 | `static readonly StringName RebuildTabs` | — |
| 字段 | `static readonly StringName RefreshAll` | — |
| 字段 | `static readonly StringName UnregisterSection` | — |
| 字段 | `static readonly StringName UpdateControlStates` | — |

### `GodotSettingsShell.PropertyName` {#type-gframework-godot-ui-settings-godotsettingsshell-propertyname}

`public class GodotSettingsShell.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _applyButton` | — |
| 字段 | `static readonly StringName _contentHost` | — |
| 字段 | `static readonly StringName _resetButton` | — |
| 字段 | `static readonly StringName _revertButton` | — |
| 字段 | `static readonly StringName _scrollContainer` | — |
| 字段 | `static readonly StringName _tabBar` | — |

### `GodotSettingsShell.SignalName` {#type-gframework-godot-ui-settings-godotsettingsshell-signalname}

`public class GodotSettingsShell.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotSettingsShellOptions` {#type-gframework-godot-ui-settings-godotsettingsshelloptions}

`public sealed class GodotSettingsShellOptions`

配置 `GodotSettingsShell` 底部操作栏与布局文案选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSettingsShellOptions()` | — |
| 属性 | `int FooterSeparation { get; init; }` | 获取或设置底部操作栏按钮间距（像素）。 |
| 属性 | `int ShellSeparation { get; init; }` | 获取或设置主垂直容器间距（像素）。 |
| 属性 | `SettingsRowFactoryOptions? RowFactoryOptions { get; init; }` | 获取或设置传递给各设置分组的行控件工厂配置。 |
| 属性 | `string ApplyButtonText { get; init; }` | 获取或设置应用按钮文案。 |
| 属性 | `string ResetSectionButtonText { get; init; }` | 获取或设置恢复当前分组默认设置按钮文案。 |
| 属性 | `string RevertButtonText { get; init; }` | 获取或设置放弃/取消按钮文案。 |

### `IGameSettingsSection` {#type-gframework-godot-ui-settings-igamesettingssection}

`public interface IGameSettingsSection`

定义可注册到 `GodotSettingsShell` 的单个设置分组页签契约。

> 每个设置分组自主管理其草稿编辑态、脏状态通知、视图构建及事务性应用/回滚/恢复默认逻辑， 从而使外壳容器（`GodotSettingsShell`）无需耦合任何具体设置模型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsDirty { get; }` | 获取当前分组是否存在尚未提交的编辑草稿差异。 |
| 属性 | `int Order { get; }` | 获取用于页签排序的数值（数值越小越靠前，可参考 `SettingsSectionOrders`）。 |
| 属性 | `string SectionId { get; }` | 获取在当前设置外壳中唯一且稳定的分组标识。 |
| 属性 | `string Title { get; }` | 获取展示在页签栏中的分组标题（建议已通过本地化服务解析）。 |
| 方法 | `Control BuildContent(SettingsRowFactory rows)` | 使用外壳提供的统一行控件工厂构建当前分组的 Godot 控件树。 返回：挂载至外壳内容区域的根 `Control`。 |
| 方法 | `Task ApplyAsync(CancellationToken cancellationToken)` | 将当前分组中已修改的草稿提交应用并持久化。 返回：表示提交完成的异步任务。 |
| 方法 | `Task ResetToDefaultsAsync(CancellationToken cancellationToken)` | 将当前分组的设置恢复为默认值并刷新展示。 返回：表示恢复默认完成的异步任务。 |
| 方法 | `Task RevertAsync(CancellationToken cancellationToken)` | 放弃当前分组未提交的草稿并回滚任何实时预览变更。 返回：表示回滚完成的异步任务。 |
| 方法 | `void RefreshFromSource()` | 从当前生效的设置源刷新控件与草稿状态（通常在弹窗重新打开或回滚后调用）。 |
| 事件 | `event EventHandler? DirtyStateChanged` | 当当前分组的 `IGameSettingsSection.IsDirty` 状态发生变化时触发。 |

### `RebindAttemptOutcome` {#type-gframework-godot-ui-settings-rebindattemptoutcome}

`public sealed class RebindAttemptOutcome`

描述 `RebindRowController` 处理一次候选输入后的结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RebindAttemptOutcome(bool Handled, bool Applied, RebindConflictInfo? Conflict, bool Rejected)` | 描述 `RebindRowController` 处理一次候选输入后的结果。 |
| 属性 | `bool Applied { get; init; }` | 是否已直接写入目标存储或草稿。 |
| 属性 | `bool Handled { get; init; }` | 是否已消费该输入。 |
| 属性 | `bool Rejected { get; init; }` | 当输入被作用域或保留键规则拒绝时为 `true`。 |
| 属性 | `RebindConflictInfo? Conflict { get; init; }` | 若进入冲突确认态，返回冲突详情；否则为 `null`。 |

### `RebindCommittedEventArgs` {#type-gframework-godot-ui-settings-rebindcommittedeventargs}

`public sealed class RebindCommittedEventArgs`

当交互式改键行成功提交键位变更时传递的事件参数。

> 初始化键位提交事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RebindCommittedEventArgs(InputRebindResult result)` | 当交互式改键行成功提交键位变更时传递的事件参数。 |
| 属性 | `InputRebindResult Result { get; }` | 获取本次提交的重绑结果。 |

### `RebindConflictEventArgs` {#type-gframework-godot-ui-settings-rebindconflicteventargs}

`public sealed class RebindConflictEventArgs`

当交互式改键行检测到需要用户确认的键位冲突时传递的事件参数。

> 初始化键位冲突事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RebindConflictEventArgs(RebindConflictInfo conflict)` | 当交互式改键行检测到需要用户确认的键位冲突时传递的事件参数。 |
| 属性 | `RebindConflictInfo Conflict { get; }` | 获取检测到的键位冲突详情。 |

### `RebindConflictInfo` {#type-gframework-godot-ui-settings-rebindconflictinfo}

`public sealed class RebindConflictInfo`

描述一次待确认的键位冲突详情。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RebindConflictInfo(string TargetAction, string ConflictingAction, InputBindingDescriptor ProposedBinding)` | 描述一次待确认的键位冲突详情。 |
| 属性 | `InputBindingDescriptor ProposedBinding { get; init; }` | 用户新按下的输入绑定。 |
| 属性 | `string ConflictingAction { get; init; }` | 当前占用该键位的另一动作名称。 |
| 属性 | `string TargetAction { get; init; }` | 当前正在改键的动作名称。 |

### `RebindRowController` {#type-gframework-godot-ui-settings-rebindrowcontroller}

`public sealed class RebindRowController`

`GodotRebindRow` 的纯 C# 交互状态机： 负责监听切换、冲突探测、二次确认互换、取消与恢复默认，不依赖原生 Godot 节点即可完整单元测试。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RebindRowController(string actionName, IInputBindingStore store, bool promptOnConflict)` | 使用 `IInputBindingStore` 初始化改键行控制器。 |
| 构造函数 | `RebindRowController(string actionName, InputBindingDraft draft, bool promptOnConflict)` | 使用 `InputBindingDraft` 初始化改键行控制器。 |
| 属性 | `bool IsListening { get; }` | 获取是否正在监听用户输入。 |
| 属性 | `bool WasLastAttemptRejected { get; }` | 获取最近一次输入尝试是否被规则拒绝（例如保留键或非作用域动作）。 |
| 属性 | `RebindConflictInfo? PendingConflict { get; }` | 获取当前挂起等待确认的冲突信息；无冲突时为 `null`。 |
| 属性 | `RebindRowStatus Status { get; }` | 获取当前交互状态。 |
| 属性 | `string ActionName { get; }` | 获取绑定的目标动作名称。 |
| 方法 | `InputBindingDescriptor? GetCurrentPrimaryBinding()` | 读取当前动作的主绑定描述（若未绑定或为 Unbound 则返回 `null`）。 返回：主绑定描述或 `null`。 |
| 方法 | `InputRebindResult? ConfirmConflictSwap()` | 确认挂起的键位冲突并执行与冲突动作的键位互换。 返回：提交结果；若当前无挂起冲突则返回 `null`。 |
| 方法 | `RebindAttemptOutcome HandleCapturedBinding(InputBindingDescriptor candidate)` | 处理监听状态下捕获到的候选输入绑定。 返回：处理结果。 |
| 方法 | `void BeginListening()` | 进入监听下一次输入的状态，并清除此前挂起的冲突。 |
| 方法 | `void Cancel()` | 取消当前监听或冲突确认态，回到空闲状态。 |
| 方法 | `void ResetToDefault()` | 将当前动作重置为默认绑定。 |
| 事件 | `event EventHandler<RebindCommittedEventArgs>? RebindCommitted` | 当键位变更成功应用到草稿或存储时触发。 |
| 事件 | `event EventHandler<RebindConflictEventArgs>? ConflictDetected` | 当检测到需要用户确认的键位冲突时触发。 |
| 事件 | `event EventHandler? StateChanged` | 当状态或挂起冲突变化时触发。 |

### `RebindRowStatus` {#type-gframework-godot-ui-settings-rebindrowstatus}

`public enum RebindRowStatus`

描述交互式改键行（`GodotRebindRow`）当前所处的交互状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AwaitingConflictConfirmation` | 检测到与另一动作的键位冲突，等待用户确认互换或取消。 |
| 字段 | `Idle` | 空闲展示当前绑定。 |
| 字段 | `Listening` | 正在监听下一次按键/按钮输入。 |

### `SettingsBusyStateChangedEventArgs` {#type-gframework-godot-ui-settings-settingsbusystatechangedeventargs}

`public sealed class SettingsBusyStateChangedEventArgs`

设置外壳异步事务忙碌状态变化时的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsBusyStateChangedEventArgs(bool isBusy)` | 设置外壳异步事务忙碌状态变化时的事件参数。 |
| 属性 | `bool IsBusy { get; }` | 获取当前是否正忙于异步设置操作。 |

### `SettingsDirtyStateChangedEventArgs` {#type-gframework-godot-ui-settings-settingsdirtystatechangedeventargs}

`public sealed class SettingsDirtyStateChangedEventArgs`

当 `SettingsShellController` 聚合的未保存脏状态发生变化时传递的事件参数。

> 初始化脏状态变更事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsDirtyStateChangedEventArgs(bool hasUnsavedChanges)` | 当 `SettingsShellController` 聚合的未保存脏状态发生变化时传递的事件参数。 |
| 属性 | `bool HasUnsavedChanges { get; }` | 获取当前是否存在未保存更改。 |

### `SettingsRowFactory` {#type-gframework-godot-ui-settings-settingsrowfactory}

`public sealed class SettingsRowFactory`

统一构建常见 Godot 设置项行控件（分组标题、开关、滑条、下拉选项、动作按钮与自定义控件行）的工厂， 保持不同设置分组之间的对齐规范与主题一致性。

> 使用可选布局配置初始化设置行工厂。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsRowFactory(SettingsRowFactoryOptions? options)` | 统一构建常见 Godot 设置项行控件（分组标题、开关、滑条、下拉选项、动作按钮与自定义控件行）的工厂， 保持不同设置分组之间的对齐规范与主题一致性。 |
| 属性 | `SettingsRowFactoryOptions Options { get; }` | 获取当前工厂生效的布局配置。 |
| 方法 | `double ClampSliderValue(double value, double min, double max)` | 将滑条输入值夹取并对齐到合法范围 `[min, max]`。 返回：处于 `[min, max]` 内的有限数值。 |
| 方法 | `HBoxContainer CreateCustomRow(string label, Control editorControl, string? tooltip)` | 创建左标签、右自定义编辑控件的标准两列设置行。 返回：装配完成的 `HBoxContainer`。 |
| 方法 | `Label CreateSectionHeader(string title)` | 创建用于分隔设置子组的标题标签。 返回：配置好的 `Label` 控件。 |
| 方法 | `string FormatDecimal(double value, int decimals)` | 将数值格式化为固定小数位文本。 返回：不变区域格式化的数值字符串。 |
| 方法 | `string FormatPercentage(double ratio)` | 将浮点比例（例如 `0.0..1.0`）格式化为整数百分比文本（如 `"80%"`）。 返回：格式化后的百分比字符串。 |
| 方法 | `ValueTuple<HBoxContainer, Button> CreateActionRow(string label, string buttonText, Action onPressed, string? tooltip)` | 创建带单个动作按钮（`Button`）的设置行。 返回：行容器与内部 `Button` 控件。 |
| 方法 | `ValueTuple<HBoxContainer, CheckButton> CreateToggleRow(string label, bool initialValue, Action<bool> onChanged, string? tooltip)` | 创建带布尔开关（`CheckButton`）的设置行。 返回：行容器与内部 `CheckButton` 控件。 |
| 方法 | `ValueTuple<HBoxContainer, HSlider, Label> CreateSliderRow(SettingsSliderRowSpec spec)` | 创建带水平滑条（`HSlider`）与实时数值读数的设置行。 返回：行容器、滑条与数值读数标签。 |
| 方法 | `ValueTuple<HBoxContainer, OptionButton> CreateOptionRow(string label, IReadOnlyList<string> items, int selectedIndex, Action<int> onSelected, string? tooltip)` | 创建带下拉选项列表（`OptionButton`）的设置行。 返回：行容器与内部 `OptionButton` 控件。 |

### `SettingsRowFactoryOptions` {#type-gframework-godot-ui-settings-settingsrowfactoryoptions}

`public sealed class SettingsRowFactoryOptions`

配置 `SettingsRowFactory` 生成设置行时的布局尺寸与间距参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsRowFactoryOptions()` | — |
| 属性 | `float ControlMinWidth { get; init; }` | 获取或设置右侧编辑控件最小宽度（像素）。 |
| 属性 | `float LabelMinWidth { get; init; }` | 获取或设置标签列最小宽度（像素）。 |
| 属性 | `float RowMinHeight { get; init; }` | 获取或设置单行最小高度（像素）。 |
| 属性 | `float SliderValueMinWidth { get; init; }` | 获取或设置滑条数值读数标签的最小宽度（像素）。 |
| 属性 | `int RowSeparation { get; init; }` | 获取或设置单行内左右元素之间的水平间距（像素）。 |
| 属性 | `string? RowLabelVariation { get; init; }` | 获取或设置行标签使用的可选 `ThemeTypeVariation` 名称。 |
| 属性 | `string? SectionHeaderVariation { get; init; }` | 获取或设置分组小标题使用的可选 `ThemeTypeVariation` 名称。 |

### `SettingsSectionOrders` {#type-gframework-godot-ui-settings-settingssectionorders}

`public static class SettingsSectionOrders`

为 `GodotSettingsShell` 提供标准的设置分组页签排序常量， 使内置与扩展设置节在未手工协调顺序时仍保持一致的展示次序。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `const int Accessibility` | 无障碍设置分组默认排序值。 |
| 字段 | `const int Advanced` | 高级与诊断设置分组默认排序值。 |
| 字段 | `const int Audio` | 音频设置分组默认排序值。 |
| 字段 | `const int Controls` | 键位与控制器设置分组默认排序值。 |
| 字段 | `const int CustomBase` | 业务自定义设置分组的推荐起始排序基值。 |
| 字段 | `const int Gameplay` | 玩法体验设置分组默认排序值。 |
| 字段 | `const int General` | 常规设置分组默认排序值。 |
| 字段 | `const int Graphics` | 画面与显示设置分组默认排序值。 |
| 字段 | `const int Input` | 输入设置分组的语义别名（等同于 `SettingsSectionOrders.Controls`）。 |
| 字段 | `const int Localization` | 语言与本地化设置分组默认排序值。 |
| 字段 | `const int Network` | 网络与联机设置分组默认排序值。 |
| 字段 | `const int Video` | 画面与显示设置分组的语义别名（等同于 `SettingsSectionOrders.Graphics`）。 |

### `SettingsShellController` {#type-gframework-godot-ui-settings-settingsshellcontroller}

`public sealed class SettingsShellController`

`GodotSettingsShell` 的纯 C# 事务与页签协调器： 负责按 `IGameSettingsSection.Order` 稳定排序、维护当前激活分组、汇总全局脏状态， 并串行协调多分组的异步应用、回滚与恢复默认操作（保留调用方同步上下文以保障 Godot 主线程安全）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsShellController()` | — |
| 属性 | `bool HasUnsavedChanges { get; }` | 获取是否存在任意分组包含未保存的草稿变更。 |
| 属性 | `bool IsBusy { get; }` | 获取当前是否存在正在执行的异步设置事务操作。 |
| 属性 | `IGameSettingsSection? ActiveSection { get; }` | 获取当前选中的设置分组；无分组时为 `null`。 |
| 属性 | `int ActiveIndex { get; }` | 获取当前选中的分组索引；无分组时为 `-1`。 |
| 属性 | `IReadOnlyList<IGameSettingsSection> Sections { get; }` | 获取已按 `IGameSettingsSection.Order` 与 `IGameSettingsSection.SectionId` 排序的只读分组列表。 |
| 方法 | `bool SelectSection(int index)` | 按索引切换当前激活设置分组（事务进行期间忽略切换以防止活动分组在恢复默认途中漂移）。 返回：索引有效且切换完成返回 `true`。 |
| 方法 | `bool SelectSectionById(string sectionId)` | 按稳定分组标识切换当前激活设置分组。 返回：找到并选中返回 `true`。 |
| 方法 | `bool UnregisterSection(string sectionId)` | 按分组标识移除已注册的设置分组。 返回：成功移除返回 `true`；未找到返回 `false`。 |
| 方法 | `Task ResetAllSectionsAsync(CancellationToken cancellationToken)` | 将所有已注册分组依次恢复为默认设置（保留调用方同步上下文且拒绝并发重叠调用）。 返回：表示恢复完成的异步任务。 |
| 方法 | `Task RevertAllAsync(CancellationToken cancellationToken)` | 回滚全部设置分组的未保存草稿与实时预览（保留调用方同步上下文且拒绝并发重叠调用）。 返回：表示回滚完成的异步任务。 |
| 方法 | `Task<bool> ResetActiveSectionAsync(CancellationToken cancellationToken)` | 将当前激活分组恢复为默认设置（保留调用方同步上下文且拒绝并发重叠调用）。 返回：若存在激活分组并完成恢复返回 `true`。 |
| 方法 | `Task<bool> TryApplyAllAsync(CancellationToken cancellationToken)` | 供 UI 按钮信号调用的安全提交入口：当已有操作在进行时忽略重叠触发， 并捕获可恢复异常后通过 `SettingsShellController.OperationFailed` 上报且保留未保存草稿供玩家重试。 返回：提交成功返回 `true`；忙碌忽略、取消或异常返回 `false`。 |
| 方法 | `Task<bool> TryResetActiveSectionAsync(CancellationToken cancellationToken)` | 供 UI 按钮信号调用的安全恢复默认入口：当已有操作在进行时忽略重叠触发， 并捕获可恢复异常后通过 `SettingsShellController.OperationFailed` 上报。 返回：存在激活分组并恢复成功返回 `true`；无激活分组、忙碌忽略、取消或异常返回 `false`。 |
| 方法 | `Task<bool> TryRevertAllAsync(CancellationToken cancellationToken)` | 供 UI 按钮信号调用的安全回滚入口：当已有操作在进行时忽略重叠触发， 并捕获可恢复异常后通过 `SettingsShellController.OperationFailed` 上报。 返回：回滚成功返回 `true`；忙碌忽略、取消或异常返回 `false`。 |
| 方法 | `Task<int> ApplyAllAsync(CancellationToken cancellationToken)` | 依次提交全部处于脏状态的设置分组（保留调用方同步上下文且拒绝并发重叠调用）。 返回：本次实际执行提交的分组数量。 |
| 方法 | `void RefreshAll()` | 通知所有已注册分组从持久化或运行态源刷新展示数据。 |
| 方法 | `void RegisterSection(IGameSettingsSection section)` | 注册一个设置分组并按 `(Order, SectionId)` 重新稳定排序。 |
| 事件 | `event EventHandler<ActiveSettingsSectionChangedEventArgs>? ActiveSectionChanged` | 当当前激活分组变化时触发。 |
| 事件 | `event EventHandler<SettingsBusyStateChangedEventArgs>? BusyStateChanged` | 当异步事务忙碌状态变化时触发。 |
| 事件 | `event EventHandler<SettingsDirtyStateChangedEventArgs>? DirtyStateChanged` | 当任意分组脏状态变化时触发。 |
| 事件 | `event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed` | 当 UI 触发的异步设置事务发生可恢复异常时触发。 |
| 事件 | `event EventHandler? ChangesApplied` | 当全部脏分组成功提交应用后触发。 |
| 事件 | `event EventHandler? ChangesReverted` | 当草稿回滚完成后触发。 |
| 事件 | `event EventHandler? SectionsChanged` | 当分组集合或排序发生变化时触发。 |

### `SettingsShellOperationFailedEventArgs` {#type-gframework-godot-ui-settings-settingsshelloperationfailedeventargs}

`public sealed class SettingsShellOperationFailedEventArgs`

设置外壳异步应用、回滚或恢复默认操作失败时的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsShellOperationFailedEventArgs(string operationName, Exception exception)` | 设置外壳异步应用、回滚或恢复默认操作失败时的事件参数。 |
| 属性 | `Exception Exception { get; }` | 获取触发失败的异常实例。 |
| 属性 | `string OperationName { get; }` | 获取失败的操作名称。 |

### `SettingsSliderRowSpec` {#type-gframework-godot-ui-settings-settingssliderrowspec}

`public sealed class SettingsSliderRowSpec`

构造滑条设置行所需的参数配置对象，避免过长参数列表并明确范围与步长契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsSliderRowSpec(string Label, double Min, double Max, double Step, double InitialValue, Action<double> OnChanged, Func<double, string>? ValueFormatter, string? Tooltip)` | 构造滑条设置行所需的参数配置对象，避免过长参数列表并明确范围与步长契约。 |
| 属性 | `Action<double> OnChanged { get; init; }` | 值变化时的回调。 |
| 属性 | `double InitialValue { get; init; }` | 初始数值。 |
| 属性 | `double Max { get; init; }` | 滑条最大值。 |
| 属性 | `double Min { get; init; }` | 滑条最小值。 |
| 属性 | `double Step { get; init; }` | 滑条步进值（必须大于 0）。 |
| 属性 | `Func<double, string>? ValueFormatter { get; init; }` | 可选数值读数格式化器；为空时按小数格式化。 |
| 属性 | `string Label { get; init; }` | 设置项展示标签。 |
| 属性 | `string? Tooltip { get; init; }` | 可选悬停说明文本。 |

## `GFramework.Godot.Versioning` {#ns-gframework-godot-versioning}

### `GameVersionFormatter` {#type-gframework-godot-versioning-gameversionformatter}

`public static class GameVersionFormatter`

通用游戏版本号与提交哈希格式化工具： 与 MSBuild 可选生成的 `BuildVersionInfo` 配合使用，为标题画面、日志与诊断包提供一致的版本展示格式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string FormatDisplay(string? version, string? gitCommitShort, string? prefix)` | 将版本号与可选短 Git 提交哈希格式化为紧凑展示串（例如 `"v1.2.3 (a1b2c3d)"`）。 若提交哈希为空或为 `"unknown"`，则仅返回短版本号。 返回：适合展示在标题画面角落或关于弹窗的版本文本。 |
| 方法 | `string FormatFull(string? version, string? gitCommitShort, string? informationalVersion)` | 格式化完整的诊断信息版本串（优先采用合法的 `informationalVersion`， 否则由 `version` 与 `gitCommitShort` 拼接为 `version+commit`）。 返回：不含多余空白与控制字符的诊断版本串。 |
| 方法 | `string FormatShort(string? version, string? prefix)` | 提取不含 `+metadata` 后缀的短版本号，并可选附加前缀（例如 `"v1.2.3"`）。 返回：规范化后的短版本文本。 |
| 方法 | `string NormalizeCommitShort(string? commit, int maxLength)` | 规范化 Git 提交哈希：去除空白与前导 `g` 前缀、识别 `unknown` 占位值， 并在长度超过 `maxLength` 时截断为短哈希。 返回：规范化后的小写短哈希；无效或未知时返回空字符串。 |
| 方法 | `string StripBuildMetadata(string? version)` | 去除 SemVer 文本中的 `+build-metadata` 后缀并裁剪空白。 返回：不含构建元数据的版本核心文本；输入为空白时返回空字符串。 |
