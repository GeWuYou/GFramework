// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Scene;

/// <summary>
///     定义跨层场景转场期间由宿主表现层驱动的帷幕动画（如淡入淡出或着色器扫掠）契约。
/// </summary>
/// <remarks>
///     <see cref="CloseAsync" /> 在实际切换动作前遮盖画面；若其在中途失败，实现方应负责自行复位局部遮罩状态。
///     一旦 <see cref="CloseAsync" /> 成功返回，协调器保证无论核心切换动作成功或失败都会调用 <see cref="OpenAsync" /> 揭幕。
/// </remarks>
public interface ISceneTransitionCurtain
{
    /// <summary>
    ///     执行闭幕动画以遮盖当前画面并阻断输入。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>闭幕完成后的异步任务。</returns>
    Task CloseAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     执行开幕动画以显露切换后的画面并恢复输入。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>开幕完成后的异步任务。</returns>
    Task OpenAsync(CancellationToken cancellationToken = default);
}
