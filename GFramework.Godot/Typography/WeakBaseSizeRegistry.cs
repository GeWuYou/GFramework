// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;

namespace GFramework.Godot.Typography;

/// <summary>
///     纯托管弱引用基准字号注册表：
///     以 <see cref="ConditionalWeakTable{TKey, TValue}" /> 与 <see cref="WeakReference{T}" /> 记录每个控件的 1.0x 基准像素字号与上下限，
///     在全局缩放系数变化时自动重算并同步全部仍存活控件，同时惰性清理已被 GC 回收或已释放的控件句柄，彻底避免内存与原生对象泄漏。
/// </summary>
/// <typeparam name="TControl">控件引用类型。</typeparam>
internal sealed class WeakBaseSizeRegistry<TControl>
    where TControl : class
{
    private readonly Lock _gate = new();
    private ConditionalWeakTable<TControl, BaseSizeEntry> _entries = [];
    private readonly List<WeakReference<TControl>> _tracked = [];
    private float _scaleFactor = 1f;

    /// <summary>获取当前生效的全局文字缩放系数（始终为正有限浮点数）。</summary>
    public float ScaleFactor
    {
        get
        {
            lock (_gate)
            {
                return _scaleFactor;
            }
        }
    }

    /// <summary>获取当前仍存活的已追踪控件数量（查询前先裁剪已失效弱引用）。</summary>
    public int GetTrackedCount(Func<TControl, bool>? isAlive = null)
    {
        lock (_gate)
        {
            PruneDeadLocked(isAlive);
            return _tracked.Count;
        }
    }

    /// <summary>登记或更新指定控件的 1.0x 基准像素字号与钳制区间，并返回按当前缩放系数计算得到的目标像素字号。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">1.0x 基准像素字号（必须大于等于 1）。</param>
    /// <param name="minSize">允许的最小像素字号。</param>
    /// <param name="maxSize">允许的最大像素字号。</param>
    /// <param name="isAlive">可选存活判定谓词（用于在扩容或清理时移除已失效节点）。</param>
    /// <returns>按当前 <see cref="ScaleFactor" /> 缩放并钳制后的目标像素字号。</returns>
    public int RegisterAndResolve(
        TControl control,
        int baseFontSize,
        int minSize,
        int maxSize,
        Func<TControl, bool>? isAlive = null)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentOutOfRangeException.ThrowIfLessThan(baseFontSize, 1);

        lock (_gate)
        {
            if (!_entries.TryGetValue(control, out var entry))
            {
                entry = new BaseSizeEntry(baseFontSize, minSize, maxSize);
                _entries.Add(control, entry);
                _tracked.Add(new WeakReference<TControl>(control));
            }
            else
            {
                entry.BaseFontSize = baseFontSize;
                entry.MinSize = minSize;
                entry.MaxSize = maxSize;
            }

            if (_tracked.Count > 32 && (_tracked.Count & 31) == 0)
            {
                PruneDeadLocked(isAlive);
            }

            return GodotLocaleFontStack.ComputeScaledFontSize(baseFontSize, _scaleFactor, minSize, maxSize);
        }
    }

    /// <summary>尝试查询已登记控件的 1.0x 基准像素字号。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="baseFontSize">查找到的基准像素字号。</param>
    /// <returns>若控件当前已登记则返回 <see langword="true" />。</returns>
    public bool TryGetBaseSize(TControl control, out int baseFontSize)
    {
        ArgumentNullException.ThrowIfNull(control);
        lock (_gate)
        {
            if (_entries.TryGetValue(control, out var entry))
            {
                baseFontSize = entry.BaseFontSize;
                return true;
            }

            baseFontSize = 0;
            return false;
        }
    }

    /// <summary>显式注销指定控件的基准字号追踪。</summary>
    /// <param name="control">目标控件。</param>
    /// <returns>先前已登记并成功移除返回 <see langword="true" />。</returns>
    public bool Unregister(TControl control)
    {
        ArgumentNullException.ThrowIfNull(control);
        lock (_gate)
        {
            var removed = _entries.Remove(control);
            if (!removed)
            {
                return false;
            }

            for (var i = _tracked.Count - 1; i >= 0; i--)
            {
                if (!_tracked[i].TryGetTarget(out var target) || ReferenceEquals(target, control))
                {
                    _tracked.RemoveAt(i);
                }
            }

            return true;
        }
    }

    /// <summary>
    ///     更新全局缩放系数、自动清理失效或已释放弱引用，并在提供 <paramref name="applyFontSize" /> 时向每个仍存活控件同步最新字号。
    /// </summary>
    /// <param name="scaleFactor">新的全局缩放系数（非有限或非正值自动回退至 <c>1f</c>）。</param>
    /// <param name="isAlive">可选存活判定谓词。</param>
    /// <param name="applyFontSize">可选向存活控件写入最新像素字号的回调。</param>
    /// <returns>本次同步的存活控件数量。</returns>
    public int SetScaleFactor(
        float scaleFactor,
        Func<TControl, bool>? isAlive = null,
        Action<TControl, int>? applyFontSize = null)
    {
        var safeScale = float.IsFinite(scaleFactor) && scaleFactor > 0f ? scaleFactor : 1f;
        List<(TControl Control, int FontSize)>? targetsToApply = null;

        lock (_gate)
        {
            _scaleFactor = safeScale;
            for (var i = _tracked.Count - 1; i >= 0; i--)
            {
                if (!_tracked[i].TryGetTarget(out var control) ||
                    (isAlive is not null && !isAlive(control)) ||
                    !_entries.TryGetValue(control, out var entry))
                {
                    _tracked.RemoveAt(i);
                    continue;
                }

                if (applyFontSize is not null)
                {
                    var scaled = GodotLocaleFontStack.ComputeScaledFontSize(
                        entry.BaseFontSize,
                        safeScale,
                        entry.MinSize,
                        entry.MaxSize);
                    targetsToApply ??= [];
                    targetsToApply.Add((control, scaled));
                }
            }
        }

        if (targetsToApply is null || applyFontSize is null)
        {
            return 0;
        }

        for (var i = 0; i < targetsToApply.Count; i++)
        {
            var (control, fontSize) = targetsToApply[i];
            applyFontSize(control, fontSize);
        }

        return targetsToApply.Count;
    }

    /// <summary>检查指定控件当前绑定的设置资源实例是否已由本注册表隔离克隆并独占拥有。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="candidateSettings">当前控件上的设置资源对象。</param>
    /// <returns>若该实例即本注册表为该控件记录的独占副本则返回 <see langword="true" />。</returns>
    public bool IsOwnedSettings(TControl control, object candidateSettings)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(candidateSettings);
        lock (_gate)
        {
            return _entries.TryGetValue(control, out var entry) &&
                   entry.OwnedSettings is not null &&
                   entry.OwnedSettings.TryGetTarget(out var owned) &&
                   ReferenceEquals(owned, candidateSettings);
        }
    }

    /// <summary>记录指定控件经隔离克隆后独占拥有的设置资源副本（弱引用持有，不阻止回收）。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="ownedSettings">隔离克隆后的独占设置资源对象。</param>
    public void SetOwnedSettings(TControl control, object ownedSettings)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(ownedSettings);
        lock (_gate)
        {
            if (_entries.TryGetValue(control, out var entry))
            {
                entry.OwnedSettings = new WeakReference<object>(ownedSettings);
            }
        }
    }

    /// <summary>清空全部弱引用追踪条目并将全局缩放系数复位为 <c>1.0</c>。</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _tracked.Clear();
            _entries = [];
            _scaleFactor = 1f;
        }
    }

    private void PruneDeadLocked(Func<TControl, bool>? isAlive)
    {
        for (var i = _tracked.Count - 1; i >= 0; i--)
        {
            if (!_tracked[i].TryGetTarget(out var target) ||
                (isAlive is not null && !isAlive(target)) ||
                !_entries.TryGetValue(target, out _))
            {
                _tracked.RemoveAt(i);
            }
        }
    }

    private sealed class BaseSizeEntry(int baseFontSize, int minSize, int maxSize)
    {
        public int BaseFontSize { get; set; } = baseFontSize;

        public int MinSize { get; set; } = minSize;

        public int MaxSize { get; set; } = maxSize;

        public WeakReference<object>? OwnedSettings
        {
            get;
            set;
        }
    }
}
