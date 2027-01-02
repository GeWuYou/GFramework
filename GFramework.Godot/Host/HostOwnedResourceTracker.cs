// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;

namespace GFramework.Godot.Host;

/// <summary>
///     追踪宿主拥有的托管资源与原生节点，并在宿主机退出树或优雅停机时按登记逆序执行幂等清理（纯托管可测试辅助）。
/// </summary>
internal sealed class HostOwnedResourceTracker
{
    private readonly Lock _gate = new();
    private readonly List<OwnedEntry> _entries = [];
    private readonly HashSet<object> _registeredTargets = new(ReferenceEqualityComparer.Instance);
    private bool _released;

    /// <summary>获取当前已登记且尚未释放的资源数量。</summary>
    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>获取追踪器是否已完成统一释放。</summary>
    public bool IsReleased
    {
        get
        {
            lock (_gate)
            {
                return _released;
            }
        }
    }

    /// <summary>
    ///     登记一个受宿主生命周期管理的资源对象及其释放回调；同一引用重复登记会被幂等忽略。
    ///     若宿主已完成停机清理，则立即执行释放以避免晚到注册泄漏。
    /// </summary>
    /// <typeparam name="T">资源类型。</typeparam>
    /// <param name="target">受管资源实例。</param>
    /// <param name="release">用于释放该资源的委托。</param>
    /// <param name="onError">可选的释放异常观察回调。</param>
    /// <returns>原样返回 <paramref name="target" /> 以便链式赋值。</returns>
    public T Register<T>(T target, Action<T> release, Action<Exception>? onError = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(release);

        var releaseImmediately = false;
        object identity = target;
        lock (_gate)
        {
            if (_released)
            {
                releaseImmediately = true;
            }
            else if (_registeredTargets.Add(identity))
            {
                _entries.Add(new OwnedEntry(identity, () => release(target)));
            }
        }

        if (releaseImmediately)
        {
            InvokeSafely(() => release(target), onError);
        }

        return target;
    }

    /// <summary>
    ///     按登记逆序幂等释放所有已登记资源；单个资源释放异常会被隔离，保证其余资源全部完成清理。
    /// </summary>
    /// <param name="onError">可选的单条清理异常观察回调。</param>
    /// <returns>本次调用实际执行释放的资源条目数量。</returns>
    public int ReleaseAll(Action<Exception>? onError = null)
    {
        OwnedEntry[] snapshot;
        lock (_gate)
        {
            if (_released)
            {
                return 0;
            }

            _released = true;
            if (_entries.Count == 0)
            {
                return 0;
            }

            snapshot = [.. _entries];
            _entries.Clear();
            _registeredTargets.Clear();
        }

        for (var i = snapshot.Length - 1; i >= 0; i--)
        {
            InvokeSafely(snapshot[i].Release, onError);
        }

        return snapshot.Length;
    }

    private static void InvokeSafely(Action release, Action<Exception>? onError)
    {
        try
        {
            release();
        }
        catch (Exception ex)
        {
            if (onError is not null)
            {
                try
                {
                    onError(ex);
                }
                catch (Exception)
                {
                    // 隔离错误回调自身异常，避免中断后续资源清理。
                }
            }
        }
    }

    private readonly record struct OwnedEntry(object Target, Action Release);

    private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
    {
        public static readonly ReferenceEqualityComparer Instance = new();

        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
