// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Text;

/// <summary>
///     逐字揭示新增可见字符时的事件参数。
/// </summary>
/// <remarks>初始化新增字符揭示事件参数。</remarks>
/// <param name="revealedCount">本帧新增揭示的字符数。</param>
public sealed class TypewriterCharactersRevealedEventArgs(int revealedCount) : EventArgs
{

    /// <summary>获取本帧新增揭示的字符数。</summary>
    public int RevealedCount
    {
        get;
    } = revealedCount;
}
