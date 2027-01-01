// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     面向高频快照推送 HUD 的零分配值类型脏值槽位：
///     仅当新值相对上次缓存值发生变化或所属 <see cref="UiDirtyGroup" /> 已整体失效时返回 <see langword="true" />，
///     避免未变化帧反复格式化字符串与触发布局重排（满足 <c>GF_Godot_004</c> 热路径零分配纪律）。
/// </summary>
/// <typeparam name="T">缓存值类型。</typeparam>
[StructLayout(LayoutKind.Auto)]
public struct UiDirtySlot<T>
{
    private readonly UiDirtyGroup? _group;
    private readonly IEqualityComparer<T>? _comparer;
    private int _seenGeneration;
    private bool _hasValue;
    private T _value;

    /// <summary>初始化一个绑定到指定 <see cref="UiDirtyGroup" /> 的脏值槽位。</summary>
    /// <param name="group">可选所属脏值组。</param>
    /// <param name="comparer">可选值相等比较器。</param>
    public UiDirtySlot(UiDirtyGroup? group = null, IEqualityComparer<T>? comparer = null)
    {
        _group = group;
        _comparer = comparer;
        _seenGeneration = 0;
        _hasValue = false;
        _value = default!;
    }

    /// <summary>获取当前是否已写入过有效快照值且未被所属组失效。</summary>
    public readonly bool HasValue => _hasValue && (_group is null || _seenGeneration == _group.Generation);

    /// <summary>获取最近一次提交的快照值。</summary>
    public readonly T Value => _value;

    /// <summary>
    ///     以新值 <paramref name="next" /> 比较并更新槽位；若值发生变化、首次写入或所属组已失效则更新缓存并返回 <see langword="true" />。
    /// </summary>
    /// <param name="next">最新快照值。</param>
    /// <returns>需要刷新 UI 时返回 <see langword="true" />；未变化时返回 <see langword="false" />。</returns>
    public bool Update(T next)
    {
        var currentGen = _group?.Generation ?? 0;
        if (_hasValue &&
            (_group is null || _seenGeneration == currentGen) &&
            (_comparer ?? EqualityComparer<T>.Default).Equals(_value, next))
        {
            return false;
        }

        _value = next;
        _hasValue = true;
        _seenGeneration = currentGen;
        return true;
    }

    /// <summary>仅使当前槽位失效，强制下一次 <see cref="Update(T)" /> 返回 <see langword="true" />。</summary>
    public void Invalidate()
    {
        _hasValue = false;
        _seenGeneration = 0;
    }
}
