// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Input;

/// <summary>
///     配置输入重绑作用域与保留键过滤策略，避免误修改或误交换引擎内置动作与保留快捷键。
/// </summary>
public class InputRebindOptions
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

    /// <summary>
    ///     获取用于判定两个动作是否互斥的谓词；返回 <see langword="true" /> 时两者不可共享同一绑定（触发冲突互换或拒绝），
    ///     返回 <see langword="false" /> 时允许处于不同输入上下文的两个动作共享相同按键。
    ///     为 <see langword="null" /> 时默认所有允许重绑的动作两两互斥。
    /// </summary>
    public Func<string, string, bool>? AreActionsMutuallyExclusive
    {
        get;
        init;
    }

    /// <summary>
    ///     获取用于判定两条输入绑定在运行时是否会产生按键冲突的可选等价谓词；
    ///     为 <see langword="null" /> 时仅按设备类型、绑定类型、编码字符串与轴方向精确比对。
    ///     当宿主为逻辑键盘绑定自动附加伴生纯物理键兜底事件时，可通过该谓词将同一键码的逻辑键与无位置物理键视为冲突对。
    /// </summary>
    public Func<InputBindingDescriptor, InputBindingDescriptor, bool>? AreBindingsConflicting
    {
        get;
        init;
    }
}
