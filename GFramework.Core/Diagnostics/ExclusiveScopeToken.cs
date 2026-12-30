// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Diagnostics;

/// <summary>
///     零托管堆分配的独占耗时作用域值类型令牌，与 <see cref="ExclusiveScopeTracker" /> 配合在 <see langword="using" /> 块退出时自动扣除子作用域耗时并提交统计。
/// </summary>
public readonly struct ExclusiveScopeToken : IDisposable
{
    private readonly ExclusiveScopeTracker? _tracker;
    private readonly int _slotIndex;
    private readonly int _stackIndex;
    private readonly long _startTimestamp;

    /// <summary>初始化独占耗时作用域令牌。</summary>
    /// <param name="tracker">所属追踪器实例。</param>
    /// <param name="slotIndex">预分配的作用域槽位索引。</param>
    /// <param name="stackIndex">作用域在嵌套栈中的层级索引。</param>
    /// <param name="startTimestamp">进入作用域时采集的高精度计时器刻度。</param>
    internal ExclusiveScopeToken(
        ExclusiveScopeTracker tracker,
        int slotIndex,
        int stackIndex,
        long startTimestamp)
    {
        _tracker = tracker;
        _slotIndex = slotIndex;
        _stackIndex = stackIndex;
        _startTimestamp = startTimestamp;
    }

    /// <summary>获取无操作空令牌。</summary>
    public static ExclusiveScopeToken Empty => default;

    /// <summary>获取该令牌是否关联了有效活跃作用域。</summary>
    public bool IsActive => _tracker is not null;

    /// <summary>结束作用域并将包容与独占耗时刻度提交至所属 <see cref="ExclusiveScopeTracker" />。</summary>
    public void Dispose()
    {
        _tracker?.EndScope(_slotIndex, _stackIndex, _startTimestamp);
    }
}
