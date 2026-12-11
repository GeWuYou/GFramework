// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.UI;

/// <summary>
///     追踪单个 UI 控件的活动动效令牌与原始静止终态，确保重叠调用不会将半透明或偏移中的中间状态误捕获为终态。
/// </summary>
internal sealed class GodotUiMotionTrackState
{
    private object? _activeToken;

    /// <summary>
    ///     获取当前正在执行的动效令牌（运行期为 <see cref="Tween" />）。
    /// </summary>
    internal object? ActiveToken => _activeToken;

    /// <summary>
    ///     获取当前记录的原始静止调制色。
    /// </summary>
    internal Color? RestingModulate
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取当前记录的原始静止位置。
    /// </summary>
    internal Vector2? RestingPosition
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取当前记录的原始静止缩放比例。
    /// </summary>
    internal Vector2? RestingScale
    {
        get;
        private set;
    }

    /// <summary>
    ///     准备入场动效：先终止旧活动动效，再保留已记录的原始终态或捕获当前控件终态。
    /// </summary>
    /// <param name="currentModulate">控件当前调制色。</param>
    /// <param name="currentPosition">控件当前位置。</param>
    /// <param name="cancelActive">取消旧活动动效的可选回调。</param>
    /// <returns>本次入场动效的目标调制色、目标位置以及需要同步归位的残留缩放（若有）。</returns>
    internal (Color TargetModulate, Vector2 TargetPosition, Vector2? RestoreScale) BeginEntrance(
        Color currentModulate,
        Vector2 currentPosition,
        Action<object>? cancelActive)
    {
        CancelActive(cancelActive);
        var targetColor = RestingModulate ?? GodotUiMotion.ComputeRestingModulate(currentModulate);
        var targetPosition = RestingPosition ?? currentPosition;
        var restoreScale = RestingScale;
        RestingModulate = targetColor;
        RestingPosition = targetPosition;
        RestingScale = null;
        return (targetColor, targetPosition, restoreScale);
    }

    /// <summary>
    ///     准备弹出或交错揭示动效：先终止旧活动动效，保留原始终态调制色并归位任何残留位移。
    /// </summary>
    /// <param name="currentModulate">控件当前调制色。</param>
    /// <param name="cancelActive">取消旧活动动效的可选回调。</param>
    /// <returns>目标调制色、目标缩放以及需要同步归位的残留位移（若有）。</returns>
    internal (Color TargetModulate, Vector2 TargetScale, Vector2? RestorePosition) BeginPopupOrStagger(
        Color currentModulate,
        Action<object>? cancelActive)
    {
        CancelActive(cancelActive);
        var targetColor = RestingModulate ?? GodotUiMotion.ComputeRestingModulate(currentModulate);
        var targetScale = RestingScale ?? Vector2.One;
        var restorePosition = RestingPosition;
        RestingModulate = targetColor;
        RestingScale = targetScale;
        RestingPosition = null;
        return (targetColor, targetScale, restorePosition);
    }

    /// <summary>
    ///     准备高亮闪烁动效：先终止旧活动动效并返回需要归位的残留位置与缩放。
    /// </summary>
    /// <param name="baseColor">闪烁结束后应恢复的基准色。</param>
    /// <param name="cancelActive">取消旧活动动效的可选回调。</param>
    /// <returns>需要归位的残留位置与缩放。</returns>
    internal (Vector2? RestorePosition, Vector2? RestoreScale) BeginPulse(
        Color baseColor,
        Action<object>? cancelActive)
    {
        CancelActive(cancelActive);
        var restorePosition = RestingPosition;
        var restoreScale = RestingScale;
        RestingModulate = baseColor;
        RestingPosition = null;
        RestingScale = null;
        return (restorePosition, restoreScale);
    }

    /// <summary>
    ///     绑定当前启动的动效令牌。
    /// </summary>
    /// <param name="token">活动动效令牌。</param>
    internal void AttachActive(object token)
    {
        _activeToken = token ?? throw new ArgumentNullException(nameof(token));
    }

    /// <summary>
    ///     仅当指定令牌仍为当前活动动效时清空状态，避免过期回调误清后续新动效的终态记录。
    /// </summary>
    /// <param name="token">刚刚完成的动效令牌。</param>
    internal void CompleteIfCurrent(object token)
    {
        if (ReferenceEquals(_activeToken, token))
        {
            Reset();
        }
    }

    /// <summary>
    ///     清空活动动效与原始静止终态记录（用于减少动态立即落位或动效正常完成）。
    /// </summary>
    internal void Reset()
    {
        _activeToken = null;
        RestingModulate = null;
        RestingPosition = null;
        RestingScale = null;
    }

    private void CancelActive(Action<object>? cancelActive)
    {
        var previous = _activeToken;
        _activeToken = null;
        if (previous is not null)
        {
            cancelActive?.Invoke(previous);
        }
    }
}
