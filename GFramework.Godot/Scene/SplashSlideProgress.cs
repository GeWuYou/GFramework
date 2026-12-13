// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Scene;

/// <summary>
///     描述启动开屏序列在某一帧的只读播放进度快照，供宿主覆盖层与自定义动画视图消费。
/// </summary>
/// <param name="SlideIndex">当前幻灯片的从零索引；处于 <see cref="SplashSlidePhase.Idle" /> 或 <see cref="SplashSlidePhase.Completed" /> 时为 <c>-1</c>。</param>
/// <param name="SlideCount">序列中的幻灯片总数。</param>
/// <param name="Phase">当前所处的播放阶段。</param>
/// <param name="PhaseProgress">当前阶段的归一化进度（<c>0..1</c>）。</param>
/// <param name="SlideOpacity">当前幻灯片应应用的缓动不透明度（<c>0..1</c>）。</param>
/// <param name="SlideNormalizedTime">当前幻灯片在可见生命周期（淡入+停留+淡出）中的归一化进度（<c>0..1</c>）。</param>
/// <param name="ReducedMotion">指示本次播放是否处于无障碍减少动态模式。</param>
public readonly record struct SplashSlideProgress(
    int SlideIndex,
    int SlideCount,
    SplashSlidePhase Phase,
    float PhaseProgress,
    float SlideOpacity,
    float SlideNormalizedTime,
    bool ReducedMotion);
