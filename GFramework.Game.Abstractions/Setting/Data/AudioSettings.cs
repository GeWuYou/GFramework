// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Setting.Data;

/// <summary>
///     音频设置类，用于管理游戏中的音频配置
/// </summary>
public class AudioSettings : ISettingsData, ICloneable
{
    /// <summary>
    ///     获取或设置主音量，控制所有音频的总体音量
    /// </summary>
    public float MasterVolume { get; set; } = 1.0f;

    /// <summary>
    ///     获取或设置背景音乐音量，控制BGM的播放音量
    /// </summary>
    public float BgmVolume { get; set; } = 0.8f;

    /// <summary>
    ///     获取或设置音效音量，控制SFX的播放音量
    /// </summary>
    public float SfxVolume { get; set; } = 0.8f;

    /// <summary>
    ///     获取或设置界面交互音效总线线性音量，默认值为 <c>1.0f</c>。
    /// </summary>
    public float UiVolume { get; set; } = 1.0f;

    /// <summary>
    ///     获取或设置环境底噪总线线性音量，默认值为 <c>1.0f</c>。
    /// </summary>
    public float AmbientVolume { get; set; } = 1.0f;

    /// <summary>
    ///     获取或设置全局主总线是否手动静音，默认值为 <see langword="false" />。
    /// </summary>
    public bool MasterMuted
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置宿主窗口失去焦点时是否自动静音主总线，默认值为 <see langword="false" />。
    /// </summary>
    public bool MuteWhenUnfocused
    {
        get; set;
    }

    /// <summary>
    ///     重置音频设置为默认值
    /// </summary>
    public virtual void Reset()
    {
        // 重置所有音量设置为默认值
        MasterVolume = 1.0f;
        BgmVolume = 0.8f;
        SfxVolume = 0.8f;
        UiVolume = 1.0f;
        AmbientVolume = 1.0f;
        MasterMuted = false;
        MuteWhenUnfocused = false;
    }

    /// <summary>
    ///     获取或设置设置数据的版本号
    /// </summary>
    public int Version { get; set; } = 1;

    /// <summary>
    ///     获取或设置设置数据最后修改的时间
    /// </summary>
    public DateTime LastModified { get; set; } = DateTime.UtcNow;

    /// <summary>
    ///     从指定的数据源加载音频设置
    /// </summary>
    /// <param name="source">包含设置数据的源对象</param>
    public virtual void LoadFrom(ISettingsData source)
    {
        // 检查数据源是否为音频设置类型
        if (source is not AudioSettings audioSettings)
            return;

        // 将源数据中的各个音量设置复制到当前对象
        MasterVolume = audioSettings.MasterVolume;
        BgmVolume = audioSettings.BgmVolume;
        SfxVolume = audioSettings.SfxVolume;
        UiVolume = audioSettings.UiVolume;
        AmbientVolume = audioSettings.AmbientVolume;
        MasterMuted = audioSettings.MasterMuted;
        MuteWhenUnfocused = audioSettings.MuteWhenUnfocused;
        Version = audioSettings.Version;
        LastModified = audioSettings.LastModified;
    }

    /// <summary>
    ///     创建脱离当前实例的音频设置独立副本。
    /// </summary>
    /// <returns>新的 <see cref="AudioSettings" /> 副本。</returns>
    public virtual object Clone()
    {
        var copy = new AudioSettings();
        copy.LoadFrom(this);
        return copy;
    }
}
