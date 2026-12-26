// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Input;

/// <summary>
///     配置输入重绑作用域与保留键过滤策略，避免误修改或误交换引擎内置动作与保留快捷键。
/// </summary>
public sealed class InputRebindOptions
{
    /// <summary>重绑和应用覆盖时仅保留一个主绑定。默认保留次绑定；不修改原始快照或未参与的动作。</summary>
    public bool SingleBindingPerAction
    {
        get; init;
    }

    /// <summary>
    ///     获取允许被重绑、参与冲突互换以及导出/应用差量覆盖的动作白名单。
    ///     为 <see langword="null" /> 时表示存储中的所有动作均可参与重绑。
    /// </summary>
    public IReadOnlyCollection<string>? AllowedActions
    {
        get;
        init;
    }

    /// <summary>
    ///     获取用于判定绑定是否属于保留键（如 Escape 或单独修饰键）的谓词。
    ///     当谓词返回 <see langword="true" /> 时，重绑与差量导入将拒绝该绑定且不修改当前状态。
    /// </summary>
    public Func<InputBindingDescriptor, bool>? IsReserved
    {
        get;
        init;
    }

    /// <summary>
    ///     获取静态禁止重绑或覆盖的保留按键绑定集合（如系统返回键或调试热键）。
    ///     与 <see cref="IsReserved" /> 共同生效，命中任一条件即拒绝修改。
    /// </summary>
    public IReadOnlyCollection<InputBindingDescriptor>? ReservedBindings
    {
        get;
        init;
    }

    /// <summary>
    ///     获取允许参与重绑的输入设备类型白名单；为 <see langword="null" /> 或空时允许所有设备类型。
    /// </summary>
    public IReadOnlyCollection<InputDeviceKind>? AllowedDeviceKinds
    {
        get;
        init;
    }
}
