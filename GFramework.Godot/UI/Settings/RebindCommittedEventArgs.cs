// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     当交互式改键行成功提交键位变更时传递的事件参数。
/// </summary>
public sealed class RebindCommittedEventArgs : EventArgs
{
    /// <summary>初始化键位提交事件参数。</summary>
    /// <param name="result">结构化重绑结果。</param>
    public RebindCommittedEventArgs(InputRebindResult result)
    {
        Result = result ?? throw new ArgumentNullException(nameof(result));
    }

    /// <summary>获取本次提交的重绑结果。</summary>
    public InputRebindResult Result
    {
        get;
    }
}
