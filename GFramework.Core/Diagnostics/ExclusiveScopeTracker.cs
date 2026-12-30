// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     单线程热路径零稳态分配独占耗时作用域追踪器：
///     预分配固定槽位与嵌套栈，使用值类型 <see cref="ExclusiveScopeToken" /> 精确扣除嵌套子作用域耗时，
///     支持在卡顿帧即时提取前 K 个独占耗时最高的阶段（零托管堆分配）。
/// </summary>
public sealed class ExclusiveScopeTracker
{
    private const int DefaultInitialSlotCapacity = 32;
    private const int DefaultMaxDepth = 32;
    private static readonly double TicksToMs = 1000.0 / Stopwatch.Frequency;

    private readonly Dictionary<string, int> _slotIndexByName = new(StringComparer.Ordinal);
    private readonly StackFrame[] _stack;
    private readonly Func<long> _timestampProvider;
    private ScopeSlot[] _slots;
    private int _slotCount;
    private int _depth;

    /// <summary>
    ///     初始化零分配独占耗时作用域追踪器。
    /// </summary>
    /// <param name="initialSlotCapacity">预分配作用域槽位数量（默认 <c>32</c>）。</param>
    /// <param name="maxNestingDepth">允许的最大作用域嵌套深度（默认 <c>32</c>）。</param>
    /// <param name="timestampProvider">可选自定义高精度计时器刻度提供器（便于确定性单元测试）；为空时使用 <see cref="Stopwatch.GetTimestamp" />。</param>
    public ExclusiveScopeTracker(
        int initialSlotCapacity = DefaultInitialSlotCapacity,
        int maxNestingDepth = DefaultMaxDepth,
        Func<long>? timestampProvider = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(initialSlotCapacity, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxNestingDepth, 1);
        _slots = new ScopeSlot[initialSlotCapacity];
        _stack = new StackFrame[maxNestingDepth];
        _timestampProvider = timestampProvider ?? Stopwatch.GetTimestamp;
    }

    /// <summary>获取或设置是否启用作用域计时（默认开启；关闭时 <see cref="BeginScope" /> 返回空令牌）。</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>获取当前已注册的唯一作用域槽位数。</summary>
    public int RegisteredScopeCount => _slotCount;

    /// <summary>获取当前活跃嵌套深度。</summary>
    public int CurrentDepth => _depth;

    /// <summary>
    ///     开启一个零稳态分配的独占耗时作用域（名称首次注册后稳态调用 0 字节堆分配）。
    /// </summary>
    /// <param name="scopeName">非空作用域标识名称。</param>
    /// <returns>配合 <see langword="using" /> 使用的值类型作用域令牌。</returns>
    public ExclusiveScopeToken BeginScope(string scopeName)
    {
        if (!IsEnabled || string.IsNullOrEmpty(scopeName) || _depth >= _stack.Length)
        {
            return ExclusiveScopeToken.Empty;
        }

        if (!_slotIndexByName.TryGetValue(scopeName, out var slotIndex))
        {
            slotIndex = RegisterSlot(scopeName);
        }

        var now = _timestampProvider();
        var stackIndex = _depth++;
        _stack[stackIndex] = new StackFrame
        {
            SlotIndex = slotIndex,
            StartTimestamp = now,
            ChildTicks = 0L,
        };
        return new ExclusiveScopeToken(this, slotIndex, stackIndex, now);
    }

    /// <summary>
    ///     清空本帧全部作用域的当帧累计耗时与未释放残留栈帧，开启新一帧的零分配采样。
    /// </summary>
    public void BeginFrame()
    {
        _depth = 0;
        for (var i = 0; i < _slotCount; i++)
        {
            _slots[i].InclusiveTicks = 0L;
            _slots[i].ExclusiveTicks = 0L;
            _slots[i].HitCount = 0;
        }
    }

    /// <summary>
    ///     按独占耗时从高到低将本帧前 <c>destination.Length</c> 个活跃作用域无分配写入目标切片。
    /// </summary>
    /// <param name="destination">调用方预分配的目标缓冲区切片。</param>
    /// <returns>实际写入的活跃作用域数量。</returns>
    public int CopyTopExclusiveScopes(Span<ExclusiveScopeFrameSample> destination)
    {
        if (destination.Length == 0 || _slotCount == 0)
        {
            return 0;
        }

        var written = 0;
        for (var i = 0; i < _slotCount; i++)
        {
            ref readonly var slot = ref _slots[i];
            if (slot.HitCount <= 0)
            {
                continue;
            }

            var sample = new ExclusiveScopeFrameSample(
                slot.Name,
                slot.InclusiveTicks * TicksToMs,
                slot.ExclusiveTicks * TicksToMs,
                slot.HitCount);
            InsertDescending(destination, ref written, sample);
        }

        return written;
    }

    /// <summary>
    ///     尝试读取指定作用域在当前帧内的包容与独占耗时统计。
    /// </summary>
    /// <param name="scopeName">作用域名称。</param>
    /// <param name="sample">命中且本帧存在采样时输出统计结果。</param>
    /// <returns>命中且本帧存在采样返回 <see langword="true" />。</returns>
    public bool TryGetFrameSample(string scopeName, out ExclusiveScopeFrameSample sample)
    {
        if (!string.IsNullOrEmpty(scopeName) &&
            _slotIndexByName.TryGetValue(scopeName, out var idx) &&
            _slots[idx].HitCount > 0)
        {
            ref readonly var slot = ref _slots[idx];
            sample = new ExclusiveScopeFrameSample(
                slot.Name,
                slot.InclusiveTicks * TicksToMs,
                slot.ExclusiveTicks * TicksToMs,
                slot.HitCount);
            return true;
        }

        sample = default;
        return false;
    }

    internal void EndScope(int slotIndex, int expectedStackIndex, long startTimestamp)
    {
        var elapsed = Math.Max(0L, _timestampProvider() - startTimestamp);
        var matchIndex = FindMatchingStackFrame(slotIndex, expectedStackIndex, startTimestamp);
        if (matchIndex < 0)
        {
            return;
        }

        var childTicks = _stack[matchIndex].ChildTicks;
        var exclusive = Math.Max(0L, elapsed - childTicks);

        // 仅弹除匹配帧并前移上方活跃帧，确保乱序或遗漏释放内层作用域时不破坏父级统计。
        var tail = _depth - 1 - matchIndex;
        if (tail > 0)
        {
            Array.Copy(_stack, matchIndex + 1, _stack, matchIndex, tail);
        }

        _depth--;
        _stack[_depth] = default;

        if (matchIndex > 0)
        {
            _stack[matchIndex - 1].ChildTicks += elapsed;
        }

        if ((uint)slotIndex < (uint)_slotCount)
        {
            _slots[slotIndex].InclusiveTicks += elapsed;
            _slots[slotIndex].ExclusiveTicks += exclusive;
            _slots[slotIndex].HitCount++;
        }
    }

    private int FindMatchingStackFrame(int slotIndex, int expectedStackIndex, long startTimestamp)
    {
        if (expectedStackIndex >= 0 &&
            expectedStackIndex < _depth &&
            _stack[expectedStackIndex].SlotIndex == slotIndex &&
            _stack[expectedStackIndex].StartTimestamp == startTimestamp)
        {
            return expectedStackIndex;
        }

        for (var i = _depth - 1; i >= 0; i--)
        {
            if (_stack[i].SlotIndex == slotIndex && _stack[i].StartTimestamp == startTimestamp)
            {
                return i;
            }
        }

        return -1;
    }

    private int RegisterSlot(string scopeName)
    {
        if (_slotCount >= _slots.Length)
        {
            Array.Resize(ref _slots, _slots.Length * 2);
        }

        var idx = _slotCount++;
        _slots[idx].Name = scopeName;
        _slotIndexByName[scopeName] = idx;
        return idx;
    }

    private static void InsertDescending(
        Span<ExclusiveScopeFrameSample> destination,
        ref int written,
        ExclusiveScopeFrameSample sample)
    {
        var insertAt = written;
        while (insertAt > 0 && sample.ExclusiveMs > destination[insertAt - 1].ExclusiveMs)
        {
            insertAt--;
        }

        if (insertAt >= destination.Length)
        {
            return;
        }

        var end = Math.Min(written, destination.Length - 1);
        for (var j = end; j > insertAt; j--)
        {
            destination[j] = destination[j - 1];
        }

        destination[insertAt] = sample;
        if (written < destination.Length)
        {
            written++;
        }
    }

    [StructLayout(LayoutKind.Auto)]
    private struct StackFrame
    {
        public int SlotIndex;
        public long StartTimestamp;
        public long ChildTicks;
    }

    [StructLayout(LayoutKind.Auto)]
    private struct ScopeSlot
    {
        public string Name;
        public long InclusiveTicks;
        public long ExclusiveTicks;
        public int HitCount;
    }
}
