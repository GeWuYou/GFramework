// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Scene;

/// <summary>
///     描述交由 <see cref="GodotSplashOverlay" /> 顺序播放的单张启动开屏幻灯片定义。
/// </summary>
public sealed class GodotSplashSlide
{
    /// <summary>
    ///     用于按需创建该幻灯片根控件的工厂委托；返回节点由覆盖层负责挂载与释放。
    /// </summary>
    public required Func<Control> CreateContent
    {
        get; init;
    }

    /// <summary>
    ///     当前幻灯片的时间分配配置。
    /// </summary>
    public SplashSlideTiming Timing { get; init; } = SplashSlideTiming.Default;

    /// <summary>
    ///     指示是否允许玩家通过输入跳过当前幻灯片，默认 <see langword="true" />。
    /// </summary>
    public bool AllowSkip { get; init; } = true;

    /// <summary>
    ///     可选的每帧更新回调，用于在淡入、停留与淡出期间驱动自定义矢量绘制或着色器参数。
    /// </summary>
    public Action<Control, SplashSlideProgress>? OnUpdate
    {
        get; init;
    }

    /// <summary>
    ///     可选的入场回调，在当前幻灯片挂载入树时触发一次（例如播放开屏音效）。
    /// </summary>
    public Action? OnEntered
    {
        get; init;
    }

    /// <summary>
    ///     可选的离场回调，在当前幻灯片即将卸载释放前触发一次。
    /// </summary>
    public Action? OnExiting
    {
        get; init;
    }

    /// <summary>
    ///     提取供纯托管 <see cref="SplashSequenceController" /> 使用的调度元数据。
    /// </summary>
    internal SplashSlideDescriptor ToDescriptor()
    {
        return new SplashSlideDescriptor
        {
            Timing = Timing,
            AllowSkip = AllowSkip,
        };
    }
}
