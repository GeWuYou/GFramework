// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.UI;

/// <summary>
///     可选视图契约：由原生视图租约实现，用于在挂载前接收经 <see cref="UiOpenOptions" /> 或弹性呈现合并后的生效路由策略。
/// </summary>
public interface IUiOptionsAwareView
{
    /// <summary>在视图挂载到宿主前写入本次打开实例的生效策略。</summary>
    /// <param name="options">合并覆盖后的生效策略。</param>
    void ApplyEffectiveOptions(UiRouteOptions options);
}
