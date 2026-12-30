// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Game.Input;

/// <summary>
///     输入重绑事务草稿：在隔离的沙箱存储上支持多步键位编辑、冲突互换与恢复默认，
///     仅在显式调用 <see cref="Commit" /> 时一次性提交至宿主存储；取消时调用 <see cref="Rollback" /> 即可无副作用丢弃。
/// </summary>
public sealed class InputBindingDraft
{
    private readonly InputBindingStore _working;
    private readonly Action<InputBindingSnapshot>? _commitAction;
    private InputBindingSnapshot _baseline;

    /// <summary>
    ///     使用默认基线、当前快照与可选提交回调创建输入绑定草稿。
    /// </summary>
    /// <param name="defaultSnapshot">动作默认绑定基线（用于 <see cref="ResetAction" /> 与 <see cref="ResetAll" />）。</param>
    /// <param name="baselineSnapshot">打开编辑事务时的当前绑定快照（用于 <see cref="HasPendingChanges" /> 与 <see cref="Rollback" />）。</param>
    /// <param name="options">可选的重绑作用域与保留键配置。</param>
    /// <param name="commitAction">可选提交目标委托。</param>
    public InputBindingDraft(
        InputBindingSnapshot defaultSnapshot,
        InputBindingSnapshot baselineSnapshot,
        InputRebindOptions? options = null,
        Action<InputBindingSnapshot>? commitAction = null)
    {
        ArgumentNullException.ThrowIfNull(defaultSnapshot);
        ArgumentNullException.ThrowIfNull(baselineSnapshot);

        _baseline = baselineSnapshot;
        _commitAction = commitAction;
        _working = new InputBindingStore(defaultSnapshot, options);
        _working.ImportSnapshot(baselineSnapshot);
    }

    /// <summary>
    ///     获取一个值，指示草稿相对基线快照是否存在未提交修改。
    /// </summary>
    public bool HasPendingChanges => !InputBindingStore.AreSnapshotsEqual(_baseline, _working.ExportSnapshot());

    /// <summary>获取草稿中指定动作的当前绑定列表。</summary>
    /// <param name="actionName">动作名称。</param>
    /// <returns>该动作在草稿中的绑定视图。</returns>
    public InputActionBinding GetBindings(string actionName) => _working.GetBindings(actionName);

    /// <summary>在草稿内尝试为指定动作设置主绑定（遵循作用域、保留键与冲突互换策略）。</summary>
    /// <param name="actionName">动作名称。</param>
    /// <param name="binding">新主绑定。</param>
    /// <param name="swapIfTaken">键位已被其他允许动作占用时是否自动互换。</param>
    /// <returns>重绑结果。</returns>
    public InputRebindResult TrySetPrimaryBinding(
        string actionName,
        InputBindingDescriptor binding,
        bool swapIfTaken = true) =>
        _working.TrySetPrimaryBinding(actionName, binding, swapIfTaken);

    /// <summary>在草稿内按指定绑定槽位（主/次键）执行无重复冲突互换重绑。</summary>
    /// <param name="actionName">目标动作名称。</param>
    /// <param name="binding">新输入绑定。</param>
    /// <param name="slotIndex">目标槽位索引（<c>0</c> 为主键，<c>1</c> 为第一副键）。</param>
    /// <param name="swapIfTaken">冲突时是否自动互换。</param>
    /// <returns>重绑结果。</returns>
    public InputRebindResult RebindWithConflictSwap(
        string actionName,
        InputBindingDescriptor binding,
        int slotIndex = 0,
        bool swapIfTaken = true) =>
        _working.RebindWithConflictSwap(actionName, binding, slotIndex, swapIfTaken);

    /// <summary>将草稿中指定动作恢复为默认绑定。</summary>
    /// <param name="actionName">动作名称。</param>
    public void ResetAction(string actionName) => _working.ResetAction(actionName);

    /// <summary>将草稿中所有动作恢复为默认绑定。</summary>
    public void ResetAll() => _working.ResetAll();

    /// <summary>导出草稿当前的完整绑定快照。</summary>
    /// <returns>当前草稿快照。</returns>
    public InputBindingSnapshot ExportSnapshot() => _working.ExportSnapshot();

    /// <summary>导出草稿相对默认基线的差量覆盖表（仅包含主绑定槽位差异）。</summary>
    /// <returns>仅包含与默认基线不同的动作主绑定。</returns>
    public IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides() => _working.ExportOverrides();

    /// <summary>导出草稿相对默认基线的所有槽位（含主绑定与副绑定）差量覆盖表。</summary>
    /// <returns>发生任意槽位变更的动作名称到完整绑定列表映射。</returns>
    public IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides() =>
        _working.ExportAllSlotOverrides();

    /// <summary>
    ///     将草稿当前状态提交到关联的父存储，并推进基线快照使 <see cref="HasPendingChanges" /> 归零。
    /// </summary>
    /// <returns>若存在变更并已提交返回 <see langword="true" />；无待提交变更时返回 <see langword="false" />。</returns>
    public bool Commit()
    {
        var current = _working.ExportSnapshot();
        if (InputBindingStore.AreSnapshotsEqual(_baseline, current))
        {
            return false;
        }

        _commitAction?.Invoke(current);
        _baseline = current;
        return true;
    }

    /// <summary>
    ///     丢弃所有未提交编辑并将草稿还原至基线快照。
    /// </summary>
    public void Rollback()
    {
        _working.ImportSnapshot(_baseline);
    }
}
