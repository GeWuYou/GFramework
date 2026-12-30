// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Godot.Input;

/// <summary>
///     配置 <see cref="ScopedInputBindingsApplicator" /> 的作用域白名单与受保护内置动作策略，
///     防止游戏级键位合并、覆盖导入或重置操作误覆盖 <c>ui_accept</c> 等引擎内置 UI 动作。
/// </summary>
public sealed record ScopedInputBindingsApplicatorOptions
{
    /// <summary>
    ///     获取或设置默认受保护的动作名称前缀（默认包含 <c>"ui_"</c>，保护 <c>ui_accept</c>、<c>ui_cancel</c> 等内置动作）。
    /// </summary>
    public IReadOnlyCollection<string> ProtectedActionPrefixes { get; init; } = ["ui_"];

    /// <summary>
    ///     获取或设置显式受保护的完整动作名称集合（优先级高于 <see cref="AllowedActions" />）。
    /// </summary>
    public IReadOnlyCollection<string>? ProtectedActions
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置允许写入与重置的游戏动作白名单；为 <see langword="null" /> 或空集合时表示除受保护动作外的全部动作均允许。
    /// </summary>
    public IReadOnlyCollection<string>? AllowedActions
    {
        get;
        init;
    }
}
