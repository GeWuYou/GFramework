// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     当交互式改键行成功提交键位变更时传递的事件参数。
/// </summary>
/// <remarks>初始化键位提交事件参数。</remarks>
/// <param name="result">结构化重绑结果。</param>
public sealed class RebindCommittedEventArgs(InputRebindResult result) : EventArgs
{

    /// <summary>获取本次提交的重绑结果。</summary>
    public InputRebindResult Result
    {
        get;
    } = result ?? throw new ArgumentNullException(nameof(result));
}
