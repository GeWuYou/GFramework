// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;

namespace GFramework.Godot.UI;

/// <summary>
///     描述压入 <see cref="UiModalStackCoordinator" /> 的单个局内或本地模态条目契约（纯托管无头模型）。
/// </summary>
/// <param name="ModalId">唯一模态标识。</param>
/// <param name="OnDismiss">请求关闭该模态时执行的动作。</param>
/// <param name="DismissOnCancel">是否允许 <c>ui_cancel</c> / <c>Esc</c> 关闭该模态（默认 <see langword="true" />）。</param>
/// <param name="BeforeCancel">可选取消前置拦截钩子；返回 <see langword="true" /> 表示已消费本次取消（例如先关闭子菜单或取消蓝图放置），不再关闭模态。</param>
/// <param name="PauseGroup">可选需要随模态生命周期自动持有的暂停分组。</param>
public sealed record UiModalEntry(
    string ModalId,
    Action OnDismiss,
    bool DismissOnCancel = true,
    Func<bool>? BeforeCancel = null,
    PauseGroup? PauseGroup = null);
