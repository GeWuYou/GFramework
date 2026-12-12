// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Input;

/// <summary>
///     定义逻辑动作绑定的查询、修改与快照导入导出契约。
/// </summary>
/// <remarks>
///     该接口承担框架输入系统的持久化与重绑定边界。
///     宿主层可以把自己的原生输入系统适配到这里，上层业务则只依赖动作名和绑定描述，不直接接触宿主输入事件。
/// </remarks>
public interface IInputBindingStore
{
    /// <summary>
    ///     当任一动作绑定因写入、重绑、差量覆盖或重置而实际发生变化时触发。
    /// </summary>
    event EventHandler? BindingsChanged;

    /// <summary>
    ///     获取指定动作的当前绑定。
    /// </summary>
    /// <param name="actionName">动作名称。</param>
    /// <returns>动作绑定快照。</returns>
    InputActionBinding GetBindings(string actionName);

    /// <summary>
    ///     获取所有动作的当前绑定快照。
    /// </summary>
    /// <returns>全量输入绑定快照。</returns>
    InputBindingSnapshot ExportSnapshot();

    /// <summary>
    ///     使用给定快照替换当前绑定。
    /// </summary>
    /// <param name="snapshot">要导入的快照。</param>
    void ImportSnapshot(InputBindingSnapshot snapshot);

    /// <summary>
    ///     非破坏性地合并给定快照中出现的动作绑定，保留快照未列出的现有动作。
    /// </summary>
    /// <param name="snapshot">包含待合并动作的局部或全量快照。</param>
    void MergeSnapshot(InputBindingSnapshot snapshot);

    /// <summary>
    ///     把指定绑定设置为动作的主绑定。
    /// </summary>
    /// <param name="actionName">动作名称。</param>
    /// <param name="binding">新绑定。</param>
    /// <param name="swapIfTaken">是否在冲突时交换已占用绑定。</param>
    void SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken = true);

    /// <summary>
    ///     尝试把指定绑定设置为动作的主绑定，并返回包含变更标志、互换动作与原绑定的结构化结果。
    /// </summary>
    /// <param name="actionName">动作名称。</param>
    /// <param name="binding">新绑定。</param>
    /// <param name="swapIfTaken">是否在冲突时交换已占用绑定。</param>
    /// <returns>结构化重绑结果。</returns>
    InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken = true);

    /// <summary>
    ///     导出相对默认绑定的主键覆盖（受可选作用域限制），单键模式也保留仅移除默认次键的动作，明确清空的动作使用 InputBindingKind.Unbound。
    /// </summary>
    /// <returns>可用于重新应用差量的动作覆盖字典。</returns>
    IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides();

    /// <summary>
    ///     将作用域内动作恢复默认后应用给定的主绑定差量覆盖，同时保持非作用域动作不被破坏。
    /// </summary>
    /// <param name="overrides">动作名到主绑定描述的差量映射。</param>
    void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides);

    /// <summary>
    ///     将指定动作恢复为默认绑定。
    /// </summary>
    /// <param name="actionName">动作名称。</param>
    void ResetAction(string actionName);

    /// <summary>
    ///     将所有动作恢复为默认绑定。
    /// </summary>
    void ResetAll();
}
