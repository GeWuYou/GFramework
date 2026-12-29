// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Setting.Data;

/// <summary>
///     图形设置类，用于管理游戏的图形相关配置
/// </summary>
public class GraphicsSettings : ISettingsData, ICloneable
{
    private WindowDisplayMode _windowMode;

    /// <summary>
    ///     获取或设置窗口显示模式。
    /// </summary>
    /// <remarks>
    ///     设置非法枚举值时会回退为 <see cref="WindowDisplayMode.Windowed" />。
    /// </remarks>
    public WindowDisplayMode WindowMode
    {
        get => _windowMode;
        set => _windowMode = value is WindowDisplayMode.Windowed
            or WindowDisplayMode.BorderlessFullscreen
            or WindowDisplayMode.ExclusiveFullscreen
            ? value
            : WindowDisplayMode.Windowed;
    }

    /// <summary>
    ///     获取或设置是否启用全屏模式。
    /// </summary>
    /// <remarks>
    ///     与 <see cref="WindowMode" /> 保持同步：当 <see cref="WindowMode" /> 已设为
    ///     <see cref="WindowDisplayMode.ExclusiveFullscreen" /> 时，写入 <see langword="true" /> 会保留独占全屏，
    ///     以兼容不同属性顺序的 JSON 反序列化；写入 <see langword="false" /> 始终切回 <see cref="WindowDisplayMode.Windowed" />。
    /// </remarks>
    public bool Fullscreen
    {
        get => _windowMode != WindowDisplayMode.Windowed;
        set
        {
            if (value)
            {
                if (_windowMode == WindowDisplayMode.Windowed)
                {
                    _windowMode = WindowDisplayMode.BorderlessFullscreen;
                }
            }
            else
            {
                _windowMode = WindowDisplayMode.Windowed;
            }
        }
    }

    /// <summary>
    ///     获取或设置屏幕分辨率宽度
    /// </summary>
    public int ResolutionWidth { get; set; } = 1920;

    /// <summary>
    ///     获取或设置屏幕分辨率高度
    /// </summary>
    public int ResolutionHeight { get; set; } = 1080;

    /// <summary>
    ///     获取或设置可选的垂直同步开关；为 <see langword="null" /> 时表示不修改当前引擎垂直同步状态。
    /// </summary>
    public bool? VSync
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置可选的最大帧率上限；为 <see langword="null" /> 时表示不修改引擎帧率上限，<c>0</c> 表示不限制。
    /// </summary>
    public int? MaxFps
    {
        get; set;
    }

    /// <summary>
    ///     重置图形设置为默认值
    /// </summary>
    public virtual void Reset()
    {
        _windowMode = WindowDisplayMode.Windowed;
        ResolutionWidth = 1920;
        ResolutionHeight = 1080;
        VSync = null;
        MaxFps = null;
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
    ///     从指定的数据源加载图形设置
    /// </summary>
    /// <param name="source">要从中加载设置的源数据对象</param>
    public virtual void LoadFrom(ISettingsData source)
    {
        // 检查源数据是否为GraphicsSettings类型，如果不是则直接返回
        if (source is not GraphicsSettings settings)
            return;

        // 将源设置中的属性值复制到当前对象
        WindowMode = settings.WindowMode;
        ResolutionWidth = settings.ResolutionWidth;
        ResolutionHeight = settings.ResolutionHeight;
        VSync = settings.VSync;
        MaxFps = settings.MaxFps;
        Version = settings.Version;
        LastModified = settings.LastModified;
    }

    /// <summary>
    ///     创建脱离当前实例的图形设置独立副本。
    /// </summary>
    /// <returns>新的 <see cref="GraphicsSettings" /> 副本。</returns>
    public virtual object Clone()
    {
        var copy = new GraphicsSettings();
        copy.LoadFrom(this);
        return copy;
    }
}
