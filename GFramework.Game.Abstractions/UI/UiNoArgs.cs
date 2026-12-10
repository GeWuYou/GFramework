// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.UI;

/// <summary>
///     表示无参 UI 路由与对话框路由的空参数标记值类型，替代调用方手写的哑元类型（如 <see cref="int" />）。
/// </summary>
public readonly record struct UiNoArgs
{
    /// <summary>
    ///     获取无参路由使用的默认空参数实例。
    /// </summary>
    public static UiNoArgs Value => default;
}
