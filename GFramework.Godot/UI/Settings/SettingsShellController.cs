// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     <see cref="GodotSettingsShell" /> 的纯 C# 事务与页签协调器：
///     负责按 <see cref="IGameSettingsSection.Order" /> 稳定排序、维护当前激活分组、汇总全局脏状态，
///     以及协调多分组的原子应用、回滚与恢复默认操作。
/// </summary>
public sealed class SettingsShellController
{
    private readonly List<IGameSettingsSection> _sections = [];
    private int _activeIndex = -1;

    /// <summary>获取已按 <see cref="IGameSettingsSection.Order" /> 与 <see cref="IGameSettingsSection.SectionId" /> 排序的只读分组列表。</summary>
    public IReadOnlyList<IGameSettingsSection> Sections => _sections;

    /// <summary>获取当前选中的分组索引；无分组时为 <c>-1</c>。</summary>
    public int ActiveIndex => _activeIndex;

    /// <summary>获取当前选中的设置分组；无分组时为 <see langword="null" />。</summary>
    public IGameSettingsSection? ActiveSection =>
        _activeIndex >= 0 && _activeIndex < _sections.Count ? _sections[_activeIndex] : null;

    /// <summary>获取是否存在任意分组包含未保存的草稿变更。</summary>
    public bool HasUnsavedChanges => _sections.Any(static section => section.IsDirty);

    /// <summary>当分组集合或排序发生变化时触发。</summary>
    public event EventHandler? SectionsChanged;

    /// <summary>当当前激活分组变化时触发。</summary>
    public event EventHandler<ActiveSettingsSectionChangedEventArgs>? ActiveSectionChanged;

    /// <summary>当任意分组脏状态变化时触发。</summary>
    public event EventHandler<SettingsDirtyStateChangedEventArgs>? DirtyStateChanged;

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
        if (_sections.Any(existing => string.Equals(existing.SectionId, section.SectionId, StringComparison.Ordinal)))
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

    /// <summary>按索引切换当前激活设置分组。</summary>
    /// <param name="index">目标分组索引。</param>
    /// <returns>索引有效且切换完成返回 <see langword="true" />。</returns>
    public bool SelectSection(int index)
    {
        if (index < 0 || index >= _sections.Count)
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

    /// <summary>依次提交全部处于脏状态的设置分组。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>本次实际执行提交的分组数量。</returns>
    public async Task<int> ApplyAllAsync(CancellationToken cancellationToken = default)
    {
        var appliedCount = 0;
        foreach (var section in _sections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!section.IsDirty)
            {
                continue;
            }

            await section.ApplyAsync(cancellationToken).ConfigureAwait(false);
            appliedCount++;
        }

        DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
        if (appliedCount > 0)
        {
            ChangesApplied?.Invoke(this, EventArgs.Empty);
        }

        return appliedCount;
    }

    /// <summary>回滚全部设置分组的未保存草稿与实时预览。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示回滚完成的异步任务。</returns>
    public async Task RevertAllAsync(CancellationToken cancellationToken = default)
    {
        foreach (var section in _sections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await section.RevertAsync(cancellationToken).ConfigureAwait(false);
        }

        DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
        ChangesReverted?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>将当前激活分组恢复为默认设置。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>若存在激活分组并完成恢复返回 <see langword="true" />。</returns>
    public async Task<bool> ResetActiveSectionAsync(CancellationToken cancellationToken = default)
    {
        var active = ActiveSection;
        if (active is null)
        {
            return false;
        }

        await active.ResetToDefaultsAsync(cancellationToken).ConfigureAwait(false);
        DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
        return true;
    }

    /// <summary>将所有已注册分组依次恢复为默认设置。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示恢复完成的异步任务。</returns>
    public async Task ResetAllSectionsAsync(CancellationToken cancellationToken = default)
    {
        foreach (var section in _sections)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await section.ResetToDefaultsAsync(cancellationToken).ConfigureAwait(false);
        }

        DirtyStateChanged?.Invoke(this, new SettingsDirtyStateChangedEventArgs(HasUnsavedChanges));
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
