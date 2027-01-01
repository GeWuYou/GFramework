// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     零分配 HUD 脏值槽位分组协调器：通过轻量整型代数计数器统一管理多个 <see cref="UiDirtySlot{T}" />，
///     在语言切换、字号缩放或整页重置时一次调用 <see cref="InvalidateAll" /> 即可使所有槽位在下一帧自动重绘，
///     无需维护委托列表、闭包或手工逐个清零缓存字段。
/// </summary>
public sealed class UiDirtyGroup
{
    private int _generation = 1;

    /// <summary>获取当前脏值组代数（每次调用 <see cref="InvalidateAll" /> 单调递增）。</summary>
    public int Generation => _generation;

    /// <summary>使本组下所有 <see cref="UiDirtySlot{T}" /> 失效，强制下次 <c>Update</c> 视为脏并重新渲染。</summary>
    public void InvalidateAll()
    {
        unchecked
        {
            _generation++;
            if (_generation == 0)
            {
                _generation = 1;
            }
        }
    }

    /// <summary>创建一个绑定到本组的零分配值类型脏值槽位。</summary>
    /// <typeparam name="T">缓存值类型（推荐使用标量或值元组，如 <c>(int Day, int Hour)</c>）。</typeparam>
    /// <param name="comparer">可选自定义相等比较器。</param>
    /// <returns>绑定至当前组的 <see cref="UiDirtySlot{T}" />。</returns>
    public UiDirtySlot<T> CreateSlot<T>(IEqualityComparer<T>? comparer = null) => new(this, comparer);
}
