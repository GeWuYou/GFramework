// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     <see cref="GodotSettingsShell" /> 的纯 C# 场景树挂载/卸载状态机：
///     确保首次进入场景树时在 <c>_Ready</c> 延迟构建节点并绑定事件，
///     在 <c>_ExitTree</c> 完整解绑信号与取消生命周期令牌，并在节点被移除后再次通过 <c>_EnterTree</c>
///     重新挂载时自动重建令牌、幂等重新绑定信号并刷新界面状态（无需再次触发 <c>_Ready</c>）。
/// </summary>
internal sealed class SettingsShellTreeLifecycle(
    Action buildVisualTree,
    Action wireSignalsAndEvents,
    Action unwireSignalsAndEvents,
    Action syncVisualState,
    Action? disposeController = null)
{
    private CancellationTokenSource? _lifetimeCts;
    private bool _treeBuilt;
    private bool _wired;
    private bool _permanentlyDisposed;

    /// <summary>获取节点视觉树是否已构建完成。</summary>
    internal bool IsTreeBuilt => _treeBuilt;

    /// <summary>获取当前信号与控制器事件是否处于已绑定状态。</summary>
    internal bool IsWired => _wired;

    /// <summary>获取节点是否已进入永久销毁状态（<c>NotificationPredelete</c> 或 <c>Dispose</c>）。</summary>
    internal bool IsPermanentlyDisposed => _permanentlyDisposed;

    /// <summary>获取当前活动挂载周期的取消令牌；未挂载时返回 <see cref="CancellationToken.None" />。</summary>
    internal CancellationToken LifetimeToken => _lifetimeCts?.Token ?? CancellationToken.None;

    /// <summary>响应 Godot <c>_EnterTree</c>：若节点树曾构建完毕（移除后重入）且尚未永久销毁，立即重建令牌并重连事件。</summary>
    internal void OnEnterTree()
    {
        if (!_treeBuilt || _permanentlyDisposed)
        {
            return;
        }

        AttachToSceneTree();
    }

    /// <summary>响应 Godot <c>_Ready</c>：首次挂载时构建节点树并完成信号绑定与初始状态同步。</summary>
    internal void OnReady()
    {
        if (_permanentlyDisposed)
        {
            return;
        }

        if (!_treeBuilt)
        {
            buildVisualTree();
            _treeBuilt = true;
        }

        AttachToSceneTree();
    }

    /// <summary>响应 Godot <c>_ExitTree</c>：解绑全部信号并取消释放当前挂载周期的令牌源（保留控制器以支持重新挂载）。</summary>
    internal void OnExitTree()
    {
        if (_wired)
        {
            _wired = false;
            unwireSignalsAndEvents();
        }

        if (_lifetimeCts is not null)
        {
            _lifetimeCts.Cancel();
            _lifetimeCts.Dispose();
            _lifetimeCts = null;
        }
    }

    /// <summary>
    ///     响应 Godot 永久销毁（<c>NotificationPredelete</c> / <c>Dispose</c>）：
    ///     执行退出场景树清理并幂等释放内部控制器与共享草稿订阅，防止永久释放后的事件泄漏。
    /// </summary>
    internal void OnPermanentDestroy()
    {
        OnExitTree();
        if (_permanentlyDisposed)
        {
            return;
        }

        _permanentlyDisposed = true;
        disposeController?.Invoke();
    }

    private void AttachToSceneTree()
    {
        _lifetimeCts ??= new CancellationTokenSource();

        if (!_wired)
        {
            _wired = true;
            wireSignalsAndEvents();
        }

        syncVisualState();
    }
}
