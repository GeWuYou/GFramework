// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

namespace GFramework.Game.Setting;

/// <summary>
///     无头、可组合的控制/键位设置分组控制器：
///     基于 <see cref="InputBindingDraft" /> 管理多动作键位草稿、主/次键冲突互换重绑、单项与全量恢复默认、
///     提交持久化与取消回滚，不依赖任何具体 UI 控件树。
/// </summary>
public sealed class ControlsSettingsSectionController
{
    private readonly Func<InputBindingDraft> _createDraft;
    private readonly Func<InputBindingSnapshot, CancellationToken, Task>? _onCommittedAsync;
    private InputBindingDraft _draft;
    private bool _hasPendingCommitPersistence;

    /// <summary>
    ///     使用 <see cref="InputBindingStore" /> 与可选提交后持久化回调初始化控制设置分组控制器。
    /// </summary>
    /// <param name="store">输入绑定存储实例。</param>
    /// <param name="onCommittedAsync">可选提交完成后的持久化回调（例如同步并保存 <c>InputBindingsSettings</c>）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="store" /> 为 <see langword="null" /> 时抛出。</exception>
    public ControlsSettingsSectionController(
        InputBindingStore store,
        Func<InputBindingSnapshot, CancellationToken, Task>? onCommittedAsync = null)
        : this(
            createDraft: (store ?? throw new ArgumentNullException(nameof(store))).CreateDraft,
            onCommittedAsync: onCommittedAsync)
    {
    }

    /// <summary>
    ///     使用自定义草稿工厂与可选提交回调初始化控制设置分组控制器（兼容 <c>GodotInputBindingStore.CreateDraft</c> 等任意后端）。
    /// </summary>
    /// <param name="createDraft">创建隔离 <see cref="InputBindingDraft" /> 的委托。</param>
    /// <param name="onCommittedAsync">可选提交后的异步持久化回调。</param>
    /// <exception cref="ArgumentNullException"><paramref name="createDraft" /> 为 <see langword="null" /> 时抛出。</exception>
    public ControlsSettingsSectionController(
        Func<InputBindingDraft> createDraft,
        Func<InputBindingSnapshot, CancellationToken, Task>? onCommittedAsync = null)
    {
        _createDraft = createDraft ?? throw new ArgumentNullException(nameof(createDraft));
        _onCommittedAsync = onCommittedAsync;
        _draft = _createDraft() ?? throw new InvalidOperationException("Draft factory returned null.");
    }

    /// <summary>当键位草稿发生修改、重置、提交或回滚时触发。</summary>
    public event EventHandler? StateChanged;

    /// <summary>获取当前活动的输入绑定事务草稿。</summary>
    public InputBindingDraft Draft => _draft;

    /// <summary>获取当前草稿相对基线是否存在未提交或尚未完成持久化回调的键位变更。</summary>
    public bool IsDirty => _hasPendingCommitPersistence || _draft.HasPendingChanges;

    /// <summary>从底层存储重新拉取快照并开启新的键位编辑草稿会话。</summary>
    public void BeginEdit()
    {
        _draft = _createDraft() ?? throw new InvalidOperationException("Draft factory returned null.");
        _hasPendingCommitPersistence = false;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>查询草稿中指定动作的当前绑定列表。</summary>
    /// <param name="actionName">动作名称。</param>
    /// <returns>该动作在草稿中的绑定视图。</returns>
    public InputActionBinding GetBindings(string actionName) => _draft.GetBindings(actionName);

    /// <summary>在草稿内为指定动作设置主绑定。</summary>
    /// <param name="actionName">目标动作名称。</param>
    /// <param name="binding">新主绑定。</param>
    /// <param name="swapIfTaken">冲突时是否自动互换。</param>
    /// <returns>重绑结果。</returns>
    public InputRebindResult TrySetPrimaryBinding(
        string actionName,
        InputBindingDescriptor binding,
        bool swapIfTaken = true)
    {
        var result = _draft.TrySetPrimaryBinding(actionName, binding, swapIfTaken);
        if (result.Changed)
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }

    /// <summary>在草稿内按指定槽位（主/次键）执行无重复冲突互换重绑。</summary>
    /// <param name="actionName">目标动作名称。</param>
    /// <param name="binding">新输入绑定。</param>
    /// <param name="slotIndex">目标槽位索引（<c>0</c> 为主键，<c>1</c> 为副键）。</param>
    /// <param name="swapIfTaken">冲突时是否自动互换。</param>
    /// <returns>重绑结果。</returns>
    public InputRebindResult RebindWithConflictSwap(
        string actionName,
        InputBindingDescriptor binding,
        int slotIndex = 0,
        bool swapIfTaken = true)
    {
        var result = _draft.RebindWithConflictSwap(actionName, binding, slotIndex, swapIfTaken);
        if (result.Changed)
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }

    /// <summary>将草稿中单个动作恢复为默认绑定。</summary>
    /// <param name="actionName">动作名称。</param>
    public void ResetAction(string actionName)
    {
        _draft.ResetAction(actionName);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>将草稿中全部动作恢复为默认绑定。</summary>
    public void ResetToDefaults()
    {
        _draft.ResetAll();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     导出草稿相对默认基线的主绑定差量覆盖字典（仅覆盖主绑定槽位 <c>0</c>）。
    ///     若需持久化副绑定变更，请使用 <see cref="ExportAllSlotOverrides" /> 或 <see cref="ExportSnapshot" />。
    /// </summary>
    /// <returns>主绑定差量覆盖映射。</returns>
    public IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides() => _draft.ExportOverrides();

    /// <summary>
    ///     导出草稿相对默认基线的全槽位（主绑定与副绑定）差量覆盖字典，确保次键修改在持久化往返中完整保留。
    /// </summary>
    /// <returns>发生任意槽位变更的动作名称到完整绑定列表映射。</returns>
    public IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides() =>
        _draft.ExportAllSlotOverrides();

    /// <summary>导出草稿当前的完整输入绑定快照。</summary>
    /// <returns>当前草稿快照。</returns>
    public InputBindingSnapshot ExportSnapshot() => _draft.ExportSnapshot();

    /// <summary>校验草稿中每个动作是否均包含有效绑定（无 null 描述符）。</summary>
    /// <returns>校验错误列表；全部合法时返回空列表。</returns>
    public IReadOnlyList<string> Validate()
    {
        var snapshot = _draft.ExportSnapshot();
        var errors = new List<string>();
        for (var i = 0; i < snapshot.Actions.Count; i++)
        {
            var action = snapshot.Actions[i];
            if (string.IsNullOrWhiteSpace(action.ActionName))
            {
                errors.Add("ActionName cannot be empty.");
            }
        }

        return errors;
    }

    /// <summary>
    ///     提交草稿变更到底层存储，并触发可选异步持久化回调。
    ///     若持久化回调失败或被取消，控制器会保留待持久化脏态（<see cref="IsDirty" /> 仍为 <see langword="true" />），
    ///     允许调用方直接重试 <see cref="CommitAsync" /> 而不会丢失持久化。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>存在变更或待重试持久化并完成提交返回 <see langword="true" />；无变更时返回 <see langword="false" />。</returns>
    public async Task<bool> CommitAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var draftCommitted = _draft.Commit();
        if (!draftCommitted && !_hasPendingCommitPersistence)
        {
            return false;
        }

        if (_onCommittedAsync is not null)
        {
            _hasPendingCommitPersistence = true;
            await _onCommittedAsync(_draft.ExportSnapshot(), cancellationToken).ConfigureAwait(true);
            _hasPendingCommitPersistence = false;
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>回滚草稿中的所有未提交修改并恢复至编辑基线。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>已完成的异步任务。</returns>
    public Task RevertAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _hasPendingCommitPersistence = false;
        _draft.Rollback();
        StateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }
}
