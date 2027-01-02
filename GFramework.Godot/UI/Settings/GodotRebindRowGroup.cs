// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     同组改键行（<see cref="GodotRebindRow" /> 或底层 <see cref="RebindRowController" />）的互斥监听协调器：
///     当组内任意一行进入监听输入态时自动取消同组其他正在监听的行，并提供一键取消全组监听与安全退订清理，
///     消除各业务设置页重复手写遍历取消监听的样板代码。
/// </summary>
public sealed class GodotRebindRowGroup : IDisposable
{
    private const int MaxConvergenceIterations = 32;

    private readonly List<GroupEntry> _entries = [];
    private RebindRowController? _pendingWinner;
    private bool _reconciling;
    private bool _disposed;

    /// <summary>获取当前受协调的改键行数量。</summary>
    public int Count => _entries.Count;

    /// <summary>获取组内当前是否存在任意处于监听输入态的行。</summary>
    public bool IsAnyListening
    {
        get
        {
            PruneDeadEntries();
            return CountListeningEntries() > 0;
        }
    }

    /// <summary>将 <see cref="GodotRebindRow" /> 加入当前互斥监听组。</summary>
    /// <param name="row">要加入协调组的改键行控件。</param>
    /// <returns>首次成功加入返回 <see langword="true" />；重复加入或协调组已释放返回 <see langword="false" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Wraps live GodotRebindRow Control nodes.")]
    public bool Add(GodotRebindRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return AddCore(row.Controller, () => GodotObject.IsInstanceValid(row));
    }

    /// <summary>将纯托管 <see cref="RebindRowController" /> 加入当前互斥监听组（适用于无头测试或自定义控件）。</summary>
    /// <param name="controller">要加入协调组的改键行控制器。</param>
    /// <returns>首次成功加入返回 <see langword="true" />；重复加入或协调组已释放返回 <see langword="false" />。</returns>
    public bool Add(RebindRowController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        return AddCore(controller, isAlive: null);
    }

    /// <summary>从当前互斥监听组移除指定 <see cref="GodotRebindRow" /> 并解除状态监听。</summary>
    /// <param name="row">要移除的改键行控件。</param>
    /// <returns>找到并成功移除返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Wraps live GodotRebindRow Control nodes.")]
    public bool Remove(GodotRebindRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return Remove(row.Controller);
    }

    /// <summary>从当前互斥监听组移除指定 <see cref="RebindRowController" /> 并解除状态监听。</summary>
    /// <param name="controller">要移除的改键行控制器。</param>
    /// <returns>找到并成功移除返回 <see langword="true" />。</returns>
    public bool Remove(RebindRowController controller)
    {
        ArgumentNullException.ThrowIfNull(controller);
        for (var i = 0; i < _entries.Count; i++)
        {
            if (ReferenceEquals(_entries[i].Controller, controller))
            {
                DetachAt(i);
                return true;
            }
        }

        return false;
    }

    /// <summary>取消组内所有当前处于监听输入态的改键行（含有限轮次重入收敛防护）。</summary>
    /// <returns>若至少取消了一行监听态则返回 <see langword="true" />；无监听行时返回 <see langword="false" />。</returns>
    public bool CancelAllListening()
    {
        if (_reconciling)
        {
            _pendingWinner = null;
            return CancelAllSinglePass();
        }

        _reconciling = true;
        var cancelledAny = false;
        try
        {
            for (var pass = 0; pass < MaxConvergenceIterations; pass++)
            {
                _pendingWinner = null;
                if (!CancelAllSinglePass())
                {
                    break;
                }

                cancelledAny = true;
            }
        }
        finally
        {
            _pendingWinner = null;
            _reconciling = false;
        }

        return cancelledAny;
    }

    /// <summary>解绑全部已登记改键行的事件订阅并清空协调组。</summary>
    public void Clear()
    {
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            DetachAt(i);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Clear();
    }

    private bool AddCore(RebindRowController controller, Func<bool>? isAlive)
    {
        if (_disposed)
        {
            return false;
        }

        PruneDeadEntries();
        for (var i = 0; i < _entries.Count; i++)
        {
            if (ReferenceEquals(_entries[i].Controller, controller))
            {
                return false;
            }
        }

        void OnStateChanged(object? sender, EventArgs e)
        {
            if (_disposed || !controller.IsListening)
            {
                return;
            }

            if (_reconciling)
            {
                _pendingWinner = controller;
                return;
            }

            ReconcileExclusiveListening(controller);
        }

        EventHandler handler = OnStateChanged;
        controller.StateChanged += handler;
        _entries.Add(new GroupEntry(controller, handler, isAlive));

        if (controller.IsListening)
        {
            if (_reconciling)
            {
                _pendingWinner = controller;
            }
            else
            {
                ReconcileExclusiveListening(controller);
            }
        }

        return true;
    }

    private void ReconcileExclusiveListening(RebindRowController? preferredWinner)
    {
        _reconciling = true;
        var winner = preferredWinner;
        try
        {
            for (var pass = 0; pass < MaxConvergenceIterations; pass++)
            {
                PruneDeadEntries();
                _pendingWinner = null;
                var cancelledInPass = CancelNonWinnerRows(ref winner);
                if (_pendingWinner is not null)
                {
                    winner = _pendingWinner;
                    continue;
                }

                if (!cancelledInPass && CountListeningEntries() <= 1)
                {
                    break;
                }
            }
        }
        finally
        {
            _pendingWinner = null;
            _reconciling = false;
        }
    }

    private bool CancelNonWinnerRows(ref RebindRowController? winner)
    {
        var cancelledInPass = false;
        var snapshot = _entries.ToArray();
        for (var i = 0; i < snapshot.Length; i++)
        {
            var entry = snapshot[i];
            if (ReferenceEquals(entry.Controller, winner) || (entry.IsAlive is not null && !entry.IsAlive()))
            {
                continue;
            }

            if (!entry.Controller.IsListening)
            {
                continue;
            }

            entry.Controller.Cancel();
            cancelledInPass = true;
            if (_pendingWinner is not null)
            {
                winner = _pendingWinner;
                return true;
            }
        }

        return cancelledInPass;
    }

    private bool CancelAllSinglePass()
    {
        PruneDeadEntries();
        var cancelledAny = false;
        var snapshot = _entries.ToArray();
        for (var i = 0; i < snapshot.Length; i++)
        {
            var entry = snapshot[i];
            if (entry.IsAlive is not null && !entry.IsAlive())
            {
                continue;
            }

            if (entry.Controller.IsListening)
            {
                entry.Controller.Cancel();
                cancelledAny = true;
            }
        }

        return cancelledAny;
    }

    private int CountListeningEntries()
    {
        var count = 0;
        for (var i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if ((entry.IsAlive is null || entry.IsAlive()) && entry.Controller.IsListening)
            {
                count++;
            }
        }

        return count;
    }

    private void PruneDeadEntries()
    {
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            if (entry.IsAlive is not null && !entry.IsAlive())
            {
                DetachAt(i);
            }
        }
    }

    private void DetachAt(int index)
    {
        var entry = _entries[index];
        entry.Controller.StateChanged -= entry.Handler;
        _entries.RemoveAt(index);
    }

    private sealed record GroupEntry(
        RebindRowController Controller,
        EventHandler Handler,
        Func<bool>? IsAlive);
}
