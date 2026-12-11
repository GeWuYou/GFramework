// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     描述单个独立音效声道组的名称、并发声道数与首选 Godot 音频总线名称。
/// </summary>
public sealed record AudioVoiceGroupConfig
{
    /// <summary>
    ///     初始化单个独立音效声道组配置并校验参数合法性。
    /// </summary>
    /// <param name="name">声道组唯一名称（例如 <see cref="AudioVoiceGroups.Combat" />）。</param>
    /// <param name="voiceCount">该声道组独占的并发播放槽数量，必须大于 0。</param>
    /// <param name="preferredBusName">首选 Godot 音频总线名称；运行时若总线不存在则自动回退到主总线。</param>
    /// <exception cref="ArgumentException"><paramref name="name" /> 或 <paramref name="preferredBusName" /> 为空白时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="voiceCount" /> 不大于 0 时抛出。</exception>
    public AudioVoiceGroupConfig(string name, int voiceCount, string preferredBusName)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Voice group name cannot be empty or whitespace.", nameof(name));
        }

        if (voiceCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(voiceCount), voiceCount, "Voice count must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(preferredBusName))
        {
            throw new ArgumentException("Preferred bus name cannot be empty or whitespace.", nameof(preferredBusName));
        }

        Name = name;
        VoiceCount = voiceCount;
        PreferredBusName = preferredBusName;
    }

    /// <summary>
    ///     获取声道组唯一名称。
    /// </summary>
    public string Name
    {
        get;
    }

    /// <summary>
    ///     获取该声道组独占的并发播放槽数量。
    /// </summary>
    public int VoiceCount
    {
        get;
    }

    /// <summary>
    ///     获取首选 Godot 音频总线名称。
    /// </summary>
    public string PreferredBusName
    {
        get;
    }
}
