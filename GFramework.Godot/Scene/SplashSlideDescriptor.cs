// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Scene;

/// <summary>
///     描述启动开屏序列中单张幻灯片的纯托管调度元数据，供 <see cref="SplashSequenceController" /> 使用。
/// </summary>
public sealed class SplashSlideDescriptor
{
    /// <summary>
    ///     获取或初始化当前幻灯片的时间分配配置。
    /// </summary>
    public SplashSlideTiming Timing { get; init; } = SplashSlideTiming.Default;

    /// <summary>
    ///     获取或初始化一个值，指示是否允许玩家通过输入跳过当前幻灯片。
    /// </summary>
    public bool AllowSkip { get; init; } = true;
}
