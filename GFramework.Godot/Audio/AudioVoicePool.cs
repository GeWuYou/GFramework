// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管音效声道池调度器：按独立声道组隔离并发槽、执行按音效限流、空闲优先轮询、
///     满载优先级抢占与确定性音高微抖动。
/// </summary>
public sealed class AudioVoicePool
{
    private const uint FallbackRngSeed = 0x13579BDFu;
    private readonly Dictionary<string, GroupSpan> _groups = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ulong> _lastPlayedMsec = new(StringComparer.Ordinal);
    private readonly int[] _groupCursors;
    private readonly int[] _channelPriorities;
    private readonly ulong[] _channelSequences;
    private readonly string?[] _channelCueIds;
    private readonly string[] _channelDefaultBuses;
    private readonly Func<ulong> _getTicksMsec;
    private readonly Func<int, bool> _isChannelPlaying;
    private readonly uint _initialSeed;
    private ulong _sequenceCounter;
    private uint _rngState;

    /// <summary>
    ///     使用声道组配置、时钟源与播放状态查询委托初始化声道池调度器。
    /// </summary>
    /// <param name="groups">声道组配置集合（至少包含一个声道组）。</param>
    /// <param name="getTicksMsec">返回单调递增毫秒时间戳的委托。</param>
    /// <param name="isChannelPlaying">查询指定槽索引当前是否正在播放的委托。</param>
    /// <param name="pitchRngSeed">音高抖动随机发生器种子（0 时自动回退为内置非零种子）。</param>
    /// <exception cref="ArgumentNullException">任一必需参数为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">声道组为空或存在重复组名时抛出。</exception>
    public AudioVoicePool(
        IEnumerable<AudioVoiceGroupConfig> groups,
        Func<ulong> getTicksMsec,
        Func<int, bool> isChannelPlaying,
        uint pitchRngSeed = FallbackRngSeed)
    {
        ArgumentNullException.ThrowIfNull(groups);
        _getTicksMsec = getTicksMsec ?? throw new ArgumentNullException(nameof(getTicksMsec));
        _isChannelPlaying = isChannelPlaying ?? throw new ArgumentNullException(nameof(isChannelPlaying));

        var configList = new List<AudioVoiceGroupConfig>();
        var totalChannels = 0;
        foreach (var config in groups)
        {
            if (config is null)
            {
                throw new ArgumentException("Audio voice group entries cannot be null.", nameof(groups));
            }

            var span = new GroupSpan(configList.Count, totalChannels, config.VoiceCount, config.PreferredBusName);
            if (!_groups.TryAdd(config.Name, span))
            {
                throw new ArgumentException($"Duplicate audio voice group name: '{config.Name}'.", nameof(groups));
            }

            configList.Add(config);
            totalChannels += config.VoiceCount;
        }

        if (configList.Count == 0)
        {
            throw new ArgumentException("At least one audio voice group must be configured.", nameof(groups));
        }

        TotalChannels = totalChannels;
        _groupCursors = new int[configList.Count];
        _channelPriorities = new int[totalChannels];
        _channelSequences = new ulong[totalChannels];
        _channelCueIds = new string?[totalChannels];
        _channelDefaultBuses = new string[totalChannels];
        var cursor = 0;
        foreach (var config in configList)
        {
            for (var i = 0; i < config.VoiceCount; i++)
            {
                _channelDefaultBuses[cursor++] = config.PreferredBusName;
            }
        }

        _initialSeed = pitchRngSeed == 0u ? FallbackRngSeed : pitchRngSeed;
        _rngState = _initialSeed;
    }

    /// <summary>
    ///     获取所有声道组合计分配的总槽位数量。
    /// </summary>
    public int TotalChannels
    {
        get;
    }

    /// <summary>
    ///     获取指定声道组在总池中的起始槽位索引与槽位数量。
    /// </summary>
    /// <param name="voiceGroup">声道组名称。</param>
    /// <param name="startChannel">成功时输出起始通道索引。</param>
    /// <param name="channelCount">成功时输出通道数量。</param>
    /// <returns>找到对应声道组返回 <see langword="true" />。</returns>
    public bool TryGetGroupChannelRange(string voiceGroup, out int startChannel, out int channelCount)
    {
        if (!string.IsNullOrWhiteSpace(voiceGroup) && _groups.TryGetValue(voiceGroup, out var span))
        {
            startChannel = span.Start;
            channelCount = span.Count;
            return true;
        }

        startChannel = -1;
        channelCount = 0;
        return false;
    }

    /// <summary>
    ///     获取指定槽位配置的默认 Godot 音频总线名称。
    /// </summary>
    /// <param name="channelIndex">槽位索引。</param>
    /// <returns>首选总线名称。</returns>
    public string GetChannelDefaultBus(int channelIndex) => _channelDefaultBuses[channelIndex];

    /// <summary>
    ///     尝试为一次音效播放请求分配声道槽并计算音高倍率。
    /// </summary>
    /// <param name="request">音效播放请求。</param>
    /// <param name="channelIndex">成功时输出分配到的槽索引；失败时为 <c>-1</c>。</param>
    /// <param name="pitchScale">成功时输出应用抖动后的正音高倍率；失败时为 <c>1f</c>。</param>
    /// <returns>成功准入并分配声道时返回 <see langword="true" />；被限流、声道组未知、超出同音效并发上限或高优先级占满时返回 <see langword="false" />。</returns>
    public bool TryAcquireChannel(AudioCuePlayRequest request, out int channelIndex, out float pitchScale)
    {
        return TryAcquireChannel(request, out channelIndex, out pitchScale, out _);
    }

    /// <summary>
    ///     尝试为一次音效播放请求分配声道槽，并计算音高倍率与确定性分贝增益抖动偏移。
    /// </summary>
    /// <param name="request">音效播放请求。</param>
    /// <param name="channelIndex">成功时输出分配到的槽索引；失败时为 <c>-1</c>。</param>
    /// <param name="pitchScale">成功时输出应用抖动后的正音高倍率；失败时为 <c>1f</c>。</param>
    /// <param name="gainDbOffset">成功时输出分贝增益抖动偏移（dB）；未配置抖动或失败时为 <c>0f</c>。</param>
    /// <returns>成功准入并分配声道时返回 <see langword="true" />；被限流、声道组未知、超出同音效并发上限或高优先级占满时返回 <see langword="false" />。</returns>
    public bool TryAcquireChannel(
        AudioCuePlayRequest request,
        out int channelIndex,
        out float pitchScale,
        out float gainDbOffset)
    {
        channelIndex = -1;
        pitchScale = 1f;
        gainDbOffset = 0f;
        if (string.IsNullOrWhiteSpace(request.CueId) ||
            string.IsNullOrWhiteSpace(request.VoiceGroup) ||
            !_groups.TryGetValue(request.VoiceGroup, out var span))
        {
            return false;
        }

        var now = _getTicksMsec();
        if (request.MinIntervalMsec > 0 &&
            _lastPlayedMsec.TryGetValue(request.CueId, out var lastPlayed) &&
            now >= lastPlayed &&
            now - lastPlayed < request.MinIntervalMsec)
        {
            return false;
        }

        if (request.MaxConcurrentSameCue > 0 &&
            CountActiveSameCue(span, request.CueId) >= request.MaxConcurrentSameCue)
        {
            return false;
        }

        var selected = SelectChannel(span, request.Priority);
        if (selected < 0)
        {
            return false;
        }

        _lastPlayedMsec[request.CueId] = now;
        _channelPriorities[selected] = request.Priority;
        _channelSequences[selected] = ++_sequenceCounter;
        _channelCueIds[selected] = request.CueId;
        channelIndex = selected;
        pitchScale = ComputePitchScale(request.PitchJitter, request.PitchScaleBias);
        gainDbOffset = ComputeGainDbOffset(request.VolumeJitterDb);
        return true;
    }

    /// <summary>
    ///     重置限流记录、轮询游标、声道优先级、音效标识与随机序列状态。
    /// </summary>
    public void Reset()
    {
        _lastPlayedMsec.Clear();
        Array.Clear(_groupCursors);
        Array.Clear(_channelPriorities);
        Array.Clear(_channelSequences);
        Array.Clear(_channelCueIds);
        _sequenceCounter = 0UL;
        _rngState = _initialSeed;
    }

    private int CountActiveSameCue(GroupSpan span, string cueId)
    {
        var active = 0;
        for (var i = 0; i < span.Count; i++)
        {
            var channel = span.Start + i;
            if (_isChannelPlaying(channel) &&
                string.Equals(_channelCueIds[channel], cueId, StringComparison.Ordinal))
            {
                active++;
            }
        }

        return active;
    }

    private int SelectChannel(GroupSpan span, int priority)
    {
        var cursor = _groupCursors[span.GroupIndex];
        for (var i = 0; i < span.Count; i++)
        {
            var offset = (cursor + i) % span.Count;
            var channel = span.Start + offset;
            if (_isChannelPlaying(channel))
            {
                continue;
            }

            _groupCursors[span.GroupIndex] = (offset + 1) % span.Count;
            return channel;
        }

        var victimChannel = -1;
        var victimOffset = 0;
        for (var i = 0; i < span.Count; i++)
        {
            var offset = (cursor + i) % span.Count;
            var channel = span.Start + offset;
            if (_channelPriorities[channel] > priority)
            {
                continue;
            }

            if (victimChannel < 0 ||
                _channelPriorities[channel] < _channelPriorities[victimChannel] ||
                (_channelPriorities[channel] == _channelPriorities[victimChannel] &&
                 _channelSequences[channel] < _channelSequences[victimChannel]))
            {
                victimChannel = channel;
                victimOffset = offset;
            }
        }

        if (victimChannel >= 0)
        {
            _groupCursors[span.GroupIndex] = (victimOffset + 1) % span.Count;
            return victimChannel;
        }

        return -1;
    }

    private float ComputePitchScale(float pitchJitter, float pitchScaleBias)
    {
        var basePitch = 1f + (float.IsFinite(pitchScaleBias) ? pitchScaleBias : 0f);
        if (!float.IsFinite(pitchJitter) || pitchJitter <= 0f)
        {
            return MathF.Max(0.05f, basePitch);
        }

        var signed = NextSigned();
        return MathF.Max(0.05f, basePitch + (signed * pitchJitter));
    }

    private float ComputeGainDbOffset(float volumeJitterDb)
    {
        if (!float.IsFinite(volumeJitterDb) || volumeJitterDb <= 0f)
        {
            return 0f;
        }

        return NextSigned() * volumeJitterDb;
    }

    private float NextSigned()
    {
        _rngState ^= _rngState << 13;
        _rngState ^= _rngState >> 17;
        _rngState ^= _rngState << 5;
        return ((_rngState & 0xFFFFu) / 32768f) - 1f;
    }

    private readonly record struct GroupSpan(int GroupIndex, int Start, int Count, string PreferredBusName);
}
