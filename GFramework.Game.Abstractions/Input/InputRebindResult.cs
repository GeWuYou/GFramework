// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Input;

/// <summary>
///     描述一次主绑定重绑尝试的结构化结果，便于设置界面提示冲突互换或拒绝原因。
/// </summary>
/// <param name="Changed">是否实际修改了绑定状态。</param>
/// <param name="ActionName">目标逻辑动作名称。</param>
/// <param name="SwappedActionName">
///     当发生冲突并完成互换时为被交换的动作名称；当 <c>swapIfTaken</c> 为 <see langword="false" /> 而被占用拒绝时为占用该绑定的动作名称；否则为 <see langword="null" />。
/// </param>
/// <param name="PreviousBinding">操作前目标动作的主绑定（若不存在则为 <see langword="null" />）。</param>
/// <param name="NewBinding">请求设置的新主绑定。</param>
public sealed record InputRebindResult(
    bool Changed,
    string ActionName,
    string? SwappedActionName,
    InputBindingDescriptor? PreviousBinding,
    InputBindingDescriptor NewBinding);
