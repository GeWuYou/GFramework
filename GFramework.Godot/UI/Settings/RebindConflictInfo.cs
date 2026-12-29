// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     描述一次待确认的键位冲突详情。
/// </summary>
/// <param name="TargetAction">当前正在改键的动作名称。</param>
/// <param name="ConflictingAction">当前占用该键位的另一动作名称。</param>
/// <param name="ProposedBinding">用户新按下的输入绑定。</param>
public sealed record RebindConflictInfo(
    string TargetAction,
    string ConflictingAction,
    InputBindingDescriptor ProposedBinding);
