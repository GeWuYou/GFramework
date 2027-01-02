// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using Godot;

namespace GFramework.Godot.UI;

/// <summary>
///     追踪单个 UI 控件的活动动效令牌与原始静止终态，确保重叠调用不会将半透明或偏移中的中间状态误捕获为终态。
/// </summary>
internal sealed class GodotUiMotionTrackState
{
    /// <summary>记录折叠过渡前内容控件的水平锚点与左右偏移，确保过渡结束或取消后无损复原。</summary>
    /// <param name="AnchorRight">过渡前内容控件的右锚点。</param>
    /// <param name="OffsetLeft">过渡前内容控件的左偏移。</param>
    /// <param name="OffsetRight">过渡前内容控件的右偏移。</param>
    [StructLayout(LayoutKind.Auto)]
    internal readonly record struct CollapsibleLayoutSnapshot(float AnchorRight, float OffsetLeft, float OffsetRight);
    private object? _activeToken;
    private Action? _collapsibleHostCleanup;
    private long _generation;
    private long _activeGeneration;

    /// <summary>
    ///     获取当前正在执行的动效令牌（运行期为内部弱引用补间句柄）。
    /// </summary>
    internal object? ActiveToken => _activeToken;

    /// <summary>
    ///     获取当前活动动效对应的单调递增代次编号；无活动动效时为 <c>0</c>。
    /// </summary>
    internal long ActiveGeneration => _activeGeneration;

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
    ///     获取当前记录的折叠前内容控件原始水平布局快照。
    /// </summary>
    internal CollapsibleLayoutSnapshot? RestingCollapsibleLayout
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
        RunAndClearCollapsibleHostCleanup();
        var targetColor = RestingModulate ?? GodotUiMotion.ComputeRestingModulate(currentModulate);
        var targetPosition = RestingPosition ?? currentPosition;
        var restoreScale = RestingScale;
        RestingModulate = targetColor;
        RestingPosition = targetPosition;
        RestingScale = null;
        RestingCollapsibleLayout = null;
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
        RunAndClearCollapsibleHostCleanup();
        var targetColor = RestingModulate ?? GodotUiMotion.ComputeRestingModulate(currentModulate);
        var targetScale = RestingScale ?? Vector2.One;
        var restorePosition = RestingPosition;
        RestingModulate = targetColor;
        RestingScale = targetScale;
        RestingPosition = null;
        RestingCollapsibleLayout = null;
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
        RunAndClearCollapsibleHostCleanup();
        var restorePosition = RestingPosition;
        var restoreScale = RestingScale;
        RestingModulate = baseColor;
        RestingPosition = null;
        RestingScale = null;
        RestingCollapsibleLayout = null;
        return (restorePosition, restoreScale);
    }

    /// <summary>
    ///     准备折叠/展开动效：先终止旧活动动效，保留已记录的原始静止调制色，并返回需要同步归位的残留缩放（若有），
    ///     防止中途反向切换时将半透明中间态固化为终态，或取消缩放动效后留下缩小状态。
    /// </summary>
    /// <param name="currentModulate">内容控件当前调制色。</param>
    /// <param name="cancelActive">取消旧活动动效的可选回调。</param>
    /// <returns>应作为展开终态及收起复原目标的静止调制色，以及需要同步恢复的残留缩放。</returns>
    internal (Color TargetModulate, Vector2? RestoreScale) BeginCollapsible(
        Color currentModulate,
        Action<object>? cancelActive)
    {
        CancelActive(cancelActive);
        var targetColor = RestingModulate ?? GodotUiMotion.ComputeRestingModulate(currentModulate);
        var restoreScale = RestingScale;
        RestingModulate = targetColor;
        RestingPosition = null;
        RestingScale = null;
        return (targetColor, restoreScale);
    }

    /// <summary>
    ///     准备折叠/展开动效并一次性捕获原始水平锚点与左右偏移，防止中途反向切换时把临时测宽阶段写入的 <c>AnchorRight = 0</c> 误记为原始布局。
    /// </summary>
    /// <param name="currentModulate">内容控件当前调制色。</param>
    /// <param name="currentLayout">内容控件当前的水平锚点与偏移快照。</param>
    /// <param name="cancelActive">取消旧活动动效的可选回调。</param>
    /// <param name="collapsibleHostCleanup">取消或替换过渡时释放旧裁剪宿主 <c>ClipContents</c> 的可选回调。</param>
    /// <returns>静止调制色、需要同步恢复的残留缩放，以及过渡结束或取消时应复原的原始水平布局快照。</returns>
    internal (Color TargetModulate, Vector2? RestoreScale, CollapsibleLayoutSnapshot RestingLayout) BeginCollapsible(
        Color currentModulate,
        CollapsibleLayoutSnapshot currentLayout,
        Action<object>? cancelActive,
        Action? collapsibleHostCleanup = null)
    {
        RunAndClearCollapsibleHostCleanup();
        var (targetColor, restoreScale) = BeginCollapsible(currentModulate, cancelActive);
        var restingLayout = RestingCollapsibleLayout ?? currentLayout;
        RestingCollapsibleLayout = restingLayout;
        _collapsibleHostCleanup = collapsibleHostCleanup;
        return (targetColor, restoreScale, restingLayout);
    }

    /// <summary>
    ///     执行并清空已登记的折叠宿主清理回调（用于取消或替换未完成的折叠过渡时释放 <c>ClipContents</c>）。
    /// </summary>
    internal void RunAndClearCollapsibleHostCleanup()
    {
        var cleanup = _collapsibleHostCleanup;
        _collapsibleHostCleanup = null;
        cleanup?.Invoke();
    }

    /// <summary>
    ///     分配下一次动效追踪的单调递增代次编号，供完成回调以值类型代次校验避免闭包捕获补间对象。
    /// </summary>
    /// <returns>新的正整数代次编号。</returns>
    internal long NextGeneration()
    {
        return ++_generation;
    }

    /// <summary>
    ///     绑定当前启动的动效令牌并自动分配新代次编号。
    /// </summary>
    /// <param name="token">活动动效令牌。</param>
    internal void AttachActive(object token)
    {
        AttachActive(token, NextGeneration());
    }

    /// <summary>
    ///     使用指定代次编号绑定当前启动的动效令牌。
    /// </summary>
    /// <param name="token">活动动效令牌。</param>
    /// <param name="generation">由 <see cref="NextGeneration" /> 分配的代次编号。</param>
    internal void AttachActive(object token, long generation)
    {
        _activeToken = token ?? throw new ArgumentNullException(nameof(token));
        _activeGeneration = generation;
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
    ///     仅当指定代次编号仍匹配当前活动动效时清空状态，避免过期回调误清后续新动效的终态记录。
    /// </summary>
    /// <param name="generation">刚刚完成的动效代次编号。</param>
    internal void CompleteIfCurrent(long generation)
    {
        if (_activeToken is not null && _activeGeneration == generation)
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
        _activeGeneration = 0;
        _collapsibleHostCleanup = null;
        RestingModulate = null;
        RestingPosition = null;
        RestingScale = null;
        RestingCollapsibleLayout = null;
    }

    private void CancelActive(Action<object>? cancelActive)
    {
        var previous = _activeToken;
        _activeToken = null;
        _activeGeneration = 0;
        if (previous is not null)
        {
            cancelActive?.Invoke(previous);
        }
    }
}
