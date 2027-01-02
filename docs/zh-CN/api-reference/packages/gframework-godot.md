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
| 命名空间数 | 25 |
| 已记录类型数 | 474 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-godot)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Godot.Audio`](#ns-gframework-godot-audio) | 51 |
| [`GFramework.Godot.Camera`](#ns-gframework-godot-camera) | 8 |
| [`GFramework.Godot.Content`](#ns-gframework-godot-content) | 4 |
| [`GFramework.Godot.Coroutine`](#ns-gframework-godot-coroutine) | 9 |
| [`GFramework.Godot.Data`](#ns-gframework-godot-data) | 10 |
| [`GFramework.Godot.Diagnostics`](#ns-gframework-godot-diagnostics) | 23 |
| [`GFramework.Godot.Extensions`](#ns-gframework-godot-extensions) | 3 |
| [`GFramework.Godot.Extensions.Signal`](#ns-gframework-godot-extensions-signal) | 2 |
| [`GFramework.Godot.Host`](#ns-gframework-godot-host) | 13 |
| [`GFramework.Godot.Input`](#ns-gframework-godot-input) | 15 |
| [`GFramework.Godot.Localization`](#ns-gframework-godot-localization) | 5 |
| [`GFramework.Godot.Logging`](#ns-gframework-godot-logging) | 5 |
| [`GFramework.Godot.Pause`](#ns-gframework-godot-pause) | 1 |
| [`GFramework.Godot.Pool`](#ns-gframework-godot-pool) | 2 |
| [`GFramework.Godot.Rendering`](#ns-gframework-godot-rendering) | 15 |
| [`GFramework.Godot.Scene`](#ns-gframework-godot-scene) | 41 |
| [`GFramework.Godot.Setting`](#ns-gframework-godot-setting) | 8 |
| [`GFramework.Godot.Setting.Data`](#ns-gframework-godot-setting-data) | 3 |
| [`GFramework.Godot.Storage`](#ns-gframework-godot-storage) | 3 |
| [`GFramework.Godot.Text`](#ns-gframework-godot-text) | 21 |
| [`GFramework.Godot.Text.Effects`](#ns-gframework-godot-text-effects) | 45 |
| [`GFramework.Godot.Typography`](#ns-gframework-godot-typography) | 10 |
| [`GFramework.Godot.UI`](#ns-gframework-godot-ui) | 134 |
| [`GFramework.Godot.UI.Settings`](#ns-gframework-godot-ui-settings) | 42 |
| [`GFramework.Godot.Versioning`](#ns-gframework-godot-versioning) | 1 |

## `GFramework.Godot.Audio` {#ns-gframework-godot-audio}

### `AudioAmbientChannelManager` {#type-gframework-godot-audio-audioambientchannelmanager}

`public sealed class AudioAmbientChannelManager`

纯托管多通道命名环境音编排器：为每个独立命名环境通道（如 `"weather"`、`"ambience"`、`"crowd"`） 按需创建并驱动独立的 `AudioAmbientFader` 状态机，支持多层并行环境音淡入淡出与统一清理。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioAmbientChannelManager(Func<string, IAudioAmbientVoiceSink> sinkFactory, float silentDb, float fadeOutRate, float fadeInRate)` | 纯托管多通道命名环境音编排器：为每个独立命名环境通道（如 `"weather"`、`"ambience"`、`"crowd"`） 按需创建并驱动独立的 `AudioAmbientFader` 状态机，支持多层并行环境音淡入淡出与统一清理。 |
| 属性 | `int ChannelCount { get; }` | 获取已注册的命名环境通道数量。 |
| 属性 | `IReadOnlyList<string> ChannelNames { get; }` | 获取所有已创建命名环境通道名称只读列表。 |
| 方法 | `bool StopChannel(string channel, bool immediate)` | 停止指定命名环境通道（支持平滑淡出或立即停止并重置）。 返回：目标通道存在且已应用停止操作时返回 `true`。 |
| 方法 | `bool TryGetFader(string channel, out AudioAmbientFader? fader)` | 尝试获取指定命名环境通道的底层淡入淡出状态机。 返回：通道存在时返回 `true`。 |
| 方法 | `string? GetRequestedTrack(string channel)` | 获取指定命名环境通道最新请求的音轨标识键；通道不存在时返回 `null`。 返回：请求中的音轨标识键或 `null`。 |
| 方法 | `void ResetAll()` | 立即重置并清空所有命名环境通道状态。 |
| 方法 | `void SetChannelTrack(string channel, string? trackId, float targetGainDb)` | 在指定命名环境通道上平滑切换目标音轨；若通道尚不存在且 `trackId` 非空则按需创建。 |
| 方法 | `void StopAll(bool immediate)` | 停止所有命名环境通道（支持平滑淡出或立即停止）。 |
| 方法 | `void Update(float deltaSeconds)` | 按帧推进所有命名环境通道的淡入淡出状态机。 |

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

纯托管音频总线增益闪避（Ducking）平滑插值状态机（驱动 `AudioEffectAmplify` 音量衰减， 支持单目标设置以及多来源命名闪避栈与定时自动回弹，回归 0 dB 时自动旁路）。

> 当同时存在多个活跃命名闪避源（通过 `AudioBusDuckingState.SetDuckSource(string, float)` 或 `AudioBusDuckingState.TriggerTimedDuck(string, float, float)` 注册）时， 最终生效的 `AudioBusDuckingState.TargetGainDb` 采用“最深衰减优先（最小分贝值）”语义： `TargetGainDb = min(BaseTargetGainDb, min(ActiveDuckSources))`， 从而避免多个并发事件叠加导致音频被过度压低；当较深来源过期或清除后，会自动平滑恢复至其余活跃来源或基准目标。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioBusDuckingState(float smoothingRate)` | 纯托管音频总线增益闪避（Ducking）平滑插值状态机（驱动 `AudioEffectAmplify` 音量衰减， 支持单目标设置以及多来源命名闪避栈与定时自动回弹，回归 0 dB 时自动旁路）。 |
| 属性 | `bool ShouldEnableEffect { get; }` | 获取是否应启用放大/衰减效果（增益偏离 `0 dB` 超过 `0.05 dB` 时启用，否则旁路）。 |
| 属性 | `float CurrentGainDb { get; }` | 获取当前生效增益（dB，常规态为 `0f`）。 |
| 属性 | `float SmoothingRate { get; }` | 获取指数平滑逼近速率。 |
| 属性 | `float TargetGainDb { get; }` | 获取合成后的当前目标增益（dB；取基准目标与所有活跃命名闪避源中的最小值）。 |
| 属性 | `int ActiveDuckSourceCount { get; }` | 获取当前活跃的命名闪避源数量。 |
| 方法 | `bool ClearDuckSource(string key)` | 移除指定键名的闪避源并重新计算合成目标增益。 返回：成功移除已存在键时返回 `true`。 |
| 方法 | `bool HasDuckSource(string key)` | 检查指定键名的闪避源当前是否处于活跃状态。 返回：存在该活跃闪避源时返回 `true`。 |
| 方法 | `bool TryGetDuckSourceGainDb(string key, out float gainDb)` | 尝试查询指定活跃命名闪避源的分贝偏移值。 返回：存在该活跃闪避源时返回 `true`。 |
| 方法 | `bool Update(float deltaSeconds)` | 按帧增量推进定时闪避倒计时并平滑逼近当前目标增益。 返回：增益发生有效变化时返回 `true`。 |
| 方法 | `void ClearAllDuckSources()` | 清除全部命名闪避源并恢复为基准目标增益。 |
| 方法 | `void SetDucked(bool ducked, float duckGainDb)` | 切换标准闪避状态（作用于基准目标增益，不清除独立命名闪避源）。 |
| 方法 | `void SetDuckSource(string key, float duckDb)` | 注册或更新一个持续生效的命名闪避源（直至显式调用 `AudioBusDuckingState.ClearDuckSource(string)` 或 `AudioBusDuckingState.ClearAllDuckSources()`）。 |
| 方法 | `void SetTargetGainDb(float gainDb)` | 设置基准目标增益（dB，夹取至 `[-80, 24]`）；若同时存在更深的命名闪避源，则最终目标保持最深衰减。 |
| 方法 | `void SnapToTarget()` | 立即跳转至目标增益而不经过插值过渡。 |
| 方法 | `void TriggerTimedDuck(string key, float duckDb, float holdSeconds)` | 触发或续期一个定时命名闪避源；在保持 `holdSeconds` 秒后于 `AudioBusDuckingState.Update(float)` 中自动移除并平滑恢复。 当 `holdSeconds` 非正或非有限时，立即清除该键的闪避源。 |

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

纯托管音效清单目录与确定性无连续重复变体选择器：负责解析 `audio_manifest.json` 中的 `cues`、 `bgm` 与 `ambient` 分区，存储默认播放策略，并为多变体音效提供可复现的洗牌索引选择。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioCueCatalog(uint seed)` | 使用可选确定性随机种子初始化音效清单目录。 |
| 属性 | `IEnumerable<AudioCueDefinition> Definitions { get; }` | 获取当前已注册的全部音效定义枚举。 |
| 属性 | `IEnumerable<AudioTrackDefinition> AmbientDefinitions { get; }` | 获取当前已注册的全部环境音定义枚举。 |
| 属性 | `IEnumerable<AudioTrackDefinition> BgmDefinitions { get; }` | 获取当前已注册的全部背景音乐定义枚举。 |
| 属性 | `int AmbientCount { get; }` | 获取已注册环境音（`ambient`）定义数量。 |
| 属性 | `int BgmCount { get; }` | 获取已注册背景音乐（`bgm`）定义数量。 |
| 属性 | `int Count { get; }` | 获取已注册音效定义数量。 |
| 属性 | `int SampleRate { get; }` | 获取清单声明的统一采样率（Hz）；未从清单加载时为 `0`。 |
| 属性 | `IReadOnlyDictionary<string, string> PrefixVoiceGroupRules { get; }` | 获取当前已注册的音效前缀声道组路由规则只读视图。 |
| 方法 | `AudioCueCatalog LoadFromJson(string json, uint seed)` | 从 JSON 文本解析并构建一个新的 `AudioCueCatalog` 实例。 返回：包含清单内所有音效与音轨定义的目录实例。 |
| 方法 | `AudioManifestMergeResult MergeManifestJson(string json)` | 将 JSON 清单内容合并注册到当前目录中（支持 `cues`、`bgm` 与 `ambient` 分区）， 并返回包含三类增量解析条目的结构化结果。 返回：本次调用增量解析并合并的音效、BGM 与环境音条目。 |
| 方法 | `bool RemovePrefixVoiceGroupRule(string prefix)` | 移除指定前缀对应的声道组路由规则。 返回：成功移除既有规则返回 `true`。 |
| 方法 | `bool TryGetAmbientDefinition(string trackId, out AudioTrackDefinition? definition)` | 尝试按标识获取环境音轨定义。 返回：存在该定义时返回 `true`。 |
| 方法 | `bool TryGetBgmDefinition(string trackId, out AudioTrackDefinition? definition)` | 尝试按标识获取背景音乐音轨定义。 返回：存在该定义时返回 `true`。 |
| 方法 | `bool TryGetDefinition(string cueId, out AudioCueDefinition? definition)` | 尝试按标识获取音效定义。 返回：存在该定义时返回 `true`。 |
| 方法 | `bool TryResolvePrefixVoiceGroup(string cueId, out string? voiceGroup)` | 根据已注册的前缀规则为给定音效标识解析声道组（多规则命中时最长前缀胜出）。 返回：命中任意前缀规则时返回 `true`。 |
| 方法 | `int SelectNextVariantIndex(string cueId, int variantCount)` | 为指定音效选择一个确定性变体下标；当 `variantCount` 大于 1 时避免连续两次选中同一变体。 返回：选中的零基变体下标。 |
| 方法 | `IReadOnlyList<AudioCueDefinition> MergeJson(string json)` | 将 JSON 清单内容合并注册到当前目录中（支持 `cues`、`bgm` 与 `ambient` 分区）， 并返回本次调用增量解析的音效定义列表。 返回：本次调用解析并合并的音效定义列表。 |
| 方法 | `string ResolveVoiceGroup(string cueId, string fallbackVoiceGroup)` | 按“已注册音效定义 &gt; 最长匹配前缀规则 &gt; 回退声道组”的优先级解析音效的目标声道组。 返回：解析后的声道组名称。 |
| 方法 | `void ClearPrefixVoiceGroupRules()` | 清空全部已注册的前缀声道组路由规则。 |
| 方法 | `void Register(AudioCueDefinition definition)` | 以代码方式注册或更新一条音效定义。 |
| 方法 | `void RegisterAmbientDefinition(AudioTrackDefinition definition)` | 以代码方式注册或更新一条环境音轨定义。 |
| 方法 | `void RegisterBgmDefinition(AudioTrackDefinition definition)` | 以代码方式注册或更新一条背景音乐音轨定义。 |
| 方法 | `void RegisterPrefixVoiceGroupRule(string prefix, string voiceGroup)` | 注册或更新一条基于音效标识前缀的声道组路由规则（多条规则同时命中时按最长前缀优先）。 |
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
| 属性 | `float PitchScaleBias { get; init; }` | 获取或设置默认加性音高倍率偏移（默认 `0f` 表示基准 `1.0f`，例如 `+0.15f` 表示中心音高 `1.15f`）。 |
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

### `AudioCueFrameDeduplicator` {#type-gframework-godot-audio-audiocueframededuplicator}

`public sealed class AudioCueFrameDeduplicator`

纯托管单帧最大优先级音效去重器：支持显式 `AudioCueFrameDeduplicator.BeginFrame()`/`AudioCueFrameDeduplicator.EndFrame(Action<AudioCuePlayRequest>, Action<PendingFrameCue>)` 批处理去重 （同一音效在单帧内仅保留最高优先级请求，同优先级下取更高分贝增益）以及可选毫秒滑动去重窗， 防止同一逻辑帧内大量并发命中触发重复音效洪峰并挤占声道预算。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioCueFrameDeduplicator()` | — |
| 属性 | `bool IsFrameActive { get; }` | 获取当前是否处于显式 `AudioCueFrameDeduplicator.BeginFrame()`..`AudioCueFrameDeduplicator.EndFrame(Action<AudioCuePlayRequest>, Action<PendingFrameCue>)` 去重帧批处理中。 |
| 属性 | `int PendingCount { get; }` | 获取当前活跃帧批中等待冲刷的去重后音效条目数。 |
| 属性 | `long DeduplicatedCount { get; }` | 获取最近一次去重过程中被折叠/丢弃的重复请求累计次数。 |
| 方法 | `bool CanAdmitInWindow(string cueId, int priority, ulong nowMsec, ulong windowMsec)` | 检查当前音效请求在给定毫秒去重窗口内是否允许放行（不提前提交窗口记录，避免后续声道分配失败阻塞重试）。 返回：允许继续尝试分配声道返回 `true`；被窗口去重拦截返回 `false`。 |
| 方法 | `bool EnqueueSpatial(AudioCuePlayRequest request, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialResult spatialResult, float gainDbOffset, AudioCueOptions? cueOptions, AudioSpatialOptions? spatialOptions)` | 将一条 2D 空间音效请求提交到当前活跃帧批中并按最大优先级合并去重。 返回：本次请求成为胜出者返回 `true`；被折叠返回 `false`。 |
| 方法 | `bool EnqueueStandard(AudioCuePlayRequest request)` | 将一条标准音效请求提交到当前活跃帧批中；若同一 `AudioCuePlayRequest.CueId` 已存在， 仅保留更高优先级（其次更高分贝增益）的胜出请求。 返回：本次请求替换或成为当前胜出者返回 `true`；被更高/同级既有请求折叠返回 `false`。 |
| 方法 | `bool TryAdmitInWindow(string cueId, int priority, ulong nowMsec, ulong windowMsec)` | 在未启用显式帧批时按给定毫秒去重窗口判定当前音效请求是否应放行并立即提交窗口记录； 窗口期内仅放行严格高于上次准入优先级的同标识请求。 返回：允许播放返回 `true`；被窗口去重拦截返回 `false`。 |
| 方法 | `int EndFrame(Action<AudioCuePlayRequest> dispatchStandard, Action<AudioCueFrameDeduplicator.PendingFrameCue>? dispatchSpatial)` | 结束当前帧批并在最外层作用域关闭时按优先级降序（同优先级按到达序）依次派发所有去重后的胜出音效。 返回：本次冲刷实际派发的去重胜出条目数量。 |
| 方法 | `void BeginFrame()` | 开启一个单帧去重批处理作用域（支持可重入嵌套计数，仅在最外层 `AudioCueFrameDeduplicator.EndFrame(Action<AudioCuePlayRequest>, Action<PendingFrameCue>)` 时冲刷）。 |
| 方法 | `void CommitWindowAdmission(string cueId, int priority, ulong nowMsec)` | 在音效成功通过声道准入与资源解析后提交本次去重窗口记录。 |
| 方法 | `void Reset()` | 清空全部待冲刷条目、窗口状态与统计计数。 |

### `AudioCueFrameDeduplicator.PendingFrameCue` {#type-gframework-godot-audio-audiocueframededuplicator-pendingframecue}

`public readonly struct AudioCueFrameDeduplicator.PendingFrameCue`

表示一条在当前去重帧批中等待冲刷的音效载荷（支持标准与 2D 空间两类调度）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PendingFrameCue(AudioCuePlayRequest Request, bool IsSpatial, Vector2 WorldPosition, Vector2 ListenerPosition, AudioSpatialResult SpatialResult, float GainDbOffset, AudioCueOptions? CueOptions, AudioSpatialOptions? SpatialOptions, long ArrivalOrder)` | 表示一条在当前去重帧批中等待冲刷的音效载荷（支持标准与 2D 空间两类调度）。 |
| 属性 | `AudioCueOptions? CueOptions { get; init; }` | 可选单次音效覆写选项。 |
| 属性 | `AudioCuePlayRequest Request { get; init; }` | 已解析清单与空间增益后的音效播放请求。 |
| 属性 | `AudioSpatialOptions? SpatialOptions { get; init; }` | 可选空间衰减配置。 |
| 属性 | `AudioSpatialResult SpatialResult { get; init; }` | 预计算的空间衰减与声像结果。 |
| 属性 | `bool IsSpatial { get; init; }` | 是否为 2D 空间音效载荷。 |
| 属性 | `float GainDbOffset { get; init; }` | 调用方附加分贝增益偏移。 |
| 属性 | `long ArrivalOrder { get; init; }` | 同帧内单调递增到达序（同优先级时保持先到先播）。 |
| 属性 | `Vector2 ListenerPosition { get; init; }` | 听者世界坐标。 |
| 属性 | `Vector2 WorldPosition { get; init; }` | 声源世界坐标。 |

### `AudioCuePlayRequest` {#type-gframework-godot-audio-audiocueplayrequest}

`public readonly struct AudioCuePlayRequest`

描述一次音效播放请求及其声道组归属、优先级、限流间隔、增益偏移与音高抖动参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioCuePlayRequest(string CueId, string VoiceGroup, int Priority, ulong MinIntervalMsec, float GainDb, float PitchJitter, string? BusOverride)` | 描述一次音效播放请求及其声道组归属、优先级、限流间隔、增益偏移与音高抖动参数。 |
| 属性 | `float GainDb { get; init; }` | 附加分贝增益偏移（dB）。 |
| 属性 | `float Pan { get; init; }` | 可选的归一化立体声声像偏移（`-1` 最左，`0` 居中，`+1` 最右）；默认 `0f`。 |
| 属性 | `float PitchJitter { get; init; }` | 音高对称抖动幅度（例如 `0.07f` 表示 `[0.93, 1.07]`）。 |
| 属性 | `float PitchScaleBias { get; init; }` | 可选的加性音高倍率偏移（默认 `0f` 表示基准音高 `1.0f`；例如 `+0.15f` 表示中心音高 `1.15f`， 在叠加 `AudioCuePlayRequest.PitchJitter` 后钳制不低于 `0.05f`）。 |
| 属性 | `float VolumeJitterDb { get; init; }` | 可选的分贝增益对称随机抖动幅度（例如 `1.2f` 表示 `[-1.2, +1.2]` dB）；默认 `0f` 不抖动。 |
| 属性 | `int MaxConcurrentSameCue { get; init; }` | 可选的同声道组内相同 `AudioCuePlayRequest.CueId` 并发播放上限；小于等于 `0` 表示不限制。 |
| 属性 | `int Priority { get; init; }` | 同组全忙时的抢占优先级；值越大越不易被抢占。 |
| 属性 | `string CueId { get; init; }` | 音效资源标识键。 |
| 属性 | `string VoiceGroup { get; init; }` | 目标声道组名称，默认 `AudioVoiceGroups.Interface`。 |
| 属性 | `string? BusOverride { get; init; }` | 可选的单次播放音频总线覆写；为空时使用声道组默认总线。 |
| 属性 | `string? Tag { get; init; }` | 可选的调用方诊断或分类标签（例如 `"preview"`），将随请求保留至帧批派发并写入播放历史记录。 |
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
| 方法 | `float ComputeMidpointSeekSeconds(float targetLengthSeconds)` | 计算目标音轨的中点切入定位秒数（`targetLengthSeconds * 0.5`；时长未知或非正数时返回 `0f`）。 返回：目标音轨中点秒数。 |
| 方法 | `float ComputePhaseAlignedSeekSeconds(float sourcePositionSeconds, float targetLengthSeconds, float crossfadeDurationSeconds, bool offsetByHalfCrossfade)` | 根据当前活跃源音轨播放进度计算相位对齐的目标起始秒数（可选加上半段交叉淡入淡出偏移以对齐交叉中点节拍）。 返回：归一化后的非负起始秒数。 |
| 方法 | `float NormalizeSeekSeconds(float seekSeconds, float targetLengthSeconds)` | 将起始定位秒数归一化至目标音轨有效时长范围内（纯托管静态辅助，便于单元测试）。 返回：归一化后的非负起始秒数。 |
| 方法 | `void RequestTrack(string? trackId, BgmSeekMode seekMode, float targetGainDb, float? fadeSeconds, float? seekSeconds)` | 使用指定定位模式（如相位对齐或中点切入）请求交叉淡入淡出切换到目标音轨。 |
| 方法 | `void RequestTrack(string? trackId, float targetGainDb, float? fadeSeconds)` | 请求切换到目标音轨或淡出至静音（`trackId` 为 `null` 或空白）。 |
| 方法 | `void RequestTrack(string? trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | 按指定过渡模式请求切换音轨；选择 `BgmTransitionMode.FadeOutGapFadeIn` 时将先淡出旧曲并留出静默间隙，再平滑淡入目标曲目。 |
| 方法 | `void RequestTrack(string? trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds, float? seekSeconds, BgmSeekMode seekMode)` | 按指定过渡模式与起始定位策略请求切换音轨。 |
| 方法 | `void Reset()` | 立即停止全部背景音乐声道并清空过渡状态。 |
| 方法 | `void Update(float deltaSeconds)` | 推进交叉淡入淡出与静默留白进度并向接收端输出等功率分贝音量，必要时停止淡出完成的声道并续切挂起目标。 |

### `AudioManifestMergeResult` {#type-gframework-godot-audio-audiomanifestmergeresult}

`public sealed class AudioManifestMergeResult`

表示一次 `AudioCueCatalog.MergeManifestJson(string)` 调用增量解析并合并的音效（`cues`）、 背景音乐（`bgm`）与环境音（`ambient`）条目集合。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioManifestMergeResult(IReadOnlyList<AudioCueDefinition> Cues, IReadOnlyList<AudioTrackDefinition> BgmTracks, IReadOnlyList<AudioTrackDefinition> AmbientTracks)` | 表示一次 `AudioCueCatalog.MergeManifestJson(string)` 调用增量解析并合并的音效（`cues`）、 背景音乐（`bgm`）与环境音（`ambient`）条目集合。 |
| 属性 | `IReadOnlyList<AudioCueDefinition> Cues { get; init; }` | 本次清单中解析的音效条目列表。 |
| 属性 | `IReadOnlyList<AudioTrackDefinition> AmbientTracks { get; init; }` | 本次清单中解析的环境音轨列表。 |
| 属性 | `IReadOnlyList<AudioTrackDefinition> BgmTracks { get; init; }` | 本次清单中解析的背景音乐音轨列表。 |

### `AudioMuteChangedEventArgs` {#type-gframework-godot-audio-audiomutechangedeventargs}

`public sealed class AudioMuteChangedEventArgs`

包含全局静音状态变更通知的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioMuteChangedEventArgs(bool isMuted)` | 包含全局静音状态变更通知的事件参数。 |
| 属性 | `bool IsMuted { get; }` | 获取当前是否处于全局静音状态。 |

### `AudioPlaybackHistoryBuffer` {#type-gframework-godot-audio-audioplaybackhistorybuffer}

`public sealed class AudioPlaybackHistoryBuffer`

线程安全的有界音频播放历史环形缓冲区：记录准入与拒绝的音效调度历史， 当 `AudioPlaybackHistoryBuffer.Capacity` 为 `0` 时作为零分配空操作禁用历史留痕。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioPlaybackHistoryBuffer(int capacity)` | 使用指定容量初始化音频播放历史环形缓冲区。 |
| 属性 | `bool IsEnabled { get; }` | 获取缓冲区当前是否启用了记录采集。 |
| 属性 | `int Capacity { get; }` | 获取缓冲区容量（`0` 表示已禁用）。 |
| 属性 | `int Count { get; }` | 获取当前缓冲区中保留的记录条数。 |
| 属性 | `long LatestSequence { get; }` | 获取最近一次写入记录的单调递增序列号；尚未记录时为 `0`。 |
| 方法 | `AudioPlaybackRecord[] GetSince(long sinceSequence)` | 按时间从旧到新返回序列号严格大于 `sinceSequence` 的增量记录副本。 返回：新增记录数组。 |
| 方法 | `AudioPlaybackRecord[] Snapshot()` | 按时间从旧到新返回缓冲区内保留的全部播放记录副本。 返回：按序列号升序排列的记录数组。 |
| 方法 | `long Record(ulong timestampMsec, string cueId, string voiceGroup, int channelIndex, float effectiveGainDb, float pitchScale, float pan, bool isSpatial2D, bool playbackSuppressed, bool admitted, string? outcomeReason)` | 写入一条音效播放历史记录（当缓冲区禁用时直接返回 `0` 且不分配内存）。 返回：分配的单调递增序列号；禁用时返回 `0`。 |
| 方法 | `long Record(ulong timestampMsec, string cueId, string voiceGroup, int channelIndex, float effectiveGainDb, float pitchScale, float pan, bool isSpatial2D, bool playbackSuppressed, bool admitted, string? outcomeReason, string? bus, int priority, string? tag)` | 写入一条附带可选音频总线、优先级与分类标签的音效播放历史记录（当缓冲区禁用时直接返回 `0` 且不分配内存）。 返回：分配的单调递增序列号；禁用时返回 `0`。 |
| 方法 | `void Clear(bool resetSequence)` | 清空当前保留的播放历史记录。 |
| 方法 | `void Resize(int capacity)` | 调整历史缓冲区容量并清空既有缓冲内容。 |

### `AudioPlaybackRecord` {#type-gframework-godot-audio-audioplaybackrecord}

`public readonly struct AudioPlaybackRecord`

单条有界音频播放历史记录，用于回放诊断、限流审计与自动化集成测试断言。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioPlaybackRecord(long Sequence, ulong TimestampMsec, string CueId, string VoiceGroup, int ChannelIndex, float EffectiveGainDb, float PitchScale, float Pan, bool IsSpatial2D, bool PlaybackSuppressed, bool Admitted, string? OutcomeReason)` | 单条有界音频播放历史记录，用于回放诊断、限流审计与自动化集成测试断言。 |
| 属性 | `bool Admitted { get; init; }` | 是否通过限流与声道准入。 |
| 属性 | `bool IsSpatial2D { get; init; }` | 是否使用 2D 空间声道派发。 |
| 属性 | `bool PlaybackSuppressed { get; init; }` | 是否因无头/静音抑制了硬件输出。 |
| 属性 | `float EffectiveGainDb { get; init; }` | 实际生效分贝增益（dB）。 |
| 属性 | `float Pan { get; init; }` | 归一化立体声声像偏移（`-1..+1`）。 |
| 属性 | `float PitchScale { get; init; }` | 实际生效音高倍率。 |
| 属性 | `int ChannelIndex { get; init; }` | 分配到的声道槽索引；未准入时为 `-1`。 |
| 属性 | `int Priority { get; init; }` | 获取可选请求优先级（数值越高抢占优先级越高）。 |
| 属性 | `long Sequence { get; init; }` | 单调递增记录序列号（从 1 开始）。 |
| 属性 | `string CueId { get; init; }` | 音效标识键。 |
| 属性 | `string VoiceGroup { get; init; }` | 命中的声道组名称。 |
| 属性 | `string? Bus { get; init; }` | 获取可选目标音频总线名称（如 `"SFX"`、`"UI"`）。 |
| 属性 | `string? OutcomeReason { get; init; }` | 可选结果说明标签（如 `"admitted"`、`"rejected"`、`"spatial_culled"`、`"frame_deduplicated"`）。 |
| 属性 | `string? Tag { get; init; }` | 获取可选调用方诊断或分类标签（如 `"preview"`、`"spatial2d"`）。 |
| 属性 | `ulong TimestampMsec { get; init; }` | 记录时刻的单调毫秒时间戳。 |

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
| 方法 | `AudioSpatialResult Compute(float sourceX, float sourceY, float listenerX, float listenerY, AudioSpatialOptions? options)` | 根据声源坐标与听者坐标计算 2D 距离衰减与水平立体声声像（稳态零托管堆分配）。 返回：包含增益偏移、声像与剔除标记的计算结果。 |
| 方法 | `AudioSpatialResult Compute(float sourceX, float sourceY, float listenerX, float listenerY, float cameraZoom, AudioSpatialOptions? options)` | 结合当前 2D 相机缩放倍率计算缩放感知的 2D 距离衰减与水平立体声声像（稳态零托管堆分配）： 相机拉远（`cameraZoom` 小于 `1`）时按 `1 / cameraZoom` 扩展有效听距与声像半宽， 避免视野变宽后屏幕内单位被过早剔除或硬拉至极左/极右声道；相机拉近时按比例收紧空间衰减与声像跨度。 返回：包含增益偏移、声像与剔除标记的计算结果。 |
| 方法 | `float SanitizeCameraZoom(float cameraZoom)` | 规范化相机缩放倍率至安全正有限区间（无效或非正值回退至 `1f`）。 返回：夹取至 `[MinCameraZoom, MaxCameraZoom]` 的缩放倍率。 |
| 字段 | `const float MaxCameraZoom` | 缩放感知空间衰减允许的最大相机缩放倍率夹取上限。 |
| 字段 | `const float MinCameraZoom` | 缩放感知空间衰减允许的最小相机缩放倍率夹取下限。 |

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

### `AudioTrackDefinition` {#type-gframework-godot-audio-audiotrackdefinition}

`public sealed class AudioTrackDefinition`

描述清单中 `bgm` 或 `ambient` 分区的单条背景音轨定义（候选资源路径、循环策略、默认增益与总线覆写）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioTrackDefinition()` | — |
| 属性 | `bool Loop { get; init; }` | 获取或设置是否启用循环播放（BGM 与环境音默认 `true`）。 |
| 属性 | `float GainDb { get; init; }` | 获取或设置默认稳态分贝增益偏移（dB）。 |
| 属性 | `IReadOnlyList<string> Paths { get; init; }` | 获取或设置按优先级排列的候选资源路径列表（如 `res://...`）。 |
| 属性 | `string TrackId { get; init; }` | 获取或设置音轨唯一标识键。 |
| 属性 | `string? BusOverride { get; init; }` | 获取或设置可选默认音频总线覆写。 |

### `AudioTrackGainMode` {#type-gframework-godot-audio-audiotrackgainmode}

`public enum AudioTrackGainMode`

控制 `GodotAudioService` 播放 BGM 或环境音轨时，调用方分贝增益参数与清单定义基准增益的合成方式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AbsoluteOverride` | 绝对覆盖：直接使用调用方传入的目标分贝增益，忽略清单 `AudioTrackDefinition.GainDb`。 |
| 字段 | `RelativeToDefinition` | 相对清单定义叠加（默认）：将调用方增益偏移叠加到清单 `AudioTrackDefinition.GainDb` 之上 （`effectiveGainDb = callerGainDb + definition.GainDb`）。 |

### `AudioVoiceDispatchedEventArgs` {#type-gframework-godot-audio-audiovoicedispatchedeventargs}

`public sealed class AudioVoiceDispatchedEventArgs`

表示一条音效在底层播放器（标准 `AudioStreamPlayer` 或 2D 空间 `AudioStreamPlayer2D`） 上完成调度并开始播放时的统一事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioVoiceDispatchedEventArgs(AudioCuePlayRequest request, int channelIndex, AudioStreamPlayer standardPlayer, string resolvedBusName, float effectiveGainDb, float pitchScale)` | 使用标准非空间播放器初始化统一声道派发事件参数。 |
| 构造函数 | `AudioVoiceDispatchedEventArgs(AudioCuePlayRequest request, int channelIndex, AudioStreamPlayer2D spatialPlayer, string resolvedBusName, float effectiveGainDb, float pitchScale, Vector2 worldPosition)` | 使用 2D 空间播放器初始化统一声道派发事件参数。 |
| 属性 | `AudioCuePlayRequest Request { get; }` | 获取本次派发的音效播放请求（声像已夹取至 `[-1, +1]`）。 |
| 属性 | `AudioStreamPlayer2D? SpatialPlayer { get; }` | 当 `AudioVoiceDispatchedEventArgs.IsSpatial2D` 为 `true` 时返回对应的 2D 空间播放器节点。 |
| 属性 | `AudioStreamPlayer? StandardPlayer { get; }` | 当 `AudioVoiceDispatchedEventArgs.IsSpatial2D` 为 `false` 时返回对应的标准播放器节点。 |
| 属性 | `bool IsSpatial2D { get; }` | 获取本次播放是否通过 2D 空间播放器（`AudioStreamPlayer2D`）派发。 |
| 属性 | `float EffectiveGainDb { get; }` | 获取实际应用到播放器的分贝增益（dB）。 |
| 属性 | `float PitchScale { get; }` | 获取实际应用到播放器的音高倍率。 |
| 属性 | `int ChannelIndex { get; }` | 获取分配到的统一声道槽索引。 |
| 属性 | `Node? PlayerNode { get; }` | 获取实际承载播放的统一 `Node` 引用（纯托管测试场景下可能为 `null`）。 |
| 属性 | `string ResolvedBusName { get; }` | 获取最终解析生效的音频总线名称。 |
| 属性 | `Vector2? WorldPosition { get; }` | 当 `AudioVoiceDispatchedEventArgs.IsSpatial2D` 为 `true` 时返回 2D 空间坐标；标准声道为 `null`。 |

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

### `BgmSeekMode` {#type-gframework-godot-audio-bgmseekmode}

`public enum BgmSeekMode`

指定切换背景音乐（BGM）时新音轨的起始定位（Seek）策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `FromStart` | 从音轨开头（`0` 秒）启动播放（默认行为）。 |
| 字段 | `MatchActivePhase` | 对齐当前活跃旧音轨的实时播放进度（按目标音轨时长取模），适用于同拍速无缝变奏交叉淡入淡出。 |
| 字段 | `TrackMidpoint` | 从目标音轨中点（`length * 0.5` 秒）切入，避免循环曲目或场景切换反复重听前奏。 |

### `BgmTransitionMode` {#type-gframework-godot-audio-bgmtransitionmode}

`public enum BgmTransitionMode`

背景音乐音轨切换过渡模式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Crossfade` | 双声道等功率交叉淡入淡出（旧曲淡出的同时新曲淡入）。 |
| 字段 | `FadeOutGapFadeIn` | 三拍式过渡：先将旧曲淡出至静音，静默留白指定间隙后再淡入目标新曲。 |

### `GodotAudioBusEffectsController` {#type-gframework-godot-audio-godotaudiobuseffectscontroller}

`public sealed class GodotAudioBusEffectsController`

Godot 音频总线动态效果控制器：统一驱动指定总线上的低通滤波（`AudioEffectLowPassFilter`）、 多来源增益闪避（`AudioEffectAmplify`）与 6 段均衡器（`AudioEffectEQ6`）平滑过渡， 通过按实例/名称/类型安全解析总线效果索引（避免效果链重排引发的硬编码索引漂移），并在回归常规态或释放时自动旁路与清理。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAudioBusEffectsController(string busName, float openCutoffHz, float muffledCutoffHz, float smoothingRate)` | 初始化指定音频总线的效果控制器。 |
| 属性 | `AudioBusDuckingState DuckingState { get; }` | 获取底层纯托管增益闪避插值状态机。 |
| 属性 | `AudioBusEffectState State { get; }` | 获取底层纯托管低通滤波插值状态机。 |
| 属性 | `AudioBusEq6State Eq6State { get; }` | 获取底层纯托管 6 段均衡器插值状态机。 |
| 属性 | `bool IsDisposed { get; }` | 获取控制器是否已释放。 |
| 属性 | `string BusName { get; }` | 获取控制器绑定的目标音频总线名称。 |
| 方法 | `bool ClearDuckSource(string key, bool immediate)` | 移除指定命名闪避源并平滑恢复至剩余最深闪避源或常规态。 返回：成功移除已存在键时返回 `true`。 |
| 方法 | `bool TryRemoveDuckSource(string key, bool immediate)` | 尝试移除指定命名闪避源（`GodotAudioBusEffectsController.ClearDuckSource(string, bool)` 的语义别名）。 返回：成功移除已存在键时返回 `true`。 |
| 方法 | `int FindEffectIndex<TEffect>(string? effectName)` | 在当前目标总线上按类型与可选资源名安全查找效果器索引；找不到时返回 `-1`。 返回：匹配到的效果器零基索引；不存在时返回 `-1`。 |
| 方法 | `void ClearAllDuckSources(bool immediate)` | 清除全部命名闪避源。 |
| 方法 | `void Dispose()` | 重置所有受控纯托管状态机，将已绑定的 Godot 总线效果恢复中性值并旁路，随后释放对原生效果器的引用。 |
| 方法 | `void ResetEq6(bool immediate)` | 将 6 段均衡器全部频段恢复为平直（`0 dB`）。 |
| 方法 | `void SetDucked(bool ducked, float duckGainDb, bool immediate)` | 切换总线闪避开关状态。 |
| 方法 | `void SetDucking(float targetGainDb, bool immediate)` | 设置总线基准目标增益闪避分贝值（通过 `AudioEffectAmplify` 驱动）。 |
| 方法 | `void SetDuckSource(string key, float duckDb, bool immediate)` | 注册或更新一个命名闪避源（与其它活跃来源按“最深衰减优先”合并）。 |
| 方法 | `void SetEq6GainsDb(ReadOnlySpan<float> gainsDb, bool immediate)` | 一次性设置 6 段均衡器全部频段的目标增益（dB）。 |
| 方法 | `void SetEqBandGainDb(int bandIndex, float gainDb, bool immediate)` | 设置 6 段均衡器指定频段的目标增益（通过 `AudioEffectEQ6` 驱动）。 |
| 方法 | `void SetMuffled(bool muffled, bool immediate)` | 切换总线闷音目标状态。 |
| 方法 | `void TriggerTimedDuck(string key, float duckDb, float holdSeconds, bool immediate)` | 触发或续期一个定时命名闪避源，保持 `holdSeconds` 秒后自动移除并平滑回弹。 |
| 方法 | `void Update(float deltaSeconds)` | 每帧推进低通滤波、增益闪避与 6 段均衡器平滑过渡并按需同步到 `AudioServer`。 |

### `GodotAudioService` {#type-gframework-godot-audio-godotaudioservice}

`public class GodotAudioService`

承载 `GodotAudioService` 的背景音乐起始定位（Seek / 相位对齐 / 中点切入）切换重载与声道定位探针实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAudioService()` | 使用默认配置初始化 Godot 运行期音频服务节点。 |
| 构造函数 | `GodotAudioService(GodotAudioServiceOptions options)` | Godot 运行期全局音频服务节点：提供按组隔离的 SFX 声道池（含限流、优先级抢占、统一立体声声像与确定性音高抖动/偏移）、 清单驱动的多变体音效与 BGM/环境音库、双声道等功率 BGM 交叉淡入淡出、可选环境音铺底、全局主总线静音与无头/冒烟抑制模式。 |
| 属性 | `AudioCueCatalog Catalog { get; }` | 获取当前音频服务关联的音效清单目录（用于查询定义或注册多变体策略）。 |
| 属性 | `AudioCueFrameDeduplicator FrameDeduplicator { get; }` | 获取单帧最大优先级音效去重器。 |
| 属性 | `AudioPlaybackHistoryBuffer PlaybackHistory { get; }` | 获取可选有界音频播放历史环形缓冲区（仅在 `GodotAudioServiceOptions.PlaybackHistoryCapacity` 大于 0 时记录条目）。 |
| 属性 | `AudioPlaybackTelemetry Telemetry { get; }` | 获取音效播放遥测计数器（准入/拒绝次数、按组统计与峰值并发声道数）。 |
| 属性 | `AudioStreamPlayer? AmbientPlayer { get; }` | 获取底层环境音铺底播放器实例（供派生子类进行频谱探测、自定义总线或混音钩子扩展）。 |
| 属性 | `bool IsDummyAudioDriver { get; }` | 获取一个值，指示当前 Godot `AudioServer` 是否运行在无头虚拟音频驱动（`--audio-driver Dummy`）上。 |
| 属性 | `bool IsMuted { get; }` | 获取当前主总线是否处于静音状态；节点初始化完成后实时对齐 `AudioServer.IsBusMute(int)`， 避免外部设置应用器直接修改主总线静音状态后读取到过期缓存。 |
| 属性 | `bool IsPlaybackSuppressed { get; set; }` | 获取或设置是否抑制硬件播放输出（无头/冒烟模式下仍运行限流、准入事件与混音状态机）。 |
| 属性 | `bool IsPlaybackSuspended { get; }` | 获取当前是否处于窗口失焦/挂起暂停状态（通过 `GodotAudioService.SetPlaybackSuspended(bool)` 切换全部活跃播放器的 `StreamPaused`）。 |
| 属性 | `int AdmittedCueCount { get; }` | 获取累计通过限流与声道分配的音效播放次数。 |
| 属性 | `IReadOnlyList<AudioStreamPlayer> BgmPlayers { get; }` | 获取底层双声道背景音乐播放器只读列表（供派生子类同步播放进度、状态或自定义混音）。 |
| 属性 | `IReadOnlyList<string> NamedAmbientChannels { get; }` | 获取当前已创建的命名环境音通道名称只读列表。 |
| 属性 | `string? RequestedAmbient { get; }` | 获取最新请求的环境音轨键。 |
| 属性 | `string? RequestedBgm { get; }` | 获取最新请求的背景音乐音轨键。 |
| 方法 | `AudioPlaybackRecord[] GetRecentPlaybackRecords()` | 获取最近保留的有界音频播放历史记录副本；未启用历史缓冲时返回空数组。 返回：按时间升序排列的播放记录数组。 |
| 方法 | `bool HasAmbient(string trackId)` | 检查环境音库是否已注册指定音轨键。 返回：已注册时返回 `true`。 |
| 方法 | `bool HasBgm(string trackId)` | 检查背景音乐库是否已注册指定音轨键。 返回：已注册时返回 `true`。 |
| 方法 | `bool HasSfx(string cueId)` | 检查音效库是否已注册指定音效键。 返回：已注册时返回 `true`。 |
| 方法 | `bool IsDummyDriverName(string? driverName)` | 判定给定音频驱动名称是否为 Godot 虚拟无声驱动（纯托管静态辅助，便于单元测试）。 返回：去空白后不区分大小写等于 `"Dummy"` 时返回 `true`。 |
| 方法 | `bool PlayCue(string cueId, AudioCueOptions? options)` | 按音效清单目录中的默认策略播放音效，并合并可选单次覆写参数（不与旧版 `GodotAudioService.PlaySfx(string, string, ulong, float, float, int, string)` 产生单参重载冲突）。 返回：成功准入时返回 `true`。 |
| 方法 | `bool PlayCue(string cueId, AudioCueOptions? options, float pitchScaleBias)` | 按音效清单目录中的默认策略播放音效，合并可选单次覆写参数并附加加性音高倍率偏移。 返回：成功准入时返回 `true`。 |
| 方法 | `bool PlayCue(string cueId, float gainDbOffset, ulong? minIntervalOverride, string? busOverride)` | 使用清单默认策略播放指定标识音效，并显式传入附加增益偏移与可选限流/总线覆写。 返回：成功准入时返回 `true`。 |
| 方法 | `bool PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialOptions? spatialOptions, AudioCueOptions? cueOptions)` | 基于 2D 声源与听者坐标计算距离衰减与声像，并合并可选 `AudioCueOptions` 后播放音效。 返回：未被空间剔除且成功准入时返回 `true`。 |
| 方法 | `bool PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialOptions? spatialOptions, float gainDbOffset)` | 基于 2D 声源与听者坐标计算距离衰减与声像后，按清单策略播放音效。 启用 2D 空间池时在对应逻辑 `GodotAudioServiceOptions.VoiceGroups` 预算内渲染左右声像； 否则通过标准池应用距离分贝衰减，并把夹取后的声像透传给 `GodotAudioService.CueAdmitted` 与 `GodotAudioService.OnVoiceDispatched(AudioStreamPlayer, AudioCuePlayRequest)`。 返回：未被空间剔除且成功准入时返回 `true`。 |
| 方法 | `bool PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, float cameraZoom, AudioSpatialOptions? spatialOptions, AudioCueOptions? cueOptions)` | 结合当前 2D 相机缩放倍率计算缩放感知的距离衰减与声像，并合并可选 `AudioCueOptions` 后播放音效。 返回：未被空间剔除且成功准入时返回 `true`。 |
| 方法 | `bool PlaySfx(AudioCuePlayRequest request)` | 通过完整请求对象在对应声道组中播放一条已注册音效（多变体音效自动无连续重复轮选， 并在启用 2D 空间声像池且 `AudioCuePlayRequest.Pan` 非零时在同声道组预算内渲染立体声声像）。 返回：通过限流与声道分配时返回 `true`；未注册、被限流或被高优先级占满时返回 `false`。 |
| 方法 | `bool PlaySfx(string cueId, string voiceGroup, ulong minIntervalMsec, float gainDb, float pitchJitter, int priority, string? busOverride)` | 使用便捷参数在指定声道组中播放一条已注册音效。 返回：成功准入时返回 `true`。 |
| 方法 | `bool RegisterAmbientDefinition(AudioTrackDefinition definition, Func<string, AudioStream?>? streamLoader)` | 注册单条清单环境音轨定义并尝试按候选路径加载第一条可用音频流（按需自动开启 OGG/MP3/WAV 循环）。 返回：成功加载并注册音频流时返回 `true`。 |
| 方法 | `bool RegisterBgmDefinition(AudioTrackDefinition definition, Func<string, AudioStream?>? streamLoader)` | 注册单条清单背景音乐音轨定义并尝试按候选路径加载第一条可用音频流（按需自动开启 OGG/MP3/WAV 循环）。 返回：成功加载并注册音频流时返回 `true`。 |
| 方法 | `bool RegisterCueDefinition(AudioCueDefinition definition, Func<string, AudioStream?>? streamLoader, int fallbackSampleRate)` | 注册单条清单音效定义并尝试加载其变体资源；全部资源缺失时按需使用 `AudioCueDefinition.FallbackRecipe` 合成回退流。 返回：成功注册至少一条可用音频流时返回 `true`。 |
| 方法 | `bool RegisterSfxWithFallback(string cueId, string? path, Func<AudioStream> fallback)` | 优先注册可选外部音效，缺失时才创建回退流。 返回：是否成功使用外部资源。 |
| 方法 | `bool RegisterSfxWithFallback(string cueId, string? path, Func<AudioStream> fallback, out AudioStream selected)` | 返回实际登记的音频流；返回值指示是否使用外部资源。 返回：是否成功使用外部资源。 |
| 方法 | `bool TryLoadAmbient(string trackId, bool enableLoop, params string[] candidatePaths)` | 按顺序尝试从候选资源路径加载一条环境底噪音轨并注册到环境音库（可选自动开启 OGG/MP3/WAV 循环）。 返回：成功加载并注册时返回 `true`。 |
| 方法 | `bool TryLoadBgm(string trackId, bool enableLoop, params string[] candidatePaths)` | 按顺序尝试从候选资源路径加载一条背景音乐流并注册到音轨库（可选自动开启 OGG/MP3/WAV 循环）。 返回：成功加载并注册时返回 `true`。 |
| 方法 | `bool TryPlayPreview(string cueId, string? busOverride, float gainDb, ulong minIntervalMsec, string? voiceGroup, bool allowWhenDummyDriver)` | 以安全限流方式试听指定音效（适用于设置页滑块拖动、音频测试按钮与编辑器预览）： 未初始化、未注册、处于最小间隔冷却内或在默认虚拟音频驱动下自动静默降级返回 `false`，不抛异常。 返回：试听请求成功准入时返回 `true`；被降级或限流时返回 `false`。 |
| 方法 | `bool UnregisterBusEffectsController(GodotAudioBusEffectsController? controller)` | 从当前音频服务的自动清理列表中注销指定总线效果控制器（不立即释放该控制器）。 返回：成功注销返回 `true`。 |
| 方法 | `int EndFrame()` | 结束当前去重批处理作用域并在最外层关闭时按优先级降序冲刷派发所有去重后的胜出音效。 返回：本次冲刷提交调度的去重胜出条目数量。 |
| 方法 | `int FadeOutVoiceGroup(string voiceGroup, float fadeSeconds)` | 平滑淡出并停止指定声道组中所有正在播放的音效通道（含伴随 2D 空间音效声道，适用于切场或跳过过场时消除突兀截断）。 返回：受到淡出或停止影响的活跃通道数量。 |
| 方法 | `int LoadAudioManifest(string json, Func<string, AudioStream?>? streamLoader)` | 从 `audio_manifest.json` 文本批量注册本次清单中的多变体音效（`cues`）、背景音乐（`bgm`）与环境音（`ambient`）。 返回：本次清单中成功注册至少一条音频流的条目总数。 |
| 方法 | `int LoadAudioManifestFromPath(string manifestPath, Func<string, AudioStream?>? streamLoader)` | 从指定 Godot 资源路径（如 `res://audio/audio_manifest.json`）读取清单文本并批量注册音效、BGM 与环境音定义。 返回：成功注册的音频条目总数；文件缺失或读取失败返回 `0`。 |
| 方法 | `string ResolveBus(string preferredBus)` | 将首选总线名称解析为当前 Godot 音频布局中存在的总线，不存在时回退至主总线。 返回：解析后的可用总线名称。 |
| 方法 | `string? GetRequestedAmbient(string channel)` | 获取指定命名环境音通道最新请求的环境音轨键。 返回：请求中的音轨键；通道未创建或已停播时返回 `null`。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void BeginFrame()` | 开启单帧最大优先级音效去重批处理作用域；在对应的 `GodotAudioService.EndFrame()` 调用前， 同标识音效请求将按最高优先级（其次更高分贝增益）折叠为一条胜出请求。 |
| 方法 | `void ConfigureOptions(GodotAudioServiceOptions options)` | 在节点进入场景树前替换音频服务配置。 |
| 方法 | `void EnsureActiveStreamsAlive()` | 检查当前期望处于播放状态的背景音乐与环境音播放器；若因音频设备切换或驱动中断意外停止， 则在非抑制、非挂起且音轨配置为循环播放时自动拉起对应音频流。 |
| 方法 | `void OnAudioProcess(double delta)` | 子类可扩展钩子：在基础 BGM 与环境音混音更新后执行自定义动态混音逻辑（例如战斗紧张度 EQ）。 |
| 方法 | `void OnAudioReady()` | 子类可扩展钩子：在基础声道池创建完成后注册游戏专属音效库或配置总线效果。 |
| 方法 | `void OnSpatial2DVoiceDispatched(AudioStreamPlayer2D player, AudioCuePlayRequest request, Vector2 worldPosition)` | 子类可扩展钩子：在单条音效开始于 2D 空间播放器上播放后触发。 |
| 方法 | `void OnVoiceDispatched(AudioStreamPlayer player, AudioCuePlayRequest request)` | 子类可扩展钩子：在单条音效开始于标准池化播放器上播放后触发，可用于应用自定义立体声声像或空间总线路由。 |
| 方法 | `void OnVoiceDispatched(AudioVoiceDispatchedEventArgs args)` | 子类可扩展统一钩子：在标准声道或 2D 空间声道派发播放时均触发。 |
| 方法 | `void RegisterAmbient(string trackId, AudioStream stream)` | 向环境音库注册一条音频流。 |
| 方法 | `void RegisterBgm(string trackId, AudioStream stream)` | 向背景音乐库注册一条音频流。 |
| 方法 | `void RegisterBusEffectsController(GodotAudioBusEffectsController controller)` | 注册一个由当前音频服务托管生命周期的总线效果控制器；在 `GodotAudioService.Shutdown()` 或 `GodotAudioService._ExitTree()` 时将自动安全释放。 |
| 方法 | `void RegisterSfx(string cueId, AudioStream stream)` | 向音效库注册一条已加载或程序化生成的音效流。 |
| 方法 | `void RegisterSfxVariants(string cueId, IReadOnlyList<AudioStream> streams)` | 向音效库注册同一标识的多个音频变体，播放时自动按确定性无连续重复策略轮选。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SetAmbient(string channel, string? trackId, float targetGainDb, AudioTrackGainMode gainMode)` | 在指定命名环境音通道上平滑切换环境音轨（支持多层并行环境音，例如天气、场景氛围与背景人声）； 传入 `null` 或未注册音轨将平滑淡出该通道。 |
| 方法 | `void SetAmbient(string? trackId, float targetGainDb)` | 平滑切换背景环境音铺底；传入 `null` 或未注册音轨将淡出至静音。 |
| 方法 | `void SetAmbient(string? trackId, float targetGainDb, AudioTrackGainMode gainMode)` | 按指定增益合成模式平滑切换主环境音铺底；传入 `null` 或未注册音轨将淡出至静音。 |
| 方法 | `void SetBgm(string? trackId, BgmSeekMode seekMode, float targetGainDb, float? fadeSeconds, float? seekSeconds, AudioTrackGainMode gainMode)` | 使用指定定位模式（如相位对齐或音轨中点切入）交叉淡入淡出切换背景音乐。 |
| 方法 | `void SetBgm(string? trackId, float targetGainDb, AudioTrackGainMode gainMode, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | 按指定增益合成模式与过渡模式切换背景音乐。 |
| 方法 | `void SetBgm(string? trackId, float targetGainDb, AudioTrackGainMode gainMode, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds, float? seekSeconds, BgmSeekMode seekMode)` | 按指定增益合成模式、过渡模式与起始定位策略切换背景音乐。 |
| 方法 | `void SetBgm(string? trackId, float targetGainDb, float? fadeSeconds)` | 平滑交叉淡入淡出切换到目标背景音乐；传入 `null` 或未注册音轨将淡出至静音。 |
| 方法 | `void SetBgm(string? trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | 按指定过渡模式切换背景音乐（支持等功率交叉淡入或淡出-静默留白-淡入三拍式过渡）。 |
| 方法 | `void SetMuted(bool muted)` | 设置全局主总线静音状态并在变化时触发 `GodotAudioService.MuteChanged`； 写入前先核对 `AudioServer.IsBusMute(int)` 实时状态，确保外部修改主总线静音后仍可准确覆盖。 |
| 方法 | `void SetPlaybackSuspended(bool suspended)` | 切换全部池化音频播放器的 `AudioStreamPlayer.StreamPaused` 挂起状态（适用于应用失焦/后台挂起与恢复）， 保留音轨播放位置与淡入淡出状态机而不强制停止音频流。 |
| 方法 | `void Shutdown()` | 停止全部播放器并释放音频流引用，供宿主在优雅关闭前调用。 |
| 方法 | `void StopAllAmbientChannels(bool immediate)` | 停止主环境音通道以及全部命名环境音通道。 |
| 方法 | `void StopAmbient(bool immediate)` | 停止当前环境音铺底播放；支持平滑淡出或立即停止并彻底清理流引用与挂起追踪状态。 |
| 方法 | `void StopAmbient(string channel, bool immediate)` | 停止指定命名环境音通道（支持平滑淡出或立即停止）。 |
| 方法 | `void ToggleMute()` | 切换全局主总线静音状态。 |
| 事件 | `event EventHandler<AudioCueAdmittedEventArgs>? CueAdmitted` | 当某条音效请求通过限流与声道分配时触发（包括抑制播放模式）。 |
| 事件 | `event EventHandler<AudioMuteChangedEventArgs>? MuteChanged` | 当全局静音状态变化时触发。 |
| 事件 | `event EventHandler<AudioVoiceDispatchedEventArgs>? VoiceDispatched` | 当标准声道或 2D 空间声道完成底层播放器派发并开始播放时统一触发。 |
| 字段 | `const string DummyDriverName` | Godot 无头虚拟音频驱动的标准名称（`"Dummy"`）。 |
| 字段 | `const ulong DefaultPreviewMinIntervalMsec` | 默认试听限流最小间隔（毫秒），防止拖动音量滑块时高频叠音。 |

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
| 字段 | `static readonly StringName ApplyFadeChannelVolume` | — |
| 字段 | `static readonly StringName ApplyInitialSuspensionState` | — |
| 字段 | `static readonly StringName BeginFrame` | — |
| 字段 | `static readonly StringName BuildPreviewThrottleKey` | — |
| 字段 | `static readonly StringName CancelVoiceFadeForChannel` | — |
| 字段 | `static readonly StringName ComputePanOffsetX` | — |
| 字段 | `static readonly StringName ComputeUnscaledDeltaSeconds` | — |
| 字段 | `static readonly StringName CountActiveSfxVoices` | — |
| 字段 | `static readonly StringName EnableLoopIfSupported` | — |
| 字段 | `static readonly StringName EndFrame` | — |
| 字段 | `static readonly StringName EnsureActiveStreamsAlive` | — |
| 字段 | `static readonly StringName EnsureSpatial2DPlayerForChannel` | — |
| 字段 | `static readonly StringName EnsureSpatial2DPoolSlots` | — |
| 字段 | `static readonly StringName FadeOutSpatial2DVoiceGroup` | — |
| 字段 | `static readonly StringName FadeOutStandardVoiceGroup` | — |
| 字段 | `static readonly StringName FadeOutVoiceGroup` | — |
| 字段 | `static readonly StringName GetOrCreateBusStringName` | — |
| 字段 | `static readonly StringName GetRequestedAmbient` | — |
| 字段 | `static readonly StringName HasAmbient` | — |
| 字段 | `static readonly StringName HasBgm` | — |
| 字段 | `static readonly StringName HasSfx` | — |
| 字段 | `static readonly StringName InitializeAmbientChannel` | — |
| 字段 | `static readonly StringName InitializeMasterMuteState` | — |
| 字段 | `static readonly StringName InitializePools` | — |
| 字段 | `static readonly StringName InitializeSpatial2DPool` | — |
| 字段 | `static readonly StringName IsDummyDriverName` | — |
| 字段 | `static readonly StringName IsFadeChannelPlaying` | — |
| 字段 | `static readonly StringName IsSpatialChannelInGroup` | — |
| 字段 | `static readonly StringName IsStreamLooping` | — |
| 字段 | `static readonly StringName IsUnifiedChannelPlaying` | — |
| 字段 | `static readonly StringName OnAudioProcess` | — |
| 字段 | `static readonly StringName OnAudioReady` | — |
| 字段 | `static readonly StringName PlaySfx` | — |
| 字段 | `static readonly StringName ReadEffectiveMuteState` | — |
| 字段 | `static readonly StringName RecordAdmittedPlay` | — |
| 字段 | `static readonly StringName RecordPlaybackHistory` | — |
| 字段 | `static readonly StringName RecordRejectedPlay` | — |
| 字段 | `static readonly StringName RegisterAmbient` | — |
| 字段 | `static readonly StringName RegisterBgm` | — |
| 字段 | `static readonly StringName RegisterSfx` | — |
| 字段 | `static readonly StringName ResolveBus` | — |
| 字段 | `static readonly StringName ResolveBusName` | — |
| 字段 | `static readonly StringName ResolveCurrentListenerPosition2D` | — |
| 字段 | `static readonly StringName ResolveCurrentPanSpanPixels` | — |
| 字段 | `static readonly StringName ResumeSuspendedPlayers` | — |
| 字段 | `static readonly StringName ReviveNamedAmbientChannels` | — |
| 字段 | `static readonly StringName SetAmbient` | — |
| 字段 | `static readonly StringName SetMuted` | — |
| 字段 | `static readonly StringName SetPlaybackSuspended` | — |
| 字段 | `static readonly StringName ShouldAllocateSpatial2DEagerly` | — |
| 字段 | `static readonly StringName ShouldLazyCreateSpatial2DPlayer` | — |
| 字段 | `static readonly StringName ShouldReviveStream` | — |
| 字段 | `static readonly StringName ShouldUseSpatialPanning` | — |
| 字段 | `static readonly StringName Shutdown` | — |
| 字段 | `static readonly StringName StartAmbientOnPlayer` | — |
| 字段 | `static readonly StringName StartMusicVoiceInternal` | — |
| 字段 | `static readonly StringName StopAllAmbientChannels` | — |
| 字段 | `static readonly StringName StopAmbient` | — |
| 字段 | `static readonly StringName StopAmbientPlayer` | — |
| 字段 | `static readonly StringName StopAmbientPlayerImmediate` | — |
| 字段 | `static readonly StringName StopAndClearNamedAmbientPlayers` | — |
| 字段 | `static readonly StringName StopAndClearPlayers` | — |
| 字段 | `static readonly StringName StopAndClearSpatialPlayers` | — |
| 字段 | `static readonly StringName StopCompanionSpatialPlayer` | — |
| 字段 | `static readonly StringName StopCompanionStandardPlayer` | — |
| 字段 | `static readonly StringName StopFadeChannel` | — |
| 字段 | `static readonly StringName SuspendActivePlayers` | — |
| 字段 | `static readonly StringName SuspendActiveSpatialPlayers` | — |
| 字段 | `static readonly StringName SyncMuteStateFromAudioServer` | — |
| 字段 | `static readonly StringName ToggleMute` | — |
| 字段 | `static readonly StringName TryLoadAmbient` | — |
| 字段 | `static readonly StringName TryLoadBgm` | — |
| 字段 | `static readonly StringName TryPlayPreview` | — |
| 字段 | `static readonly StringName TryReadAudioDriverName` | — |
| 字段 | `static readonly StringName UpdateStreamLivenessWatchdog` | — |
| 字段 | `static readonly StringName UpdateVoiceFades` | — |

### `GodotAudioService.PropertyName` {#type-gframework-godot-audio-godotaudioservice-propertyname}

`public class GodotAudioService.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _ambientPlayer` | — |
| 字段 | `static readonly StringName _hasExplicitMuteRequest` | — |
| 字段 | `static readonly StringName _initialized` | — |
| 字段 | `static readonly StringName _isMuted` | — |
| 字段 | `static readonly StringName _lastNotifiedMuted` | — |
| 字段 | `static readonly StringName _lastProcessTimestamp` | — |
| 字段 | `static readonly StringName _livenessWatchdogElapsed` | — |
| 字段 | `static readonly StringName _musicPlayers` | — |
| 字段 | `static readonly StringName _sfxPool` | — |
| 字段 | `static readonly StringName _spatial2DChannelGroups` | — |
| 字段 | `static readonly StringName _spatial2DPool` | — |
| 字段 | `static readonly StringName _warnedDisabledSpatialPan` | — |
| 字段 | `static readonly StringName AdmittedCueCount` | — |
| 字段 | `static readonly StringName AmbientPlayer` | — |
| 字段 | `static readonly StringName IsDummyAudioDriver` | — |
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
| 构造函数 | `GodotAudioServiceOptions()` | 使用与默认 `AudioBusMap` 对齐的参数初始化 `GodotAudioServiceOptions`。 |
| 构造函数 | `GodotAudioServiceOptions(AudioBusMap busMap)` | 基于指定的声明式 `AudioBusMap` 初始化 `GodotAudioServiceOptions`， 自动对齐总线名称、静音底噪下限（默认 `-72f`）、环境音通道开关及默认声道组目标总线。 |
| 属性 | `bool EnableAmbientChannel { get; set; }` | 获取或设置是否启用独立环境音铺底播放器，默认 `true`。 |
| 属性 | `bool EnableSpatial2DPool { get; set; }` | 获取或设置是否启用 2D 立体声声像池（基于 `AudioStreamPlayer2D`），开启后 `GodotAudioService.PlayCueAt(string, Vector2, Vector2, AudioSpatialOptions, float)` 将在世界坐标处渲染左右声像。 默认为 `false`；设为 `true` 时若当前为 `Spatial2DPoolMode.Disabled` 将切换为 `Spatial2DPoolMode.Eager`， 若已配置为 `Spatial2DPoolMode.LazyOnDemand` 则保持按需懒加载模式。 |
| 属性 | `float AmbientFadeInRate { get; set; }` | 获取或设置环境音进入时的淡入速率（每秒线性增益增长量），默认 `1.4f`。 |
| 属性 | `float AmbientFadeOutRate { get; set; }` | 获取或设置环境音切轨时的淡出速率（每秒线性增益衰减量），默认 `2.2f`。 |
| 属性 | `float DefaultCrossfadeSeconds { get; set; }` | 获取或设置双声道 BGM 默认交叉淡入淡出时长（秒），默认 `0.85f`。 |
| 属性 | `float DefaultStopFadeSeconds { get; set; }` | 获取或设置 BGM 淡出至静音的默认时长（秒），默认 `0.25f`。 |
| 属性 | `float SilentDb { get; set; }` | 获取或设置静音底噪分贝下限（dB），默认 `AudioBusMap.DefaultSilentDb`（`-72f`）。 |
| 属性 | `float Spatial2DMaxDistance { get; set; }` | 获取或设置 2D 空间音效池播放器的最大听距（像素，默认 `2000f`）。 |
| 属性 | `float Spatial2DPanningStrength { get; set; }` | 获取或设置 2D 空间音效池播放器的立体声声像强度（默认 `1f`）。 |
| 属性 | `float StreamLivenessWatchdogIntervalSeconds { get; set; }` | 获取或设置活跃 BGM / 环境音流保活看门狗巡检周期（秒）；不大于 `0f` 时禁用自动巡检（默认 `0f`）。 |
| 属性 | `IList<AudioVoiceGroupConfig> VoiceGroups { get; set; }` | 获取或设置音效声道组配置列表；默认包含 `AudioVoiceGroups.Combat`(8)、 `AudioVoiceGroups.Interface`(2) 与 `AudioVoiceGroups.Priority`(2)。 |
| 属性 | `int PlaybackHistoryCapacity { get; set; }` | 获取或设置可选有界音频播放历史环形缓冲区容量（默认 `0` 表示禁用以保持零额外开销）。 |
| 属性 | `int Spatial2DPoolSize { get; set; }` | 获取或设置 2D 空间音效池容量（默认 `8`）。 |
| 属性 | `Spatial2DPoolMode Spatial2DPoolMode { get; set; }` | 获取或设置 2D 空间与立体声声像（`AudioStreamPlayer2D`）声道池分配模式； 默认 `Spatial2DPoolMode.Disabled`，与 `GodotAudioServiceOptions.EnableSpatial2DPool` 保持双向同步。 |
| 属性 | `string AmbientBusName { get; set; }` | 获取或设置环境音铺底总线名称，默认 `AudioBusMap.DefaultAmbientBus`（`"Ambient"`）。 |
| 属性 | `string MasterBusName { get; set; }` | 获取或设置主总线名称，默认 `AudioBusMap.DefaultMasterBus`（`"Master"`）。 |
| 属性 | `string MusicBusName { get; set; }` | 获取或设置背景音乐总线名称，默认 `AudioBusMap.DefaultBgmBus`（`"Music"`）。 |
| 属性 | `string Spatial2DBusName { get; set; }` | 获取或设置 2D 空间音效池默认路由总线（默认 `AudioBusMap.DefaultSfxBus`，即 `"SFX"`）。 |
| 属性 | `uint PitchRngSeed { get; set; }` | 获取或设置确定性音高抖动随机发生器的非零种子，默认 `0x13579BDFu`。 |
| 属性 | `ulong PerFrameCueDedupWindowMsec { get; set; }` | 获取或设置可选同音效滑动去重窗口时长（毫秒，默认 `0` 表示禁用）； 非零时在窗口期内仅允许严格更高优先级的同标识音效打断放行。 |
| 方法 | `GodotAudioServiceOptions ApplyBusMap(AudioBusMap busMap)` | 将指定 `AudioBusMap` 中的主总线、音乐、音效、界面音效、环境音总线名称、静音底噪与环境管理开关同步应用到当前选项。 返回：当前选项实例，便于链式配置。 |
| 方法 | `GodotAudioServiceOptions FromBusMap(AudioBusMap busMap)` | 基于指定 `AudioBusMap` 构造一份总线与静音阈值完全对齐的 `GodotAudioServiceOptions` 实例。 返回：配置完成的服务选项实例。 |
| 方法 | `void Reset()` | 将所有音频服务选项重置为框架默认值。 |
| 字段 | `const float DefaultAmbientFadeInRate` | 默认环境音淡入速率（每秒线性增益增长量）。 |
| 字段 | `const float DefaultAmbientFadeOutRate` | 默认环境音淡出速率（每秒线性增益衰减量）。 |
| 字段 | `const float DefaultCrossfadeDurationSeconds` | 默认双声道 BGM 交叉淡入淡出时长（秒）。 |
| 字段 | `const float DefaultSpatial2DMaxDistance` | 默认 2D 空间音效最大听距（像素）。 |
| 字段 | `const float DefaultSpatial2DPanningStrength` | 默认 2D 空间音效立体声声像强度。 |
| 字段 | `const float DefaultStopFadeDurationSeconds` | 默认 BGM 淡出至静音时长（秒）。 |
| 字段 | `const int DefaultSpatial2DPoolSize` | 默认 2D 空间音效池容量。 |
| 字段 | `const uint DefaultPitchRngSeed` | 默认确定性音高抖动随机发生器种子。 |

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

递归为 Godot UI 节点树中的 `BaseButton` 幂等绑定悬停、焦点进入（`Control.FocusEntered`）与点击音效， 使用弱引用音频服务与可卸载命名委托彻底避免 `TreeExiting` / 闭包泄漏，支持按钮级可配置音效键覆写、作用域自动解绑及禁用按钮点击反馈。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool DetachButton(BaseButton button, GodotUiAudioOptions? options)` | 显式解绑单个按钮上由 `GodotUiAudioBinder` 注册的全部信号处理器并清理绑定元数据。 返回：存在活跃绑定并成功解绑返回 `true`。 |
| 方法 | `bool TryHandleDisabledButtonClick(InputEvent? inputEvent, Viewport? viewport, Action<string, ulong> playCue, GodotUiAudioOptions? options)` | 使用自定义播放委托检测鼠标左键点击禁用按钮并播放反馈音效（支持按钮级禁用音效键覆写）。 返回：命中禁用按钮并触发反馈时返回 `true`。 |
| 方法 | `bool TryHandleDisabledButtonClick(InputEvent? inputEvent, Viewport? viewport, GodotAudioService? audio, GodotUiAudioOptions? options)` | 在根宿主 `_Input` 中检测鼠标左键点击处于禁用状态的悬停按钮并播放禁用反馈音效。 返回：命中禁用按钮并触发反馈时返回 `true`。 |
| 方法 | `IDisposable AttachButtonScoped(BaseButton button, Action<string, ulong> playCue, GodotUiButtonCueOverrides? overrides, GodotUiAudioOptions? options)` | 使用自定义播放委托为单个按钮绑定可配置音效键覆写，并返回可显式解绑该按钮信号的 `IDisposable` 句柄。 返回：调用 `IDisposable.Dispose()` 时解绑按钮信号的句柄。 |
| 方法 | `IDisposable AttachButtonScoped(BaseButton button, GodotAudioService? audio, GodotUiButtonCueOverrides? overrides, GodotUiAudioOptions? options)` | 为单个按钮绑定可配置的多事件音效键覆写，并返回可显式解绑该按钮信号的 `IDisposable` 句柄。 返回：调用 `IDisposable.Dispose()` 时解绑按钮信号的句柄。 |
| 方法 | `IDisposable AttachTreeScoped(Node root, Action<string, ulong> playCue, GodotUiAudioOptions? options)` | 使用自定义播放委托递归绑定节点树，并返回可统一解绑的 `IDisposable` 作用域句柄。 返回：调用 `IDisposable.Dispose()` 时自动解绑全部本次关联按钮信号的句柄。 |
| 方法 | `IDisposable AttachTreeScoped(Node root, GodotAudioService? audio, GodotUiAudioOptions? options)` | 递归为节点树中的所有 `BaseButton` 绑定 UI 音效，并返回可在离开界面或释放时一键解绑所有按钮信号的 `IDisposable` 作用域句柄。 返回：调用 `IDisposable.Dispose()` 时自动解绑全部本次关联按钮信号的句柄。 |
| 方法 | `int DetachTree(Node root, GodotUiAudioOptions? options)` | 递归解绑节点树中所有已绑定按钮的 UI 音效信号处理器。 返回：成功解绑的按钮数量。 |
| 方法 | `void AttachButton(BaseButton button, Action<string, ulong> playCue, string? clickCueId, GodotUiAudioOptions? options)` | 使用自定义播放委托为单个按钮幂等绑定悬停、焦点与点击音效。 |
| 方法 | `void AttachButton(BaseButton button, GodotAudioService? audio, string? clickCueId, GodotUiAudioOptions? options)` | 为单个按钮幂等绑定悬停、焦点与可选点击音效（以弱引用持有 `audio`；传入非默认 `clickCueId` 时自动标记自定义点击）。 |
| 方法 | `void AttachTree(Node root, Action<string, ulong> playCue, GodotUiAudioOptions? options)` | 使用自定义播放委托递归为节点树中的所有 `BaseButton` 幂等绑定悬停与默认点击音效。 |
| 方法 | `void AttachTree(Node root, GodotAudioService? audio, GodotUiAudioOptions? options)` | 递归为节点树中的所有 `BaseButton` 幂等绑定悬停与默认点击音效（以弱引用持有 `audio`，避免泄漏）。 |
| 方法 | `void MarkCustomClick(BaseButton button, GodotUiAudioOptions? options)` | 标记指定按钮使用独立自定义点击音效，避免递归绑树时叠加播放默认点击音效。 |
| 方法 | `void SetButtonCues(BaseButton button, GodotUiButtonCueOverrides overrides, GodotUiAudioOptions? options)` | 为单个按钮写入可配置的悬停、焦点、点击与禁用点击音效键元数据覆写，后续调用 `GodotUiAudioBinder.AttachTree(Node, GodotAudioService, GodotUiAudioOptions)` 或 `GodotUiAudioBinder.AttachButton(BaseButton, GodotAudioService, string, GodotUiAudioOptions)` 时自动生效。 |

### `GodotUiAudioOptions` {#type-gframework-godot-audio-godotuiaudiooptions}

`public sealed class GodotUiAudioOptions`

配置 `GodotUiAudioBinder` 的默认 UI 音效键名、限流间隔、声道组与节点元数据标记键。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiAudioOptions()` | — |
| 属性 | `bool AutoDetachOnTreeExiting { get; set; }` | 获取或设置在按钮触发 `Node.TreeExiting` 时是否自动解绑所有信号处理器并清理绑定标记，默认 `true`。 设为 `false` 时仅在按钮标记为待释放（`Node.IsQueuedForDeletion`）或显式调用 `GodotUiAudioBinder.DetachButton(BaseButton, GodotUiAudioOptions)` / `IDisposable.Dispose()` 时解绑。 |
| 属性 | `bool EnableFocusAudio { get; set; }` | 获取或设置是否启用控件获得焦点音效，默认 `true`。 |
| 属性 | `string BoundMetaKey { get; set; }` | 获取或设置防止重复绑定信号的节点元数据键，默认 `"_gf_audio_bound"`。 |
| 属性 | `string ClickCueId { get; set; }` | 获取或设置默认按钮点击音效键，默认 `"ui.click"`。 |
| 属性 | `string ClickCueMetaKey { get; set; }` | 获取或设置按钮级自定义点击音效键的节点元数据键，默认 `"_gf_audio_click_cue"`。 |
| 属性 | `string CustomClickMetaKey { get; set; }` | 获取或设置标识按钮拥有自定义点击音效的节点元数据键，默认 `"_gf_custom_audio_click"`。 |
| 属性 | `string DisabledClickCueId { get; set; }` | 获取或设置禁用按钮被点击时的提示音效键，默认 `"ui.disabled"`。 |
| 属性 | `string DisabledClickCueMetaKey { get; set; }` | 获取或设置按钮级自定义禁用点击音效键的节点元数据键，默认 `"_gf_audio_disabled_cue"`。 |
| 属性 | `string FocusCueId { get; set; }` | 获取或设置默认控件获得焦点（`Control.FocusEntered`）时的音效键，默认 `"ui.focus"`。 |
| 属性 | `string FocusCueMetaKey { get; set; }` | 获取或设置按钮级自定义焦点音效键的节点元数据键，默认 `"_gf_audio_focus_cue"`。 |
| 属性 | `string HoverCueId { get; set; }` | 获取或设置默认按钮悬停音效键，默认 `"ui.hover"`。 |
| 属性 | `string HoverCueMetaKey { get; set; }` | 获取或设置按钮级自定义悬停音效键的节点元数据键，默认 `"_gf_audio_hover_cue"`。 |
| 属性 | `string VoiceGroup { get; set; }` | 获取或设置 UI 音效使用的声道组名称，默认 `AudioVoiceGroups.Interface`。 |
| 属性 | `ulong ClickMinIntervalMsec { get; set; }` | 获取或设置点击音效的最小限流间隔（毫秒），默认 `45`。 |
| 属性 | `ulong DisabledClickMinIntervalMsec { get; set; }` | 获取或设置禁用按钮点击音效的最小限流间隔（毫秒），默认 `120`。 |
| 属性 | `ulong FocusMinIntervalMsec { get; set; }` | 获取或设置焦点音效的最小限流间隔（毫秒），默认 `70`。 |
| 属性 | `ulong HoverMinIntervalMsec { get; set; }` | 获取或设置悬停音效的最小限流间隔（毫秒），默认 `70`。 |

### `GodotUiButtonCueOverrides` {#type-gframework-godot-audio-godotuibuttoncueoverrides}

`public sealed class GodotUiButtonCueOverrides`

描述单个 UI 按钮的可配置音效键覆写（悬停、焦点、点击与禁用点击）；任意字段为空时回退至 `GodotUiAudioOptions` 默认值。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiButtonCueOverrides()` | — |
| 属性 | `string? ClickCueId { get; init; }` | 获取或设置按钮点击音效键覆写。 |
| 属性 | `string? DisabledClickCueId { get; init; }` | 获取或设置禁用按钮被点击时的反馈音效键覆写。 |
| 属性 | `string? FocusCueId { get; init; }` | 获取或设置按钮获得焦点音效键覆写。 |
| 属性 | `string? HoverCueId { get; init; }` | 获取或设置按钮悬停音效键覆写。 |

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
| 方法 | `float GetTrackLengthSeconds(string trackId)` | 查询指定已注册音轨的总时长（秒）；未知或未注册时返回 `0f`。 返回：音轨总时长（秒）。 |
| 方法 | `float GetVoicePlaybackPosition(int slot)` | 读取指定播放槽的当前播放位置（秒）；未播放或未实现定位探测时返回 `0f`。 返回：当前播放进度（秒）。 |
| 方法 | `void SetVoiceVolumeDb(int slot, float volumeDb)` | 更新指定播放槽的当前分贝音量。 |
| 方法 | `void StartVoice(int slot, string trackId, float initialVolumeDb)` | 在指定播放槽启动目标音轨并设置初始分贝音量。 |
| 方法 | `void StartVoice(int slot, string trackId, float initialVolumeDb, float seekSeconds)` | 在指定播放槽从给定秒数定位启动目标音轨并设置初始分贝音量（默认接口方法回退至从头启动，保持既有实现二进制兼容）。 |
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

### `Spatial2DPoolMode` {#type-gframework-godot-audio-spatial2dpoolmode}

`public enum Spatial2DPoolMode`

控制 `GodotAudioService` 的 2D 空间与立体声声像（`AudioStreamPlayer2D`）声道池分配策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Disabled` | 禁用 2D 空间声像池（默认）：不创建任何 `AudioStreamPlayer2D` 节点，所有 SFX 通过标准非空间播放器播放。 |
| 字段 | `Eager` | 预热急加载：在音频服务初始化时立即预先创建完整 2D 空间声像池，消除首次播放空间音效时的节点分配开销。 |
| 字段 | `LazyOnDemand` | 按需懒加载：启动时不预先创建 2D 播放器节点，仅在首次收到非零声像（`Pan`）或 2D 空间播放请求时按通道按需创建并复用。 |

## `GFramework.Godot.Camera` {#ns-gframework-godot-camera}

### `CameraInputModifiers` {#type-gframework-godot-camera-camerainputmodifiers}

`public enum CameraInputModifiers`

用于配置 `GodotTopDownCamera2D` 输入抑制规则的键盘修饰键位标志集合。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Alt` | 按下 `Key.Alt` 时抑制对应相机操作。 |
| 字段 | `Ctrl` | 按下 `Key.Ctrl` 时抑制对应相机操作。 |
| 字段 | `Meta` | 按下 `Key.Meta`（Command / Super）时抑制对应相机操作。 |
| 字段 | `None` | 不抑制任何修饰键组合（默认）。 |
| 字段 | `Shift` | 按下 `Key.Shift` 时抑制对应相机操作。 |

### `GodotTopDownCamera2D` {#type-gframework-godot-camera-godottopdowncamera2d}

`public class GodotTopDownCamera2D`

通用 2D 俯视策略相机控制器：支持滚轮缩放、中键/右键拖拽（区分短按与拖拽阈值）、方向键平移、 窗口焦点感知的边缘滚动、自适应世界边界夹取、屏幕震动偏移与电影式平滑运镜。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTopDownCamera2D()` | — |
| 属性 | `bool EdgePanEnabled { get; set; }` | 获取或设置是否启用屏幕边缘滚动。 |
| 属性 | `bool EdgePanSuppressed { get; set; }` | 获取或设置是否临时抑制边缘滚动（例如鼠标悬停在 HUD 面板上时）。 |
| 属性 | `bool HasHeadlessCoordinateOverride { get; }` | 获取一个值，指示当前是否启用了无头视口或鼠标坐标覆盖注入。 |
| 属性 | `bool HasSmoothPanTween { get; }` | 获取当前是否存在正在运行的平滑运镜补间（只读探测属性）。 |
| 属性 | `bool IsDragging { get; }` | 获取当前是否正处于中键或右键拖拽平移状态（只读探测属性）。 |
| 属性 | `bool IsFollowingTarget { get; }` | 获取一个值，指示相机当前是否处于有效目标跟随模式（节点跟随或世界坐标跟随）。 |
| 属性 | `bool IsInputBlocked { get; }` | 获取当前相机输入是否处于阻塞状态（只读探测属性）。 |
| 属性 | `bool IsMouseInWindow { get; }` | 获取指针当前是否位于窗口内（只读探测属性）。 |
| 属性 | `float CurrentMinZoom { get; }` | 获取当前世界边界对应的自适应最小缩放倍率。 |
| 属性 | `float EdgePanCooldownRemaining { get; }` | 获取跳转聚焦后剩余的边缘滚动冷却时间（秒，只读探测属性）。 |
| 属性 | `float EdgePanHoldTime { get; }` | 获取当前边缘滚动连续驻留坡道计时（秒，只读探测属性）。 |
| 属性 | `float PanSpeedScale { get; }` | 获取当前生效的平移速度倍率（只读探测属性，便于测试与诊断）。 |
| 属性 | `float TargetZoom { get; }` | 获取平滑滚轮缩放当前追踪的目标缩放倍率（只读探测属性）。 |
| 属性 | `float ZoomSpeedScale { get; }` | 获取当前生效的缩放速度倍率（只读探测属性，便于测试与诊断）。 |
| 属性 | `GodotTopDownCameraOptions Options { get; set; }` | 获取或设置相机行为参数选项。 |
| 属性 | `Node2D? FollowTargetNode { get; }` | 获取当前绑定的有效跟随节点；未绑定或节点已释放时为 `null`。 |
| 属性 | `Rect2 WorldBounds { get; }` | 获取当前世界边界矩形。 |
| 属性 | `Vector2? FollowTargetWorldPosition { get; }` | 获取当前目标跟随期望的世界坐标（含偏移）；无有效跟随目标时为 `null`。 |
| 属性 | `Vector2? InjectedMousePosition { get; }` | 获取当前注入的无头鼠标屏幕坐标；未注入时为 `null`。 |
| 属性 | `Vector2? InjectedViewportSize { get; }` | 获取当前注入的无头视口像素尺寸；未注入时为 `null`。 |
| 方法 | `bool IsModifierSuppressed(CameraInputModifiers activeModifiers, CameraInputModifiers globalSuppressModifiers, CameraInputModifiers actionSuppressModifiers)` | 判定当前按下的修饰键集合是否命中全局或单类操作的修饰键抑制配置（纯托管静态方法，便于单元测试）。 返回：命中任意已配置的抑制修饰键时返回 `true`。 |
| 方法 | `bool ShouldSuppressEdgePan(bool isInputBlocked, bool edgePanEnabled, bool edgePanSuppressed, bool isHoveringBlockingGui, bool suppressOverGui, bool externalGateSuppressed)` | 判定当前帧是否应抑制屏幕边缘滚动（纯托管静态方法，便于单元测试）。 返回：应抑制边缘滚动时返回 `true`。 |
| 方法 | `bool ShouldSuppressKeyboardPan(bool isInputBlocked, bool isTextInputFocused, bool suppressWhenTextFocused, bool externalGateSuppressed)` | 判定当前帧是否应抑制键盘平移（纯托管静态方法，便于单元测试）。 返回：应抑制键盘平移时返回 `true`。 |
| 方法 | `bool ShouldSuppressSmoothZoom(bool isInputBlocked, bool externalGateSuppressed)` | 判定当前帧是否应抑制平滑滚轮缩放（纯托管静态方法，便于单元测试）。 返回：输入阻塞或外部抑制闸门激活时返回 `true`。 |
| 方法 | `bool TryResolveEffectiveMousePosition(bool hasLiveViewport, Vector2 liveMousePosition, Vector2? injectedMousePosition, out Vector2 resolvedMousePosition)` | 解析当前生效的鼠标屏幕坐标：若配置了有效无头注入坐标则优先返回，否则在持有有效实时视口时返回实时坐标（纯托管静态方法）。 返回：解析到有效坐标时返回 `true`。 |
| 方法 | `CameraInputModifiers CombineModifiers(bool ctrlPressed, bool altPressed, bool shiftPressed, bool metaPressed)` | 将四个布尔修饰键状态组合为 `CameraInputModifiers` 位标志（纯托管静态辅助）。 返回：组合后的修饰键位标志。 |
| 方法 | `float ClampDeltaSeconds(double deltaSeconds, float maxDeltaSeconds)` | 夹取帧时间增量以防止断点恢复或长卡顿造成相机位置与缩放瞬移（纯托管静态方法，便于单元测试）。 返回：非负且不超过上限的帧时间增量。 |
| 方法 | `float ComputeMinZoomForExtent(float maxWorldExtentPx, GodotTopDownCameraOptions? options)` | 按世界像素跨度计算自适应最小缩放下限（纯托管静态方法，便于单元测试）。 返回：位于 `[AbsoluteMinZoom, DefaultMinZoom]` 之间的缩放下限。 |
| 方法 | `float ComputePostJumpCooldownRemaining(float currentCooldownSeconds, float deltaSeconds)` | 计算推进 `deltaSeconds` 后的剩余跳转后边缘滚动冷却时间（纯托管静态方法，便于单元测试）。 返回：推进后的剩余冷却秒数（不小于 `0f`）。 |
| 方法 | `float StepExponentialZoom(float currentZoom, float targetZoom, float speed, float deltaSeconds, float snapThreshold)` | 使用帧率无关指数阻尼 `1 - exp(-speed * dt)` 推进平滑缩放倍率（纯托管静态方法，便于单元测试）。 返回：本帧平滑后的缩放倍率。 |
| 方法 | `Rect2 GetVisibleWorldRect()` | 获取当前相机在世界坐标系中的可见矩形。 返回：世界坐标系可见矩形。 |
| 方法 | `TopDownCameraProbeSnapshot CaptureProbeSnapshot()` | 捕获当前相机状态的不可变探测快照（供集成测试与调试覆盖层原子读取）。 返回：相机探测快照。 |
| 方法 | `ValueTuple<bool, bool, bool> ResolveStickyDragState(bool middleDragging, bool rightPending, bool rightDragging, bool isMiddlePressed, bool isRightPressed, bool hasWindowFocus)` | 结合窗口焦点状态与实时鼠标按键物理状态消除粘滞拖拽（纯托管静态方法，便于单元测试）。 返回：修正后的拖拽状态三元组。 |
| 方法 | `ValueTuple<float, float, bool> ResolveSmoothZoomFrame(float currentZoom, float targetZoom, bool useCursorAnchor, bool isInputBlocked, bool externalGateSuppressed, float minZoom, float maxZoom, float smoothZoomSpeed, float deltaSeconds, bool hasActiveSmoothPanTween)` | 评估单帧平滑滚轮缩放状态推进结果（纯托管静态方法，便于单元测试）： 当正在执行脚本运镜/缩放补间（`hasActiveSmoothPanTween` 为 `true`）时， 保留脚本目标缩放且不推进滚轮平滑缩放（即使当前处于输入阻塞态，也不会用中间帧缩放覆盖脚本目标）； 当无活跃补间且输入阻塞或外部抑制闸门激活时，立即冻结当前缩放并将排队中的目标缩放吸附回 `currentZoom`、 清除光标锚点标志，防止打开模态弹窗后镜头在背后继续缩放或漂移。 返回：包含本帧输出缩放 `NextZoom`、更新后目标缩放 `NextTargetZoom` 以及是否保留光标锚点 `KeepCursorAnchor` 的三元组。 |
| 方法 | `ValueTuple<Vector2, float, float, bool> StepDeterministicFrameWithFollowAndHud(Vector2 position, float zoom, float targetZoom, Rect2 worldBounds, GodotTopDownCameraOptions? options, double deltaSeconds, Vector2 keyboardDirection, Vector2? followTargetWorld, Vector2? injectedViewportSize, Vector2? injectedMousePosition, bool isInputBlocked, bool edgePanEnabled)` | 无引擎确定性单帧推进探针扩展版（纯托管静态方法）：支持目标跟随、HUD 边距补偿夹取与无头注入光标边缘滚动。 返回：推进后的位置、缩放、目标缩放与本帧是否维持目标跟随。 |
| 方法 | `ValueTuple<Vector2, float, float, float> StepDeterministicFrame(Vector2 position, float zoom, float targetZoom, Rect2 worldBounds, GodotTopDownCameraOptions? options, double deltaSeconds, Vector2 keyboardDirection, CameraInputModifiers activeModifiers, bool isInputBlocked, bool isTextInputFocused, float panSpeedScale, float edgePanCooldownRemaining)` | 无引擎确定性相机单帧推进探针（纯托管静态方法）：串联帧间隔夹取、跳转冷却衰减、平滑缩放、 修饰键抑制感知的键盘平移以及边界夹取，供单元测试与确定性回放验证完整运动契约。 返回：推进后的位置、缩放、目标缩放与剩余冷却时间。 |
| 方法 | `Vector2 ClampPosition(Vector2 position, Rect2 worldBounds, float paddingPx)` | 将世界坐标夹取到含留白的世界边界内（纯托管静态方法，便于单元测试）。 返回：夹取后的世界坐标。 |
| 方法 | `Vector2 ClampPositionWithHudMargins(Vector2 position, Rect2 worldBounds, float paddingPx, float zoom, float marginLeftPx, float marginTopPx, float marginRightPx, float marginBottomPx)` | 将相机世界坐标夹取到同时包含基础留白与四侧 HUD 遮挡扩展的世界边界内，确保玩家总能将地图边缘拖出 HUD 遮挡区（纯托管静态方法）。 返回：夹取后的相机世界坐标。 |
| 方法 | `Vector2 ComputeCursorAnchoredZoomPosition(Vector2 cameraPosition, Vector2 viewportSize, Vector2 cursorScreenPosition, float oldZoom, float newZoom)` | 计算以屏幕光标为锚点从 `oldZoom` 缩放到 `newZoom` 后的新相机中心世界坐标， 使光标指向的世界点在缩放前后保持同一屏幕位置（纯托管静态方法，便于单元测试）。 返回：保持光标世界锚点不变的新相机世界坐标。 |
| 方法 | `Vector2 ComputeEdgePanVector(Vector2 mousePosition, Vector2 viewportSize, float marginPx)` | 根据鼠标位置与视口尺寸计算归一化边缘滚动方向向量（纯托管静态方法，便于单元测试）。 返回：各分量在 `[-1, 1]` 范围内的边缘推力向量。 |
| 方法 | `Vector2 ComputeHudCompensatedCameraPosition(Vector2 focusWorld, float zoom, float marginLeftPx, float marginTopPx, float marginRightPx, float marginBottomPx)` | 计算经四侧 HUD 遮挡边距补偿后的相机中心世界坐标，使 `focusWorld` 精确落于无遮挡视口区域的几何中心（纯托管静态方法）。 返回：补偿 HUD 遮挡后的相机世界坐标。 |
| 方法 | `Vector2 ResolveEffectiveViewportSize(Vector2 liveViewportSize, Vector2? injectedViewportSize)` | 解析当前生效的视口尺寸：若配置了有效无头注入尺寸则优先返回，否则回退至实时视口尺寸（纯托管静态方法）。 返回：生效的视口像素尺寸。 |
| 方法 | `Vector2 StepFollowPosition(Vector2 currentPosition, Vector2 targetPosition, float smoothSpeed, float deadzonePx, float deltaSeconds)` | 使用帧率无关指数阻尼与径向死区推进目标跟随相机位置（纯托管静态方法，便于单元测试）。 返回：推进后的相机世界坐标。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void _UnhandledInput(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void ApplyShake(Vector2 offset, float rotationRadians)` | 应用外部屏幕震动像素偏移与可选旋转弧度（可直接消费 `CameraShakeSample`）。 |
| 方法 | `void ApplyShakeOffset(Vector2 offset)` | 应用外部屏幕震动偏移量（仅更新 `Camera2D.Offset`，不修改旋转角）。 |
| 方法 | `void CancelDrag()` | 显式取消当前进行中的中键或右键拖拽状态并归零边缘滚动驻留坡道计时， 适用于快捷键切换工具模式、弹出模态界面或脚本接管运镜时防止粘滞拖拽。 |
| 方法 | `void CancelSmoothPan()` | 立即取消正在进行的平滑运镜或缩放补间，并将目标缩放同步至当前缩放以避免回弹。 |
| 方法 | `void CenterAtWorld(Vector2 worldPos)` | 将相机瞬间移动至目标世界坐标并夹取到边界内。 |
| 方法 | `void CenterAtWorld(Vector2 worldPos, float edgePanCooldownSeconds)` | 将相机瞬间移动至目标世界坐标并夹取到边界内，同时可选触发一段跳转后边缘滚动冷却时间， 防止点击小地图或快捷键跳转时因指针停留在屏幕边缘而立即漂移。 |
| 方法 | `void CenterAtWorldWithHudCompensation(Vector2 focusWorld, float edgePanCooldownSeconds)` | 将指定世界坐标瞬间居中到扣除四侧 HUD 边距后的可见视口中心，并夹取到含 HUD 边距扩展的边界内。 |
| 方法 | `void ClearFollowTarget()` | 解除当前所有节点或世界坐标跟随目标。 |
| 方法 | `void ClearHeadlessCoordinateOverride()` | 清除所有无头视口与鼠标坐标注入覆盖，恢复读取实时 Godot 视口与指针状态。 |
| 方法 | `void FrameMap(Rect2 worldBounds, Vector2 focusWorld, float? initialZoom)` | 按新世界边界初始化相机位置与默认缩放。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SetCameraImmediate(Vector2 worldPos, float zoom)` | 立即设置相机世界坐标与缩放倍率。 |
| 方法 | `void SetFollowTarget(Node2D? target, Vector2 offset)` | 绑定一个 `Node2D` 作为平滑跟随目标；传入 `null` 将解除跟随。 |
| 方法 | `void SetFollowWorldPosition(Vector2? worldPosition, Vector2 offset)` | 绑定一个由模拟层每帧更新的世界坐标作为平滑跟随目标（适用于非节点或 ECS 实体）；传入 `null` 解除跟随。 |
| 方法 | `void SetHeadlessCoordinateOverride(Vector2? viewportSize, Vector2? mousePosition)` | 注入确定性无头视口尺寸与可选鼠标屏幕坐标，使 `--headless` 或自动化测试无需依赖 OS 窗口光标即可驱动边缘滚动、 光标锚点缩放与可见世界矩形查询。 |
| 方法 | `void SetHudMargins(float leftPx, float topPx, float rightPx, float bottomPx)` | 设置四侧 HUD 遮挡安全边距（屏幕像素，非负有限值生效），并在节点位于场景树内时重新夹取边界。 |
| 方法 | `void SetInputBlocked(bool blocked)` | 设置是否阻塞所有相机输入（阻塞时立即清除拖拽状态，并在首次进入阻塞时仅清理已失步的键盘平移动作，不干扰其他调用方仍按住的共享输入）。 |
| 方法 | `void SetProbeWindowState(bool mouseInWindow, bool hasMouseMovedInViewport)` | 确定性注入窗口指针状态（供无头或自动化集成测试在不移动系统光标的前提下测试边缘滚动）。 |
| 方法 | `void SetSpeedScales(float panSpeedScale, float zoomSpeedScale)` | 设置平移与缩放速度倍率（夹取至 `[0.5, 2.0]`）。 |
| 方法 | `void SmoothMoveAndZoom(Vector2 worldPos, float targetZoom, float durationSeconds)` | 平滑同步平移并缩放至目标世界坐标与缩放倍率。 |
| 方法 | `void SmoothPanToWorld(Vector2 worldPos, float durationSeconds)` | 平滑缓动平移至目标世界坐标（玩家手动平移或拖拽会自动中止）。 |
| 方法 | `void SmoothPanToWorldWithHudCompensation(Vector2 focusWorld, float durationSeconds)` | 平滑缓动运镜，使指定世界坐标落入扣除四侧 HUD 边距后的可见视口中心。 |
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
| 字段 | `static readonly StringName _Notification` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName _UnhandledInput` | — |
| 字段 | `static readonly StringName AdjustZoom` | — |
| 字段 | `static readonly StringName ApplyShake` | — |
| 字段 | `static readonly StringName ApplyShakeOffset` | — |
| 字段 | `static readonly StringName BindWindow` | — |
| 字段 | `static readonly StringName CancelDrag` | — |
| 字段 | `static readonly StringName CancelSmoothPan` | — |
| 字段 | `static readonly StringName CenterAtWorld` | — |
| 字段 | `static readonly StringName CenterAtWorldWithHudCompensation` | — |
| 字段 | `static readonly StringName ClampDeltaSeconds` | — |
| 字段 | `static readonly StringName ClampPosition` | — |
| 字段 | `static readonly StringName ClampPositionWithHudMargins` | — |
| 字段 | `static readonly StringName ClampToBounds` | — |
| 字段 | `static readonly StringName ClearDragState` | — |
| 字段 | `static readonly StringName ClearFollowTarget` | — |
| 字段 | `static readonly StringName ClearHeadlessCoordinateOverride` | — |
| 字段 | `static readonly StringName CombineModifiers` | — |
| 字段 | `static readonly StringName ComputeCursorAnchoredZoomPosition` | — |
| 字段 | `static readonly StringName ComputeEdgePanVector` | — |
| 字段 | `static readonly StringName ComputeHudCompensatedCameraPosition` | — |
| 字段 | `static readonly StringName ComputePostJumpCooldownRemaining` | — |
| 字段 | `static readonly StringName GetCachedActionName` | — |
| 字段 | `static readonly StringName GetEffectiveViewportSize` | — |
| 字段 | `static readonly StringName GetVisibleWorldRect` | — |
| 字段 | `static readonly StringName HandleManualPanFollowCancellation` | — |
| 字段 | `static readonly StringName HandleMouseButton` | — |
| 字段 | `static readonly StringName HandleMouseMotion` | — |
| 字段 | `static readonly StringName IsActiveDragSuppressingEdgePan` | — |
| 字段 | `static readonly StringName IsExternallySuppressed` | — |
| 字段 | `static readonly StringName IsHoveringBlockingGui` | — |
| 字段 | `static readonly StringName IsLiveWindowFocusedWithCursorInside` | — |
| 字段 | `static readonly StringName IsModifierSuppressed` | — |
| 字段 | `static readonly StringName IsPanInputPressed` | — |
| 字段 | `static readonly StringName IsScreenPointInsideWindowRect` | — |
| 字段 | `static readonly StringName OnSmoothPanTweenFinished` | — |
| 字段 | `static readonly StringName OnWindowFocusExited` | — |
| 字段 | `static readonly StringName OnWindowMouseEntered` | — |
| 字段 | `static readonly StringName OnWindowMouseExited` | — |
| 字段 | `static readonly StringName ReadArrowPanDirection` | — |
| 字段 | `static readonly StringName ReadCurrentKeyboardModifiers` | — |
| 字段 | `static readonly StringName ReadEventModifiers` | — |
| 字段 | `static readonly StringName ReconcileStickyDragState` | — |
| 字段 | `static readonly StringName ReleaseStalePanActionIfNeeded` | — |
| 字段 | `static readonly StringName ReleaseStalePanActions` | — |
| 字段 | `static readonly StringName ResolvePanActionPressed` | — |
| 字段 | `static readonly StringName SanitizeMarginPx` | — |
| 字段 | `static readonly StringName SetCameraImmediate` | — |
| 字段 | `static readonly StringName SetFollowTarget` | — |
| 字段 | `static readonly StringName SetHudMargins` | — |
| 字段 | `static readonly StringName SetInputBlocked` | — |
| 字段 | `static readonly StringName SetProbeWindowState` | — |
| 字段 | `static readonly StringName SetSpeedScales` | — |
| 字段 | `static readonly StringName ShouldConsumeRightDragRelease` | — |
| 字段 | `static readonly StringName ShouldHandleActiveDragMotionInInput` | — |
| 字段 | `static readonly StringName ShouldIgnoreWheelInput` | — |
| 字段 | `static readonly StringName ShouldSuppressEdgePan` | — |
| 字段 | `static readonly StringName ShouldSuppressKeyboardPan` | — |
| 字段 | `static readonly StringName ShouldSuppressSmoothZoom` | — |
| 字段 | `static readonly StringName SmoothMoveAndZoom` | — |
| 字段 | `static readonly StringName SmoothPanToWorld` | — |
| 字段 | `static readonly StringName SmoothPanToWorldWithHudCompensation` | — |
| 字段 | `static readonly StringName StepExponentialZoom` | — |
| 字段 | `static readonly StringName StepFollowPosition` | — |
| 字段 | `static readonly StringName SyncTargetZoom` | — |
| 字段 | `static readonly StringName TrackKeyboardPanActionOrigin` | — |
| 字段 | `static readonly StringName TrackKeyboardPanActionOriginFor` | — |
| 字段 | `static readonly StringName TriggerEdgePanCooldown` | — |
| 字段 | `static readonly StringName UnbindWindow` | — |
| 字段 | `static readonly StringName UpdateEdgePan` | — |
| 字段 | `static readonly StringName UpdateSmoothZoom` | — |
| 字段 | `static readonly StringName UpdateTargetFollow` | — |
| 字段 | `static readonly StringName UpdateWorldBounds` | — |

### `GodotTopDownCamera2D.PropertyName` {#type-gframework-godot-camera-godottopdowncamera2d-propertyname}

`public class GodotTopDownCamera2D.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _boundWindow` | — |
| 字段 | `static readonly StringName _consumedRightDragReleaseEvent` | — |
| 字段 | `static readonly StringName _edgePanCooldownRemaining` | — |
| 字段 | `static readonly StringName _edgePanEnabled` | — |
| 字段 | `static readonly StringName _edgePanHoldTime` | — |
| 字段 | `static readonly StringName _edgePanSuppressed` | — |
| 字段 | `static readonly StringName _followOffset` | — |
| 字段 | `static readonly StringName _followTargetNode` | — |
| 字段 | `static readonly StringName _hasMouseMovedInViewport` | — |
| 字段 | `static readonly StringName _hasTargetZoom` | — |
| 字段 | `static readonly StringName _inputBlocked` | — |
| 字段 | `static readonly StringName _keyboardTriggeredPanMask` | — |
| 字段 | `static readonly StringName _lastMouseScreen` | — |
| 字段 | `static readonly StringName _middleDragging` | — |
| 字段 | `static readonly StringName _minZoom` | — |
| 字段 | `static readonly StringName _mouseInWindow` | — |
| 字段 | `static readonly StringName _panSpeedScale` | — |
| 字段 | `static readonly StringName _panTween` | — |
| 字段 | `static readonly StringName _rightDownScreen` | — |
| 字段 | `static readonly StringName _rightDragging` | — |
| 字段 | `static readonly StringName _rightPending` | — |
| 字段 | `static readonly StringName _targetZoom` | — |
| 字段 | `static readonly StringName _useCursorAnchorForSmoothZoom` | — |
| 字段 | `static readonly StringName _worldBounds` | — |
| 字段 | `static readonly StringName _zoomAnchorScreenPosition` | — |
| 字段 | `static readonly StringName _zoomSpeedScale` | — |
| 字段 | `static readonly StringName CurrentMinZoom` | — |
| 字段 | `static readonly StringName EdgePanCooldownRemaining` | — |
| 字段 | `static readonly StringName EdgePanEnabled` | — |
| 字段 | `static readonly StringName EdgePanHoldTime` | — |
| 字段 | `static readonly StringName EdgePanSuppressed` | — |
| 字段 | `static readonly StringName FollowTargetNode` | — |
| 字段 | `static readonly StringName HasHeadlessCoordinateOverride` | — |
| 字段 | `static readonly StringName HasSmoothPanTween` | — |
| 字段 | `static readonly StringName IsDragging` | — |
| 字段 | `static readonly StringName IsFollowingTarget` | — |
| 字段 | `static readonly StringName IsInputBlocked` | — |
| 字段 | `static readonly StringName IsMouseInWindow` | — |
| 字段 | `static readonly StringName PanSpeedScale` | — |
| 字段 | `static readonly StringName TargetZoom` | — |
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
| 属性 | `bool CancelFollowOnManualPan { get; set; }` | 获取或设置玩家手动拖拽或键盘平移时是否自动解除目标跟随（默认 `true`）。 |
| 属性 | `bool IgnoreWheelOverGui { get; set; }` | 获取或设置当鼠标悬停在任意可交互 GUI 控件上时是否忽略滚轮缩放（默认 `true`）。 |
| 属性 | `bool SmoothZoomEnabled { get; set; }` | 获取或设置是否启用滚轮平滑指数缩放过渡（默认 `true`；设为 `false` 时立即跳变缩放）。 |
| 属性 | `bool SuppressEdgePanOverGui { get; set; }` | 获取或设置当鼠标悬停在可拦截鼠标的 GUI 控件上时是否抑制边缘滚动（默认 `true`）。 |
| 属性 | `bool SuppressPanWhenTextInputFocused { get; set; }` | 获取或设置当焦点位于 `LineEdit`、`TextEdit` 或 `CodeEdit` 时是否抑制键盘平移（默认 `true`）。 |
| 属性 | `bool ZoomTowardCursor { get; set; }` | 获取或设置滚轮缩放时是否以鼠标光标所在世界坐标为锚点进行缩放（默认 `false` 以保持既有中心缩放行为）。 |
| 属性 | `CameraInputModifiers SuppressDragModifiers { get; set; }` | 获取或设置专门抑制鼠标拖拽平移的修饰键组合（默认 `CameraInputModifiers.None`）。 |
| 属性 | `CameraInputModifiers SuppressInputModifiers { get; set; }` | 获取或设置全局抑制所有相机交互（键盘平移、拖拽与滚轮缩放）的修饰键组合（例如设为 `CameraInputModifiers.Ctrl` 以防止 `Ctrl+方向键` 或 `Ctrl+滚轮` 快捷键误移动相机；默认 `CameraInputModifiers.None`）。 |
| 属性 | `CameraInputModifiers SuppressKeyboardPanModifiers { get; set; }` | 获取或设置专门抑制键盘平移的修饰键组合（默认 `CameraInputModifiers.None`）。 |
| 属性 | `CameraInputModifiers SuppressZoomModifiers { get; set; }` | 获取或设置专门抑制滚轮缩放的修饰键组合（默认 `CameraInputModifiers.None`）。 |
| 属性 | `float AbsoluteMinZoom { get; set; }` | 获取或设置超大世界尺寸时的绝对最小缩放下限（默认 `0.25f`）。 |
| 属性 | `float BoundsPaddingPx { get; set; }` | 获取或设置世界边界外允许相机中心继续越界留白的像素宽度（默认 `140f`）。 |
| 属性 | `float DefaultFrameZoom { get; set; }` | 获取或设置调用 `GodotTopDownCamera2D.FrameMap(Rect2, Vector2, float?)` 时的默认初始缩放倍率（默认 `1.55f`）。 |
| 属性 | `float DefaultMinZoom { get; set; }` | 获取或设置基准地图尺寸下的默认最小缩放倍率（默认 `0.50f`）。 |
| 属性 | `float EdgePanMarginPx { get; set; }` | 获取或设置触发边缘滚动的视口边距厚度（像素，默认 `22f`）。 |
| 属性 | `float EdgePanRampSeconds { get; set; }` | 获取或设置边缘滚动从起步加速到全速的坡道时长（秒，默认 `0.10f`）。 |
| 属性 | `float EdgePanSpeed { get; set; }` | 获取或设置屏幕边缘滚动基准速度（像素/秒，默认 `680f`）。 |
| 属性 | `float FollowDeadzonePx { get; set; }` | 获取或设置目标跟随模式下的世界空间径向死区半径（像素，默认 `4f`），用于滤除微小抖动。 |
| 属性 | `float FollowSmoothSpeed { get; set; }` | 获取或设置目标跟随模式下的平滑指数追踪速率（默认 `10f`；非正数时立即吸附至目标位置）。 |
| 属性 | `float HudMarginBottomPx { get; set; }` | 获取或设置底部常驻 HUD 遮挡边距（屏幕像素，默认 `0f`），用于聚焦偏移补偿与边界夹取扩展。 |
| 属性 | `float HudMarginLeftPx { get; set; }` | 获取或设置左侧常驻 HUD 遮挡边距（屏幕像素，默认 `0f`），用于聚焦偏移补偿与边界夹取扩展。 |
| 属性 | `float HudMarginRightPx { get; set; }` | 获取或设置右侧常驻 HUD 遮挡边距（屏幕像素，默认 `0f`），用于聚焦偏移补偿与边界夹取扩展。 |
| 属性 | `float HudMarginTopPx { get; set; }` | 获取或设置顶部常驻 HUD 遮挡边距（屏幕像素，默认 `0f`），用于聚焦偏移补偿与边界夹取扩展。 |
| 属性 | `float KeyboardPanSpeed { get; set; }` | 获取或设置方向键平移基准速度（像素/秒，默认 `620f`）。 |
| 属性 | `float MaxDeltaSeconds { get; set; }` | 获取或设置 `_Process` 帧增量上限（秒，默认 `0.05f`），防止卡顿或断点恢复时产生相机瞬移。 |
| 属性 | `float MaxZoom { get; set; }` | 获取或设置最大放大倍率（默认 `2.0f`）。 |
| 属性 | `float RightDragThresholdPx { get; set; }` | 获取或设置右键按下后判定为拖拽（而非短按取消）的屏幕像素位移阈值（默认 `6f`）。 |
| 属性 | `float SmoothZoomSpeed { get; set; }` | 获取或设置滚轮平滑指数缩放速率系数（默认 `14f`；遵循 `1 - exp(-speed * dt)`）。 |
| 属性 | `float ZoomScaleReferenceExtentPx { get; set; }` | 获取或设置自适应最小缩放的参考世界跨度（像素，默认 `2048f`）。 |
| 属性 | `float ZoomStep { get; set; }` | 获取或设置单次滚轮步进缩放系数（默认 `0.12f`）。 |
| 属性 | `Func<bool>? PanSuppressPredicate { get; set; }` | 获取或设置可选的外部平移抑制闸门谓词；返回 `true` 时暂停键盘平移、边缘滚动、滚轮缩放与拖拽， 适合接入模态面板、控制台或剧情演出状态。 |
| 属性 | `string? PanDownAction { get; set; }` | 获取或设置可选的可重绑向下平移输入动作名；为空时回退至方向键下。 |
| 属性 | `string? PanLeftAction { get; set; }` | 获取或设置可选的可重绑向左平移输入动作名；为空时回退至方向键左。 |
| 属性 | `string? PanRightAction { get; set; }` | 获取或设置可选的可重绑向右平移输入动作名；为空时回退至方向键右。 |
| 属性 | `string? PanUpAction { get; set; }` | 获取或设置可选的可重绑向上平移输入动作名；为空时回退至方向键上。 |

### `TopDownCameraProbeSnapshot` {#type-gframework-godot-camera-topdowncameraprobesnapshot}

`public readonly struct TopDownCameraProbeSnapshot`

`GodotTopDownCamera2D` 的只读确定性探测快照，供集成测试与诊断面板原子读取相机当前状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TopDownCameraProbeSnapshot(Vector2 Position, float Zoom, float TargetZoom, float CurrentMinZoom, Rect2 WorldBounds, bool IsInputBlocked, bool IsDragging, bool EdgePanEnabled, bool EdgePanSuppressed, float EdgePanHoldTime, float EdgePanCooldownRemaining, bool IsMouseInWindow, bool HasSmoothPanTween, float PanSpeedScale, float ZoomSpeedScale)` | `GodotTopDownCamera2D` 的只读确定性探测快照，供集成测试与诊断面板原子读取相机当前状态。 |
| 属性 | `bool EdgePanEnabled { get; init; }` | 屏幕边缘滚动总开关状态。 |
| 属性 | `bool EdgePanSuppressed { get; init; }` | 屏幕边缘滚动是否被临时抑制。 |
| 属性 | `bool HasSmoothPanTween { get; init; }` | 是否存在正在运行的脚本平滑运镜补间。 |
| 属性 | `bool IsDragging { get; init; }` | 是否正处于中键或右键拖拽态。 |
| 属性 | `bool IsInputBlocked { get; init; }` | 输入是否处于阻塞状态。 |
| 属性 | `bool IsMouseInWindow { get; init; }` | 鼠标指针当前是否位于窗口内。 |
| 属性 | `float CurrentMinZoom { get; init; }` | 当前世界边界对应的自适应最小缩放倍率。 |
| 属性 | `float EdgePanCooldownRemaining { get; init; }` | 跳转聚焦后剩余的边缘滚动冷却时长（秒）。 |
| 属性 | `float EdgePanHoldTime { get; init; }` | 当前边缘滚动连续驻留坡道计时（秒）。 |
| 属性 | `float PanSpeedScale { get; init; }` | 当前平移速度倍率。 |
| 属性 | `float TargetZoom { get; init; }` | 平滑滚轮缩放追踪的目标缩放倍率。 |
| 属性 | `float Zoom { get; init; }` | 当前水平缩放倍率。 |
| 属性 | `float ZoomSpeedScale { get; init; }` | 当前滚轮缩放速度倍率。 |
| 属性 | `Rect2 WorldBounds { get; init; }` | 当前生效的世界边界矩形。 |
| 属性 | `Vector2 Position { get; init; }` | 当前世界坐标位置。 |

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
| 属性 | `Action<string, Type>? OnMissingAsset { get; set; }` | 获取或设置可选缺失资产遥测回调（当后端未命中资源时在缓存锁外触发，参数为资源路径与请求类型）。 |
| 属性 | `Func<string, Type, object?>? MissingAssetPlaceholderFactory { get; set; }` | 获取或设置可选缺失资产占位资源工厂（当后端未命中资源时在缓存锁外触发；若返回兼容目标类型的实例则作为回退资源返回并按负缓存策略缓存）。 |
| 属性 | `int CachedResourceCount { get; }` | 获取当前资源缓存表中的条目数量（含负缓存条目）。 |
| 属性 | `int CachedVariantCount { get; }` | 获取当前派生变体缓存表中的条目数量（含图集单元格切片与负缓存条目）。 |
| 属性 | `long MissingAssetCount { get; }` | 获取自创建以来通过后端探测到的缺失资源累计次数（包含触发占位回退的缺失请求）。 |
| 方法 | `bool Invalidate(string resourcePath)` | 失效指定资源路径对应的全部已缓存资源条目（不限于单一资源类型）。 返回：移除了至少一条缓存记录时返回 `true`。 |
| 方法 | `bool InvalidateMetadata<TKey, TValue>(TKey key)` | 使指定的值类型元数据及未完成的创建操作失效。 返回：是否移除了既有条目。 |
| 方法 | `bool InvalidateVariant<TKey, TValue>(TKey key)` | 失效指定变体键与值类型对应的缓存条目。 返回：成功移除条目时返回 `true`。 |
| 方法 | `bool TryComputeAtlasCellRect(int index, int columns, int cellWidth, int cellHeight, out Rect2 region, int? textureWidth, int? textureHeight)` | 计算规则网格图集单元格对应的像素矩形区域并可选校验底图边界（纯托管静态方法，便于单元测试）。 返回：参数合法且未越界返回 `true`。 |
| 方法 | `bool TryGet<TResource>(string resourcePath, out TResource? resource)` | 尝试懒加载并缓存指定路径与类型的资源。 返回：成功获取到资源时返回 `true`。 |
| 方法 | `bool TryGetAtlasCell(string resPath, int index, int columns, int cellWidth, int cellHeight, out AtlasTexture? texture)` | 从规则网格图集资源中按单元格索引懒加载并缓存 `AtlasTexture` 切片（命中后零重复分配，随源资源路径一起失效）。 返回：图集存在、索引在底图范围内且切片构建成功时返回 `true`。 |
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

封装 Godot `ResourceLoader.LoadThreaded*` 的异步资源加载器，支持按规范化路径单飞去重、进度报告、取消控制与叠加场景（Additive Scene）加载。

> 轮询等待始终保留调用方同步上下文（不使用 `ConfigureAwait(false)`）， 确保主线程调用时 `IGodotThreadedResourceLoaderBackend.GetResource(string)` 与叠加场景节点挂载在 Godot 主线程安全执行。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotThreadedResourceLoader(IGodotThreadedResourceLoaderBackend? backend, Func<TimeSpan, CancellationToken, Task>? delayAsync, TimeSpan? pollInterval)` | 创建线程化资源加载器实例。 |
| 方法 | `Task<Node> LoadSceneAdditiveAsync(string scenePath, Node parent, IProgress<GodotThreadedLoadProgress>? progress, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | 异步加载场景资源并在取消与父节点有效性检查通过后实例化并挂载至父节点（叠加场景加载），不替换当前主场景。 若父节点在等待期间已被释放或 `Node.AddChild(Node, bool, InternalMode)` 抛出异常，则自动释放已实例化节点防止泄漏。 返回：已实例化并添加到 `parent` 下的场景根节点。 |
| 方法 | `Task<TNode> LoadAdditiveAsync<TScene, TNode>(string scenePath, Func<TScene, TNode> instantiate, Action<TNode> attach, IProgress<GodotThreadedLoadProgress>? progress, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | 可测试的通用叠加加载编排：异步加载资源后，仅在未取消时执行实例化与挂载回调。 返回：已实例化并完成挂载的节点。 |
| 方法 | `Task<TResource> LoadAsync<TResource>(string resourcePath, IProgress<GodotThreadedLoadProgress>? progress, string typeHint, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | 异步加载指定路径的 Godot 资源，并在加载过程中上报单调递增的归一化进度； 仅对同一规范化路径且同为 `CacheMode.Reuse`、相同 `typeHint` 与相同 `useSubThreads` 的并发请求执行单飞去重，避免重复调用 `RequestLoad` 与竞争读取； 当并发请求携带不同加载选项或前序加载正处于取消收尾阶段时，会先等待在途加载完成以避免与 Godot 原生按路径索引的线程加载器冲突， 再按调用方选项发起独立加载。 返回：加载完成且类型匹配的资源实例。 |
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

### `DiagnosticSummaryOptions` {#type-gframework-godot-diagnostics-diagnosticsummaryoptions}

`public sealed class DiagnosticSummaryOptions`

配置标准诊断包 `summary.txt` 构建辅助器的附加元数据、峰值摘要与自定义分段内容。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DiagnosticSummaryOptions()` | — |
| 属性 | `GodotEngineGaugePeaksSnapshot? EnginePeaks { get; set; }` | 获取或设置可选的 0.5 秒周期引擎峰值指标快照。 |
| 属性 | `int? ExportIndex { get; set; }` | 获取或设置可选导出序号（大于 0 时输出）。 |
| 属性 | `IReadOnlyDictionary<string, string>? ExtraMetadata { get; set; }` | 获取或设置可选的附加键值对元数据（自动做单行与敏感路径脱敏）。 |
| 属性 | `IReadOnlyDictionary<string, string>? WatermarkCounters { get; set; }` | 获取或设置可选的诊断水印计数器快照字典。 |
| 属性 | `IReadOnlyList<string>? ExtraSections { get; set; }` | 获取或设置可选的附加自定义文本段落（自动做敏感路径与凭据脱敏）。 |
| 属性 | `long? LatestHitchSequence { get; set; }` | 获取或设置可选的最新卡顿单调序列号。 |
| 属性 | `long? TotalHitchCount { get; set; }` | 获取或设置可选的累计检测到的卡顿次数（用于快速概览）。 |
| 属性 | `string? PreviousUncleanSummaryLine { get; set; }` | 获取或设置可选的上一次异常退出会话单行摘要。 |
| 属性 | `string? SessionId { get; set; }` | 获取或设置可选会话标识符。 |

### `EngineGaugePeakTracker` {#type-gframework-godot-diagnostics-enginegaugepeaktracker}

`public sealed class EngineGaugePeakTracker`

纯托管 0.5 秒周期引擎指标峰值追踪器：记录每次周期采样到的渲染/场景/内存高水位峰值， 并可将标准 `peak.*` 指标同步发布到 `IRuntimePerformanceMonitor`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `EngineGaugePeakTracker()` | — |
| 方法 | `GodotEngineGaugePeaksSnapshot CaptureSnapshot()` | 捕获当前各项引擎峰值指标的不可变快照。 返回：引擎峰值指标快照。 |
| 方法 | `void PublishToMonitor(IRuntimePerformanceMonitor monitor)` | 将当前已记录的引擎高水位峰值写入目标 `IRuntimePerformanceMonitor` 指标表。 |
| 方法 | `void RecordManagedMemoryOnly(double managedMemoryBytes, double workingSetBytes)` | 仅记录跨线程安全可得的 .NET 托管堆与进程工作集内存峰值。 |
| 方法 | `void RecordSample(double processMs, double physicsMs, double drawCalls, double primitives, double videoMemBytes, double objects, double nodes, double resources, double orphanNodes, double managedMemoryBytes, double workingSetBytes)` | 记录一次完整的 Godot 引擎与托管内存周期采样并更新各项高水位峰值。 |
| 方法 | `void Reset()` | 清空全部峰值与采样计数。 |

### `GodotDiagnosticEnvironmentCollector` {#type-gframework-godot-diagnostics-godotdiagnosticenvironmentcollector}

`public static class GodotDiagnosticEnvironmentCollector`

Godot 运行环境采集与通用诊断包条目装配辅助器（纯托管格式化逻辑与引擎采集分离，便于单元测试）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GodotEnvironmentSummary CollectCurrent()` | 采集当前 Godot 运行时的脱敏软硬件环境信息（不含用户名或本机绝对路径）。 返回：脱敏环境信息快照。 |
| 方法 | `GodotEnvironmentSummary CollectCurrent(string? appVersionOverride)` | 采集当前 Godot 运行时的脱敏软硬件环境信息，并支持显式覆盖应用版本号（例如读取自定义版本文件或构建元数据）。 返回：脱敏环境信息快照。 |
| 方法 | `IReadOnlyList<DiagnosticBundleEntry> BuildBundleEntries(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, IReadOnlyList<string>? warningLines, IEnumerable<DiagnosticBundleEntry>? extraEntries)` | 将脱敏环境信息、性能快照与告警日志装配为标准诊断包条目集合，支持追加调用方自定义条目。 返回：可直接传入 `IDiagnosticBundleWriter.WriteZip(string, IEnumerable<DiagnosticBundleEntry>)` 的条目列表。 |
| 方法 | `string BuildStandardSummaryDocument(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, DiagnosticSummaryOptions? options)` | 构建标准化的脱敏诊断包 `summary.txt` 正文，自动融合环境信息、性能快照、会话/导出序号、 异常退出提示、0.5 秒周期引擎峰值、卡顿统计、诊断水印计数器及自定义元数据段落。 返回：经过路径与凭据脱敏的多行标准 `summary.txt` 正文。 |
| 方法 | `string FormatSummaryDocument(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot)` | 生成人类可读的脱敏运行环境与性能排查摘要正文。 返回：多行诊断摘要文本。 |
| 方法 | `string FormatWarningsDocument(IReadOnlyList<string>? warningLines)` | 将告警日志行格式化为纯文本日志内容。 返回：合并后的文本内容。 |
| 方法 | `string ResolveApplicationVersion(string? appVersionOverride, string? projectSettingVersion)` | 解析最终应用版本号：优先使用显式覆盖值，其次回退至 Godot 项目配置版本号，最后回退为 `"dev"`（纯托管可测试辅助）。 返回：清洗为单行的有效应用版本号。 |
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
| 属性 | `string ExportBundlesDirectory { get; }` | 获取默认诊断压缩包导出目录（`{RootDirectory}/diagnostic_bundles`）的物理路径。 |
| 属性 | `string PerfLogsDirectory { get; }` | 获取默认性能告警日志目录（`{RootDirectory}/perf_logs`）的物理路径。 |
| 属性 | `string RootDirectory { get; }` | 获取诊断根目录的规范物理路径。 |
| 属性 | `string SessionDirectory { get; }` | 获取当前会话产物目录的物理路径。 |
| 属性 | `string SessionId { get; }` | 获取当前会话标识符。 |
| 方法 | `bool OpenExportFolder(string? outputDirectoryOverride)` | 使用系统文件管理器安全打开诊断导出目录；目标目录不存在时自动创建，协调器已释放或路径无效时返回 `false`。 返回：成功请求系统打开目录返回 `true`；失败或路径非法返回 `false`。 |
| 方法 | `bool RemoveWatermarkCounter(string key)` | 移除指定名称的自定义诊断水印计数器。 返回：成功移除返回 `true`；未注册或键为空白返回 `false`。 |
| 方法 | `bool TryWriteArtifact(string relativeFileName, string content)` | 向当前会话目录安全写入相对文件名的文本产物。 返回：写入成功返回 `true`；已释放或发生 I/O 异常返回 `false`。 |
| 方法 | `bool WriteCrashReport(Exception? exception, string? contextSummary)` | 写入崩溃报告并同步向结构化诊断事件缓冲记录一条 Fatal 事件。 返回：成功落盘返回 `true`；协调器已释放时返回 `false`。 |
| 方法 | `DiagnosticBundleEntry CreateStandardSummaryEntry(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, DiagnosticSummaryOptions? options, GodotPerformanceMonitorNode? monitorNode)` | 构建可直接写入诊断压缩包的标准 `summary.txt` 条目。 返回：路径为 `summary.txt` 的诊断包条目。 |
| 方法 | `DiagnosticEventEntry? RecordEvent(string category, string severity, string message)` | 记录一条自动脱敏的结构化诊断事件。 返回：入队后的事件条目；空白消息返回 `null`。 |
| 方法 | `GodotDiagnosticExportResult ExportBundle(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry> entries, int exportIndex, DateTime generatedUtc, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride)` | 同步将给定诊断条目按体积预算打包写出至 `diagnostic_bundles/`（或自定义输出目录）。 返回：结构化导出结果。 |
| 方法 | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc)` | 一站式同步导出诊断压缩包（支持基于上次已提交水位快照动态构建增量条目）： 自动预留水位、采集引擎日志增量与历史会话、按体积预算写出压缩包并在成功后提交水位游标。 返回：结构化导出结果。 |
| 方法 | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc, Func<long>? hitchSequenceProvider)` | 一站式同步导出诊断压缩包（支持基于上次已提交水位快照动态构建增量条目与外部卡顿单调序列号提供器）： 自动预留水位、采集引擎日志增量与历史会话、按体积预算写出压缩包并在成功后提交水位游标。 返回：结构化导出结果。 |
| 方法 | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, Func<long> hitchSequenceProvider, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc)` | 一站式同步导出诊断压缩包（便捷具名参数重载，接受必填外部卡顿单调序列号提供器）。 返回：结构化导出结果。 |
| 方法 | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc)` | 一站式同步导出诊断压缩包：自动预留单调导出水位、采集引擎日志增量与历史会话、 按体积预算写出压缩包并在成功后内部提交水位游标（无需调用方手动维护序号与偏移量）。 返回：结构化导出结果。 |
| 方法 | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc, Func<long>? hitchSequenceProvider)` | 一站式同步导出诊断压缩包（支持外部自定义卡顿单调序列号提供器）： 自动预留水位、采集引擎日志增量与历史会话，并在写出成功后连同自定义卡顿水位一起原子提交。 返回：结构化导出结果。 |
| 方法 | `IDisposable AttachGlobalCrashHandlers(Action<Exception, string>? onUnhandledException, bool markUnobservedTaskObserved)` | 挂载进程级未捕获异常与未观察任务异常处理器： 自动将异常写入当前会话崩溃报告与结构化事件缓冲，并可在返回的句柄或协调器释放时幂等解绑。 返回：用于主动解除订阅的幂等 `IDisposable` 句柄。 |
| 方法 | `IDisposable RegisterWatermarkCounter(string key, Func<string?> valueProvider)` | 注册一个动态自定义诊断水印计数器（按需在捕获快照或格式化水印覆盖层时求值）； 同名键会覆盖既有注册，返回可用于注销该计数器的幂等 `IDisposable` 句柄。 返回：释放时仅注销本次注册（不误删后续同名覆盖注册）的句柄。 |
| 方法 | `IReadOnlyDictionary<string, string> CaptureWatermarkCountersSnapshot()` | 捕获所有自定义诊断水印计数器的有序只读快照；动态回调在锁外求值，避免死锁并隔离单个回调异常。 返回：按注册顺序排列的键值快照字典。 |
| 方法 | `string BuildStandardSummaryText(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, DiagnosticSummaryOptions? options, GodotPerformanceMonitorNode? monitorNode)` | 使用当前协调器会话标识、异常退出记录、已注册水印计数器与可选性能监控节点峰值/卡顿状态， 构建标准化的脱敏诊断包 `summary.txt` 正文。 返回：标准脱敏 `summary.txt` 文本。 |
| 方法 | `string FormatWatermarkCounters(string separator, string keyValueSeparator)` | 将当前全部自定义诊断水印计数器格式化为适合诊断水印浮层（如 `GodotFpsOverlay.ExtraLinesProvider`）展示的文本。 返回：格式化后的文本；无计数器时返回空字符串。 |
| 方法 | `string? FormatPreviousUncleanSummaryLine()` | 将检测到的上次异常退出会话格式化为单行摘要文本；无异常会话时返回 `null`。 返回：脱敏后的单行异常退出说明或 `null`。 |
| 方法 | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, CancellationToken cancellationToken)` | 一站式异步导出诊断压缩包（支持基于上次已提交水位快照动态构建增量条目）： 自动预留水位、非阻塞采集引擎日志增量并在后台线程写出预算压缩包，成功后内部提交水位游标。 返回：结构化导出结果任务。 |
| 方法 | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, Func<long>? hitchSequenceProvider, CancellationToken cancellationToken)` | 一站式异步导出诊断压缩包（支持基于上次已提交水位快照动态构建增量条目与外部卡顿单调序列号提供器）： 自动预留水位、非阻塞采集引擎日志增量并在后台线程写出预算压缩包，成功后内部提交水位游标。 返回：结构化导出结果任务。 |
| 方法 | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, Func<long> hitchSequenceProvider, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, CancellationToken cancellationToken)` | 一站式异步导出诊断压缩包（便捷具名参数重载，接受必填外部卡顿单调序列号提供器）。 返回：结构化导出结果任务。 |
| 方法 | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, CancellationToken cancellationToken)` | 一站式异步导出诊断压缩包：自动预留水位、非阻塞刷盘性能日志并采集引擎日志增量、 在后台线程按体积预算写出压缩包，并在成功后自动提交水位游标。 返回：结构化导出结果任务。 |
| 方法 | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, Func<long>? hitchSequenceProvider, CancellationToken cancellationToken)` | 一站式异步导出诊断压缩包（支持外部自定义卡顿单调序列号提供器）。 返回：结构化导出结果任务。 |
| 方法 | `Task<ValueTuple<long, string>> AppendEngineAndRecentSessionEntriesAsync(ICollection<DiagnosticBundleEntry> entries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, long previousLogByteOffset, int maxCurrentLogTailBytes, int maxPreviousLogTailBytes, int maxDeltaLogSliceBytes, int flushTimeoutMs, CancellationToken cancellationToken)` | 非阻塞异步刷盘性能监控节点日志后，采集当前与前一次 Godot 引擎日志及最近历史会话产物。 返回：包含本次读取后的活动引擎日志字节总长与增量切片的结果元组。 |
| 方法 | `void AppendEngineAndRecentSessionEntries(ICollection<DiagnosticBundleEntry> entries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, long previousLogByteOffset, out long currentLogByteLength, out string logDeltaSlice, int maxCurrentLogTailBytes, int maxPreviousLogTailBytes, int maxDeltaLogSliceBytes)` | 采集当前与前一次 Godot 引擎日志尾部、自 `previousLogByteOffset` 之后的增量引擎日志切片， 以及最近历史会话产物与对应性能告警日志，并追加至目标条目列表。 在 Godot 主线程中建议优先调用非阻塞的 `GodotDiagnosticsCoordinator.AppendEngineAndRecentSessionEntriesAsync(ICollection<DiagnosticBundleEntry>, GodotPerformanceMonitorNode, string, long, int, int, int, int, CancellationToken)`。 |
| 方法 | `void ClearWatermarkCounters()` | 清空全部已注册的自定义诊断水印计数器。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void ExportBundleAsync(string fileNamePrefix, Func<IReadOnlyList<DiagnosticBundleEntry>> captureEntries, Action<GodotDiagnosticExportResult> onCompleted, int exportIndex, DateTime generatedUtc, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride)` | 在调用线程（通常为 Godot 主线程）执行只读快照条目构造，随后将 ZIP 压缩落盘移交后台线程池， 并在完成后通过 `Callable.CallDeferred` 回到主线程通知 `onCompleted`。 |
| 方法 | `void MarkCleanShutdown()` | 标记当前会话为正常退出，避免下次启动误判为异常崩溃。 |
| 方法 | `void SetWatermarkCounter(string key, long value)` | 设置一个整数值的自定义诊断水印计数器（按 `CultureInfo.InvariantCulture` 格式化）。 |
| 方法 | `void SetWatermarkCounter(string key, string value)` | 设置一个静态字符串值的自定义诊断水印计数器；同名键会覆盖既有值或动态提供器。 |

### `GodotDiagnosticsRuntime` {#type-gframework-godot-diagnostics-godotdiagnosticsruntime}

`public sealed class GodotDiagnosticsRuntime`

一站式 Godot 运行时诊断装配器： 统一接线 `GodotLog.Provider`（以非拥有适配器保护进程级提供器不被误释放）、 `GodotDiagnosticsCoordinator` 全局未处理异常捕获、可选 `GodotHostLifecycle` 故障转发， 以及支持主题令牌自动解析与优雅降级的 `GodotFailureOverlay`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDiagnosticsRuntime(GodotDiagnosticsRuntimeOptions options, GodotDiagnosticsCoordinator? coordinator, ILoggerFactory? loggerFactory)` | 使用指定选项初始化一站式 Godot 运行时诊断装配器； 传入既有 `coordinator` 或设置 `GodotDiagnosticsRuntimeOptions.RootDirectory` 时同时启用磁盘崩溃落盘， 两者均为空时以无磁盘纯内存模式工作（仍完整接线日志、全局异常捕获、宿主生命周期故障转发与覆盖层）。 |
| 属性 | `bool HasObservedFailure { get; }` | 获取本次运行时是否已观测到至少一次致命故障。 |
| 属性 | `bool IsDisposed { get; }` | 获取运行时是否已释放。 |
| 属性 | `Exception? LastObservedFailure { get; }` | 获取最近一次观测到的致命异常；未发生异常时为 `null`。 |
| 属性 | `GodotDiagnosticsCoordinator? Coordinator { get; }` | 获取关联的跨会话诊断协调器；无磁盘纯内存模式下为 `null`。 |
| 属性 | `GodotFailureOverlay? FailureOverlay { get; }` | 获取当前挂载的致命错误覆盖层；尚未挂载时为 `null`。 |
| 属性 | `ILoggerFactory LoggerFactory { get; }` | 获取已接线完成的标准 `ILoggerFactory`。 |
| 方法 | `GodotFailureOverlay AttachFailureOverlay(Node hostParent, GodotFailureOverlay? overlay)` | 在目标宿主节点下创建或接管 Theme-aware `GodotFailureOverlay` 并自动绑定协调器、文案与主题选项； 若挂载前已观测到致命故障，则立即展示该故障。 返回：已完成接线的 `GodotFailureOverlay` 实例。 |
| 方法 | `IDisposable AttachHostLifecycle(GodotHostLifecycle lifecycle)` | 订阅指定 `GodotHostLifecycle.FailureObserved`，将宿主边界首次致命故障自动接入崩溃落盘、日志与覆盖层展示； 释放返回句柄或本运行时时自动解除订阅。 返回：幂等解绑句柄。 |
| 方法 | `ILogger CreateLogger(string categoryName)` | 创建指定分类名的日志器。 返回：标准日志器实例。 |
| 方法 | `ILogger<T> CreateLogger<T>()` | 创建与指定类型对应的日志器。 返回：标准日志器实例。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void MarkCleanShutdown()` | 显式标记当前诊断会话为正常退出；若已观测到致命故障或运行时已释放则忽略。 |
| 方法 | `void ReportFailure(Exception exception, string? contextSummary)` | 手动向运行时诊断管道上报一条致命异常：写入崩溃报告、输出 Critical 日志、触发观察回调并驱动覆盖层展示。 |

### `GodotDiagnosticsRuntimeOptions` {#type-gframework-godot-diagnostics-godotdiagnosticsruntimeoptions}

`public sealed class GodotDiagnosticsRuntimeOptions`

配置 `GodotDiagnosticsRuntime` 的一站式日志、全局崩溃捕获与致命错误覆盖层接入选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDiagnosticsRuntimeOptions()` | — |
| 属性 | `Action<Exception, string>? OnFailureObserved { get; set; }` | 获取或设置捕获到致命异常时的附加观察回调（其内部异常会被安全隔离）。 |
| 属性 | `Action<GodotLoggerOptions>? ConfigureLogging { get; set; }` | 获取或设置可选的 `GodotLog.Configure(Action<GodotLoggerOptions>)` 配置回调。 |
| 属性 | `Action? QuitHandler { get; set; }` | 获取或设置致命错误覆盖层退出按钮的自定义退出回调。 |
| 属性 | `bool AttachGlobalCrashHandlers { get; set; }` | 获取或设置是否在构造时自动挂载进程级未捕获异常与未观察任务异常处理器（默认 `true`）。 |
| 属性 | `bool AttachGodotLogProvider { get; set; }` | 获取或设置创建内部 `ILoggerFactory` 时是否自动接入 `GodotLog.Provider`（默认 `true`）。 |
| 属性 | `bool IgnoreAlreadyConfiguredLogging { get; set; }` | 获取或设置当 `GodotLog` 已提前完成初始化时是否忽略重复配置异常（默认 `true`）。 |
| 属性 | `bool MarkCleanShutdownOnDispose { get; set; }` | 获取或设置在未观测到致命故障时释放运行时是否自动标记本次会话为正常退出（默认 `true`）。 |
| 属性 | `bool MarkUnobservedTaskObserved { get; set; }` | 获取或设置记录 `TaskScheduler.UnobservedTaskException` 后是否标记已观察（默认 `false`）。 |
| 属性 | `bool SkipEngineLogCollection { get; set; }` | 获取或设置是否跳过采集 Godot 默认 `user://logs` 目录（无头/冒烟模式建议设为 `true`）。 |
| 属性 | `GodotFailureOverlayLabels? OverlayLabels { get; set; }` | 获取或设置致命错误覆盖层使用的本地化文案集合；为空时使用默认英文文案。 |
| 属性 | `GodotThemeTokens? OverlayThemeTokens { get; set; }` | 获取或设置覆盖层显式主题设计令牌；为空时优先读取活动 `Theme` 并按需降级至默认深色令牌。 |
| 属性 | `int MaxEventEntries { get; set; }` | 获取或设置内存结构化诊断事件环形缓冲上限（默认 `256`）。 |
| 属性 | `int MaxExportedRecentSessions { get; set; }` | 获取或设置导出诊断包时附带的最多历史会话数（默认 `2`）。 |
| 属性 | `int MaxRetainedSessions { get; set; }` | 获取或设置磁盘保留的最大历史会话目录数（默认 `5`）。 |
| 属性 | `IReadOnlyList<ILoggerProvider> AdditionalLoggerProviders { get; set; }` | 获取或设置需要一并挂接到内部 `ILoggerFactory` 的附加日志提供器（运行时不接管其生命周期）。 |
| 属性 | `LogLevel MinimumLogLevel { get; set; }` | 获取或设置内部 `ILoggerFactory` 的最低日志级别（默认 `LogLevel.Information`）。 |
| 属性 | `string AppVersion { get; set; }` | 获取或设置当前应用版本号（写入诊断会话元数据）。 |
| 属性 | `string FailureLoggerCategory { get; set; }` | 获取或设置记录致命故障日志时使用的分类名。 |
| 属性 | `string OverlayThemeTokenType { get; set; }` | 获取或设置覆盖层从活动 `Theme` 解析令牌时的类型段名称（默认 `"ThemeTokens"`）。 |
| 属性 | `string? RootDirectory { get; set; }` | 获取或设置可选的诊断根目录路径；非空且未传入既有 `GodotDiagnosticsCoordinator` 时自动创建磁盘会话协调器，为空时以无磁盘纯内存模式运行。 |
| 属性 | `string? SessionId { get; set; }` | 获取或设置可选显式会话标识；为空时自动生成。 |
| 属性 | `StringName? OverlayPanelThemeTypeVariation { get; set; }` | 获取或设置覆盖层主面板的可选主题变体名称。 |

### `GodotEngineGaugePeaksSnapshot` {#type-gframework-godot-diagnostics-godotenginegaugepeakssnapshot}

`public readonly struct GodotEngineGaugePeaksSnapshot`

以 0.5 秒（可配置）周期采样的 Godot 引擎与托管运行时峰值指标只读快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotEngineGaugePeaksSnapshot(long SampleCount, double PeakProcessMs, double PeakPhysicsMs, double PeakDrawCalls, double PeakPrimitives, double PeakVideoMemBytes, double PeakObjects, double PeakNodes, double PeakResources, double PeakOrphanNodes, double PeakManagedMemoryBytes, double PeakWorkingSetBytes)` | 以 0.5 秒（可配置）周期采样的 Godot 引擎与托管运行时峰值指标只读快照。 |
| 属性 | `double PeakDrawCalls { get; init; }` | 观测到的单帧最大 Draw Call 数。 |
| 属性 | `double PeakManagedMemoryBytes { get; init; }` | 观测到的最大 .NET 托管堆内存（字节）。 |
| 属性 | `double PeakNodes { get; init; }` | 观测到的最大场景树节点数。 |
| 属性 | `double PeakObjects { get; init; }` | 观测到的最大 Godot 对象总数。 |
| 属性 | `double PeakOrphanNodes { get; init; }` | 观测到的最大孤儿节点数。 |
| 属性 | `double PeakPhysicsMs { get; init; }` | 观测到的 `time.physics_ms` 峰值（毫秒）。 |
| 属性 | `double PeakPrimitives { get; init; }` | 观测到的单帧最大图元数。 |
| 属性 | `double PeakProcessMs { get; init; }` | 观测到的 `time.process_ms` 峰值（毫秒）。 |
| 属性 | `double PeakResources { get; init; }` | 观测到的最大资源对象数。 |
| 属性 | `double PeakVideoMemBytes { get; init; }` | 观测到的最大显存占用（字节）。 |
| 属性 | `double PeakWorkingSetBytes { get; init; }` | 观测到的最大进程工作集内存（字节）。 |
| 属性 | `long SampleCount { get; init; }` | 累计完成的周期采样次数。 |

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

### `GodotFailureOverlay` {#type-gframework-godot-diagnostics-godotfailureoverlay}

`public class GodotFailureOverlay`

默认致命错误全屏诊断覆盖层（`CanvasLayer`）： 展示脱敏错误摘要与详细堆栈，提供一键复制、导出诊断包、打开导出目录与安全退出操作， 并在 `GodotFailureOverlay._ExitTree()` 中完整解除全部按钮信号订阅，避免原生句柄或委托泄漏。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotFailureOverlay()` | — |
| 属性 | `Action<string>? CopyHandler { get; set; }` | 获取或设置可选的自定义复制文本委托；为空时使用 `DisplayServer.ClipboardSet(string)`。 |
| 属性 | `Action? QuitHandler { get; set; }` | 获取或设置可选的自定义退出委托；为空时调用 `SceneTree.Quit(int)`。 |
| 属性 | `bool IsShowing { get; }` | 获取当前是否正在展示致命错误覆盖层。 |
| 属性 | `Func<bool>? OpenFolderHandler { get; set; }` | 获取或设置可选的自定义打开导出目录委托；为空时优先调用 `GodotFailureOverlay.Coordinator` 打开目录。 |
| 属性 | `Func<GodotDiagnosticExportResult>? ExportHandler { get; set; }` | 获取或设置可选的自定义导出处理委托；为空时优先调用 `GodotFailureOverlay.Coordinator` 导出。 |
| 属性 | `GodotDiagnosticsCoordinator? Coordinator { get; set; }` | 获取或设置可选绑定的诊断协调器；用于默认的诊断导出与打开导出目录操作。 |
| 属性 | `GodotFailureOverlayLabels Labels { get; set; }` | 获取或设置界面可本地化文案集合。 |
| 属性 | `GodotThemeTokens? ThemeTokens { get; set; }` | 获取或设置显式主题设计令牌；为 `null` 时自动从当前窗口或项目 `Theme` 读取令牌， 并在缺失时优雅降级为 `GodotThemeTokens.CreateDefaultDark()`。 |
| 属性 | `string CurrentReportText { get; }` | 获取当前展示的完整脱敏报告文本。 |
| 属性 | `string ThemeTokenType { get; set; }` | 获取或设置从活动 `Theme` 解析自定义令牌时使用的类型段名称（默认 `"ThemeTokens"`）。 |
| 属性 | `StringName? PanelThemeTypeVariation { get; set; }` | 获取或设置可选的主面板主题变体名称；非空且活动 `Theme` 定义了对应 `panel` 样式盒时， 将复用该主题变体而非写入内联样式盒覆写。 |
| 方法 | `GodotThemeTokens ResolveEffectiveThemeTokens(GodotThemeTokens? explicitTokens, GodotThemeTokenReader? themeReader)` | 按优先级解析致命错误覆盖层生效的主题设计令牌（纯托管可测试辅助）： 显式 `explicitTokens` &gt; 活动主题 `themeReader` &gt; 默认深色令牌回退。 返回：合并解析后的生效 `GodotThemeTokens` 实例。 |
| 方法 | `string FormatFailureReport(string? summary, string? details, Exception? exception, string? sessionId)` | 将摘要、附加详情、异常堆栈与可选会话标识拼装为脱敏多行致命错误报告（纯托管可测试辅助）。 返回：可直接用于复制、展示与写入诊断包的脱敏文本。 |
| 方法 | `string FormatSummaryHeadline(string? summary, Exception? exception)` | 规范化致命错误单行摘要标题（纯托管可测试辅助）。 返回：脱敏后的单行摘要标题。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void HideOverlay()` | 隐藏致命错误覆盖层。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void ShowFailure(Exception exception, string? contextSummary)` | 使用指定异常对象展示致命错误覆盖层。 |
| 方法 | `void ShowFailure(string summary, string? details, Exception? exception)` | 展示致命错误覆盖层并填充摘要与脱敏详情。 |

### `GodotFailureOverlay.GodotInternal` {#type-gframework-godot-diagnostics-godotfailureoverlay-godotinternal}

`protected static class GodotFailureOverlay.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotFailureOverlay.MethodName` {#type-gframework-godot-diagnostics-godotfailureoverlay-methodname}

`public class GodotFailureOverlay.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ApplyLabels` | — |
| 字段 | `static readonly StringName ApplyThemeTokens` | — |
| 字段 | `static readonly StringName BindSignals` | — |
| 字段 | `static readonly StringName BuildActionRow` | — |
| 字段 | `static readonly StringName BuildContentColumn` | — |
| 字段 | `static readonly StringName BuildVisualTree` | — |
| 字段 | `static readonly StringName CreateActionButton` | — |
| 字段 | `static readonly StringName HideOverlay` | — |
| 字段 | `static readonly StringName OnCopyPressed` | — |
| 字段 | `static readonly StringName OnExportPressed` | — |
| 字段 | `static readonly StringName OnOpenFolderPressed` | — |
| 字段 | `static readonly StringName OnQuitPressed` | — |
| 字段 | `static readonly StringName RefreshRenderedContent` | — |
| 字段 | `static readonly StringName ResolveActiveTheme` | — |
| 字段 | `static readonly StringName SetButtonText` | — |
| 字段 | `static readonly StringName SetStatusText` | — |
| 字段 | `static readonly StringName UnbindSignals` | — |
| 字段 | `static readonly StringName UpdateActionButtonsVisibility` | — |

### `GodotFailureOverlay.PropertyName` {#type-gframework-godot-diagnostics-godotfailureoverlay-propertyname}

`public class GodotFailureOverlay.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _backdrop` | — |
| 字段 | `static readonly StringName _copyButton` | — |
| 字段 | `static readonly StringName _currentReportText` | — |
| 字段 | `static readonly StringName _currentSummary` | — |
| 字段 | `static readonly StringName _detailsEdit` | — |
| 字段 | `static readonly StringName _exportButton` | — |
| 字段 | `static readonly StringName _openFolderButton` | — |
| 字段 | `static readonly StringName _panel` | — |
| 字段 | `static readonly StringName _panelThemeTypeVariation` | — |
| 字段 | `static readonly StringName _quitButton` | — |
| 字段 | `static readonly StringName _signalsBound` | — |
| 字段 | `static readonly StringName _statusLabel` | — |
| 字段 | `static readonly StringName _subtitleLabel` | — |
| 字段 | `static readonly StringName _summaryLabel` | — |
| 字段 | `static readonly StringName _themeTokenType` | — |
| 字段 | `static readonly StringName _titleLabel` | — |
| 字段 | `static readonly StringName CurrentReportText` | — |
| 字段 | `static readonly StringName IsShowing` | — |
| 字段 | `static readonly StringName PanelThemeTypeVariation` | — |
| 字段 | `static readonly StringName ThemeTokenType` | — |

### `GodotFailureOverlay.SignalName` {#type-gframework-godot-diagnostics-godotfailureoverlay-signalname}

`public class GodotFailureOverlay.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotFailureOverlayLabels` {#type-gframework-godot-diagnostics-godotfailureoverlaylabels}

`public sealed class GodotFailureOverlayLabels`

配置 `GodotFailureOverlay` 的可本地化致命错误界面文案。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotFailureOverlayLabels()` | — |
| 属性 | `string CopiedStatus { get; init; }` | 复制成功后的状态提示文案。 |
| 属性 | `string CopyButton { get; init; }` | 复制错误详情按钮文案。 |
| 属性 | `string ExportButton { get; init; }` | 导出诊断压缩包按钮文案。 |
| 属性 | `string ExportedStatusPrefix { get; init; }` | 导出成功后的状态提示前缀文案。 |
| 属性 | `string ExportFailedStatusPrefix { get; init; }` | 导出失败后的状态提示前缀文案。 |
| 属性 | `string FolderOpenedStatus { get; init; }` | 打开导出目录成功后的状态提示文案。 |
| 属性 | `string FolderOpenFailedStatus { get; init; }` | 打开导出目录失败后的状态提示文案。 |
| 属性 | `string OpenFolderButton { get; init; }` | 打开导出目录按钮文案。 |
| 属性 | `string QuitButton { get; init; }` | 退出程序按钮文案。 |
| 属性 | `string Subtitle { get; init; }` | 引导玩家收集诊断信息或退出的说明文案。 |
| 属性 | `string Title { get; init; }` | 致命错误面板标题文案。 |

### `GodotHitchRecord` {#type-gframework-godot-diagnostics-godothitchrecord}

`public readonly struct GodotHitchRecord`

单次 EMA 检测到的帧卡顿诊断样本，存储于 `GodotPerformanceMonitorNode.Hitches` 环形缓冲区中。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotHitchRecord(long Sequence, DateTime TimestampUtc, double FrameMs, double EmaBaselineMs, double EffectiveThresholdMs, bool IsSevere, int GcGen0Delta, int GcGen1Delta, int GcGen2Delta)` | 单次 EMA 检测到的帧卡顿诊断样本，存储于 `GodotPerformanceMonitorNode.Hitches` 环形缓冲区中。 |
| 属性 | `bool IsSevere { get; init; }` | 是否达到严重卡顿绝对阈值。 |
| 属性 | `DateTime TimestampUtc { get; init; }` | 记录时刻的 UTC 时间。 |
| 属性 | `double EffectiveThresholdMs { get; init; }` | 本次触发的有效阈值（毫秒）。 |
| 属性 | `double EmaBaselineMs { get; init; }` | 评估前的 EMA 基线耗时（毫秒）。 |
| 属性 | `double FrameMs { get; init; }` | 本帧耗时（毫秒）。 |
| 属性 | `int GcGen0Delta { get; init; }` | 本帧 Gen0 GC 次数增量。 |
| 属性 | `int GcGen1Delta { get; init; }` | 本帧 Gen1 GC 次数增量。 |
| 属性 | `int GcGen2Delta { get; init; }` | 本帧 Gen2 GC 次数增量。 |
| 属性 | `long Sequence { get; init; }` | 单调递增卡顿序列号。 |

### `GodotPerformanceMonitorNode` {#type-gframework-godot-diagnostics-godotperformancemonitornode}

`public class GodotPerformanceMonitorNode`

Godot 运行时性能监控适配节点： 驱动 `IRuntimePerformanceMonitor` 帧采样、周期拉取 `Performance` 引擎指标、 自动在窗口失焦时抑制告警，并将告警转发至 `GD.PushWarning(string)` 与可选轮转日志文件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotPerformanceMonitorNode()` | 初始化 Godot 运行时性能监控节点，并生成默认的进程级会话标识符与启动时间戳。 |
| 属性 | `bool EmitGodotWarnings { get; set; }` | 获取或设置是否将告警转发至 `GD.PushWarning(string)`（默认开启）。 |
| 属性 | `bool SuppressOnFocusLoss { get; set; }` | 获取或设置是否在窗口失焦期间自动抑制告警（默认开启）。 |
| 属性 | `bool SuppressOnPause { get; set; }` | 获取或设置在场景树暂停及恢复后宽限帧期间是否自动抑制卡顿与告警（默认开启）。 |
| 属性 | `DateTime ProcessStartUtc { get; }` | 获取当前性能监控节点的启动 UTC 时间戳。 |
| 属性 | `double GaugeSampleIntervalSeconds { get; set; }` | 获取或设置 Godot 引擎指标轮询周期（秒），默认 `0.5` 秒。 |
| 属性 | `EmaHitchDetector HitchDetector { get; }` | 获取内置 EMA 自适应帧卡顿检测器。 |
| 属性 | `EngineGaugePeakTracker EnginePeaks { get; }` | 获取底层 0.5 秒周期引擎峰值追踪器。 |
| 属性 | `Func<PerformanceAlert, RuntimePerformanceSnapshot, string>? AlertFormatter { get; set; }` | 获取或设置可选的自定义告警行格式化器；为空时使用 `RuntimePerformanceMonitor.FormatAlertLine(PerformanceAlert, RuntimePerformanceSnapshot)`。 |
| 属性 | `Func<string>? SessionLogHeaderProvider { get; set; }` | 获取或设置可选的会话日志头信息提供器；首次创建会话日志文件时追加写入于标准会话头之后。 |
| 属性 | `HitchRingBuffer<GodotHitchRecord> Hitches { get; }` | 获取记录检测到的帧卡顿样本的有界环形缓冲区。 |
| 属性 | `int LastGcGen0Delta { get; }` | 获取上一帧观测到的常驻 Gen0 GC 次数增量。 |
| 属性 | `int LastGcGen1Delta { get; }` | 获取上一帧观测到的常驻 Gen1 GC 次数增量。 |
| 属性 | `int LastGcGen2Delta { get; }` | 获取上一帧观测到的常驻 Gen2 GC 次数增量。 |
| 属性 | `int MaxBufferedWarningLines { get; set; }` | 获取或设置内存保留告警行上限（默认 400）。 |
| 属性 | `int MaxRetainedLogFiles { get; set; }` | 获取或设置目录内最多保留的会话日志文件数量（默认 10）。 |
| 属性 | `int PostResumeHitchSuppressionFrames { get; set; }` | 获取或设置窗口重新聚焦或场景取消暂停后抑制卡顿误报的宽限帧数（默认 `2` 帧，范围 `0..60`）。 |
| 属性 | `int StartupWarmupFrames { get; set; }` | 获取或设置节点挂载与配置监控器时自动应用的启动预热帧数（默认 0，范围 0..600）。 |
| 属性 | `IRuntimePerformanceMonitor Monitor { get; set; }` | 获取或设置底层运行时性能监控器。 |
| 属性 | `long LatestHitchSequence { get; }` | 获取最新一条记录的帧卡顿单调递增序列号（可直接透传给 `GodotDiagnosticsCoordinator.ExportBundleWithWatermark(string, IEnumerable<DiagnosticBundleEntry>, GodotPerformanceMonitorNode, string, DiagnosticBundleBudgetOptions, string, DateTime?, Func<long>)`）。 |
| 属性 | `long TotalGcGen0 { get; }` | 获取当前会话累计的常驻 Gen0 GC 次数。 |
| 属性 | `long TotalGcGen1 { get; }` | 获取当前会话累计的常驻 Gen1 GC 次数。 |
| 属性 | `long TotalGcGen2 { get; }` | 获取当前会话累计的常驻 Gen2 GC 次数。 |
| 属性 | `string SessionId { get; set; }` | 获取或设置当前会话标识符（默认按 `yyyyMMdd_HHmmss_<4hex>` 自动生成）； 建议在首次写入告警日志前设置为与 `DiagnosticSessionJournal.SessionId` 一致的值。 |
| 属性 | `string? LogDirectoryPath { get; set; }` | 获取或设置可选的告警日志输出目录（物理路径）；为空时仅写入内存缓冲与引擎警告输出。 |
| 属性 | `string? SessionLogFilePath { get; }` | 获取当前会话告警日志文件的完整物理路径；在首次成功落盘前为 `null`。 |
| 方法 | `GodotEngineGaugePeaksSnapshot CaptureEnginePeaksSnapshot()` | 获取当前累计的 0.5 秒周期引擎峰值指标快照。 返回：引擎峰值快照。 |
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
| 方法 | `void NotifyPauseStateChanged(bool isPaused)` | 显式同步暂停状态变化（同时支持由宿主暂停服务直接调用或由 `SceneTree.Paused` 变化自动触发）， 暂停期间抑制卡顿，恢复后自动重置帧计时基线并触发 2 帧（可配置）卡顿抑制窗口。 |
| 方法 | `void Reset()` | 重置底层性能监控器统计、内存告警缓冲、卡顿缓冲、引擎峰值、常驻 GC 增量计数与本地采样计时状态。 |
| 方法 | `void ResetEnginePeaks()` | 清空当前 0.5 秒周期引擎峰值高水位计数。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SampleEngineGauges()` | 立即从 Godot `Performance` 与 .NET 运行时拉取标准引擎、对象、内存及 0.5 秒周期峰值指标。 |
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
| 字段 | `static readonly StringName ApplyPauseSuppression` | — |
| 字段 | `static readonly StringName ApplyStartupWarmupFramesIfConfigured` | — |
| 字段 | `static readonly StringName AttachAlertSubscription` | — |
| 字段 | `static readonly StringName ClearBufferedWarningLines` | — |
| 字段 | `static readonly StringName DetachAlertSubscription` | — |
| 字段 | `static readonly StringName EnqueueSessionLogLine` | — |
| 字段 | `static readonly StringName EnsureSessionHeaderCapturedOnCallerThread` | — |
| 字段 | `static readonly StringName EvaluateFrameHitch` | — |
| 字段 | `static readonly StringName FlushLogWriter` | — |
| 字段 | `static readonly StringName IsOnMainThread` | — |
| 字段 | `static readonly StringName NotifyPauseStateChanged` | — |
| 字段 | `static readonly StringName PruneOldLogs` | — |
| 字段 | `static readonly StringName ReleaseFocusSuppression` | — |
| 字段 | `static readonly StringName ReleasePauseSuppression` | — |
| 字段 | `static readonly StringName Reset` | — |
| 字段 | `static readonly StringName ResetEnginePeaks` | — |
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
| 字段 | `static readonly StringName _gcDeltaBaselineInitialized` | — |
| 字段 | `static readonly StringName _hasPendingStartupWarmup` | — |
| 字段 | `static readonly StringName _lastGc0Count` | — |
| 字段 | `static readonly StringName _lastGc1Count` | — |
| 字段 | `static readonly StringName _lastGc2Count` | — |
| 字段 | `static readonly StringName _lastGcGen0Delta` | — |
| 字段 | `static readonly StringName _lastGcGen1Delta` | — |
| 字段 | `static readonly StringName _lastGcGen2Delta` | — |
| 字段 | `static readonly StringName _lastProcessTimestamp` | — |
| 字段 | `static readonly StringName _mainThreadId` | — |
| 字段 | `static readonly StringName _pauseSuppressionActive` | — |
| 字段 | `static readonly StringName _postResumeHitchSuppressionFrames` | — |
| 字段 | `static readonly StringName _sceneTreePaused` | — |
| 字段 | `static readonly StringName _sessionHeaderCaptured` | — |
| 字段 | `static readonly StringName _sessionId` | — |
| 字段 | `static readonly StringName _sessionLogFilePath` | — |
| 字段 | `static readonly StringName _startupWarmupFrames` | — |
| 字段 | `static readonly StringName _subscribed` | — |
| 字段 | `static readonly StringName _suppressOnFocusLoss` | — |
| 字段 | `static readonly StringName _suppressOnPause` | — |
| 字段 | `static readonly StringName _totalGcGen0` | — |
| 字段 | `static readonly StringName _totalGcGen1` | — |
| 字段 | `static readonly StringName _totalGcGen2` | — |
| 字段 | `static readonly StringName EmitGodotWarnings` | — |
| 字段 | `static readonly StringName GaugeSampleIntervalSeconds` | — |
| 字段 | `static readonly StringName LastGcGen0Delta` | — |
| 字段 | `static readonly StringName LastGcGen1Delta` | — |
| 字段 | `static readonly StringName LastGcGen2Delta` | — |
| 字段 | `static readonly StringName LatestHitchSequence` | — |
| 字段 | `static readonly StringName LogDirectoryPath` | — |
| 字段 | `static readonly StringName MaxBufferedWarningLines` | — |
| 字段 | `static readonly StringName MaxRetainedLogFiles` | — |
| 字段 | `static readonly StringName PostResumeHitchSuppressionFrames` | — |
| 字段 | `static readonly StringName SessionId` | — |
| 字段 | `static readonly StringName SessionLogFilePath` | — |
| 字段 | `static readonly StringName StartupWarmupFrames` | — |
| 字段 | `static readonly StringName SuppressOnFocusLoss` | — |
| 字段 | `static readonly StringName SuppressOnPause` | — |
| 字段 | `static readonly StringName TotalGcGen0` | — |
| 字段 | `static readonly StringName TotalGcGen1` | — |
| 字段 | `static readonly StringName TotalGcGen2` | — |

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

Godot 节点运行时扩展方法，提供空安全有效性判定、异步就绪等待、子树查询与延迟调用辅助。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsInvalidNode(Node? node)` | 检查节点是否无效： 1. 为 `null`，或者 2. Godot 实例已被释放，或者 3. 已加入删除队列，或者 4. 尚未加入 SceneTree 返回 `true` 表示该节点不可用。 返回：节点不可用时返回 `true`。 |
| 方法 | `bool IsValidNode(Node? node)` | 检查节点是否有效： 1. 非 `null` 2. Godot 实例仍然存在（未被释放） 3. 未加入删除队列 4. 已经加入 SceneTree 返回：节点有效且在场景树中时返回 `true`。 |
| 方法 | `T GetOrCreateNode<T>(Node node, string path)` | 获取指定路径的节点，如果不存在则创建一个新的节点并作为子节点加入。 返回：找到的现有节点或新创建的节点。 |
| 方法 | `T OfType<T>(Node? node)` | 将指定有效节点转换为目标类型 `T`。 返回：转换后的目标类型节点。 |
| 方法 | `Task WaitUntilReadyAsync(Node node, CancellationToken cancellationToken)` | 如果节点尚未完成就绪，则等待 `SignalName.Ready` 信号； 若节点已就绪、已失效、已加入删除队列或在就绪前离开场景树，则立即返回而不永久挂起。 返回：表示异步等待完成的任务。 |
| 方法 | `void DisableInput(Node node)` | 禁用节点所在场景树根视口的 GUI 输入处理。 |
| 方法 | `void EnableInput(Node node)` | 启用节点所在场景树根视口的 GUI 输入处理。 |
| 方法 | `void ForEachChild<T>(Node node, Action<T> action)` | 遍历节点的所有直接子节点，并对指定类型的子节点执行特定操作。 |
| 方法 | `void SafeCallDeferred(Node? node, string method)` | 安全地延迟调用指定方法，确保节点有效后再执行。 |
| 方法 | `void SetInputAsHandled(Node node)` | 将当前节点所属视口的输入事件标记为已处理，防止事件继续传播。 |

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
| 方法 | `IDisposable ToDisposable(Callable callable, GodotObject.ConnectFlags? flags)` | 连接信号到指定的可调用对象并返回可自动断开的 `IDisposable` 句柄（可托管至 `UiSubscriptionScope`）； 若底层 `Connect` 未成功建立新连接则返回无操作句柄，避免释放时误断既有连接。 返回：释放时安全断开本次新建信号连接的句柄。 |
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
| 属性 | `bool PreserveArchitectureSynchronizationContext { get; }` | 指示在 `GodotGameHost.OnHostStartupAsync(IGameDispatcher)` 期间启动的 `Architecture` 是否默认启用 `Architecture.PreserveSynchronizationContext`（默认 `true`）， 使异步初始化与销毁延续始终保持在 Godot 主线程。 |
| 属性 | `bool SyncDefaultThemeFallback { get; }` | 指示在 `GodotGameHost._Ready()` 应用窗口主题时是否同步写入 Godot 默认主题回退字体，默认 `true`。 |
| 属性 | `double ReconcileFocusIntervalSeconds { get; set; }` | 获取或设置定期校正窗口焦点状态的轮询间隔（秒，默认 `0` 表示禁用）。 当运行在无头显示服务器（`DisplayServer.GetName() == "headless"`）下时自动禁用以避免无意义轮询。 |
| 属性 | `GodotHostLifecycle Lifecycle { get; }` | 获取宿主生命周期协调器。 |
| 属性 | `GodotUiInputBridge? UiInputBridge { get; }` | 获取当前挂载在 `GodotGameHost.UiRoot` 下的 `GodotUiInputBridge` 实例；未挂载或已卸载时返回 `null`。 |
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
| 方法 | `TDisposable RegisterOwnedDisposable<TDisposable>(TDisposable disposable)` | 向宿主登记一个受管的 `IDisposable` 实例，在宿主优雅停机或退出场景树时按登记逆序幂等释放； 重复登记同一引用会被忽略，宿主机已停机后登记会立即释放。 返回：原样返回 `disposable` 以便链式赋值。 |
| 方法 | `TNode RegisterOwnedNode<TNode>(TNode node)` | 向宿主登记一个受管的 Godot `Node` 实例，在宿主优雅停机或退出场景树时按登记逆序幂等释放： 仍在场景树中的节点直接调用 `Node.QueueFree()`，未入树的游离节点调用 `GodotObject.Free()`， 防止退出阶段残留游离 `ObjectDB` 实例。 返回：原样返回 `node` 以便链式赋值。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void AddScene(ISceneBehavior scene)` | 继承自基类或接口文档。 |
| 方法 | `void ForceQuit()` | 仅在无法继续运行时跳过确认，仍等待启动、动作与清理。 |
| 方法 | `void ObserveNonFatalUiAction(Action action, string? context, Action<Exception>? onError)` | 在非致命观测边界内执行同步 UI 回调：忽略预期的 `OperationCanceledException`， 捕获其余异常并路由至可选错误回调与 `GodotGameHost.OnNonFatalUiActionFailed(Exception, string)`，不会触发宿主致命退出。 |
| 方法 | `void ObserveNonFatalUiAction(Func<Task> action, string? context, Action<Exception>? onError)` | 在非致命观测边界内派发异步 UI 回调，避免在 UI 事件处理中使用 `async void` 或遗漏未观察任务异常； `OperationCanceledException` 视为预期取消，其余异常通过 `onError` 与 `GodotGameHost.OnNonFatalUiActionFailed(Exception, string)` 记录且不会触发宿主致命退出。 |
| 方法 | `void OnApplicationFocusChanged(bool focused)` | 当应用窗口获得或失去系统焦点时调用（例如联动音频失焦静音、性能告警抑制或自动暂停）。 |
| 方法 | `void OnHostFailure(Exception exception)` | 宿主边界首次观测到未处理异常时的处理钩子；默认记录错误并延后触发优雅退出。 |
| 方法 | `void OnHostProcess(double delta)` | 宿主每帧处理钩子，在 `GodotGameHost.OnPostStartup()` 检查之后调用。 |
| 方法 | `void OnNonFatalUiActionFailed(Exception exception, string? context)` | 当 `GodotGameHost.ObserveNonFatalUiAction(Action, string, Action<Exception>)` 或其异步重载捕获到非致命异常时调用； 默认通过 `GD.PushError(string)` 记录日志，子类可覆写以桥接结构化日志或诊断事件。 |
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
| 字段 | `static readonly StringName ReleaseOwnedNodeSafely` | — |
| 字段 | `static readonly StringName ReleaseOwnedResources` | — |
| 字段 | `static readonly StringName RequestQuit` | — |
| 字段 | `static readonly StringName TryGetSceneMountRoot` | — |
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
| 字段 | `static readonly StringName PreserveArchitectureSynchronizationContext` | — |
| 字段 | `static readonly StringName ReconcileFocusIntervalSeconds` | — |
| 字段 | `static readonly StringName SceneMountRoot` | — |
| 字段 | `static readonly StringName SyncDefaultThemeFallback` | — |
| 字段 | `static readonly StringName UiInputBridge` | — |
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
| 方法 | `IServiceCollection AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, Action<UiRegistry, IServiceProvider> configureRoutes, IUiHost uiRoot, Func<IServiceProvider, ISceneFactory> sceneFactoryProvider, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain, bool skipAnimation, GodotRuntimeOptions? options)` | 使用 DI 回调同时延迟配置 UI 路由与场景工厂，组合宿主运行时、转场、暂停处理器与可选输入桥接。 返回：包含运行时模块的原集合。 |
| 方法 | `IServiceCollection AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, Action<UiRegistry, IServiceProvider> configureRoutes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain, bool skipAnimation, GodotRuntimeOptions? options)` | 使用 DI 回调延迟配置 UI 路由并组合宿主场景、转场、暂停处理器与可选输入桥接； 适用于路由回调需要解析已注册服务而又避免组合根提前捕获容器的场景。 返回：包含运行时模块的原集合。 |
| 方法 | `IServiceCollection AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain, bool skipAnimation, GodotRuntimeOptions? options)` | 注册调度器及统一停止的运行时模块。传入帷幕时启用转场，并自动装配暂停处理器与可选输入桥接。 返回：包含运行时模块的原集合。 |

### `GodotRuntimeOptions` {#type-gframework-godot-host-godotruntimeoptions}

`public sealed class GodotRuntimeOptions`

配置 `GodotRuntimeExtensions` 的运行时桥接选项， 支持声明式开关与定制 `GodotUiInputBridge`、转场暂停锁与场景挂载根玩法暂停绑定， 无需在启动后按节点名称检索或手工胶水接线。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotRuntimeOptions()` | — |
| 属性 | `bool BindSceneMountRootToGameplayPause { get; set; }` | 获取或设置是否在运行时初始化阶段将场景挂载根（`GodotUiRoot.SceneMountRoot` 或 `GodotGameHost` 的 `SceneMountRoot`） 自动绑定到 `PauseGroup.Gameplay`（暂停时设为 `ProcessModeEnum.Disabled`）， 默认值为 `false`。 |
| 属性 | `bool PauseDuringTransition { get; set; }` | 获取或设置是否在场景转场期间自动向 `IPauseStackManager` 申请暂停锁（仅在传入转场帷幕时生效）， 默认值为 `false`。 |
| 属性 | `bool WireUiInputBridge { get; set; }` | 获取或设置是否在运行时初始化阶段自动在 `GodotUiRoot` 下装配 `GodotUiInputBridge`， 默认值为 `true`。 |
| 属性 | `GodotUiInputBridgeOptions UiInputBridge { get; set; }` | 获取或设置自动装配 `GodotUiInputBridge` 时应用的输入桥接配置选项。 |
| 属性 | `PauseGroup TransitionPauseGroup { get; set; }` | 获取或设置启用 `GodotRuntimeOptions.PauseDuringTransition` 时使用的目标暂停组， 默认值为 `PauseGroup.Gameplay`。 |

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

### `IGodotUiInputBridgeAccessor` {#type-gframework-godot-host-igodotuiinputbridgeaccessor}

`public interface IGodotUiInputBridgeAccessor`

为依赖注入消费者提供对运行时自动装配 `GodotUiInputBridge` 的强类型访问， 消除通过硬编码节点名 `"GodotUiInputBridge"` 在场景树中检索桥接节点的需求。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsAttached { get; }` | 获取一个值，指示当前是否已挂载有效的 `GodotUiInputBridge` 实例。 |
| 属性 | `GodotUiInputBridge? Current { get; }` | 获取当前已挂载到宿主的 `GodotUiInputBridge` 实例；未启用自动装配、尚未初始化、无原生宿主或已停机时为 `null`。 |

## `GFramework.Godot.Input` {#ns-gframework-godot-input}

### `ControllerGlyphFamilyChangedEventArgs` {#type-gframework-godot-input-controllerglyphfamilychangedeventargs}

`public sealed class ControllerGlyphFamilyChangedEventArgs`

包含活跃手柄键位提示家族变更前后状态的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ControllerGlyphFamilyChangedEventArgs(ControllerGlyphFamily previousFamily, ControllerGlyphFamily currentFamily, int? deviceIndex, string? deviceName)` | 包含活跃手柄键位提示家族变更前后状态的事件参数。 |
| 属性 | `ControllerGlyphFamily CurrentFamily { get; }` | 获取变更后的手柄键位提示布局家族。 |
| 属性 | `ControllerGlyphFamily PreviousFamily { get; }` | 获取变更前的手柄键位提示布局家族。 |
| 属性 | `int? DeviceIndex { get; }` | 获取关联的手柄设备索引（无关联设备时为 `null`）。 |
| 属性 | `string DeviceName { get; }` | 获取关联的手柄设备名称。 |

### `GodotGamepadGlyphFormatting` {#type-gframework-godot-input-godotgamepadglyphformatting}

`public static class GodotGamepadGlyphFormatting`

提供跨平台手柄（Xbox/Steam Deck、PlayStation、Nintendo）按钮与扳机/摇杆轴的可读键位提示格式化工具， 并支持将通用 `InputBindingDescriptor` 统一格式化为标准或紧凑键帽文案。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ControllerGlyphFamily ToGlyphFamily(GodotControllerFamily controllerFamily)` | 将 `GodotControllerFamily` 转换为对应的 `ControllerGlyphFamily`（Steam Deck 映射为 Xbox ABXY 布局）。 返回：对应的按键提示布局家族。 |
| 方法 | `string FormatBinding(InputBindingDescriptor? binding, ControllerGlyphFamily family, bool compact, string unboundText)` | 将任意 `InputBindingDescriptor`（键盘、鼠标按键、手柄按键或手柄轴）格式化为适合提示展示的键帽/手柄标签。 返回：格式化后的按键提示文本。 |
| 方法 | `string FormatJoyAxis(JoyAxis axis, float direction, ControllerGlyphFamily family)` | 按指定手柄布局家族格式化手柄轴与方向（如 LT/L2/ZL、RT/R2/ZR 与左右摇杆方向）。 返回：可读的手柄轴提示文本。 |
| 方法 | `string FormatJoyButton(JoyButton button, ControllerGlyphFamily family, bool compact, string unboundText)` | 按指定手柄布局家族格式化手柄按键文本（例如 `JoyButton.A` 在 Xbox 下为 `"A"`，PlayStation 下为 `"Cross"`/`"✕"`，Nintendo 下为 `"B"`）。 返回：适合显示在 HUD 或设置界面的手柄按键提示文本。 |

### `GodotGamepadInputHelper` {#type-gframework-godot-input-godotgamepadinputhelper}

`public sealed class GodotGamepadInputHelper`

零分配的 Godot 多手柄（默认 4 槽位）轮询辅助器： 直接按固定设备槽位 `[0, MaxPads)` 查询摇杆、按键与扳机状态， 彻底规避 `Input.GetConnectedJoypads()` 每帧分配原生集合带来的托管 GC 压力， 并内置径向死区/幂曲线整形、45° 八方向量化与双阈值扳机迟滞边沿检测。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotGamepadInputHelper(int maxPads, float stickDeadzone, float stickExponent, float triggerPressThreshold, float triggerReleaseThreshold)` | 使用默认的 Godot 原生 `Input` 后端与可配置参数初始化零分配手柄轮询辅助器。 |
| 属性 | `bool IsLeftTriggerPressed { get; }` | 获取左扳机（LT / L2 / ZL）当前迟滞逻辑按压态。 |
| 属性 | `bool IsRightTriggerPressed { get; }` | 获取右扳机（RT / R2 / ZR）当前迟滞逻辑按压态。 |
| 属性 | `int MaxPads { get; }` | 获取当前配置的固定轮询槽位数量。 |
| 方法 | `bool IsJoyButtonHeld(JoyButton button)` | 零分配扫描 `0..MaxPads-1` 号手柄，判断任意手柄是否正按住指定按钮。 返回：任意槽位按住返回 `true`。 |
| 方法 | `bool IsJoyButtonHeld(JoyButton button, out int activeDevice)` | 零分配扫描 `0..MaxPads-1` 号手柄，判断任意手柄是否正按住指定按钮并输出首个命中槽位。 返回：任意槽位按住返回 `true`。 |
| 方法 | `float ReadStrongestPositiveAxis(JoyAxis axis)` | 零分配扫描 `0..MaxPads-1` 号手柄，读取指定单轴（如扳机轴）的最大正向数值。 返回：所有槽位中的最大非负有限轴值。 |
| 方法 | `TriggerHysteresisResult PollLeftTrigger()` | 轮询左扳机（`JoyAxis.TriggerLeft`）并基于双阈值迟滞状态机返回按压与边沿状态。 返回：本帧左扳机迟滞评估结果。 |
| 方法 | `TriggerHysteresisResult PollRightTrigger()` | 轮询右扳机（`JoyAxis.TriggerRight`）并基于双阈值迟滞状态机返回按压与边沿状态。 返回：本帧右扳机迟滞评估结果。 |
| 方法 | `Vector2 ReadStrongestStick(JoyAxis xAxis, JoyAxis yAxis)` | 零分配扫描 `0..MaxPads-1` 号手柄并经径向死区与幂曲线整形后，返回幅度最大的摇杆向量。 返回：最强有效摇杆向量；所有手柄均在死区内时返回 `Vector2.Zero`。 |
| 方法 | `Vector2 ReadStrongestStick(out int activeDevice, JoyAxis xAxis, JoyAxis yAxis)` | 零分配扫描 `0..MaxPads-1` 号手柄，返回幅度最大的整形摇杆向量及其来源设备槽位索引。 返回：最强有效摇杆向量。 |
| 方法 | `Vector2I ReadStrongestStickOctant(JoyAxis xAxis, JoyAxis yAxis)` | 零分配读取最强摇杆并按 45° 扇区量化为八方向离散网格向量。 返回：离散八方向向量（各分量取值 `-1`、`0` 或 `+1`）。 |
| 方法 | `void ResetTriggerStates()` | 重置左右扳机的迟滞按压状态（适用于切场景、失焦或暂停恢复时清除残留状态）。 |
| 字段 | `const int DefaultMaxPads` | 默认轮询的固定手柄槽位数量（覆盖本地 4 人手柄与 Steam Deck + 外接手柄场景）。 |
| 字段 | `const int MaxSupportedPads` | 允许配置的最大手柄槽位上限。 |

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
| 方法 | `bool TryDeactivateWindowIme()` | 在非无头环境下安全关闭主窗口的系统 IME 激活状态，防止关闭文本输入弹窗或重载存档后残余中文/日文/韩文输入法拦截局内快捷键。 返回：实际向原生显示服务器发出了关闭请求返回 `true`；无头环境下跳过返回 `false`。 |
| 方法 | `bool TryDeactivateWindowIme(int windowId)` | 在非无头环境下安全关闭指定原生窗口的系统 IME 激活状态，兼容多窗口与独立子窗口场景。 返回：实际向原生显示服务器发出了关闭请求返回 `true`；无头环境下跳过返回 `false`。 |
| 方法 | `bool TryGetDigitRowNumber(InputEventKey keyEvent, out int digit)` | 尝试从原生 `InputEventKey` 解析主键区顶部数字行数字（`0..9`）。 返回：属于顶部数字行按键时返回 `true`。 |
| 方法 | `bool TryGetDigitRowNumber(Key keycode, Key physicalKeycode, out int digit, long unicode, Key keyLabel)` | 尝试从主键区顶部数字行键码（`Key.Key0`..`Key.Key9`）或对应 ASCII 数字码点解析数字 `0..9`， 兼容 IME 激活导致逻辑键码退化而物理键码仍有效的情形。 返回：成功解析为顶部数字行按键时返回 `true`。 |
| 方法 | `Key ResolveEffectiveKey(InputEventKey keyEvent)` | 从原生 `InputEventKey` 解析有效键码（兼容 IME 与非拉丁键盘布局）。 返回：解析得到的有效键码。 |
| 方法 | `Key ResolveEffectiveKey(Key keycode, Key physicalKeycode, Key keyLabel)` | 按 `Keycode -> PhysicalKeycode -> KeyLabel` 优先级解析有效键码，解决 IME 开启或非拉丁键盘布局下逻辑键码为 `Key.None` 导致快捷键失灵的问题。 返回：解析得到的有效键码；全部未定义时返回 `Key.None`。 |
| 方法 | `void SanitizeGameplayInputAndFocus(Node? context, IReadOnlyList<StringName>? actionsToRelease)` | 在进入玩法场景、关闭文本弹窗或重载会话时执行统一输入与焦点卫生屏障： 释放残留 GUI 焦点、在非无头环境下主动关闭目标所属窗口的 IME，并可选释放卡住的持续按住动作（如镜头平移或按住显示覆层）。 |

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
| 方法 | `string GetPrimaryLabel(string actionName, InputDeviceKind preferredDevice, ControllerGlyphFamily family, bool compact, string unboundFallback)` | 按目标输入设备族与手柄布局家族获取指定动作的最佳键帽/手柄提示标签（优先匹配同设备族绑定，未命中时回退至首个绑定）， 结果按 `(actionName, preferredDevice, family, compact)` 缓存并在绑定或语言变更时自动失效。 返回：格式化后的按键提示标签。 |
| 方法 | `string GetPrimaryLabel(string actionName, string unboundFallback)` | 获取指定动作主绑定的格式化键帽标签；未绑定时返回 `unboundFallback`。 返回：格式化键帽标签。 |
| 方法 | `string SubstituteActionTokens(string? template, Func<string, string> labelResolver)` | 纯托管动态动作占位符替换辅助方法：单趟扫描模板并将合法的 `%ACTION%`（允许字母、数字、`_`、`.`、`-`） 委托给 `labelResolver` 解析；`%%` 转义为单个 `%`，未闭合或非法片段原样保留。 返回：替换后的字符串；模板为空时返回空字符串。 |
| 方法 | `string SubstituteActionTokens(string? template, InputDeviceKind preferredDevice, ControllerGlyphFamily family, bool compact, string unboundFallback)` | 按指定活跃设备与手柄布局家族，将本地化文案模板中的 `%ACTION%` 动态占位符替换为对应设备的键帽或手柄提示标签。 返回：完成动态按键替换后的最终文案。 |
| 方法 | `string SubstituteActionTokens(string? template, string unboundFallback)` | 将本地化文案模板中的 `%ACTION%` 动态动作占位符替换为当前缓存的主按键标签（支持 `%%` 转义字面百分号）。 返回：完成动态按键替换后的最终文案。 |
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
| 属性 | `ControllerGlyphFamily ActiveControllerFamily { get; }` | 获取当前活跃的手柄键位提示布局家族（Xbox/Steam Deck、PlayStation 或 Nintendo）。 |
| 属性 | `GodotInputDeviceHysteresisTracker DeviceHysteresisTracker { get; }` | 获取内置的迟滞设备与热插拔手柄布局追踪器。 |
| 属性 | `InputDeviceContext CurrentDevice { get; }` | 继承自基类或接口文档。 |
| 属性 | `InputRebindOptions? RebindOptions { get; }` | 获取初始化当前存储时生效的重绑作用域与保留键选项（未配置时为 `null`）。 |
| 方法 | `bool TryGetKey(InputBindingDescriptor? binding, out Key key)` | 尝试从输入绑定描述符提取不含修饰符、未限定左右位置的单键码（同时兼容逻辑键与物理键绑定）。 返回：属于无修饰单键绑定时返回 `true`。 |
| 方法 | `bool TryGetLogicalKey(InputBindingDescriptor? binding, out Key key)` | 仅接受能无损写回单键字段的逻辑键，避免丢失物理键或修饰符。 返回：是否能写回单键字段。 |
| 方法 | `bool TryGetMouseButton(InputBindingDescriptor? binding, out MouseButton button)` | 尝试从输入绑定描述符无损提取 Godot 鼠标按键枚举。 返回：属于合法鼠标按键绑定时返回 `true`。 |
| 方法 | `bool TryGetPhysicalKey(InputBindingDescriptor? binding, out Key key)` | 尝试从输入绑定描述符提取不含修饰符的物理键码。 返回：属于无修饰物理键绑定时返回 `true`。 |
| 方法 | `bool TryGetPhysicalKey(InputBindingDescriptor? binding, out Key key, out KeyLocation location)` | 尝试从输入绑定描述符提取不含修饰符的物理键码及可选左右键位位置。 返回：属于无修饰物理键绑定时返回 `true`。 |
| 方法 | `bool UpdateDeviceFromInputWithHysteresis(InputEvent inputEvent)` | 使用带迟滞滤波的规则（摇杆 `0.35f`、鼠标位移 `144px²`）从原生输入事件更新活跃设备与手柄布局家族， 有效避免摇杆轻微漂移或鼠标微颤导致 UI 图标闪烁。 返回：若触发设备切换或手柄家族变更返回 `true`。 |
| 方法 | `IDisposable AttachJoyConnectionChanged()` | 订阅 Godot `Input.JoyConnectionChanged` 信号以自动跟踪手柄热插拔布局家族，返回释放时自动退订的句柄。 返回：退订句柄。 |
| 方法 | `InputActionBinding GetBindings(string actionName)` | 继承自基类或接口文档。 |
| 方法 | `InputBindingDescriptor LogicalKey(Key key)` | 从旧配置的单个逻辑键构造绑定，不需要初始化引擎。 返回：可传给重绑存储的键盘描述。 |
| 方法 | `InputBindingDescriptor MouseButton(MouseButton button)` | 从 Godot 鼠标按键构造绑定描述符，无需初始化原生引擎。 返回：可传给重绑存储的鼠标按键绑定描述。 |
| 方法 | `InputBindingDescriptor PhysicalKey(Key key, KeyLocation location)` | 从物理键码构造绑定描述符（不依赖当前键盘布局且在 CJK IME 激活时仍可命中），不需要初始化引擎。 返回：可传给重绑存储的物理键盘绑定描述。 |
| 方法 | `InputBindingDraft CreateDraft()` | 基于当前 Godot `InputMap` 状态与默认基线创建一份隔离的输入绑定事务草稿， 提交时一次性同步回底层 `InputMap` 并仅触发一次 `GodotInputBindingStore.BindingsChanged`。 返回：可编辑、提交或回滚的输入绑定草稿。 |
| 方法 | `InputBindingSnapshot ExportSnapshot()` | 继承自基类或接口文档。 |
| 方法 | `InputEventKey? CreatePhysicalFallbackEvent(InputBindingDescriptor binding)` | 为逻辑键盘绑定构造独立的伴生纯物理键 `InputEventKey`（`Keycode = Key.None, PhysicalKeycode = key`）， 便于在自定义 `InputMap` 装配流程中为动作附加 CJK IME 兜底事件；非逻辑键盘绑定返回 `null`。 返回：纯物理键原生事件；不适用时返回 `null`。 |
| 方法 | `InputRebindResult RebindWithConflictSwap(string actionName, InputBindingDescriptor binding, int slotIndex, bool swapIfTaken)` | 在指定绑定槽位（主键槽位 `0` 或次键槽位 `>= 1`）上执行无重复冲突互换重绑， 仅将实际变更的动作同步回底层 Godot `InputMap`。 返回：包含是否实际变更、冲突/互换动作名与前后绑定的重绑结果。 |
| 方法 | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 继承自基类或接口文档。 |
| 方法 | `int EnsurePhysicalKeyFallbacks()` | 当通过 `GodotInputRebindOptions.AppendPhysicalKeyFallbackForLogicalKeys` 启用了物理键兜底模式时， 为作用域内尚未经重绑改写且缺少伴生纯物理键事件的默认逻辑键动作非破坏性地补齐兜底事件（不触发 `GodotInputBindingStore.BindingsChanged`）。 返回：本次实际补齐了伴生纯物理键事件的动作数量；未启用兜底模式或全部动作已齐全时返回 `0`。 |
| 方法 | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides()` | 导出作用域内相对默认基线发生任意槽位变化（包含主绑定与副绑定）的完整绑定列表覆盖表。 返回：动作名称到完整绑定列表的只读字典。 |
| 方法 | `void ApplyAllSlotOverrides(IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> slotOverrides)` | 应用全槽位（主绑定与副绑定）覆盖表并仅将实际变更的动作增量写回底层 Godot `InputMap`。 |
| 方法 | `void ApplyDraft(InputBindingDraft draft)` | 将输入绑定草稿的当前快照原子同步回底层 `InputMap`。 |
| 方法 | `void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | 继承自基类或接口文档。 |
| 方法 | `void ImportSnapshot(InputBindingSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `void MergeSnapshot(InputBindingSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `void NotifyJoyConnectionChanged(long device, bool connected, string? joyName, string? joyGuid)` | 转发手柄热插拔事件以同步已连接手柄的控制器布局家族并在必要时触发 `GodotInputBindingStore.ControllerFamilyChanged`。 |
| 方法 | `void ResetAction(string actionName)` | 继承自基类或接口文档。 |
| 方法 | `void ResetAll()` | 继承自基类或接口文档。 |
| 方法 | `void SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 继承自基类或接口文档。 |
| 方法 | `void UpdateDeviceFromInput(InputEvent inputEvent)` | 使用 Godot 原生输入事件更新当前活跃设备上下文。 |
| 事件 | `event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ControllerFamilyChanged` | 当活跃手柄键位提示布局家族（含热插拔变化）变更时触发。 |
| 事件 | `event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged` | 当经由迟滞追踪器触发的活跃输入设备类型切换时触发。 |
| 事件 | `event EventHandler? BindingsChanged` | 继承自基类或接口文档。 |

### `GodotInputDeviceHysteresisTracker` {#type-gframework-godot-input-godotinputdevicehysteresistracker}

`public sealed class GodotInputDeviceHysteresisTracker`

带迟滞滤波的输入设备与热插拔手柄布局追踪器： 对键鼠鼠标移动施加 `144px²` 阈值、对模拟摇杆/扳机施加 `0.35f` 阈值， 并监听 `Input.JoyConnectionChanged` 维护已连接手柄的 Xbox/Steam Deck、PlayStation 与 Nintendo 键位布局家族。

> 使用可选迟滞阈值配置初始化输入设备与手柄家族追踪器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotInputDeviceHysteresisTracker(GodotInputDeviceSwitchOptions? options)` | 带迟滞滤波的输入设备与热插拔手柄布局追踪器： 对键鼠鼠标移动施加 `144px²` 阈值、对模拟摇杆/扳机施加 `0.35f` 阈值， 并监听 `Input.JoyConnectionChanged` 维护已连接手柄的 Xbox/Steam Deck、PlayStation 与 Nintendo 键位布局家族。 |
| 属性 | `ControllerGlyphFamily ActiveControllerFamily { get; }` | 获取当前活跃的手柄键位布局家族（未识别时默认为 `ControllerGlyphFamily.Xbox`）。 |
| 属性 | `GodotInputDeviceSwitchOptions Options { get; }` | 获取当前配置的设备切换迟滞选项。 |
| 属性 | `InputDeviceContext CurrentDevice { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool ProcessGamepadAxisMotion(int device, float axisValue, string? joyName, string? joyGuid)` | 处理手柄模拟轴移动并应用 `GodotInputDeviceSwitchOptions.GamepadAxisThreshold` 迟滞阈值， 过滤低于阈值的摇杆漂移噪声。 返回：轴幅度达到阈值且引起设备或家族变化时返回 `true`。 |
| 方法 | `bool ProcessGamepadButtonInput(int device, string? joyName, string? joyGuid)` | 处理手柄按键事件，立即切换至手柄模式并更新该设备对应的控制器键位布局家族。 返回：设备类型或布局家族发生变化时返回 `true`。 |
| 方法 | `bool ProcessInputEvent(InputEvent inputEvent)` | 根据 Godot 原生 `InputEvent` 应用迟滞规则更新当前活跃设备与手柄布局家族。 返回：若触发设备切换或布局家族更新返回 `true`。 |
| 方法 | `bool ProcessKeyboardOrMouseButtonInput()` | 处理按键或鼠标按键事件并立即切换至键鼠模式。 返回：若活跃设备类型发生实际切换返回 `true`。 |
| 方法 | `bool ProcessMouseMotion(float relativeX, float relativeY)` | 处理鼠标相对位移并应用 `GodotInputDeviceSwitchOptions.MouseMotionDistanceSquared` 迟滞阈值， 过滤小于阈值的微小桌面震动或传感器漂移。 返回：位移达到阈值并实际切换到键鼠模式时返回 `true`。 |
| 方法 | `bool TryGetConnectedControllerFamily(int device, out ControllerGlyphFamily family)` | 查询指定设备索引已记录的控制器键位布局家族；未连接时返回 `false`。 返回：该设备存在热插拔记录返回 `true`。 |
| 方法 | `IDisposable AttachJoyConnectionChanged()` | 订阅 Godot `Input.JoyConnectionChanged` 信号以自动追踪手柄热插拔，返回释放时自动退订的句柄。 返回：调用 `IDisposable.Dispose()` 即可安全退订的生命周期句柄。 |
| 方法 | `void HandleJoyConnectionChanged(long device, bool connected, string? joyName, string? joyGuid)` | 响应手柄热插拔连接/断开事件，维护已连接手柄的控制器布局家族表并在影响活跃手柄时广播 `GodotInputDeviceHysteresisTracker.ControllerFamilyChanged`。 |
| 事件 | `event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ControllerFamilyChanged` | 当活跃手柄键位布局家族（例如 Xbox 切换为 PlayStation 或热插拔切换）发生变化时触发。 |
| 事件 | `event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged` | 当活跃输入设备类型（例如键鼠与手柄之间）发生切换时触发。 |

### `GodotInputDeviceSwitchOptions` {#type-gframework-godot-input-godotinputdeviceswitchoptions}

`public sealed class GodotInputDeviceSwitchOptions`

配置键鼠与手柄之间的自动设备切换迟滞阈值，防止摇杆轻微漂移或桌面震动引起鼠标微颤导致提示图标来回闪烁。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotInputDeviceSwitchOptions()` | — |
| 属性 | `float GamepadAxisThreshold { get; init; }` | 获取或设置模拟手柄轴触发切换至手柄模式的最小绝对值阈值（范围 `(0, 1]`，默认 `0.35f`）。 |
| 属性 | `float MouseMotionDistanceSquared { get; init; }` | 获取或设置鼠标移动触发切换至键鼠模式的最小位移平方像素值（必须为有限非负数，默认 `144f`）。 |
| 字段 | `const float DefaultGamepadAxisThreshold` | 默认模拟摇杆/扳机触发切换至手柄模式所需的最小绝对值阈值（`0.35f`）。 |
| 字段 | `const float DefaultMouseMotionDistanceSquared` | 默认鼠标移动触发切换至键鼠模式所需的最小单事件位移平方（`144f`，即 `12px`）。 |

### `GodotInputPromptFormatter` {#type-gframework-godot-input-godotinputpromptformatter}

`public sealed class GodotInputPromptFormatter`

Godot 输入提示符格式化器与令牌展开桥接器： 将 Godot `InputMap`、`GodotInputBindingStore`、`IInputBindingStore` 及活跃设备/手柄家族追踪器桥接到无头 `InputPromptTokenExpander`，并将 `InputEventKey`、 `InputEventMouseButton`、`InputEventJoypadButton` 与 `InputEventJoypadMotion` 统一格式化为兼容键盘、Xbox、PlayStation 与 Nintendo 风格的短标签。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotInputPromptFormatter(GodotInputBindingStore bindingStore, InputPromptTokenExpander? expander, bool compact, string unboundText)` | 初始化桥接 `GodotInputBindingStore` 的输入提示符格式化器，自动复用该存储的活跃设备与手柄布局追踪状态， 并消除同时实现 `IInputBindingStore` 与 `IInputDeviceTracker` 带来的单参数构造歧义。 |
| 构造函数 | `GodotInputPromptFormatter(IInputBindingStore bindingStore, IInputDeviceTracker? deviceTracker, InputPromptTokenExpander? expander, bool compact, string unboundText)` | 初始化桥接 `IInputBindingStore` 与活跃设备追踪器的输入提示符格式化器（实时反映运行期改键）。 |
| 构造函数 | `GodotInputPromptFormatter(IInputDeviceTracker? deviceTracker, InputPromptTokenExpander? expander, bool compact, string unboundText)` | 初始化直接读取 Godot 原生 `InputMap` 的输入提示符格式化器。 |
| 属性 | `bool Compact { get; }` | 获取是否默认输出紧凑短标签。 |
| 属性 | `InputPromptTokenExpander Expander { get; }` | 获取关联的无头令牌展开器。 |
| 属性 | `string UnboundText { get; }` | 获取动作未绑定时使用的默认回退文本。 |
| 方法 | `string ExpandPrompt(string? template, InputDeviceContext? deviceContext, ControllerGlyphFamily? family)` | 使用显式 `InputDeviceContext` 与手柄布局家族展开本地化文案模板中的输入提示符占位符； 当显式上下文包含可识别的手柄名称且未显式指定 `family` 时优先依据该上下文推断手柄布局家族。 返回：展开后的展示文本。 |
| 方法 | `string ExpandPrompt(string? template, InputDeviceKind? deviceKind, ControllerGlyphFamily? family)` | 展开本地化文案模板中的所有输入提示符占位符（默认 `{action:<name>}`）为目标设备与手柄风格的短标签。 返回：展开后的展示文本。 |
| 方法 | `string FormatAction(string actionName, InputDeviceKind? deviceKind, ControllerGlyphFamily? family)` | 按目标输入设备与手柄布局家族解析指定动作的统一短标签（优先匹配同设备族绑定，未命中时回退至首个有效绑定）。 返回：动作对应的短标签；不存在有效绑定时返回 `GodotInputPromptFormatter.UnboundText`。 |
| 方法 | `string FormatBinding(InputBindingDescriptor? binding, ControllerGlyphFamily family, bool compact, string unboundText)` | 将框架输入绑定描述（键盘、鼠标按键、手柄按键或手柄轴）格式化为统一短标签， 兼容键盘（含跨平台 `KeyModifierMask.MaskCmdOrCtrl`）及 Xbox/PlayStation/Nintendo 手柄风格。 返回：格式化后的统一短标签。 |
| 方法 | `string FormatInputEvent(InputEvent? inputEvent, ControllerGlyphFamily family, bool compact, string unboundText)` | 将单个 Godot 原生输入事件（`InputEventKey`、`InputEventMouseButton`、 `InputEventJoypadButton` 或 `InputEventJoypadMotion`）格式化为统一短标签。 返回：统一格式化的可读短标签。 |

### `GodotInputRebindOptions` {#type-gframework-godot-input-godotinputrebindoptions}

`public sealed class GodotInputRebindOptions`

Godot 输入绑定存储的重绑作用域、保留键、动作互斥策略与 CJK IME 物理键兜底配置（继承 `InputRebindOptions`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotInputRebindOptions()` | — |
| 属性 | `bool AppendPhysicalKeyFallbackForLogicalKeys { get; init; }` | 获取或设置是否在向 Godot `InputMap` 写入逻辑键盘绑定时自动附加独立的纯物理键兜底事件 （`Keycode = Key.None, PhysicalKeycode = key`，保留原修饰符），并在读取快照时自动折叠该伴生事件以保持单槽位契约。 |

### `GodotKeyFormatting` {#type-gframework-godot-input-godotkeyformatting}

`public static class GodotKeyFormatting`

Godot 键盘按键键帽标签格式化与常用保留/修饰键分类辅助工具。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsModifierKey(Key key)` | 判断指定键码是否为纯修饰键或锁定键（通常不允许单独作为动作主键）。 返回：是修饰键或锁定键时返回 `true`。 |
| 方法 | `bool IsStandardSystemKey(Key key)` | 判断指定键码是否为常见的系统保留键（如未定义、Escape、Meta、锁键、Print/Pause/Menu）。 返回：属于标准系统保留键时返回 `true`。 |
| 方法 | `string FormatKey(Key key, string unboundText)` | 将 Godot 逻辑键码格式化为清晰紧凑的键帽展示文本。 返回：适合展示在设置列表或局内快捷键提示中的键帽标签。 |
| 方法 | `string FormatKeyCombo(Key key, KeyModifierMask modifiers, string unboundText)` | 将键码与修饰键掩码组合格式化为快捷键展示文本（如 `"Ctrl+Shift+S"`）。 返回：格式化后的组合键标签。 |
| 方法 | `string FormatKeyComboCompact(Key key, KeyModifierMask modifiers, string unboundText)` | 将主逻辑键码与修饰键组合格式化为紧凑快捷键标签（如 `"C+S+K"` 或 `"CTRL+SPC"`）。 返回：紧凑组合键标签。 |
| 方法 | `string FormatKeyCompact(Key key, string unboundText)` | 将 Godot 逻辑键码格式化为超紧凑键帽标签（如 `SPC`、`ESC`、`BKSP`、`ENT`），适合固定宽度的图标键帽。 返回：紧凑键帽标签。 |
| 方法 | `string FormatMouseButton(MouseButton button, string unboundText)` | 将 Godot 鼠标按键枚举格式化为紧凑提示标签（如 `LMB`、`RMB`、`MMB`）。 返回：鼠标按键标签。 |
| 方法 | `string FormatMouseButtonCompact(MouseButton button, string unboundText)` | 将 Godot 鼠标按键枚举格式化为超紧凑键帽标签（如 `LMB`、`MW↑`、`MB4`），适合窄徽章或 HUD 提示条。 返回：紧凑鼠标按键标签。 |

### `InputBindingStoreExportExtensions` {#type-gframework-godot-input-inputbindingstoreexportextensions}

`public static class InputBindingStoreExportExtensions`

为 `IInputBindingStore`（包含 `GodotInputBindingStore`）与 `InputBindingSnapshot` 提供确定性、脱敏与零反射（NativeAOT 兼容）的 JSON 导出扩展。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string ExportSanitizedJson(IInputBindingStore store, bool indented, IReadOnlySet<string>? allowedActions)` | 从输入绑定存储导出经过排序、长度截断与控制字符净化的确定性 JSON 文本，适合诊断包与支持工单附带。 返回：脱敏后的 UTF-8 JSON 字符串。 |
| 方法 | `string ExportSanitizedJson(InputBindingSnapshot snapshot, bool indented, IReadOnlySet<string>? allowedActions)` | 将输入绑定快照序列化为经过排序、控制字符净化与上限裁剪的确定性 JSON 文本（零反射，兼容 NativeAOT）。 返回：脱敏后的 JSON 字符串。 |

### `InputDeviceChangedEventArgs` {#type-gframework-godot-input-inputdevicechangedeventargs}

`public sealed class InputDeviceChangedEventArgs`

包含活跃输入设备切换结果的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputDeviceChangedEventArgs(InputDeviceContext device)` | 包含活跃输入设备切换结果的事件参数。 |
| 属性 | `InputDeviceContext Device { get; }` | 获取切换后的活跃输入设备上下文。 |

### `ScopedInputBindingsApplicator` {#type-gframework-godot-input-scopedinputbindingsapplicator}

`public sealed class ScopedInputBindingsApplicator`

受作用域保护的输入绑定应用器： 在向 `IInputBindingStore` 合并快照、应用差量覆盖或批量重置时，先在隔离沙箱中结合目标存储的 `InputRebindOptions` 构造并校验作用域内变更，再以非破坏性方式仅更新作用域内动作， 确保受保护动作（默认保护全部 `ui_*` 动作，如 `ui_accept`、`ui_cancel`） 在任何成功或失败路径下都绝不会被临时重置、篡改或发出瞬态重置事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ScopedInputBindingsApplicator(IInputBindingStore store, ScopedInputBindingsApplicatorOptions? options)` | 使用目标输入绑定存储与可选作用域配置初始化受保护应用器。 |
| 属性 | `IInputBindingStore Store { get; }` | 获取底层输入绑定存储实例。 |
| 方法 | `bool IsActionInScope(string? actionName)` | 判断指定动作名称是否处于当前应用器允许修改的作用域内（非受保护且在白名单内）。 返回：允许修改返回 `true`；受保护或超出白名单返回 `false`。 |
| 方法 | `int ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | 在隔离沙箱中继承底层存储的 `InputRebindOptions`（保留键、单键模式与互斥规则）并先校验覆盖项， 再仅将作用域内变更写回底层存储：受保护动作（如 `ui_accept`）全程不被触碰、不被重置、也不会触发瞬态变更事件； 若任一作用域内绑定无效，将在修改底层存储前抛出异常以保持原子性。 返回：实际纳入作用域应用的合法覆盖数量。 |
| 方法 | `int MergeSnapshot(InputBindingSnapshot snapshot)` | 先校验再合并快照中处于作用域内的动作绑定，跳过受保护动作（如 `ui_accept`）与作用域外动作。 返回：实际纳入合并的动作数量。 |
| 方法 | `int ResetScopedActions()` | 仅重置作用域内的动作绑定（包含移除运行期新增的作用域内临时动作），同时保持所有受保护动作（如 `ui_accept`）原样不变。 返回：已执行重置或清理的作用域内动作数量。 |

### `ScopedInputBindingsApplicatorOptions` {#type-gframework-godot-input-scopedinputbindingsapplicatoroptions}

`public sealed class ScopedInputBindingsApplicatorOptions`

配置 `ScopedInputBindingsApplicator` 的作用域白名单与受保护内置动作策略， 防止游戏级键位合并、覆盖导入或重置操作误覆盖 `ui_accept` 等引擎内置 UI 动作。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ScopedInputBindingsApplicatorOptions()` | — |
| 属性 | `IReadOnlyCollection<string> ProtectedActionPrefixes { get; init; }` | 获取或设置默认受保护的动作名称前缀（默认包含 `"ui_"`，保护 `ui_accept`、`ui_cancel` 等内置动作）。 |
| 属性 | `IReadOnlyCollection<string>? AllowedActions { get; init; }` | 获取或设置允许写入与重置的游戏动作白名单；为 `null` 或空集合时表示除受保护动作外的全部动作均允许。 |
| 属性 | `IReadOnlyCollection<string>? ProtectedActions { get; init; }` | 获取或设置显式受保护的完整动作名称集合（优先级高于 `ScopedInputBindingsApplicatorOptions.AllowedActions`）。 |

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

将 Godot UI 控件（`Label`、`Button`、`RichTextLabel`、`LinkButton` 等） 或任意文本应用目标绑定到本地化键、`LocalizedMessage` 或动态文本/键提供器（`Func<T>`）， 在语言切换（`ILocalizationService.LocaleChanged`）时自动刷新，并在控件离树时挂起、重入场景树时自动恢复订阅并立即刷新。

> 内置控件绑定（`GodotLocalizedControlBinder.BindLabel(Label, string, Func<object[]>)` 等）以弱引用追踪目标控件， 避免已离树并被外部释放或 `QueueFree()` 的控件被长生命周期绑定器强引用滞留； 自定义绑定（`GodotLocalizedControlBinder.BindCustom(object, string, Action<string>, Func<object[]>, Func<bool>)` 与 `GodotLocalizedControlBinder.BindMessage(object, Func<LocalizedMessage>, Action<string>, Func<bool>)`）保留目标键强引用以兼容匿名键对象，并在目标存活谓词返回 `false` 时自动裁剪。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLocalizedControlBinder(ILocalizationService localization)` | 将 Godot UI 控件（`Label`、`Button`、`RichTextLabel`、`LinkButton` 等） 或任意文本应用目标绑定到本地化键、`LocalizedMessage` 或动态文本/键提供器（`Func<T>`）， 在语言切换（`ILocalizationService.LocaleChanged`）时自动刷新，并在控件离树时挂起、重入场景树时自动恢复订阅并立即刷新。 |
| 属性 | `int ActiveBindingCount { get; }` | 获取当前处于活跃状态（存活且未因离树挂起）的绑定条目数量。 |
| 属性 | `int BindingCount { get; }` | 获取当前仍在追踪中的存活绑定条目总数（读取前自动裁剪已释放或已排队销毁的离树控件）。 |
| 方法 | `bool Unbind(object target)` | 解除指定目标对象的本地化绑定并断开其全部生命周期监听。 返回：存在并成功移除时返回 `true`；否则返回 `false`。 |
| 方法 | `int RefreshAll()` | 按注册顺序刷新全部处于活跃状态的存活绑定，跳过离树挂起控件并自动摘除已失效的目标条目。 返回：本次成功刷新文本的活跃绑定数量。 |
| 方法 | `void BindButton(Button button, Func<LocalizedMessage> messageProvider)` | 将 `Button` 绑定到结构化本地化消息，并在离树时挂起、重入树时恢复订阅与立即刷新。 |
| 方法 | `void BindButton(Button button, Func<string> textProvider)` | 将 `Button` 绑定到动态键/文本提供器，并在离树时挂起、重入树时恢复订阅与立即刷新。 |
| 方法 | `void BindButton(Button button, string key, Func<object?[]>? argumentsProvider)` | 将 `Button` 绑定到本地化键，并在离树时挂起、重入树时恢复订阅与立即刷新。 |
| 方法 | `void BindControl(Control control, Func<LocalizedMessage> messageProvider)` | 按具体控件类型将受支持的 Godot 控件（`Label`、`Button`、 `RichTextLabel` 或 `LinkButton`）绑定到结构化本地化消息提供器。 |
| 方法 | `void BindControl(Control control, Func<string> textProvider)` | 按具体控件类型将受支持的 Godot 控件（`Label`、`Button`、 `RichTextLabel` 或 `LinkButton`）绑定到动态键/文本提供器。 |
| 方法 | `void BindControl(Control control, string key, Func<object?[]>? argumentsProvider)` | 按具体控件类型将受支持的 Godot 控件（`Label`、`Button`、 `RichTextLabel` 或 `LinkButton`）绑定到本地化键。 |
| 方法 | `void BindCustom(object target, Func<string> textProvider, Action<string> applyText, Func<bool>? isAlive)` | 将任意目标对象绑定到动态键/文本提供器，并立即应用一次当前文本； 当提供器返回值命中本地化目录键时自动翻译，否则将其视为已格式化动态文本直接写入。 |
| 方法 | `void BindCustom(object target, string key, Action<string> applyText, Func<object?[]>? argumentsProvider, Func<bool>? isAlive)` | 将任意目标对象绑定到指定本地化键与文本写入委托，并立即应用一次当前语言文本。 |
| 方法 | `void BindLabel(Label label, Func<LocalizedMessage> messageProvider)` | 将 `Label` 绑定到结构化本地化消息，并在离树时挂起、重入树时恢复订阅与立即刷新。 |
| 方法 | `void BindLabel(Label label, Func<string> textProvider)` | 将 `Label` 绑定到动态键/文本提供器，并在离树时挂起、重入树时恢复订阅与立即刷新。 |
| 方法 | `void BindLabel(Label label, string key, Func<object?[]>? argumentsProvider)` | 将 `Label` 绑定到本地化键，并在离树时挂起、重入树时恢复订阅与立即刷新。 |
| 方法 | `void BindMessage(object target, Func<LocalizedMessage> messageProvider, Action<string> applyText, Func<bool>? isAlive)` | 将任意目标对象绑定到动态 `LocalizedMessage` 提供器，并立即应用一次当前语言文本。 |
| 方法 | `void BindRichTextLabel(RichTextLabel label, Func<LocalizedMessage> messageProvider)` | 将 `RichTextLabel` 绑定到结构化本地化消息，并在离树时挂起、重入树时恢复订阅与立即刷新。 |
| 方法 | `void BindRichTextLabel(RichTextLabel label, Func<string> textProvider)` | 将 `RichTextLabel` 绑定到动态键/文本提供器，并在离树时挂起、重入树时恢复订阅与立即刷新。 |
| 方法 | `void BindRichTextLabel(RichTextLabel label, string key, Func<object?[]>? argumentsProvider)` | 将 `RichTextLabel` 绑定到本地化键，并在离树时挂起、重入树时恢复订阅与立即刷新。 |
| 方法 | `void Clear()` | 清空所有已注册的控件本地化绑定并取消语言变更订阅。 |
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
| 构造函数 | `GodotPauseHandler(SceneTree tree, ILogger<GodotPauseHandler>? logger)` | 创建 Godot 暂停处理器，并在对应 `SceneTree` 尚未登记主处理器时自动记录弱引用映射以便运行时复用去重。 |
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
| 方法 | `Viewport.Msaa ResolveSafeMsaa(Viewport.Msaa requested, string? renderingMethod, bool isHeadless)` | 根据请求的 MSAA 等级、渲染后端名称与无头模式推导安全回退后的 MSAA 等级（纯托管静态方法，便于单元测试）。 为保持既有兼容契约委托给 `GodotMsaaProbe.ResolveSafeMsaa3D(Msaa, string, bool)`；2D 视口请显式调用 `GodotMsaaProbe.ResolveSafeMsaa2D(Msaa, string, bool)`。 返回：安全可用的 MSAA 等级。 |
| 方法 | `Viewport.Msaa ResolveSafeMsaa2D(Viewport.Msaa requested, string? renderingMethod, bool isHeadless)` | 根据请求的 2D MSAA 等级、渲染后端名称与无头模式推导安全回退后的 2D MSAA 等级（纯托管静态方法，便于单元测试）。 在无头模式或 `gl_compatibility` 后端（不支持 2D MSAA）下统一返回 `Msaa.Disabled`。 返回：安全可用的 2D MSAA 等级。 |
| 方法 | `Viewport.Msaa ResolveSafeMsaa3D(Viewport.Msaa requested, string? renderingMethod, bool isHeadless)` | 根据请求的 3D MSAA 等级、渲染后端名称与无头模式推导安全回退后的 3D MSAA 等级（纯托管静态方法，便于单元测试）。 在 `gl_compatibility` 后端下封顶至 `Msaa.Msaa4X`，在无头模式下返回 `Msaa.Disabled`。 返回：安全可用的 3D MSAA 等级。 |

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
| 方法 | `void StartInstanced2DPrewarm(IEnumerable<GodotShaderPrewarmer.PrewarmInstanced2DEntry> entries, int framesPerMaterial)` | 仅启动一批完整 `PrewarmInstanced2DEntry` 2D 实例化条目的逐帧 GPU 预热。 |
| 方法 | `void StartInstanced2DPrewarm(IEnumerable<Material> materials, int framesPerMaterial)` | 仅启动一批 2D 实例化合批（`MultiMeshInstance2D`）着色器材质的逐帧 GPU 预热。 |
| 方法 | `void StartMesh3DPrewarm(IEnumerable<GodotShaderPrewarmer.PrewarmMesh3DEntry> entries, int framesPerMaterial)` | 仅启动一批完整 `PrewarmMesh3DEntry` 3D 网格材质条目的逐帧 GPU 预热。 |
| 方法 | `void StartMesh3DPrewarm(IEnumerable<Material> materials, int framesPerMaterial)` | 仅启动一批 3D 网格（`MeshInstance3D`）材质的逐帧 GPU 预热。 |
| 方法 | `void StartParticlePrewarm(IEnumerable<Material> processMaterials, int framesPerMaterial)` | 仅启动一批 `GpuParticles2D` 粒子过程材质的逐帧 GPU 预热。 |
| 方法 | `void StartParticlePrewarm(IEnumerable<ShaderPrewarmParticleEntry> particleEntries, int framesPerMaterial)` | 仅启动一批完整 `ShaderPrewarmParticleEntry` 粒子管线条目的逐帧 GPU 预热。 |
| 方法 | `void StartPrewarm(IEnumerable<Material> materials, int framesPerMaterial)` | 启动一批材质的逐帧 GPU 预热。 |
| 方法 | `void StartPrewarm(IEnumerable<Material>? materials, IEnumerable<ShaderPrewarmParticleEntry>? particleEntries, IEnumerable<GodotShaderPrewarmer.PrewarmInstanced2DEntry>? instanced2DEntries, IEnumerable<GodotShaderPrewarmer.PrewarmMesh3DEntry>? mesh3DEntries, int framesPerMaterial)` | 同时启动普通 2D 材质、`GpuParticles2D` 粒子管线、2D 实例化合批材质与 3D 网格材质的逐帧 GPU 预热。 |
| 方法 | `void StartPrewarm(IEnumerable<Material>? materials, IEnumerable<ShaderPrewarmParticleEntry>? particleEntries, int framesPerMaterial)` | 同时启动普通 2D 材质与 `GpuParticles2D` 粒子管线材质的逐帧 GPU 预热。 |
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
| 字段 | `static readonly StringName ApplyCurrentWorkItem` | — |
| 字段 | `static readonly StringName AttachInstanced2DDeferred` | — |
| 字段 | `static readonly StringName AttachMesh3DDeferred` | — |
| 字段 | `static readonly StringName AttachParticlesDeferred` | — |
| 字段 | `static readonly StringName AttachQuadDeferred` | — |
| 字段 | `static readonly StringName CompleteEmptyPrewarm` | — |
| 字段 | `static readonly StringName ComputeTotalPrewarmCount` | — |
| 字段 | `static readonly StringName CreateSingleInstanceMultiMesh2D` | — |
| 字段 | `static readonly StringName DisposeTemporaryInstanced2D` | — |
| 字段 | `static readonly StringName DisposeTemporaryMesh3D` | — |
| 字段 | `static readonly StringName DisposeTemporaryNodes` | — |
| 字段 | `static readonly StringName DisposeTemporaryParticles` | — |
| 字段 | `static readonly StringName DisposeTemporaryQuad` | — |
| 字段 | `static readonly StringName EnsureDefaultInstanced2DMesh` | — |
| 字段 | `static readonly StringName EnsureDefaultMesh3D` | — |
| 字段 | `static readonly StringName EnsurePostDrawSubscribed` | — |
| 字段 | `static readonly StringName EnsureQuadAndApplyMaterial` | — |
| 字段 | `static readonly StringName EvaluateDeferredAttach` | — |
| 字段 | `static readonly StringName HandleFramePostDrawOnMainThread` | — |
| 字段 | `static readonly StringName HideInstanced2D` | — |
| 字段 | `static readonly StringName HideMesh3D` | — |
| 字段 | `static readonly StringName HideParticles` | — |
| 字段 | `static readonly StringName HideQuad` | — |
| 字段 | `static readonly StringName HideTemporaryNodes` | — |
| 字段 | `static readonly StringName IsActivePrewarmHostReady` | — |
| 字段 | `static readonly StringName OnFramePostDraw` | — |
| 字段 | `static readonly StringName ReleaseTemporaryNode` | — |
| 字段 | `static readonly StringName ResetScheduledAttachGenerations` | — |
| 字段 | `static readonly StringName ResolveItemKindForIndex` | — |
| 字段 | `static readonly StringName ShouldProcessDeferredStep` | — |
| 字段 | `static readonly StringName ShouldScheduleQuadAttach` | — |
| 字段 | `static readonly StringName StopPrewarmSubscription` | — |

### `GodotShaderPrewarmer.PrewarmInstanced2DEntry` {#type-gframework-godot-rendering-godotshaderprewarmer-prewarminstanced2dentry}

`public sealed class GodotShaderPrewarmer.PrewarmInstanced2DEntry`

描述一条待预热的 2D 实例化合批（`MultiMeshInstance2D`）着色器材质条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PrewarmInstanced2DEntry(Material Material, Texture2D? Texture, Mesh? Mesh)` | 描述一条待预热的 2D 实例化合批（`MultiMeshInstance2D`）着色器材质条目。 |
| 属性 | `Material Material { get; init; }` | 待编译 `USE_INSTANCING` 变体的 2D 着色器材质。 |
| 属性 | `Mesh? Mesh { get; init; }` | 可选自定义 2D 网格；为空时使用默认 4×4 `QuadMesh`。 |
| 属性 | `Texture2D? Texture { get; init; }` | 可选绑定到 `MultiMeshInstance2D.Texture` 的采样纹理。 |

### `GodotShaderPrewarmer.PrewarmMesh3DEntry` {#type-gframework-godot-rendering-godotshaderprewarmer-prewarmmesh3dentry}

`public sealed class GodotShaderPrewarmer.PrewarmMesh3DEntry`

描述一条待预热的 3D 网格（`MeshInstance3D`）着色器材质条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PrewarmMesh3DEntry(Material Material, Mesh? Mesh)` | 描述一条待预热的 3D 网格（`MeshInstance3D`）着色器材质条目。 |
| 属性 | `Material Material { get; init; }` | 待编译 3D 管线变体的材质（写入 `GeometryInstance3D.MaterialOverride`）。 |
| 属性 | `Mesh? Mesh { get; init; }` | 可选自定义 3D 网格；为空时使用默认 1×1×1 `BoxMesh`。 |

### `GodotShaderPrewarmer.PropertyName` {#type-gframework-godot-rendering-godotshaderprewarmer-propertyname}

`public class GodotShaderPrewarmer.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _currentIndex` | — |
| 字段 | `static readonly StringName _defaultInstanced2DMesh` | — |
| 字段 | `static readonly StringName _defaultMesh3D` | — |
| 字段 | `static readonly StringName _framesOnCurrent` | — |
| 字段 | `static readonly StringName _framesPerMaterial` | — |
| 字段 | `static readonly StringName _generation` | — |
| 字段 | `static readonly StringName _instanced2D` | — |
| 字段 | `static readonly StringName _mesh3DCamera` | — |
| 字段 | `static readonly StringName _mesh3DInstance` | — |
| 字段 | `static readonly StringName _mesh3DViewport` | — |
| 字段 | `static readonly StringName _particles` | — |
| 字段 | `static readonly StringName _postDrawQueued` | — |
| 字段 | `static readonly StringName _quad` | — |
| 字段 | `static readonly StringName _running` | — |
| 字段 | `static readonly StringName _scheduledAttachGeneration` | — |
| 字段 | `static readonly StringName _scheduledInstanced2DAttachGeneration` | — |
| 字段 | `static readonly StringName _scheduledMesh3DAttachGeneration` | — |
| 字段 | `static readonly StringName _scheduledParticleAttachGeneration` | — |
| 字段 | `static readonly StringName _subscribedPostDraw` | — |
| 字段 | `static readonly StringName _totalCount` | — |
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
| 方法 | `void Sync(Control host, SubViewport? viewport, int minPixels, int maxPixels, Viewport.Msaa? requestedMsaa2D, Viewport.Msaa? requestedMsaa3D)` | 按宿主控件的布局大小和所在视口的拉伸比例同步子视口分辨率，并可选按当前渲染后端安全应用 2D/3D MSAA 抗锯齿等级。 |

### `ShaderPrewarmParticleEntry` {#type-gframework-godot-rendering-shaderprewarmparticleentry}

`public sealed class ShaderPrewarmParticleEntry`

描述一条待预热的 `GpuParticles2D` 管线条目（粒子更新着色器材质、可选绘制材质与可选粒子纹理）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ShaderPrewarmParticleEntry(Material ProcessMaterial, Material? CanvasMaterial, Texture2D? Texture)` | 描述一条待预热的 `GpuParticles2D` 管线条目（粒子更新着色器材质、可选绘制材质与可选粒子纹理）。 |
| 属性 | `Material ProcessMaterial { get; init; }` | 用于 `GpuParticles2D.ProcessMaterial` 的粒子过程材质（如 `ParticleProcessMaterial` 或 `ShaderMaterial`）。 |
| 属性 | `Material? CanvasMaterial { get; init; }` | 可选的粒子绘制 `CanvasItem.Material` 着色器材质。 |
| 属性 | `Texture2D? Texture { get; init; }` | 可选的粒子纹理资源。 |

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

纯托管离屏 `SubViewport` 烘焙 4 态 GPU 屏障门控状态机（`Idle -> PendingDraw -> DrawSubmitted -> Ready`）： 提供线程静态 `_Draw()` 重入保护（`DrawScope`）、可注入的 `RenderingServer.ViewportGetUpdateMode(Rid)` 就绪探针、无头渲染回退、4 帧卡死看门狗以及按序列号隔离的 `SubViewportBakeGate.HasReadyTexture` 屏障，避免读取未渲染完成或上一轮过期的离屏纹理。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SubViewportBakeGate(int requiredFrames)` | 初始化子视口烘焙门控。 |
| 构造函数 | `SubViewportBakeGate(int requiredFrames, int stallWatchdogFrames, bool isHeadless, Func<RenderingServer.ViewportUpdateMode>? updateModeProbe)` | 使用完整的看门狗阈值、无头回退与可注入 `ViewportUpdateMode` 探针初始化烘焙门控。 |
| 构造函数 | `SubViewportBakeGate(int requiredFrames, int stallWatchdogFrames, int maxStallRetries, bool isHeadless, Func<RenderingServer.ViewportUpdateMode>? updateModeProbe)` | 使用看门狗阈值、有限重武装重试次数、无头回退与可注入探针初始化烘焙门控。 |
| 属性 | `bool HasReadyTexture { get; }` | 获取当前最新烘焙序列号是否已有就绪纹理可安全读取（仅在 `SubViewportBakeGate.State` 为 `SubViewportBakeState.Ready` 且 `SubViewportBakeGate.ReadySerial` 严格等于当前 `SubViewportBakeGate.BakeSerial` 时为 `true`）。 |
| 属性 | `bool IsHeadless { get; set; }` | 获取或设置是否启用无头渲染回退模式。 |
| 属性 | `bool IsInsideDraw { get; }` | 获取当前线程是否正处于 `DrawScope` 保护的 `_Draw()` 重入临界区内。 |
| 属性 | `bool IsReady { get; }` | 获取本次烘焙是否已渲染足够帧并通过 GPU 屏障进入就绪态。 |
| 属性 | `bool ShouldRenderThisFrame { get; }` | 获取当前帧是否仍需要触发子视口渲染。 |
| 属性 | `bool WasCompletedByWatchdog { get; }` | 获取最近一次就绪是否由看门狗超时兜底完成。 |
| 属性 | `int CompletedCanvasDraws { get; }` | 获取当前烘焙轮次已完成提交的画布绘制次数。 |
| 属性 | `int ExpectedCanvasDraws { get; }` | 获取当前烘焙轮次预期参与绘制的画布总数。 |
| 属性 | `int MaxStallRetries { get; }` | 获取配置的最大看门狗重武装重试次数。 |
| 属性 | `int RemainingFrames { get; }` | 获取当前剩余待烘焙帧数。 |
| 属性 | `int StallFramesElapsed { get; }` | 获取当前已提交烘焙状态连续等待 GPU 完成的帧数。 |
| 属性 | `int StallRetriesUsed { get; }` | 获取当前烘焙轮次已消耗的重武装重试次数。 |
| 属性 | `int StallWatchdogFrames { get; }` | 获取配置的卡死看门狗等待帧数上限。 |
| 属性 | `long BakeSerial { get; }` | 获取最近一次 `SubViewportBakeGate.RequestBake(int?)` 或 `SubViewportBakeGate.BeginBake(int, int?, bool)` 分配的单调递增烘焙序列号。 |
| 属性 | `long ReadySerial { get; }` | 获取最近一次完成就绪的烘焙序列号；尚未就绪或已重置时为 `0`。 |
| 属性 | `long RearmRetryCount { get; }` | 获取累计因卡死看门狗触发重武装重试的次数。 |
| 属性 | `long WatchdogFallbackCount { get; }` | 获取累计触发看门狗超时兜底恢复的次数。 |
| 属性 | `SubViewportBakeState State { get; }` | 获取当前 4 态 GPU 屏障状态。 |
| 属性 | `ulong? DrawSubmittedFrame { get; }` | 获取最近一次提交绘制时记录的进程帧号；未指定帧号时为 `null`。 |
| 方法 | `bool MarkDrawSubmitted()` | 显式通知门控 `_Draw()` 已提交绘制，将状态由 `SubViewportBakeState.PendingDraw` 推进至 `SubViewportBakeState.DrawSubmitted`。 返回：发生有效状态转移时返回 `true`。 |
| 方法 | `bool MarkDrawSubmitted(ulong submittedFrame)` | 显式通知门控 `_Draw()` 已在指定进程帧号提交绘制，激活跨帧就绪守卫并推进至 `SubViewportBakeState.DrawSubmitted`。 返回：发生有效状态转移时返回 `true`。 |
| 方法 | `bool NotifyCanvasDrawn(ulong? currentFrame)` | 通知门控一个画布已完成本轮 `_Draw()` 提交；当计数达到 `SubViewportBakeGate.ExpectedCanvasDraws` 时自动推进至 `SubViewportBakeState.DrawSubmitted`。 返回：本次通知刚好满足全部画布计数并将状态推进至 `SubViewportBakeState.DrawSubmitted` 时返回 `true`。 |
| 方法 | `bool OnFrameRendered()` | 在每次渲染帧推进后调用：推进 4 态 GPU 屏障（`PendingDraw -> DrawSubmitted -> Ready`）、 评估可选 `ViewportUpdateMode` 就绪探针、无头回退与看门狗。 返回：若本帧刚完成烘焙转入 `SubViewportBakeState.Ready` 返回 `true`。 |
| 方法 | `bool PollReadiness(Func<RenderingServer.ViewportUpdateMode>? probeOverride)` | 使用可选探针覆写推进一帧并检测离屏烘焙是否完成 GPU 同步屏障（纯托管可测试核心）。 返回：若本次轮询刚好将门控推进至 `SubViewportBakeState.Ready` 返回 `true`。 |
| 方法 | `bool PollReadiness(Func<RenderingServer.ViewportUpdateMode>? probeOverride, ulong? currentFrame, Action? onRearm)` | 使用可选探针、跨帧守卫帧号与看门狗重武装回调推进一帧并检测离屏烘焙是否完成 GPU 同步屏障（纯托管可测试核心）。 返回：若本次轮询刚好将门控推进至 `SubViewportBakeState.Ready` 返回 `true`。 |
| 方法 | `bool PollViewportReadiness(SubViewport viewport)` | 使用实时 `RenderingServer.ViewportGetUpdateMode(Rid)` 探针、跨帧守卫、有限重武装与自动无头检测 轮询目标 `SubViewport` 的烘焙就绪状态。 返回：若本次轮询刚好进入 `SubViewportBakeState.Ready` 返回 `true`。 |
| 方法 | `bool TryBeginDraw(out SubViewportBakeGate.DrawScope scope)` | 尝试为当前烘焙门控进入 `_Draw()` 重入保护作用域；若已发生重入则返回 `false`。 返回：未发生重入并成功进入返回 `true`。 |
| 方法 | `long BeginBake(int expectedCanvasDraws, int? framesOverride, bool requireCanvasNotification)` | 启动一轮支持多画布绘制计数屏障的子视口烘焙，并返回新分配的单调递增序列号（`SubViewportBakeGate.BakeSerial`）。 返回：为本次烘焙分配的新单调递增序列号。 |
| 方法 | `long RequestBakeWithSerial(int? framesOverride)` | 请求重新烘焙子视口并返回为本次请求分配的单调递增序列号（`SubViewportBakeGate.BakeSerial`）。 返回：为本次烘焙分配的新单调递增序列号。 |
| 方法 | `SubViewportBakeGate.DrawScope EnterDrawScope()` | 进入当前线程的 `_Draw()` 重入保护作用域；若当前线程已在绘制中，返回的 `DrawScope.Entered` 为 `false`。 返回：退出时自动解除保护的零分配作用域令牌。 |
| 方法 | `void ApplyTo(SubViewport viewport)` | 将门控状态直接同步到指定 `SubViewport` 的更新模式（在 `_Draw()` 重入期内自动跳过以防止递归重绘）。 |
| 方法 | `void RequestBake(int? framesOverride)` | 请求重新烘焙子视口：递增序列号使旧纹理失效、清除就绪态并进入 `SubViewportBakeState.PendingDraw`。 |
| 方法 | `void Reset()` | 重置门控回 `SubViewportBakeState.Idle` 状态并清除就绪序列号（保留单调递增的 `SubViewportBakeGate.BakeSerial`）。 |
| 字段 | `const int DefaultStallWatchdogFrames` | 默认卡死看门狗最大等待帧数（`4` 帧）。 |

### `SubViewportBakeGate.DrawScope` {#type-gframework-godot-rendering-subviewportbakegate-drawscope}

`public readonly struct SubViewportBakeGate.DrawScope`

基于线程静态计数器的零分配 `_Draw()` 重入保护作用域令牌。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool Entered { get; }` | 获取本次作用域是否成功进入临界区（为 `false` 表示检测到重入）。 |
| 方法 | `void Dispose()` | 释放当前线程的 `_Draw()` 重入守卫。 |

### `SubViewportBakeState` {#type-gframework-godot-rendering-subviewportbakestate}

`public enum SubViewportBakeState`

离屏 `SubViewport` 烘焙门控的 4 态 GPU 同步屏障状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `DrawSubmitted` | 已提交态：`_Draw()` 已提交绘制，正等待 GPU / `RenderingServer` 完成渲染并自动切回禁用更新。 |
| 字段 | `Idle` | 空闲态：尚未发起烘焙或已重置，不持有有效纹理屏障。 |
| 字段 | `PendingDraw` | 待绘制态：已请求重绘并开启视口更新，等待宿主 `_Draw()` 提交绘制指令。 |
| 字段 | `Ready` | 就绪态：当前序列号对应的烘焙已完成（或由无头/看门狗回退完成），离屏纹理可安全读取。 |

### `ThrottledSubViewportController` {#type-gframework-godot-rendering-throttledsubviewportcontroller}

`public sealed class ThrottledSubViewportController`

纯托管节流 `SubViewport` 刷新控制器：以目标刷新率（如 15/30 Hz）与按需脏标控制子视口重绘频率， 在不可见或暂停时自动停止刷新，并支持闲置/暂停时切换子节点 `Node.ProcessMode` 与进程级活跃子视口计数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ThrottledSubViewportController(double targetFps)` | 以目标刷新率初始化节流子视口控制器。 |
| 构造函数 | `ThrottledSubViewportController(double targetFps, int warmupFrames)` | 以目标刷新率与初始连续预热帧数初始化节流子视口控制器。 |
| 属性 | `bool HasPendingOneShotRefresh { get; }` | 获取是否存在尚未消费的单次穿透暂停刷新请求。 |
| 属性 | `bool IsCountedActive { get; }` | 获取当前控制器是否已计入 `ThrottledSubViewportController.ActiveViewportCount`。 |
| 属性 | `bool IsPaused { get; set; }` | 获取或设置是否暂停子视口刷新（例如所在面板隐藏或窗口失焦时）；设为 `true` 时自动递减活跃子视口计数。 |
| 属性 | `bool ToggleChildrenProcessModeWhenIdle { get; set; }` | 获取或设置在子视口处于闲置非渲染帧或暂停状态时是否自动将子节点 `Node.ProcessMode` 切换为 `ProcessModeEnum.Disabled`（默认 `false`）。 |
| 属性 | `double TargetIntervalSeconds { get; }` | 获取当前目标刷新间隔（秒）。 |
| 属性 | `int ActiveViewportCount { get; }` | 获取当前进程中处于活跃（非暂停且未释放）状态的节流子视口总数。 |
| 属性 | `int WarmupFramesRemaining { get; }` | 获取当前剩余待执行的连续预热帧数。 |
| 属性 | `Node.ProcessModeEnum ActiveChildProcessMode { get; set; }` | 获取或设置子视口处于活跃刷新帧时为子节点恢复的 `ProcessModeEnum`（默认 `ProcessModeEnum.Inherit`）。 |
| 属性 | `Node.ProcessModeEnum? LastAppliedChildProcessMode { get; }` | 获取最近一次应用到子视口子节点的 `ProcessModeEnum`；尚未切换时为 `null`。 |
| 方法 | `bool Step(double deltaSeconds)` | 按帧时间推进节流计时器并返回本帧是否应刷新子视口。 返回：需要刷新时返回 `true`。 |
| 方法 | `bool UpdateViewport(SubViewport viewport, double deltaSeconds)` | 推进一步并同步更新指定 `SubViewport` 的 `SubViewport.RenderTargetUpdateMode`、 活跃子视口计数与可选子节点 `Node.ProcessMode`。 在非渲染帧切换 `UpdateMode.Disabled` 前会通过 `RenderingServer.ViewportGetUpdateMode(Rid)` 校验底层渲染已完成，避免中断尚未被 GPU 消费的 `UpdateMode.Once` 刷新。 返回：本帧触发了刷新返回 `true`。 |
| 方法 | `Node.ProcessModeEnum ResolveChildProcessMode(bool shouldRender, bool isPaused, bool toggleChildrenWhenIdle, Node.ProcessModeEnum activeMode)` | 根据当前帧是否渲染、是否暂停以及子节点处理模式开关计算目标 `ProcessModeEnum`（纯托管静态方法，便于单元测试）。 返回：应当应用到子节点的处理模式。 |
| 方法 | `void Dispose()` | 释放控制器占用的活跃子视口计数。 |
| 方法 | `void MarkDirty()` | 标记内容已变化，强制在下次非暂停帧立即触发一次刷新。 |
| 方法 | `void RequestOneShotRefresh()` | 请求一次单帧刷新快照（即使控制器处于 `ThrottledSubViewportController.IsPaused` 暂停态也会在下一帧触发一次渲染，随后立即恢复暂停静默）。 |
| 方法 | `void RequestWarmup(int frames)` | 追加或重置连续全速预热帧数（适用于尺寸变更或场景切换后确保前若干帧连续渲染稳定布局）。 |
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

### `GodotFadeTransitionCurtain` {#type-gframework-godot-scene-godotfadetransitioncurtain}

`public class GodotFadeTransitionCurtain`

开箱即用的顶层淡入淡出转场幕布（`CanvasLayer` + 全屏 `ColorRect`）： 继承 `GodotSceneTransitionCurtain` 并自动提供输入拦截、可配置颜色/时长/层序、 无障碍减少动态直切以及异常/取消/离树时的自动解锁与清理。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotFadeTransitionCurtain()` | 初始化使用默认黑色、层序 `GodotFadeTransitionCurtain.DefaultOverlayLayer` 与标准时长的淡入淡出转场幕布。 |
| 构造函数 | `GodotFadeTransitionCurtain(Color fadeColor, double closeDurationSeconds, double openDurationSeconds, int overlayLayer, bool useReducedMotion)` | 使用指定的颜色、闭幕/开幕时长、层序与无障碍模式初始化淡入淡出转场幕布。 |
| 属性 | `bool ReducedMotion { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool UseReducedMotion { get; set; }` | 获取或设置是否启用无障碍减少动态模式；启用时直接跳至起止透明度而不播放补间动画。 |
| 属性 | `Color FadeColor { get; set; }` | 获取或设置淡入淡出遮罩的目标颜色（其 Alpha 分量决定满幕时的最大不透明度，默认纯黑）。 |
| 属性 | `ColorRect? BackdropRect { get; }` | 获取内部创建的全屏 `ColorRect` 实例；尚未初始化时返回 `null`。 |
| 属性 | `Control Curtain { get; }` | 继承自基类或接口文档。 |
| 属性 | `double CloseDurationSeconds { get; set; }` | 获取或设置闭幕淡出时长（秒，非有限或负值会被规范化为 `0`）。 |
| 属性 | `double CloseSeconds { get; }` | 继承自基类或接口文档。 |
| 属性 | `double OpenDurationSeconds { get; set; }` | 获取或设置开幕淡入时长（秒，非有限或负值会被规范化为 `0`）。 |
| 属性 | `double OpenSeconds { get; }` | 继承自基类或接口文档。 |
| 属性 | `int OverlayLayer { get; set; }` | 获取或设置幕布所在的 `CanvasLayer.Layer` 层序（夹取至 Godot 合法层序范围）。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SetProgress(float progress)` | 继承自基类或接口文档。 |
| 字段 | `const double DefaultCloseDurationSeconds` | 默认闭幕淡出时长（秒）。 |
| 字段 | `const double DefaultOpenDurationSeconds` | 默认开幕淡入时长（秒）。 |
| 字段 | `const int DefaultOverlayLayer` | 默认转场幕布渲染层序（高于常规 UI 层，低于启动开屏与致命错误覆盖层）。 |

### `GodotFadeTransitionCurtain.GodotInternal` {#type-gframework-godot-scene-godotfadetransitioncurtain-godotinternal}

`protected static class GodotFadeTransitionCurtain.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotFadeTransitionCurtain.MethodName` {#type-gframework-godot-scene-godotfadetransitioncurtain-methodname}

`public class GodotFadeTransitionCurtain.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ComputeBackdropModulate` | — |
| 字段 | `static readonly StringName ComputeEffectiveAlpha` | — |
| 字段 | `static readonly StringName EnsureBackdrop` | — |
| 字段 | `static readonly StringName NormalizeDurationSeconds` | — |
| 字段 | `static readonly StringName NormalizeOverlayLayer` | — |
| 字段 | `static readonly StringName SetProgress` | — |
| 字段 | `static readonly StringName SyncBackdropColor` | — |

### `GodotFadeTransitionCurtain.PropertyName` {#type-gframework-godot-scene-godotfadetransitioncurtain-propertyname}

`public class GodotFadeTransitionCurtain.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _backdrop` | — |
| 字段 | `static readonly StringName _closeDurationSeconds` | — |
| 字段 | `static readonly StringName _currentProgress` | — |
| 字段 | `static readonly StringName _fadeColor` | — |
| 字段 | `static readonly StringName _openDurationSeconds` | — |
| 字段 | `static readonly StringName _overlayLayer` | — |
| 字段 | `static readonly StringName BackdropRect` | — |
| 字段 | `static readonly StringName CloseDurationSeconds` | — |
| 字段 | `static readonly StringName CloseSeconds` | — |
| 字段 | `static readonly StringName Curtain` | — |
| 字段 | `static readonly StringName FadeColor` | — |
| 字段 | `static readonly StringName OpenDurationSeconds` | — |
| 字段 | `static readonly StringName OpenSeconds` | — |
| 字段 | `static readonly StringName OverlayLayer` | — |
| 字段 | `static readonly StringName ReducedMotion` | — |
| 字段 | `static readonly StringName UseReducedMotion` | — |

### `GodotFadeTransitionCurtain.SignalName` {#type-gframework-godot-scene-godotfadetransitioncurtain-signalname}

`public class GodotFadeTransitionCurtain.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotSceneFactory` {#type-gframework-godot-scene-godotscenefactory}

`public sealed class GodotSceneFactory`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSceneFactory(IGodotSceneRegistry registry, ILogger<GodotSceneFactory>? logger)` | — |
| 构造函数 | `GodotSceneFactory(ILogger<GodotSceneFactory>? logger)` | 初始化一个拥有独立默认 `GodotSceneRegistry` 的场景工厂， 适用于仅调用 `GodotSceneFactory.Create<T>(PackedScene, string, Action<TMethod>)` 辅助方法的宿主工厂。 |
| 方法 | `ISceneBehavior Create(string sceneKey)` | 继承自基类或接口文档。 |
| 方法 | `ISceneBehavior Create<TNode>(PackedScene scene, string sceneKey, Action<TNode> bind)` | — |

### `GodotSceneLoadingProgress` {#type-gframework-godot-scene-godotsceneloadingprogress}

`public sealed class GodotSceneLoadingProgress`

表示一次异步场景加载并写入 `GodotSceneRegistry` 的进度快照，实现引擎无关的 `ISceneLoadingProgress` 契约以便加载界面统一展示进度。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSceneLoadingProgress(string SceneKey, string ResourcePath, float Progress, string? Message, bool IsCompleted, GodotThreadedLoadStatus Status)` | 表示一次异步场景加载并写入 `GodotSceneRegistry` 的进度快照，实现引擎无关的 `ISceneLoadingProgress` 契约以便加载界面统一展示进度。 |
| 属性 | `bool IsCompleted { get; init; }` | 仅在场景成功加载并写入注册表后为 `true`。 |
| 属性 | `float Progress { get; init; }` | 归一化加载进度（范围 `[0, 1]`）。 |
| 属性 | `GodotThreadedLoadStatus Status { get; init; }` | 底层线程化资源加载器上报的状态。 |
| 属性 | `string ResourcePath { get; init; }` | 目标 `PackedScene` 的 Godot 资源路径。 |
| 属性 | `string SceneKey { get; init; }` | 正在加载并注册的目标场景路由键。 |
| 属性 | `string? Message { get; init; }` | 当前加载阶段说明。 |

### `GodotSceneRegistry` {#type-gframework-godot-scene-godotsceneregistry}

`public class GodotSceneRegistry`

Godot 场景注册表，使用字符串键保存 `PackedScene` 资源， 并可选关联强类型根节点绑定回调以供 `GodotSceneFactory` 在挂载前校验与注入依赖。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSceneRegistry()` | Godot 场景注册表，使用字符串键保存 `PackedScene` 资源， 并可选关联强类型根节点绑定回调以供 `GodotSceneFactory` 在挂载前校验与注入依赖。 |
| 方法 | `bool Unregister(string key)` | 从注册表中注销指定场景键，并同步清理关联的强类型根节点绑定回调以释放场景与闭包引用。 返回：成功移除注册项时返回 `true`；否则返回 `false`。 |
| 方法 | `GodotSceneRegistry RegisterGodotScene<TNode>(string sceneKey, PackedScene scene, Action<TNode>? bind)` | 注册一个期望根节点类型为 `TNode` 的 Godot 场景资源与可选挂载前绑定回调。 返回：当前注册表实例，支持链式调用。 |
| 方法 | `IRegistry<string, PackedScene> Registry(string key, PackedScene value)` | 继承自基类或接口文档。 |
| 方法 | `Task<GodotSceneRegistry> RegisterGodotSceneAsync(string sceneKey, string resourcePath, GodotThreadedResourceLoader? loader, IProgress<ISceneLoadingProgress>? progress, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | 使用 `GodotThreadedResourceLoader` 异步加载 `PackedScene` 并以无类型方式注册到当前注册表， 同时通过 `ISceneLoadingProgress` 上报单调加载进度；仅在注册完成后发出 `IsCompleted = true` 通知。 返回：当前注册表实例，支持链式调用。 |
| 方法 | `Task<GodotSceneRegistry> RegisterGodotSceneAsync<TNode>(string sceneKey, string resourcePath, GodotThreadedResourceLoader? loader, Action<TNode>? bind, IProgress<ISceneLoadingProgress>? progress, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | 使用 `GodotThreadedResourceLoader` 异步加载 `PackedScene`， 并在加载完成后连同强类型根节点类型与可选挂载前绑定回调一起注册到当前注册表； 仅在注册完成后发出 `IsCompleted = true` 通知，确保监听者在收到完成信号时即可直接通过 `sceneKey` 路由。 返回：当前注册表实例，支持链式调用。 |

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
| 字段 | `static readonly StringName ComputeUnscaledDeltaSeconds` | — |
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
| 属性 | `bool IsSuspendedForModal { get; }` | 获取一个值，指示开屏覆盖层当前是否因 `GodotSplashOverlay.SuspendForModalAsync(Func<Task>, CancellationToken)` 而临时让出层级与输入拦截。 |
| 方法 | `Task PlayAsync(IReadOnlyList<GodotSplashSlide> slides, SplashPlaybackOptions? options, Action? onRevealStarting, CancellationToken cancellationToken)` | 按顺序异步播放指定的开屏幻灯片序列，并在结束后平滑淡出底层遮罩。 返回：完整序列与底色揭幕结束后的异步任务。 |
| 方法 | `Task SuspendForModalAsync(Func<Task> modalAction, CancellationToken cancellationToken)` | 在执行启动前模态交互（例如存档冲突或损坏决策确认框）期间临时挂起开屏遮罩与输入拦截， 防止位于默认 `GodotSplashOverlay.DefaultLayer`（120）的开屏覆盖层遮挡并吞掉模态对话框输入造成死锁； 支持嵌套调用，并在模态任务完成或抛出异常后安全恢复先前的显隐与输入拦截状态。 返回：模态操作完成后的异步任务。 |
| 方法 | `Task<TResult> SuspendForModalAsync<TResult>(Func<Task<TResult>> modalAction, CancellationToken cancellationToken)` | 在执行带返回值的启动前模态交互期间临时挂起开屏遮罩与输入拦截，完成后恢复先前的覆盖状态并返回模态结果。 返回：模态交互返回值。 |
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
| 字段 | `static readonly StringName IsSuspendedForModal` | — |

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

### `TechStackSplashCanvas` {#type-gframework-godot-scene-techstacksplashcanvas}

`public class TechStackSplashCanvas`

通用中立的技术栈启动开屏画布（纯 `Control`，零二进制资产依赖）： 居中绘制主题驱动的 `POWERED BY` 微标与单行 `GODOT × GFramework` 锁排（可选传入引擎/框架纹理图标）， 可直接配合 `GodotSplashOverlay` 与 `GodotSplashSlide` 使用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TechStackSplashCanvas()` | 使用默认 `POWERED BY GODOT × GFramework` 文案与零图标初始化技术栈开屏画布。 |
| 构造函数 | `TechStackSplashCanvas(Texture2D? engineIcon, Texture2D? frameworkIcon, string poweredByText, string engineText, string frameworkText, TechStackSplashOptions? options)` | 使用可选图标、自定义文案与外观配置初始化技术栈开屏画布。 |
| 属性 | `string EngineText { get; }` | 获取左侧引擎名称文案。 |
| 属性 | `string FrameworkText { get; }` | 获取右侧框架名称文案。 |
| 属性 | `string PoweredByText { get; }` | 获取上方微标文案。 |
| 属性 | `TechStackSplashOptions Options { get; }` | 获取当前生效的外观选项。 |
| 方法 | `float ComputeEntranceOffsetY(SplashSlideProgress progress, float scale)` | 计算淡入阶段的轻微三次缓出纵向入场位移（无障碍减少动效或非淡入阶段返回 `0f`，纯托管数学函数）。 返回：垂直偏移像素值。 |
| 方法 | `float ComputeLayoutScale(Vector2 canvasSize)` | 基于 1280×720 基准分辨率计算钳制在 `[0.75, 1.65]` 范围内的响应式缩放系数（纯托管数学函数）。 返回：响应式布局缩放系数。 |
| 方法 | `GodotSplashSlide CreateSlide(SplashSlideTiming? timing, bool allowSkip, Texture2D? engineIcon, Texture2D? frameworkIcon, string poweredByText, string engineText, string frameworkText, TechStackSplashOptions? options)` | 构造可直接传入 `GodotSplashOverlay.PlayAsync(IReadOnlyList<GodotSplashSlide>, SplashPlaybackOptions, Action, CancellationToken)` 的标准技术栈联名开屏幻灯片描述。 返回：绑定了 `TechStackSplashCanvas.ApplyProgress(SplashSlideProgress)` 回调的 `GodotSplashSlide`。 |
| 方法 | `void _Draw()` | 继承自基类或接口文档。 |
| 方法 | `void ApplyProgress(SplashSlideProgress progress)` | 同步最新开屏进度快照并触发重绘。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 字段 | `const string DefaultEngineText` | 默认引擎名称文案。 |
| 字段 | `const string DefaultFrameworkText` | 默认框架名称文案。 |
| 字段 | `const string DefaultPoweredByText` | 默认上方微标文案。 |

### `TechStackSplashCanvas.GodotInternal` {#type-gframework-godot-scene-techstacksplashcanvas-godotinternal}

`protected static class TechStackSplashCanvas.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `TechStackSplashCanvas.MethodName` {#type-gframework-godot-scene-techstacksplashcanvas-methodname}

`public class TechStackSplashCanvas.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _Draw` | — |
| 字段 | `static readonly StringName ComputeLayoutScale` | — |
| 字段 | `static readonly StringName DrawBrandPair` | — |
| 字段 | `static readonly StringName DrawLockupRow` | — |
| 字段 | `static readonly StringName DrawMicroLabel` | — |
| 字段 | `static readonly StringName DrawSeparator` | — |
| 字段 | `static readonly StringName DrawTrackedString` | — |
| 字段 | `static readonly StringName MeasureTrackedWidth` | — |

### `TechStackSplashCanvas.PropertyName` {#type-gframework-godot-scene-techstacksplashcanvas-propertyname}

`public class TechStackSplashCanvas.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _engineIcon` | — |
| 字段 | `static readonly StringName _engineText` | — |
| 字段 | `static readonly StringName _frameworkIcon` | — |
| 字段 | `static readonly StringName _frameworkText` | — |
| 字段 | `static readonly StringName _poweredByText` | — |
| 字段 | `static readonly StringName EngineText` | — |
| 字段 | `static readonly StringName FrameworkText` | — |
| 字段 | `static readonly StringName PoweredByText` | — |

### `TechStackSplashCanvas.SignalName` {#type-gframework-godot-scene-techstacksplashcanvas-signalname}

`public class TechStackSplashCanvas.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `TechStackSplashOptions` {#type-gframework-godot-scene-techstacksplashoptions}

`public sealed class TechStackSplashOptions`

配置 `TechStackSplashCanvas` 的配色、字距、可选自定义字体与分隔符外观（全纯托管，零二进制资产依赖）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TechStackSplashOptions()` | — |
| 属性 | `Color DividerColor { get; init; }` | 获取或设置中间分隔符颜色（默认半透明冷灰）。 |
| 属性 | `Color IconModulate { get; init; }` | 获取或设置图标调制色（默认 `Colors.White`）。 |
| 属性 | `Color PrimaryTextColor { get; init; }` | 获取或设置主技术栈文字颜色（默认高对比银白）。 |
| 属性 | `Color SubtitleTextColor { get; init; }` | 获取或设置上方微标文字颜色（默认低饱和冷灰）。 |
| 属性 | `Font? FontOverride { get; init; }` | 获取或设置可选自定义绘制字体；为空时自动回退至控件当前主题默认字体。 |
| 属性 | `string? SeparatorText { get; init; }` | 获取或设置引擎与框架名称之间的分隔符文案（默认 `"×"`）； 设为 `null` 或空白时改用居中竖线分隔。 |
| 方法 | `TechStackSplashOptions FromThemeTokens(GodotThemeTokens tokens)` | 基于指定 `GodotThemeTokens` 创建与当前主题色系一致的技术栈开屏配置。 返回：对齐主题配色的配置实例。 |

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
| 构造函数 | `GodotInputBindingsSettings(ISettingsModel model, IInputBindingStore bindingStore, ScopedInputBindingsApplicatorOptions? scopeOptions)` | 使用设置模型、输入绑定存储与可选的作用域保护选项初始化输入绑定设置应用器， 启用作用域选项时自动保护 `ui_accept` 等内置动作不被覆盖或清空。 |
| 属性 | `IInputBindingStore BindingStore { get; }` | 获取该应用器绑定的底层输入绑定存储。 |
| 属性 | `ISettingsData Data { get; }` | 继承自基类或接口文档。 |
| 属性 | `ScopedInputBindingsApplicator? ScopedApplicator { get; }` | 获取可选的作用域保护应用器（仅在构造时配置了 `ScopedInputBindingsApplicatorOptions` 时非空）。 |
| 属性 | `Type DataType { get; }` | 继承自基类或接口文档。 |
| 方法 | `Task ApplyAsync(CancellationToken cancellationToken)` | 将模型中的 `InputBindingsSettings.Overrides` 应用到关联的输入绑定存储。 返回：已完成的异步任务。 |
| 方法 | `void Reset()` | 清空模型中的输入绑定覆盖以恢复默认值。 |
| 方法 | `void SyncFromStore()` | 从底层 `IInputBindingStore` 导出当前主绑定覆盖（单键模式包含仅移除次键的修改）并回写至模型数据， 便于随后调用 `ISettingsModel.RequestSaveAsync(CancellationToken)` 或 `ISettingsModel.SaveAllAsync(CancellationToken)` 持久化。 |

### `GodotLocalizationSettings` {#type-gframework-godot-setting-godotlocalizationsettings}

`public sealed class GodotLocalizationSettings`

将持久化的语言设置同步应用到统一的 `ILocalizationService` 与可选的 Godot 引擎语言回调。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLocalizationSettings(ISettingsModel model, LocalizationMap localizationMap, ILocalizationService? localizationService, Action<string>? applyGodotLocale)` | 使用设置模型、语言映射表、可选统一本地化服务与可选 Godot 语言回调初始化本地化设置应用器。 |
| 属性 | `ILocalizationService? LocalizationService { get; }` | 获取已绑定的统一本地化服务（若构造时提供）。 |
| 属性 | `ISettingsData Data { get; }` | 继承自基类或接口文档。 |
| 属性 | `LocalizationSettingsOptions? Options { get; }` | 获取可选的本地化设置配置选项（未提供时为 `null`）。 |
| 属性 | `Type DataType { get; }` | 继承自基类或接口文档。 |
| 方法 | `GodotLocalizationSettings CreateWithOptions(ISettingsModel model, LocalizationMap localizationMap, LocalizationSettingsOptions? options, ILocalizationService? localizationService, Action<string>? applyGodotLocale)` | 使用显式 `LocalizationSettingsOptions` 创建本地化设置应用器， 在不引入 3 参数可空构造重载歧义的前提下支持自定义默认语言回退与重置目标。 返回：配置了 `LocalizationSettingsOptions` 的本地化设置应用器实例。 |
| 方法 | `Task ApplyAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void Reset()` | 继承自基类或接口文档。 |

### `GodotSettings` {#type-gframework-godot-setting-godotsettings}

`public static class GodotSettings`

组合单文件设置与选定的原生应用器。调用方负责初始化和释放存储。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `SettingsModel<UnifiedSettingsDataRepository> CreateModel(IStorage storage, IRuntimeTypeSerializer serializer, string path, IGameDispatcher dispatcher, IDataLocationProvider? locations, AudioBusMap? audio, ValueTuple<LocalizationMap, ILocalizationService>? localization, IInputBindingStore? input, GodotGraphicsSettingsOptions? graphics)` | 仅登记显式选择的应用器，允许调用者追加领域设置后再启动系统。 返回：未初始化的模型，注册领域应用器后再初始化。 |
| 方法 | `SettingsModel<UnifiedSettingsDataRepository> CreateModelWithOptions(IStorage storage, IRuntimeTypeSerializer serializer, string path, IGameDispatcher dispatcher, GodotSettingsOptions? options)` | 使用可扩展的 `GodotSettingsOptions` 组合单文件统一设置仓库、模型写保护/迁移策略与选定的 Godot 原生应用器。 采用独立方法名以避免与既有 `GodotSettings.CreateModel(IStorage, IRuntimeTypeSerializer, string, IGameDispatcher, IDataLocationProvider, AudioBusMap, ValueTuple<LocalizationMap, ILocalizationService>?, IInputBindingStore, GodotGraphicsSettingsOptions)` 中可空 `IDataLocationProvider` 参数重载产生调用歧义。 返回：尚未调用 `SettingsModel<T>.InitializeAsync(CancellationToken)` 的统一设置模... |

### `GodotSettingsOptions` {#type-gframework-godot-setting-godotsettingsoptions}

`public sealed class GodotSettingsOptions`

配置 `GodotSettings.CreateModelWithOptions(IStorage, IRuntimeTypeSerializer, string, IGameDispatcher, GodotSettingsOptions)` 的可扩展选项对象，统一聚合单文件仓库备份/迁移/损坏写保护策略、各 Godot 原生应用器与自定义领域配置节注册回调。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSettingsOptions()` | — |
| 属性 | `Action<AccessibilitySettings>? AccessibilityCallback { get; init; }` | 获取或设置可选的无障碍设置宿主扩展回调；非空时自动注册 `GodotAccessibilitySettings`。 |
| 属性 | `Action<object>? PublishEvent { get; init; }` | 获取或设置可选的设置生命周期观察事件回调。 |
| 属性 | `Action<SettingsModel<UnifiedSettingsDataRepository>>? ConfigureModel { get; init; }` | 获取或设置可选的模型扩展注册回调，便于宿主在初始化前追加自定义设置节与领域应用器。 |
| 属性 | `Action<string>? ApplyGodotLocale { get; init; }` | 获取或设置可选的 Godot 引擎 locale 应用回调（与 `GodotSettingsOptions.LocalizationMap` 配合使用）。 |
| 属性 | `AudioBusMap? Audio { get; init; }` | 获取或设置可选的音频总线映射；非空时自动注册 `GodotAudioSettings`。 |
| 属性 | `bool AutoBackup { get; init; }` | 获取或设置覆盖写入统一设置文件前是否自动保留上一份备份快照（默认 `false`）。 |
| 属性 | `bool EnableEvents { get; init; }` | 获取或设置底层统一设置仓库是否发布加载/保存/删除观察事件（默认 `false`）。 |
| 属性 | `bool LatchReadOnlyOnCorruptLoad { get; init; }` | 获取或设置在统一设置文件（含备份）损坏或读取失败时，仓库与模型是否自动进入只读保护锁存态， 以防止默认内存设置覆盖磁盘原文件（默认 `false`）。 |
| 属性 | `bool ProtectExistingFileOnLoadFailure { get; init; }` | 获取或设置在设置模型初始化加载失败时是否自动启用写保护锁存并保留内存默认值继续运行（默认 `false`）。 当 `GodotSettingsOptions.LatchReadOnlyOnCorruptLoad` 为 `true` 时，模型也会自动启用写保护。 |
| 属性 | `bool RegisterAccessibility { get; init; }` | 获取或设置是否显式注册 `GodotAccessibilitySettings`（当 `GodotSettingsOptions.AccessibilityCallback` 非空时自动为真）。 |
| 属性 | `GodotGraphicsSettingsOptions? Graphics { get; init; }` | 获取或设置可选的显示与窗口设置选项；非空时自动注册 `GodotGraphicsSettings`。 |
| 属性 | `IDataLocationProvider? Locations { get; init; }` | 获取或设置可选的设置节位置定位器；为空时默认使用 `DefaultSettingsLocationProvider`。 |
| 属性 | `IInputBindingStore? Input { get; init; }` | 获取或设置可选的输入绑定存储；非空时自动注册 `GodotInputBindingsSettings`。 若本属性为空但提供了 `GodotSettingsOptions.DefaultBindingsSnapshot`，将自动创建基于默认快照的 `InputBindingStore`。 |
| 属性 | `ILocalizationService? LocalizationService { get; init; }` | 获取或设置可选的统一本地化服务（与 `GodotSettingsOptions.LocalizationMap` 配合使用）。 |
| 属性 | `ILogger? Logger { get; init; }` | 获取或设置可选的设置模型与仓库日志记录器。 |
| 属性 | `InputBindingSnapshot? DefaultBindingsSnapshot { get; init; }` | 获取或设置可选的自定义默认输入绑定快照： 当 `GodotSettingsOptions.Input` 为空时用于构建默认 `InputBindingStore`； 当 `GodotSettingsOptions.Input` 为 `InputBindingStore` 时通过 `InputBindingStore.MergeDefaultSnapshot(InputBindingSnapshot)` 同步更新默认基线， 其他自定义存储回退调用 `IInputBindingStore.MergeSnapshot(InputBindingSnapshot)`。 |
| 属性 | `InputRebindOptions? InputRebindOptions { get; init; }` | 获取或设置当由 `GodotSettingsOptions.DefaultBindingsSnapshot` 自动创建 `InputBindingStore` 时使用的可选重绑选项。 |
| 属性 | `int TargetVersion { get; init; }` | 获取或设置统一设置文档的目标架构版本号（必须大于等于 `1`，默认 `1`）。 |
| 属性 | `LocalizationMap? LocalizationMap { get; init; }` | 获取或设置可选的语言显示名与引擎 locale 映射表；非空时自动注册 `GodotLocalizationSettings`。 |
| 属性 | `LocalizationSettingsOptions? LocalizationOptions { get; init; }` | 获取或设置可选的本地化默认语言与受支持语言列表配置；配置后通过 `GodotLocalizationSettings.CreateWithOptions(ISettingsModel, LocalizationMap, LocalizationSettingsOptions, ILocalizationService, Action<string>)` 注册应用器并同步 `LocalizationSettings` 默认语言。 |
| 属性 | `SaveMigrationGraph? MigrationGraph { get; init; }` | 获取或设置可选的统一设置文档版本迁移有向图。 |
| 属性 | `ScopedInputBindingsApplicatorOptions? ScopedInputOptions { get; init; }` | 获取或设置可选的作用域保护选项，用于保护内置 UI 动作不被输入覆盖或重置误改。 |
| 属性 | `TimeSpan? DebounceInterval { get; init; }` | 获取或设置可选的默认防抖合并写盘间隔；为空时保留 `SettingsModel<T>` 默认值（250ms）。 |

## `GFramework.Godot.Setting.Data` {#ns-gframework-godot-setting-data}

### `AudioBusMap` {#type-gframework-godot-setting-data-audiobusmap}

`public class AudioBusMap`

音频总线映射设置，统一声明游戏中主总线、音乐、音效、界面音效与环境音的 Godot 总线路由、基准增益偏移与静音阈值。

> 当 `AudioBusMap.BgmTargets`、`AudioBusMap.SfxTargets`、`AudioBusMap.UiTargets` 或 `AudioBusMap.AmbientTargets` 非空时， 对应滑块将同步驱动该集合中的所有总线及各自 `AudioBusTarget.BaseDb`； 否则回退到对应的单一总线名称与基准增益偏移。通过 `AudioBusMap.ToAudioServiceOptions()` 或 `GodotAudioServiceOptions.FromBusMap(AudioBusMap)` 可直接复用同一份声明式路由配置驱动 `GodotAudioService`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioBusMap()` | — |
| 属性 | `bool ManageAmbientBus { get; set; }` | 指示音频设置应用器是否接管 `AudioBusMap.Ambient` / `AudioBusMap.AmbientTargets` 总线音量，默认值为 `true`。 设为 `false` 时将静默跳过环境总线更新，不报错也不影响其他总线。 |
| 属性 | `bool MuteBusWhenSilent { get; set; }` | 当目标总线线性音量低于或等于 `AudioBusMap.SilenceLinearThreshold` 时，是否同步设置总线静音标志， 默认值为 `false`（仅应用静音底噪分贝，保留游戏外部独立静音开关语义）。 |
| 属性 | `float AmbientBaseDb { get; set; }` | 独立环境底噪总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| 属性 | `float BgmBaseDb { get; set; }` | 背景音乐总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| 属性 | `float MasterBaseDb { get; set; }` | 主音频总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| 属性 | `float SfxBaseDb { get; set; }` | 默认单一音效总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| 属性 | `float SilenceLinearThreshold { get; set; }` | 判定为静音的线性音量阈值，低于或等于该值时直接钳制到 `AudioBusMap.SilentDb`，默认值为 `AudioBusMap.DefaultSilenceLinearThreshold`（`0.0001f`）。 |
| 属性 | `float SilentDb { get; set; }` | 静音底噪分贝下限（dB），默认值为 `AudioBusMap.DefaultSilentDb`（`-72f`）。 |
| 属性 | `float UiBaseDb { get; set; }` | 独立界面交互音效总线在满音量时的基准分贝偏移（dB），默认值为 `0f`。 |
| 属性 | `IList<AudioBusTarget> AmbientTargets { get; set; }` | 多环境音总线目标列表；在 `AudioBusMap.ManageAmbientBus` 为 `true` 且列表非空时替代单个 `AudioBusMap.Ambient` 总线。 |
| 属性 | `IList<AudioBusTarget> BgmTargets { get; set; }` | 多音乐总线目标列表；非空时替代单个 `AudioBusMap.Bgm` 总线，可同步驱动多条音乐或分层音轨总线。 |
| 属性 | `IList<AudioBusTarget> SfxTargets { get; set; }` | 多音效总线目标列表（例如同时驱动 `UI`、`Weapons`、`Ambient` 等总线）。 为空时自动回退到单一总线 `AudioBusMap.Sfx` 与 `AudioBusMap.SfxBaseDb`。 |
| 属性 | `IList<AudioBusTarget> UiTargets { get; set; }` | 多界面音效总线目标列表；非空时替代单个 `AudioBusMap.Ui` 总线。 |
| 属性 | `string Ambient { get; set; }` | 可选的独立环境底噪总线名称，默认值为 `AudioBusMap.DefaultAmbientBus`（`"Ambient"`）； 若总线未在 Godot 音频布局中配置或已包含于 `AudioBusMap.BgmTargets` / `AudioBusMap.SfxTargets` / `AudioBusMap.UiTargets`，应用时会自动跳过。 |
| 属性 | `string Bgm { get; set; }` | 背景音乐总线名称，默认值为 `AudioBusMap.DefaultBgmBus`（`"Music"`）。 |
| 属性 | `string Master { get; set; }` | 主音频总线名称，默认值为 `AudioBusMap.DefaultMasterBus`（`"Master"`）。 |
| 属性 | `string Sfx { get; set; }` | 默认单一音效总线名称，默认值为 `AudioBusMap.DefaultSfxBus`（`"SFX"`，当 `AudioBusMap.SfxTargets` 为空时生效）。 |
| 属性 | `string Ui { get; set; }` | 可选的独立界面交互音效总线名称，默认值为 `AudioBusMap.DefaultUiBus`（`"UI"`）； 若总线未在 Godot 音频布局中配置或已包含于 `AudioBusMap.SfxTargets` / `AudioBusMap.BgmTargets`，应用时会自动跳过。 |
| 方法 | `AudioBusTarget GetEffectiveMasterTarget()` | 获取本次应用的主音频总线目标。 返回：主音频总线目标。 |
| 方法 | `GodotAudioServiceOptions ToAudioServiceOptions()` | 基于当前总线路由与静音下限构造与之对齐的 `GodotAudioServiceOptions` 实例。 返回：总线名称、静音下限、环境通道开关与默认声道组路由均与当前映射对齐的服务选项。 |
| 方法 | `IReadOnlyList<AudioBusTarget> GetEffectiveAmbientTargets()` | 获取当前生效的环境音总线目标只读快照；当 `AudioBusMap.ManageAmbientBus` 为 `false` 时返回空集合。 返回：受管环境音总线目标快照。 |
| 方法 | `IReadOnlyList<AudioBusTarget> GetEffectiveBgmTargets()` | 获取本次应用的音乐总线目标只读快照。 返回：自定义目标快照或单个默认音乐总线。 |
| 方法 | `IReadOnlyList<AudioBusTarget> GetEffectiveSfxTargets()` | 获取当前生效的音效总线目标只读快照。 返回：当 `AudioBusMap.SfxTargets` 非空时返回其副本，否则返回仅包含 `AudioBusMap.Sfx` 与 `AudioBusMap.SfxBaseDb` 的单元素集合。 |
| 方法 | `IReadOnlyList<AudioBusTarget> GetEffectiveUiTargets()` | 获取当前生效的界面音效总线目标只读快照。 返回：当 `AudioBusMap.UiTargets` 非空时返回其副本；否则在 `AudioBusMap.Ui` 非空白时返回单元素集合，空白时返回空集合。 |
| 方法 | `string GetPrimaryAmbientBusName()` | 解析环境音声道的首选非空白总线名称（优先取 `AudioBusMap.AmbientTargets` 首项，其次 `AudioBusMap.Ambient`，最后回退到 `AudioBusMap.DefaultAmbientBus`）。 返回：环境音总线名称。 |
| 方法 | `string GetPrimaryBgmBusName()` | 解析音乐声道的首选非空白总线名称（优先取 `AudioBusMap.BgmTargets` 首项，其次 `AudioBusMap.Bgm`，最后回退到 `AudioBusMap.DefaultBgmBus`）。 返回：音乐总线名称。 |
| 方法 | `string GetPrimaryMasterBusName()` | 解析主总线的首选非空白名称（空白时回退到 `AudioBusMap.DefaultMasterBus`）。 返回：主总线名称。 |
| 方法 | `string GetPrimarySfxBusName()` | 解析音效声道的首选非空白总线名称（优先取 `AudioBusMap.SfxTargets` 首项，其次 `AudioBusMap.Sfx`，最后回退到 `AudioBusMap.DefaultSfxBus`）。 返回：音效总线名称。 |
| 方法 | `string GetPrimaryUiBusName()` | 解析界面音效声道的首选非空白总线名称（优先取 `AudioBusMap.UiTargets` 首项，其次 `AudioBusMap.Ui`，空白时回退到主音效总线）。 返回：界面音效总线名称。 |
| 方法 | `void Reset()` | 重置所有音频总线映射设置为默认值。 |
| 字段 | `const float DefaultSilenceLinearThreshold` | 默认静音判定线性音量阈值（`0.0001f`）。 |
| 字段 | `const float DefaultSilentDb` | 默认静音底噪分贝下限（dB），统一为 `-72f`（与 `GodotAudioServiceOptions.SilentDb` 保持一致）。 |
| 字段 | `const string DefaultAmbientBus` | 默认环境底噪总线名称（`"Ambient"`）。 |
| 字段 | `const string DefaultBgmBus` | 默认背景音乐音频总线名称（`"Music"`）。 |
| 字段 | `const string DefaultMasterBus` | 默认主音频总线名称（`"Master"`）。 |
| 字段 | `const string DefaultSfxBus` | 默认音效音频总线名称（`"SFX"`）。 |
| 字段 | `const string DefaultUiBus` | 默认界面交互音效总线名称（`"UI"`）。 |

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
| 方法 | `string NormalizeLocaleAlias(string? locale)` | 将常见语言显示名、Steam 语言名、ISO-639 代码或 BCP-47 区域变体规范化为标准 Godot locale 标识 （如 `zh_CN`、`zh_TW`、`en`、`ja`、`ko`、`fr`、`de`、`es`、`pt`、`ru`）。 返回：规范化后的标准 locale 标识；未识别时返回去除首尾空白并将 `-` 转为 `_` 后的原值，空白输入返回空字符串。 |
| 方法 | `string ResolveFrameworkLanguage(string? storedLanguage)` | 解析用户保存的语言值对应的框架语言码。 返回：对应的框架语言码；未知值时回退为英文。 |
| 方法 | `string ResolveFrameworkLanguage(string? storedLanguage, string? fallbackLanguage)` | 解析用户保存的语言值对应的框架语言码，并在输入为空或未知时使用调用方指定的默认语言回退。 返回：对应的框架语言码。 |
| 方法 | `string ResolveGodotLocale(string? storedLanguage)` | 解析用户保存的语言值对应的 Godot locale。 返回：对应的 Godot locale；未知值时回退为英文。 |
| 方法 | `string ResolveGodotLocale(string? storedLanguage, string? fallbackLocale)` | 解析用户保存的语言值对应的 Godot locale，并在输入为空或未知时使用调用方指定的默认 locale 回退。 返回：对应的 Godot locale。 |

## `GFramework.Godot.Storage` {#ns-gframework-godot-storage}

### `GodotFileStorage` {#type-gframework-godot-storage-godotfilestorage}

`public sealed class GodotFileStorage`

Godot 特化的全异步文件存储实现，支持 `res://`、`user://` 与普通物理文件路径， 支持按 key 细粒度锁保证线程安全，持久化写入先写临时文件再原子替换目标文件。

> `res://` 仅用于只读打包资源，且所有 `res://` 存在性检查、文本读取与目录列举均在首次异步等待前 直接在调用方的 Godot 线程同步完成，绝不在 `ConfigureAwait(false)` 之后跨线程调用 Godot 原生 `FileAccess` 或 `DirAccess`。 存档与设置应使用 `user://`；公开构造函数会在创建时缓存 `user://` 物理根目录并在后续调用中通过纯托管路径拼接解析， 确保从后台线程池延续（`ConfigureAwait(false)` / `Task.Run`）发起的 `user://` 读写不再跨线程调用 `ProjectSettings.GlobalizePath(string)`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotFileStorage(ISerializer? serializer, IAsyncKeyLockManager? lockManager)` | 初始化 Godot 文件存储，并在 Godot 原生运行时可用时立即缓存 `user://` 物理根目录。 |
| 属性 | `GodotRelativeKeyRoot RelativeKeyRoot { get; }` | 获取当前实例生效的裸相对存储键解析根目录策略。 |
| 方法 | `GodotFileStorage Create(GodotFileStorageOptions options, ISerializer? serializer, IAsyncKeyLockManager? lockManager)` | 使用显式 `GodotFileStorageOptions` 创建 Godot 文件存储，支持配置裸相对键归属策略 （`GodotRelativeKeyRoot.UserData` / `GodotRelativeKeyRoot.Reject` / `GodotRelativeKeyRoot.ProcessWorkingDirectory`）。 采用静态工厂方法以避免与 `GodotFileStorage(ISerializer, IAsyncKeyLockManager)` 传入 `null` 时产生重载歧义。 返回：按指定选项配置的 `GodotFileStorage` 实例。 |
| 方法 | `GodotFileStorage ForUserData(ISerializer? serializer, IAsyncKeyLockManager? lockManager)` | 创建默认将所有裸相对存储键自动归属到 Godot `user://` 用户数据目录的 `GodotFileStorage` 实例， 消除遗漏 `user://` 前缀时误写入进程工作目录的风险。 返回：配置为 `GodotRelativeKeyRoot.UserData` 的文件存储实例。 |
| 方法 | `Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task DeleteAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListFilesAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 释放内部创建的锁管理器资源。 |

### `GodotFileStorageOptions` {#type-gframework-godot-storage-godotfilestorageoptions}

`public sealed class GodotFileStorageOptions`

配置 `GodotFileStorage` 的相对存储键根目录策略与诊断告警行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotFileStorageOptions()` | — |
| 属性 | `bool WarnOnProcessWorkingDirectoryWrite { get; init; }` | 获取或设置在 `GodotFileStorageOptions.RelativeKeyRoot` 为 `GodotRelativeKeyRoot.ProcessWorkingDirectory` 且向裸相对键执行写入操作时，是否发出一次性告警提示迁移至 `user://` 或 `GodotFileStorage.ForUserData(ISerializer, IAsyncKeyLockManager)` （默认 `true`）。 |
| 属性 | `GodotRelativeKeyRoot RelativeKeyRoot { get; init; }` | 获取或设置裸相对存储键（不含 `user://`、`res://` 或根路径前缀）的解析根目录策略； 默认保持 `GodotRelativeKeyRoot.ProcessWorkingDirectory` 以维持 5.x SemVer 向后兼容。 |

### `GodotRelativeKeyRoot` {#type-gframework-godot-storage-godotrelativekeyroot}

`public enum GodotRelativeKeyRoot`

定义 `GodotFileStorage` 解析不带 `user://`、`res://` 或盘符/根前缀的相对存储键时的根目录策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ProcessWorkingDirectory` | 沿用 5.x 历史行为，将裸相对键按进程当前工作目录（`Path.GetFullPath(string)`）解析。 写入操作默认发出一次性告警提示改用 `user://` 或 `GodotRelativeKeyRoot.UserData`。 |
| 字段 | `Reject` | 拒绝任何缺少 `user://`、`res://` 或根路径前缀的裸相对键并抛出 `ArgumentException`， 适合严格校验持久化键规范的宿主环境。 |
| 字段 | `UserData` | 自动将裸相对键归属到 Godot `user://` 用户数据目录下（例如 `"save.json"` 解析为 `"user://save.json"`）， 防止非隔离运行误写进程工作目录。 |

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

### `GodotCjkFontAtlasManager` {#type-gframework-godot-typography-godotcjkfontatlasmanager}

`public sealed class GodotCjkFontAtlasManager`

CJK 字体图集与 OpenType 变体管理工具： 提供 `1.0` / `1.5` / `2.0` 量化超采样（避免连续缩放抖动导致 FreeType 字形图集反复重建）、 基于 `.po` 翻译文件与自定义文本的时间分片 / 空闲帧字形预热队列、 世界空间与 UI 空间相互隔离的 `FontFile` 克隆辅助，以及 OpenType `wght`（字重）与 `tnum`（等宽数字）变体辅助。

> 初始化 CJK 字体图集预热管理器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotCjkFontAtlasManager(int defaultGlyphsPerSlice, Action<string, int>? prewarmSink)` | CJK 字体图集与 OpenType 变体管理工具： 提供 `1.0` / `1.5` / `2.0` 量化超采样（避免连续缩放抖动导致 FreeType 字形图集反复重建）、 基于 `.po` 翻译文件与自定义文本的时间分片 / 空闲帧字形预热队列、 世界空间与 UI 空间相互隔离的 `FontFile` 克隆辅助，以及 OpenType `wght`（字重）与 `tnum`（等宽数字）变体辅助。 |
| 属性 | `bool IsIdle { get; }` | 获取当前预热队列是否已全部排空。 |
| 属性 | `int DefaultGlyphsPerSlice { get; set; }` | 获取或设置单次时间分片默认预热字形预算（自动钳制为不小于 `1`）。 |
| 属性 | `int PendingGlyphCount { get; }` | 获取当前仍在队列中等待分片预热的字形总数。 |
| 属性 | `int PrewarmedGlyphCount { get; }` | 获取自创建或上次 `GodotCjkFontAtlasManager.Reset()` 以来已完成预热的字形总数。 |
| 方法 | `bool IsCjkRune(Rune rune)` | 判断给定 Unicode 标量值是否落入常见 CJK（中日韩统一表意文字、假名、谚文与全角/CJK 标点）区间。 返回：属于 CJK 区间时返回 `true`。 |
| 方法 | `double ApplyQuantizedOversampling(Rid fontRid, double rawOversampling, TextServer? textServer)` | 直接为单个 `TextServer` 字体 `Rid` 应用量化超采样倍率。 返回：实际应用的量化双精度超采样倍率。 |
| 方法 | `double QuantizeOversampling(double rawOversampling)` | 将连续双精度超采样倍率量化至固定档位 `{ 1.0, 1.5, 2.0 }`。 返回：量化后的双精度超采样倍率。 |
| 方法 | `float ApplyQuantizedOversampling(Font font, float rawOversampling, TextServer? textServer)` | 为指定 `Font` 应用量化后的超采样倍率，同时更新 `FontFile.Oversampling` 与底层 `TextServer.FontSetOversampling(Rid, double)`。 返回：实际应用的量化超采样倍率（`1.0f`、`1.5f` 或 `2.0f`）。 |
| 方法 | `float NormalizeWeight(float weight)` | 将 OpenType `wght` 字重值归一化到合法区间 `[1, 1000]`（非有限值回退为 `400`）。 返回：钳制后的合法字重值。 |
| 方法 | `float QuantizeOversampling(float rawOversampling)` | 将连续超采样倍率量化至固定档位 `{ 1.0, 1.5, 2.0 }`，防止缩放动画或非整数 DPI 持续击穿 CJK 字形图集缓存。 返回：量化后的超采样倍率（`1.0f`、`1.5f` 或 `2.0f`）。 |
| 方法 | `FontFile CloneIsolatedFontFile(FontFile source, float? oversampling, bool? generateMipmaps)` | 克隆一份独立隔离的 `FontFile` 实例，避免世界空间与 UI 空间共享同一字体资源导致超采样或 Mipmap 相互覆盖。 返回：独立的 `FontFile` 副本。 |
| 方法 | `FontVariation CreateOpenTypeVariation(Font baseFont, float? weight, bool tabularNumerals, IReadOnlyList<Font>? fallbacks)` | 创建一个基于 `baseFont` 的 `FontVariation`，按需配置 OpenType `wght`（字重）轴、 `tnum`（等宽数字）特性及回退字体链。 返回：配置完成的 `FontVariation` 实例。 |
| 方法 | `int EncodeOpenTypeTag(string tag)` | 将 4 字符 ASCII OpenType 标签（如 `"wght"`、`"tnum"`）编码为 32 位大端整型标签。 返回：对应的 32 位 OpenType 整型标签。 |
| 方法 | `int EnqueueGlyphs(string? text, int fontSize, Font? font, bool includeAscii, bool cjkOnly)` | 将文本中的去重字形加入时间分片预热队列；已入队或已预热的 `(font, fontSize, glyph)` 组合会自动跳过。 返回：本次新加入队列的字形数量。 |
| 方法 | `int EnqueuePoContent(string? poContent, int fontSize, Font? font, bool includeAscii, bool cjkOnly)` | 解析 Gettext `.po` 文本并将其中的译文字形加入时间分片预热队列。 返回：本次新加入队列的字形数量。 |
| 方法 | `int EnqueuePoFile(string path, int fontSize, Font? font, bool includeAscii, bool cjkOnly)` | 从文件系统或 Godot 资源路径（如 `res://localization/zh_CN.po`）读取 `.po` 文件并将译文字形加入预热队列。 返回：本次新加入队列的字形数量；文件缺失或为空时返回 `0`。 |
| 方法 | `int StepPrewarm(int? maxGlyphs)` | 推进一次时间分片预热，最多处理 `maxGlyphs`（默认 `GodotCjkFontAtlasManager.DefaultGlyphsPerSlice`）个待预热字形。 返回：本分片实际预热的字形数量。 |
| 方法 | `int StepPrewarmOnIdle(float lastFrameDeltaSeconds, float maxFrameBudgetSeconds, int? maxGlyphs)` | 空闲帧守卫版时间分片预热：仅当上一帧耗时 `lastFrameDeltaSeconds` 不超过预算 `maxFrameBudgetSeconds` 时才推进字形预热，避免在掉帧尖峰期雪上加霜。 返回：本帧实际预热的字形数量；帧忙碌或队列为空时返回 `0`。 |
| 方法 | `string ExtractPoGlyphs(string? poContent, bool includeAscii, bool cjkOnly)` | 解析 Gettext `.po` 翻译文本中的 `msgstr` 条目（自动跳过头部元数据块与注释并还原转义符）， 提取去重后的字形集合供图集预热。 返回：按首次出现顺序去重后的预热字形字符串。 |
| 方法 | `string ExtractUniqueGlyphs(string? text, bool includeAscii, bool cjkOnly)` | 从任意文本提取去重后的字形字符串（保持首次出现顺序；默认仅提取非 ASCII 字符，跳过空白与控制字符）。 返回：去重后的字形字符串。 |
| 方法 | `ValueTuple<FontFile, FontFile> CreateIsolatedUiAndWorldFonts(FontFile source, float uiOversampling, float worldOversampling, bool worldGenerateMipmaps)` | 从共享源 `FontFile` 一次性派生彼此隔离的 UI 与世界空间字体副本（UI 默认关闭 Mipmap，世界空间默认开启 Mipmap 并量化超采样）。 返回：包含独立 `UiFont` 与 `WorldFont` 副本的元组。 |
| 方法 | `void ApplyTabularNumerals(FontVariation variation, bool enabled)` | 在指定 `FontVariation` 上启用或关闭 OpenType `tnum`（等宽数字）特性。 |
| 方法 | `void ApplyWeight(FontVariation variation, float weight)` | 在指定 `FontVariation` 上设置 OpenType `wght` 可变字重轴并回写字典以触发 Godot 重建字形缓存。 |
| 方法 | `void ClearPending()` | 清空当前尚未执行的待预热队列，并将其从去重集合中撤销以便后续重新入队；已完成预热的字形历史保持保留。 |
| 方法 | `void Reset()` | 清空所有待预热队列、去重历史与已预热计数。 |
| 字段 | `const float DefaultFontWeight` | OpenType `wght` 轴常规默认字重（Regular = 400）。 |
| 字段 | `const float MaxFontWeight` | OpenType `wght` 轴最大合法值。 |
| 字段 | `const float MinFontWeight` | OpenType `wght` 轴最小合法值。 |
| 字段 | `const int TabularNumeralsFeatureTag` | OpenType 等宽数字特性（`"tnum"`）的 4 字节整型标签。 |
| 字段 | `const int WeightAxisTag` | OpenType 字重可变轴（`"wght"`）的 4 字节整型标签。 |

### `GodotFontRole` {#type-gframework-godot-typography-godotfontrole}

`public enum GodotFontRole`

内置默认语义字号角色枚举，供未定义自定义角色枚举的宿主直接配合 `GodotTextScaleCoordinator` 使用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Body` | 标准正文与按钮文本。 |
| 字段 | `Caption` | 辅助说明或脚注小字。 |
| 字段 | `ConfirmDialogTitle` | 确认弹窗与系统窗口标题栏（`Window.title_font` / `title_font_size`）。 |
| 字段 | `Display` | 横幅与主视觉展示大字。 |
| 字段 | `NumericHud` | HUD 数值与等宽计数显示。 |
| 字段 | `Subtitle` | 次级标题或分区标题。 |
| 字段 | `Title` | 主标题或弹窗标题。 |

### `GodotLabelSettingsAction` {#type-gframework-godot-typography-godotlabelsettingsaction}

`public enum GodotLabelSettingsAction`

描述为 `Label` 应用字号与字体时对 `Label.LabelSettings` 的安全处理策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `CloneAndMutate` | 控件使用尚未被当前协调器隔离拥有的 `LabelSettings`，需先克隆再修改以避免污染共享资源。 |
| 字段 | `MutateOwned` | 控件已绑定由当前协调器隔离克隆的 `LabelSettings`，可直接就地更新。 |
| 字段 | `UseThemeOverrides` | 控件未配置 `LabelSettings`，直接使用常规主题覆写。 |

### `GodotLocaleFontStack` {#type-gframework-godot-typography-godotlocalefontstack}

`public sealed class GodotLocaleFontStack`

语言感知的 Godot 字体回退栈协调器： 按当前语言代码重排 `FontVariation` 的主字体与回退链顺序（就地更新而不破坏已绑定主题引用与 OpenType 字重轴）， 维护统一的文字缩放倍率与控件安全生命周期（支持 `LabelSettings` 隔离克隆与可卸载信号追踪）， 并可选订阅 `ILocalizationService.LocaleChanged` 自动同步。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLocaleFontStack()` | — |
| 属性 | `float CurrentTextScale { get; }` | 获取最近一次应用的文字缩放倍率（默认 `1.0f`）。 |
| 属性 | `int TrackedScaleTargetCount { get; }` | 获取当前已追踪的文字缩放目标控件数量。 |
| 属性 | `string CurrentLocale { get; }` | 获取最近一次应用的语言代码。 |
| 方法 | `bool UnregisterFontScaleTarget(Control control)` | 注销指定控件的文字缩放追踪并解除其 `Node.TreeExiting` 信号订阅。 返回：存在并成功注销返回 `true`。 |
| 方法 | `Font? ResolvePrimaryFont(IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides, Func<string, Font?>? fontLoader)` | 按当前已同步语言解析并返回第一个成功加载的字体资源；无可用资源时返回 `null`。 返回：首个成功加载的字体实例，或 `null`。 |
| 方法 | `int ComputeScaledFontSize(int baseSize, float scale, int minSize, int maxSize)` | 按基字号与缩放倍率计算夹取后的整数像素字号（纯托管静态方法，便于单元测试）。 返回：夹取后的目标整数像素字号。 |
| 方法 | `int ResolveScaledFontSize(int baseSize, int minSize, int maxSize)` | 按当前 `GodotLocaleFontStack.CurrentTextScale` 计算给定基准字号的缩放后整数像素字号。 返回：缩放并夹取后的目标像素字号。 |
| 方法 | `IReadOnlyList<string> ResolveFallbackOrder(string? locale, IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides)` | 根据语言代码解析匹配的字体键顺序：先尝试完整语言码（如 `zh-CN` / `zh_CN`），再尝试主语言前缀（如 `zh`），最后回退至默认顺序。 返回：按优先级排列的字体键列表。 |
| 方法 | `string ResolveLocaleFamily(string? locale)` | 将语言代码归一为规范的主语言家族标识（如 `zh_CN` -&gt; `zh`，`en-US` -&gt; `en`）。 返回：小写主语言家族标识；空白时返回空字符串。 |
| 方法 | `void ApplyTextScale(float textScale)` | 按给定缩放倍率同步更新所有已注册控件的字号覆写。 |
| 方法 | `void Bind(ILocalizationService localization)` | 绑定到统一本地化服务，立即按当前语言同步所有已注册字体槽位，并在后续语言切换时自动刷新。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void RegisterFontScaleTarget(Control control, int baseFontSize)` | 注册一个接受统一文字缩放管理的控件及其基准字号，后续调用 `GodotLocaleFontStack.ApplyTextScale(float)` 时自动更新其字号覆写（兼容 `LabelSettings` 隔离克隆）。 重复注册同一控件将就地更新基准字号而不会重复绑定信号。 |
| 方法 | `void RegisterVariation(FontVariation variation, IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides, Func<string, Font?>? fontLoader)` | 注册一个由本栈托管的 `FontVariation` 槽位，每次语言切换时自动按解析出的字体顺序就地刷新其主字体与回退链。 |
| 方法 | `void SetTextScale(float textScale, bool applyToControls)` | 更新全局文字缩放倍率，并可选立即同步所有已注册控件（纯单元测试可传 `applyToControls` = `false`）。 |
| 方法 | `void SyncLocale(string locale)` | 按指定语言代码立即同步所有已注册字体槽位；对尚未成功应用的槽位保留同语言重试能力，并在完成后触发 `GodotLocaleFontStack.LocaleSynced`。 |
| 方法 | `void Unbind()` | 解除与本地化服务的语言变更事件订阅。 |
| 事件 | `event EventHandler<GodotLocaleSyncedEventArgs>? LocaleSynced` | 当 `GodotLocaleFontStack.SyncLocale(string)` 完成一次语言栈同步后触发，参数为规范化后的语言代码。 可供 `GodotTextScaleCoordinator<T1, T2>` 订阅以刷新活跃主题与控件字体。 |
| 事件 | `event EventHandler<GodotTextScaleChangedEventArgs>? TextScaleChanged` | 当 `GodotLocaleFontStack.ApplyTextScale(float)` 或 `GodotLocaleFontStack.SetTextScale(float, bool)` 实际改变 `GodotLocaleFontStack.CurrentTextScale` 后触发。 |

### `GodotLocaleSyncedEventArgs` {#type-gframework-godot-typography-godotlocalesyncedeventargs}

`public sealed class GodotLocaleSyncedEventArgs`

包含 `GodotLocaleFontStack.LocaleSynced` 或 `GodotTextScaleCoordinator<T1, T2>.FontStackSynced` 事件所同步的目标语言代码。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLocaleSyncedEventArgs(string locale)` | 包含 `GodotLocaleFontStack.LocaleSynced` 或 `GodotTextScaleCoordinator<T1, T2>.FontStackSynced` 事件所同步的目标语言代码。 |
| 属性 | `string Locale { get; }` | 获取规范化后的目标语言代码。 |

### `GodotTextScaleChangedEventArgs` {#type-gframework-godot-typography-godottextscalechangedeventargs}

`public sealed class GodotTextScaleChangedEventArgs`

包含 `GodotLocaleFontStack.TextScaleChanged` 事件变更后的最新文字缩放倍率。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTextScaleChangedEventArgs(float textScale)` | 包含 `GodotLocaleFontStack.TextScaleChanged` 事件变更后的最新文字缩放倍率。 |
| 属性 | `float TextScale { get; }` | 获取生效后的文字缩放倍率。 |

### `GodotTextScaleCoordinator` {#type-gframework-godot-typography-godottextscalecoordinator}

`public static class GodotTextScaleCoordinator`

非泛型静态入口与默认工厂，提供开箱即用的内置语义字号表、窗口标题同步默认配置、`LabelSettings` 决策规则以及画布绘制字号钳制工具。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `float GlobalScaleFactor { get; }` | 获取全局基准字号追踪使用的当前缩放系数（默认 `1.0`，随 `GodotTextScaleCoordinator.SetGlobalScaleFactor(float, bool)` 与协调器档位同步更新）。 |
| 属性 | `int TrackedBaseSizeControlCount { get; }` | 获取通过静态 `GodotTextScaleCoordinator.ApplyBaseSize(Control, int, int, int)` 追踪的当前存活控件数量（自动排除已释放与已排队销毁节点）。 |
| 属性 | `IReadOnlyList<string> DefaultWindowTitleTypes { get; }` | 获取默认同步 `title_font` / `title_font_size` 的主题控件类型名称字符串列表（纯托管可测）。 |
| 方法 | `bool TryGetBaseSize(Control control, out int baseFontSize)` | 尝试查询通过静态 `GodotTextScaleCoordinator.ApplyBaseSize(Control, int, int, int)` 为控件记录的 1.0x 基准像素字号。 返回：若该控件已登记基准字号则返回 `true`。 |
| 方法 | `bool UnregisterBaseSize(Control control)` | 显式注销单个控件的全局基准字号弱引用追踪。 返回：成功移除返回 `true`。 |
| 方法 | `GodotLabelSettingsAction DecideLabelSettingsAction(bool hasLabelSettings, bool isAlreadyOwned)` | 判定为 `Label` 应用字号与字体时是否应克隆其 `LabelSettings` 资源以避免修改共享资源（纯托管静态判定方法）。 返回：应当执行的 `GodotLabelSettingsAction` 策略。 |
| 方法 | `GodotTextScaleCoordinator<GodotFontRole, GodotTextScalePreset> CreateDefault(GodotTextScalePreset initialPreset, Func<GodotFontRole, Font?>? roleFontResolver, Func<Font?>? defaultFontResolver, IReadOnlyList<StringName>? regularFontThemeTypes, IReadOnlyList<ValueTuple<StringName, GodotFontRole>>? scaledThemeTypes)` | 使用内置 `GodotFontRole` 与 `GodotTextScalePreset` 枚举创建默认文字缩放协调器， 并默认启用 `GodotFontRole.ConfirmDialogTitle` 对应的窗口/弹窗标题栏同步。 返回：配置完成的默认协调器实例。 |
| 方法 | `GodotTextScalePreset NormalizeDefaultPreset(GodotTextScalePreset preset)` | 规范化默认字号档位枚举值，防止越界反序列化值。 返回：合法档位枚举值。 |
| 方法 | `int ResolveCanvasSize(int baseSize, float scale, int minSize, int maxSize)` | 将画布绘制字号按指定倍率缩放后安全钳制到 `[minSize, maxSize]`。 返回：缩放并钳制后的像素字号。 |
| 方法 | `int ResolveCanvasSize(int baseSize, int minSize, int maxSize)` | 将画布绘制字号安全钳制到合法像素区间 `[minSize, maxSize]`（当区间反转时自动对齐上界）。 返回：安全钳制后的像素字号。 |
| 方法 | `int ResolveDefaultSize(GodotFontRole role, GodotTextScalePreset preset)` | 按内置默认语义阶梯解析指定角色与档位的像素字号。 返回：像素字号。 |
| 方法 | `void ApplyBaseSize(Control control, int baseFontSize, int minSize, int maxSize)` | 为指定控件记录 1.0x 基准像素字号并立即按 `GodotTextScaleCoordinator.GlobalScaleFactor` 应用缩放后的字号覆写； 底层通过弱引用追踪控件，在全局缩放系数变化时自动重算所有存活控件，且绝不阻止已释放控件被垃圾回收。 |
| 方法 | `void ClearGlobalBaseSizeTracking()` | 清空全局静态基准字号弱引用注册表并将 `GodotTextScaleCoordinator.GlobalScaleFactor` 复位为 `1.0`。 |
| 方法 | `void SetGlobalScaleFactor(float scaleFactor, bool applyToControls)` | 更新 `GodotTextScaleCoordinator.GlobalScaleFactor`，自动清理已回收或已释放的控件弱引用，并按需立即同步全部存活控件字号。 |
| 事件 | `event EventHandler? GlobalScaleFactorChanged` | 当 `GodotTextScaleCoordinator.SetGlobalScaleFactor(float, bool)` 实际变更 `GodotTextScaleCoordinator.GlobalScaleFactor` 时触发，供折叠容器与动态排版控件按需重测换行高度。 |

### `GodotTextScaleCoordinator<TRole, TPreset>` {#type-gframework-godot-typography-godottextscalecoordinator-2}

`public sealed class GodotTextScaleCoordinator<TRole, TPreset>`

泛型 UI 语义字号与实时档位缩放协调器： 统一驱动活跃 `Theme` 的默认控件字号、弹窗与窗口标题栏（`Window.title_font` / `title_font_size`）、 已注册 `Control`（含 `LabelSettings` 安全克隆）与 `Window` 的语义角色或自定义基准像素字号， 可与 `GodotLocaleFontStack` 联动同步，并通过可卸载的弱引用委托彻底避免 `Node.TreeExiting` 句柄与闭包泄漏。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTextScaleCoordinator(TPreset initialPreset, TRole defaultBodyRole, Func<TRole, TPreset, int> sizeResolver, Func<TPreset, TPreset>? presetNormalizer, Func<TRole, Font?>? roleFontResolver, Func<Font?>? defaultFontResolver, IReadOnlyList<StringName>? regularFontThemeTypes, IReadOnlyList<ValueTuple<StringName, TRole>>? scaledThemeTypes)` | 初始化 UI 文字缩放协调器。 |
| 属性 | `float CurrentScaleFactor { get; }` | 获取当前档位相对于初始基准档位的正文缩放倍率。 |
| 属性 | `GodotLocaleFontStack? BoundFontStack { get; }` | 获取当前关联的语言字体回退栈；未绑定时为 `null`。 |
| 属性 | `int TrackedControlCount { get; }` | 获取当前已追踪的控件数量。 |
| 属性 | `int TrackedWindowCount { get; }` | 获取当前已追踪的窗口数量。 |
| 属性 | `IReadOnlyList<string> WindowTitleThemeTypes { get; }` | 获取当前配置为同步 `title_font` / `title_font_size` 的主题类型名称列表（纯托管字符串，无原生互操作）。 |
| 属性 | `IReadOnlyList<ValueTuple<string, string, TRole>> RegisteredThemeFontRoles { get; }` | 获取已登记的主题控件特殊字体角色映射只读列表（如 `ConfirmDialogTitle.font`）。 |
| 属性 | `IReadOnlyList<ValueTuple<string, string, TRole>> RegisteredThemeFontSizeProperties { get; }` | 获取已登记的主题控件特殊字号属性映射只读列表（如 `RichTextLabel.bold_font_size`）。 |
| 属性 | `TPreset CurrentPreset { get; }` | 获取当前生效的全局文字字号档位。 |
| 属性 | `TRole? WindowTitleRole { get; }` | 获取已配置的窗口/确认弹窗标题同步语义角色；未启用时为 `null`。 |
| 方法 | `bool TryGetBaseSize(Control control, out int baseFontSize)` | 尝试查询本协调器为指定控件记录的自定义 1.0x 基准像素字号。 返回：若控件已通过 `GodotTextScaleCoordinator<T1, T2>.ApplyBaseSize(Control, int, int, int)` 或自定义基准字号重载登记则返回 `true`。 |
| 方法 | `bool Unregister(Control control)` | 显式注销单个控件的文字缩放追踪并解除其 `Node.TreeExiting` / `Node.TreeEntered` 信号处理器。 返回：成功找到并注销返回 `true`。 |
| 方法 | `bool Unregister(Window window)` | 显式注销单个窗口的标题栏字号追踪并解除其 `Node.TreeExiting` / `Node.TreeEntered` 信号处理器。 返回：成功找到并注销返回 `true`。 |
| 方法 | `float ResolveScaleFactor(TPreset preset)` | 计算指定档位相对于初始基准档位的正文缩放倍率。 返回：正有限缩放倍率。 |
| 方法 | `IDisposable RegisterThemeSyncHook(Action<Theme, TPreset> hook)` | 注册在每次活跃 `Theme` 同步时执行的自定义主题同步钩子，返回释放时自动注销的句柄。 返回：释放时移除该钩子的 `IDisposable` 句柄。 |
| 方法 | `int ResolveCanvasSize(int baseSize, int minSize, int maxSize)` | 根据当前档位相对于初始基准档位的正文缩放倍率，为画布绘制（如 `CanvasItem.DrawString`）解析并钳制像素字号。 返回：按当前文字档位缩放并钳制至 `[minSize, maxSize]` 的像素字号。 |
| 方法 | `int ResolveSize(int baseFontSize, int minSize, int maxSize)` | 按当前档位相对于初始基准档位的缩放倍率，为任意正整数基准像素字号解析并钳制目标像素字号。 返回：缩放并钳制后的整数像素字号。 |
| 方法 | `int ResolveSize(int baseFontSize, TPreset preset, int minSize, int maxSize)` | 按指定档位相对于初始基准档位的缩放倍率，为任意正整数基准像素字号解析并钳制目标像素字号。 返回：缩放并钳制后的整数像素字号。 |
| 方法 | `int ResolveSize(TRole role)` | 解析当前档位下指定语义角色的像素字号。 返回：解析后的像素字号。 |
| 方法 | `int ResolveSize(TRole role, TPreset preset)` | 解析指定档位与语义角色的像素字号。 返回：解析后的像素字号。 |
| 方法 | `int ResolveWindowTitleSize(TPreset? preset)` | 解析窗口/确认弹窗标题栏在指定或当前档位下的像素字号；未配置 `GodotTextScaleCoordinator<T1, T2>.WindowTitleRole` 时回退至默认正文角色。 返回：窗口标题栏像素字号。 |
| 方法 | `void Apply(Control control, int baseFontSize, TRole? fontRole, int minSize, int maxSize)` | 为单个控件应用任意正整数基准像素字号（按当前档位比例缩放并钳制）与可选角色字体， 并登记可卸载的场景树生命周期追踪，以便后续切换档位时同步重算字号。 |
| 方法 | `void Apply(Control control, TRole role)` | 为单个控件应用语义字号与可选角色字体，并登记可卸载的 `Node.TreeExiting` / `Node.TreeEntered` 自动追踪。 |
| 方法 | `void Apply(Control control, TRole sizeRole, TRole fontRole)` | 为单个控件应用正交的字号角色与字体角色（字号由 `sizeRole` 解析，字体由 `fontRole` 解析）， 并登记可卸载的场景树生命周期追踪。 |
| 方法 | `void Apply(Window window, int baseFontSize, TRole? fontRole, int minSize, int maxSize)` | 为单个 `Window` 应用任意正整数基准像素标题字号与可选角色标题字体，并登记可卸载的场景树生命周期追踪。 |
| 方法 | `void Apply(Window window, TRole role)` | 为单个 `Window`（含 `AcceptDialog` / `ConfirmationDialog`）应用标题栏 `title_font` 与 `title_font_size` 覆写，并登记可卸载的场景树生命周期追踪。 |
| 方法 | `void ApplyBaseSize(Control control, int baseFontSize, int minSize, int maxSize)` | 为单个控件记录 1.0x 基准像素字号并立即按当前全局缩放倍率应用； 底层通过 `ConditionalWeakTable<T1, T2>` 与弱引用追踪控件， 在档位切换时自动重算字号并避免泄漏已释放控件。 |
| 方法 | `void ApplyBaseSize(Control control, int baseFontSize, TRole fontRole, int minSize, int maxSize)` | 为单个控件记录 1.0x 基准像素字号与语义角色字体，并随全局缩放系数自动同步。 |
| 方法 | `void ApplyWithFontProvider(Control control, int baseFontSize, Func<Font?>? fontProvider, int minSize, int maxSize)` | 为单个控件应用任意正整数基准像素字号与自定义字体提供器（无需伪造语义角色枚举，且与 `GodotTextScaleCoordinator<T1, T2>.Apply(Control, int, T?, int, int)` 保持零重载歧义）， 并登记可卸载的场景树生命周期追踪以便后续档位切换或字体栈更新时同步重算。 |
| 方法 | `void ApplyWithFontProvider(Control control, TRole sizeRole, Func<Font?>? fontProvider)` | 为单个控件应用语义字号角色与自定义字体提供器（保持非均匀字号阶梯在档位切换时精确重算，且与 `GodotTextScaleCoordinator<T1, T2>.Apply(Control, int, T?, int, int)` 保持零重载歧义），并登记可卸载的场景树生命周期追踪。 |
| 方法 | `void BindFontStack(GodotLocaleFontStack fontStack, bool applyToSceneTree)` | 将本文字缩放协调器与 `GodotLocaleFontStack` 双向联动： 立即把当前档位缩放倍率同步至字体栈，此后档位变化时自动推进字体栈缩放， 且语言字体栈完成 `GodotLocaleFontStack.LocaleSynced` 时自动触发场景树刷新与 `GodotTextScaleCoordinator<T1, T2>.FontStackSynced`。 |
| 方法 | `void ConfigureWindowTitleSync(TRole windowTitleRole, IReadOnlyList<string>? windowTitleThemeTypes)` | 配置窗口与确认弹窗（`Window` / `AcceptDialog` / `ConfirmationDialog`）标题栏字体与字号同步策略。 |
| 方法 | `void ConfigureWindowTitleSync(TRole windowTitleRole, IReadOnlyList<StringName> windowTitleThemeTypes)` | 使用预构造的 `StringName` 集合配置窗口与确认弹窗标题栏字体与字号同步策略。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void RefreshSceneTree()` | 立即按当前档位刷新活跃主题与所有已追踪控件和窗口（例如语言字体栈变更后）。 |
| 方法 | `void RegisterThemeFontRole(string themeType, TRole fontRole, string fontProperty)` | 为活跃 `Theme` 注册指定主题类型与特殊字体属性（例如 `ConfirmDialogTitle` 的展示字体）的角色字体同步。 |
| 方法 | `void RegisterThemeFontSizeProperty(string themeType, string fontSizeProperty, TRole role)` | 为活跃 `Theme` 注册指定主题类型与特殊字号属性名（例如 `RichTextLabel` 的 `bold_font_size` / `normal_font_size`）的自动缩放同步。 |
| 方法 | `void SetPreset(TPreset preset, bool applyToSceneTree)` | 切换全局文字缩放档位，同步更新已绑定的 `GodotLocaleFontStack`、所有活跃主题与已追踪控件/窗口， 并在档位变化时触发 `GodotTextScaleCoordinator<T1, T2>.TextSizeChanged`。 |
| 方法 | `void UnbindFontStack()` | 解除与 `GodotLocaleFontStack` 的事件联动。 |
| 事件 | `event EventHandler<GodotLocaleSyncedEventArgs>? FontStackSynced` | 当已绑定的 `GodotLocaleFontStack` 完成语言切换同步并通知本协调器时触发。 |
| 事件 | `event EventHandler? TextSizeChanged` | 当全局文字档位发生实际变更后触发。 |

### `GodotTextScaleCoordinator<TSizeTier, TFontRole, TPreset>` {#type-gframework-godot-typography-godottextscalecoordinator-3}

`public sealed class GodotTextScaleCoordinator<TSizeTier, TFontRole, TPreset>`

支持正交“字号阶梯（`TSizeTier`）× 字体家族角色（`TFontRole`）”的 UI 文字缩放协调器： 无需将两个独立维度位打包进单一合成枚举，即可直接以 `GodotTextScaleCoordinator<T1, T2, T3>.Apply(Control, T, T2)` 绑定控件， 并复用 `GodotTextScaleCoordinator<T1, T2>` 的全部主题同步、窗口标题同步与场景树自动追踪能力。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTextScaleCoordinator(TPreset initialPreset, TSizeTier defaultBodyTier, Func<TSizeTier, TPreset, int> sizeResolver, Func<TFontRole, Font?>? fontRoleResolver, Func<TPreset, TPreset>? presetNormalizer, Func<Font?>? defaultFontResolver, IReadOnlyList<StringName>? regularFontThemeTypes, IReadOnlyList<ValueTuple<StringName, TSizeTier>>? scaledThemeTypes)` | 支持正交“字号阶梯（`TSizeTier`）× 字体家族角色（`TFontRole`）”的 UI 文字缩放协调器： 无需将两个独立维度位打包进单一合成枚举，即可直接以 `GodotTextScaleCoordinator<T1, T2, T3>.Apply(Control, T, T2)` 绑定控件， 并复用 `GodotTextScaleCoordinator<T1, T2>` 的全部主题同步、窗口标题同步与场景树自动追踪能力。 |
| 属性 | `float CurrentScaleFactor { get; }` | 获取当前档位相对于初始基准档位的正文缩放倍率。 |
| 属性 | `GodotTextScaleCoordinator<TSizeTier, TPreset> Inner { get; }` | 获取底层按字号阶梯工作的协调器（用于高级主题钩子、窗口同步或字体栈绑定）。 |
| 属性 | `int TrackedControlCount { get; }` | 获取当前已追踪的控件数量。 |
| 属性 | `TPreset CurrentPreset { get; }` | 获取当前生效的全局文字字号档位。 |
| 方法 | `bool TryGetBaseSize(Control control, out int baseFontSize)` | 尝试查询本协调器为指定控件记录的自定义 1.0x 基准像素字号。 返回：若该控件已登记自定义基准像素字号则返回 `true`。 |
| 方法 | `bool Unregister(Control control)` | 显式注销单个控件的文字缩放追踪。 返回：成功移除返回 `true`。 |
| 方法 | `Font? ResolveFont(TFontRole fontRole)` | 解析指定字体角色对应的 `Font`（若未提供字体角色解析器则返回 `null`）。 返回：解析得到的字体或 `null`。 |
| 方法 | `IDisposable RegisterThemeFontRole(string themeType, TFontRole fontRole, string fontProperty)` | 注册活跃 `Theme` 上指定主题类型的特殊字体属性与正交字体角色同步。 返回：释放时移除该同步钩子的 `IDisposable` 句柄。 |
| 方法 | `int ResolveSize(TSizeTier sizeTier)` | 解析当前档位下指定字号阶梯的像素字号。 返回：像素字号。 |
| 方法 | `int ResolveSize(TSizeTier sizeTier, TPreset preset)` | 解析指定档位下目标字号阶梯的像素字号。 返回：像素字号。 |
| 方法 | `void Apply(Control control, int baseFontSize, TFontRole fontRole, int minSize, int maxSize)` | 为单个控件应用任意基准像素字号与正交 `fontRole` 字体角色。 |
| 方法 | `void Apply(Control control, TSizeTier sizeTier, TFontRole fontRole)` | 为单个控件应用正交的 `sizeTier` 字号阶梯与 `fontRole` 字体角色， 并登记可卸载的场景树生命周期追踪以便后续档位切换或语言字体更新时自动重算。 |
| 方法 | `void ApplyBaseSize(Control control, int baseFontSize, int minSize, int maxSize)` | 为单个控件记录 1.0x 基准像素字号并随全局缩放系数自动同步（弱引用追踪，不泄漏已释放控件）。 |
| 方法 | `void ApplyBaseSize(Control control, int baseFontSize, TFontRole fontRole, int minSize, int maxSize)` | 为单个控件记录 1.0x 基准像素字号与正交字体角色，并随全局缩放系数自动同步。 |
| 方法 | `void BindFontStack(GodotLocaleFontStack fontStack, bool applyToSceneTree)` | 将内部协调器与 `GodotLocaleFontStack` 双向联动。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void RegisterThemeFontSizeProperty(string themeType, string fontSizeProperty, TSizeTier sizeTier)` | 注册活跃 `Theme` 上指定主题类型的特殊字号属性与字号阶梯同步。 |
| 方法 | `void SetPreset(TPreset preset, bool applyToSceneTree)` | 切换全局文字缩放档位并同步刷新活跃主题与全部已追踪控件。 |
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

### `CollapsibleSectionDrawer` {#type-gframework-godot-ui-collapsiblesectiondrawer}

`public sealed class CollapsibleSectionDrawer`

主题驱动的可折叠分区抽屉（`VBoxContainer`）： 封装顶部切换标题按钮、原生 `GodotCollapsibleContainer` 内容宿主与内层 `CollapsibleSectionDrawer.Body`， 仅在过渡动画期间临时裁剪、展开静止态自动释放 `ClipContents` 并在全局字号缩放或语言变更后自动重测换行高度。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CollapsibleSectionDrawer()` | 无参构造（遵循 Godot 节点生命周期，不在构造函数中实例化子节点；请使用 `CollapsibleSectionDrawer.Create(string, bool, StringName, StringName, StringName)` 工厂）。 |
| 属性 | `bool IsExpanded { get; }` | 获取当前抽屉是否处于展开态。 |
| 属性 | `Button HeaderButton { get; }` | 获取抽屉顶部切换按钮。 |
| 属性 | `GodotCollapsibleContainer ContentHost { get; }` | 获取承载 `CollapsibleSectionDrawer.Body` 的原生可折叠容器宿主。 |
| 属性 | `VBoxContainer Body { get; }` | 获取用于挂载抽屉内容的纵向容器。 |
| 方法 | `CollapsibleSectionDrawer Create(string title, bool initiallyExpanded, StringName? headerVariation, StringName? bodyVariation, StringName? drawerVariation)` | 创建并装配一个主题驱动的可折叠分区抽屉实例。 返回：已完成内部节点树装配的 `CollapsibleSectionDrawer`。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void BindLocalization(ILocalizationService localization)` | 绑定本地化服务以在语言切换后自动重测抽屉正文换行高度。 |
| 方法 | `void RefreshLayout()` | 强制按当前抽屉宽度、字号与正文内容重新测量并刷新展开布局。 |
| 方法 | `void SetExpanded(bool expanded, bool animate)` | 设置抽屉展开状态，并可选以动画过渡。 |
| 方法 | `void SetTitle(string title)` | 更新抽屉标题文本（保留当前展开/收起指示箭头）。 |
| 方法 | `void Toggle()` | 切换展开与收起状态。 |
| 事件 | `event EventHandler? ExpandedChanged` | 当抽屉展开/收起状态变化时触发（可通过 `CollapsibleSectionDrawer.IsExpanded` 读取最新状态）。 |

### `CollapsibleSectionDrawer.MethodName` {#type-gframework-godot-ui-collapsiblesectiondrawer-methodname}

`public class CollapsibleSectionDrawer.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName BuildNodes` | — |
| 字段 | `static readonly StringName Create` | — |
| 字段 | `static readonly StringName RefreshLayout` | — |
| 字段 | `static readonly StringName SetExpanded` | — |
| 字段 | `static readonly StringName SetTitle` | — |
| 字段 | `static readonly StringName Toggle` | — |
| 字段 | `static readonly StringName UpdateHeaderText` | — |

### `CollapsibleSectionDrawer.PropertyName` {#type-gframework-godot-ui-collapsiblesectiondrawer-propertyname}

`public class CollapsibleSectionDrawer.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _body` | — |
| 字段 | `static readonly StringName _contentHost` | — |
| 字段 | `static readonly StringName _expanded` | — |
| 字段 | `static readonly StringName _headerButton` | — |
| 字段 | `static readonly StringName _title` | — |
| 字段 | `static readonly StringName Body` | — |
| 字段 | `static readonly StringName ContentHost` | — |
| 字段 | `static readonly StringName HeaderButton` | — |
| 字段 | `static readonly StringName IsExpanded` | — |

### `CollapsibleSectionDrawer.SignalName` {#type-gframework-godot-ui-collapsiblesectiondrawer-signalname}

`public class CollapsibleSectionDrawer.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `ConfirmDialogArgs` {#type-gframework-godot-ui-confirmdialogargs}

`public sealed class ConfirmDialogArgs`

内置确认对话框的打开参数（标题、正文、按钮文案与危险操作语义）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ConfirmDialogArgs(string Title, string Message, string ConfirmText, string CancelText, bool IsDestructive, string? SecondaryText)` | 内置确认对话框的打开参数（标题、正文、按钮文案与危险操作语义）。 |
| 属性 | `bool HideCancelButton { get; init; }` | 获取一个值，指示是否隐藏取消按钮以单按钮通知/警示模式（Notice / Alert）呈现对话框。 |
| 属性 | `bool IsDestructive { get; init; }` | 指示确认操作是否具有破坏性（如重置存档、放弃进度），开启后默认聚焦取消按钮并应用警示样式。 |
| 属性 | `string CancelText { get; init; }` | 取消按钮显示文本（默认 `"Cancel"`）。 |
| 属性 | `string ConfirmText { get; init; }` | 确认按钮显示文本（默认 `"OK"`）。 |
| 属性 | `string Message { get; init; }` | 对话框正文提示内容。 |
| 属性 | `string Title { get; init; }` | 对话框标题。 |
| 属性 | `string? SecondaryText { get; init; }` | 可选的第三按钮文案（如三态对话框中的“放弃更改”）；为空时渲染标准双按钮确认框。 |
| 方法 | `ConfirmDialogArgs Notice(string title, string message, string confirmText)` | 创建仅包含单个确认按钮的通知/警示对话框参数。 返回：配置为单按钮通知模式的 `ConfirmDialogArgs`。 |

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

### `FontRoleFactory` {#type-gframework-godot-ui-fontrolefactory}

`public static class FontRoleFactory`

三角色字体变体工厂：仅接受 `FontFile` 作为基础字体， 在编译期杜绝 Godot 4 中嵌套 `FontVariation` 导致 OpenType `wght` 轴重置为 `400` 的缺陷。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `FontVariation CreateBodyRole(FontFile baseFont, float weight, IReadOnlyList<Font>? fallbacks)` | 创建正文/说明/对话角色字体（默认字重 `400`）。 返回：正文角色 `FontVariation`。 |
| 方法 | `FontVariation CreateDisplayRole(FontFile baseFont, float weight, IReadOnlyList<Font>? fallbacks)` | 创建标题/展示角色字体（默认字重 `700`）。 返回：标题角色 `FontVariation`。 |
| 方法 | `FontVariation CreateRole(FontFile baseFont, float weight, bool tabularNumerals, IReadOnlyList<Font>? fallbacks)` | 基于单个 `FontFile` 创建单层 `FontVariation` 角色字体。 返回：配置完成的单层 `FontVariation`。 |
| 方法 | `FontVariation CreateTabularRole(FontFile baseFont, float weight, IReadOnlyList<Font>? fallbacks)` | 创建 HUD 计数/计时器等宽数字角色字体（强制开启 `tnum=1` 防止数字跳动）。 返回：等宽数字角色 `FontVariation`。 |

### `FormFieldRole` {#type-gframework-godot-ui-formfieldrole}

`public enum FormFieldRole`

标识表单行内右侧编辑控件的语义宽度角色，用于构造期约束是否允许横向 `ExpandFill` 拉伸。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `BoundedControl` | 受控固定宽度控件（如下拉框、数值微调、开关、色块选择器），禁止无限横向拉伸。 |
| 字段 | `FluidControl` | 弹性文本或滑条控件（如输入框、滑条行），允许在行内横向展开填充。 |

### `GodotAnchoredPopover` {#type-gframework-godot-ui-godotanchoredpopover}

`public class GodotAnchoredPopover`

锚定于目标控件矩形旁的自动防越界浮层容器（`PanelContainer`）： 使用 `GodotUiLayoutMeasure.ComputeClampedPopoverRect(Rect2, Vector2, Rect2, PopoverPlacement, SafeAreaInsets, float)` 与 `GodotUiLayoutMeasure.ResolveLogicalViewportRect(Control)` 按 `GodotAnchoredPopover.Placement` 自动翻转上下或左右停靠位置并夹取在视口安全区内， 支持逐边安全边距、独立的 `ui_cancel`/手柄 B 关闭策略，以及区分外部点击与外部滚轮滚动的关闭控制。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotAnchoredPopover()` | — |
| 属性 | `bool DismissOnCancel { get; set; }` | 获取或设置是否响应 Escape / `ui_cancel` / 手柄 B 取消输入自动关闭（默认 `true`，独立于 `GodotAnchoredPopover.DismissOnOutsideClick`）。 |
| 属性 | `bool DismissOnOutsideClick { get; set; }` | 获取或设置是否在点击浮层外部区域时自动关闭（默认 `true`；不影响取消键/手柄 B 关闭）。 |
| 属性 | `bool DismissOnOutsideScroll { get; set; }` | 获取或设置是否在浮层外部滚动鼠标滚轮时自动关闭（默认 `false`，避免滚动列表时误关浮层）。 |
| 属性 | `float AnchorGap { get; set; }` | 获取或设置浮层与锚点控件之间的间距（像素，默认 `6f`）。 |
| 属性 | `float ViewportMargin { get; set; }` | 获取或设置浮层与视口边缘之间的统一安全留白（像素，默认 `8f`；当设置 `GodotAnchoredPopover.ViewportInsets` 时由逐边边距优先接管）。 |
| 属性 | `HudAvoidRectRegistry? AvoidRegistry { get; set; }` | 获取或设置可选的 HUD 避让矩形注册表；非空时在即时布局与延迟二次夹取完成后自动避开已注册的常驻 HUD 区域（默认 `null`）。 |
| 属性 | `PopoverPlacement Placement { get; set; }` | 获取或设置浮层相对于锚点的首选停靠方向与空间不足时的翻转策略（默认 `PopoverPlacement.BelowOrAbove`）。 |
| 属性 | `SafeAreaInsets? ViewportInsets { get; set; }` | 获取或设置可选的逐边视口安全留白；为空时回退使用四边相等的 `GodotAnchoredPopover.ViewportMargin`。 |
| 方法 | `bool IsScrollWheelButton(MouseButton button)` | 判断鼠标按键是否为滚轮滚动事件（纯托管辅助）。 返回：属于上下左右滚轮时返回 `true`。 |
| 方法 | `bool ShouldDismissOnCancelInput(bool dismissOnCancel, bool isCancelInput)` | 评估键盘/手柄取消输入是否应关闭浮层（纯托管可测试决策函数），与 `GodotAnchoredPopover.DismissOnOutsideClick` 解耦。 返回：应关闭浮层时返回 `true`。 |
| 方法 | `bool ShouldDismissOnOutsideMouseButton(MouseButton button, bool dismissOnOutsideClick, bool dismissOnOutsideScroll)` | 判断浮层外部的鼠标按键事件是否应触发关闭（纯托管可测试决策函数）。 滚轮事件受 `dismissOnOutsideScroll` 控制，其余按键受 `dismissOnOutsideClick` 控制。 返回：应关闭浮层时返回 `true`。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void Dismiss()` | 隐藏浮层并触发 `GodotAnchoredPopover.Dismissed` 事件。 |
| 方法 | `void OnAfterAnchoredLayout()` | 在即时布局与延迟二次夹取完成后调用的扩展点（供子类执行 HUD 避让等最终位置微调）。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void ShowAnchoredTo(Control anchor)` | 相对于指定锚点控件显示并自动定位浮层；锚点已释放或未入树时安全忽略。 |
| 方法 | `void ShowAtAnchorRect(Rect2 anchorRect)` | 相对于指定全局矩形显示并自动定位浮层，并在首帧容器排序收敛后执行受代次保护的延迟二次夹取。 |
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
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ApplyAnchoredLayout` | — |
| 字段 | `static readonly StringName Dismiss` | — |
| 字段 | `static readonly StringName IsScrollWheelButton` | — |
| 字段 | `static readonly StringName OnAfterAnchoredLayout` | — |
| 字段 | `static readonly StringName ReclampAfterLayoutPass` | — |
| 字段 | `static readonly StringName ShouldApplyDeferredReclamp` | — |
| 字段 | `static readonly StringName ShouldDismissOnCancelInput` | — |
| 字段 | `static readonly StringName ShouldDismissOnOutsideMouseButton` | — |
| 字段 | `static readonly StringName ShowAnchoredTo` | — |
| 字段 | `static readonly StringName ShowAtAnchorRect` | — |

### `GodotAnchoredPopover.PropertyName` {#type-gframework-godot-ui-godotanchoredpopover-propertyname}

`public class GodotAnchoredPopover.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _showGeneration` | — |
| 字段 | `static readonly StringName AnchorGap` | — |
| 字段 | `static readonly StringName DismissOnCancel` | — |
| 字段 | `static readonly StringName DismissOnOutsideClick` | — |
| 字段 | `static readonly StringName DismissOnOutsideScroll` | — |
| 字段 | `static readonly StringName Placement` | — |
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
| 方法 | `Color ComputeLuminanceModulate(Color baseModulate, bool hovered, bool focused, bool pressed, float hoverBrightness, float pressedBrightness)` | 根据基准调制色与按钮交互态计算零缩放亮度调制目标色（纯托管数学函数），保留原 Alpha 通道不变。 返回：调制后的目标颜色。 |
| 方法 | `GodotButtonFeedback Attach(BaseButton button, float hoverScale, float pressedScale, Func<bool>? reducedMotion, Action<bool, bool, bool>? render)` | 绑定悬停、聚焦与按压。提供 render 时仅报告三种状态，不改动控件布局。 返回：已有或新建的绑定，调用 Dispose 解除绑定。 |
| 方法 | `GodotButtonFeedback AttachLuminance(BaseButton button, float hoverBrightness, float pressedBrightness, Func<bool>? reducedMotion)` | 绑定零缩放锐利亮度调制反馈预设（通过调整 `CanvasItem.SelfModulate` 实现悬停提亮与按压压暗）， 完全不改动控件 `Scale` 与 `PivotOffset`，彻底避免像素或位图字体的次像素模糊与边缘抖动。 返回：已有或新建的反馈绑定实例。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void Reset()` | 立即取消按压反馈，可在切换减少动态选项时调用。 |

### `GodotCollapsibleContainer` {#type-gframework-godot-ui-godotcollapsiblecontainer}

`public class GodotCollapsibleContainer`

原生 `Container` 可折叠内容宿主：仅在展开/收起补间期间临时开启 `ClipContents` 并按补间高度驱动最小尺寸； 展开静止态立即关闭 `ClipContents` 并经由 `_GetMinimumSize()` 原生透传子内容真实高度， 在 `NotificationSortChildren` 中按宿主宽度同步自动换行并铺满子控件，彻底消除静止裁切与 `AnchorRight` 破坏。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotCollapsibleContainer()` | 无参构造（遵循 Godot 节点生命周期，请通过 `GodotCollapsibleContainer.MountContent(Control, bool)` 挂载唯一子内容）。 |
| 属性 | `Action<float>? BeforeMeasureContent { get; set; }` | 获取或设置在按目标宽度测量子内容前触发的可选预热回调（如自定义排版防断行预处理）。 |
| 属性 | `bool IsAnimating { get; }` | 获取当前是否正处于折叠/展开过渡补间中（仅此期间开启 `ClipContents`）。 |
| 属性 | `bool IsExpanded { get; }` | 获取当前容器逻辑上是否处于展开态。 |
| 属性 | `Control? Content { get; }` | 获取当前挂载的内容子控件；未挂载时为 `null`。 |
| 方法 | `Vector2 _GetMinimumSize()` | 继承自基类或接口文档。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void BindLocalization(ILocalizationService localization)` | 绑定本地化服务以在语言切换时自动重测子内容换行宽度与高度（随进/退树生命周期自动管理订阅，重复调用会安全替换旧绑定）。 |
| 方法 | `void InvalidateContentLayout()` | 清空宽度缓存并强制按当前宿主宽度与字号重新测量子内容布局。 |
| 方法 | `void MountContent(Control content, bool initiallyExpanded)` | 挂载唯一子内容控件并初始化静默展开/折叠状态；若先前已挂载其他内容子节点会先将其从本容器分离（调用方保留旧节点释放权）。 |
| 方法 | `void NotifyContentChanged()` | 标记子内容文案或行结构已变更，立即同步换行宽度并触发容器重测与延迟复核。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SetExpanded(bool expanded, bool animate, float slideOffsetY, Action? onCompleted)` | 切换或设定展开状态，支持补间中途无缝反向、隐藏态零高度起步、暂停/慢动作推进与无障碍减少动态即时落位。 |
| 事件 | `event EventHandler? AnimatedHeightChanged` | 补间步进高度或落位状态变化时触发（供外层浮板实时同步停靠边界）。 |
| 事件 | `event EventHandler? ExpandedHeightChanged` | 展开静止态下子内容测量高度发生显著变化时触发。 |

### `GodotCollapsibleContainer.GodotInternal` {#type-gframework-godot-ui-godotcollapsiblecontainer-godotinternal}

`protected static class GodotCollapsibleContainer.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotCollapsibleContainer.MethodName` {#type-gframework-godot-ui-godotcollapsiblecontainer-methodname}

`public class GodotCollapsibleContainer.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _GetMinimumSize` | — |
| 字段 | `static readonly StringName _Notification` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ApplySteadyState` | — |
| 字段 | `static readonly StringName BindContentSignal` | — |
| 字段 | `static readonly StringName DeferredRefreshLayout` | — |
| 字段 | `static readonly StringName InvalidateContentLayout` | — |
| 字段 | `static readonly StringName KillActiveTween` | — |
| 字段 | `static readonly StringName MeasureContentHeight` | — |
| 字段 | `static readonly StringName MountContent` | — |
| 字段 | `static readonly StringName NotifyContentChanged` | — |
| 字段 | `static readonly StringName OnContentMinSizeChanged` | — |
| 字段 | `static readonly StringName ResolveChildFitRect` | — |
| 字段 | `static readonly StringName ResolveCurrentWidth` | — |
| 字段 | `static readonly StringName ResolveExpandOrCollapseStartHeight` | — |
| 字段 | `static readonly StringName ResolveMinimumHeight` | — |
| 字段 | `static readonly StringName ShouldAnimateTransition` | — |
| 字段 | `static readonly StringName SortContentChild` | — |
| 字段 | `static readonly StringName UnbindContentSignal` | — |

### `GodotCollapsibleContainer.PropertyName` {#type-gframework-godot-ui-godotcollapsiblecontainer-propertyname}

`public class GodotCollapsibleContainer.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _animatedHeight` | — |
| 字段 | `static readonly StringName _animatedOffsetY` | — |
| 字段 | `static readonly StringName _animGeneration` | — |
| 字段 | `static readonly StringName _content` | — |
| 字段 | `static readonly StringName _contentDirty` | — |
| 字段 | `static readonly StringName _contentSignalBound` | — |
| 字段 | `static readonly StringName _expanded` | — |
| 字段 | `static readonly StringName _hasRestingModulate` | — |
| 字段 | `static readonly StringName _isSorting` | — |
| 字段 | `static readonly StringName _lastMeasuredHeight` | — |
| 字段 | `static readonly StringName _lastSortedWidth` | — |
| 字段 | `static readonly StringName _restingModulate` | — |
| 字段 | `static readonly StringName _textScaleBound` | — |
| 字段 | `static readonly StringName _tween` | — |
| 字段 | `static readonly StringName Content` | — |
| 字段 | `static readonly StringName IsAnimating` | — |
| 字段 | `static readonly StringName IsExpanded` | — |

### `GodotCollapsibleContainer.SignalName` {#type-gframework-godot-ui-godotcollapsiblecontainer-signalname}

`public class GodotCollapsibleContainer.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotConfirmDialog` {#type-gframework-godot-ui-godotconfirmdialog}

`public class GodotConfirmDialog`

基于纯 `Control` 的可主题化确认对话框，避免原生 `ConfirmationDialog` 弹出子窗口破坏全屏样式与聚焦。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotConfirmDialog(ConfirmDialogArgs args, UiDialogContext<bool> context, GodotConfirmDialogOptions? options)` | 使用打开参数、布尔结果上下文与可选样式选项初始化双态确认对话框。 |
| 构造函数 | `GodotConfirmDialog(ConfirmDialogArgs args, UiDialogContext<ConfirmDialogChoice> context, GodotConfirmDialogOptions? options)` | 使用打开参数、三态选择上下文与可选样式选项初始化三态确认对话框（支持确认 / 次级操作 / 取消）。 |
| 属性 | `GodotConfirmDialogOptions? DefaultOptions { get; set; }` | 获取或设置可复用的全局默认对话框样式与选项预设； 当构造函数、`GodotConfirmDialog.ShowStandaloneAsync(Node, ConfirmDialogArgs, GodotConfirmDialogOptions, CancellationToken)` 或 `GodotConfirmDialog.ShowNoticeAsync(Node, string, string, string, GodotConfirmDialogOptions, CancellationToken)` 未显式传入 `options` 时自动采用该预设。 |
| 方法 | `bool IsConfirmDebounced(ulong openedAtMsec, ulong nowMsec, int debounceMs)` | 判定当前时间戳是否仍处于打开后的确认防抖保护期内（纯托管可测试辅助）。 返回：仍处于防抖期内应忽略确认点击时返回 `true`。 |
| 方法 | `Control? GetInitialFocusControl()` | 继承自基类或接口文档。 |
| 方法 | `Task ShowNoticeAsync(Node parent, ConfirmDialogArgs args, GodotConfirmDialogOptions? options, CancellationToken cancellationToken)` | 使用指定参数弹出单按钮通知/警示对话框（强制启用 `ConfirmDialogArgs.HideCancelButton`）。 返回：通知对话框关闭时完成的异步任务。 |
| 方法 | `Task ShowNoticeAsync(Node parent, string title, string message, string confirmText, GodotConfirmDialogOptions? options, CancellationToken cancellationToken)` | 弹出仅含单个确认按钮的独立通知/警示对话框（Notice / Alert 模式），等待玩家确认、按取消键或取消令牌触发后自动清理并恢复焦点。 返回：通知对话框关闭时完成的异步任务。 |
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
| 字段 | `static readonly StringName ApplyThemeVariation` | — |
| 字段 | `static readonly StringName BuildVisualTree` | — |
| 字段 | `static readonly StringName CreateActionButton` | — |
| 字段 | `static readonly StringName CreateDefaultPanelStyle` | — |
| 字段 | `static readonly StringName CreateMessageLabel` | — |
| 字段 | `static readonly StringName CreateTitleLabel` | — |
| 字段 | `static readonly StringName GetInitialFocusControl` | — |
| 字段 | `static readonly StringName HandleStandaloneScrimClick` | — |
| 字段 | `static readonly StringName HasNonEmptyStringName` | — |
| 字段 | `static readonly StringName IsConfirmDebounced` | — |
| 字段 | `static readonly StringName IsStandaloneCancelInput` | — |
| 字段 | `static readonly StringName PlayOptionalCue` | — |
| 字段 | `static readonly StringName ResolveFocusedButton` | — |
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
| 属性 | `bool DismissOnScrimClick { get; set; }` | 获取或设置独立模态弹出时点击背景遮罩是否自动取消/关闭对话框（默认 `false`）。 |
| 属性 | `Color StandaloneScrimColor { get; set; }` | 获取或设置独立模态弹出时的背景遮罩颜色（默认半透明黑 `(0, 0, 0, 0.55)`）。 |
| 属性 | `float MaxWidth { get; set; }` | 获取或设置对话框面板最大宽度（像素，默认 `560f`）。 |
| 属性 | `float MinWidth { get; set; }` | 获取或设置对话框面板最小宽度（像素，默认 `420f`）。 |
| 属性 | `IAudioCuePlayer? AudioCuePlayer { get; init; }` | 获取或设置可选的音效播放器，用于在打开、确认或取消时播放已注册提示音。 |
| 属性 | `int ConfirmDebounceMs { get; init; }` | 获取或设置确认/次级按钮打开后的防误触防抖时长（毫秒，默认 `300`；设为 `0` 可禁用）。 |
| 属性 | `int StandaloneLayer { get; set; }` | 获取或设置通过 `GodotConfirmDialog.ShowStandaloneAsync(Node, ConfirmDialogArgs, GodotConfirmDialogOptions, CancellationToken)` 弹出时的独立 `CanvasLayer.Layer`（默认 `100`）。 |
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
| 属性 | `StringName? CancelButtonThemeTypeVariationName { get; set; }` | 获取或设置取消按钮的强类型 `StringName` 主题变体（优先于 `GodotConfirmDialogOptions.CancelButtonThemeTypeVariation`）。 |
| 属性 | `StringName? ConfirmButtonThemeTypeVariationName { get; set; }` | 获取或设置普通确认按钮的强类型 `StringName` 主题变体（优先于 `GodotConfirmDialogOptions.ConfirmButtonThemeTypeVariation`）。 |
| 属性 | `StringName? DestructiveButtonThemeTypeVariationName { get; set; }` | 获取或设置危险确认按钮的强类型 `StringName` 主题变体（优先于 `GodotConfirmDialogOptions.DestructiveButtonThemeTypeVariation`）。 |
| 属性 | `StringName? MessageThemeTypeVariationName { get; set; }` | 获取或设置正文标签的强类型 `StringName` 主题变体（优先于 `GodotConfirmDialogOptions.MessageThemeTypeVariation`）。 |
| 属性 | `StringName? PanelThemeTypeVariationName { get; set; }` | 获取或设置对话框面板的强类型 `StringName` 主题变体（优先于 `GodotConfirmDialogOptions.PanelThemeTypeVariation`）。 |
| 属性 | `StringName? SecondaryButtonThemeTypeVariationName { get; set; }` | 获取或设置三态对话框次级操作按钮的强类型 `StringName` 主题变体（优先于 `GodotConfirmDialogOptions.SecondaryButtonThemeTypeVariation`）。 |
| 属性 | `StringName? TitleThemeTypeVariationName { get; set; }` | 获取或设置标题标签的强类型 `StringName` 主题变体（优先于 `GodotConfirmDialogOptions.TitleThemeTypeVariation`）。 |
| 属性 | `StyleBox? PanelStyle { get; set; }` | 获取或设置可选面板背景样式；为空时使用主题变体或内置深色卡片样式。 |
| 方法 | `GodotConfirmDialogOptions Clone()` | 创建当前选项实例的浅拷贝，便于基于全局默认预设按调用点微调尺寸、文案或音效键而不污染共享预设。 返回：包含相同配置字段的新 `GodotConfirmDialogOptions` 实例。 |
| 方法 | `GodotConfirmDialogOptions FromThemeTokens(GodotThemeTokens tokens, IAudioCuePlayer? audioCuePlayer, string? openCueId, string? confirmCueId, string? cancelCueId)` | 基于指定 `GodotThemeTokens` 构造可复用的确认对话框默认选项预设。 返回：已配置主题卡片面板样式与音频回调的可复用预设实例。 |
| 方法 | `GodotConfirmDialogOptions WithThemeVariations(StringName? panel, StringName? title, StringName? message, StringName? confirmButton, StringName? destructiveButton, StringName? cancelButton, StringName? secondaryButton)` | 创建当前选项的浅拷贝并应用非空强类型 `StringName` 主题变体（如源生成的 `ThemeVariations.*`）， 不修改原实例与全局默认预设。 返回：应用了指定主题变体的新 `GodotConfirmDialogOptions` 实例。 |

### `GodotControlAnchors` {#type-gframework-godot-ui-godotcontrolanchors}

`public static class GodotControlAnchors`

原子化四角固定锚点辅助工具：一步同步写入全部四个锚点与偏移量， 彻底避免裸调用 `Control.SetAnchorsPreset` 遗留过期偏移量导致的控件坍缩或错位。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ControlAnchorLayout ComputeBottomLeft(Vector2 size, float marginX, float marginY)` | 计算锚定到左下角所需的锚点与偏移量（纯托管数学函数）。 返回：完整锚点与偏移布局。 |
| 方法 | `ControlAnchorLayout ComputeBottomRight(Vector2 size, float marginX, float marginY)` | 计算锚定到右下角所需的锚点与偏移量（纯托管数学函数）。 返回：完整锚点与偏移布局。 |
| 方法 | `ControlAnchorLayout ComputeTopLeft(Vector2 size, float marginX, float marginY)` | 计算锚定到左上角所需的锚点与偏移量（纯托管数学函数）。 返回：完整锚点与偏移布局。 |
| 方法 | `ControlAnchorLayout ComputeTopRight(Vector2 size, float marginX, float marginY)` | 计算锚定到右上角所需的锚点与偏移量（纯托管数学函数）。 返回：完整锚点与偏移布局。 |
| 方法 | `Vector2 SanitizeSize(Vector2 size)` | 将控件尺寸规格化为非负有限像素尺寸（纯托管数学函数）。 返回：非负有限尺寸向量。 |
| 方法 | `void PinBottomLeft(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器左下角并同步设置偏移量与增长方向。 |
| 方法 | `void PinBottomLeftFixed(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器左下角，并同步写入 `CustomMinimumSize` 与 `Size` 以防止 `ClipContents` 父容器在首帧前发生裁切。 |
| 方法 | `void PinBottomRight(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器右下角并同步设置偏移量与增长方向。 |
| 方法 | `void PinBottomRightFixed(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器右下角，并同步写入 `CustomMinimumSize` 与 `Size` 以防止 `ClipContents` 父容器在首帧前发生裁切。 |
| 方法 | `void PinTopLeft(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器左上角并同步设置偏移量与增长方向。 |
| 方法 | `void PinTopLeftFixed(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器左上角，并同步写入 `CustomMinimumSize` 与 `Size` 以防止 `ClipContents` 父容器在首帧前发生裁切。 |
| 方法 | `void PinTopRight(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器右上角并同步设置偏移量与增长方向。 |
| 方法 | `void PinTopRightFixed(Control control, Vector2 size, float marginX, float marginY)` | 将控件原子锚定到父容器右上角，并同步写入 `CustomMinimumSize` 与 `Size` 以防止 `ClipContents` 父容器在首帧前发生裁切。 |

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

### `GodotDockedInspectorCard` {#type-gframework-godot-ui-godotdockedinspectorcard}

`public class GodotDockedInspectorCard`

基于纯 C# `DockedCardLayoutSolver` 构建的 Godot 停靠检查卡片容器（`PanelContainer`）： 支持按停靠锚位或目标矩形自动钳位至逻辑视口安全区，并可选接入 `HudAvoidRectRegistry` 动态避让顶部资源栏、小地图与底部操作栏等常驻 HUD 区域。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotDockedInspectorCard()` | — |
| 属性 | `bool ClampSizeToViewport { get; set; }` | 获取或设置是否将超出逻辑视口安全区的卡片尺寸同步夹取至安全区以内（默认 `false`）。 |
| 属性 | `DockedCardAnchor DockAnchor { get; set; }` | 获取或设置首选停靠锚位（默认 `DockedCardAnchor.BottomRight`）。 |
| 属性 | `DockedCardLayoutResult LastLayoutResult { get; }` | 获取最近一次停靠布局求解结果。 |
| 属性 | `float MaxWidth { get; set; }` | 获取或设置卡片内部自动换行标签的最大排版宽度（像素，默认 `360f`）。 |
| 属性 | `float ObstacleGap { get; set; }` | 获取或设置卡片与避让障碍物或目标锚点之间的最小间距（像素，默认 `8f`）。 |
| 属性 | `float ViewportMargin { get; set; }` | 获取或设置卡片距逻辑视口边缘的统一安全留白（像素，默认 `12f`；设置 `GodotDockedInspectorCard.ViewportInsets` 时由逐边留白接管）。 |
| 属性 | `HudAvoidRectRegistry? AvoidRegistry { get; set; }` | 获取或设置可选的 HUD 避让矩形注册表；非空时在布局求解期间自动避开已注册 HUD 区域。 |
| 属性 | `Rect2? TargetAnchorRect { get; set; }` | 获取或设置当 `GodotDockedInspectorCard.DockAnchor` 为 `DockedCardAnchor.AnchorTarget` 时的目标锚点矩形。 |
| 属性 | `SafeAreaInsets? ViewportInsets { get; set; }` | 获取或设置可选的逐边视口安全留白；为空时回退使用四边相等的 `GodotDockedInspectorCard.ViewportMargin`。 |
| 方法 | `DockedCardLayoutResult ComputeDockedLayout(Vector2 cardSize, Rect2 viewportRect, DockedCardAnchor anchor, SafeAreaInsets? viewportInsets, float viewportMargin, float obstacleGap, HudAvoidRectRegistry? avoidRegistry, Rect2? targetRect, bool clampSizeToViewport)` | 使用 `DockedCardLayoutSolver` 计算卡片在逻辑视口安全区与可选 `HudAvoidRectRegistry` 约束下的停靠矩形（纯托管可测试数学函数）。 返回：布局求解结果。 |
| 方法 | `Rect2 ToRect2(UiLayoutRect rect)` | 将无头 `UiLayoutRect` 转换为 Godot `Rect2`。 返回：等价的 `Rect2`。 |
| 方法 | `UiLayoutRect ToLayoutRect(Rect2 rect)` | 将 Godot `Rect2` 转换为无头 `UiLayoutRect`。 返回：等价的 `UiLayoutRect`。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void Dispose(bool disposing)` | 继承自基类或接口文档。 |
| 方法 | `void HideCard()` | 隐藏停靠检查卡并失效待执行的延迟二次重排。 |
| 方法 | `void RefreshLayout()` | 按当前逻辑视口尺寸与已注册 HUD 避让区立即重算并应用卡片位置与尺寸。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void ShowDocked(Rect2? targetRect)` | 显示停靠检查卡并在即时布局及下一帧容器测量收敛后执行停靠与 HUD 避让求解。 |

### `GodotDockedInspectorCard.GodotInternal` {#type-gframework-godot-ui-godotdockedinspectorcard-godotinternal}

`protected static class GodotDockedInspectorCard.GodotInternal`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | — |
| 方法 | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| 方法 | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| 方法 | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotDockedInspectorCard.MethodName` {#type-gframework-godot-ui-godotdockedinspectorcard-methodname}

`public class GodotDockedInspectorCard.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName Dispose` | — |
| 字段 | `static readonly StringName HideCard` | — |
| 字段 | `static readonly StringName OnViewportResized` | — |
| 字段 | `static readonly StringName RefreshLayout` | — |
| 字段 | `static readonly StringName RefreshLayoutIfCurrent` | — |

### `GodotDockedInspectorCard.PropertyName` {#type-gframework-godot-ui-godotdockedinspectorcard-propertyname}

`public class GodotDockedInspectorCard.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _layoutGeneration` | — |
| 字段 | `static readonly StringName ClampSizeToViewport` | — |
| 字段 | `static readonly StringName DockAnchor` | — |
| 字段 | `static readonly StringName MaxWidth` | — |
| 字段 | `static readonly StringName ObstacleGap` | — |
| 字段 | `static readonly StringName ViewportMargin` | — |

### `GodotDockedInspectorCard.SignalName` {#type-gframework-godot-ui-godotdockedinspectorcard-signalname}

`public class GodotDockedInspectorCard.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotFocusHelper` {#type-gframework-godot-ui-godotfocushelper}

`public static class GodotFocusHelper`

Godot 模态焦点陷阱与焦点保存/恢复辅助工具： 支持在活动模态子树内循环 Tab / Shift+Tab 焦点、在打开前保存当前焦点控件， 并在关闭时按“先前焦点 -&gt; 下层活动 UI -&gt; `SceneMountRoot` 下 HUD 控件”顺序安全恢复焦点。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool CanReceiveFocus(Control? control)` | 判断控件当前是否有效、在场景树内可见（含全部祖先 `CanvasLayer.Visible`）、未被禁用且允许接收焦点。 返回：可安全调用 `Control.GrabFocus()` 时返回 `true`。 |
| 方法 | `bool FocusFirstControl(Node root)` | 将焦点聚焦到指定子树的首选初始控件或首个可聚焦控件。 返回：成功聚焦到某个控件返回 `true`。 |
| 方法 | `bool HandleFocusTrapInput(Node modalRoot, InputEvent inputEvent)` | 拦截模态子树内的 Tab / Shift+Tab（`ui_focus_next` / `ui_focus_prev`）以及方向焦点导航 （`ui_up` / `ui_down` / `ui_left` / `ui_right`）输入事件并执行焦点陷阱约束。 返回：已消费该事件并在模态内保持焦点时返回 `true`。 |
| 方法 | `bool RestoreFocusOrFallback(Control? previousOwner, Node? fallbackRoot, Node? sceneMountRoot, Node? viewportContext)` | 在模态关闭后尝试恢复先前焦点；若原焦点已失效或不可见，依次回退至 `fallbackRoot` 与 `sceneMountRoot`（例如挂载于玩法场景根节点下的 HUD 控件），全部不可用时释放残留无效焦点。 当焦点离开文本输入控件时同步在非无头环境下关闭窗口 IME，防止残余输入法状态拦截后续快捷键。 返回：成功恢复到有效焦点控件返回 `true`。 |
| 方法 | `bool TryCycleFocusInSubtree(Node modalRoot, bool backwards)` | 在模态子树内将焦点向前（Tab）或向后（Shift+Tab）循环移动一个位置；若当前焦点落在子树外则强制拉回子树首/末控件。 返回：成功将焦点移动至子树内有效控件时返回 `true`。 |
| 方法 | `Control? CaptureFocusOwner(Node? contextNode)` | 捕获当前视口中有效的焦点持有控件，供模态打开前保存。 返回：当前有效焦点控件；无焦点或未入树时返回 `null`。 |
| 方法 | `IDisposable AttachFocusScrollTracking(ScrollContainer scrollContainer, IEnumerable<Control>? controls)` | 以纯事件驱动方式将焦点变更绑定到 `ScrollContainer.EnsureControlVisible(Control)`： 当 `controls` 为空时订阅 `Viewport.GuiFocusChanged`（O(深度) 祖先检查，零逐帧开销、零全树 DFS）； 提供 `controls` 时订阅各控件的 `Control.FocusEntered`； 在容器触发 `Node.TreeExiting` 或释放返回句柄时自动解绑全部信号。 返回：可用于提前解除事件绑定的 `IDisposable` 句柄。 |
| 方法 | `int ComputeNextFocusIndex(int currentIndex, int count, bool backwards)` | 计算循环焦点列表中下一个焦点目标的索引（纯托管数学函数）。 返回：下一个焦点索引；候选列表为空时返回 `-1`。 |
| 方法 | `IReadOnlyList<Control> CollectFocusableControls(Node root, bool includeClickOnly)` | 按前序遍历收集子树内所有可键盘聚焦的控件列表。 返回：可聚焦控件只读列表。 |
| 方法 | `TControl? SelectRestorableFocusTarget<TControl>(TControl? previousOwner, IEnumerable<TControl>? fallbackControls, IEnumerable<TControl>? sceneHudControls, Func<TControl, bool> canFocus)` | 从一组候选焦点索引中选出首个仍可接收焦点的项，体现“先前焦点 -&gt; 回退视图 -&gt; SceneMountRoot HUD”的确定性优先级（纯托管辅助）。 返回：选中的焦点目标；无可用目标时返回 `null`。 |
| 方法 | `void EnableHorizontalFocusChain(IReadOnlyList<Control> controls, bool wrap)` | 为一组横向排列控件启用显式左右焦点邻居链（`FocusNeighborLeft` / `FocusNeighborRight`）。 |
| 方法 | `void EnableVerticalFocusChain(IReadOnlyList<Control> controls, bool wrap)` | 为一组纵向排列控件启用显式上下焦点邻居链（`FocusNeighborTop` / `FocusNeighborBottom`）。 |
| 方法 | `void WireFocusColumn(IReadOnlyList<Control> controls, bool wrap)` | 为一组纵向控件同时连接上下方向焦点链与 `FocusNext`/`FocusPrevious` 顺序焦点链。 |
| 方法 | `void WireFocusRow(IReadOnlyList<Control> controls, bool wrap)` | 为一组横向控件同时连接左右方向焦点链与 `FocusNext`/`FocusPrevious` 顺序焦点链。 |
| 方法 | `void WireHorizontalTabsAndFooter(IReadOnlyList<Control> tabs, IReadOnlyList<Control> footerButtons, IReadOnlyList<Control>? bodyControls, bool wrapHorizontal)` | 为“顶部横向标签栏 + 可选主体控件链 + 底部横向操作栏”自动连线方向焦点图， 确保手柄与键盘用户可在标签页、内容区与页脚按钮之间确定性往返导航。 |
| 方法 | `void WireTabPageBridge(IReadOnlyList<Control> tabs, IReadOnlyList<Control>? pageControls, IReadOnlyList<Control> footerButtons, bool wrapHorizontal)` | 将顶部页签栏、当前页正文控件与页脚按钮桥接为统一的方向+顺序焦点图（`Tab` 与方向键一致）。 |
| 方法 | `void WireVerticalActionsAndFooter(IReadOnlyList<Control> actions, IReadOnlyList<Control> footerButtons, bool wrapVertical, bool wrapFooterHorizontal)` | 为“纵向动作按钮链 + 横向底部操作栏”自动连线方向焦点图， 确保纵向列表末项向下平滑进入底部栏、底部栏各按钮向上精准返回纵向列表末项。 |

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
| 方法 | `GodotInputGlyphResolver RegisterGlyph(string actionName, ControllerGlyphFamily family, string glyphKey)` | 为指定动作和统一手柄布局家族（`ControllerGlyphFamily`）注册显式图标键覆写。 返回：当前解析器实例，便于链式配置。 |
| 方法 | `GodotInputGlyphResolver RegisterGlyph(string actionName, GodotControllerFamily family, string glyphKey)` | 为指定动作和控制器家族注册显式图标键覆写。 返回：当前解析器实例，便于链式配置。 |
| 方法 | `string GetFamilyPrefix(GodotControllerFamily family)` | 获取控制器家族对应的规范化图标键前缀。 返回：小写 ASCII 前缀标识。 |
| 方法 | `string ResolveGlyphKey(string actionName, ControllerGlyphFamily family)` | 解析指定输入动作在给定统一手柄布局家族（`ControllerGlyphFamily`）下的图标键。 返回：解析得到的图标键。 |
| 方法 | `string ResolveGlyphKey(string actionName, GodotControllerFamily family)` | 解析指定输入动作在给定控制器家族下的图标键。 返回：优先返回精确的家族覆写键；当 `family` 为 `GodotControllerFamily.SteamDeck` 或 `GodotControllerFamily.GenericGamepad` 且未单独覆写时，回退复用统一 Xbox 布局 （`ControllerGlyphFamily.Xbox`）的覆写键；其次返回通用默认覆写键；否则返回规范化格式 `"{familyPrefix}.{actionName}"`（例如 `"ps.ui_accept"`）。 |

### `GodotModalShell` {#type-gframework-godot-ui-godotmodalshell}

`public sealed class GodotModalShell`

槽位驱动的统一 Godot 模态弹窗外壳： 通过极薄装配在任意宿主 `Control` 上自动提供全屏原子锚点（`SetAnchorsAndOffsetsPreset`）、 可选遮罩层、居中卡片槽位（`GodotModalShell.Card`）、`720p + ExtraLarge` / `1280×800` 视口自适应钳位、 焦点捕获/恢复、`GodotUiMotion.AnimatePopup(Control, bool, double, float, float)` 与退树自动解绑，同时兼容 `IUiService` 路由与局内子弹窗。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `CenterContainer Center { get; }` | 获取内部居中布局容器。 |
| 属性 | `ColorRect? Backdrop { get; }` | 获取可选全屏半透明遮罩层（未启用时为 `null`）。 |
| 属性 | `PanelContainer Card { get; }` | 获取供业务填充标题/正文/底栏的居中卡片面板槽位。 |
| 属性 | `UiSubscriptionScope Scope { get; }` | 获取与宿主进/退树生命周期自动联动的订阅作用域。 |
| 方法 | `bool HandleCancel()` | 处理取消动作（先尝试前置钩子，再按 `DismissOnCancel` 释放模态栈条目并通知关闭回调）。 返回：若本次取消已被消费则返回 `true`。 |
| 方法 | `GodotModalShell Build(Control host, GodotModalShellSpec? spec, UiModalStackCoordinator? stackCoordinator, Action? onDismissRequested, Func<bool>? beforeCancel)` | 在指定宿主 `Control` 上构建并绑定模态外壳。 返回：装配完成的 `GodotModalShell` 控制器。 |
| 方法 | `void ClampToViewport()` | 按当前逻辑视口尺寸与档位钳位卡片尺寸，避免在 1280×720+ExtraLarge 或 1280×800 下溢出。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void OnClose()` | 执行关闭流程：仅移出本外壳成功注册的局内模态栈条目并按需恢复打开前焦点。 |
| 方法 | `void OnOpen(Control? initialFocus)` | 执行打开流程：捕获焦点、钳位卡片至视口安全区、压入局内模态栈并播放入场弹窗动效。 |

### `GodotModalShellSpec` {#type-gframework-godot-ui-godotmodalshellspec}

`public sealed class GodotModalShellSpec`

配置 `GodotModalShell` 视觉槽位、尺寸钳位档位、遮罩点击与焦点的不可变规格。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotModalShellSpec(StringName? CardVariation, ModalWidthTier WidthTier, Vector2 PreferredSize, float ViewportMargin, bool ShowBackdropScrim, Color? BackdropColor, bool DismissOnBackdropClick, bool DismissOnCancel, bool AnimateEntrance, bool CaptureAndRestoreFocus, string? ModalId, PauseGroup? PauseGroup, IAudioCuePlayer? AudioCuePlayer)` | 配置 `GodotModalShell` 视觉槽位、尺寸钳位档位、遮罩点击与焦点的不可变规格。 |
| 属性 | `bool AnimateEntrance { get; init; }` | 打开时是否自动执行无障碍感知的 `GodotUiMotion.AnimatePopup(Control, bool, double, float, float)` 入场动效。 |
| 属性 | `bool CaptureAndRestoreFocus { get; init; }` | 打开/关闭时是否自动捕获并恢复先前焦点控件。 |
| 属性 | `bool DismissOnBackdropClick { get; init; }` | 点击遮罩空白处是否触发关闭回调。 |
| 属性 | `bool DismissOnCancel { get; init; }` | 按下 `ui_cancel` / `Esc` 是否触发关闭回调。 |
| 属性 | `bool ShowBackdropScrim { get; init; }` | 是否自动构建全屏半透明遮罩层（通过 `IUiService` 路由遮罩托管时可设为 `false`）。 |
| 属性 | `Color? BackdropColor { get; init; }` | 遮罩背景颜色（为空时使用 `GodotThemeTokens.OverlayScrim` 默认值）。 |
| 属性 | `float ViewportMargin { get; init; }` | 卡片距逻辑视口四边的安全留白（像素，默认 `24f`）。 |
| 属性 | `IAudioCuePlayer? AudioCuePlayer { get; init; }` | 可选按钮音频提示播放器（传入时自动绑定树内按钮音效）。 |
| 属性 | `ModalWidthTier WidthTier { get; init; }` | 可选模态宽度档位（用于与 `GodotUiLayoutMeasure` 协同夹取宽度）。 |
| 属性 | `PauseGroup? PauseGroup { get; init; }` | 可选局内模态暂停分组。 |
| 属性 | `string? ModalId { get; init; }` | 可选局内模态标识（配合 `UiModalStackCoordinator` 使用）。 |
| 属性 | `StringName? BackdropVariation { get; init; }` | 获取或设置可选遮罩面板的主题变体名称；配置后不再强制覆写默认硬编码暗色遮罩， 改由主题变体承载遮罩样式（仅在显式提供 `GodotModalShellSpec.BackdropColor` 时叠底颜色）。 |
| 属性 | `StringName? CardVariation { get; init; }` | 卡片面板的主题变体名称（例如 `ThemeVariations.PanelElevated`）。 |
| 属性 | `Vector2 PreferredSize { get; init; }` | 卡片期望逻辑尺寸（传 `Vector2.Zero` 时自动按内容测量）。 |
| 方法 | `GodotModalShellSpec WithUiRootManagedHost()` | 返回适用于 `GodotUiRoot` 托管模态视图的规格副本： 一键关闭由路由宿主统一接管的遮罩、遮罩点击关闭、取消键关闭与焦点捕获/恢复 4 项冲突开关。 返回：已关闭 4 项冲突开关的规格副本。 |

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

有界量化样式盒缓存（默认上限 `GodotStyleBoxCache.DefaultCapacity` = 512 条）： 支持 `StyleBoxFlat`、`StyleBoxTexture` 与 `StyleBoxEmpty` 的量化复用， 将颜色按 8-bit RGBA、边距与阴影偏移按 0.5px 量化后复用样式盒实例，消除高频 UI 刷新中的重复对象分配， 超出上限时按 FIFO 顺序淘汰最早条目并支持 `GodotStyleBoxCache.Clear()` 显式清空。

> 线程安全约定：本缓存供 Godot 主线程串行访问；多线程场景需由调用方外部同步。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotStyleBoxCache(int capacity)` | 初始化有界量化样式盒缓存。 |
| 属性 | `int Capacity { get; }` | 获取每类样式盒的缓存最大容量上限。 |
| 属性 | `int Count { get; }` | 获取当前已缓存的全部样式盒总数（含 Flat / Texture / Empty）。 |
| 属性 | `long Hits { get; }` | 获取累计命中次数。 |
| 属性 | `long Misses { get; }` | 获取累计未命中（新建）次数。 |
| 方法 | `StyleBoxEmpty GetOrCreate(in GodotStyleBoxEmptySpec spec)` | 按空白样式规格获取或创建量化缓存的 `StyleBoxEmpty`。 返回：复用或新建的 `StyleBoxEmpty` 实例。 |
| 方法 | `StyleBoxFlat GetOrCreate(in GodotStyleBoxSpec spec)` | 按样式规格获取或创建量化缓存的 `StyleBoxFlat`。 返回：复用或新建的 `StyleBoxFlat` 实例。 |
| 方法 | `StyleBoxTexture GetOrCreate(in GodotStyleBoxTextureSpec spec)` | 按九宫格纹理样式规格获取或创建量化缓存的 `StyleBoxTexture`。 返回：复用或新建的 `StyleBoxTexture` 实例。 |
| 方法 | `void Clear()` | 清空全部缓存条目并重置统计计数。 |
| 字段 | `const int DefaultCapacity` | 默认缓存上限条目数（512）。 |

### `GodotStyleBoxEmptySpec` {#type-gframework-godot-ui-godotstyleboxemptyspec}

`public readonly struct GodotStyleBoxEmptySpec`

描述仅配置内容内边距的无绘制空白样式盒（`StyleBoxEmpty`）规格。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `float PadBottom { get; init; }` | 获取或初始化底部内容内边距（像素）。 |
| 属性 | `float PadLeft { get; init; }` | 获取或初始化左侧内容内边距（像素）。 |
| 属性 | `float PadRight { get; init; }` | 获取或初始化右侧内容内边距（像素）。 |
| 属性 | `float PadTop { get; init; }` | 获取或初始化顶部内容内边距（像素）。 |
| 方法 | `GodotStyleBoxEmptySpec Normalize()` | 返回将各边内边距规范化为非负有限数值后的副本。 返回：规范化后的空白样式盒规格。 |
| 方法 | `GodotStyleBoxEmptySpec Uniform(float padX, float padY)` | 使用对称水平与垂直内边距快速构造空白样式盒规格。 返回：构造好的 `GodotStyleBoxEmptySpec`。 |

### `GodotStyleBoxFactory` {#type-gframework-godot-ui-godotstyleboxfactory}

`public static class GodotStyleBoxFactory`

基于 `GodotThemeTokens` 构造一致的 `StyleBoxFlat` 与运行期 `Theme` 的样式工厂。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `float ApplyPaddingFloor(float padding, int borderWidth, float minClearance)` | 对单边内容内边距施加边框安全下限（`padding >= borderWidth + minClearance`）， 防止粗描边在运行时挤占或裁切容器内部文本与图标（纯托管数学函数）。 返回：满足边框安全下限后的最终内边距。 |
| 方法 | `StyleBoxEmpty CreateEmpty(float padX, float padY)` | 使用对称水平与垂直内边距创建无绘制空白样式盒。 返回：配置完成的 `StyleBoxEmpty` 实例。 |
| 方法 | `StyleBoxEmpty CreateEmpty(in GodotStyleBoxEmptySpec spec)` | 根据结构化 `GodotStyleBoxEmptySpec` 构造空白样式盒。 返回：配置完成的 `StyleBoxEmpty` 实例。 |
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
| 方法 | `StyleBoxTexture CreateTexture(in GodotStyleBoxTextureSpec spec)` | 根据结构化 `GodotStyleBoxTextureSpec` 构造支持九宫格切片、区域裁切、轴向拉伸与外扩边距的 `StyleBoxTexture`。 返回：配置完成的 `StyleBoxTexture` 实例。 |
| 方法 | `Theme BuildTheme(GodotThemeTokens tokens, Font? defaultFont)` | 根据主题令牌与可选默认字体生成可直接挂载到根控件的 `Theme`。 返回：配置好面板、按钮、标签与输入框样式的 `Theme`。 |

### `GodotStyleBoxSpec` {#type-gframework-godot-ui-godotstyleboxspec}

`public readonly struct GodotStyleBoxSpec`

描述支持逐边边框、圆角、内边距（带可选 `padding >= border + 2` 下限保护）与投影的扁平样式盒规格。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotStyleBoxSpec()` | 初始化默认规格（启用 `GodotStyleBoxSpec.EnforcePaddingFloor`）。 |
| 属性 | `bool DrawCenter { get; init; }` | 获取或初始化是否绘制背景填充中心区域（默认 `true`；设为 `false` 可构建纯描边框）。 |
| 属性 | `bool EnforcePaddingFloor { get; init; }` | 获取或初始化是否对存在边框的各边强制应用 `padding >= border + 2` 安全下限（默认 `true`）。 |
| 属性 | `Color Background { get; init; }` | 获取或初始化填充背景色。 |
| 属性 | `Color Border { get; init; }` | 获取或初始化边框色。 |
| 属性 | `Color ShadowColor { get; init; }` | 获取或初始化阴影颜色（默认透明）。 |
| 属性 | `float ExpandMarginBottom { get; init; }` | 获取或初始化底部外扩边距（像素，默认 `0f`）。 |
| 属性 | `float ExpandMarginLeft { get; init; }` | 获取或初始化左侧外扩边距（像素，默认 `0f`）。 |
| 属性 | `float ExpandMarginRight { get; init; }` | 获取或初始化右侧外扩边距（像素，默认 `0f`）。 |
| 属性 | `float ExpandMarginTop { get; init; }` | 获取或初始化顶部外扩边距（像素，默认 `0f`）。 |
| 属性 | `float PadBottom { get; init; }` | 获取或初始化底部内容内边距（像素）。 |
| 属性 | `float PadLeft { get; init; }` | 获取或初始化左侧内容内边距（像素）。 |
| 属性 | `float PadRight { get; init; }` | 获取或初始化右侧内容内边距（像素）。 |
| 属性 | `float PadTop { get; init; }` | 获取或初始化顶部内容内边距（像素）。 |
| 属性 | `int BorderBottom { get; init; }` | 获取或初始化下边框宽度（像素）。 |
| 属性 | `int BorderLeft { get; init; }` | 获取或初始化左边框宽度（像素）。 |
| 属性 | `int BorderRight { get; init; }` | 获取或初始化右边框宽度（像素）。 |
| 属性 | `int BorderTop { get; init; }` | 获取或初始化上边框宽度（像素）。 |
| 属性 | `int CornerDetail { get; init; }` | 获取或初始化圆角细分段数（默认 `8`，最小 `1`）。 |
| 属性 | `int CornerRadius { get; init; }` | 获取或初始化四角圆角半径（像素）。 |
| 属性 | `int ShadowSize { get; init; }` | 获取或初始化阴影模糊半径（像素，默认 `0`）。 |
| 属性 | `Vector2 ShadowOffset { get; init; }` | 获取或初始化阴影偏移量（像素）。 |
| 方法 | `GodotStyleBoxSpec Normalize()` | 返回已对四边应用 `padding >= border + 2` 下限规范化后的副本。 返回：规范化后的样式规格。 |
| 方法 | `GodotStyleBoxSpec Uniform(Color background, Color border, int borderWidth, int cornerRadius, float padX, float padY, bool enforcePaddingFloor)` | 使用四边统一边框与对称内边距快速构造样式规格。 返回：构造好的 `GodotStyleBoxSpec`。 |

### `GodotStyleBoxTextureSpec` {#type-gframework-godot-ui-godotstyleboxtexturespec}

`public readonly struct GodotStyleBoxTextureSpec`

描述支持九宫格切片边距、区域裁切、轴向拉伸模式、外扩边距与内容内边距的纹理样式盒（`StyleBoxTexture`）规格。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotStyleBoxTextureSpec()` | 初始化默认九宫格纹理样式盒规格。 |
| 属性 | `bool DrawCenter { get; init; }` | 获取或初始化是否绘制九宫格中心区域（默认 `true`）。 |
| 属性 | `Color ModulateColor { get; init; }` | 获取或初始化纹理颜色调制（默认不透明白 `Colors.White`）。 |
| 属性 | `float ExpandMarginBottom { get; init; }` | 获取或初始化底部外扩边距（像素，默认 `0f`）。 |
| 属性 | `float ExpandMarginLeft { get; init; }` | 获取或初始化左侧外扩边距（像素，默认 `0f`）。 |
| 属性 | `float ExpandMarginRight { get; init; }` | 获取或初始化右侧外扩边距（像素，默认 `0f`）。 |
| 属性 | `float ExpandMarginTop { get; init; }` | 获取或初始化顶部外扩边距（像素，默认 `0f`）。 |
| 属性 | `float PadBottom { get; init; }` | 获取或初始化底部内容内边距（像素；负值表示沿用 `GodotStyleBoxTextureSpec.TextureMarginBottom`，默认 `-1f`）。 |
| 属性 | `float PadLeft { get; init; }` | 获取或初始化左侧内容内边距（像素；负值表示沿用 `GodotStyleBoxTextureSpec.TextureMarginLeft`，默认 `-1f`）。 |
| 属性 | `float PadRight { get; init; }` | 获取或初始化右侧内容内边距（像素；负值表示沿用 `GodotStyleBoxTextureSpec.TextureMarginRight`，默认 `-1f`）。 |
| 属性 | `float PadTop { get; init; }` | 获取或初始化顶部内容内边距（像素；负值表示沿用 `GodotStyleBoxTextureSpec.TextureMarginTop`，默认 `-1f`）。 |
| 属性 | `float TextureMarginBottom { get; init; }` | 获取或初始化九宫格底部纹理切片边距（像素）。 |
| 属性 | `float TextureMarginLeft { get; init; }` | 获取或初始化九宫格左侧纹理切片边距（像素）。 |
| 属性 | `float TextureMarginRight { get; init; }` | 获取或初始化九宫格右侧纹理切片边距（像素）。 |
| 属性 | `float TextureMarginTop { get; init; }` | 获取或初始化九宫格顶部纹理切片边距（像素）。 |
| 属性 | `Rect2 RegionRect { get; init; }` | 获取或初始化源纹理子区域矩形（默认空矩形表示使用整张纹理）。 |
| 属性 | `StyleBoxTexture.AxisStretchMode AxisStretchHorizontal { get; init; }` | 获取或初始化水平轴拉伸模式（默认 `AxisStretchMode.Stretch`）。 |
| 属性 | `StyleBoxTexture.AxisStretchMode AxisStretchVertical { get; init; }` | 获取或初始化垂直轴拉伸模式（默认 `AxisStretchMode.Stretch`）。 |
| 属性 | `Texture2D? Texture { get; init; }` | 获取或初始化源纹理资源。 |
| 方法 | `GodotStyleBoxTextureSpec Normalize()` | 返回将非有限数值与负值切片边距规范化后的副本。 返回：规范化后的纹理样式盒规格。 |
| 方法 | `GodotStyleBoxTextureSpec UniformNineSlice(Texture2D? texture, float patchMargin, float padX, float padY, Rect2 regionRect, StyleBoxTexture.AxisStretchMode axisStretchHorizontal, StyleBoxTexture.AxisStretchMode axisStretchVertical)` | 使用四边统一九宫格切片边距快速构造纹理样式盒规格。 返回：构造好的 `GodotStyleBoxTextureSpec`。 |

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
| 属性 | `Action<Control, float>? ExitCardAnimator { get; set; }` | 获取或设置可选的自定义退出动画回调（参数为退出中卡片与归一化剩余进度 `0..1`）；为空时执行默认平滑淡出。 |
| 属性 | `Action<Control, ToastMessage>? CardUpdater { get; set; }` | 获取或设置可选自定义轻提示卡片原地更新委托； 当使用 `GodotToastStack.CardFactory` 创建的自定义卡片因去重键刷新内容时，优先调用此委托原地更新而不销毁重建节点。 |
| 属性 | `Control? HostControl { get; set; }` | 获取或设置可选的外部 `Control` 挂载宿主； 设置后提示栈容器将挂载到该 `Control` 下，而非直接挂载在本 `CanvasLayer` 下。 |
| 属性 | `double ExitHoldDurationSeconds { get; set; }` | 获取或设置退出动画占位槽时长（秒，转发至 `ToastQueueController.ExitHoldDurationSeconds`）。 |
| 属性 | `float MaxCorridorHeightPx { get; set; }` | 获取或设置走廊最大像素高度预算（转发至 `ToastQueueController.MaxCorridorHeightPx`）。 |
| 属性 | `Func<ToastMessage, GodotThemeTokens, Control>? CardFactory { get; set; }` | 获取或设置可选自定义轻提示卡片工厂；为空时使用默认主题卡片。 |
| 属性 | `Func<ToastSeverity, StringName?>? CardThemeVariationResolver { get; set; }` | 获取或设置可选的主题变体解析委托；返回非空变体名时默认卡片优先应用该 `ThemeTypeVariation`（遵循主题 SSOT）， 不再注入内联样式盒覆写；返回空或未配置时回退至按 `GodotThemeTokens` 缓存的 4 级 `StyleBoxFlat`。 |
| 属性 | `int MaxQueuedItems { get; set; }` | 获取或设置溢出等待队列最大容量（转发至 `ToastQueueController.MaxQueuedItems`）。 |
| 属性 | `int MaxVisible { get; set; }` | 获取或设置同屏最大可见轻提示条数（转发至 `ToastQueueController.MaxVisible`，支持运行期动态调整）。 |
| 属性 | `SafeAreaInsets CorridorInsets { get; set; }` | 获取或设置用于避让顶栏/边栏 HUD 的四边走廊安全边距（像素）。 |
| 属性 | `ToastAlignment Alignment { get; set; }` | 获取或设置轻提示栈在视口内的停靠对齐预设（默认 `ToastAlignment.TopRight`）。 |
| 属性 | `ToastQueueController Controller { get; }` | 获取底层纯托管队列控制器。 |
| 方法 | `bool Dismiss(long id)` | 按消息 ID 关闭指定轻提示并刷新卡片。 返回：找到并关闭返回 `true`。 |
| 方法 | `bool DismissByDedupeKey(string deduplicationKey)` | 按去重键主动关闭指定轻提示并刷新卡片。 返回：找到并关闭返回 `true`。 |
| 方法 | `bool PauseExpiration(long id, bool paused)` | 暂停或恢复指定轻提示的自动过期倒计时。 返回：找到对应活跃消息返回 `true`。 |
| 方法 | `ToastMessage? Show(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey)` | 为旧版本二进制调用方保留的四参数显示轻提示重载。 返回：创建或刷新的消息对象。 |
| 方法 | `ToastMessage? Show(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey, ToastPriority priority)` | 显示一条轻提示消息。 返回：创建或刷新的消息对象。 |
| 方法 | `ValueTuple<Control.LayoutPreset, Control.GrowDirection, Control.GrowDirection, BoxContainer.AlignmentMode> ResolveAlignmentLayout(ToastAlignment alignment)` | 根据 `ToastAlignment` 解析锚点预设、水平/垂直生长方向与堆栈对齐模式（纯托管可测试辅助）。 返回：对应的容器布局预设、水平生长方向、垂直生长方向与堆栈对齐模式。 |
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
| 字段 | `static readonly StringName ApplyAlignmentLayout` | — |
| 字段 | `static readonly StringName ApplyCorridorInsets` | — |
| 字段 | `static readonly StringName AttachMarginContainerToHost` | — |
| 字段 | `static readonly StringName ClearAll` | — |
| 字段 | `static readonly StringName Dismiss` | — |
| 字段 | `static readonly StringName DismissByDedupeKey` | — |
| 字段 | `static readonly StringName GetOrCreateDefaultSeverityStyle` | — |
| 字段 | `static readonly StringName PauseExpiration` | — |
| 字段 | `static readonly StringName RebuildCards` | — |
| 字段 | `static readonly StringName ResolveSeverityStyleIndex` | — |
| 字段 | `static readonly StringName SyncCards` | — |
| 字段 | `static readonly StringName SyncCardsSinglePass` | — |
| 字段 | `static readonly StringName UpdateExitingCardVisuals` | — |

### `GodotToastStack.PropertyName` {#type-gframework-godot-ui-godottoaststack-propertyname}

`public class GodotToastStack.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _alignment` | — |
| 字段 | `static readonly StringName _defaultSeverityStyles` | — |
| 字段 | `static readonly StringName _hostControl` | — |
| 字段 | `static readonly StringName _marginContainer` | — |
| 字段 | `static readonly StringName _resyncPending` | — |
| 字段 | `static readonly StringName _stackContainer` | — |
| 字段 | `static readonly StringName _subscribed` | — |
| 字段 | `static readonly StringName _syncingCards` | — |
| 字段 | `static readonly StringName Alignment` | — |
| 字段 | `static readonly StringName ExitHoldDurationSeconds` | — |
| 字段 | `static readonly StringName HostControl` | — |
| 字段 | `static readonly StringName MaxCorridorHeightPx` | — |
| 字段 | `static readonly StringName MaxQueuedItems` | — |
| 字段 | `static readonly StringName MaxVisible` | — |

### `GodotToastStack.SignalName` {#type-gframework-godot-ui-godottoaststack-signalname}

`public class GodotToastStack.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotTooltipOverlay` {#type-gframework-godot-ui-godottooltipoverlay}

`public class GodotTooltipOverlay`

基于 `CanvasLayer` 的非阻塞悬停提示覆盖层： 支持悬停延迟与连续切项短延迟、内置 `Viewport.GuiGetHoveredControl()` 祖先链自动悬停侦测（`GodotTooltipOverlay.AttachAutoHover(Control, Func<string>, Func<string>, bool)`）、 主题自动传播、可选 BBCode 富文本正文、可配置最小/最大宽度约束以及整像素防越界定位。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotTooltipOverlay()` | 初始化悬停提示覆盖层（默认层级 `100`，常驻处理模式）。 |
| 属性 | `bool AutoWatchHoveredControl { get; set; }` | 获取或设置是否在存在 `GodotTooltipOverlay.AttachAutoHover(Control, Func<string>, Func<string>, bool)` 注册项时自动轮询 `Viewport.GuiGetHoveredControl()`（默认 `true`）。 |
| 属性 | `bool DismissOnInput { get; set; }` | 获取或设置当用户按下鼠标按键或键盘按键时是否自动隐藏当前可见提示（默认 `true`）。 |
| 属性 | `bool DismissWhileDragging { get; set; }` | 获取或设置在视口拖拽操作（`Viewport.GuiIsDragging()`）或鼠标按住期间是否自动隐藏提示（默认 `true`）。 |
| 属性 | `bool FollowCursor { get; set; }` | 获取或设置自动悬停提示是否跟随鼠标光标定位（默认 `false`，使用锚点控件矩形）。 |
| 属性 | `bool InheritThemeFromAnchor { get; set; }` | 获取或设置当未显式指定 `GodotTooltipOverlay.OverlayTheme` 时，是否自动从当前锚点控件祖先链继承有效 `Theme`（默认 `true`）。 |
| 属性 | `bool IsTooltipVisible { get; }` | 获取当前提示覆盖层是否处于可见展示状态。 |
| 属性 | `bool UseRichTextBody { get; set; }` | 获取或设置是否默认使用支持 BBCode 的 `RichTextLabel` 渲染提示正文（默认 `false`）。 |
| 属性 | `bool WatchGlobalTooltipText { get; set; }` | 获取或设置是否启用全局 `Control.TooltipText` 自动悬停侦测（默认 `false`，显式开启后 自动沿悬停控件祖先链查找首个非空 `TooltipText` 并在本主题化覆盖层中渲染，同时以非破坏方式抑制引擎原生 `TooltipPanel` 双弹窗而不改写控件 `TooltipText`）。 |
| 属性 | `double HoverDelaySeconds { get; set; }` | 获取或设置首次悬停延迟（秒，默认 `0.35`）。 |
| 属性 | `double SwitchDelaySeconds { get; set; }` | 获取或设置连续切项短延迟（秒，默认 `0.08`）。 |
| 属性 | `float AnchorGap { get; set; }` | 获取或设置提示框与锚点控件之间的间距（像素，默认 `6f`）。 |
| 属性 | `float MaxWidth { get; set; }` | 获取或设置提示面板最大排版宽度（像素，默认 `320f`）。 |
| 属性 | `float MinWidth { get; set; }` | 获取或设置提示面板最小宽度（像素，默认 `0f` 表示短提示按内容自然收缩，不再强加 `240px` 下限）。 |
| 属性 | `float ViewportMargin { get; set; }` | 获取或设置提示框距视口边缘的最小留白（像素，默认 `8f`）。 |
| 属性 | `HudAvoidRectRegistry? AvoidRegistry { get; set; }` | 获取或设置可选的 HUD 避让矩形注册表；非空时在提示框完成整像素定位后自动避开已注册的常驻 HUD 区域（默认 `null`）。 |
| 属性 | `PanelContainer? Panel { get; }` | 获取内部提示面板节点；在 `GodotTooltipOverlay._Ready()` 前或已释放时返回 `null`。 |
| 属性 | `string? BodyThemeTypeVariation { get; set; }` | 获取或设置正文标签主题类型变体名称。 |
| 属性 | `string? PanelThemeTypeVariation { get; set; }` | 获取或设置面板主题类型变体名称。 |
| 属性 | `string? TitleThemeTypeVariation { get; set; }` | 获取或设置标题标签主题类型变体名称。 |
| 属性 | `Theme? OverlayTheme { get; set; }` | 获取或设置显式应用于提示覆盖层面板的 `Theme`；设置后将立即同步至内部面板。 |
| 属性 | `TooltipHoverStateMachine StateMachine { get; }` | 获取底层纯托管悬停状态机。 |
| 属性 | `Vector2 CursorOffset { get; set; }` | 获取或设置启用 `GodotTooltipOverlay.FollowCursor` 时相对鼠标位置的虚拟锚点尺寸偏移（默认 `(14, 18)`）。 |
| 方法 | `bool DetachAutoHover(Control control)` | 解除指定控件的自动悬停注册并清理其 `Node.TreeExiting` 监听。 返回：成功移除已有注册返回 `true`。 |
| 方法 | `IDisposable AttachAutoHover(Control control, Func<string> bodyProvider, Func<string?>? titleProvider, bool useRichText)` | 为指定控件注册动态文案自动悬停提示，在控件离开场景树或释放返回句柄时自动解绑。 返回：可用于提前解绑的可释放句柄。 |
| 方法 | `IDisposable AttachAutoHover(Control control, string body, string? title, bool useRichText)` | 为指定控件注册内置自动悬停提示（基于 `Viewport.GuiGetHoveredControl()` 祖先链匹配）， 并在控件触发 `Node.TreeExiting` 或释放返回的 `IDisposable` 句柄时自动解绑，防止信号与引用泄漏。 返回：可用于提前解绑的可释放句柄。 |
| 方法 | `Rect2 ComputeCursorAnchorRect(Vector2 cursorPosition, Vector2 cursorOffset)` | 计算跟随光标模式下的虚拟锚点矩形（纯托管数学函数）。 返回：供定位器使用的光标锚点矩形。 |
| 方法 | `TNode? FindMatchingAutoHoverTarget<TNode>(TNode? hovered, Func<TNode, TNode?> getParent, Func<TNode, bool> isRegistered)` | 从当前悬停控件向上遍历祖先链，返回首个已注册自动悬停提示的目标节点（纯托管可测试辅助）。 返回：最近的已注册祖先（含自身），未命中时返回 `null`。 |
| 方法 | `ValueTuple<float, float> ComputeTooltipWidthBounds(float minWidth, float maxWidth)` | 计算规范化后的提示框最小宽度与最大宽度边界（纯托管数学函数）， 允许短提示在 `minWidth` 为 0 时自然贴合文本宽度而不强行撑宽至 240px。 返回：规范化后的 `(EffectiveMinWidth, EffectiveMaxWidth)`。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void HideTooltip(object? targetKey)` | 隐藏悬停提示；提供 `targetKey` 时仅当目标匹配才隐藏。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void ShowAtRect(object targetKey, string body, Rect2 anchorRect, string? title)` | 请求在指定全局矩形旁展示悬停提示。 |
| 方法 | `void ShowAtRect(object targetKey, string body, Rect2 anchorRect, string? title, bool useRichText)` | 请求在指定全局矩形旁展示悬停提示（可显式指定 BBCode 富文本模式）。 |
| 方法 | `void ShowForControl(Control anchor, string body, string? title)` | 请求为指定控件展示悬停提示。 |
| 方法 | `void ShowForControl(Control anchor, string body, string? title, bool useRichText)` | 请求为指定控件展示悬停提示（可显式指定 BBCode 富文本模式）。 |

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
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ApplyThemeToPanel` | — |
| 字段 | `static readonly StringName AttachNativeTooltipPopupSuppression` | — |
| 字段 | `static readonly StringName ComputeCursorAnchorRect` | — |
| 字段 | `static readonly StringName CreateTooltipLabel` | — |
| 字段 | `static readonly StringName CreateTooltipPanel` | — |
| 字段 | `static readonly StringName CreateTooltipRichBodyLabel` | — |
| 字段 | `static readonly StringName DetachAllAutoHover` | — |
| 字段 | `static readonly StringName DetachAutoHover` | — |
| 字段 | `static readonly StringName DetachNativeTooltipPopupSuppression` | — |
| 字段 | `static readonly StringName DispatchAutoHoverTooltip` | — |
| 字段 | `static readonly StringName HideActiveAutoHoverTooltip` | — |
| 字段 | `static readonly StringName IsInternalChild` | — |
| 字段 | `static readonly StringName IsNativeTooltipPanelAndVisible` | — |
| 字段 | `static readonly StringName OnTooltipHostChildEnteredTree` | — |
| 字段 | `static readonly StringName ResolveEffectiveTheme` | — |
| 字段 | `static readonly StringName ShouldDismissTooltipOnInput` | — |
| 字段 | `static readonly StringName ShouldSuppressHoverForDragOrMouseHold` | — |
| 字段 | `static readonly StringName ShowForControl` | — |
| 字段 | `static readonly StringName SyncVisualState` | — |
| 字段 | `static readonly StringName UpdateAutoHoverWatch` | — |

### `GodotTooltipOverlay.PropertyName` {#type-gframework-godot-ui-godottooltipoverlay-propertyname}

`public class GodotTooltipOverlay.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _activeAutoHoverTarget` | — |
| 字段 | `static readonly StringName _bodyLabel` | — |
| 字段 | `static readonly StringName _overlayTheme` | — |
| 字段 | `static readonly StringName _panel` | — |
| 字段 | `static readonly StringName _richBodyLabel` | — |
| 字段 | `static readonly StringName _titleLabel` | — |
| 字段 | `static readonly StringName _watchGlobalTooltipText` | — |
| 字段 | `static readonly StringName AnchorGap` | — |
| 字段 | `static readonly StringName AutoWatchHoveredControl` | — |
| 字段 | `static readonly StringName BodyThemeTypeVariation` | — |
| 字段 | `static readonly StringName CursorOffset` | — |
| 字段 | `static readonly StringName DismissOnInput` | — |
| 字段 | `static readonly StringName DismissWhileDragging` | — |
| 字段 | `static readonly StringName FollowCursor` | — |
| 字段 | `static readonly StringName HoverDelaySeconds` | — |
| 字段 | `static readonly StringName InheritThemeFromAnchor` | — |
| 字段 | `static readonly StringName IsTooltipVisible` | — |
| 字段 | `static readonly StringName MaxWidth` | — |
| 字段 | `static readonly StringName MinWidth` | — |
| 字段 | `static readonly StringName OverlayTheme` | — |
| 字段 | `static readonly StringName Panel` | — |
| 字段 | `static readonly StringName PanelThemeTypeVariation` | — |
| 字段 | `static readonly StringName SwitchDelaySeconds` | — |
| 字段 | `static readonly StringName TitleThemeTypeVariation` | — |
| 字段 | `static readonly StringName UseRichTextBody` | — |
| 字段 | `static readonly StringName ViewportMargin` | — |
| 字段 | `static readonly StringName WatchGlobalTooltipText` | — |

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

`GodotUiInputBridge` 的事件驱动焦点策略实现（`UiFocusPolicy.GamepadOnly`）： 手柄模式下仅对当前最顶层激活视图/模态内交互控件启用焦点并自动挂载 `GodotFocusHelper.AttachFocusScrollTracking(ScrollContainer, IEnumerable<Control>)`； 键鼠模式下将所有受管非文本交互控件（含默认 `FocusModeEnum.All` 按钮）切换为 `FocusModeEnum.None` 并释放非文本焦点； 离开该策略时精确恢复各控件原始 `FocusModeEnum`，零逐帧轮询且绝不穿透激活模态边界。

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
| 属性 | `ControllerGlyphFamily ActiveControllerFamily { get; }` | — |
| 属性 | `float StickInnerDeadzone { get; set; }` | — |
| 属性 | `float StickOuterThreshold { get; set; }` | — |
| 属性 | `float StickResponseExponent { get; set; }` | — |
| 属性 | `Func<Control?>? FocusRecoveryFallback { get; set; }` | — |
| 属性 | `Func<Control?>? FocusRootResolver { get; set; }` | — |
| 属性 | `Func<string, bool>? ShouldAllowCoyoteAction { get; set; }` | — |
| 属性 | `Func<Task>? UnhandledCancelAsync { get; set; }` | — |
| 属性 | `GodotControllerFamily CurrentControllerFamily { get; }` | — |
| 属性 | `GodotInputDeviceHysteresisTracker DeviceTracker { get; }` | — |
| 属性 | `GodotInputGlyphResolver GlyphResolver { get; }` | — |
| 属性 | `GodotUiInputBridgeController Controller { get; }` | — |
| 属性 | `InputDeviceContext CurrentDevice { get; }` | 继承自基类或接口文档。 |
| 属性 | `IReadOnlyCollection<string>? BufferedActions { get; set; }` | — |
| 属性 | `IReadOnlyList<string>? NavigationActions { get; set; }` | — |
| 属性 | `IUiService Service { get; set; }` | — |
| 属性 | `string CancelAction { get; set; }` | — |
| 属性 | `string ConfirmAction { get; set; }` | — |
| 属性 | `UiFocusPolicy FocusPolicy { get; set; }` | — |
| 方法 | `bool HasCapturingView(UiSnapshot? snapshot, UiInputAction action)` | 判定当前 UI 快照中是否存在可接收指定语义动作的活动可见视图（纯托管可测试辅助）。 返回：存在捕获该动作的活动视图返回 `true`。 |
| 方法 | `bool ShouldBlockWorldActionInput(UiSnapshot? snapshot)` | 判定当前 UI 快照中是否存在阻断世界玩法动作输入的可见视图（纯托管可测试辅助）。 返回：需要阻断世界动作输入时返回 `true`。 |
| 方法 | `bool ShouldBlockWorldPointerInput(UiSnapshot? snapshot)` | 判定当前 UI 快照中是否存在阻断世界指针输入的可见视图（纯托管可测试辅助）。 返回：需要阻断世界指针输入时返回 `true`。 |
| 方法 | `bool TryRecoverFocus()` | — |
| 方法 | `float ShapeAxis(float rawValue)` | — |
| 方法 | `string ResolveGlyphKey(string actionName)` | — |
| 方法 | `Vector2 ShapeStick(Vector2 rawInput)` | — |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | — |
| 方法 | `void _Input(InputEvent inputEvent)` | — |
| 方法 | `void _Ready()` | — |
| 方法 | `void _UnhandledInput(InputEvent inputEvent)` | — |
| 方法 | `void ApplyOptions(GodotUiInputBridgeOptions options)` | 将声明式 `GodotUiInputBridgeOptions` 应用到当前输入桥接实例。 |
| 方法 | `void RequestFocusPolicySync()` | 请求在当前帧末合并执行一次焦点策略同步（自动去重，避免同帧批量建节点时重复遍历）。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SyncFocusPolicyState()` | 立即按当前 `GodotUiInputBridge.FocusPolicy` 与活跃输入设备同步交互控件焦点状态与滚动跟随。 |
| 事件 | `event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ActiveControllerFamilyChanged` | — |
| 事件 | `event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged` | — |
| 事件 | `event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged` | — |
| 字段 | `const string GamepadFocusableMetaKey` | 自定义非标准控件声明参与手柄焦点管理的元数据键名。 |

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
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Input` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName _UnhandledInput` | — |
| 字段 | `static readonly StringName AttachDeviceAndFocusPolicyHooks` | — |
| 字段 | `static readonly StringName AttachFocusPolicyHooks` | — |
| 字段 | `static readonly StringName AttachPendingRestoreHook` | — |
| 字段 | `static readonly StringName CaptureCurrentFocusOwner` | — |
| 字段 | `static readonly StringName DetachDeviceAndFocusPolicyHooks` | — |
| 字段 | `static readonly StringName DetachFocusPolicyHooks` | — |
| 字段 | `static readonly StringName DetachPendingRestoreHook` | — |
| 字段 | `static readonly StringName DisposePolicyScrollHandles` | — |
| 字段 | `static readonly StringName FlushPendingFocusPolicySync` | — |
| 字段 | `static readonly StringName FlushPendingFocusRestores` | — |
| 字段 | `static readonly StringName ForwardBufferedActions` | — |
| 字段 | `static readonly StringName GetEffectiveNavigationActions` | — |
| 字段 | `static readonly StringName HandleGamepadOnlyInput` | — |
| 字段 | `static readonly StringName IsFocusableControl` | — |
| 字段 | `static readonly StringName IsFocusRecoveryTrigger` | — |
| 字段 | `static readonly StringName IsGamepadOnlyInteractiveControl` | — |
| 字段 | `static readonly StringName IsTextInputControl` | — |
| 字段 | `static readonly StringName NotifyExitedTree` | — |
| 字段 | `static readonly StringName OnFocusPolicyChanged` | — |
| 字段 | `static readonly StringName OnFocusPolicyTreeNodeChanged` | — |
| 字段 | `static readonly StringName OnFocusPolicyViewportFocusChanged` | — |
| 字段 | `static readonly StringName ReleaseNonTextFocus` | — |
| 字段 | `static readonly StringName RequestFocusPolicySync` | — |
| 字段 | `static readonly StringName ResolveActiveFocusRoot` | — |
| 字段 | `static readonly StringName ResolveGlyphKey` | — |
| 字段 | `static readonly StringName ShapeAxis` | — |
| 字段 | `static readonly StringName ShapeStick` | — |
| 字段 | `static readonly StringName ShouldDeferConfirmToFocusedControl` | — |
| 字段 | `static readonly StringName ShouldSwallowWorldEvent` | — |
| 字段 | `static readonly StringName SyncFocusPolicyState` | — |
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
| 字段 | `static readonly StringName _cachedNavigationActions` | — |
| 字段 | `static readonly StringName _pendingRestoreQueued` | — |
| 字段 | `static readonly StringName _policyDeviceHooked` | — |
| 字段 | `static readonly StringName _policyHookedTree` | — |
| 字段 | `static readonly StringName _policyHookedViewport` | — |
| 字段 | `static readonly StringName _policySyncQueued` | — |
| 字段 | `static readonly StringName ActiveControllerFamily` | — |
| 字段 | `static readonly StringName CancelAction` | — |
| 字段 | `static readonly StringName ConfirmAction` | — |
| 字段 | `static readonly StringName CurrentControllerFamily` | — |
| 字段 | `static readonly StringName DispatchInInputPhase` | — |
| 字段 | `static readonly StringName EnableFocusRecovery` | — |
| 字段 | `static readonly StringName FocusPolicy` | — |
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

`GodotUiInputBridge` 的纯托管状态与策略控制器： 统一底层 `GodotInputDeviceHysteresisTracker` 维护带迟滞滤波的活跃设备与手柄布局家族、 动态图标键解析、焦点策略判定（`UiFocusPolicy`）、摇杆死区参数以及输入缓冲/土狼时间桥接回调。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiInputBridgeController(GodotInputGlyphResolver? glyphResolver)` | 使用可选图标解析器初始化控制器。 |
| 构造函数 | `GodotUiInputBridgeController(GodotInputGlyphResolver? glyphResolver, GodotInputDeviceHysteresisTracker? deviceTracker)` | 使用可选图标解析器与统一输入设备迟滞追踪器初始化控制器。 |
| 属性 | `Action<string, double>? RecordBufferedInput { get; set; }` | 获取或设置输入缓冲记录回调（参数依次为动作名与单调时间戳秒数）， 用于在无需引入额外包依赖的前提下桥接外部输入缓冲队列。 |
| 属性 | `Action<string, GodotControllerFamily>? OnActionDispatched { get; set; }` | 获取或设置动作通过准入检查并分发后的观察回调。 |
| 属性 | `ControllerGlyphFamily ActiveControllerFamily { get; }` | 获取当前活跃的手柄按键提示布局家族（委托自 `GodotUiInputBridgeController.DeviceTracker`）。 |
| 属性 | `float StickInnerDeadzone { get; set; }` | 获取或设置摇杆内圈死区阈值，默认 `0.2`。 |
| 属性 | `float StickOuterThreshold { get; set; }` | 获取或设置摇杆外圈饱和阈值，默认 `1.0`。 |
| 属性 | `float StickResponseExponent { get; set; }` | 获取或设置摇杆响应曲线指数，默认 `1.0`。 |
| 属性 | `Func<string, bool>? ShouldAllowCoyoteAction { get; set; }` | 获取或设置土狼时间（Coyote Timing）或动作窗口准入判定钩子；返回 `false` 时跳过本次动作分发。 |
| 属性 | `GodotControllerFamily CurrentControllerFamily { get; }` | 获取当前活跃的控制器家族（保留 v5.x 兼容；新代码建议优先读取 `GodotUiInputBridgeController.ActiveControllerFamily` 与 `GodotUiInputBridgeController.CurrentDevice`）。 |
| 属性 | `GodotInputDeviceHysteresisTracker DeviceTracker { get; }` | 获取底层统一的带迟滞输入设备与热插拔手柄布局追踪器。 |
| 属性 | `GodotInputGlyphResolver GlyphResolver { get; }` | 获取关联的动态按键图标键解析器。 |
| 属性 | `InputDeviceContext CurrentDevice { get; }` | 继承自基类或接口文档。 |
| 属性 | `UiFocusPolicy FocusPolicy { get; set; }` | 获取或设置交互控件焦点策略（默认 `UiFocusPolicy.Always`）。 |
| 方法 | `bool NotifyActionPressed(string actionName, double timestampSeconds)` | 处理一次非重复动作按下：先记录到可选的输入缓冲钩子，再经可选的土狼时间/窗口准入钩子判定是否分发动作。 返回：动作被允许分发时返回 `true`；被土狼/窗口准入钩子拒绝时返回 `false`。 |
| 方法 | `bool NotifyGamepadInput(int deviceIndex, string? joyName, string? joyGuid)` | 记录一次手柄输入，经由统一 `GodotUiInputBridgeController.DeviceTracker` 更新设备上下文与手柄布局家族，并在家族变化时触发事件。 返回：若控制器家族实际发生变化返回 `true`。 |
| 方法 | `bool NotifyKeyboardMouseInput()` | 记录一次键盘或鼠标输入，经由统一 `GodotUiInputBridgeController.DeviceTracker` 切换设备并在控制器家族变化时触发 `GodotUiInputBridgeController.ControllerFamilyChanged`。 返回：若控制器家族实际发生变化返回 `true`。 |
| 方法 | `bool ProcessGamepadAxisMotion(int deviceIndex, float axisValue, string? joyName, string? joyGuid)` | 处理手柄模拟轴输入并应用 `GodotUiInputBridgeController.DeviceTracker` 的 `GamepadAxisThreshold` 迟滞阈值。 返回：轴幅度达到阈值并引起设备或家族切换返回 `true`。 |
| 方法 | `bool ProcessInputEvent(InputEvent inputEvent)` | 使用统一 `GodotUiInputBridgeController.DeviceTracker` 处理 Godot 原生 `InputEvent`（自动应用键鼠位移与摇杆迟滞阈值）。 返回：若触发设备切换或控制器家族更新返回 `true`。 |
| 方法 | `bool ProcessMouseMotion(float relativeX, float relativeY)` | 处理鼠标相对位移并应用 `GodotUiInputBridgeController.DeviceTracker` 的 `MouseMotionDistanceSquared` 迟滞阈值。 返回：位移达到阈值并引起设备或控制器家族切换返回 `true`。 |
| 方法 | `bool ShouldEnableInteractiveFocus(UiFocusPolicy policy, InputDeviceKind deviceKind)` | 判定给定焦点策略与当前输入设备下是否应启用交互控件焦点（纯托管静态判定辅助）。 返回：允许交互控件持有焦点返回 `true`。 |
| 方法 | `bool ShouldRecoverFocusOnNavigation(UiFocusPolicy policy, InputDeviceKind deviceKind, bool enableFocusRecovery)` | 判定给定焦点策略、当前输入设备与焦点恢复开关下，导航动作是否应触发自动焦点恢复（纯托管静态判定辅助）。 返回：允许触发焦点恢复返回 `true`。 |
| 方法 | `bool TryRecoverFocus(bool hasActiveFocus, Func<bool> tryFocusPreferred, Func<bool>? tryFocusFallback)` | 在当前视口失去焦点时执行确定性焦点恢复：先尝试恢复首选目标（如最近聚焦控件），失败时再尝试回退目标。 返回：成功执行焦点恢复返回 `true`；已有焦点或无可用目标时返回 `false`。 |
| 方法 | `float ShapeAxis(float rawValue)` | 使用当前配置的死区与响应曲线参数整形单轴摇杆输入。 返回：整形后的轴值。 |
| 方法 | `string ResolveGlyphKey(string actionName)` | 按当前活跃控制器家族解析指定动作的按键图标键。 返回：解析得到的图标键。 |
| 方法 | `Vector2 ShapeStick(Vector2 rawInput)` | 使用当前配置的死区与响应曲线参数整形二维摇杆向量。 返回：整形后的二维摇杆向量。 |
| 方法 | `void HandleJoyConnectionChanged(long device, bool connected, string? joyName, string? joyGuid)` | 将手柄热插拔事件转发给统一 `GodotUiInputBridgeController.DeviceTracker` 并同步兼容控制器家族状态。 |
| 事件 | `event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ActiveControllerFamilyChanged` | 当底层 `GodotUiInputBridgeController.DeviceTracker` 检测到活跃手柄键位布局家族变化时触发。 |
| 事件 | `event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged` | 当活跃控制器家族发生变化时触发（兼容 v5.x）。 |
| 事件 | `event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged` | 当底层 `GodotUiInputBridgeController.DeviceTracker` 检测到活跃输入设备切换时触发。 |

### `GodotUiInputBridgeOptions` {#type-gframework-godot-ui-godotuiinputbridgeoptions}

`public sealed class GodotUiInputBridgeOptions`

声明式配置 `GodotUiInputBridge` 的语义输入动作、导航焦点恢复、世界输入门控、摇杆死区与宿主执行边界。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiInputBridgeOptions()` | — |
| 属性 | `Action<Func<Task>>? RunAction { get; set; }` | 获取或设置宿主异步 UI 动作执行边界；留空时若 `sceneRoot` 为 `GodotGameHost` 则自动接入 `GodotGameHost.RequestAction(Func<Task>)`，否则使用默认的异常观测执行器。 |
| 属性 | `Action<GodotUiInputBridge>? Configure { get; set; }` | 获取或设置在 `GodotUiInputBridge` 创建并应用基础选项后于 Godot 主线程执行的类型化配置回调， 可用于配置 `GodotUiInputBridge.GlyphResolver` 或订阅设备切换事件，无需按节点名称查找场景树。 |
| 属性 | `Action<string, double>? RecordBufferedInput { get; set; }` | 获取或设置解耦的输入缓冲记录回调（参数依次为动作名称与单调时间戳秒数）。 |
| 属性 | `bool DispatchInInputPhase { get; set; }` | 获取或设置是否在 `_Input` 优先阶段拦截活动视图捕获的 Confirm / Cancel 动作，默认 `true`。 |
| 属性 | `bool EnableFocusRecovery { get; set; }` | 获取或设置在视口无活动焦点控件时是否启用自动焦点恢复，默认 `true`。 |
| 属性 | `bool GateWorldInput { get; set; }` | 获取或设置在可见模态/阻断视图打开期间是否屏蔽未处理的世界输入事件，默认 `true`。 |
| 属性 | `float? StickInnerDeadzone { get; set; }` | 获取或设置可选的摇杆内圈死区阈值覆盖值。 |
| 属性 | `float? StickOuterThreshold { get; set; }` | 获取或设置可选的摇杆外圈饱和阈值覆盖值。 |
| 属性 | `float? StickResponseExponent { get; set; }` | 获取或设置可选的摇杆响应曲线指数覆盖值。 |
| 属性 | `Func<Control?>? FocusRecoveryFallback { get; set; }` | 获取或设置最近聚焦控件失效时使用的可选回退焦点解析委托。 |
| 属性 | `Func<Control?>? FocusRootResolver { get; set; }` | 获取或设置在 `UiFocusPolicy.GamepadOnly` 模式下解析当前顶层活跃焦点根容器的可选回调； 为空时自动回退至宿主 `GodotUiRoot` 下的最前可见节点或当前场景根。 |
| 属性 | `Func<string, bool>? ShouldAllowCoyoteAction { get; set; }` | 获取或设置解耦的土狼时间/动作窗口准入判定委托。 |
| 属性 | `Func<Task>? UnhandledCancelAsync { get; set; }` | 获取或设置当前无任何 UI 视图消费 Cancel 时的异步回退回调（例如打开玩法暂停菜单）。 |
| 属性 | `GodotInputDeviceSwitchOptions? DeviceSwitchOptions { get; set; }` | 获取或设置底层 `GodotInputDeviceHysteresisTracker` 的可选设备切换迟滞阈值配置。 |
| 属性 | `IReadOnlyCollection<string>? BufferedActions { get; set; }` | 获取或设置需要在非重复按下时转发给 `GodotUiInputBridgeOptions.RecordBufferedInput` 的缓冲动作集合。 |
| 属性 | `IReadOnlyList<string>? NavigationActions { get; set; }` | 获取或设置触发自动焦点恢复的导航动作名称集合；为 `null` 时使用内置默认导航动作 （`ui_up`、`ui_down`、`ui_left`、`ui_right`、`ui_focus_next`、`ui_focus_prev`、`ui_accept`）。 传入空集合时禁用基于动作的焦点恢复触发。 |
| 属性 | `string CancelAction { get; set; }` | 获取或设置用于 Back / Cancel 语义分发的原生输入动作名称，默认 `"ui_cancel"`。 |
| 属性 | `string ConfirmAction { get; set; }` | 获取或设置用于 Confirm 语义分发的原生输入动作名称，默认 `"ui_accept"`。 |
| 属性 | `UiFocusPolicy FocusPolicy { get; set; }` | 获取或设置交互控件焦点策略（默认 `UiFocusPolicy.Always`）； 设为 `UiFocusPolicy.GamepadOnly` 时仅在手柄模式下启用交互控件焦点与 `ScrollContainer` 滚动跟随， 切回键鼠时自动释放非文本焦点并将托管控件恢复为 `FocusModeEnum.None`。 |

### `GodotUiLayoutMeasure` {#type-gframework-godot-ui-godotuilayoutmeasure}

`public static class GodotUiLayoutMeasure`

Godot 4 自动换行标签与容器的同步布局测量工具： 在调用 `Control.GetCombinedMinimumSize()` 之前按目标可用宽度预热子树内所有启用自动换行的 `Label`， 规避隐藏态首次显示或宽度变化时容器延后排布导致的单字符竖条高度爆炸。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `float ComputeConvergedRichTextHeight(float pass1ContentHeight, float pass2ContentHeight, float minHeight)` | 根据两趟测量得到的 `RichTextLabel` 内容高度计算无棘轮收敛高度（纯托管数学函数）。 当第二趟返回有效高度时优先采纳第二趟结果（允许从过高的首趟估算自然收缩），否则回退首趟高度并应用 `minHeight`。 返回：向上取整的收敛内容高度（像素）。 |
| 方法 | `float ComputeEffectiveViewportHeightPx(float logicalViewportHeightPx, int windowHeightPx, bool isSubViewport, bool isHeadless, float referenceHeightPx)` | 根据逻辑视口高度、物理窗口高度、是否为 `SubViewport` 及无头标志计算用于跨分辨率缩放 LOD 归一化的等效视口高度（纯托管数学函数）。 对根窗口按 `canvas_items` 拉伸比（`windowHeightPx / logicalViewportHeightPx`）折算真实屏幕像素密度， 对无头哑渲染器（如 `64×64`）安全回落至基准高度，对独立 `SubViewport` 直接使用其自身逻辑高度。 返回：用于缩放 LOD 归一化的正有限等效视口高度（像素）。 |
| 方法 | `float ComputeEffectiveViewportHeightPx(Vector2 logicalViewportSizePx, Vector2I windowSizePx, Window.ContentScaleAspectEnum contentScaleAspect, bool isSubViewport, bool isHeadless, float referenceHeightPx)` | 根据逻辑视口二维尺寸、物理窗口二维尺寸、窗口内容缩放纵横比模式、是否为 `SubViewport` 及无头标志计算等效视口高度（纯托管数学函数）， 准确处理 `ContentScaleAspectEnum.Keep` 黑边/柱边模式与 `ContentScaleAspectEnum.KeepWidth` 模式下的真实绘制缩放倍率。 返回：用于缩放 LOD 归一化的正有限等效视口高度（像素）。 |
| 方法 | `float ComputePreservedHeight(float currentHeight, float customMinHeight, float combinedMinHeight)` | 计算在宽度同步重排期间应保留的有效非零高度，避免设置 `Size.Y = 0` 导致首帧坍缩（纯托管数学函数）。 返回：不小于 `1f` 的安全保留高度。 |
| 方法 | `float ComputeWrappedWidth(float targetWidth, float customMinWidth, float scaleX)` | 根据目标可用宽度、自定义最小宽度与局部水平缩放计算安全的自动换行标签局部宽度（纯托管数学函数）。 返回：不小于 `1f` 的目标局部宽度。 |
| 方法 | `float MeasurePanelHeightForWidth(PanelContainer panel, float panelWidth, float minHeight)` | 按目标面板总宽度同步预热面板子树内自动换行标签，并返回不小于 `minHeight` 的精确容器高度。 返回：预热后的面板最小高度（像素）。 |
| 方法 | `float MeasureRichTextHeightForWidth(RichTextLabel label, float width, float minHeight)` | 按目标宽度通过两趟无棘轮（zero-ratchet）收敛策略同步测量 `RichTextLabel` 的内容高度， 消除隐藏态、初次赋值或宽度由窄变宽时残留 `CustomMinimumSize.Y` 引起的高度只增不减棘轮现象。 返回：不小于 `minHeight` 的收敛内容高度（像素）。 |
| 方法 | `float ResolveEffectiveViewportHeightPx(Viewport? viewport, float referenceHeightPx)` | 解析 Godot `Viewport` 用于跨分辨率缩放 LOD 归一化的等效物理像素高度， 可直接传入 `ZoomLodEvaluator.Evaluate(ZoomLodTier, float, float, float, ZoomLodMode, bool, ZoomLodOptions)`。 返回：等效视口高度（像素）。 |
| 方法 | `float ResolveModalTierWidth(ModalWidthTier tier, float viewportWidth, float margin)` | 根据 `ModalWidthTier`、当前逻辑视口宽度与四边安全留白解析响应式目标模态宽度（纯托管数学函数）。 返回：严格落在视口安全宽度内的目标逻辑宽度（像素）。 |
| 方法 | `Rect2 ClampAndResetModal(Control modal, float margin, bool center)` | 使用控件当前组合最小尺寸/现有尺寸将模态面板夹取至逻辑视口安全区并复位变换。 返回：应用后的逻辑模态矩形。 |
| 方法 | `Rect2 ClampAndResetModal(Control modal, ModalWidthTier widthTier, float preferredHeight, float margin, bool center)` | 按指定 `ModalWidthTier` 宽度档位将模态面板夹取至当前逻辑视口安全区内并复位变换。 返回：应用后的逻辑模态矩形；控件未入树或视口无效时返回空矩形。 |
| 方法 | `Rect2 ClampAndResetModal(Control modal, Vector2 preferredSize, float margin, bool center)` | 将模态面板夹取至当前逻辑视口安全区内，复位缩放/枢轴，并同步重排内部自动换行标签与父容器布局。 返回：应用后的逻辑模态矩形；控件未入树或视口无效时返回空矩形。 |
| 方法 | `Rect2 ComputeCenteredModalRect(Vector2 viewportSize, Vector2 preferredSize, float margin)` | 计算在视口内居中且受安全留白约束的模态弹窗矩形（纯托管数学函数）。 返回：居中并夹取后的模态弹窗矩形。 |
| 方法 | `Rect2 ComputeCenteredModalRect(Vector2 viewportSize, Vector2 preferredSize, SafeAreaInsets viewportInsets)` | 计算在视口逐边安全区内居中且受约束的模态弹窗矩形（纯托管数学函数）。 返回：在安全区内居中并夹取后的模态弹窗矩形。 |
| 方法 | `Rect2 ComputeClampedModalRect(Vector2 viewportSize, Vector2 preferredSize, Vector2 currentPosition, float margin, bool center)` | 计算受逻辑视口安全区约束的模态矩形（支持居中或保持当前位置夹取，纯托管数学函数）。 返回：夹取后的模态矩形。 |
| 方法 | `Rect2 ComputeClampedPopoverRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, float margin, float gap)` | 计算锚定在目标控件矩形旁的浮层矩形，优先置于下方（空间不足时自动翻转至上方），并夹取在视口安全边距内（纯托管数学函数）。 返回：位于视口安全区内的浮层矩形。 |
| 方法 | `Rect2 ComputeClampedPopoverRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, PopoverPlacement placement, float margin, float gap)` | 按指定停靠方向计算锚定在目标控件矩形旁的浮层矩形，空间不足时沿对应轴自动翻转，并夹取在视口安全边距内（纯托管数学函数）。 返回：位于视口安全区内的浮层矩形。 |
| 方法 | `Rect2 ComputeClampedPopoverRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, PopoverPlacement placement, SafeAreaInsets viewportInsets, float gap)` | 按指定停靠方向与逐边安全区留白（`SafeAreaInsets`）计算锚定浮层矩形， 空间不足时沿对应轴自动翻转并严格夹取在逐边安全区内（纯托管数学函数）。 返回：位于逐边安全区内的浮层矩形。 |
| 方法 | `Rect2 ResolveLogicalViewportRect(Control control)` | 解析控件所在视口的逻辑 UI 可见矩形（考虑 `SubViewport` 隔离与 `Window.ContentScaleFactor`）。 返回：原点与逻辑尺寸对齐的视口矩形；不可用时回退为空矩形。 |
| 方法 | `ValueTuple<float, float> GetModalWidthBounds(ModalWidthTier tier)` | 获取指定 `ModalWidthTier` 对应的逻辑像素宽度推荐区间（纯托管数学函数）。 返回：该档位对应的 `(MinWidth, MaxWidth)` 逻辑像素范围。 |
| 方法 | `Vector2 ComputeLogicalViewportSize(Vector2 visibleRectSize, Vector2I viewportPixelSize, float contentScaleFactor, bool isSubViewport)` | 根据视口可见矩形、目标视口像素尺寸、内容缩放因子与是否为 `SubViewport` 计算逻辑 UI 视口尺寸（纯托管数学函数）。 对 `SubViewport` 绝不套用外层窗口的 `contentScaleFactor`。 返回：逻辑 UI 视口尺寸。 |
| 方法 | `Vector2 ComputeLogicalViewportSize(Vector2 visibleRectSize, Vector2I windowSize, float contentScaleFactor)` | 根据视口可见矩形、窗口物理尺寸与内容缩放因子计算逻辑 UI 视口尺寸（纯托管数学函数）。 返回：逻辑 UI 视口尺寸。 |
| 方法 | `Vector2 ResolveLogicalViewportSize(Control control)` | 解析控件所在视口的逻辑 UI 尺寸（自动区分 `SubViewport` 与 `Window`， 避免嵌套 `SubViewport` 误用宿主 `Window.Size` 与 `Window.ContentScaleFactor`）。 返回：逻辑视口尺寸；未入树或不可用时返回 `Vector2.Zero`。 |
| 方法 | `void SyncWrappedLabelWidth(Label label, float targetWidth)` | 将单个启用自动换行的 `Label` 同步重排至目标宽度，同时保留有效高度且不清空文本， 避免首帧 Y 轴坍缩与抖动；更新后调用 `Control.UpdateMinimumSize()` 并向上游祖先容器传播 `Container.QueueSort()`。 |
| 方法 | `void SyncWrappedLabelWidths(Control root, float availableWidth)` | 按指定可用宽度递归同步控件子树中可见自动换行 `Label` 的排版宽度，使父容器最小尺寸缓存立即生效。 |
| 方法 | `void SyncWrappedLabelWidths(Control root, float availableWidth, bool includeHiddenRoot)` | 按指定可用宽度递归同步控件子树中自动换行 `Label` 与 `RichTextLabel` 的排版宽度， 可选允许根节点当前处于隐藏态（适用于首次展示前的预热测量）。 |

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
| 方法 | `Tween CreateUiTween(Node owner)` | 为 UI 控件创建配置了 `GodotUiMotion.UiTweenPauseMode` 与 `GodotUiMotion.UiTweenIgnoreTimeScale` 的 `Tween`， 确保暂停态与 `Engine.TimeScale == 0` 下所有 UI 动效和按钮反馈均不冻结。 返回：已配置暂停与非缩放时间策略的补间实例。 |
| 方法 | `Tween? AnimateCollapsible(Node owner, Control clipHost, Control content, bool expand, ref Tween? activeTween, bool reducedMotion, float slideOffsetY, Control? settleBounceTarget, Action? onCompleted)` | 为支持折叠/展开的裁剪面板执行弹性弹簧展开或收起动画（自动同步自动换行标签宽度、隐藏态从零高度起步并尊重减少动态偏好）。 返回：创建的补间对象；减少动态模式或节点未入树时返回 `null`。 |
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

### `GodotUiMotionTokens` {#type-gframework-godot-ui-godotuimotiontokens}

`public static class GodotUiMotionTokens`

规范化 Godot UI 动效时长、缩放比例与缓动曲线常量，统一弹窗、抽屉、交错列表与微反馈节奏， 避免各页面散落魔法数字并在减少动态模式下与 `GodotUiMotion` 保持一致。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `const double DrawerCollapseDurationSeconds` | 折叠抽屉收起建议时长（秒）。 |
| 字段 | `const double DrawerExpandDurationSeconds` | 折叠抽屉展开建议时长（秒）。 |
| 字段 | `const double EntranceDurationSeconds` | 页面入场淡入与轻位移建议时长（秒）。 |
| 字段 | `const double HoverDurationSeconds` | 按钮/交互控件悬停视觉过渡建议时长（秒）。 |
| 字段 | `const double PopupDurationSeconds` | 模态弹窗居中弹出建议时长（秒）。 |
| 字段 | `const double PressDurationSeconds` | 按钮按下反馈建议时长（秒）。 |
| 字段 | `const double PulseHighlightDurationSeconds` | 数值变更脉冲高亮回落时长（秒）。 |
| 字段 | `const double StaggerStepSeconds` | 列表/卡片交错揭示相邻项步进延迟（秒）。 |
| 字段 | `const float HoverCardHideGraceSeconds` | 悬浮检查卡默认移出宽限保留时长（秒）。 |
| 字段 | `const float HoverCardShowDelaySeconds` | 悬浮检查卡默认悬停延迟触发时长（秒）。 |
| 字段 | `const float PopupInitialScale` | 模态弹窗弹出起始缩放倍率。 |
| 字段 | `const Tween.EaseType StandardEase` | 标准缓出曲线。 |
| 字段 | `const Tween.TransitionType PopupTransition` | 弹窗轻过冲缓动过渡类型。 |
| 字段 | `const Tween.TransitionType StandardTransition` | 标准非弹性缓动过渡类型。 |

### `GodotUiRegistrationExtensions` {#type-gframework-godot-ui-godotuiregistrationextensions}

`public static class GodotUiRegistrationExtensions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<IAsyncDisposable> MountExternalControlAsync(IUiService service, Control control, UiRouteOptions? options, bool ownsControl, string? routeKey, CancellationToken cancellationToken)` | 将场景自持的原生 `Control`（如局内玩法模态覆层）直接挂载到统一 `IUiService` 栈上， 使其复用统一模态屏蔽、取消返回、暂停策略与焦点恢复而无需预先注册静态路由。 返回：释放时幂等卸载该外部视图的异步句柄。 |
| 方法 | `UiRoute RegisterGodotRetained(UiRegistry registry, string routeKey, Control instance, UiRouteOptions? options, bool ownsControl)` | 注册一个保留实例的常驻 Godot 控件路由：关闭/弹出时仅隐藏并暂停交互而不执行 `Node.QueueFree()`， 再次打开时复用同一控件实例。 返回：已注册的无参 `UiRoute` 定义，可直接传入 `IUiService` 打开。 |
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
| 方法 | `void RegisterGodotRetained(UiRegistry registry, UiRoute route, Control instance, Action<UiViewContext>? onBind, bool ownsControl)` | 将现成 `Control` 实例注册到指定的无参保留路由上；关闭/弹出时仅隐藏而不销毁。 |
| 方法 | `void RegisterGodotRetained(UiRegistry registry, UiRoute route, Func<UiViewContext, Control> create, Action<Control, UiViewContext>? onRebind, bool ownsControl)` | 注册一个按需创建并保留实例的无参 Godot 控件路由：首次打开时调用工厂创建控件，关闭/弹出时隐藏保留， 停机时按 `ownsControl` 决定是否释放该控件（默认由框架拥有并释放）。 |
| 方法 | `void RegisterGodotRetained<TArgs>(UiRegistry registry, UiRoute<TArgs> route, Control instance, Action<TArgs, UiViewContext>? onBind, bool ownsControl)` | 将现成 `Control` 实例注册到指定的强类型参数保留路由上；关闭/弹出时仅隐藏而不销毁。 |
| 方法 | `void RegisterGodotRetained<TArgs>(UiRegistry registry, UiRoute<TArgs> route, Func<TArgs, UiViewContext, Control> create, Action<Control, TArgs, UiViewContext>? onRebind, bool ownsControl)` | 注册一个按需创建并保留实例的强类型参数 Godot 控件路由：首次打开时调用工厂创建控件，关闭/弹出时隐藏保留， 停机时按 `ownsControl` 决定是否释放该控件（默认由框架拥有并释放）。 |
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
| 属性 | `GodotUiInputBridge? InputBridge { get; set; }` | 获取或设置关联到当前 UI 根节点的 `GodotUiInputBridge` 实例（由 `GodotRuntimeExtensions` 自动写入， 也支持手动挂载桥接节点时由宿主写入，避免通过节点名称查找场景树）。当底层原生节点已释放或已入删除队列时自动返回 `null`。 |
| 属性 | `GodotUiRootOptions Options { get; set; }` | 获取或设置模态遮罩样式与点击关闭策略配置。 |
| 属性 | `IReadOnlyList<Control> PersistentOverlays { get; }` | 获取当前挂载在常驻玩法覆盖层上的有效控件只读快照（自动剔除已释放节点）。 |
| 属性 | `IUiService? UiService { get; set; }` | 获取或设置可选关联的 `IUiService`；当遮罩点击关闭开启且未设置自定义回调时用于执行返回关闭。 |
| 属性 | `Node? SceneMountRoot { get; set; }` | 获取或设置可选的场景挂载根节点（例如 `GodotGameHost` 的 `SceneMountRoot`）， 用于在所有模态关闭且原焦点失效时安全回退恢复玩法 HUD 焦点。 |
| 方法 | `bool ClearRouteScrim(string routeKey)` | 移除指定路由的独立遮罩配置。 返回：成功移除返回 `true`。 |
| 方法 | `bool DetachPersistentOverlay(Control overlay, bool queueFree)` | 从常驻玩法覆盖层卸载指定控件，并可选择立即释放。 返回：控件原先在追踪列表中返回 `true`。 |
| 方法 | `CanvasLayer GetOrCreatePersistentOverlayLayer()` | 获取或创建独立的常驻玩法覆盖层 `CanvasLayer`，其生命周期独立于玩法页面切换与普通 `IUiService.ClearAsync(CancellationToken)`。 返回：挂载于本根节点下的常驻玩法覆盖层。 |
| 方法 | `object? CaptureFocus()` | 继承自基类或接口文档。 |
| 方法 | `ValueTuple<bool, Color, bool> ResolveScrimPolicy(UiRouteOptions routeOptions, GodotUiRootOptions? rootOptions, GodotUiRouteScrimOptions? routeScrim)` | 按“路由显式覆盖 -&gt; Options.RouteScrims -&gt; UiRouteOptions -&gt; 全局默认”顺序解析最终遮罩策略（纯托管可测试辅助）。 返回：解析后的遮罩显隐、颜色与点击关闭策略。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void Attach(IUiView view, int layer, long order)` | 继承自基类或接口文档。 |
| 方法 | `void AttachPersistentOverlay(Control overlay)` | 将指定控件挂载到常驻玩法覆盖层；该控件不会因玩法页面跳转或默认 `IUiService.ClearAsync(CancellationToken)` 被卸载， 直至显式调用 `GodotUiRoot.DetachPersistentOverlay(Control, bool)` 或 `GodotUiRoot.ClearPersistentOverlays(bool)`。 |
| 方法 | `void ClearPersistentOverlays(bool queueFree)` | 显式清空全部挂载于常驻玩法覆盖层的控件。 |
| 方法 | `void ConfigureRouteScrim(string routeKey, Color? scrimColor, bool? dismissOnClick, bool? enabled)` | 为指定路由配置独立的遮罩背景色、点击关闭开关与显隐状态。 |
| 方法 | `void ConfigureRouteScrim(string routeKey, GodotUiRouteScrimOptions scrimOptions)` | 为指定路由配置独立的遮罩背景色、显隐与点击关闭策略。 |
| 方法 | `void Detach(IUiView view)` | 继承自基类或接口文档。 |
| 方法 | `void Focus(IUiView view)` | 继承自基类或接口文档。 |
| 方法 | `void RestoreFocus(object? bookmark)` | 继承自基类或接口文档。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 字段 | `const int DefaultPersistentOverlayLayer` | 常驻玩法覆盖层的默认渲染层级（位于常规玩法页面之上、模态对话框与开屏层之下）。 |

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
| 字段 | `static readonly StringName AttachPersistentOverlay` | — |
| 字段 | `static readonly StringName CleanupPersistentOverlay` | — |
| 字段 | `static readonly StringName ClearOwnedInputBridge` | — |
| 字段 | `static readonly StringName ClearPersistentOverlays` | — |
| 字段 | `static readonly StringName ClearRouteScrim` | — |
| 字段 | `static readonly StringName DetachPersistentOverlay` | — |
| 字段 | `static readonly StringName FindTopVisibleControl` | — |
| 字段 | `static readonly StringName FindTopVisibleModalControl` | — |
| 字段 | `static readonly StringName GetOrCreateLayer` | — |
| 字段 | `static readonly StringName GetOrCreatePersistentOverlayLayer` | — |
| 字段 | `static readonly StringName PruneDeadPersistentOverlays` | — |
| 字段 | `static readonly StringName ResolvePersistentOverlayCleanup` | — |
| 字段 | `static readonly StringName TryDeferInactiveFocusModeRestore` | — |
| 字段 | `static readonly StringName TryResolveActiveFocusRoot` | — |

### `GodotUiRoot.PropertyName` {#type-gframework-godot-ui-godotuiroot-propertyname}

`public class GodotUiRoot.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _inputBridge` | — |
| 字段 | `static readonly StringName _persistentOverlayLayer` | — |
| 字段 | `static readonly StringName EnableModalFocusTrap` | — |
| 字段 | `static readonly StringName InputBridge` | — |
| 字段 | `static readonly StringName RawInputBridge` | — |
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
| 属性 | `int PersistentOverlayLayer { get; set; }` | 获取或设置常驻玩法覆盖层（`GodotUiRoot.GetOrCreatePersistentOverlayLayer()`）的默认渲染层级（默认 `20`）。 |

### `GodotUiRouteScrimOptions` {#type-gframework-godot-ui-godotuiroutescrimoptions}

`public sealed class GodotUiRouteScrimOptions`

单路由模态遮罩覆盖配置：允许为特定路由定制遮罩颜色、是否启用遮罩以及点击遮罩是否自动关闭。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiRouteScrimOptions(Color? ScrimColor, bool? DismissOnClick, bool? Enabled)` | 单路由模态遮罩覆盖配置：允许为特定路由定制遮罩颜色、是否启用遮罩以及点击遮罩是否自动关闭。 |
| 属性 | `bool? DismissOnClick { get; init; }` | 可选的点击遮罩关闭开关；为空时沿用路由或全局设置。 |
| 属性 | `bool? Enabled { get; init; }` | 可选的遮罩显隐覆盖；为空时沿用路由的 `UiRouteOptions.ShowScrim` 或 `UiRouteOptions.Modal`。 |
| 属性 | `Color? ScrimColor { get; init; }` | 可选的路由专属遮罩背景色；为空时沿用全局 `GodotUiRootOptions.ModalShieldColor`。 |

### `GodotUiThemeExtensions` {#type-gframework-godot-ui-godotuithemeextensions}

`public static class GodotUiThemeExtensions`

提供基于缓存 `StringName` 的常用 Godot UI 布局与文本样式主题覆写扩展方法， 以及纯托管的十六进制颜色编码/解析辅助（零热路径字符串分配）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool ApplyScrollPadding(ScrollContainer scrollContainer, int paddingRight, int paddingLeft, int paddingTop, int paddingBottom)` | 查找 `ScrollContainer` 的直接 `MarginContainer` 子容器并应用防滚动条遮挡留白。 返回：找到直接 `MarginContainer` 子容器并完成设置返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryParseHexColor(string? hex, out Color color)` | 无异常、零正则解析十六进制颜色字符串（支持可选 `#` 前缀的 3/4/6/8 位十六进制格式）。 返回：输入合法并解析成功返回 `true`；否则返回 `false`。 |
| 方法 | `GridContainer ApplySeparation(GridContainer container, int horizontal, int vertical)` | 为 `GridContainer` 同时应用缓存键名的水平与垂直间距（`h_separation` / `v_separation`）。 返回：原网格容器实例。 |
| 方法 | `GridContainer ApplySeparation(GridContainer container, int separation)` | 为 `GridContainer` 应用相等的水平与垂直间距。 返回：原网格容器实例。 |
| 方法 | `MarginContainer ApplyMargins(MarginContainer container, int all)` | 为 `MarginContainer` 应用四边等宽内边距。 返回：原边距容器实例。 |
| 方法 | `MarginContainer ApplyMargins(MarginContainer container, int horizontal, int vertical)` | 为 `MarginContainer` 应用对称的水平与垂直内边距。 返回：原边距容器实例。 |
| 方法 | `MarginContainer ApplyMargins(MarginContainer container, int left, int top, int right, int bottom)` | 为 `MarginContainer` 应用四边独立内边距。 返回：原边距容器实例。 |
| 方法 | `MarginContainer ApplyMargins(MarginContainer container, SafeAreaInsets insets)` | 使用 `SafeAreaInsets` 为 `MarginContainer` 应用四边安全内边距。 返回：原边距容器实例。 |
| 方法 | `MarginContainer ApplyScrollPadding(MarginContainer contentHost, int paddingRight, int paddingLeft, int paddingTop, int paddingBottom)` | 为位于 `ScrollContainer` 内的 `MarginContainer` 应用防滚动条遮挡留白（默认右侧 `14px`）。 返回：原边距容器实例。 |
| 方法 | `string ToHex(Color color, bool includeAlpha)` | 将 `Color` 编码为大写十六进制字符串（`#RRGGBB` 或 `#RRGGBBAA`，适用于 BBCode `[color=#...]`）。 返回：带 `#` 前缀的大写十六进制颜色字符串。 |
| 方法 | `TContainer ApplySeparation<TContainer>(TContainer container, int separation)` | 为 `BoxContainer` 应用缓存键名的子项间距（`separation`）。 返回：原容器实例，便于链式配置。 |
| 方法 | `TControl ApplyTextOutline<TControl>(TControl control, int outlineSize, Color outlineColor)` | 为文本控件应用缓存键名的文字描边宽度与描边颜色（`outline_size` / `font_outline_color`）。 返回：原控件实例。 |
| 方法 | `TControl ApplyTextShadow<TControl>(TControl control, Color shadowColor, int offsetX, int offsetY, int outlineSize)` | 为文本控件应用缓存键名的文字阴影颜色、偏移与阴影描边宽度。 返回：原控件实例。 |

### `GodotUiView` {#type-gframework-godot-ui-godotuiview}

`public sealed class GodotUiView`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUiView(Control control, UiRouteOptions options)` | — |
| 构造函数 | `GodotUiView(Control control, UiRouteOptions options, bool ownsControl, string? routeKey)` | — |
| 属性 | `bool IsActive { get; }` | — |
| 属性 | `bool IsAlive { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool OwnsControl { get; }` | — |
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

### `HoverCardDelayController` {#type-gframework-godot-ui-hovercarddelaycontroller}

`public sealed class HoverCardDelayController`

纯托管悬浮检查卡延迟显示与移出宽限状态机： 在鼠标/焦点进入锚点后等待 `HoverCardDelayController.ShowDelaySeconds` 再显示卡片， 移出后保留 `HoverCardDelayController.HideGraceSeconds` 宽限期以允许平滑移动至卡片或相邻条目，避免闪烁。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HoverCardDelayController(float showDelaySeconds, float hideGraceSeconds)` | 纯托管悬浮检查卡延迟显示与移出宽限状态机： 在鼠标/焦点进入锚点后等待 `HoverCardDelayController.ShowDelaySeconds` 再显示卡片， 移出后保留 `HoverCardDelayController.HideGraceSeconds` 宽限期以允许平滑移动至卡片或相邻条目，避免闪烁。 |
| 属性 | `bool IsVisible { get; }` | 获取当前是否已进入可见态。 |
| 属性 | `float HideGraceSeconds { get; }` | 获取配置的隐藏宽限时长（秒）。 |
| 属性 | `float ShowDelaySeconds { get; }` | 获取配置的显示延迟时长（秒）。 |
| 属性 | `string? ActiveKey { get; }` | 获取当前正在展示的卡片键；隐藏时为 `null`。 |
| 属性 | `string? PendingKey { get; }` | 获取当前等待显示倒计时的候选卡片键。 |
| 方法 | `bool HideImmediately()` | 立即隐藏卡片并清空全部待定状态。 返回：若先前处于可见态返回 `true`。 |
| 方法 | `bool OnTriggerEnter(string key)` | 记录指针/焦点进入指定触发锚点。 返回：若可见态或活跃键立即发生变化则返回 `true`。 |
| 方法 | `bool Step(float deltaSeconds)` | 推进状态机计时并返回本次步进是否触发显示或隐藏切换。 返回：可见态或活跃键发生变化返回 `true`。 |
| 方法 | `void OnTriggerLeave(string key)` | 记录指针/焦点离开指定触发锚点。 |
| 方法 | `void SetPointerInsideCard(bool inside)` | 记录指针进入或离开卡片自身表面（卡片允许悬停交互时用于保持显示）。 |

### `HoverCardHost` {#type-gframework-godot-ui-hovercardhost}

`public sealed class HoverCardHost`

基于 `GodotAnchoredPopover` 与 `HoverCardDelayController` 的延迟悬浮检查卡宿主： 支持多触发源共享单个检查卡实例、保留视图重复挂载/退树安全、鼠标与焦点分离追踪、 自动视口夹取与可选 `HudAvoidRectRegistry` HUD 避让。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HoverCardHost()` | 无参构造（供 Godot 节点实例化路径兼容）。 |
| 构造函数 | `HoverCardHost(float showDelaySeconds, float hideGraceSeconds)` | 初始化延迟悬浮检查卡宿主。 |
| 属性 | `HoverCardDelayController DelayController { get; }` | 获取内部纯托管延迟显示状态机。 |
| 方法 | `IDisposable AttachTrigger(Control trigger, string cardKey, Action populateContent)` | 将指定触发控件绑定到本悬浮卡宿主（分别追踪鼠标悬停与键盘/手柄焦点，释放句柄可提前解绑）。 返回：用于提前取消该触发源绑定的 `IDisposable` 句柄。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void HideCardNow()` | 立即隐藏检查卡并复位延迟计时器。 |

### `HoverCardHost.MethodName` {#type-gframework-godot-ui-hovercardhost-methodname}

`public class HoverCardHost.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName ApplyVisibilityFromController` | — |
| 字段 | `static readonly StringName EnsureHostSignalsWired` | — |
| 字段 | `static readonly StringName HideCardNow` | — |
| 字段 | `static readonly StringName OnCardMouseEntered` | — |
| 字段 | `static readonly StringName OnCardMouseExited` | — |
| 字段 | `static readonly StringName UnwireHostSignals` | — |

### `HoverCardHost.PropertyName` {#type-gframework-godot-ui-hovercardhost-propertyname}

`public class HoverCardHost.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _hostSignalsWired` | — |

### `HoverCardHost.SignalName` {#type-gframework-godot-ui-hovercardhost-signalname}

`public class HoverCardHost.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `HudAvoidRectRegistry` {#type-gframework-godot-ui-hudavoidrectregistry}

`public sealed class HudAvoidRectRegistry`

纯托管 HUD 避让矩形注册表： 集中记录顶部资源栏、小地图、底部操作栏等常驻 HUD 占用区域，为悬浮检查卡、Tooltip 与浮动气泡提供 确定性的避让定位计算，防止浮层遮挡关键 HUD 信息或溢出视口安全区。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HudAvoidRectRegistry()` | — |
| 属性 | `int Count { get; }` | 获取当前已注册的 HUD 避让区域数量。 |
| 方法 | `bool Unregister(string regionId)` | 移除指定标识的 HUD 避让区域。 返回：成功移除返回 `true`。 |
| 方法 | `IReadOnlyList<Rect2> CollectActiveRects()` | 采集当前全部有效且具正面积的 HUD 避让矩形快照。 返回：当前生效的避让矩形列表。 |
| 方法 | `Rect2 ResolveAvoidedRect(Rect2 candidate, Rect2 viewportRect, float margin)` | 为候选浮层矩形计算避开已注册 HUD 区域且仍位于视口安全区内的推荐位置； 若原位置已无冲突则直接返回原位置（经视口夹取），否则在上下左右候选位移中择优选择冲突面积最小的落点。 返回：避让并视口夹取后的最终浮层矩形。 |
| 方法 | `void Clear()` | 清空全部已注册的 HUD 避让区域。 |
| 方法 | `void Register(string regionId, Func<Rect2?> rectProvider)` | 注册或替换一个按需采样的动态 HUD 避让矩形提供器（返回 `null` 表示当前不可见无需避让）。 |
| 方法 | `void SetRect(string regionId, Rect2 rect)` | 注册或替换一个静态 HUD 避让矩形。 |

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

### `InlineConfirmButtonController` {#type-gframework-godot-ui-inlineconfirmbuttoncontroller}

`public sealed class InlineConfirmButtonController`

纯托管内联二次确认按钮状态机：用于「恢复默认」「删除存档」等破坏性操作的原位二次点击确认， 首次点击进入武装倒计时窗口（默认 `4.0` 秒），窗口内再次点击返回 `true` 执行确认， 超时或切页/关窗时自动复位，免去额外的模态确认弹窗样板。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InlineConfirmButtonController(float confirmWindowSeconds)` | 纯托管内联二次确认按钮状态机：用于「恢复默认」「删除存档」等破坏性操作的原位二次点击确认， 首次点击进入武装倒计时窗口（默认 `4.0` 秒），窗口内再次点击返回 `true` 执行确认， 超时或切页/关窗时自动复位，免去额外的模态确认弹窗样板。 |
| 属性 | `bool IsArmed { get; }` | 获取当前是否正处于等待二次点击确认的武装态。 |
| 属性 | `float ConfirmWindowSeconds { get; }` | 获取配置的确认超时窗口时长（秒）。 |
| 属性 | `float RemainingSeconds { get; }` | 获取当前武装态剩余时间（秒）；未武装时为 `0`。 |
| 方法 | `bool ConfirmOrArm()` | 处理一次按钮点击：若当前未武装则进入武装倒计时并返回 `false`； 若当前已武装则立即复位并返回 `true` 表示用户已二次确认。 返回：已完成二次确认返回 `true`；首次点击进入武装态返回 `false`。 |
| 方法 | `bool Step(float deltaSeconds)` | 推进倒计时（通常在 `_Process(double delta)` 中调用）；超时后自动复位并触发 `InlineConfirmButtonController.StateChanged`。 返回：若本次步进导致超时复位则返回 `true`。 |
| 方法 | `void Arm()` | 主动进入或刷新武装倒计时窗口。 |
| 方法 | `void Reset()` | 立即退出武装态并清零倒计时。 |
| 事件 | `event EventHandler? StateChanged` | 当武装状态变化（进入武装态、确认复位或超时复位）时触发。 |

### `ModalWidthTier` {#type-gframework-godot-ui-modalwidthtier}

`public enum ModalWidthTier`

响应式模态弹窗的语义宽度档位预设，供 `GodotUiLayoutMeasure` 在不同视口尺寸下计算一致且不越界的模态宽度。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Compact` | 紧凑型模态（确认框、简短提示，建议范围 `360–480px`）。 |
| 字段 | `ExtraWide` | 超宽模态（图鉴、编队或复杂工作台，建议范围 `920–1180px`）。 |
| 字段 | `Standard` | 标准型模态（常规表单、详情卡，建议范围 `520–680px`）。 |
| 字段 | `Wide` | 宽幅模态（设置弹窗、双栏对比，建议范围 `720–920px`）。 |

### `NineSliceButtonChrome` {#type-gframework-godot-ui-nineslicebuttonchrome}

`public static class NineSliceButtonChrome`

九宫格按钮样式安全构建与校验工具：强制 5 态（`normal` / `hover` / `pressed` / `hover_pressed` / `disabled`） 共享唯一一组纹理边距与内容内边距（`UIB002`）、禁止按钮使用凹槽底板（`panel_recessed`）、 强制空心聚焦框（`UIB006`）并自动钳制最小控件尺寸（`UIB005`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `NineSliceValidationResult Validate(Vector2 textureSize, NineSliceMargins textureMargins, NineSliceMargins contentMargins, bool isRecessedSurface, bool focusDrawCenter)` | 对九宫格按钮尺寸、边距、语义表面与聚焦样式进行纯托管规则校验。 返回：校验结果及建议最小控件尺寸。 |
| 方法 | `StyleBoxFlat CreateHollowFocusBox(Color borderColor, NineSliceMargins contentMargins, int borderWidth, int cornerRadius)` | 创建符合 `UIB002` / `UIB006` 规范的空心聚焦框（`DrawCenter = false`）。 返回：空心 `StyleBoxFlat`。 |
| 方法 | `StyleBoxTexture CreateStateStyleBox(Texture2D texture, NineSliceMargins textureMargins, NineSliceMargins contentMargins)` | 按共享边距构造单个状态的九宫格 `StyleBoxTexture`。 返回：配置完成的 `StyleBoxTexture`。 |
| 方法 | `void EnforceMinimumSize(Control control, NineSliceMargins textureMargins)` | 确保控件的最小尺寸严格不小于九宫格切片边距之和（`UIB005`）。 |

### `NineSliceMargins` {#type-gframework-godot-ui-nineslicemargins}

`public readonly struct NineSliceMargins`

九宫格切片或内容内边距四边值（逻辑像素），用于在交互控件全部状态间强制保持边距一致（`UIB002`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NineSliceMargins(float Left, float Top, float Right, float Bottom)` | 九宫格切片或内容内边距四边值（逻辑像素），用于在交互控件全部状态间强制保持边距一致（`UIB002`）。 |
| 属性 | `bool IsValid { get; }` | 判断四边是否均为非负有限值。 |
| 属性 | `float Bottom { get; init; }` | 下边距（像素）。 |
| 属性 | `float HorizontalSum { get; }` | 获取水平边距之和（`Left + Right`）。 |
| 属性 | `float Left { get; init; }` | 左边距（像素）。 |
| 属性 | `float Right { get; init; }` | 右边距（像素）。 |
| 属性 | `float Top { get; init; }` | 上边距（像素）。 |
| 属性 | `float VerticalSum { get; }` | 获取垂直边距之和（`Top + Bottom`）。 |
| 方法 | `NineSliceMargins Symmetric(float horizontal, float vertical)` | 创建水平/垂直对称边距。 返回：对称边距实例。 |
| 方法 | `NineSliceMargins Uniform(float all)` | 创建四边等宽边距。 返回：等宽边距实例。 |

### `NineSliceValidationResult` {#type-gframework-godot-ui-nineslicevalidationresult}

`public readonly struct NineSliceValidationResult`

描述 `NineSliceButtonChrome` 的纯托管合规校验结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NineSliceValidationResult(bool IsValid, Vector2 MinControlSize, string? FailureReason)` | 描述 `NineSliceButtonChrome` 的纯托管合规校验结果。 |
| 属性 | `bool IsValid { get; init; }` | 是否全部通过 `UIB002` / `UIB005` / `UIB006` 约束。 |
| 属性 | `string? FailureReason { get; init; }` | 失败原因（通过时为 `null`）。 |
| 属性 | `Vector2 MinControlSize { get; init; }` | 根据纹理切片边距推导出的安全最小控件尺寸。 |

### `PopoverPlacement` {#type-gframework-godot-ui-popoverplacement}

`public enum PopoverPlacement`

锚定浮层相对于锚点矩形的首选停靠方向与空间不足时的自动翻转策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AboveOrBelow` | 优先置于锚点上方，上方空间不足时自动翻转至下方。 |
| 字段 | `BelowOrAbove` | 优先置于锚点下方，下方空间不足时自动翻转至上方（默认策略）。 |
| 字段 | `LeftOrRight` | 优先置于锚点左侧，左侧空间不足时自动翻转至右侧（适用于右侧工具栏或态势栏触发的浮层）。 |
| 字段 | `RightOrLeft` | 优先置于锚点右侧，右侧空间不足时自动翻转至左侧（适用于左侧栏触发的浮层）。 |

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

### `SafeOptionButton` {#type-gframework-godot-ui-safeoptionbutton}

`public static class SafeOptionButton`

安全的 `OptionButton` 配置工具：默认关闭 `FitToLongestItem`、启用省略号截断、 限制弹出菜单高度在视口比例与像素上限内，并幂等地将选中项提示同步到 `Control.TooltipText`（优先保留项级自定义提示）， 从构造期根除长译文撑爆表单行与下拉列表越界问题。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `int ComputeMaxPopupHeight(float viewportHeight, float viewportRatio, float maxHeightPx)` | 计算下拉弹出菜单允许的最大逻辑像素高度（纯托管数学函数）。 返回：最终弹出菜单最大高度（整数像素）。 |
| 方法 | `void Configure(OptionButton option, float width, float maxPopupViewportRatio, float maxPopupHeight, bool fitToLongestItem, bool expandFill, bool syncSelectedTooltip)` | 对指定 `OptionButton` 幂等应用安全宽度、省略截断、弹窗高度夹取与选中项提示同步。 |
| 方法 | `void SyncSelectedItemTooltip(OptionButton option)` | 将当前选中项的自定义提示（或回退至完整项文本）同步到 `Control.TooltipText`，确保省略截断后仍可悬停查看全文。 |

### `SegmentedChoiceBar` {#type-gframework-godot-ui-segmentedchoicebar}

`public sealed class SegmentedChoiceBar`

主题驱动的分段切换按钮栏（`HBoxContainer`）： 使用 `ToggleMode = true` 的原生 `Button` 承载分类页签与模式切换， 支持逐项脏态角标标记（`•`）、紧凑/拉伸布局控制、单项提示与禁用、按标识选中、 重复点击去重与合并刷新的确定性横向焦点邻居链，避免原生 `TabBar` 的样式僵化。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SegmentedChoiceBar()` | 无参构造（供 Godot 节点实例化与序列化路径兼容）。 |
| 构造函数 | `SegmentedChoiceBar(StringName? barVariation, StringName? itemVariation, Vector2? minButtonSize, BoxContainer.AlignmentMode alignment)` | 为旧版本二进制调用方保留的四参数构造重载（默认横向拉伸填充选项）。 |
| 构造函数 | `SegmentedChoiceBar(StringName? barVariation, StringName? itemVariation, Vector2? minButtonSize, BoxContainer.AlignmentMode alignment, bool expandItems)` | 初始化主题驱动的分段切换按钮栏。 |
| 属性 | `bool ExpandItems { get; set; }` | 获取或设置选项按钮是否横向拉伸填充；设为 `false` 时改为 `SizeFlags.ShrinkCenter`， 避免少量选项在宽容器中被过度拉长。 |
| 属性 | `int ActiveIndex { get; }` | 获取当前选中的索引；无选项时为 `-1`。 |
| 属性 | `int ChoiceCount { get; }` | 获取当前已添加的选项数量。 |
| 属性 | `IReadOnlyList<Button> Buttons { get; }` | 获取按顺序排列的原生按钮只读缓存视图（用于焦点图连线与测试断言）。 |
| 属性 | `StringName? ItemVariation { get; set; }` | 获取或设置选项按钮使用的主题变体。 |
| 属性 | `Vector2 MinButtonSize { get; set; }` | 获取或设置单个选项按钮的最小逻辑尺寸。 |
| 方法 | `bool SelectById(string choiceId)` | 按稳定选项标识同步选中态（不会额外触发 `SegmentedChoiceBar.ChoiceSelected`）。 返回：找到对应选项并选中返回 `true`；未命中或标识为空返回 `false`。 |
| 方法 | `Button AddChoice(string choiceId, string title, string? nodeName)` | 向分段栏追加一个选项按钮并标记延迟合并刷新横向焦点链。 返回：创建的原生 `Button`。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void ClearChoices()` | 清空全部已注册选项按钮并释放对应子节点。 |
| 方法 | `void SetAllDisabled(bool disabled)` | 统一启用或禁用栏内全部选项按钮（例如异步提交期间防止切换页签）。 |
| 方法 | `void SetChoiceDirty(string choiceId, bool isDirty)` | 按稳定选项标识切换该页签是否显示脏态提示点。 |
| 方法 | `void SetChoiceDisabled(int index, bool disabled)` | 单独启用或禁用指定索引的选项按钮。 |
| 方法 | `void SetChoiceTitle(int index, string title)` | 更新指定索引选项的本地化标题并保留当前脏态角标。 |
| 方法 | `void SetChoiceTooltip(int index, string? tooltip)` | 更新指定索引选项按钮的悬停提示文本。 |
| 方法 | `void SetSelectedIndex(int index)` | 按索引同步选中态（不会额外触发 `SegmentedChoiceBar.ChoiceSelected`）。 |
| 事件 | `event EventHandler? ChoiceSelected` | 当玩家点击某个非当前选中选项并切换选中索引时触发（可通过 `SegmentedChoiceBar.ActiveIndex` 读取最新索引）。 |

### `SegmentedChoiceBar.MethodName` {#type-gframework-godot-ui-segmentedchoicebar-methodname}

`public class SegmentedChoiceBar.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName AddChoice` | — |
| 字段 | `static readonly StringName ClearChoices` | — |
| 字段 | `static readonly StringName FlushFocusChain` | — |
| 字段 | `static readonly StringName OnButtonPressed` | — |
| 字段 | `static readonly StringName ResolveItemHorizontalSizeFlags` | — |
| 字段 | `static readonly StringName ScheduleFocusChainRefresh` | — |
| 字段 | `static readonly StringName SelectById` | — |
| 字段 | `static readonly StringName SetAllDisabled` | — |
| 字段 | `static readonly StringName SetChoiceDirty` | — |
| 字段 | `static readonly StringName SetChoiceDisabled` | — |
| 字段 | `static readonly StringName SetChoiceTitle` | — |
| 字段 | `static readonly StringName SetChoiceTooltip` | — |
| 字段 | `static readonly StringName SetSelectedIndex` | — |
| 字段 | `static readonly StringName ShouldEmitChoiceSelected` | — |

### `SegmentedChoiceBar.PropertyName` {#type-gframework-godot-ui-segmentedchoicebar-propertyname}

`public class SegmentedChoiceBar.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _activeIndex` | — |
| 字段 | `static readonly StringName _expandItems` | — |
| 字段 | `static readonly StringName _focusChainDirty` | — |
| 字段 | `static readonly StringName _focusChainFlushQueued` | — |
| 字段 | `static readonly StringName ActiveIndex` | — |
| 字段 | `static readonly StringName ChoiceCount` | — |
| 字段 | `static readonly StringName ExpandItems` | — |
| 字段 | `static readonly StringName ItemVariation` | — |
| 字段 | `static readonly StringName MinButtonSize` | — |

### `SegmentedChoiceBar.SignalName` {#type-gframework-godot-ui-segmentedchoicebar-signalname}

`public class SegmentedChoiceBar.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `ToastAlignment` {#type-gframework-godot-ui-toastalignment}

`public enum ToastAlignment`

定义 `GodotToastStack` 在视口走廊内的停靠对齐预设。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `BottomCenter` | 底部居中停靠（卡片水平居中并向上生长）。 |
| 字段 | `BottomLeft` | 左下角停靠（卡片向右与向上生长）。 |
| 字段 | `BottomRight` | 右下角停靠（卡片向左与向上生长）。 |
| 字段 | `TopCenter` | 顶部居中停靠（卡片水平居中并向下生长）。 |
| 字段 | `TopLeft` | 左上角停靠（卡片向右与向下生长）。 |
| 字段 | `TopRight` | 右上角停靠（默认，卡片向左与向下生长）。 |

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

纯托管轻提示队列控制器：支持最大同时展示上限、溢出等待队列（`ToastQueueController.MaxQueuedItems`）、 走廊像素高度预算（`ToastQueueController.MaxCorridorHeightPx`）、退出动画占位槽（`ToastQueueController.ExitHoldDurationSeconds`）、 按可选去重键刷新合并与撤回、按优先级淘汰、单条过期暂停与稳态零分配时间步进， 可供 `GodotToastStack` 或无头单元测试独立使用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ToastQueueController(int maxVisible, double defaultDurationSeconds)` | 初始化轻提示队列控制器。 |
| 属性 | `double ExitHoldDurationSeconds { get; set; }` | 获取或设置提示过期或关闭后保留退出动画占位槽的时长（秒，默认 `0.0` 即立即移除）； 大于 `0.0` 时退出中的卡片继续占用可见槽位直至占位期结束或调用 `ToastQueueController.CompleteExitHold(long)`。 |
| 属性 | `float DefaultEstimatedItemHeightPx { get; set; }` | 获取或设置尚未测量实际高度时的默认单条卡片估算高度（像素，默认 `56f`）。 |
| 属性 | `float ItemSpacingPx { get; set; }` | 获取或设置相邻提示卡片之间的间距（像素，默认 `8f`），参与走廊高度预算计算。 |
| 属性 | `float MaxCorridorHeightPx { get; set; }` | 获取或设置提示栈走廊的最大像素高度预算（默认 `0f` 表示不按像素高度限制）； 始终允许至少 1 条活跃提示，避免单条提示超高时死锁。 |
| 属性 | `int ActiveCount { get; }` | 获取当前活跃轻提示条数（零堆分配）。 |
| 属性 | `int ExitingCount { get; }` | 获取当前处于退出动画占位期内的条数（零堆分配）。 |
| 属性 | `int MaxQueuedItems { get; set; }` | 获取或设置溢出等待队列最大容量（默认 `0`，即沿用满载直接按优先级淘汰旧条目的行为； 大于 `0` 时超出可见上限或走廊高度预算的新提示将进入等待队列，待空位释放后自动晋升）。 |
| 属性 | `int MaxVisible { get; set; }` | 获取或设置同屏最多同时显示的轻提示条数（至少为 `1`）； 运行期动态缩小时会自动按最低优先级最早条目裁剪或回退至等待队列，扩容时立即从等待队列晋升，无需销毁重建控制器。 |
| 属性 | `int OccupiedSlotCount { get; }` | 获取当前占用的可见槽位总数（活跃条数 + 退出动画占位条数）。 |
| 属性 | `int QueuedCount { get; }` | 获取当前溢出等待队列条数（零堆分配）。 |
| 属性 | `IReadOnlyList<ToastMessage> ActiveMessages { get; }` | 获取当前活跃轻提示列表的实时只读视图（按入队顺序排列，缓存的视图引用实时反映后续变更）。 |
| 属性 | `IReadOnlyList<ToastMessage> ExitingMessages { get; }` | 获取当前处于退出动画占位期内消息的实时只读视图（其 `ToastMessage.RemainingSeconds` 表示剩余占位秒数，缓存的视图引用实时反映后续变更）。 |
| 属性 | `IReadOnlyList<ToastMessage> QueuedMessages { get; }` | 获取当前溢出等待队列的实时只读视图（缓存的视图引用实时反映后续变更）。 |
| 方法 | `bool CompleteExitHold(long id)` | 提前结束指定退出占位槽的退出动画并释放槽位（同时尝试晋升等待队列）。 返回：找到并释放该占位槽返回 `true`。 |
| 方法 | `bool Dismiss(long id)` | 按消息 ID 主动关闭指定轻提示（可匹配活跃、等待队列或退出占位中的条目）。 返回：找到并关闭返回 `true`。 |
| 方法 | `bool DismissByDedupeKey(string deduplicationKey)` | 按去重键主动关闭指定轻提示（依次匹配活跃列表、等待队列或退出占位槽中的条目）。 返回：找到并关闭对应条目返回 `true`；键为空白或未命中返回 `false`。 |
| 方法 | `bool PauseExpiration(long id, bool paused)` | 暂停或恢复指定轻提示的自动过期倒计时（例如玩家将鼠标悬停在卡片上阅读时）。 返回：找到对应活跃消息返回 `true`；未找到返回 `false`。 |
| 方法 | `bool Update(double deltaSeconds)` | 按帧时间推进所有未暂停的活跃提示倒计时与退出动画占位槽倒计时， 将过期条目移入退出占位槽或彻底移除，并在空出槽位后自动晋升等待队列中的下一批提示。 在无条目过期或晋升的稳态帧中严格保持零托管堆分配。 返回：本帧是否有条目状态发生移除、进入退出占位或晋升。 |
| 方法 | `float ComputeOccupiedCorridorHeightPx()` | 计算当前所有占用槽位卡片（活跃 + 退出占位）的累计走廊像素高度（含卡片间距）。 返回：累计像素高度。 |
| 方法 | `ToastMessage? Enqueue(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey)` | 为旧版本二进制调用方保留的四参数入队重载，默认使用 `ToastPriority.Normal`。 返回：新增或刷新后的 `ToastMessage`；文本为空白或被更高优先级队列满载丢弃时返回 `null`。 |
| 方法 | `ToastMessage? Enqueue(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey, ToastPriority priority)` | 向队列推送一条轻提示；若提供 `deduplicationKey` 且已存在相同键（活跃或等待队列中），则刷新文案、取较高优先级与倒计时并递增重复计数； 当开启 `ToastQueueController.MaxQueuedItems` 且可见槽位或走廊高度预算已满时，新提示进入等待队列待空闲后晋升； 未开启等待队列时按优先级淘汰最早的最低优先级活跃条目（若所有活跃消息均严格高于新消息优先级，则忽略新消息并返回 `null`）。 返回：新增或刷新后的 `ToastMessage`；文本为空白或被满载高优先级队列丢弃时返回 `null`。 |
| 方法 | `void Clear()` | 清空全部活跃、等待队列与退出占位轻提示。 |
| 方法 | `void ReportItemHeight(long id, float heightPx)` | 上报指定消息卡片的实际测量像素高度，用于走廊高度预算精确判定。 |
| 事件 | `event EventHandler? Changed` | 当活跃列表、等待队列或退出占位列表发生状态变更时触发。 |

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
| 属性 | `bool ActiveIsRichText { get; }` | 获取当前可见正文是否请求按 BBCode 富文本模式渲染。 |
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
| 方法 | `bool RequestShow(object targetKey, string body, Rect2 anchorRect, string? title, bool isRichText)` | 请求展示指定目标的提示（支持显式声明 BBCode 富文本正文）；若目标文本与标题均为空则隐藏。 返回：若立即导致可见状态或内容变化返回 `true`。 |
| 方法 | `bool Update(double deltaSeconds)` | 按帧时间推进延迟计时器与切换宽限期。 返回：本帧触发了提示显示或切换返回 `true`。 |
| 方法 | `Rect2 ComputeSnappedRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, float margin, float gap)` | 基于 `GodotUiLayoutMeasure.ComputeClampedPopoverRect(Rect2, Vector2, Rect2, float, float)` 计算整像素对齐且防越界的提示框矩形（纯托管数学函数）。 返回：坐标与尺寸均已对齐至整像素的视口内矩形。 |

### `Ui` {#type-gframework-godot-ui-ui}

`public static class Ui`

薄型、主题优先（Theme-First）且构造即安全的原生 Godot `Control` 工厂： 直接返回原生 Godot 控件以保持 100% 引擎互操作，并在构造期固化安全滚动边距、受控表单宽度、 自动换行与等宽数字约束，消除命令式 UI 样板并杜绝内联样式漂移。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Button Button(StringName? variation, string? text, Action? onPressed, Vector2? minSize, bool toggleMode)` | 创建主题驱动按钮并可选挂载点击回调。 返回：配置完成的 `Ui.Button(StringName, string, Action, Vector2?, bool)`。 |
| 方法 | `CenterContainer Center(bool fullRect)` | 创建默认穿透鼠标事件的居中容器（全屏时自动调用 `SetAnchorsAndOffsetsPreset`）。 返回：配置完成的 `CenterContainer`。 |
| 方法 | `Control Spacer(bool expandX, bool expandY)` | 创建不拦截鼠标事件的弹性占位控件。 返回：配置完成的占位 `Control`。 |
| 方法 | `HBoxContainer HBox(StringName? variation, bool expandFill, BoxContainer.AlignmentMode alignment)` | 创建主题驱动的水平布局容器。 返回：配置完成的 `HBoxContainer`。 |
| 方法 | `Label Label(StringName? variation, HorizontalAlignment alignment, string? text)` | 创建主题驱动的单行文本标签。 返回：配置完成的 `Ui.Label(StringName, HorizontalAlignment, string)`。 |
| 方法 | `Label TabularLabel(StringName? variation, HorizontalAlignment alignment, string? sampleTextForMinWidth, FontFile? fontFile)` | 创建适用于 HUD 计时器/资源计数的等宽数字标签，并可选按样例文本锁定稳定最小宽度。 返回：配置完成的等宽数字 `Ui.Label(StringName, HorizontalAlignment, string)`。 |
| 方法 | `Label WrappedLabel(StringName? variation, string? text)` | 创建默认开启智能自动换行与水平展开的段落标签（兼容预热测量）。 返回：配置完成的自动换行 `Ui.Label(StringName, HorizontalAlignment, string)`。 |
| 方法 | `MarginContainer Margin(StringName? variation, bool expandFill)` | 创建主题驱动的外边距容器。 返回：配置完成的 `MarginContainer`。 |
| 方法 | `OptionButton Dropdown(float width, Action<int>? onSelected, StringName? variation)` | 创建受控安全下拉选项控件（自动禁用 `FitToLongestItem`、启用省略号截断、限制弹窗高度并同步选中项提示）。 返回：配置完成的 `OptionButton`。 |
| 方法 | `PanelContainer Panel(StringName? variation, bool expandFill)` | 创建主题驱动的面板容器。 返回：配置完成的 `PanelContainer`。 |
| 方法 | `RichTextLabel WrappedRichText(StringName? variation, string? bbcode)` | 创建自适应内容高度的自动换行富文本标签。 返回：配置完成的 `RichTextLabel`。 |
| 方法 | `UiSafeScroll SafeScroll(StringName? marginVariation, out VBoxContainer body, StringName? contentVariation, bool expandFill)` | 创建带安全内边距与自动换行同步的垂直滚动容器（`UIB004`）。 返回：配置完成的 `UiSafeScroll`。 |
| 方法 | `ValueTuple<HBoxContainer, Label> FormRow(Node parent, string labelOrKey, Control editor, UiSubscriptionScope? scope, ILocalizationService? localization, FormFieldRole role, StringName? rowVariation, StringName? labelVariation)` | 在父容器中追加受控两列表单行，并可选通过 `UiSubscriptionScope` 绑定语言切换自动刷新。 返回：创建并已挂载的行容器与左侧标签。 |
| 方法 | `VBoxContainer VBox(StringName? variation, bool expandFill)` | 创建主题驱动的垂直布局容器。 返回：配置完成的 `VBoxContainer`。 |
| 方法 | `void LockWidthToSample(Label label, string sampleText, float extraPaddingPx)` | 按给定最宽样例文本测量并锁定 `Ui.Label(StringName, HorizontalAlignment, string)` 的水平最小宽度，防止高频数字跳动引发父容器重排。 |

### `UiControlExtensions` {#type-gframework-godot-ui-uicontrolextensions}

`public static class UiControlExtensions`

原生 Godot `Control` 的轻量组合扩展方法，保持原生控件互操作并减少命令式样板语句数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `TControl AddTo<TControl>(TControl control, Node parent)` | 将控件挂载到指定父节点并返回自身，便于单行组合声明。 返回：原控件实例。 |
| 方法 | `TControl WithMinSize<TControl>(TControl control, float width, float height)` | 设置控件最小逻辑宽高并返回自身。 返回：原控件实例。 |
| 方法 | `TControl WithMinSize<TControl>(TControl control, Vector2 minSize)` | 设置控件最小逻辑尺寸并返回自身。 返回：原控件实例。 |
| 方法 | `TControl WithMouseFilter<TControl>(TControl control, Control.MouseFilterEnum filter)` | 设置控件鼠标事件过滤策略并返回自身。 返回：原控件实例。 |
| 方法 | `TControl WithName<TControl>(TControl control, string name)` | 设置控件节点名称并返回自身。 返回：原控件实例。 |
| 方法 | `TControl WithTooltip<TControl>(TControl control, string? tooltip)` | 设置控件悬停提示文案并返回自身。 返回：原控件实例。 |
| 方法 | `TControl WithVariation<TControl>(TControl control, StringName? variation)` | 设置控件主题变体（`ThemeTypeVariation`）并返回自身。 返回：原控件实例。 |

### `UiDirtyGroup` {#type-gframework-godot-ui-uidirtygroup}

`public sealed class UiDirtyGroup`

零分配 HUD 脏值槽位分组协调器：通过轻量整型代数计数器统一管理多个 `UiDirtySlot<T>`， 在语言切换、字号缩放或整页重置时一次调用 `UiDirtyGroup.InvalidateAll()` 即可使所有槽位在下一帧自动重绘， 无需维护委托列表、闭包或手工逐个清零缓存字段。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiDirtyGroup()` | — |
| 属性 | `int Generation { get; }` | 获取当前脏值组代数（每次调用 `UiDirtyGroup.InvalidateAll()` 单调递增）。 |
| 方法 | `UiDirtySlot<T> CreateSlot<T>(IEqualityComparer<T>? comparer)` | 创建一个绑定到本组的零分配值类型脏值槽位。 返回：绑定至当前组的 `UiDirtySlot<T>`。 |
| 方法 | `void InvalidateAll()` | 使本组下所有 `UiDirtySlot<T>` 失效，强制下次 `Update` 视为脏并重新渲染。 |

### `UiDirtySlot<T>` {#type-gframework-godot-ui-uidirtyslot-1}

`public struct UiDirtySlot<T>`

面向高频快照推送 HUD 的零分配值类型脏值槽位： 仅当新值相对上次缓存值发生变化或所属 `UiDirtyGroup` 已整体失效时返回 `true`， 避免未变化帧反复格式化字符串与触发布局重排（满足 `GF_Godot_004` 热路径零分配纪律）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiDirtySlot(UiDirtyGroup? group, IEqualityComparer<T>? comparer)` | 面向高频快照推送 HUD 的零分配值类型脏值槽位： 仅当新值相对上次缓存值发生变化或所属 `UiDirtyGroup` 已整体失效时返回 `true`， 避免未变化帧反复格式化字符串与触发布局重排（满足 `GF_Godot_004` 热路径零分配纪律）。 |
| 属性 | `bool HasValue { get; }` | 获取当前是否已写入过有效快照值且未被所属组失效。 |
| 属性 | `T Value { get; }` | 获取最近一次提交的快照值。 |
| 方法 | `bool Update(T next)` | 以新值 `next` 比较并更新槽位；若值发生变化、首次写入或所属组已失效则更新缓存并返回 `true`。 返回：需要刷新 UI 时返回 `true`；未变化时返回 `false`。 |
| 方法 | `void Invalidate()` | 仅使当前槽位失效，强制下一次 `UiDirtySlot<T>.Update(T)` 返回 `true`。 |

### `UiFocusPolicy` {#type-gframework-godot-ui-uifocuspolicy}

`public enum UiFocusPolicy`

控制 `GodotUiInputBridge` 在不同输入设备模式下的交互控件焦点策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Always` | 始终允许键盘、鼠标与手柄遵循 Godot 默认焦点规则与导航焦点恢复（默认值，保持向后兼容）。 |
| 字段 | `GamepadOnly` | 仅在手柄为当前活跃输入设备时启用交互控件焦点、焦点恢复与 `ScrollContainer` 自动滚动跟随； 切换回键鼠时自动释放非文本输入控件焦点并将托管交互控件切回 `FocusModeEnum.None`， 防止点击按钮残留焦点在后续按空格/回车键时误触发按钮激活。 |

### `UiFormField` {#type-gframework-godot-ui-uiformfield}

`public static class UiFormField`

角色感知的表单行构造工具：在构造期阻止对下拉框、开关、数值微调等受控控件施加 `ExpandFill`， 根除宽屏下表单控件被拉宽到 500–900px 导致的热区膨胀与视觉失衡（`UIB019` / `UIB020`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool ShouldRestrictHorizontalExpand(FormFieldRole role)` | 判断给定表单角色是否应禁止水平 `ExpandFill` 拉伸（纯托管规则函数）。 返回：受控宽度角色返回 `true`。 |
| 方法 | `ValueTuple<HBoxContainer, Label> Create(string labelText, Control editor, FormFieldRole role, StringName? rowVariation, StringName? labelVariation, float labelMinWidth, float editorMaxOrMinWidth)` | 创建标准两列表单行（左侧自适应标题标签，右侧按角色约束宽度的交互控件）。 返回：行容器与左侧标签控件。 |

### `UiModalEntry` {#type-gframework-godot-ui-uimodalentry}

`public sealed class UiModalEntry`

描述压入 `UiModalStackCoordinator` 的单个局内或本地模态条目契约（纯托管无头模型）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiModalEntry(string ModalId, Action OnDismiss, bool DismissOnCancel, Func<bool>? BeforeCancel, PauseGroup? PauseGroup)` | 描述压入 `UiModalStackCoordinator` 的单个局内或本地模态条目契约（纯托管无头模型）。 |
| 属性 | `Action OnDismiss { get; init; }` | 请求关闭该模态时执行的动作。 |
| 属性 | `bool DismissOnCancel { get; init; }` | 是否允许 `ui_cancel` / `Esc` 关闭该模态（默认 `true`）。 |
| 属性 | `Func<bool>? BeforeCancel { get; init; }` | 可选取消前置拦截钩子；返回 `true` 表示已消费本次取消（例如先关闭子菜单或取消蓝图放置），不再关闭模态。 |
| 属性 | `Func<Control?>? FocusRootResolver { get; init; }` | 获取或设置可选的焦点根控件解析委托；供 `UiModalStackCoordinator.ResolveActiveFocusRoot()` 与 `GodotUiInputBridgeOptions.FocusRootResolver` 联动解析当前栈顶活跃焦点子树。 |
| 属性 | `int ConfirmDebounceMs { get; init; }` | 获取或设置模态打开后的交互/确认防抖保护时长（毫秒，默认 `0` 表示不启用防抖）。 |
| 属性 | `int Priority { get; init; }` | 获取或设置模态优先级（数值越高越靠近栈顶；同优先级按后进先出顺序排列，默认 `0`）。 |
| 属性 | `PauseGroup? PauseGroup { get; init; }` | 可选需要随模态生命周期自动持有的暂停分组。 |
| 属性 | `string ModalId { get; init; }` | 唯一模态标识。 |
| 属性 | `string? ExclusivityGroup { get; init; }` | 获取或设置可选互斥分组名称；非空时压入同组新模态会自动关闭该组内已存在的活跃模态。 |

### `UiModalStackCoordinator` {#type-gframework-godot-ui-uimodalstackcoordinator}

`public sealed class UiModalStackCoordinator`

纯托管局内/本地子模态栈协调器：统一管理优先级与后进先出（LIFO）弹窗层级、单活/互斥分组策略、 重复打开防护、打开后交互防抖窗口、`Esc`/`ui_cancel` 优先级消费钩子、 `IPauseStackManager` 暂停令牌生命周期以及面向 `GodotUiInputBridgeOptions.FocusRootResolver` 的焦点根解析。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiModalStackCoordinator(IPauseStackManager? pauseManager, bool allowStacking)` | 使用默认单调时钟初始化局内/本地子模态栈协调器。 |
| 构造函数 | `UiModalStackCoordinator(IPauseStackManager? pauseManager, bool allowStacking, Func<long>? clockMilliseconds)` | 纯托管局内/本地子模态栈协调器：统一管理优先级与后进先出（LIFO）弹窗层级、单活/互斥分组策略、 重复打开防护、打开后交互防抖窗口、`Esc`/`ui_cancel` 优先级消费钩子、 `IPauseStackManager` 暂停令牌生命周期以及面向 `GodotUiInputBridgeOptions.FocusRootResolver` 的焦点根解析。 |
| 属性 | `bool HasActiveModal { get; }` | 获取当前是否存在活跃模态。 |
| 属性 | `Func<Control?>? FallbackFocusRootResolver { get; set; }` | 获取或设置当活跃模态栈为空或各条目均未提供有效 `UiModalEntry.FocusRootResolver` 时的回退焦点根解析委托。 |
| 属性 | `int Count { get; }` | 获取当前活跃模态数量。 |
| 属性 | `string? TopModalId { get; }` | 获取当前栈顶模态标识；栈空时返回 `null`。 |
| 属性 | `UiModalEntry? TopEntry { get; }` | 获取当前栈顶模态条目；栈空时返回 `null`。 |
| 方法 | `bool HandleCancel()` | 按栈顶优先级处理 `ui_cancel` / `Esc`： 先执行栈顶条目的 `BeforeCancel` 钩子，未消费时若允许取消则出栈并调用 `OnDismiss`， 若栈顶禁止取消则仍返回 `true` 以阻断取消事件穿透至底层玩法。 返回：若存在活跃模态并消费了本次取消输入则返回 `true`；栈空返回 `false`。 |
| 方法 | `bool IsInputDebounced(string? modalId)` | 检查指定模态（或 `modalId` 为 `null` 时的当前栈顶模态）是否仍处于打开后的防抖保护期内。 返回：若目标模态处于 `UiModalEntry.ConfirmDebounceMs` 防抖窗口内则返回 `true`。 |
| 方法 | `bool IsOpen(string modalId)` | 判断指定模态是否已在栈中活跃。 返回：若已在栈中则返回 `true`。 |
| 方法 | `bool Push(UiModalEntry entry)` | 将模态按 `UiModalEntry.Priority`（同优先级按 LIFO）压入栈中； 若相同 `ModalId` 已活跃则忽略并返回 `false`。 当配置了非空 `UiModalEntry.ExclusivityGroup` 时，会先关闭同互斥分组内已有活跃模态。 返回：成功压栈返回 `true`；重复打开或已释放返回 `false`。 |
| 方法 | `bool PushExclusive(UiModalEntry entry, string? exclusivityGroup)` | 以互斥方式压入模态：在禁用堆叠（`allowStacking == false`）或未指定互斥组时关闭全部活跃模态； 在允许堆叠且指定了 `exclusivityGroup` 或条目的 `UiModalEntry.ExclusivityGroup` 时， 仅关闭该互斥分组内的既有活跃模态。全程保留调用方原始 `entry` 引用，确保按引用 `UiModalStackCoordinator.Remove(UiModalEntry)` 可精准移除。 返回：成功压栈返回 `true`；重复打开或已释放返回 `false`。 |
| 方法 | `bool Remove(string modalId)` | 从栈中移除指定模态并释放其持有的暂停令牌（不会重复触发 `OnDismiss`）。 返回：成功移除返回 `true`。 |
| 方法 | `bool Remove(UiModalEntry entry)` | 按条目引用精确移除指定模态并释放其暂停令牌（防止同名新模态被旧外壳误删）。 返回：在栈中找到并移除该精确条目返回 `true`。 |
| 方法 | `Control? ResolveActiveFocusRoot()` | 自栈顶向下解析首个有效的活跃模态焦点根控件；若均未提供或无效，则回退至 `UiModalStackCoordinator.FallbackFocusRootResolver`。 可直接绑定为 `GodotUiInputBridgeOptions.FocusRootResolver`。 返回：当前应承接手柄/键盘导航的焦点根控件，或 `null`。 |
| 方法 | `void CloseAll()` | 按栈顶优先顺序关闭并清空所有活跃模态。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler? StackChanged` | 当活跃模态栈发生变化时触发。 |

### `UiPooledList<TKey, TItem, TRow>` {#type-gframework-godot-ui-uipooledlist-3}

`public sealed class UiPooledList<TKey, TItem, TRow>`

基于 `UiListDiffPlanner<T>` 的对象池化 Godot 列表管理器： 在数据列表更新时复用已挂载行节点与离屏空闲节点池，按最小 diff 执行增量新增、原地重绑、重排与回收， 消除整表 `QueueFree()` 与重复重建造成的布局抖动与 GC 压力。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiPooledList(Container container, Func<TItem, TKey> keySelector, Func<TRow> createRow, Action<TRow, TItem, int> bindRow, Action<TRow>? resetRow, IEqualityComparer<TKey>? keyComparer, int maxPoolSize)` | 初始化对象池化列表管理器。 |
| 属性 | `int ActiveCount { get; }` | 获取当前已挂载展示的活跃行数量。 |
| 属性 | `int MaxPoolSize { get; set; }` | 获取或设置对象池保留的最大空闲行节点数量（调低时立即裁剪多余空闲节点）。 |
| 属性 | `int PooledCount { get; }` | 获取当前缓存于空闲对象池中的离屏行节点数量。 |
| 属性 | `IReadOnlyList<TKey> ActiveKeys { get; }` | 获取当前活跃行对应的有序键独立快照副本（不受后续同步或清空影响）。 |
| 方法 | `bool TryGetActiveRow(TKey key, out TRow? row)` | 按唯一键查找当前处于活跃展示状态的行控件。 返回：存在有效活跃行控件时返回 `true`。 |
| 方法 | `UiListDiffPlan<TKey> Sync(IReadOnlyList<TItem> items)` | 使用 `UiListDiffPlanner<T>` 将宿主容器中的行控件增量同步至最新数据集合。 返回：本次同步执行的确定性增量更新计划。 |
| 方法 | `void Clear()` | 移除全部活跃行并按 `UiPooledList<T1, T2, T3>.MaxPoolSize` 归还对象池（超出上限部分安全销毁）。 |
| 方法 | `void ClearPool()` | 立即释放对象池中全部离屏空闲行节点。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

### `UiReactiveBindingExtensions` {#type-gframework-godot-ui-uireactivebindingextensions}

`public static class UiReactiveBindingExtensions`

基于 `UiSubscriptionScope` 的薄型响应式绑定适配器： 面向设置页、元进度与商店等慢速状态，将 `IReadonlyBindableProperty<T>`、`IBindableProperty<T>`、 `IReadonlyStore<T>` 切片选择器与 `ILocalizationService` 以可重绑方式绑定到原生 Godot 控件； 所有原生控件写入均确保在宿主 UI 线程上派发，并在退树或解绑后自动丢弃迟到的跨线程排队回调。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `UiSubscriptionScope Bind<T>(UiSubscriptionScope scope, IReadonlyBindableProperty<T> property, Action<T> onValue)` | 以可重绑方式订阅只读可绑定属性，并在首次挂载及每次重绑时立即派发当前值。 返回：当前订阅作用域以便链式调用。 |
| 方法 | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, Button button, string key)` | 以零装箱方式将本地化键绑定至 `Button.Text`，语言切换与保留视图重入树时自动在 UI 线程刷新。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, Button button, string key, Func<object?[]> argumentsProvider)` | 将本地化键与动态格式化参数提供器绑定至 `Button.Text`，在首次挂载、语言切换及保留视图重入树时重新求值参数并在 UI 线程刷新。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, Label label, string key)` | 以零装箱方式将本地化键绑定至 `Label.Text`，语言切换与保留视图重入树时自动在 UI 线程刷新。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, Label label, string key, Func<object?[]> argumentsProvider)` | 将本地化键与动态格式化参数提供器绑定至 `Label.Text`，在首次挂载、语言切换及保留视图重入树时重新求值参数并在 UI 线程刷新。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, RichTextLabel richTextLabel, string key)` | 以零装箱方式将本地化键绑定至 `RichTextLabel.Text`，语言切换与保留视图重入树时自动在 UI 线程刷新。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, RichTextLabel richTextLabel, string key, Func<object?[]> argumentsProvider)` | 将本地化键与动态格式化参数提供器绑定至 `RichTextLabel.Text`，在首次挂载、语言切换及保留视图重入树时重新求值参数并在 UI 线程刷新。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindLocalizedTooltip(UiSubscriptionScope scope, ILocalizationService localization, Control control, string key)` | 以零装箱方式将本地化键绑定至 `Control.TooltipText`，语言切换与保留视图重入树时自动在 UI 线程刷新。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindLocalizedTooltip(UiSubscriptionScope scope, ILocalizationService localization, Control control, string key, Func<object?[]> argumentsProvider)` | 将本地化键与动态格式化参数提供器绑定至 `Control.TooltipText`，语言切换与保留视图重入树时自动在 UI 线程刷新。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindSelected<TState, TSlice>(UiSubscriptionScope scope, IReadonlyStore<TState> store, Func<TState, TSlice> selector, Action<TSlice> onChanged, IEqualityComparer<TSlice>? comparer)` | 基于切片选择器订阅 `IReadonlyStore<T>`：仅在首次挂载/重绑以及所选切片相对上次值实际变化时触发回调， 过滤无关状态分支更新引发的无效界面重绘。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindText<T>(UiSubscriptionScope scope, IReadonlyBindableProperty<T> property, Label label, Func<T, string>? formatter)` | 将只读可绑定属性格式化后单向绑定至 `Label.Text`（跨线程变更自动切回 UI 线程，解绑后丢弃迟到更新）。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindTwoWay(UiSubscriptionScope scope, IBindableProperty<bool> property, BaseButton toggle)` | 将布尔可绑定属性与切换按钮（如 `CheckButton` / `CheckBox`）建立主线程安全的防重入双向绑定。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindTwoWay(UiSubscriptionScope scope, IBindableProperty<double> property, Range range)` | 将双精度可绑定属性与 `Range` 建立主线程安全的防重入双向绑定。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindTwoWay(UiSubscriptionScope scope, IBindableProperty<float> property, Range range)` | 将单精度可绑定属性与 `Range` 建立主线程安全的防重入双向绑定。 返回：当前订阅作用域。 |
| 方法 | `UiSubscriptionScope BindVisible(UiSubscriptionScope scope, IReadonlyBindableProperty<bool> property, CanvasItem item, bool invert)` | 将布尔可绑定属性单向绑定至 `CanvasItem.Visible`（跨线程变更自动切回 UI 线程，解绑后丢弃迟到更新）。 返回：当前订阅作用域。 |

### `UiSafeScroll` {#type-gframework-godot-ui-uisafescroll}

`public sealed class UiSafeScroll`

内置安全内边距的垂直滚动容器：始终在内部持有 `MarginContainer`（默认右侧预留至少 12px 避免滚动条裁切边框与按钮） 与 `VBoxContainer` 内容宿主，并在尺寸变化时自动触发自动换行标签宽度同步（从构造期根除 `UIB004` 滚动条遮挡）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiSafeScroll()` | — |
| 属性 | `MarginContainer PaddingContainer { get; }` | 获取内部安全边距容器。 |
| 属性 | `VBoxContainer Content { get; }` | 获取默认垂直内容容器（可直接向其挂载行控件）。 |
| 方法 | `float ComputeInnerContentWidth(float scrollWidth, float scrollBarWidth, int marginLeft, int marginRight)` | 计算滚动容器扣除滚动条与左右安全留白后的可用内容宽度（纯托管数学函数）。 返回：不小于 `1f` 的安全内部排版宽度。 |
| 方法 | `UiSafeScroll Create(StringName? marginVariation, StringName? contentVariation, bool expandFill, int safeRightPadding)` | 创建并装配一个遵循安全边距与换行重排契约的 `UiSafeScroll` 实例。 返回：已完成内部节点树装配的 `UiSafeScroll`。 |
| 方法 | `void SyncWrappedContentWidth()` | 按当前可视宽度立即同步内部所有自动换行标签宽度。 |

### `UiSafeScroll.MethodName` {#type-gframework-godot-ui-uisafescroll-methodname}

`public class UiSafeScroll.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName ComputeInnerContentWidth` | — |
| 字段 | `static readonly StringName Create` | — |
| 字段 | `static readonly StringName SyncWrappedContentWidth` | — |

### `UiSafeScroll.PropertyName` {#type-gframework-godot-ui-uisafescroll-propertyname}

`public class UiSafeScroll.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName Content` | — |
| 字段 | `static readonly StringName PaddingContainer` | — |

### `UiSafeScroll.SignalName` {#type-gframework-godot-ui-uisafescroll-signalname}

`public class UiSafeScroll.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `UiSubscriptionScope` {#type-gframework-godot-ui-uisubscriptionscope}

`public sealed class UiSubscriptionScope`

统一的 UI 订阅生命周期作用域：自动回收托管事件、属性绑定与视口尺寸回调， 既支持一次性节点的 `UiSubscriptionScope.Attach(Node)`（退树即释放），也支持保留型弹窗的 `UiSubscriptionScope.BindToTreeLifecycle(Node)`（退树自动解绑、重新入树自动恢复可重绑订阅，根除漏反订阅与保留视图失效缺陷）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiSubscriptionScope()` | — |
| 属性 | `bool IsActive { get; }` | 获取当前作用域是否处于已激活绑定状态。 |
| 属性 | `int HandleCount { get; }` | 获取当前已注册的普通一次性句柄数量。 |
| 属性 | `int RebindableCount { get; }` | 获取当前已注册的可重绑订阅工厂数量。 |
| 方法 | `UiSubscriptionScope Add(IDisposable handle)` | 注册一个随作用域释放或退树自动销毁的 `IDisposable` 句柄。 返回：当前作用域以便链式调用。 |
| 方法 | `UiSubscriptionScope AddAction(Action unsubscribe)` | 注册一个释放时执行的反订阅委托。 返回：当前作用域以便链式调用。 |
| 方法 | `UiSubscriptionScope AddRebindable(Func<IDisposable> subscribeFactory)` | 注册一个支持退树解绑、重新入树自动重绑的订阅工厂（推荐用于保留型弹窗中的语言切换、字号缩放与视口监听）。 返回：当前作用域以便链式调用。 |
| 方法 | `UiSubscriptionScope AddRebindableAction(Action subscribe, Action unsubscribe)` | 注册一对成对的订阅与反订阅委托，在退树时自动执行 `unsubscribe`、 再次入树时自动执行 `subscribe`，免去调用方手写临时 `IDisposable` 包装类。 返回：当前作用域以便链式调用。 |
| 方法 | `UiSubscriptionScope Attach(Node node)` | 将作用域一次性绑定到节点退树事件（`TreeExiting` 触发时永久释放所有订阅）。 返回：当前作用域。 |
| 方法 | `UiSubscriptionScope BindToTreeLifecycle(Node node)` | 将作用域绑定到保留型节点的完整进/退树生命周期：`TreeExiting` 时自动解绑、 再次 `TreeEntered` 时自动恢复所有可重绑订阅。 返回：当前作用域。 |
| 方法 | `UiSubscriptionScope OnViewportResized(Control control, Action onResized)` | 以可重绑方式监听控件与所属视口的尺寸变更事件，退树自动解绑。 返回：当前作用域。 |
| 方法 | `void DetachActive()` | 临时解绑所有活跃的可重绑订阅（保留工厂清单以便稍后调用 `UiSubscriptionScope.Rebind()` 恢复）。 |
| 方法 | `void Dispose()` | 永久释放当前作用域托管的所有句柄、可重绑工厂与节点钩子。 |
| 方法 | `void Rebind()` | 重新激活所有通过 `UiSubscriptionScope.AddRebindable(Func<IDisposable>)` 注册的订阅（若已激活则忽略）。 |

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

交互式 Godot 键位/手柄按钮/手柄扳机轴改键行控件： 支持点击进入监听态、按 `Esc` / `ui_cancel` / 手柄 B 取消、忽略滚轮与外部或重置/取消按钮点击、 自动过滤纯修饰键、接收超阈值手柄轴输入（如 LT/RT 扳机）、内联冲突确认与键位互换以及单项恢复默认。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotRebindRow(string actionName, string displayLabel, IInputBindingStore store, GodotRebindRowOptions? options)` | 使用 `IInputBindingStore` 初始化交互式改键行控件。 |
| 构造函数 | `GodotRebindRow(string actionName, string displayLabel, InputBindingDraft draft, GodotRebindRowOptions? options)` | 使用 `InputBindingDraft` 初始化交互式改键行控件。 |
| 属性 | `bool IsListening { get; }` | 获取当前是否处于监听输入状态。 |
| 属性 | `float JoypadAxisCaptureThreshold { get; set; }` | 获取或设置监听态捕获 `InputEventJoypadMotion`（如 LT/RT 扳机轴）所需的最小绝对值阈值（范围 `(0, 1]`，默认 `0.5`）。 |
| 属性 | `GodotRebindRowElements Elements { get; }` | 获取强类型内部控件句柄集合，供外部安全定制主题与布局样式。 |
| 属性 | `RebindConflictInfo? PendingConflict { get; }` | 获取当前等待用户确认的键位冲突信息。 |
| 属性 | `RebindRowController Controller { get; }` | 获取内部纯逻辑改键控制器。 |
| 属性 | `string ActionName { get; }` | 获取目标动作名称。 |
| 方法 | `void _Input(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void BeginListening()` | 进入监听状态等待下一次输入。 |
| 方法 | `void CancelConflict()` | 取消挂起的冲突提示。 |
| 方法 | `void CancelListening()` | 取消当前监听状态。 |
| 方法 | `void ConfirmConflictSwap()` | 确认冲突并互换两个动作的键位。 |
| 方法 | `void RefreshDisplay()` | 刷新绑定按钮文案、监听态主题变体与冲突提示栏可见性。 |
| 方法 | `void ResetToDefault()` | 将当前动作恢复为默认绑定。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void UpdateLocalizedTexts(string displayLabel, string? resetButtonText, string? swapConfirmText, string? cancelText, string? listeningText)` | 原地刷新动作标题、重置按钮、冲突确认/取消按钮与监听提示的本地化文案，避免语言切换时销毁重建控件。 |
| 事件 | `event EventHandler<RebindCommittedEventArgs>? RebindCommitted` | 当键位变更成功提交时触发。 |
| 事件 | `event EventHandler<RebindConflictEventArgs>? ConflictDetected` | 当检测到需要确认的键位冲突时触发。 |
| 事件 | `event EventHandler<RebindResetEventArgs>? ResetCommitted` | 当单项恢复默认按钮或 `GodotRebindRow.ResetToDefault()` 执行完成后触发。 |
| 字段 | `const float DefaultJoypadAxisCaptureThreshold` | 监听态捕获手柄轴（如 LT/RT 扳机或摇杆）的默认绝对值阈值。 |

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
| 字段 | `static readonly StringName ApplyListeningButtonVariation` | — |
| 字段 | `static readonly StringName ApplyVariationAndName` | — |
| 字段 | `static readonly StringName BeginListening` | — |
| 字段 | `static readonly StringName CancelConflict` | — |
| 字段 | `static readonly StringName CancelListening` | — |
| 字段 | `static readonly StringName ClassifyMouseInput` | — |
| 字段 | `static readonly StringName ConfirmConflictSwap` | — |
| 字段 | `static readonly StringName HasNonEmptyStringName` | — |
| 字段 | `static readonly StringName IsCancelEvent` | — |
| 字段 | `static readonly StringName IsCancelKeyEvent` | — |
| 字段 | `static readonly StringName IsCancelTrigger` | — |
| 字段 | `static readonly StringName IsJoypadAxisAboveThreshold` | — |
| 字段 | `static readonly StringName IsKeyboardCaptureCandidate` | — |
| 字段 | `static readonly StringName IsMouseWheelButton` | — |
| 字段 | `static readonly StringName IsNonMouseCaptureCandidate` | — |
| 字段 | `static readonly StringName IsPointOnControl` | — |
| 字段 | `static readonly StringName IsViewportPointInsideControl` | — |
| 字段 | `static readonly StringName OnBindingButtonPressed` | — |
| 字段 | `static readonly StringName OnVisibilityChanged` | — |
| 字段 | `static readonly StringName RefreshDisplay` | — |
| 字段 | `static readonly StringName ResetToDefault` | — |
| 字段 | `static readonly StringName ResolveBindingButtonVariation` | — |
| 字段 | `static readonly StringName ResolveVariationText` | — |
| 字段 | `static readonly StringName ShouldApplyInlineSeparation` | — |
| 字段 | `static readonly StringName UpdateLocalizedTexts` | — |

### `GodotRebindRow.PropertyName` {#type-gframework-godot-ui-settings-godotrebindrow-propertyname}

`public class GodotRebindRow.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _bindingButton` | — |
| 字段 | `static readonly StringName _cancelButton` | — |
| 字段 | `static readonly StringName _capturedNormalBindingVariation` | — |
| 字段 | `static readonly StringName _confirmButton` | — |
| 字段 | `static readonly StringName _conflictBar` | — |
| 字段 | `static readonly StringName _conflictLabel` | — |
| 字段 | `static readonly StringName _isListeningVariationApplied` | — |
| 字段 | `static readonly StringName _joypadAxisCaptureThreshold` | — |
| 字段 | `static readonly StringName _resetButton` | — |
| 字段 | `static readonly StringName ActionName` | — |
| 字段 | `static readonly StringName IsListening` | — |
| 字段 | `static readonly StringName JoypadAxisCaptureThreshold` | — |

### `GodotRebindRow.SignalName` {#type-gframework-godot-ui-settings-godotrebindrow-signalname}

`public class GodotRebindRow.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotRebindRowElements` {#type-gframework-godot-ui-settings-godotrebindrowelements}

`public sealed class GodotRebindRowElements`

强类型封装 `GodotRebindRow` 内部的子控件句柄，供自定义样式委托或宿主主题系统直接访问， 彻底避免通过脆弱的 `GetChild(0).GetChild(0..2)` 下标索引定位控件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotRebindRowElements(GodotRebindRow Row, HBoxContainer MainRow, Label ActionLabel, Button BindingButton, Button ResetButton, HBoxContainer ConflictBar, Label ConflictLabel, Button ConfirmButton, Button CancelButton)` | 强类型封装 `GodotRebindRow` 内部的子控件句柄，供自定义样式委托或宿主主题系统直接访问， 彻底避免通过脆弱的 `GetChild(0).GetChild(0..2)` 下标索引定位控件。 |
| 属性 | `Button BindingButton { get; init; }` | 当前绑定按键与监听触发按钮。 |
| 属性 | `Button CancelButton { get; init; }` | 取消冲突确认按钮。 |
| 属性 | `Button ConfirmButton { get; init; }` | 确认冲突互换按钮。 |
| 属性 | `Button ResetButton { get; init; }` | 单项恢复默认按钮。 |
| 属性 | `GodotRebindRow Row { get; init; }` | 外层改键行根容器。 |
| 属性 | `HBoxContainer ConflictBar { get; init; }` | 内联冲突确认条容器。 |
| 属性 | `HBoxContainer MainRow { get; init; }` | 包含动作标签、绑定按钮与重置按钮的主行水平容器。 |
| 属性 | `Label ActionLabel { get; init; }` | 动作名称展示标签。 |
| 属性 | `Label ConflictLabel { get; init; }` | 冲突提示文案标签。 |

### `GodotRebindRowGroup` {#type-gframework-godot-ui-settings-godotrebindrowgroup}

`public sealed class GodotRebindRowGroup`

同组改键行（`GodotRebindRow` 或底层 `RebindRowController`）的互斥监听协调器： 当组内任意一行进入监听输入态时自动取消同组其他正在监听的行，并提供一键取消全组监听与安全退订清理， 消除各业务设置页重复手写遍历取消监听的样板代码。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotRebindRowGroup()` | — |
| 属性 | `bool IsAnyListening { get; }` | 获取组内当前是否存在任意处于监听输入态的行。 |
| 属性 | `int Count { get; }` | 获取当前受协调的改键行数量。 |
| 方法 | `bool Add(GodotRebindRow row)` | 将 `GodotRebindRow` 加入当前互斥监听组。 返回：首次成功加入返回 `true`；重复加入或协调组已释放返回 `false`。 |
| 方法 | `bool Add(RebindRowController controller)` | 将纯托管 `RebindRowController` 加入当前互斥监听组（适用于无头测试或自定义控件）。 返回：首次成功加入返回 `true`；重复加入或协调组已释放返回 `false`。 |
| 方法 | `bool CancelAllListening()` | 取消组内所有当前处于监听输入态的改键行（含有限轮次重入收敛防护）。 返回：若至少取消了一行监听态则返回 `true`；无监听行时返回 `false`。 |
| 方法 | `bool Remove(GodotRebindRow row)` | 从当前互斥监听组移除指定 `GodotRebindRow` 并解除状态监听。 返回：找到并成功移除返回 `true`。 |
| 方法 | `bool Remove(RebindRowController controller)` | 从当前互斥监听组移除指定 `RebindRowController` 并解除状态监听。 返回：找到并成功移除返回 `true`。 |
| 方法 | `void Clear()` | 解绑全部已登记改键行的事件订阅并清空协调组。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

### `GodotRebindRowOptions` {#type-gframework-godot-ui-settings-godotrebindrowoptions}

`public sealed class GodotRebindRowOptions`

配置 `GodotRebindRow` 的展示文案与交互行为选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotRebindRowOptions()` | — |
| 属性 | `Action<GodotRebindRowElements>? StyleRow { get; init; }` | 获取或设置在子控件创建完成后执行的强类型自定义样式委托，避免通过下标访问子节点。 |
| 属性 | `bool PromptOnConflict { get; init; }` | 获取或设置发生冲突时是否弹出内联确认条（默认 `true`）。 |
| 属性 | `Func<InputBindingDescriptor, string>? BindingDisplayFormatter { get; init; }` | 获取或设置绑定展示标签自定义格式化委托。 |
| 属性 | `Func<RebindConflictInfo, string>? ConflictPromptFormatter { get; init; }` | 获取或设置冲突提示文案格式化委托。 |
| 属性 | `string CancelText { get; init; }` | 获取或设置冲突取消按钮文本。 |
| 属性 | `string ListeningPromptText { get; init; }` | 获取或设置监听按键时按钮上的提示文本。 |
| 属性 | `string ResetButtonText { get; init; }` | 获取或设置恢复默认按钮文本。 |
| 属性 | `string SwapConfirmText { get; init; }` | 获取或设置冲突确认按钮文本。 |
| 属性 | `string UnboundText { get; init; }` | 获取或设置动作未绑定时的展示文本。 |
| 属性 | `string? ActionLabelName { get; init; }` | 获取或设置动作标题标签的稳定节点名称（便于主题调试或自动化定位）。 |
| 属性 | `string? ActionLabelThemeTypeVariation { get; init; }` | 获取或设置动作标题标签的 `ThemeTypeVariation` 名称。 |
| 属性 | `string? BindingButtonName { get; init; }` | 获取或设置绑定按钮的稳定节点名称。 |
| 属性 | `string? BindingButtonThemeTypeVariation { get; init; }` | 获取或设置绑定按钮的 `ThemeTypeVariation` 名称。 |
| 属性 | `string? CancelButtonThemeTypeVariation { get; init; }` | 获取或设置冲突取消按钮的 `ThemeTypeVariation` 名称。 |
| 属性 | `string? ConfirmButtonThemeTypeVariation { get; init; }` | 获取或设置冲突确认按钮的 `ThemeTypeVariation` 名称。 |
| 属性 | `string? ConflictBarThemeTypeVariation { get; init; }` | 获取或设置冲突确认栏水平容器（`GodotRebindRowElements.ConflictBar`）的 `ThemeTypeVariation` 名称；配置后跳过默认内联间距覆写。 |
| 属性 | `string? ConflictLabelThemeTypeVariation { get; init; }` | 获取或设置冲突提示标签的 `ThemeTypeVariation` 名称。 |
| 属性 | `string? ListeningThemeTypeVariation { get; init; }` | 获取或设置进入按键监听态时绑定按钮临时切换的 `ThemeTypeVariation` 名称（退出监听态时自动还原）。 |
| 属性 | `string? MainRowThemeTypeVariation { get; init; }` | 获取或设置主行水平容器（`GodotRebindRowElements.MainRow`）的 `ThemeTypeVariation` 名称；配置后跳过默认内联间距覆写。 |
| 属性 | `string? ResetButtonName { get; init; }` | 获取或设置重置按钮的稳定节点名称。 |
| 属性 | `string? ResetButtonThemeTypeVariation { get; init; }` | 获取或设置重置按钮的 `ThemeTypeVariation` 名称。 |
| 属性 | `string? ThemeTypeVariation { get; init; }` | 获取或设置整行根容器的 `ThemeTypeVariation` 名称。 |
| 属性 | `StringName? ActionLabelThemeTypeVariationName { get; init; }` | 获取或设置动作标题标签的强类型 `StringName` 主题变体（优先于 `GodotRebindRowOptions.ActionLabelThemeTypeVariation`）。 |
| 属性 | `StringName? BindingButtonThemeTypeVariationName { get; init; }` | 获取或设置绑定按钮的强类型 `StringName` 主题变体（优先于 `GodotRebindRowOptions.BindingButtonThemeTypeVariation`）。 |
| 属性 | `StringName? CancelButtonThemeTypeVariationName { get; init; }` | 获取或设置冲突取消按钮的强类型 `StringName` 主题变体（优先于 `GodotRebindRowOptions.CancelButtonThemeTypeVariation`）。 |
| 属性 | `StringName? ConfirmButtonThemeTypeVariationName { get; init; }` | 获取或设置冲突确认按钮的强类型 `StringName` 主题变体（优先于 `GodotRebindRowOptions.ConfirmButtonThemeTypeVariation`）。 |
| 属性 | `StringName? ConflictBarThemeTypeVariationName { get; init; }` | 获取或设置冲突确认栏水平容器的强类型 `StringName` 主题变体（优先于 `GodotRebindRowOptions.ConflictBarThemeTypeVariation`；设置后跳过内联间距覆写）。 |
| 属性 | `StringName? ConflictLabelThemeTypeVariationName { get; init; }` | 获取或设置冲突提示标签的强类型 `StringName` 主题变体（优先于 `GodotRebindRowOptions.ConflictLabelThemeTypeVariation`）。 |
| 属性 | `StringName? ListeningThemeTypeVariationName { get; init; }` | 获取或设置按键监听态下绑定按钮临时切换的强类型 `StringName` 主题变体（优先于 `GodotRebindRowOptions.ListeningThemeTypeVariation`）。 |
| 属性 | `StringName? MainRowThemeTypeVariationName { get; init; }` | 获取或设置主行水平容器的强类型 `StringName` 主题变体（优先于 `GodotRebindRowOptions.MainRowThemeTypeVariation`；设置后跳过内联间距覆写）。 |
| 属性 | `StringName? ResetButtonThemeTypeVariationName { get; init; }` | 获取或设置重置按钮的强类型 `StringName` 主题变体（优先于 `GodotRebindRowOptions.ResetButtonThemeTypeVariation`）。 |
| 属性 | `StringName? ThemeTypeVariationName { get; init; }` | 获取或设置整行根容器的强类型 `StringName` 主题变体（优先于 `GodotRebindRowOptions.ThemeTypeVariation`；设置后跳过内联间距覆写）。 |
| 属性 | `Vector2? BindingButtonMinSize { get; init; }` | 获取或设置绑定按钮最小尺寸；为空时保持默认宽度 `(160, 0)`。 |
| 属性 | `Vector2? ResetButtonMinSize { get; init; }` | 获取或设置重置按钮最小尺寸；为空时由主题内容自动决定。 |
| 方法 | `GodotRebindRowOptions WithThemeVariations(StringName? root, StringName? actionLabel, StringName? bindingButton, StringName? listening, StringName? mainRow, StringName? conflictBar, StringName? resetButton, StringName? conflictLabel, StringName? confirmButton, StringName? cancelButton)` | 使用强类型 `StringName`（如源生成的 `ThemeVariations.*`）派生新的改键行选项副本，避免手动 `.ToString()` 转换。 返回：合并了指定 `StringName` 主题变体的新选项实例。 |

### `GodotSettingsModal` {#type-gframework-godot-ui-settings-godotsettingsmodal}

`public sealed class GodotSettingsModal`

可组合、槽位驱动、100% 主题优先的 Godot 设置弹窗： 组合 `GodotModalShell`、`SegmentedChoiceBar`、`UiSafeScroll`、 `InlineConfirmButtonController`、`SettingsShellController`、 `SettingsShellCloseCoordinator` 与 `SettingsShellOperationTracker`， 支持多页签共享草稿、零高度抖动视口钳位、4 秒恢复默认二次确认与三态未保存确认守卫，无需手写数百行弹窗壳样板。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSettingsModal()` | 使用默认规格初始化可组合设置弹窗。 |
| 构造函数 | `GodotSettingsModal(GodotSettingsModalSpec? spec, GodotSettingsModalTexts? texts)` | 使用指定主题规格与动态文案解析器初始化可组合设置弹窗。 |
| 属性 | `bool HasUnsavedChanges { get; }` | 获取是否存在未保存草稿变更。 |
| 属性 | `bool IsOpen { get; }` | 获取当前弹窗是否可见。 |
| 属性 | `Button? ApplyButton { get; }` | 获取保存/应用按钮（在 `GodotSettingsModal._Ready()` 后可用）。 |
| 属性 | `Button? CloseButton { get; }` | 获取关闭按钮（在 `GodotSettingsModal._Ready()` 后可用）。 |
| 属性 | `Button? HeaderCloseButton { get; }` | 获取顶部标题栏快捷关闭按钮（在启用 `GodotSettingsModalSpec.ShowHeaderCloseButton` 且 `GodotSettingsModal._Ready()` 后可用）。 |
| 属性 | `Button? ResetAllButton { get; }` | 获取恢复默认按钮（在 `GodotSettingsModal._Ready()` 后且启用时可用）。 |
| 属性 | `Func<CancellationToken, Task<UiOperationResult>>? CloseRouteAsync { get; set; }` | 获取或设置可选的路由关闭委托（用于直接绑定 `UiViewContext.CloseAsync`）。 |
| 属性 | `Func<CancellationToken, Task>? ResetAllOverrideAsync { get; set; }` | 获取或设置自定义全量恢复默认异步回调；为空时默认调用 `SettingsShellController.ResetAllSectionsAsync(CancellationToken)`。 |
| 属性 | `Func<Task<SettingsCloseDecision>>? ConfirmUnsavedChangesAsync { get; set; }` | 获取或设置自定义未保存关闭确认回调（未设置且 `GodotSettingsModalTexts.UnsavedConfirmArgs` 非空时自动弹出 `GodotConfirmDialog`）。 |
| 属性 | `GodotModalShell? Shell { get; }` | 获取底层模态壳（在 `GodotSettingsModal._Ready()` 后可用）。 |
| 属性 | `int ActiveTabIndex { get; }` | 获取当前选中页签索引。 |
| 属性 | `int TabCount { get; }` | 获取已注册分类页签数量。 |
| 属性 | `Label? StatusBannerLabel { get; }` | 获取状态提示横幅文案标签（在启用 `GodotSettingsModalSpec.ShowStatusBanner` 且 `GodotSettingsModal._Ready()` 后可用）。 |
| 属性 | `PanelContainer? Card { get; }` | 获取居中弹窗卡片面板（在 `GodotSettingsModal._Ready()` 后可用）。 |
| 属性 | `PanelContainer? StatusBannerPanel { get; }` | 获取状态提示横幅面板（在启用 `GodotSettingsModalSpec.ShowStatusBanner` 且 `GodotSettingsModal._Ready()` 后可用）。 |
| 属性 | `SegmentedChoiceBar? TabBar { get; }` | 获取顶部分段切换栏（在 `GodotSettingsModal._Ready()` 后可用）。 |
| 属性 | `SettingsRowFactory RowFactory { get; }` | 获取共享设置行工厂。 |
| 属性 | `SettingsShellController Controller { get; }` | 获取内部设置外壳事务控制器。 |
| 属性 | `string? StatusMessage { get; }` | 获取当前显式设置的状态提示横幅文案；为空时表示未设置或回退至默认状态文案。 |
| 属性 | `Task PendingOperationTask { get; }` | 获取当前在途异步设置操作的排空等待任务。 |
| 方法 | `bool UnregisterSection(string sectionId)` | 按分组标识移除设置分组并释放其缓存页面。 返回：成功移除返回 `true`。 |
| 方法 | `Control? GetInitialFocusControl()` | 继承自基类或接口文档。 |
| 方法 | `Task CloseAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task OpenAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> RequestCloseAsync(CancellationToken cancellationToken)` | 请求关闭设置弹窗（含未保存确认与去重保护，允许关闭时清理全部分组瞬态状态）。 返回：允许关闭并已触发关闭回调时返回 `true`。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void _Process(double delta)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void _UnhandledInput(InputEvent event)` | 继承自基类或接口文档。 |
| 方法 | `void ClearStatusMessage()` | 清空显式设置的状态提示横幅文案。 |
| 方法 | `void ConfigureDraft<TDraft>(SettingsDraftController<TDraft> draft, Func<TDraft> loadSnapshot, Func<TDraft> createDefaults, Func<TDraft, CancellationToken, Task> commitAsync, Func<TDraft, CancellationToken, Task>? revertPreviewAsync)` | 为设置弹窗绑定跨分组共享的 `SettingsDraftController<T>`。 |
| 方法 | `void RefreshAll()` | 刷新全部分组数据源与界面状态。 |
| 方法 | `void RefreshLocalizedTexts()` | 刷新弹窗标题、页签、分组内容与页脚按钮的本地化文案。 |
| 方法 | `void RegisterDraftSection<TDraft>(IGameSettingsSection<TDraft> section)` | 注册绑定到共享草稿的设置分组。 |
| 方法 | `void RegisterSection(IGameSettingsSection section)` | 注册独立设置分组。 |
| 方法 | `void SelectTab(int index)` | 切换到指定索引的分类页签；离开旧分组时先触发取消输入并清理其瞬态交互状态。 |
| 方法 | `void SetNextCloseRevertDraft(bool revertDraft)` | 控制下一次 `GodotSettingsModal.CloseAsync(CancellationToken)` 是否自动回滚未保存草稿。 |
| 方法 | `void SetStatusMessage(string? message)` | 更新状态提示横幅文案；传入空或空白字符串时自动隐藏横幅（或回退至默认状态文案）。 |
| 方法 | `void SetTexts(GodotSettingsModalTexts texts)` | 更新动态文案解析器并在节点树已构建时立即刷新可见文案。 |
| 事件 | `event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed` | 当提交、回滚或恢复默认发生可恢复异常时触发。 |
| 事件 | `event EventHandler? Closed` | 当弹窗关闭流程完成时触发。 |
| 事件 | `event EventHandler? CloseRequested` | 当完成未保存检查并请求宿主关闭当前设置弹窗时触发。 |
| 事件 | `event EventHandler? Opened` | 当弹窗打开流程完成时触发。 |

### `GodotSettingsModal.MethodName` {#type-gframework-godot-ui-settings-godotsettingsmodal-methodname}

`public class GodotSettingsModal.MethodName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MethodName()` | — |
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Notification` | — |
| 字段 | `static readonly StringName _Process` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName _UnhandledInput` | — |
| 字段 | `static readonly StringName AttachAudioIfConfigured` | — |
| 字段 | `static readonly StringName BuildFooter` | — |
| 字段 | `static readonly StringName BuildHeader` | — |
| 字段 | `static readonly StringName BuildStatusBanner` | — |
| 字段 | `static readonly StringName BuildVisualTree` | — |
| 字段 | `static readonly StringName CancelPendingCloseAndResetObservedTask` | — |
| 字段 | `static readonly StringName CancelUnsavedDialog` | — |
| 字段 | `static readonly StringName CanStartCloseOperation` | — |
| 字段 | `static readonly StringName ClampLayoutToViewport` | — |
| 字段 | `static readonly StringName ClearStatusMessage` | — |
| 字段 | `static readonly StringName ComputeNextShoulderTabIndex` | — |
| 字段 | `static readonly StringName Dispose` | — |
| 字段 | `static readonly StringName EnsureSectionPagesBuiltIfEager` | — |
| 字段 | `static readonly StringName GetInitialFocusControl` | — |
| 字段 | `static readonly StringName HandleStackCancel` | — |
| 字段 | `static readonly StringName IsTopModalOrUnstacked` | — |
| 字段 | `static readonly StringName OnApplyPressed` | — |
| 字段 | `static readonly StringName OnClosePressed` | — |
| 字段 | `static readonly StringName OnResetAllPressed` | — |
| 字段 | `static readonly StringName OnRevertPressed` | — |
| 字段 | `static readonly StringName PermanentCleanup` | — |
| 字段 | `static readonly StringName PlayCue` | — |
| 字段 | `static readonly StringName RaiseCloseRequested` | — |
| 字段 | `static readonly StringName RebuildTabs` | — |
| 字段 | `static readonly StringName RefreshAll` | — |
| 字段 | `static readonly StringName RefreshChromeTexts` | — |
| 字段 | `static readonly StringName RefreshLocalizedTexts` | — |
| 字段 | `static readonly StringName RefreshResetButtonPresentation` | — |
| 字段 | `static readonly StringName RefreshStatusBanner` | — |
| 字段 | `static readonly StringName ResolveShoulderInputDirection` | — |
| 字段 | `static readonly StringName ResolveShoulderTabDirection` | — |
| 字段 | `static readonly StringName SelectTab` | — |
| 字段 | `static readonly StringName SetNextCloseRevertDraft` | — |
| 字段 | `static readonly StringName SetStatusMessage` | — |
| 字段 | `static readonly StringName ShouldAllowShoulderTabSwitch` | — |
| 字段 | `static readonly StringName SyncVisualState` | — |
| 字段 | `static readonly StringName UnregisterSection` | — |
| 字段 | `static readonly StringName UnwireSignalsAndEvents` | — |
| 字段 | `static readonly StringName UpdateControlStates` | — |
| 字段 | `static readonly StringName WireSignalsAndEvents` | — |
| 字段 | `static readonly StringName WireTabAndFooterFocus` | — |

### `GodotSettingsModal.PropertyName` {#type-gframework-godot-ui-settings-godotsettingsmodal-propertyname}

`public class GodotSettingsModal.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _applyButton` | — |
| 字段 | `static readonly StringName _bodyPanel` | — |
| 字段 | `static readonly StringName _closeButton` | — |
| 字段 | `static readonly StringName _headerCloseButton` | — |
| 字段 | `static readonly StringName _inSyncCancelDispatch` | — |
| 字段 | `static readonly StringName _invokingCloseRequested` | — |
| 字段 | `static readonly StringName _nextTabActionName` | — |
| 字段 | `static readonly StringName _previousTabActionName` | — |
| 字段 | `static readonly StringName _resetAllButton` | — |
| 字段 | `static readonly StringName _revertButton` | — |
| 字段 | `static readonly StringName _revertDraftOnClose` | — |
| 字段 | `static readonly StringName _statusBannerLabel` | — |
| 字段 | `static readonly StringName _statusBannerPanel` | — |
| 字段 | `static readonly StringName _statusMessage` | — |
| 字段 | `static readonly StringName _tabBar` | — |
| 字段 | `static readonly StringName _titleLabel` | — |
| 字段 | `static readonly StringName ActiveTabIndex` | — |
| 字段 | `static readonly StringName ApplyButton` | — |
| 字段 | `static readonly StringName Card` | — |
| 字段 | `static readonly StringName CloseButton` | — |
| 字段 | `static readonly StringName HasUnsavedChanges` | — |
| 字段 | `static readonly StringName HeaderCloseButton` | — |
| 字段 | `static readonly StringName IsOpen` | — |
| 字段 | `static readonly StringName ResetAllButton` | — |
| 字段 | `static readonly StringName StatusBannerLabel` | — |
| 字段 | `static readonly StringName StatusBannerPanel` | — |
| 字段 | `static readonly StringName StatusMessage` | — |
| 字段 | `static readonly StringName TabBar` | — |
| 字段 | `static readonly StringName TabCount` | — |

### `GodotSettingsModal.SignalName` {#type-gframework-godot-ui-settings-godotsettingsmodal-signalname}

`public class GodotSettingsModal.SignalName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SignalName()` | — |

### `GodotSettingsModalSpec` {#type-gframework-godot-ui-settings-godotsettingsmodalspec}

`public sealed class GodotSettingsModalSpec`

配置 `GodotSettingsModal` 的主题变体、视口尺寸档位、页脚按钮策略与自定义插槽工厂。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSettingsModalSpec(Vector2? IdealCardSize, Vector2? MinCardSize, float ViewportMargin, float BodyReservedHeight, float MinBodyHeight, StringName? PanelVariation, StringName? BodyPanelVariation, StringName? RootBoxVariation, StringName? TabBarVariation, StringName? TabButtonVariation, StringName? PageMarginVariation, StringName? FooterVariation, StringName? TitleVariation, StringName? PrimaryButtonVariation, StringName? SecondaryButtonVariation, StringName? DangerButtonVariation, bool ShowResetAllButton, bool ShowRevertButton, float ResetConfirmWindowSeconds, bool RevertUnsavedChangesOnCancel, bool ShowBackdropScrim, bool AnimateEntrance, bool CaptureAndRestoreFocus, string? ModalId, PauseGroup? PauseGroup, SettingsRowFactoryOptions? RowFactoryOptions, IAudioCuePlayer? AudioCuePlayer, string? ClickCueId, string? BackCueId, Func<GodotConfirmDialogOptions>? ConfirmDialogOptionsFactory, bool EagerBuildSectionPages, Action<VBoxContainer>? HeaderSlotBuilder, Action<HBoxContainer>? FooterExtraSlotBuilder, UiModalStackCoordinator? StackCoordinator)` | 配置 `GodotSettingsModal` 的主题变体、视口尺寸档位、页脚按钮策略与自定义插槽工厂。 |
| 属性 | `Action<HBoxContainer>? FooterExtraSlotBuilder { get; init; }` | 可选页脚自定义扩展插槽构建委托。 |
| 属性 | `Action<VBoxContainer>? HeaderSlotBuilder { get; init; }` | 可选顶部标题区域扩展插槽构建委托。 |
| 属性 | `bool AnimateEntrance { get; init; }` | 打开时是否播放弹窗入场动效。 |
| 属性 | `bool CaptureAndRestoreFocus { get; init; }` | 打开/关闭时是否自动捕获与恢复焦点。 |
| 属性 | `bool EagerBuildSectionPages { get; init; }` | 是否在挂载或打开时预构建全部分组页面，避免共享草稿同步或本地化刷新触及未构建页签的控件（默认 `true`）。 |
| 属性 | `bool EnableShoulderTabSwitch { get; init; }` | 获取或设置是否启用手柄肩键（LB/RB）或自定义翻页动作切换分类页签（默认 `false`）； 启用时自动检测并守卫打开中的 `OptionButton` / `PopupMenu` 弹窗与改键监听态，防止误切页签。 |
| 属性 | `bool RevertUnsavedChangesOnCancel { get; init; }` | 未提供未保存确认弹窗时，按取消是否先回滚草稿。 |
| 属性 | `bool ShowBackdropScrim { get; init; }` | 是否绘制模态全屏遮罩层。 |
| 属性 | `bool ShowHeaderCloseButton { get; init; }` | 获取或设置是否在顶部标题栏右侧显示快捷关闭按钮（默认 `false`）。 |
| 属性 | `bool ShowResetAllButton { get; init; }` | 是否在页脚左侧显示带 4 秒内联二次确认的「恢复默认」按钮。 |
| 属性 | `bool ShowRevertButton { get; init; }` | 是否在页脚显示独立的「撤销修改」按钮（默认 `false`）。 |
| 属性 | `bool ShowStatusBanner { get; init; }` | 获取或设置是否在顶部分段栏与内容区之间显示状态提示横幅槽位（默认 `false`）。 |
| 属性 | `float BodyReservedHeight { get; init; }` | 卡片总高度中为标题、分段标签栏与页脚预留的高度（像素，默认 `214f`）。 |
| 属性 | `float MinBodyHeight { get; init; }` | 中部滚动内容区最小高度（像素，默认 `220f`）。 |
| 属性 | `float ResetConfirmWindowSeconds { get; init; }` | 恢复默认按钮内联二次确认超时窗口（秒，默认 `4.0f`）。 |
| 属性 | `float ViewportMargin { get; init; }` | 卡片与视口边缘保留的安全留白总和（像素，默认 `48f`）。 |
| 属性 | `Func<GodotConfirmDialogOptions>? ConfirmDialogOptionsFactory { get; init; }` | 可选未保存更改三态确认弹窗选项工厂。 |
| 属性 | `IAudioCuePlayer? AudioCuePlayer { get; init; }` | 可选音效播放器（传入时自动绑定树内按钮音效与点击/返回提示音）。 |
| 属性 | `PauseGroup? PauseGroup { get; init; }` | 可选局内模态暂停分组。 |
| 属性 | `SettingsRowFactoryOptions? RowFactoryOptions { get; init; }` | 可选共享设置行工厂配置。 |
| 属性 | `string? BackCueId { get; init; }` | 返回/关闭音效 ID。 |
| 属性 | `string? ClickCueId { get; init; }` | 点击/武装确认音效 ID。 |
| 属性 | `string? ModalId { get; init; }` | 可选局内子模态栈标识。 |
| 属性 | `string? NextTabAction { get; init; }` | 获取或设置可选的「下一页签」InputMap 动作名（为空时响应手柄 `JoyButton.RightShoulder`）。 |
| 属性 | `string? PreviousTabAction { get; init; }` | 获取或设置可选的「上一页签」InputMap 动作名（为空时响应手柄 `JoyButton.LeftShoulder`）。 |
| 属性 | `StringName? BodyPanelVariation { get; init; }` | 中部内容凹槽面板主题变体（例如 `ThemeVariations.PanelRecessed`）。 |
| 属性 | `StringName? DangerButtonVariation { get; init; }` | 破坏性/二次确认武装态按钮主题变体。 |
| 属性 | `StringName? FooterVariation { get; init; }` | 页脚横向按钮栏主题变体。 |
| 属性 | `StringName? HeaderCloseButtonVariation { get; init; }` | 获取或设置顶部快捷关闭按钮的主题类型变体（为空时回退至 `GodotSettingsModalSpec.SecondaryButtonVariation`）。 |
| 属性 | `StringName? PageMarginVariation { get; init; }` | 滚动内容区内边距容器主题变体。 |
| 属性 | `StringName? PanelVariation { get; init; }` | 外层卡片主题变体（例如 `ThemeVariations.PanelElevated`）。 |
| 属性 | `StringName? PrimaryButtonVariation { get; init; }` | 主操作按钮主题变体（脏态保存按钮）。 |
| 属性 | `StringName? RootBoxVariation { get; init; }` | 卡片内部纵向容器主题变体。 |
| 属性 | `StringName? SecondaryButtonVariation { get; init; }` | 次操作按钮主题变体（常规/非脏态按钮）。 |
| 属性 | `StringName? StatusBannerVariation { get; init; }` | 获取或设置状态提示横幅容器的主题类型变体（为空时回退至 `GodotSettingsModalSpec.BodyPanelVariation`）。 |
| 属性 | `StringName? TabBarVariation { get; init; }` | 顶部分段按钮栏容器主题变体。 |
| 属性 | `StringName? TabButtonVariation { get; init; }` | 顶部分段页签按钮主题变体。 |
| 属性 | `StringName? TitleVariation { get; init; }` | 顶部标题标签主题变体。 |
| 属性 | `UiModalStackCoordinator? StackCoordinator { get; init; }` | 可选局内子模态栈协调器。 |
| 属性 | `Vector2? IdealCardSize { get; init; }` | 理想卡片逻辑尺寸（像素，默认 `740×596`）。 |
| 属性 | `Vector2? MinCardSize { get; init; }` | 视口缩小时卡片允许收缩的下限尺寸（像素，默认 `520×420`）。 |

### `GodotSettingsModalTexts` {#type-gframework-godot-ui-settings-godotsettingsmodaltexts}

`public sealed class GodotSettingsModalTexts`

为 `GodotSettingsModal` 提供标题、页脚按钮与未保存更改确认弹窗的动态文案解析委托。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSettingsModalTexts(Func<string>? Title, Func<string>? ResetAll, Func<string>? ResetAllConfirm, Func<string>? Revert, Func<string>? Apply, Func<string>? Close, Func<ConfirmDialogArgs>? UnsavedConfirmArgs)` | 为 `GodotSettingsModal` 提供标题、页脚按钮与未保存更改确认弹窗的动态文案解析委托。 |
| 属性 | `Func<ConfirmDialogArgs>? UnsavedConfirmArgs { get; init; }` | 可选未保存更改三态确认弹窗参数解析委托；非空时优先于直接回滚弹出确认框。 |
| 属性 | `Func<string>? Apply { get; init; }` | 保存/应用按钮文案解析委托。 |
| 属性 | `Func<string>? Close { get; init; }` | 关闭按钮文案解析委托。 |
| 属性 | `Func<string>? DefaultStatusMessage { get; init; }` | 获取或设置状态提示横幅默认空闲文案解析委托（在未通过 `GodotSettingsModal.SetStatusMessage(string)` 覆写时使用）。 |
| 属性 | `Func<string>? HeaderClose { get; init; }` | 获取或设置顶部快捷关闭按钮文案解析委托（为空时默认显示 `"×"`）。 |
| 属性 | `Func<string>? ResetAll { get; init; }` | 恢复默认按钮常规态文案解析委托。 |
| 属性 | `Func<string>? ResetAllConfirm { get; init; }` | 恢复默认按钮二次确认武装态文案解析委托。 |
| 属性 | `Func<string>? Revert { get; init; }` | 撤销按钮文案解析委托。 |
| 属性 | `Func<string>? Title { get; init; }` | 弹窗主标题解析委托。 |

### `GodotSettingsShell` {#type-gframework-godot-ui-settings-godotsettingsshell}

`public class GodotSettingsShell`

可复用的标签页式 Godot 设置弹窗外壳容器： 实现 `IUiActionTarget`、`IGodotUiInitialFocus` 与 `IGodotUiLifecycle`， 通过 `IGameSettingsSection` 或跨分组共享草稿 `IGameSettingsSection<T>` 插件化承载音频、画面、键位、无障碍与语言分组，并在 `GodotSettingsShell._Ready()` 中延迟构建节点树、 在 `GodotSettingsShell._ExitTree()` 中完整反订阅信号与取消在途操作，杜绝构造函数建节点与 `async void` 信号处理。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSettingsShell()` | 使用默认配置初始化设置外壳（遵循 Godot 生命周期规范，不在构造函数中实例化任何 Godot 节点）。 |
| 构造函数 | `GodotSettingsShell(GodotSettingsShellOptions? options)` | 使用可选配置初始化标签页式 Godot 设置外壳（节点树延迟至 `GodotSettingsShell._Ready()` 构建）。 |
| 属性 | `Func<Task<SettingsCloseDecision>>? ConfirmUnsavedChangesAsync { get; set; }` | 获取或设置存在未保存修改并请求关闭时触发的可选三态确认委托； 默认初始化自 `GodotSettingsShellOptions.ConfirmUnsavedChangesAsync`。 |
| 属性 | `SettingsRowFactory RowFactory { get; }` | 获取外壳用于构建行控件的共享工厂。 |
| 属性 | `SettingsShellController Controller { get; }` | 获取内部纯逻辑设置外壳协调器。 |
| 属性 | `Task PendingOperationTask { get; }` | 获取最近一次由按钮、取消回滚或关闭确认提交发起的受观察异步操作任务（供宿主安全退出前等待）。 |
| 方法 | `bool HandleCancelInput()` | 处理取消/返回输入（如 `ui_cancel` / Escape）： 依次委派给忙碌门控、当前激活分组与 `Controller.CancelRequested` 事件； 若仍未消费且存在未保存修改并启用 `GodotSettingsShellOptions.RevertUnsavedChangesOnCancel`， 则以受观察方式回滚草稿并返回 `true`；干净状态下返回 `false` 供宿主关闭弹窗。 返回：外壳消费了本次取消输入返回 `true`；宿主可关闭弹窗返回 `false`。 |
| 方法 | `bool UnregisterSection(string sectionId)` | 按分组标识移除设置分组并销毁其缓存视图。 返回：成功移除返回 `true`。 |
| 方法 | `Control? GetInitialFocusControl()` | 继承自基类或接口文档。 |
| 方法 | `Task CloseAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task OpenAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task RevertAllAsync(CancellationToken cancellationToken)` | 异步回滚所有未保存草稿。 返回：表示回滚完成的异步任务。 |
| 方法 | `Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> RequestCloseAsync(CancellationToken cancellationToken)` | 异步请求关闭设置外壳：按“活动分组/忙碌拦截 -&gt; 去重共享的未保存确认回调或回滚策略 -&gt; 触发 `GodotSettingsShell.CloseRequested`”执行。 并发重复调用自动复用同一个在途确认任务，避免重叠弹窗或冲突提交。 返回：允许关闭并已触发 `GodotSettingsShell.CloseRequested` 时返回 `true`；被取消或拦截保持打开返回 `false`。 |
| 方法 | `Task<int> ApplyAllAsync(CancellationToken cancellationToken)` | 异步提交共享草稿与所有脏分组变更。 返回：实际提交的单元数量。 |
| 方法 | `void _EnterTree()` | 继承自基类或接口文档。 |
| 方法 | `void _ExitTree()` | 继承自基类或接口文档。 |
| 方法 | `void _Notification(int what)` | 继承自基类或接口文档。 |
| 方法 | `void _Ready()` | 继承自基类或接口文档。 |
| 方法 | `void ConfigureDraft<TDraft>(SettingsDraftController<TDraft> draft, Func<TDraft> loadSnapshot, Func<TDraft> createDefaults, Func<TDraft, CancellationToken, Task> commitAsync, Func<TDraft, CancellationToken, Task>? revertPreviewAsync)` | 为设置外壳绑定跨分组共享的 `SettingsDraftController<T>`。 |
| 方法 | `void Dispose(bool disposing)` | 继承自基类或接口文档。 |
| 方法 | `void RefreshAll()` | 刷新全部已注册设置分组的数据与页签显示。 |
| 方法 | `void RefreshLocalizedTexts()` | 在语言切换后刷新所有设置分组控件文案、页签标题与底部操作栏按钮文案。 |
| 方法 | `void RegisterDraftSection<TDraft>(IGameSettingsSection<TDraft> section)` | 向设置外壳注册绑定到共享草稿的设置分组。 |
| 方法 | `void RegisterSection(IGameSettingsSection section)` | 向设置外壳注册独立设置分组并在节点树就绪后刷新页签。 |
| 方法 | `void RestoreGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 方法 | `void SaveGodotObjectData(GodotSerializationInfo info)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed` | 当底部 Apply、Revert 或 Reset 操作因底层异常失败时触发（草稿保留可供重试）。 |
| 事件 | `event EventHandler? CloseRequested` | 当设置外壳已完成未保存检查并请求宿主关闭当前设置界面时触发。 |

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
| 字段 | `static readonly StringName _EnterTree` | — |
| 字段 | `static readonly StringName _ExitTree` | — |
| 字段 | `static readonly StringName _Notification` | — |
| 字段 | `static readonly StringName _Ready` | — |
| 字段 | `static readonly StringName BuildVisualTree` | — |
| 字段 | `static readonly StringName CancelPendingCloseAndResetObservedTask` | — |
| 字段 | `static readonly StringName ClampToViewportIfEnabled` | — |
| 字段 | `static readonly StringName CreateFooterButton` | — |
| 字段 | `static readonly StringName Dispose` | — |
| 字段 | `static readonly StringName GetInitialFocusControl` | — |
| 字段 | `static readonly StringName HandleCancelInput` | — |
| 字段 | `static readonly StringName OnApplyPressed` | — |
| 字段 | `static readonly StringName OnClosePressed` | — |
| 字段 | `static readonly StringName OnResetPressed` | — |
| 字段 | `static readonly StringName OnRevertPressed` | — |
| 字段 | `static readonly StringName OnTabSelected` | — |
| 字段 | `static readonly StringName RaiseCloseRequested` | — |
| 字段 | `static readonly StringName RebuildTabs` | — |
| 字段 | `static readonly StringName RefreshAll` | — |
| 字段 | `static readonly StringName RefreshFooterTexts` | — |
| 字段 | `static readonly StringName RefreshLocalizedTexts` | — |
| 字段 | `static readonly StringName RefreshTabTitles` | — |
| 字段 | `static readonly StringName ResolveApplyButtonText` | — |
| 字段 | `static readonly StringName ResolveCloseButtonText` | — |
| 字段 | `static readonly StringName ResolveResetButtonText` | — |
| 字段 | `static readonly StringName ResolveRevertButtonText` | — |
| 字段 | `static readonly StringName SyncVisualState` | — |
| 字段 | `static readonly StringName UnregisterSection` | — |
| 字段 | `static readonly StringName UnwireSignalsAndEvents` | — |
| 字段 | `static readonly StringName UpdateControlStates` | — |
| 字段 | `static readonly StringName WireSignalsAndEvents` | — |

### `GodotSettingsShell.PropertyName` {#type-gframework-godot-ui-settings-godotsettingsshell-propertyname}

`public class GodotSettingsShell.PropertyName`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PropertyName()` | — |
| 字段 | `static readonly StringName _applyButton` | — |
| 字段 | `static readonly StringName _closeButton` | — |
| 字段 | `static readonly StringName _contentHost` | — |
| 字段 | `static readonly StringName _invokingCloseRequested` | — |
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

配置 `GodotSettingsShell` 底部操作栏、本地化文案提供器、取消输入策略与布局选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSettingsShellOptions()` | — |
| 属性 | `bool CenterInViewport { get; init; }` | 获取或设置启用 `GodotSettingsShellOptions.ClampToViewport` 时是否在视口内居中定位（默认 `true`）。 |
| 属性 | `bool ClampToViewport { get; init; }` | 获取或设置是否在打开、就绪及视口尺寸变化时自动调用 `GodotUiLayoutMeasure.ClampAndResetModal(Control, Vector2, float, bool)` 夹取至逻辑视口内（默认 `false`）。 |
| 属性 | `bool RevertUnsavedChangesOnCancel { get; init; }` | 获取或设置当 `GodotSettingsShell.HandleCancelInput()` 未被活动分组或 `CancelRequested` 事件消费 且存在未保存更改时，是否自动触发受观察的回滚操作（默认 `true`）。 |
| 属性 | `bool ShowCloseButton { get; init; }` | 获取或是否在底部操作栏显示独立关闭按钮（默认 `false`，保持既有布局兼容）。 |
| 属性 | `float ViewportMargin { get; init; }` | 获取或设置启用 `GodotSettingsShellOptions.ClampToViewport` 时的视口四边安全留白（像素，默认 `24f`）。 |
| 属性 | `Func<string>? ApplyButtonTextProvider { get; init; }` | 获取或设置可选的应用按钮动态本地化文案提供器；调用 `GodotSettingsShell.RefreshLocalizedTexts()` 时重新求值。 |
| 属性 | `Func<string>? CloseButtonTextProvider { get; init; }` | 获取或设置可选的关闭按钮动态本地化文案提供器。 |
| 属性 | `Func<string>? ResetSectionButtonTextProvider { get; init; }` | 获取或设置可选的恢复当前分组默认按钮动态本地化文案提供器。 |
| 属性 | `Func<string>? RevertButtonTextProvider { get; init; }` | 获取或设置可选的取消/放弃按钮动态本地化文案提供器。 |
| 属性 | `Func<Task<SettingsCloseDecision>>? ConfirmUnsavedChangesAsync { get; init; }` | 获取或设置存在未保存修改并请求关闭时触发的可选三态确认委托（保存并关闭 / 放弃并关闭 / 取消留在界面）。 |
| 属性 | `int FooterSeparation { get; init; }` | 获取或设置底部操作栏按钮间距（像素）。 |
| 属性 | `int ScrollPaddingRight { get; init; }` | 获取或设置内容区 `ScrollContainer` 内部 `MarginContainer` 的右侧留白像素（默认 `14`）， 确保垂直滚动条不遮挡右侧滑块/按钮并满足 UIB004 留白门禁。 |
| 属性 | `int ShellSeparation { get; init; }` | 获取或设置主垂直容器间距（像素）。 |
| 属性 | `SettingsRowFactoryOptions? RowFactoryOptions { get; init; }` | 获取或设置传递给各设置分组的行控件工厂配置。 |
| 属性 | `string ApplyButtonText { get; init; }` | 获取或设置应用按钮默认文案。 |
| 属性 | `string CloseButtonText { get; init; }` | 获取或设置可选关闭按钮默认文案（当 `GodotSettingsShellOptions.ShowCloseButton` 为 `true` 时显示）。 |
| 属性 | `string ResetSectionButtonText { get; init; }` | 获取或设置恢复当前分组默认设置按钮默认文案。 |
| 属性 | `string RevertButtonText { get; init; }` | 获取或设置放弃/取消按钮默认文案。 |
| 属性 | `string? ApplyButtonThemeTypeVariation { get; init; }` | 获取或设置应用按钮的 `Control.ThemeTypeVariation`。 |
| 属性 | `string? CloseButtonThemeTypeVariation { get; init; }` | 获取或设置关闭按钮的 `Control.ThemeTypeVariation`。 |
| 属性 | `string? PanelThemeTypeVariation { get; init; }` | 获取或设置外壳主面板的 `Control.ThemeTypeVariation`。 |
| 属性 | `string? ResetSectionButtonThemeTypeVariation { get; init; }` | 获取或设置恢复当前分组默认按钮的 `Control.ThemeTypeVariation`。 |
| 属性 | `string? RevertButtonThemeTypeVariation { get; init; }` | 获取或设置取消/回滚按钮的 `Control.ThemeTypeVariation`。 |
| 属性 | `string? TabBarThemeTypeVariation { get; init; }` | 获取或设置顶部 `TabBar` 的 `Control.ThemeTypeVariation`。 |
| 属性 | `Vector2 ViewportPreferredSize { get; init; }` | 获取或设置启用 `GodotSettingsShellOptions.ClampToViewport` 时的期望弹窗尺寸（任一轴不大于 0 时自动回退至测量最小尺寸）。 |

### `IGameSettingsSection` {#type-gframework-godot-ui-settings-igamesettingssection}

`public interface IGameSettingsSection`

定义可注册到 `GodotSettingsShell` 的单个设置分组页签契约。

> 支持两种接入方式： 1. 独立实现本接口自主管理草稿编辑态与事务； 2. 实现 `IGameSettingsSection<T>` 并通过 `SettingsShellController.ConfigureDraft<T>(SettingsDraftController<TMethod>, Func<TMethod>, Func<TMethod>, Func<TMethod, CancellationToken, Task>, Func<TMethod, CancellationToken, Task>)` / `SettingsShellController.RegisterDraftSection<T>(IGameSettingsSection<TMethod>)` 共享跨分组 `SettingsDraftController<T>`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsDirty { get; }` | 获取当前分组是否存在尚未提交的编辑草稿差异。 |
| 属性 | `int Order { get; }` | 获取用于页签排序的数值（数值越小越靠前，可参考 `SettingsSectionOrders`）。 |
| 属性 | `string SectionId { get; }` | 获取在当前设置外壳中唯一且稳定的分组标识。 |
| 属性 | `string Title { get; }` | 获取展示在页签栏中的分组标题（语言切换后应返回最新本地化文案）。 |
| 方法 | `bool HandleCancelInput()` | 当用户按下取消/返回输入（如 `ui_cancel` / Escape）且本分组处于激活态时由外壳优先询问。 若本分组正在捕获按键重绑等子状态，可取消该子状态并返回 `true` 以阻止外壳整体取消或关闭。 返回：已消费本次取消输入返回 `true`；未消费交由外壳继续处理返回 `false`。 |
| 方法 | `Control BuildContent(SettingsRowFactory rows)` | 使用外壳提供的统一行控件工厂构建当前分组的 Godot 控件树。 返回：挂载至外壳内容区域的根 `Control`。 |
| 方法 | `Task ApplyAsync(CancellationToken cancellationToken)` | 将当前分组中已修改的草稿提交应用并持久化。 返回：表示提交完成的异步任务。 |
| 方法 | `Task ResetToDefaultsAsync(CancellationToken cancellationToken)` | 将当前分组的设置恢复为默认值并刷新展示。 返回：表示恢复默认完成的异步任务。 |
| 方法 | `Task RevertAsync(CancellationToken cancellationToken)` | 放弃当前分组未提交的草稿并回滚任何实时预览变更。 返回：表示回滚完成的异步任务。 |
| 方法 | `void RefreshFromSource()` | 从当前生效的设置源刷新控件与草稿状态（通常在弹窗重新打开或回滚后调用）。 |
| 方法 | `void RefreshLocalizedTexts()` | 在运行期切换界面语言后刷新当前分组内所有已构建控件的本地化标签与文案。 |
| 事件 | `event EventHandler? DirtyStateChanged` | 当当前分组的 `IGameSettingsSection.IsDirty` 状态发生变化时触发。 |

### `IGameSettingsSection<TDraft>` {#type-gframework-godot-ui-settings-igamesettingssection-1}

`public interface IGameSettingsSection<TDraft>`

定义共享跨分组 `SettingsDraftController<T>` 的强类型设置分组契约， 使音频、画面、键位、无障碍与语言等页签围绕同一事务草稿协同追踪脏状态、实时预览、原子提交、回滚与分组默认重置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `int Order { get; }` | 获取用于页签排序的数值（可参考 `SettingsSectionOrders`）。 |
| 属性 | `string SectionId { get; }` | 获取在当前设置外壳中唯一且稳定的分组标识。 |
| 属性 | `string Title { get; }` | 获取展示在页签栏中的分组标题（语言切换后应返回最新本地化文案）。 |
| 方法 | `bool HandleCancelInput()` | 当用户触发取消输入且本分组处于激活态时由外壳优先询问。 若本分组消费了取消输入（例如中止正在监听的改键行）则返回 `true`。 返回：已消费返回 `true`，否则返回 `false`。 |
| 方法 | `Control BuildContent(SettingsRowFactory rows, SettingsDraftController<TDraft> draft)` | 使用统一行工厂与共享草稿控制器构建本分组的 Godot 控件树。 返回：挂载至外壳内容区域的根 `Control`。 |
| 方法 | `TDraft ResetSectionToDefaults(TDraft currentDraft, TDraft defaultDraft)` | 返回仅将本分组负责的字段重置为 `defaultDraft`、同时保留其他分组草稿修改的新草稿快照。 返回：合并后的新草稿快照。 |
| 方法 | `void RefreshLocalizedTexts()` | 在语言切换后刷新本分组内所有标签、选项与提示文案。 |
| 方法 | `void ResetTransientState()` | 清理本分组的瞬态交互状态（例如正在监听的改键行、未确认的二次点击武装态或临时状态提示）。 当设置弹窗切换离开本分组或关闭/取消弹窗时调用；默认空实现以保持既有分组二进制与源码兼容。 |
| 方法 | `void SyncFromDraft(TDraft draft)` | 将最新草稿快照中的本分组字段同步刷新到已构建的控件展示。 |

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

### `RebindResetEventArgs` {#type-gframework-godot-ui-settings-rebindreseteventargs}

`public sealed class RebindResetEventArgs`

当改键行执行单项恢复默认操作完成后的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RebindResetEventArgs(string actionName, InputBindingDescriptor? restoredBinding)` | 当改键行执行单项恢复默认操作完成后的事件参数。 |
| 属性 | `InputBindingDescriptor? RestoredBinding { get; }` | 获取恢复默认后的当前主绑定描述。 |
| 属性 | `string ActionName { get; }` | 获取已恢复默认的逻辑动作名称。 |

### `RebindRowController` {#type-gframework-godot-ui-settings-rebindrowcontroller}

`public sealed class RebindRowController`

`GodotRebindRow` 的纯 C# 交互状态机： 负责监听切换、冲突探测、二次确认互换、取消与恢复默认，不依赖原生 Godot 节点即可完整单元测试。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RebindRowController(string actionName, IInputBindingStore store, bool promptOnConflict)` | 使用 `IInputBindingStore` 初始化改键行控制器。 |
| 构造函数 | `RebindRowController(string actionName, InputBindingDraft draft, bool promptOnConflict)` | 使用 `InputBindingDraft` 初始化改键行控制器。 |
| 属性 | `bool IsListening { get; }` | 获取是否正在监听用户输入。 |
| 属性 | `bool WasLastAttemptRejected { get; }` | 获取最近一次输入尝试是否被规则拒绝（例如保留键或非作用域动作）。 |
| 属性 | `InputBindingDescriptor? LastRejectedBinding { get; }` | 获取最近一次被规则拒绝的候选输入绑定描述；无拒绝记录或重新开始监听/重置后为 `null`。 |
| 属性 | `RebindConflictInfo? PendingConflict { get; }` | 获取当前挂起等待确认的冲突信息；无冲突时为 `null`。 |
| 属性 | `RebindRowStatus Status { get; }` | 获取当前交互状态。 |
| 属性 | `string ActionName { get; }` | 获取绑定的目标动作名称。 |
| 方法 | `InputBindingDescriptor? GetCurrentPrimaryBinding()` | 读取当前动作的主绑定描述（若未绑定或为 Unbound 则返回 `null`）。 返回：主绑定描述或 `null`。 |
| 方法 | `InputRebindResult? ConfirmConflictSwap()` | 确认挂起的键位冲突并执行与冲突动作的键位互换。 返回：提交结果；若当前无挂起冲突则返回 `null`。 |
| 方法 | `RebindAttemptOutcome HandleCapturedBinding(InputBindingDescriptor candidate)` | 处理监听状态下捕获到的候选输入绑定。 返回：处理结果。 |
| 方法 | `void BeginListening()` | 进入监听下一次输入的状态，并清除此前挂起的冲突与拒绝记录。 |
| 方法 | `void Cancel()` | 取消当前监听或冲突确认态，回到空闲状态。 |
| 方法 | `void ResetToDefault()` | 将当前动作重置为默认绑定。 |
| 事件 | `event EventHandler<RebindCommittedEventArgs>? RebindCommitted` | 当键位变更成功应用到草稿或存储时触发。 |
| 事件 | `event EventHandler<RebindConflictEventArgs>? ConflictDetected` | 当检测到需要用户确认的键位冲突时触发。 |
| 事件 | `event EventHandler<RebindResetEventArgs>? ResetCommitted` | 当单项恢复默认操作完成时触发。 |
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

### `SettingsCancelRequestedEventArgs` {#type-gframework-godot-ui-settings-settingscancelrequestedeventargs}

`public sealed class SettingsCancelRequestedEventArgs`

当 `SettingsShellController.HandleCancelInput()` 或 `GodotSettingsShell.HandleCancelInput()` 收到未被活动分组消费的取消输入时传递的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsCancelRequestedEventArgs(bool hasUnsavedChanges)` | 当 `SettingsShellController.HandleCancelInput()` 或 `GodotSettingsShell.HandleCancelInput()` 收到未被活动分组消费的取消输入时传递的事件参数。 |
| 属性 | `bool Handled { get; set; }` | 获取或设置取消输入是否已被订阅方接管处理（例如弹出“是否放弃未保存修改”确认框或直接关闭弹窗）； 设为 `true` 将阻止外壳执行默认自动回滚。 |
| 属性 | `bool HasUnsavedChanges { get; }` | 获取当前是否存在未保存的设置更改。 |

### `SettingsCloseDecision` {#type-gframework-godot-ui-settings-settingsclosedecision}

`public enum SettingsCloseDecision`

表示存在未保存设置修改时，通过 `GodotSettingsShell.ConfirmUnsavedChangesAsync` 返回的用户关闭决策。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Cancel` | 取消关闭，继续停留在设置界面。 |
| 字段 | `DiscardAndClose` | 放弃并回滚全部未保存设置后关闭界面。 |
| 字段 | `SaveAndClose` | 保存并应用全部未保存设置后关闭界面。 |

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

统一构建常见 Godot 设置项行控件（分组标题、开关、滑条、下拉选项、动作按钮与自定义控件行）的工厂， 保持不同设置分组之间的对齐规范与主题一致性，并返回行标签（`Label`）与交互控件句柄以支持运行期本地化文案刷新。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsRowFactory(SettingsRowFactoryOptions? options)` | 统一构建常见 Godot 设置项行控件（分组标题、开关、滑条、下拉选项、动作按钮与自定义控件行）的工厂， 保持不同设置分组之间的对齐规范与主题一致性，并返回行标签（`Label`）与交互控件句柄以支持运行期本地化文案刷新。 |
| 属性 | `SettingsRowFactoryOptions Options { get; }` | 获取当前工厂生效的布局配置。 |
| 方法 | `Control WrapRow(Control row)` | 使用 `SettingsRowFactoryOptions.RowWrapper` 包装指定行控件；未配置包装委托时原样返回。 返回：包装后的外层控件或原始行控件。 |
| 方法 | `double ClampSliderValue(double value, double min, double max)` | 将滑条输入值夹取并对齐到合法范围 `[min, max]`。 返回：处于 `[min, max]` 内的有限数值。 |
| 方法 | `Label CreateSectionHeader(string title)` | 创建用于分隔设置子组的标题标签。 返回：配置好的 `Label` 控件。 |
| 方法 | `string FormatDecimal(double value, int decimals)` | 将数值格式化为固定小数位文本。 返回：不变区域格式化的数值字符串。 |
| 方法 | `string FormatPercentage(double ratio)` | 将浮点比例（例如 `0.0..1.0`）格式化为整数百分比文本（如 `"80%"`）。 返回：格式化后的百分比字符串。 |
| 方法 | `ValueTuple<Control, HBoxContainer, Label, Label?, Button> CreateActionRowWithHint(string label, string buttonText, Action onPressed, string? subtitle, string? tooltip)` | 创建支持可选副标题与自定义卡片包装的动作按钮设置行。 返回：包装后的根节点、行容器、主标题标签、可选副标题标签与按钮控件。 |
| 方法 | `ValueTuple<Control, HBoxContainer, Label, Label?, CheckButton> CreateToggleRowWithHint(string label, bool initialValue, Action<bool> onChanged, string? subtitle, string? tooltip)` | 创建支持可选副标题与自定义卡片包装的布尔开关设置行。 返回：包装后的根节点、行容器、主标题标签、可选副标题标签与开关控件。 |
| 方法 | `ValueTuple<Control, HBoxContainer, Label, Label?, HSlider, Label> CreateSliderRowWithHint(SettingsSliderRowSpec spec)` | 创建支持可选副标题（来自 `SettingsSliderRowSpec.Subtitle`）与自定义卡片包装的滑条设置行。 返回：包装后的根节点、行容器、主标题标签、可选副标题标签、滑条控件与数值读数标签。 |
| 方法 | `ValueTuple<Control, HBoxContainer, Label, Label?, OptionButton> CreateOptionRowWithHint(string label, IReadOnlyList<string> items, int selectedIndex, Action<int> onSelected, string? subtitle, string? tooltip)` | 创建支持可选副标题与自定义卡片包装的下拉选项设置行。 返回：包装后的根节点、行容器、主标题标签、可选副标题标签与下拉控件。 |
| 方法 | `ValueTuple<Control, HBoxContainer, Label, Label?> CreateLabeledRow(string label, Control editorControl, string? subtitle, string? tooltip)` | 创建支持可选副标题/提示说明以及自定义卡片外层包装（`SettingsRowFactoryOptions.RowWrapper`）的自定义设置行。 返回：包装后的根节点、内部水平行容器、主标题标签以及可选副标题标签。 |
| 方法 | `ValueTuple<HBoxContainer, Label, Button> CreateActionRow(string label, string buttonText, Action onPressed, string? tooltip)` | 创建带单个动作按钮（`Button`）的设置行。 返回：行容器、标题 `Label` 与内部 `Button` 控件。 |
| 方法 | `ValueTuple<HBoxContainer, Label, CheckButton> CreateToggleRow(string label, bool initialValue, Action<bool> onChanged, string? tooltip)` | 创建带布尔开关（`CheckButton`）的设置行。 返回：行容器、标题 `Label` 与内部 `CheckButton` 控件。 |
| 方法 | `ValueTuple<HBoxContainer, Label, HSlider, Label> CreateSliderRow(SettingsSliderRowSpec spec)` | 创建带水平滑条（`HSlider`）与实时数值读数的设置行。 返回：行容器、标题 `Label`、滑条与数值读数标签。 |
| 方法 | `ValueTuple<HBoxContainer, Label, OptionButton> CreateOptionRow(string label, IReadOnlyList<string> items, int selectedIndex, Action<int> onSelected, string? tooltip)` | 创建带下拉选项列表（`OptionButton`）的设置行。 返回：行容器、标题 `Label` 与内部 `OptionButton` 控件。 |
| 方法 | `ValueTuple<HBoxContainer, Label> CreateCustomRow(string label, Control editorControl, string? tooltip)` | 创建左标签、右自定义编辑控件的标准两列设置行。 返回：装配完成的 `HBoxContainer` 与左侧标题 `Label`。 |

### `SettingsRowFactoryOptions` {#type-gframework-godot-ui-settings-settingsrowfactoryoptions}

`public sealed class SettingsRowFactoryOptions`

配置 `SettingsRowFactory` 生成设置行时的布局尺寸与间距参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsRowFactoryOptions()` | — |
| 属性 | `bool OptionExpandFill { get; init; }` | 获取或设置 `OptionButton` 是否在行内横向拉伸占满剩余空间（默认 `false`，保持受控表单宽度）。 |
| 属性 | `bool OptionFitToLongestItem { get; init; }` | 获取或设置 `OptionButton` 是否随最长项撑开宽度（默认 `false`，防止超长译文破坏行布局）。 |
| 属性 | `bool SliderScrollable { get; init; }` | 获取或设置由 `SettingsRowFactory` 创建的 `HSlider` 是否响应鼠标滚轮直接调值。 默认为 `false`，防止玩家在可滚动设置页中滚动滚轮时误改音量或灵敏度滑条。 |
| 属性 | `float ControlMinWidth { get; init; }` | 获取或设置右侧编辑控件最小宽度（像素）。 |
| 属性 | `float LabelMinWidth { get; init; }` | 获取或设置标签列最小宽度（像素）。 |
| 属性 | `float OptionMaxPopupHeight { get; init; }` | 获取或设置 `OptionButton` 弹出菜单的最大逻辑像素高度（默认 `380f`）。 |
| 属性 | `float OptionMaxPopupViewportRatio { get; init; }` | 获取或设置 `OptionButton` 弹出菜单占逻辑视口高度的最大比例（默认 `0.45f`）。 |
| 属性 | `float RowMinHeight { get; init; }` | 获取或设置单行最小高度（像素）。 |
| 属性 | `float SliderValueMinWidth { get; init; }` | 获取或设置滑条数值读数标签的最小宽度（像素）。 |
| 属性 | `Func<Control, Control>? RowWrapper { get; init; }` | 获取或设置可选的自定义卡片/行外层包装委托（例如包入 `PanelContainer` 或带内边距的 `MarginContainer`）； 为空时直接返回原始行容器。 |
| 属性 | `int RowSeparation { get; init; }` | 获取或设置单行内左右元素之间的水平间距（像素）。 |
| 属性 | `string? EditorContainerVariation { get; init; }` | 获取或设置滑条编辑区容器的可选 `ThemeTypeVariation`；设置后不再调用内联 `AddThemeConstantOverride("separation")`。 |
| 属性 | `string? LabelColumnVariation { get; init; }` | 获取或设置带副标题行左侧标签纵向容器的可选 `ThemeTypeVariation`；设置后不再调用内联 `AddThemeConstantOverride("separation", 2)`。 |
| 属性 | `string? RowContainerVariation { get; init; }` | 获取或设置行容器的可选 `ThemeTypeVariation`；设置后不再调用内联 `AddThemeConstantOverride("separation")`。 |
| 属性 | `string? RowLabelVariation { get; init; }` | 获取或设置行标签使用的可选 `ThemeTypeVariation` 名称。 |
| 属性 | `string? SectionHeaderVariation { get; init; }` | 获取或设置分组小标题使用的可选 `ThemeTypeVariation` 名称。 |
| 属性 | `string? SubtitleLabelVariation { get; init; }` | 获取或设置行副标题/说明文案标签使用的可选 `ThemeTypeVariation` 名称。 |
| 属性 | `StringName? EditorContainerVariationName { get; init; }` | 获取或设置滑条编辑区容器的强类型 `StringName` 主题变体（优先于 `SettingsRowFactoryOptions.EditorContainerVariation`；设置后跳过内联间距覆写）。 |
| 属性 | `StringName? LabelColumnVariationName { get; init; }` | 获取或设置带副标题行左侧标签纵向容器的强类型 `StringName` 主题变体（优先于 `SettingsRowFactoryOptions.LabelColumnVariation`；设置后跳过内联 `separation=2` 覆写）。 |
| 属性 | `StringName? RowContainerVariationName { get; init; }` | 获取或设置行容器的强类型 `StringName` 主题变体（优先于 `SettingsRowFactoryOptions.RowContainerVariation`；设置后跳过内联间距覆写）。 |
| 属性 | `StringName? RowLabelVariationName { get; init; }` | 获取或设置行标题标签的强类型 `StringName` 主题变体（优先于 `SettingsRowFactoryOptions.RowLabelVariation`）。 |
| 属性 | `StringName? SectionHeaderVariationName { get; init; }` | 获取或设置分组小标题的强类型 `StringName` 主题变体（优先于 `SettingsRowFactoryOptions.SectionHeaderVariation`）。 |
| 属性 | `StringName? SubtitleLabelVariationName { get; init; }` | 获取或设置行副标题标签的强类型 `StringName` 主题变体（优先于 `SettingsRowFactoryOptions.SubtitleLabelVariation`）。 |
| 方法 | `SettingsRowFactoryOptions WithThemeVariations(StringName? sectionHeader, StringName? rowLabel, StringName? subtitleLabel, StringName? labelColumn, StringName? rowContainer, StringName? editorContainer)` | 使用强类型 `StringName`（如源生成的 `ThemeVariations.*`）派生新的选项副本，避免手动 `.ToString()` 转换。 返回：合并了指定 `StringName` 主题变体的新配置实例。 |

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

### `SettingsShellCloseCoordinator` {#type-gframework-godot-ui-settings-settingsshellclosecoordinator}

`public sealed class SettingsShellCloseCoordinator`

纯托管设置关闭确认协调器： 1) 将 `IUiActionTarget.HandleActionAsync(UiInputAction, CancellationToken)` 中的未保存确认调度至 UI 队列之外执行且不重复派发 `HandleCancelInput()`； 2) 去重并发的 `SettingsShellCloseCoordinator.RequestCloseAsync(SettingsShellController, bool, Func<Task<SettingsCloseDecision>>, Action, CancellationToken, Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>)` 调用，共享唯一在途确认任务直至决策完成； 3) 支持宿主在退出/关闭视图时立即取消并作废在途确认决策，杜绝关闭死锁或过时回调误提交。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsShellCloseCoordinator()` | — |
| 属性 | `bool IsCloseConfirmationPending { get; }` | 获取当前是否正有未保存关闭确认任务在途。 |
| 方法 | `Task<bool> EvaluateCancelActionCoreAsync(SettingsShellController controller, bool revertUnsavedChangesOnCancel, Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync, Action? onCloseRequested, CancellationToken cancellationToken, bool skipCancelInputCheck, Func<bool>? shouldCommitDecision, Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork)` | 执行取消/关闭决策状态机（纯托管可测试辅助）： 返回值遵循 `IUiActionTarget.HandleActionAsync(UiInputAction, CancellationToken)` 语义——返回 `true` 表示动作已被内部消费（保持打开）， 返回 `false` 表示可以安全关闭并触发 `onCloseRequested`。 返回：保持打开返回 `true`；可关闭返回 `false`。 |
| 方法 | `Task<bool> HandleCancelActionAsync(SettingsShellController controller, bool revertUnsavedChangesOnCancel, Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync, Action? onCloseRequested, Action<Func<CancellationToken, Task<bool>>> scheduleDetachedClose, Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork)` | 处理来自 `IUiActionTarget.HandleActionAsync(UiInputAction, CancellationToken)` 的取消动作： 干净状态或允许直接关闭时立即触发 `onCloseRequested` 并返回 `false`； 需要未保存确认或回滚时立即消费本次 Cancel（返回 `true`），并将去重后的关闭流程通过 `scheduleDetachedClose` 调度至 UI 动作队列外部执行，不再二次调用 `HandleCancelInput()`。 返回：已消费本次取消动作返回 `true`；可直接关闭返回 `false`。 |
| 方法 | `Task<bool> RequestCloseAsync(SettingsShellController controller, bool revertUnsavedChangesOnCancel, Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync, Action? onCloseRequested, CancellationToken cancellationToken, Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork)` | 发起或复用当前唯一的在途关闭请求任务。 返回：允许关闭并已触发关闭回调时返回 `true`；保持打开返回 `false`。 |
| 方法 | `void CancelPendingClose()` | 立即取消并作废当前在途关闭确认（用于视图退树或宿主主动调用 `IUiService.CloseAsync(UiInstanceHandle, CancellationToken)` 时）， 确保视图退出不阻塞在确认弹窗上且后续过时决策被安全丢弃。 |

### `SettingsShellController` {#type-gframework-godot-ui-settings-settingsshellcontroller}

`public sealed class SettingsShellController`

`GodotSettingsShell` 的纯 C# 事务与页签协调器： 负责按 `IGameSettingsSection.Order` 稳定排序、维护当前激活分组、汇总跨分组脏状态、 支持共享跨分组 `SettingsDraftController<T>` 的原子应用/回滚/恢复默认， 并协调本地化文案刷新与取消输入路由（保留调用方同步上下文以保障 Godot 主线程安全）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsShellController()` | — |
| 属性 | `bool HasSharedDraft { get; }` | 获取当前是否已绑定跨分组共享 `SettingsDraftController<T>`。 |
| 属性 | `bool HasUnsavedChanges { get; }` | 获取是否存在任意分组或共享跨分组草稿包含未保存变更。 |
| 属性 | `bool IsBusy { get; }` | 获取当前是否存在正在执行的异步设置事务操作。 |
| 属性 | `IGameSettingsSection? ActiveSection { get; }` | 获取当前选中的设置分组；无分组时为 `null`。 |
| 属性 | `int ActiveIndex { get; }` | 获取当前选中的分组索引；无分组时为 `-1`。 |
| 属性 | `IReadOnlyList<IGameSettingsSection> Sections { get; }` | 获取已按 `IGameSettingsSection.Order` 与 `IGameSettingsSection.SectionId` 排序的只读分组列表。 |
| 方法 | `bool HandleCancelInput()` | 按“忙碌保护 -&gt; 活动分组优先消费 -&gt; `SettingsShellController.CancelRequested` 订阅者”的顺序路由取消/返回输入。 返回：若当前正在执行事务、活动分组消费了输入（例如取消改键监听）或 `SettingsShellController.CancelRequested` 订阅者标记已处理， 返回 `true`；否则返回 `false` 交由外壳或宿主决定是否回滚/关闭。 |
| 方法 | `bool SelectSection(int index)` | 按索引切换当前激活设置分组（事务进行期间忽略切换以防止活动分组在恢复默认途中漂移）。 返回：索引有效且切换完成返回 `true`。 |
| 方法 | `bool SelectSectionById(string sectionId)` | 按稳定分组标识切换当前激活设置分组。 返回：找到并选中返回 `true`。 |
| 方法 | `bool UnregisterSection(string sectionId)` | 按分组标识移除已注册的设置分组。 返回：成功移除返回 `true`；未找到返回 `false`。 |
| 方法 | `Task ResetAllSectionsAsync(CancellationToken cancellationToken)` | 将共享草稿与所有独立分组依次恢复为默认设置（保留调用方同步上下文且拒绝并发重叠调用）。 返回：表示恢复完成的异步任务。 |
| 方法 | `Task RevertAllAsync(CancellationToken cancellationToken)` | 回滚共享草稿与全部独立设置分组的未保存草稿及实时预览（保留调用方同步上下文且拒绝并发重叠调用）。 返回：表示回滚完成的异步任务。 |
| 方法 | `Task<bool> ResetActiveSectionAsync(CancellationToken cancellationToken)` | 将当前激活分组恢复为默认设置（共享草稿分组仅重置自身字段并保留其余分组草稿）。 返回：若存在激活分组并完成恢复返回 `true`。 |
| 方法 | `Task<bool> TryApplyAllAsync(CancellationToken cancellationToken)` | 供 UI 按钮信号调用的安全提交入口：当已有操作在进行时忽略重叠触发， 并捕获可恢复异常后通过 `SettingsShellController.OperationFailed` 上报且保留未保存草稿供玩家重试。 返回：提交成功返回 `true`；忙碌忽略、取消或异常返回 `false`。 |
| 方法 | `Task<bool> TryResetActiveSectionAsync(CancellationToken cancellationToken)` | 供 UI 按钮信号调用的安全恢复默认入口：当已有操作在进行时忽略重叠触发， 并捕获可恢复异常后通过 `SettingsShellController.OperationFailed` 上报。 返回：存在激活分组并恢复成功返回 `true`；无激活分组、忙碌忽略、取消或异常返回 `false`。 |
| 方法 | `Task<bool> TryRevertAllAsync(CancellationToken cancellationToken)` | 供 UI 按钮信号调用的安全回滚入口：当已有操作在进行时忽略重叠触发， 并捕获可恢复异常后通过 `SettingsShellController.OperationFailed` 上报。 返回：回滚成功返回 `true`；忙碌忽略、取消或异常返回 `false`。 |
| 方法 | `Task<int> ApplyAllAsync(CancellationToken cancellationToken)` | 依次提交共享草稿与全部处于脏状态的独立设置分组（保留调用方同步上下文且拒绝并发重叠调用）。 返回：本次实际执行提交的单元数量（共享草稿提交计 1，外加每个提交的独立分组）。 |
| 方法 | `void ConfigureDraft<TDraft>(SettingsDraftController<TDraft> draft, Func<TDraft> loadSnapshot, Func<TDraft> createDefaults, Func<TDraft, CancellationToken, Task> commitAsync, Func<TDraft, CancellationToken, Task>? revertPreviewAsync)` | 为当前外壳绑定跨分组共享的 `SettingsDraftController<T>`， 统一协调所有通过 `SettingsShellController.RegisterDraftSection<T>(IGameSettingsSection<TMethod>)` 注册的分组的脏追踪、原子提交、回滚与恢复默认。 |
| 方法 | `void Dispose()` | 解除控制器对所有分组与共享草稿的事件订阅，避免弹窗退出场景树后产生委托引用泄漏。 |
| 方法 | `void RefreshAll()` | 通知共享草稿与所有已注册分组从持久化或运行态源刷新展示数据。 |
| 方法 | `void RefreshLocalizedTexts()` | 在运行期语言切换后刷新所有已注册设置分组的本地化文案，并触发 `SettingsShellController.LocalizedTextsRefreshed`。 |
| 方法 | `void RegisterDraftSection<TDraft>(IGameSettingsSection<TDraft> section)` | 注册一个绑定到当前共享 `SettingsDraftController<T>` 的设置分组，并按 `(Order, SectionId)` 稳定排序。 |
| 方法 | `void RegisterSection(IGameSettingsSection section)` | 注册一个独立设置分组并按 `(Order, SectionId)` 重新稳定排序。 |
| 事件 | `event EventHandler<ActiveSettingsSectionChangedEventArgs>? ActiveSectionChanged` | 当当前激活分组变化时触发。 |
| 事件 | `event EventHandler<SettingsBusyStateChangedEventArgs>? BusyStateChanged` | 当异步事务忙碌状态变化时触发。 |
| 事件 | `event EventHandler<SettingsCancelRequestedEventArgs>? CancelRequested` | 当 `SettingsShellController.HandleCancelInput()` 未被忙碌态或活动分组消费时触发，允许宿主接管取消或关闭逻辑。 |
| 事件 | `event EventHandler<SettingsDirtyStateChangedEventArgs>? DirtyStateChanged` | 当跨分组共享草稿或任意分组脏状态变化时触发。 |
| 事件 | `event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed` | 当 UI 触发的异步设置事务发生可恢复异常时触发。 |
| 事件 | `event EventHandler? ChangesApplied` | 当全部脏分组或共享草稿成功提交应用后触发。 |
| 事件 | `event EventHandler? ChangesReverted` | 当草稿回滚完成后触发。 |
| 事件 | `event EventHandler? LocalizedTextsRefreshed` | 当调用 `SettingsShellController.RefreshLocalizedTexts()` 刷新本地化文案后触发。 |
| 事件 | `event EventHandler? SectionsChanged` | 当分组集合或排序发生变化时触发。 |

### `SettingsShellOperationFailedEventArgs` {#type-gframework-godot-ui-settings-settingsshelloperationfailedeventargs}

`public sealed class SettingsShellOperationFailedEventArgs`

设置外壳异步应用、回滚或恢复默认操作失败时的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsShellOperationFailedEventArgs(string operationName, Exception exception)` | 设置外壳异步应用、回滚或恢复默认操作失败时的事件参数。 |
| 属性 | `Exception Exception { get; }` | 获取触发失败的异常实例。 |
| 属性 | `string OperationName { get; }` | 获取失败的操作名称。 |

### `SettingsShellOperationTracker` {#type-gframework-godot-ui-settings-settingsshelloperationtracker}

`public sealed class SettingsShellOperationTracker`

纯托管设置操作会话追踪器：为按钮提交/回滚/重置及未保存关闭确认后的保存/回滚提供独立的会话取消令牌与等待句柄； 关闭视图前先取消在途操作令牌并等待其安全退出，保留实例重新打开时自动分配全新未取消令牌，杜绝退出死锁或控制项释放后继续回调。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsShellOperationTracker()` | — |
| 属性 | `bool IsClosing { get; }` | 获取当前是否正处于关闭排空流程中。 |
| 属性 | `bool IsOperationPending { get; }` | 获取当前是否有受追踪的设置操作尚未完成。 |
| 属性 | `Task PendingOperationTask { get; }` | 获取最近一次在途设置操作的排空等待任务（不会因内部取消或异常抛出破坏关闭流程）。 |
| 方法 | `Task CancelAndDrainAsync(CancellationToken cancellationToken)` | 先取消当前在途设置操作的会话令牌，再等待操作安全结束，防止释放控件前仍有异步回写。 返回：表示排空完成的异步任务。 |
| 方法 | `Task<TResult> TrackAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken externalToken)` | 追踪一项异步设置工作（将当前会话令牌与外部令牌链接），并更新 `SettingsShellOperationTracker.PendingOperationTask`。 返回：受追踪的异步工作任务。 |
| 方法 | `void BeginSession()` | 开始或恢复活跃操作会话；若先前会话令牌已被取消，则替换为全新的未取消令牌源。 |
| 方法 | `void CancelSession()` | 仅取消当前操作会话令牌而不等待完成。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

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
| 属性 | `string? Subtitle { get; init; }` | 获取或设置显示在主标签下方的可选副标题/提示说明文本。 |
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
