// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Setting;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     <see cref="GodotSettingsShell" /> 的纯 C# 事务与页签协调器：
///     负责按 <see cref="IGameSettingsSection.Order" /> 稳定排序、维护当前激活分组、汇总跨分组脏状态、
///     支持共享跨分组 <see cref="SettingsDraftController{TDraft}" /> 的原子应用/回滚/恢复默认，
///     并协调本地化文案刷新与取消输入路由（保留调用方同步上下文以保障 Godot 主线程安全）。
/// </summary>
public sealed class SettingsShellController : IDisposable
{
    private readonly List<IGameSettingsSection> _sections = [];
    private DraftBindingBase? _draftBinding;
    private int _activeIndex = -1;
    private bool _isBusy;
    private bool _disposed;

    /// <summary>获取已按 <see cref="IGameSettingsSection.Order" /> 与 <see cref="IGameSettingsSection.SectionId" /> 排序的只读分组列表。</summary>
    public IReadOnlyList<IGameSettingsSection> Sections => _sections;

    /// <summary>获取当前选中的分组索引；无分组时为 <c>-1</c>。</summary>
    public int ActiveIndex => _activeIndex;

    /// <summary>获取当前选中的设置分组；无分组时为 <see langword="null" />。</summary>
    public IGameSettingsSection? ActiveSection =>
        _activeIndex >= 0 && _activeIndex < _sections.Count ? _sections[_activeIndex] : null;

    /// <summary>获取是否存在任意分组或共享跨分组草稿包含未保存变更。</summary>
    public bool HasUnsavedChanges =>
        (_draftBinding?.IsDirty ?? false) || _sections.Exists(static section => section.IsDirty);

    /// <summary>获取当前是否存在正在执行的异步设置事务操作。</summary>
    public bool IsBusy => _isBusy;

    /// <summary>获取当前是否已绑定跨分组共享 <see cref="SettingsDraftController{TDraft}" />。</summary>
    public bool HasSharedDraft => _draftBinding is not null;

    /// <summary>当分组集合或排序发生变化时触发。</summary>
    public event EventHandler? SectionsChanged;

    /// <summary>当当前激活分组变化时触发。</summary>
    public event EventHandler<ActiveSettingsSectionChangedEventArgs>? ActiveSectionChanged;

    /// <summary>当跨分组共享草稿或任意分组脏状态变化时触发。</summary>
    public event EventHandler<SettingsDirtyStateChangedEventArgs>? DirtyStateChanged;

    /// <summary>当异步事务忙碌状态变化时触发。</summary>
    public event EventHandler<SettingsBusyStateChangedEventArgs>? BusyStateChanged;

    /// <summary>当 UI 触发的异步设置事务发生可恢复异常时触发。</summary>
    public event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed;

    /// <summary>当全部脏分组或共享草稿成功提交应用后触发。</summary>
    public event EventHandler? ChangesApplied;

    /// <summary>当草稿回滚完成后触发。</summary>
    public event EventHandler? ChangesReverted;

    /// <summary>当调用 <see cref="RefreshLocalizedTexts" /> 刷新本地化文案后触发。</summary>
    public event EventHandler? LocalizedTextsRefreshed;

    /// <summary>当 <see cref="HandleCancelInput" /> 未被忙碌态或活动分组消费时触发，允许宿主接管取消或关闭逻辑。</summary>
    public event EventHandler<SettingsCancelRequestedEventArgs>? CancelRequested;

    /// <summary>
    ///     为当前外壳绑定跨分组共享的 <see cref="SettingsDraftController{TDraft}" />，
    ///     统一协调所有通过 <see cref="RegisterDraftSection{TDraft}" /> 注册的分组的脏追踪、原子提交、回滚与恢复默认。
    /// </summary>
    /// <typeparam name="TDraft">跨分组共享草稿快照类型。</typeparam>
    /// <param name="draft">跨分组共享草稿控制器实例。</param>
    /// <param name="loadSnapshot">读取当前已提交设置快照的委托（在 <see cref="RefreshAll" /> 时开启草稿会话）。</param>
    /// <param name="createDefaults">构造完整默认设置快照的委托（用于单分组或全分组恢复默认）。</param>
    /// <param name="commitAsync">将最终草稿原子应用并持久化的异步委托。</param>
    /// <param name="revertPreviewAsync">可选的实时预览回滚异步委托。</param>
    /// <exception cref="ArgumentNullException">必填委托或草稿控制器为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">当前已有异步事务进行中，或仍有已注册的草稿分组未先注销时抛出。</exception>
    public void ConfigureDraft<TDraft>(
        SettingsDraftController<TDraft> draft,
        Func<TDraft> loadSnapshot,
        Func<TDraft> createDefaults,
        Func<TDraft, CancellationToken, Task> commitAsync,
        Func<TDraft, CancellationToken, Task>? revertPreviewAsync = null)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(loadSnapshot);
        ArgumentNullException.ThrowIfNull(createDefaults);
        ArgumentNullException.ThrowIfNull(commitAsync);
        if (_isBusy)
        {
            throw new InvalidOperationException("Cannot configure a shared settings draft while an operation is in progress.");
        }

        if (_sections.Exists(static s => s is IDraftSectionAdapter))
        {
            throw new InvalidOperationException(
                "Cannot reconfigure the shared settings draft while draft sections are registered. Unregister existing draft sections first.");
        }

        DetachDraftBinding();
        var binding = new DraftBinding<TDraft>(draft, loadSnapshot, createDefaults, commitAsync, revertPreviewAsync);
        binding.StateChanged += OnDraftStateChanged;
        _draftBinding = binding;

        if (!draft.HasActiveDraft)
        {
            draft.BeginEdit(loadSnapshot());
        }

        DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
    }

    /// <summary>
    ///     注册一个绑定到当前共享 <see cref="SettingsDraftController{TDraft}" /> 的设置分组，并按 <c>(Order, SectionId)</c> 稳定排序。
    /// </summary>
    /// <typeparam name="TDraft">必须与通过 <see cref="ConfigureDraft{TDraft}" /> 绑定的草稿类型完全一致。</typeparam>
    /// <param name="section">强类型草稿设置分组。</param>
    /// <exception cref="ArgumentNullException"><paramref name="section" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">尚未调用 <see cref="ConfigureDraft{TDraft}" /> 或草稿类型不匹配时抛出。</exception>
    public void RegisterDraftSection<TDraft>(IGameSettingsSection<TDraft> section)
    {
        ArgumentNullException.ThrowIfNull(section);
        if (_draftBinding is not DraftBinding<TDraft> typedBinding)
        {
            throw new InvalidOperationException(
                $"Call {nameof(ConfigureDraft)}<{typeof(TDraft).Name}> before registering draft sections of type '{typeof(TDraft).FullName}'.");
        }

        var adapter = typedBinding.RegisterSection(section);
        RegisterSection(adapter);
    }

    /// <summary>注册一个独立设置分组并按 <c>(Order, SectionId)</c> 重新稳定排序。</summary>
    /// <param name="section">要注册的设置分组。</param>
    /// <exception cref="ArgumentNullException"><paramref name="section" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">当分组 <c>SectionId</c> 为空或重复注册时抛出。</exception>
    public void RegisterSection(IGameSettingsSection section)
    {
        ArgumentNullException.ThrowIfNull(section);
        if (string.IsNullOrWhiteSpace(section.SectionId))
        {
            throw new ArgumentException("Settings section SectionId cannot be null or whitespace.", nameof(section));
        }

        if (_sections.Exists(existing => string.Equals(existing.SectionId, section.SectionId, StringComparison.Ordinal)))
        {
            throw new ArgumentException($"Settings section '{section.SectionId}' is already registered.", nameof(section));
        }

        var activeId = ActiveSection?.SectionId;
        section.DirtyStateChanged += OnSectionDirtyStateChanged;
        _sections.Add(section);
        _sections.Sort(CompareSections);

        _activeIndex = activeId is null ? 0 : FindIndexById(activeId);

        SectionsChanged?.Invoke(this, EventArgs.Empty);
        ActiveSectionChanged?.Invoke(this, new ActiveSettingsSectionChangedEventArgs(ActiveSection));
        DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
    }

    /// <summary>按分组标识移除已注册的设置分组。</summary>
    /// <param name="sectionId">目标分组标识。</param>
    /// <returns>成功移除返回 <see langword="true" />；未找到返回 <see langword="false" />。</returns>
    public bool UnregisterSection(string sectionId)
    {
        if (string.IsNullOrWhiteSpace(sectionId))
        {
            return false;
        }

        var index = FindIndexById(sectionId);
        if (index < 0)
        {
            return false;
        }

        var removed = _sections[index];
        removed.DirtyStateChanged -= OnSectionDirtyStateChanged;
        _sections.RemoveAt(index);
        _draftBinding?.UnregisterSection(sectionId);

        if (_sections.Count == 0)
        {
            _activeIndex = -1;
        }
        else if (_activeIndex >= _sections.Count)
        {
            _activeIndex = _sections.Count - 1;
        }

        SectionsChanged?.Invoke(this, EventArgs.Empty);
        ActiveSectionChanged?.Invoke(this, new ActiveSettingsSectionChangedEventArgs(ActiveSection));
        DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
        return true;
    }

    /// <summary>按索引切换当前激活设置分组（事务进行期间忽略切换以防止活动分组在恢复默认途中漂移）。</summary>
    /// <param name="index">目标分组索引。</param>
    /// <returns>索引有效且切换完成返回 <see langword="true" />。</returns>
    public bool SelectSection(int index)
    {
        if (_isBusy || index < 0 || index >= _sections.Count)
        {
            return false;
        }

        if (_activeIndex == index)
        {
            return true;
        }

        _activeIndex = index;
        ActiveSectionChanged?.Invoke(this, new ActiveSettingsSectionChangedEventArgs(ActiveSection));
        return true;
    }

    /// <summary>按稳定分组标识切换当前激活设置分组。</summary>
    /// <param name="sectionId">目标分组标识。</param>
    /// <returns>找到并选中返回 <see langword="true" />。</returns>
    public bool SelectSectionById(string sectionId)
    {
        var index = FindIndexById(sectionId);
        return index >= 0 && SelectSection(index);
    }

    /// <summary>通知共享草稿与所有已注册分组从持久化或运行态源刷新展示数据。</summary>
    public void RefreshAll()
    {
        _draftBinding?.BeginEditAndSyncAll();

        var sections = _sections.ToArray();
        for (var i = 0; i < sections.Length; i++)
        {
            if (_disposed)
            {
                break;
            }

            var section = sections[i];
            if (section is not IDraftSectionAdapter && _sections.Contains(section))
            {
                section.RefreshFromSource();
            }
        }

        if (!_disposed)
        {
            DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
        }
    }

    /// <summary>在运行期语言切换后刷新所有已注册设置分组的本地化文案，并触发 <see cref="LocalizedTextsRefreshed" />。</summary>
    public void RefreshLocalizedTexts()
    {
        var sections = _sections.ToArray();
        for (var i = 0; i < sections.Length; i++)
        {
            if (_disposed)
            {
                break;
            }

            var section = sections[i];
            if (_sections.Contains(section))
            {
                section.RefreshLocalizedTexts();
            }
        }

        if (!_disposed)
        {
            LocalizedTextsRefreshed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     按“忙碌保护 -> 活动分组优先消费 -> <see cref="CancelRequested" /> 订阅者”的顺序路由取消/返回输入。
    /// </summary>
    /// <returns>
    ///     若当前正在执行事务、活动分组消费了输入（例如取消改键监听）或 <see cref="CancelRequested" /> 订阅者标记已处理，
    ///     返回 <see langword="true" />；否则返回 <see langword="false" /> 交由外壳或宿主决定是否回滚/关闭。
    /// </returns>
    public bool HandleCancelInput()
    {
        if (_isBusy)
        {
            return true;
        }

        if (ActiveSection is { } active && active.HandleCancelInput())
        {
            return true;
        }

        var args = new SettingsCancelRequestedEventArgs(HasUnsavedChanges);
        CancelRequested?.Invoke(this, args);
        return args.Handled;
    }

    /// <summary>依次提交共享草稿与全部处于脏状态的独立设置分组（保留调用方同步上下文且拒绝并发重叠调用）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>本次实际执行提交的单元数量（共享草稿提交计 1，外加每个提交的独立分组）。</returns>
    /// <exception cref="InvalidOperationException">当已有异步设置操作正在执行时抛出。</exception>
    public async Task<int> ApplyAllAsync(CancellationToken cancellationToken = default)
    {
        BeginOperation();
        try
        {
            var appliedCount = 0;
            if (_draftBinding is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (await _draftBinding.CommitAsync(cancellationToken).ConfigureAwait(true))
                {
                    appliedCount++;
                }
            }

            var sections = _sections.ToArray();
            for (var i = 0; i < sections.Length; i++)
            {
                if (_disposed)
                {
                    break;
                }

                cancellationToken.ThrowIfCancellationRequested();
                var section = sections[i];
                if (section is IDraftSectionAdapter || !section.IsDirty || !_sections.Contains(section))
                {
                    continue;
                }

                await section.ApplyAsync(cancellationToken).ConfigureAwait(true);
                appliedCount++;
            }

            if (!cancellationToken.IsCancellationRequested && !_disposed)
            {
                DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
                if (appliedCount > 0)
                {
                    ChangesApplied?.Invoke(this, EventArgs.Empty);
                }
            }

            return appliedCount;
        }
        finally
        {
            EndOperation();
        }
    }

    /// <summary>回滚共享草稿与全部独立设置分组的未保存草稿及实时预览（保留调用方同步上下文且拒绝并发重叠调用）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示回滚完成的异步任务。</returns>
    /// <exception cref="InvalidOperationException">当已有异步设置操作正在执行时抛出。</exception>
    public async Task RevertAllAsync(CancellationToken cancellationToken = default)
    {
        BeginOperation();
        try
        {
            if (_draftBinding is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await _draftBinding.RevertAsync(cancellationToken).ConfigureAwait(true);
            }

            var sections = _sections.ToArray();
            for (var i = 0; i < sections.Length; i++)
            {
                if (_disposed)
                {
                    break;
                }

                cancellationToken.ThrowIfCancellationRequested();
                var section = sections[i];
                if (section is IDraftSectionAdapter || !_sections.Contains(section))
                {
                    continue;
                }

                await section.RevertAsync(cancellationToken).ConfigureAwait(true);
            }

            if (!cancellationToken.IsCancellationRequested && !_disposed)
            {
                DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
                ChangesReverted?.Invoke(this, EventArgs.Empty);
            }
        }
        finally
        {
            EndOperation();
        }
    }

    /// <summary>将当前激活分组恢复为默认设置（共享草稿分组仅重置自身字段并保留其余分组草稿）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>若存在激活分组并完成恢复返回 <see langword="true" />。</returns>
    /// <exception cref="InvalidOperationException">当已有异步设置操作正在执行时抛出。</exception>
    public async Task<bool> ResetActiveSectionAsync(CancellationToken cancellationToken = default)
    {
        var active = ActiveSection;
        if (active is null)
        {
            return false;
        }

        BeginOperation();
        try
        {
            await active.ResetToDefaultsAsync(cancellationToken).ConfigureAwait(true);
            if (!cancellationToken.IsCancellationRequested && !_disposed)
            {
                DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
            }

            return true;
        }
        finally
        {
            EndOperation();
        }
    }

    /// <summary>将共享草稿与所有独立分组依次恢复为默认设置（保留调用方同步上下文且拒绝并发重叠调用）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示恢复完成的异步任务。</returns>
    /// <exception cref="InvalidOperationException">当已有异步设置操作正在执行时抛出。</exception>
    public async Task ResetAllSectionsAsync(CancellationToken cancellationToken = default)
    {
        BeginOperation();
        try
        {
            _draftBinding?.ResetAllToDefaults();

            var sections = _sections.ToArray();
            for (var i = 0; i < sections.Length; i++)
            {
                if (_disposed)
                {
                    break;
                }

                cancellationToken.ThrowIfCancellationRequested();
                var section = sections[i];
                if (section is IDraftSectionAdapter || !_sections.Contains(section))
                {
                    continue;
                }

                await section.ResetToDefaultsAsync(cancellationToken).ConfigureAwait(true);
            }

            if (!cancellationToken.IsCancellationRequested && !_disposed)
            {
                DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
            }
        }
        finally
        {
            EndOperation();
        }
    }

    /// <summary>
    ///     供 UI 按钮信号调用的安全提交入口：当已有操作在进行时忽略重叠触发，
    ///     并捕获可恢复异常后通过 <see cref="OperationFailed" /> 上报且保留未保存草稿供玩家重试。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>提交成功返回 <see langword="true" />；忙碌忽略、取消或异常返回 <see langword="false" />。</returns>
    public Task<bool> TryApplyAllAsync(CancellationToken cancellationToken = default) =>
        TryExecuteUiOperationAsync(
            "Apply",
            async ct =>
            {
                _ = await ApplyAllAsync(ct).ConfigureAwait(true);
                return true;
            },
            cancellationToken);

    /// <summary>
    ///     供 UI 按钮信号调用的安全回滚入口：当已有操作在进行时忽略重叠触发，
    ///     并捕获可恢复异常后通过 <see cref="OperationFailed" /> 上报。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>回滚成功返回 <see langword="true" />；忙碌忽略、取消或异常返回 <see langword="false" />。</returns>
    public Task<bool> TryRevertAllAsync(CancellationToken cancellationToken = default) =>
        TryExecuteUiOperationAsync(
            "Revert",
            async ct =>
            {
                await RevertAllAsync(ct).ConfigureAwait(true);
                return true;
            },
            cancellationToken);

    /// <summary>
    ///     供 UI 按钮信号调用的安全恢复默认入口：当已有操作在进行时忽略重叠触发，
    ///     并捕获可恢复异常后通过 <see cref="OperationFailed" /> 上报。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>存在激活分组并恢复成功返回 <see langword="true" />；无激活分组、忙碌忽略、取消或异常返回 <see langword="false" />。</returns>
    public Task<bool> TryResetActiveSectionAsync(CancellationToken cancellationToken = default) =>
        TryExecuteUiOperationAsync("Reset", ResetActiveSectionAsync, cancellationToken);

    /// <summary>
    ///     解除控制器对所有分组与共享草稿的事件订阅，避免弹窗退出场景树后产生委托引用泄漏。
    /// </summary>
    public void Dispose()
    {
        _disposed = true;
        for (var i = 0; i < _sections.Count; i++)
        {
            _sections[i].DirtyStateChanged -= OnSectionDirtyStateChanged;
        }

        _sections.Clear();
        _activeIndex = -1;
        DetachDraftBinding();
    }

    private void DetachDraftBinding()
    {
        if (_draftBinding is null)
        {
            return;
        }

        _draftBinding.StateChanged -= OnDraftStateChanged;
        _draftBinding.Dispose();
        _draftBinding = null;
    }

    private async Task<bool> TryExecuteUiOperationAsync(
        string operationName,
        Func<CancellationToken, Task<bool>> operation,
        CancellationToken cancellationToken)
    {
        if (_isBusy)
        {
            return false;
        }

        try
        {
            return await operation(cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
            return false;
        }
        catch (Exception ex)
        {
            DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
            OperationFailed?.Invoke(this, new SettingsShellOperationFailedEventArgs(operationName, ex));
            return false;
        }
    }

    private void BeginOperation()
    {
        if (_isBusy)
        {
            throw new InvalidOperationException("A settings shell operation is already in progress.");
        }

        _isBusy = true;
        BusyStateChanged?.Invoke(this, new SettingsBusyStateChangedEventArgs(isBusy: true));
    }

    private void EndOperation()
    {
        if (!_isBusy)
        {
            return;
        }

        _isBusy = false;
        BusyStateChanged?.Invoke(this, new SettingsBusyStateChangedEventArgs(isBusy: false));
    }

    private void OnSectionDirtyStateChanged(object? sender, EventArgs e)
    {
        DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
    }

    private void OnDraftStateChanged(object? sender, EventArgs e)
    {
        DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
    }

    private int FindIndexById(string sectionId)
    {
        for (var i = 0; i < _sections.Count; i++)
        {
            if (string.Equals(_sections[i].SectionId, sectionId, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    private static int CompareSections(IGameSettingsSection left, IGameSettingsSection right)
    {
        var orderComparison = left.Order.CompareTo(right.Order);
        return orderComparison != 0
            ? orderComparison
            : string.Compare(left.SectionId, right.SectionId, StringComparison.Ordinal);
    }

    private interface IDraftSectionAdapter : IGameSettingsSection;

    private abstract class DraftBindingBase : IDisposable
    {
        public abstract bool IsDirty
        {
            get;
        }
        /// <summary>当共享草稿状态发生变化时触发。</summary>
        public abstract event EventHandler? StateChanged;
        /// <summary>基于当前已提交快照开启共享草稿会话并同步全部草稿分组。</summary>
        public abstract void BeginEditAndSyncAll();
        /// <summary>异步提交共享草稿并在宿主仍有效时同步全部草稿分组。</summary>
        public abstract Task<bool> CommitAsync(CancellationToken cancellationToken);
        /// <summary>异步回滚共享草稿与预览并在宿主仍有效时同步全部草稿分组。</summary>
        public abstract Task RevertAsync(CancellationToken cancellationToken);
        /// <summary>将共享草稿整体重置为默认值并同步全部草稿分组。</summary>
        public abstract void ResetAllToDefaults();
        /// <summary>从共享草稿绑定中移除指定标识的草稿分组。</summary>
        public abstract void UnregisterSection(string sectionId);
        /// <inheritdoc />
        public abstract void Dispose();
    }

    private sealed class DraftBinding<TDraft> : DraftBindingBase
    {
        private readonly SettingsDraftController<TDraft> _draft;
        private readonly Func<TDraft> _loadSnapshot;
        private readonly Func<TDraft> _createDefaults;
        private readonly Func<TDraft, CancellationToken, Task> _commitAsync;
        private readonly Func<TDraft, CancellationToken, Task>? _revertPreviewAsync;
        private readonly List<IGameSettingsSection<TDraft>> _draftSections = [];
        private bool _disposed;

        /// <summary>初始化绑定到指定共享草稿控制器与读写回调的内部桥接器。</summary>
        public DraftBinding(
            SettingsDraftController<TDraft> draft,
            Func<TDraft> loadSnapshot,
            Func<TDraft> createDefaults,
            Func<TDraft, CancellationToken, Task> commitAsync,
            Func<TDraft, CancellationToken, Task>? revertPreviewAsync)
        {
            _draft = draft;
            _loadSnapshot = loadSnapshot;
            _createDefaults = createDefaults;
            _commitAsync = commitAsync;
            _revertPreviewAsync = revertPreviewAsync;
            _draft.StateChanged += OnInnerDraftStateChanged;
        }

        /// <inheritdoc />
        public override bool IsDirty => _draft.HasActiveDraft && (_draft.IsDirty || _draft.HasLivePreview);

        /// <inheritdoc />
        public override event EventHandler? StateChanged;

        /// <summary>将强类型草稿分组注册至共享草稿绑定并返回外壳适配器。</summary>
        public IGameSettingsSection RegisterSection(IGameSettingsSection<TDraft> section)
        {
            _draftSections.Add(section);
            return new DraftSectionAdapter(this, section);
        }

        /// <inheritdoc />
        public override void UnregisterSection(string sectionId)
        {
            _draftSections.RemoveAll(s => string.Equals(s.SectionId, sectionId, StringComparison.Ordinal));
        }

        /// <inheritdoc />
        public override void BeginEditAndSyncAll()
        {
            _draft.BeginEdit(_loadSnapshot());
            SyncAllSections();
        }

        /// <inheritdoc />
        public override async Task<bool> CommitAsync(CancellationToken cancellationToken)
        {
            if (!_draft.HasActiveDraft)
            {
                return false;
            }

            var committed = await _draft.CommitAsync(_commitAsync, cancellationToken).ConfigureAwait(true);
            // 仅在宿主仍存活且未被取消时回写控件，防止在途落盘完成后触碰已释放的 Godot 节点。
            if (!cancellationToken.IsCancellationRequested && !_disposed)
            {
                SyncAllSections();
            }

            return committed;
        }

        /// <inheritdoc />
        public override async Task RevertAsync(CancellationToken cancellationToken)
        {
            if (!_draft.HasActiveDraft)
            {
                return;
            }

            await _draft.CancelAsync(_revertPreviewAsync, cancellationToken).ConfigureAwait(true);
            if (!cancellationToken.IsCancellationRequested && !_disposed)
            {
                SyncAllSections();
            }
        }

        /// <inheritdoc />
        public override void ResetAllToDefaults()
        {
            if (!_draft.HasActiveDraft)
            {
                _draft.BeginEdit(_loadSnapshot());
            }

            _ = _draft.ResetDraft(_createDefaults());
            SyncAllSections();
        }

        /// <summary>仅将指定草稿分组对应字段重置为默认值并同步全部分组。</summary>
        public void ResetSectionToDefaults(IGameSettingsSection<TDraft> section)
        {
            if (!_draft.HasActiveDraft)
            {
                _draft.BeginEdit(_loadSnapshot());
            }

            var defaults = _createDefaults();
            _ = _draft.Update(current => section.ResetSectionToDefaults(current, defaults));
            SyncAllSections();
        }

        /// <summary>将当前共享草稿快照同步至所有已注册草稿分组。</summary>
        public void SyncAllSections()
        {
            if (_disposed || !_draft.HasActiveDraft)
            {
                return;
            }

            var current = _draft.Current;
            var sections = _draftSections.ToArray();
            for (var i = 0; i < sections.Length; i++)
            {
                if (_disposed)
                {
                    break;
                }

                var section = sections[i];
                if (_draftSections.Contains(section))
                {
                    section.SyncFromDraft(current);
                }
            }
        }

        /// <inheritdoc />
        public override void Dispose()
        {
            _disposed = true;
            _draft.StateChanged -= OnInnerDraftStateChanged;
            _draftSections.Clear();
        }

        private void OnInnerDraftStateChanged(object? sender, EventArgs e) =>
            StateChanged?.Invoke(this, EventArgs.Empty);

        private sealed class DraftSectionAdapter(
            DraftBinding<TDraft> binding,
            IGameSettingsSection<TDraft> inner) : IDraftSectionAdapter
        {
            /// <inheritdoc />
            public string SectionId => inner.SectionId;
            /// <inheritdoc />
            public string Title => inner.Title;
            /// <inheritdoc />
            public int Order => inner.Order;
            /// <inheritdoc />
            public bool IsDirty => false;

            /// <inheritdoc />
            public event EventHandler? DirtyStateChanged
            {
                add
                {
                }
                remove
                {
                }
            }

            /// <inheritdoc />
            public Control BuildContent(SettingsRowFactory rows) => inner.BuildContent(rows, binding._draft);

            /// <inheritdoc />
            public void RefreshFromSource()
            {
                if (binding._draft.HasActiveDraft)
                {
                    inner.SyncFromDraft(binding._draft.Current);
                }
            }

            /// <inheritdoc />
            public void RefreshLocalizedTexts() => inner.RefreshLocalizedTexts();

            /// <inheritdoc />
            public bool HandleCancelInput() => inner.HandleCancelInput();

            /// <inheritdoc />
            public Task ApplyAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

            /// <summary>异步回滚共享草稿与预览并在宿主仍有效时同步全部草稿分组。</summary>
            public Task RevertAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

            /// <inheritdoc />
            public Task ResetToDefaultsAsync(CancellationToken cancellationToken = default)
            {
                binding.ResetSectionToDefaults(inner);
                return Task.CompletedTask;
            }
        }
    }
}
