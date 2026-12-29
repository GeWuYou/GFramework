// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     <see cref="GodotSettingsShell" /> 的纯 C# 事务与页签协调器：
///     负责按 <see cref="IGameSettingsSection.Order" /> 稳定排序、维护当前激活分组、汇总全局脏状态，
///     并串行协调多分组的异步应用、回滚与恢复默认操作（保留调用方同步上下文以保障 Godot 主线程安全）。
/// </summary>
public sealed class SettingsShellController
{
    private readonly List<IGameSettingsSection> _sections = [];
    private int _activeIndex = -1;
    private bool _isBusy;

    /// <summary>获取已按 <see cref="IGameSettingsSection.Order" /> 与 <see cref="IGameSettingsSection.SectionId" /> 排序的只读分组列表。</summary>
    public IReadOnlyList<IGameSettingsSection> Sections => _sections;

    /// <summary>获取当前选中的分组索引；无分组时为 <c>-1</c>。</summary>
    public int ActiveIndex => _activeIndex;

    /// <summary>获取当前选中的设置分组；无分组时为 <see langword="null" />。</summary>
    public IGameSettingsSection? ActiveSection =>
        _activeIndex >= 0 && _activeIndex < _sections.Count ? _sections[_activeIndex] : null;

    /// <summary>获取是否存在任意分组包含未保存的草稿变更。</summary>
    public bool HasUnsavedChanges => _sections.Exists(static section => section.IsDirty);

    /// <summary>获取当前是否存在正在执行的异步设置事务操作。</summary>
    public bool IsBusy => _isBusy;

    /// <summary>当分组集合或排序发生变化时触发。</summary>
    public event EventHandler? SectionsChanged;

    /// <summary>当当前激活分组变化时触发。</summary>
    public event EventHandler<ActiveSettingsSectionChangedEventArgs>? ActiveSectionChanged;

    /// <summary>当任意分组脏状态变化时触发。</summary>
    public event EventHandler<SettingsDirtyStateChangedEventArgs>? DirtyStateChanged;

    /// <summary>当异步事务忙碌状态变化时触发。</summary>
    public event EventHandler<SettingsBusyStateChangedEventArgs>? BusyStateChanged;

    /// <summary>当 UI 触发的异步设置事务发生可恢复异常时触发。</summary>
    public event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed;

    /// <summary>当全部脏分组成功提交应用后触发。</summary>
    public event EventHandler? ChangesApplied;

    /// <summary>当草稿回滚完成后触发。</summary>
    public event EventHandler? ChangesReverted;

    /// <summary>注册一个设置分组并按 <c>(Order, SectionId)</c> 重新稳定排序。</summary>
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

    /// <summary>通知所有已注册分组从持久化或运行态源刷新展示数据。</summary>
    public void RefreshAll()
    {
        foreach (var section in _sections)
        {
            section.RefreshFromSource();
        }

        DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
    }

    /// <summary>依次提交全部处于脏状态的设置分组（保留调用方同步上下文且拒绝并发重叠调用）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>本次实际执行提交的分组数量。</returns>
    /// <exception cref="InvalidOperationException">当已有异步设置操作正在执行时抛出。</exception>
    public async Task<int> ApplyAllAsync(CancellationToken cancellationToken = default)
    {
        BeginOperation();
        try
        {
            var appliedCount = 0;
            foreach (var section in _sections)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!section.IsDirty)
                {
                    continue;
                }

                await section.ApplyAsync(cancellationToken).ConfigureAwait(true);
                appliedCount++;
            }

            DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
            if (appliedCount > 0)
            {
                ChangesApplied?.Invoke(this, EventArgs.Empty);
            }

            return appliedCount;
        }
        finally
        {
            EndOperation();
        }
    }

    /// <summary>回滚全部设置分组的未保存草稿与实时预览（保留调用方同步上下文且拒绝并发重叠调用）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示回滚完成的异步任务。</returns>
    /// <exception cref="InvalidOperationException">当已有异步设置操作正在执行时抛出。</exception>
    public async Task RevertAllAsync(CancellationToken cancellationToken = default)
    {
        BeginOperation();
        try
        {
            foreach (var section in _sections)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await section.RevertAsync(cancellationToken).ConfigureAwait(true);
            }

            DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
            ChangesReverted?.Invoke(this, EventArgs.Empty);
        }
        finally
        {
            EndOperation();
        }
    }

    /// <summary>将当前激活分组恢复为默认设置（保留调用方同步上下文且拒绝并发重叠调用）。</summary>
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
            DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
            return true;
        }
        finally
        {
            EndOperation();
        }
    }

    /// <summary>将所有已注册分组依次恢复为默认设置（保留调用方同步上下文且拒绝并发重叠调用）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示恢复完成的异步任务。</returns>
    /// <exception cref="InvalidOperationException">当已有异步设置操作正在执行时抛出。</exception>
    public async Task ResetAllSectionsAsync(CancellationToken cancellationToken = default)
    {
        BeginOperation();
        try
        {
            foreach (var section in _sections)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await section.ResetToDefaultsAsync(cancellationToken).ConfigureAwait(true);
            }

            DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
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
}
