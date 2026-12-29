// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Setting;

/// <summary>
///     通用的事务型设置弹窗草稿控制器：
///     管理打开弹窗时的基准快照（<see cref="Original" />）与编辑态草稿（<see cref="Current" />），
///     提供跨设置分组共享的实时预览、脏状态判定（<see cref="IsDirty" />）、原子提交、取消回滚与恢复默认。
/// </summary>
/// <typeparam name="TDraft">设置草稿快照类型（推荐使用不可变 <see langword="record" /> 或提供自定义比较器与深拷贝委托）。</typeparam>
/// <remarks>
///     约定在 UI 主线程串行调用；若 <typeparamref name="TDraft" /> 为可变引用类型，请在构造时传入 <c>cloner</c>
///     与 <c>comparer</c>，避免编辑态修改直接污染 <see cref="Original" /> 基准快照。
/// </remarks>
/// <param name="comparer">用于判断草稿是否相对基准快照发生变更的相等比较器；为空时使用默认比较器。</param>
/// <param name="cloner">用于隔离基准与编辑态的可选深拷贝委托；不可变记录类型可省略。</param>
public sealed class SettingsDraftController<TDraft>(
    IEqualityComparer<TDraft>? comparer = null,
    Func<TDraft, TDraft>? cloner = null)
{
    private readonly IEqualityComparer<TDraft> _comparer = comparer ?? EqualityComparer<TDraft>.Default;
    private readonly Func<TDraft, TDraft> _cloner = cloner ?? (static value => value);
    private TDraft? _original;
    private TDraft? _current;
    private long _sessionId;
    private long _editVersion;
    private long _previewVersion;
    private bool _hasActiveDraft;
    private bool _hasLivePreview;

    /// <summary>当编辑会话开启、草稿更新、实时预览、提交、取消或恢复默认导致状态变化时触发。</summary>
    public event EventHandler? StateChanged;

    /// <summary>获取当前是否处于激活的编辑会话中。</summary>
    public bool HasActiveDraft => _hasActiveDraft;

    /// <summary>获取当前编辑会话期间是否执行过实时预览（取消时需要回滚至基准快照）。</summary>
    public bool HasLivePreview => _hasLivePreview;

    /// <summary>获取打开编辑会话时的基准快照；未开启会话时抛出 <see cref="InvalidOperationException" />。</summary>
    public TDraft Original => _hasActiveDraft
        ? _original!
        : throw new InvalidOperationException("No active settings draft session.");

    /// <summary>获取当前编辑态草稿快照；未开启会话时抛出 <see cref="InvalidOperationException" />。</summary>
    public TDraft Current => _hasActiveDraft
        ? _current!
        : throw new InvalidOperationException("No active settings draft session.");

    /// <summary>获取当前草稿是否与基准快照存在未保存差异。</summary>
    public bool IsDirty => _hasActiveDraft && !_comparer.Equals(_original!, _current!);

    /// <summary>基于给定已提交快照开启或重置一次设置编辑会话。</summary>
    /// <param name="committedSnapshot">当前已生效的设置快照。</param>
    public void BeginEdit(TDraft committedSnapshot)
    {
        _sessionId++;
        _editVersion++;
        _previewVersion = 0;
        _original = _cloner(committedSnapshot);
        _current = _cloner(committedSnapshot);
        _hasActiveDraft = true;
        _hasLivePreview = false;
        NotifyStateChanged();
    }

    /// <summary>以纯变换委托更新当前草稿快照。</summary>
    /// <param name="mutator">接收当前草稿并返回更新后草稿的委托。</param>
    /// <returns>更新后的当前草稿。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="mutator" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">尚未调用 <see cref="BeginEdit" /> 时抛出。</exception>
    public TDraft Update(Func<TDraft, TDraft> mutator)
    {
        ArgumentNullException.ThrowIfNull(mutator);
        EnsureActive();
        _editVersion++;
        _current = mutator(_current!);
        NotifyStateChanged();
        return _current!;
    }

    /// <summary>将当前编辑草稿整体替换为给定默认快照（保留 <see cref="Original" /> 基准以便脏状态追踪与取消回滚）。</summary>
    /// <param name="defaultSnapshot">默认设置快照。</param>
    /// <returns>更新后的当前草稿。</returns>
    /// <exception cref="InvalidOperationException">尚未调用 <see cref="BeginEdit" /> 时抛出。</exception>
    public TDraft ResetDraft(TDraft defaultSnapshot)
    {
        EnsureActive();
        _editVersion++;
        _current = _cloner(defaultSnapshot);
        NotifyStateChanged();
        return _current!;
    }

    /// <summary>更新当前草稿并同步触发实时预览回调（如音量实时试听），标记取消时需要回滚。</summary>
    /// <param name="mutator">草稿更新委托。</param>
    /// <param name="applyPreviewAsync">实时预览应用委托。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步预览完成的任务。</returns>
    public async Task PreviewAsync(
        Func<TDraft, TDraft> mutator,
        Func<TDraft, CancellationToken, Task> applyPreviewAsync,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mutator);
        ArgumentNullException.ThrowIfNull(applyPreviewAsync);
        EnsureActive();
        _editVersion++;
        _previewVersion = _editVersion;
        _current = mutator(_current!);
        _hasLivePreview = true;
        NotifyStateChanged();
        // 保留调用方同步上下文，避免 UI 线程发起的草稿事件回流到后台线程池。
        await applyPreviewAsync(_current!, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    ///     将当前草稿提交持久化；提交成功后以已落盘快照推进 <see cref="Original" /> 基准。
    ///     若在异步提交等待期间未发生新的编辑，则同步重置 <see cref="Current" /> 与脏标记；
    ///     若期间产生了较新编辑，则完整保留新的 <see cref="Current" /> 与未保存脏态，绝不静默丢弃用户输入。
    /// </summary>
    /// <param name="commitAsync">应用并持久化草稿的异步委托。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>若存在差异或实时预览并完成提交返回 <see langword="true" />；无变更时跳过提交并返回 <see langword="false" />。</returns>
    public async Task<bool> CommitAsync(
        Func<TDraft, CancellationToken, Task> commitAsync,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commitAsync);
        EnsureActive();
        if (!IsDirty && !_hasLivePreview)
        {
            return false;
        }

        var sessionId = _sessionId;
        var committedVersion = _editVersion;
        var snapshotToCommit = _cloner(_current!);
        // 保留调用方同步上下文，确保 StateChanged 在宿主 UI 线程触发。
        await commitAsync(snapshotToCommit, cancellationToken).ConfigureAwait(true);
        if (_sessionId != sessionId)
        {
            return true;
        }

        _original = _cloner(snapshotToCommit);
        if (_editVersion == committedVersion)
        {
            _current = _cloner(snapshotToCommit);
        }

        if (_previewVersion <= committedVersion)
        {
            _hasLivePreview = false;
        }

        NotifyStateChanged();
        return true;
    }

    /// <summary>放弃当前编辑草稿；若期间触发过实时预览且提供了回滚委托，则先将运行态恢复至 <see cref="Original" />。</summary>
    /// <param name="revertPreviewAsync">可选的实时预览回滚委托。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步回滚完成的任务。</returns>
    public async Task CancelAsync(
        Func<TDraft, CancellationToken, Task>? revertPreviewAsync = null,
        CancellationToken cancellationToken = default)
    {
        if (!_hasActiveDraft)
        {
            return;
        }

        var sessionId = _sessionId;
        if (_hasLivePreview && revertPreviewAsync is not null)
        {
            // 保留调用方同步上下文，确保后续状态复位与 StateChanged 在宿主 UI 线程触发。
            await revertPreviewAsync(_cloner(_original!), cancellationToken).ConfigureAwait(true);
        }

        if (_sessionId != sessionId)
        {
            return;
        }

        _editVersion++;
        _previewVersion = 0;
        _current = _cloner(_original!);
        _hasLivePreview = false;
        NotifyStateChanged();
    }

    private void EnsureActive()
    {
        if (!_hasActiveDraft)
        {
            throw new InvalidOperationException("Call BeginEdit before modifying or committing a settings draft.");
        }
    }

    private void NotifyStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);
}
