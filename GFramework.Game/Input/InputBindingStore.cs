// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Game.Input;

/// <summary>
///     提供基于内存快照的默认输入绑定存储实现。
/// </summary>
/// <remarks>
///     该实现聚焦于框架级动作绑定管理语义：默认值恢复、受作用域保护的主绑定替换与冲突互换、
///     非破坏性局部合并、差量覆盖导出/应用以及变更通知。
///     它不依赖具体宿主输入事件，适合作为 `Game` 层默认运行时与单元测试基线。
///     该类型内部使用普通 `Dictionary` / `List` 保存可变状态，不提供额外同步原语。
///     宿主应在同一输入线程或受控的串行配置阶段访问它；如果存在跨线程读写需求，应由外层协调同步。
/// </remarks>
public sealed class InputBindingStore : IInputBindingStore
{
    // 快照用空列表表示未绑定，差量还需要把它与“未覆盖默认值”区分开。
    private static readonly InputBindingDescriptor ClearOverride =
        new(InputDeviceKind.Unknown, InputBindingKind.Unbound, "unbound", string.Empty);

    private readonly Dictionary<string, List<InputBindingDescriptor>> _defaultBindings;
    private readonly Dictionary<string, List<InputBindingDescriptor>> _currentBindings;
    private readonly HashSet<string>? _allowedActions;
    private readonly HashSet<InputDeviceKind>? _allowedDeviceKinds;
    private readonly bool _singleBinding;
    private readonly Func<InputBindingDescriptor, bool>? _isReserved;
    private readonly Func<string, string, bool>? _areActionsMutuallyExclusive;
    private readonly Func<InputBindingDescriptor, InputBindingDescriptor, bool>? _areBindingsConflicting;
    private readonly InputBindingDescriptor[]? _reservedBindings;
    private readonly InputRebindOptions? _options;

    /// <summary>
    ///     使用默认快照初始化输入绑定存储。
    /// </summary>
    /// <param name="defaultSnapshot">默认绑定快照。</param>
    public InputBindingStore(InputBindingSnapshot defaultSnapshot)
        : this(defaultSnapshot, options: null)
    {
    }

    /// <summary>
    ///     使用默认快照与可选的重绑作用域/保留键选项初始化输入绑定存储。
    /// </summary>
    /// <param name="defaultSnapshot">默认绑定快照。</param>
    /// <param name="options">可选的重绑作用域与保留键配置。</param>
    public InputBindingStore(InputBindingSnapshot defaultSnapshot, InputRebindOptions? options)
    {
        _defaultBindings = ToDictionary(defaultSnapshot);
        _currentBindings = CloneDictionary(_defaultBindings);
        _options = options;
        _allowedActions = BuildAllowedActions(options?.AllowedActions);
        _allowedDeviceKinds = options?.AllowedDeviceKinds is { Count: > 0 } devices ? [.. devices] : null;
        _isReserved = options?.IsReserved;
        _areActionsMutuallyExclusive = options?.AreActionsMutuallyExclusive;
        _areBindingsConflicting = options?.AreBindingsConflicting;
        _reservedBindings = BuildReservedBindings(options?.ReservedBindings);
        _singleBinding = options?.SingleBindingPerAction == true;
    }

    /// <inheritdoc />
    public event EventHandler? BindingsChanged;

    /// <summary>获取初始化当前存储时生效的重绑作用域与保留键选项（未配置时为 <see langword="null" />）。</summary>
    public InputRebindOptions? RebindOptions => _options;

    /// <inheritdoc />
    public InputActionBinding GetBindings(string actionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

        return _currentBindings.TryGetValue(actionName, out var bindings)
            ? new InputActionBinding(actionName, [.. bindings])
            : new InputActionBinding(actionName, []);
    }

    /// <inheritdoc />
    public InputBindingSnapshot ExportSnapshot()
    {
        var actions = _currentBindings
            .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
            .Select(static pair => new InputActionBinding(pair.Key, [.. pair.Value]))
            .ToArray();

        return new InputBindingSnapshot(actions);
    }

    /// <inheritdoc />
    public void ImportSnapshot(InputBindingSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var before = ExportSnapshot();
        ReplaceFromSnapshot(snapshot);
        NotifyIfChanged(before);
    }

    /// <inheritdoc />
    public void MergeSnapshot(InputBindingSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var before = ExportSnapshot();
        foreach (var action in snapshot.Actions)
        {
            _currentBindings[action.ActionName] = [.. action.Bindings];
        }

        NotifyIfChanged(before);
    }

    /// <summary>
    ///     非破坏性地将快照中的动作绑定合并至默认基线（<c>_defaultBindings</c>），
    ///     并同步补充尚未配置或仍处于旧默认值的当前绑定，避免后续 <see cref="ApplyOverrides" /> 或 <see cref="ResetAll" /> 抹除新增默认动作。
    /// </summary>
    /// <param name="snapshot">包含待合并默认动作基线的局部或全量快照。</param>
    /// <exception cref="ArgumentNullException"><paramref name="snapshot" /> 为 <see langword="null" /> 时抛出。</exception>
    public void MergeDefaultSnapshot(InputBindingSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var before = ExportSnapshot();
        foreach (var action in snapshot.Actions)
        {
            var hadPreviousDefault = _defaultBindings.TryGetValue(action.ActionName, out var previousDefault);
            var incoming = new List<InputBindingDescriptor>(action.Bindings);
            _defaultBindings[action.ActionName] = [.. incoming];

            if (!_currentBindings.TryGetValue(action.ActionName, out var current) ||
                (hadPreviousDefault && AreBindingListsEquivalent(current, previousDefault!)))
            {
                _currentBindings[action.ActionName] = incoming;
            }
        }

        NotifyIfChanged(before);
    }

    private static bool AreBindingListsEquivalent(
        List<InputBindingDescriptor> left,
        List<InputBindingDescriptor> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Count; i++)
        {
            if (!AreEquivalent(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public void SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken = true)
    {
        _ = TrySetPrimaryBinding(actionName, binding, swapIfTaken);
    }

    /// <inheritdoc />
    public InputRebindResult TrySetPrimaryBinding(
        string actionName,
        InputBindingDescriptor binding,
        bool swapIfTaken = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        ArgumentNullException.ThrowIfNull(binding);

        var result = ApplyPrimaryBindingCore(actionName, binding, swapIfTaken);
        if (result.Changed)
        {
            BindingsChanged?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }

    /// <summary>
    ///     在指定绑定槽位（主绑定槽位 <c>0</c> 或次绑定槽位 <c>&gt;= 1</c>）上执行无重复冲突互换重绑：
    ///     当目标键被其他互斥动作的主绑定或次绑定占用时，将该冲突槽位与当前槽位旧绑定精确互换，
    ///     同时避免在源动作中遗留重复旧键，确保主/次键全局互斥清晰。
    /// </summary>
    /// <param name="actionName">目标动作名称。</param>
    /// <param name="binding">新的输入绑定描述。</param>
    /// <param name="slotIndex">目标槽位索引（<c>0</c> 表示主绑定，<c>1</c> 表示第一副绑定；默认 <c>0</c>）。</param>
    /// <param name="swapIfTaken">存在冲突时是否自动互换；为 <see langword="false" /> 时仅探测冲突并拒绝修改。</param>
    /// <returns>包含是否实际变更、冲突/互换动作名与前后绑定的重绑结果。</returns>
    /// <exception cref="ArgumentException"><paramref name="actionName" /> 为空或空白时抛出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="binding" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slotIndex" /> 小于 <c>0</c> 时抛出。</exception>
    public InputRebindResult RebindWithConflictSwap(
        string actionName,
        InputBindingDescriptor binding,
        int slotIndex = 0,
        bool swapIfTaken = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        ArgumentNullException.ThrowIfNull(binding);
        ArgumentOutOfRangeException.ThrowIfNegative(slotIndex);

        var result = ApplySlotBindingWithConflictSwapCore(actionName, binding, slotIndex, swapIfTaken);
        if (result.Changed)
        {
            BindingsChanged?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }

    /// <summary>
    ///     导出作用域内相对默认基线发生变更的主绑定差量覆盖表（仅覆盖主绑定槽位 <c>0</c>）。
    ///     如需持久化副绑定或全槽位变更，请改用 <see cref="ExportAllSlotOverrides" /> 与 <see cref="ApplyAllSlotOverrides" />。
    /// </summary>
    /// <returns>动作名称到自定义主绑定描述的只读字典。</returns>
    public IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()
    {
        var overrides = new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal);
        foreach (var actionName in EnumerateScopedActionNames())
        {
            var currentPrimary = GetPrimaryBinding(_currentBindings, actionName);
            var defaultPrimary = GetPrimaryBinding(_defaultBindings, actionName);
            if (currentPrimary is null)
            {
                if (_singleBinding && defaultPrimary is not null)
                {
                    overrides[actionName] = ClearOverride;
                }

                continue;
            }

            // 默认主键相同也可能已移除次键。保留这项覆盖，重新加载时才能再次收敛到单键。
            var trimmed = _singleBinding && _currentBindings[actionName].Count == 1 &&
                          _defaultBindings.TryGetValue(actionName, out var defaults) && defaults.Count > 1;
            if (trimmed || defaultPrimary is null || !AreEquivalent(currentPrimary, defaultPrimary))
            {
                overrides[actionName] = currentPrimary;
            }
        }

        return overrides;
    }

    /// <summary>
    ///     导出作用域内相对默认基线发生任意槽位变化（包含主绑定、副绑定增删改与槽位顺序调整）的完整槽位覆盖表，
    ///     避免仅导出主绑定时静默丢失副键重绑修改。
    /// </summary>
    /// <returns>动作名称到当前完整绑定序列的只读字典。</returns>
    public IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides()
    {
        var overrides = new Dictionary<string, IReadOnlyList<InputBindingDescriptor>>(StringComparer.Ordinal);
        foreach (var actionName in EnumerateScopedActionNames())
        {
            IReadOnlyList<InputBindingDescriptor> current = _currentBindings.TryGetValue(actionName, out var currentList)
                ? currentList
                : [];
            IReadOnlyList<InputBindingDescriptor> defaults = _defaultBindings.TryGetValue(actionName, out var defaultList)
                ? defaultList
                : [];
            if (!AreBindingListsEqual(current, defaults))
            {
                overrides[actionName] = [.. current];
            }
        }

        return overrides;
    }

    /// <summary>
    ///     应用由 <see cref="ExportAllSlotOverrides" /> 导出的完整多槽位覆盖表：
    ///     先将作用域内动作恢复默认，再逐项恢复每个动作的完整主/副绑定列表，自动过滤非作用域动作、无效占位与保留键。
    /// </summary>
    /// <param name="slotOverrides">动作名称到完整绑定列表的映射。</param>
    /// <exception cref="ArgumentNullException"><paramref name="slotOverrides" /> 为 <see langword="null" /> 时抛出。</exception>
    public void ApplyAllSlotOverrides(IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> slotOverrides)
    {
        ArgumentNullException.ThrowIfNull(slotOverrides);

        var validEntries = new List<KeyValuePair<string, List<InputBindingDescriptor>>>();
        HashSet<string>? preservedReservedActions = null;

        foreach (var pair in slotOverrides.OrderBy(static item => item.Key, StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null || !IsActionAllowed(pair.Key))
            {
                continue;
            }

            if (TrySanitizeSlotOverrideList(pair.Value, out var sanitized))
            {
                validEntries.Add(new KeyValuePair<string, List<InputBindingDescriptor>>(pair.Key, sanitized));
            }
            else
            {
                (preservedReservedActions ??= new HashSet<string>(StringComparer.Ordinal)).Add(pair.Key);
            }
        }

        if (preservedReservedActions is not null && validEntries.Count == 0)
        {
            return;
        }

        var before = ExportSnapshot();
        ResetScopedActionsToDefaults(preservedReservedActions);

        for (var i = 0; i < validEntries.Count; i++)
        {
            var entry = validEntries[i];
            _currentBindings[entry.Key] = entry.Value;
        }

        NotifyIfChanged(before);
    }

    /// <inheritdoc />
    public void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)
    {
        ArgumentNullException.ThrowIfNull(overrides);

        var validOverrides = new List<KeyValuePair<string, InputBindingDescriptor>>();
        HashSet<string>? skippedReservedActions = null;
        foreach (var pair in overrides.OrderBy(static item => item.Key, StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null || !IsActionAllowed(pair.Key))
            {
                continue;
            }

            if (pair.Value.BindingKind == InputBindingKind.Unbound)
            {
                if (_singleBinding && AreEquivalent(pair.Value, ClearOverride))
                {
                    validOverrides.Add(pair);
                }

                continue;
            }

            if (IsReservedBinding(pair.Value))
            {
                // 跳过单条非法保留键并保护该动作既有绑定，同时继续应用其余合法覆盖。
                (skippedReservedActions ??= new HashSet<string>(StringComparer.Ordinal)).Add(pair.Key);
                continue;
            }

            validOverrides.Add(pair);
        }

        if (skippedReservedActions is not null && validOverrides.Count == 0)
        {
            return;
        }

        var before = ExportSnapshot();
        ResetScopedActionsToDefaults(skippedReservedActions);

        foreach (var pair in validOverrides)
        {
            ApplyPrimaryBindingDirect(pair.Key, pair.Value);
        }

        if (!_singleBinding && validOverrides.Count > 0)
        {
            PruneShadowedSecondaryBindings(validOverrides, skippedReservedActions);
        }

        NotifyIfChanged(before);
    }

    private void PruneShadowedSecondaryBindings(
        List<KeyValuePair<string, InputBindingDescriptor>> appliedOverrides,
        HashSet<string>? preservedActions)
    {
        for (var i = 0; i < appliedOverrides.Count; i++)
        {
            var (ownerAction, primaryBinding) = appliedOverrides[i];
            if (primaryBinding.BindingKind == InputBindingKind.Unbound)
            {
                continue;
            }

            // 仅当覆盖确实改变了动作主绑定（偏离默认主键）时才剥离其他动作的默认次键；
            // 与默认主键相同的冗余覆盖不破坏默认次键，确保差量导出与重新加载严格往返一致。
            var defaultPrimary = GetPrimaryBinding(_defaultBindings, ownerAction);
            if (defaultPrimary is not null && AreEquivalent(defaultPrimary, primaryBinding))
            {
                continue;
            }

            foreach (var pair in _currentBindings)
            {
                if (string.Equals(pair.Key, ownerAction, StringComparison.Ordinal) ||
                    !IsActionAllowed(pair.Key) ||
                    !AreActionsMutuallyExclusive(ownerAction, pair.Key) ||
                    (preservedActions is not null && preservedActions.Contains(pair.Key)) ||
                    pair.Value.Count <= 1)
                {
                    continue;
                }

                // 仅剥离其他允许动作的次级绑定（索引 >= 1），防止默认次键静默遮蔽或双触发新主键。
                for (var j = pair.Value.Count - 1; j >= 1; j--)
                {
                    if (AreConflicting(pair.Value[j], primaryBinding))
                    {
                        pair.Value.RemoveAt(j);
                    }
                }
            }
        }
    }

    /// <inheritdoc />
    public void ResetAction(string actionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

        var before = ExportSnapshot();
        ResetActionCore(actionName);
        NotifyIfChanged(before);
    }

    /// <inheritdoc />
    public void ResetAll()
    {
        var before = ExportSnapshot();
        _currentBindings.Clear();
        foreach (var pair in _defaultBindings)
        {
            _currentBindings[pair.Key] = [.. pair.Value];
        }

        NotifyIfChanged(before);
    }

    /// <summary>
    ///     基于当前绑定快照与默认基线创建一份隔离的事务草稿，供设置界面在确认保存前自由编辑或一键回滚。
    /// </summary>
    /// <returns>可独立修改并在确认后提交回本存储的绑定草稿。</returns>
    public InputBindingDraft CreateDraft()
    {
        return new InputBindingDraft(
            defaultSnapshot: ExportDefaultSnapshot(),
            baselineSnapshot: ExportSnapshot(),
            options: _options,
            commitAction: ImportSnapshot);
    }

    /// <summary>
    ///     将指定草稿的当前绑定快照原子应用到本存储（仅在存在差异时触发一次 <see cref="BindingsChanged" />）。
    /// </summary>
    /// <param name="draft">要提交的绑定草稿。</param>
    /// <exception cref="ArgumentNullException"><paramref name="draft" /> 为空时抛出。</exception>
    public void ApplyDraft(InputBindingDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ImportSnapshot(draft.ExportSnapshot());
    }

    /// <summary>
    ///     导出当前存储记录的默认基线快照。
    /// </summary>
    /// <returns>默认绑定快照。</returns>
    internal InputBindingSnapshot ExportDefaultSnapshot()
    {
        var actions = _defaultBindings
            .OrderBy(static pair => pair.Key, StringComparer.Ordinal)
            .Select(static pair => new InputActionBinding(pair.Key, [.. pair.Value]))
            .ToArray();
        return new InputBindingSnapshot(actions);
    }

    /// <summary>
    ///     使用宿主外部快照同步内部镜像，不触发 <see cref="BindingsChanged" /> 事件。
    /// </summary>
    /// <param name="snapshot">外部后端当前快照。</param>
    internal void SyncFromExternalSnapshot(InputBindingSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ReplaceFromSnapshot(snapshot);
    }

    /// <summary>
    ///     比较两份输入绑定快照是否在动作集合与每个动作的绑定序列上完全一致。
    /// </summary>
    /// <param name="left">左侧快照。</param>
    /// <param name="right">右侧快照。</param>
    /// <returns>完全一致时返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    internal static bool AreSnapshotsEqual(InputBindingSnapshot left, InputBindingSnapshot right)
    {
        if (left.Actions.Count != right.Actions.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Actions.Count; i++)
        {
            var leftAction = left.Actions[i];
            var rightAction = right.Actions[i];
            if (!string.Equals(leftAction.ActionName, rightAction.ActionName, StringComparison.Ordinal) ||
                !AreBindingListsEqual(leftAction.Bindings, rightAction.Bindings))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     比较两个绑定列表是否在顺序与字段上完全一致。
    /// </summary>
    /// <param name="left">左侧绑定列表。</param>
    /// <param name="right">右侧绑定列表。</param>
    /// <returns>完全一致时返回 <see langword="true" />。</returns>
    internal static bool AreBindingListsEqual(
        IReadOnlyList<InputBindingDescriptor> left,
        IReadOnlyList<InputBindingDescriptor> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Count; i++)
        {
            var a = left[i];
            var b = right[i];
            if (!AreEquivalent(a, b) ||
                !string.Equals(a.DisplayName, b.DisplayName, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private InputRebindResult ApplyPrimaryBindingCore(
        string actionName,
        InputBindingDescriptor binding,
        bool swapIfTaken)
    {
        var previousPrimary = GetPrimaryBinding(_currentBindings, actionName);
        if (!IsActionAllowed(actionName) || binding.BindingKind == InputBindingKind.Unbound || IsReservedBinding(binding))
        {
            return new InputRebindResult(
                Changed: false,
                actionName,
                SwappedActionName: null,
                previousPrimary,
                binding);
        }

        if (previousPrimary is not null && AreEquivalent(previousPrimary, binding))
        {
            var trim = _singleBinding && _currentBindings[actionName].Count > 1;
            if (trim)
            {
                ReplaceSingle(_currentBindings[actionName], previousPrimary);
            }

            return new InputRebindResult(trim, actionName, SwappedActionName: null, previousPrimary, binding);
        }

        var conflictingOwners = FindConflictingOwners(actionName, binding);
        string? swappedOwner = null;
        if (conflictingOwners.Count > 0)
        {
            // 启用上下文互斥谓词时，若多个互斥动作同时持有目标键，1 对 N 互换存在歧义，直接拒绝而不留下半冲突；
            // 未配置互斥谓词时保持 v4.0.0 既有单持有者互换行为。
            if (!swapIfTaken || (_areActionsMutuallyExclusive is not null && conflictingOwners.Count > 1))
            {
                return new InputRebindResult(
                    Changed: false,
                    actionName,
                    conflictingOwners[0],
                    previousPrimary,
                    binding);
            }

            swappedOwner = conflictingOwners[0];
            var ownerBindings = GetOrCreateBindings(swappedOwner);
            if (_singleBinding)
            {
                ReplaceSingle(ownerBindings, previousPrimary);
            }
            else
            {
                ReplaceBinding(ownerBindings, binding, previousPrimary);
            }
        }

        SetTargetBinding(GetOrCreateBindings(actionName), binding);
        return new InputRebindResult(
            Changed: true,
            actionName,
            swappedOwner,
            previousPrimary,
            binding);
    }

    private InputRebindResult ApplySlotBindingWithConflictSwapCore(
        string actionName,
        InputBindingDescriptor binding,
        int slotIndex,
        bool swapIfTaken)
    {
        var effectiveSlot = _singleBinding ? 0 : slotIndex;
        var currentList = _currentBindings.TryGetValue(actionName, out var existingList) ? existingList : null;
        var previousSlotBinding = currentList is not null && effectiveSlot < currentList.Count
            ? currentList[effectiveSlot]
            : null;

        if (!IsActionAllowed(actionName) || binding.BindingKind == InputBindingKind.Unbound || IsReservedBinding(binding))
        {
            return new InputRebindResult(Changed: false, actionName, SwappedActionName: null, previousSlotBinding, binding);
        }

        if (previousSlotBinding is not null && AreEquivalent(previousSlotBinding, binding))
        {
            var trim = _singleBinding && currentList is { Count: > 1 };
            if (trim)
            {
                ReplaceSingle(currentList!, previousSlotBinding);
            }

            return new InputRebindResult(trim, actionName, SwappedActionName: null, previousSlotBinding, binding);
        }

        if (!TryResolveSlotConflict(actionName, binding, previousSlotBinding, swapIfTaken, out var swappedOwner, out var rejection))
        {
            return rejection!;
        }

        var targetBindings = GetOrCreateBindings(actionName);
        if (_singleBinding)
        {
            ReplaceSingle(targetBindings, binding);
        }
        else
        {
            AssignSlotWithoutDuplicates(targetBindings, effectiveSlot, binding);
        }

        return new InputRebindResult(Changed: true, actionName, swappedOwner, previousSlotBinding, binding);
    }

    private bool TryResolveSlotConflict(
        string actionName,
        InputBindingDescriptor binding,
        InputBindingDescriptor? previousSlotBinding,
        bool swapIfTaken,
        out string? swappedOwner,
        out InputRebindResult? rejection)
    {
        swappedOwner = null;
        rejection = null;

        var conflictingOwners = FindConflictingOwners(actionName, binding);
        if (conflictingOwners.Count == 0)
        {
            return true;
        }

        if (!swapIfTaken || (_areActionsMutuallyExclusive is not null && conflictingOwners.Count > 1))
        {
            rejection = new InputRebindResult(Changed: false, actionName, conflictingOwners[0], previousSlotBinding, binding);
            return false;
        }

        swappedOwner = conflictingOwners[0];
        var ownerBindings = GetOrCreateBindings(swappedOwner);
        if (_singleBinding)
        {
            ReplaceSingle(ownerBindings, previousSlotBinding);
        }
        else
        {
            ReplaceBindingWithoutDuplicates(ownerBindings, binding, previousSlotBinding);
        }

        return true;
    }

    private void AssignSlotWithoutDuplicates(
        List<InputBindingDescriptor> targetBindings,
        int slotIndex,
        InputBindingDescriptor binding)
    {
        var existingDuplicateIndex = targetBindings.FindIndex(existing => AreConflicting(existing, binding));
        if (slotIndex < targetBindings.Count)
        {
            if (existingDuplicateIndex >= 0 && existingDuplicateIndex != slotIndex)
            {
                // 同动作内部主/次槽位互换，避免重复键。
                targetBindings[existingDuplicateIndex] = targetBindings[slotIndex];
            }

            targetBindings[slotIndex] = binding;
            for (var i = targetBindings.Count - 1; i >= 0; i--)
            {
                if (i != slotIndex && AreConflicting(targetBindings[i], binding))
                {
                    targetBindings.RemoveAt(i);
                }
            }

            return;
        }

        if (existingDuplicateIndex >= 0)
        {
            targetBindings.RemoveAll(existing => AreConflicting(existing, binding));
        }

        targetBindings.Add(binding);
    }

    private void ReplaceBindingWithoutDuplicates(
        List<InputBindingDescriptor> ownerBindings,
        InputBindingDescriptor bindingToReplace,
        InputBindingDescriptor? replacement)
    {
        var conflictIndex = ownerBindings.FindIndex(existing => AreConflicting(existing, bindingToReplace));
        if (conflictIndex < 0)
        {
            return;
        }

        if (replacement is null)
        {
            ownerBindings.RemoveAll(existing => AreConflicting(existing, bindingToReplace));
            return;
        }

        var alreadyHasReplacement = ownerBindings.FindIndex(existing => AreConflicting(existing, replacement));
        if (alreadyHasReplacement >= 0 && alreadyHasReplacement != conflictIndex)
        {
            ownerBindings.RemoveAll(existing => AreConflicting(existing, bindingToReplace));
            return;
        }

        ownerBindings[conflictIndex] = replacement;
        for (var i = ownerBindings.Count - 1; i >= 0; i--)
        {
            if (i != conflictIndex && AreConflicting(ownerBindings[i], bindingToReplace))
            {
                ownerBindings.RemoveAt(i);
            }
        }
    }

    private bool TrySanitizeSlotOverrideList(
        IReadOnlyList<InputBindingDescriptor> rawBindings,
        out List<InputBindingDescriptor> sanitized)
    {
        sanitized = new List<InputBindingDescriptor>(rawBindings.Count);
        var sawReserved = false;
        for (var i = 0; i < rawBindings.Count; i++)
        {
            var candidate = rawBindings[i];
            if (candidate is null || candidate.BindingKind == InputBindingKind.Unbound)
            {
                continue;
            }

            if (IsReservedBinding(candidate))
            {
                sawReserved = true;
                continue;
            }

            if (!sanitized.Exists(existing => AreEquivalent(existing, candidate)))
            {
                sanitized.Add(candidate);
                if (_singleBinding)
                {
                    break;
                }
            }
        }

        // 若调用方传入的绑定全部被保留键策略拒绝，则保留原动作既有绑定而非意外清空。
        return !sawReserved || sanitized.Count > 0;
    }

    private void SetTargetBinding(List<InputBindingDescriptor> targetBindings, InputBindingDescriptor binding)
    {
        if (_singleBinding)
        {
            ReplaceSingle(targetBindings, binding);
            return;
        }

        RemoveBinding(targetBindings, binding);
        targetBindings.Insert(0, binding);
    }

    private static void ReplaceSingle(List<InputBindingDescriptor> bindings, InputBindingDescriptor? replacement)
    {
        bindings.Clear();
        if (replacement is not null)
        {
            bindings.Add(replacement);
        }
    }

    private void ApplyPrimaryBindingDirect(string actionName, InputBindingDescriptor binding)
    {
        var targetBindings = GetOrCreateBindings(actionName);
        if (_singleBinding)
        {
            ReplaceSingle(targetBindings, binding.BindingKind == InputBindingKind.Unbound ? null : binding);
            return;
        }

        var previousPrimary = targetBindings.Count > 0 ? targetBindings[0] : null;
        if (previousPrimary is not null && AreEquivalent(previousPrimary, binding))
        {
            return;
        }

        var existingIndex = targetBindings.FindIndex(existing => AreEquivalent(existing, binding));
        if (existingIndex > 0)
        {
            targetBindings.RemoveAt(existingIndex);
            targetBindings.Insert(0, binding);
            return;
        }

        if (targetBindings.Count > 0)
        {
            targetBindings[0] = binding;
        }
        else
        {
            targetBindings.Add(binding);
        }
    }

    private void ReplaceFromSnapshot(InputBindingSnapshot snapshot)
    {
        _currentBindings.Clear();
        foreach (var action in snapshot.Actions)
        {
            _currentBindings[action.ActionName] = [.. action.Bindings];
        }
    }

    private void ResetScopedActionsToDefaults(HashSet<string>? preservedActions = null)
    {
        if (_allowedActions is null)
        {
            if (preservedActions is null || preservedActions.Count == 0)
            {
                _currentBindings.Clear();
                foreach (var pair in _defaultBindings)
                {
                    _currentBindings[pair.Key] = [.. pair.Value];
                }

                return;
            }

            foreach (var actionName in _currentBindings.Keys.Union(_defaultBindings.Keys, StringComparer.Ordinal).ToArray())
            {
                if (!preservedActions.Contains(actionName))
                {
                    ResetActionCore(actionName);
                }
            }

            return;
        }

        foreach (var actionName in _allowedActions)
        {
            if (preservedActions is null || !preservedActions.Contains(actionName))
            {
                ResetActionCore(actionName);
            }
        }
    }

    private void ResetActionCore(string actionName)
    {
        if (_defaultBindings.TryGetValue(actionName, out var bindings))
        {
            _currentBindings[actionName] = [.. bindings];
            return;
        }

        _currentBindings.Remove(actionName);
    }

    private IEnumerable<string> EnumerateScopedActionNames()
    {
        if (_allowedActions is not null)
        {
            return _allowedActions.Order(StringComparer.Ordinal);
        }

        return _currentBindings.Keys
            .Union(_defaultBindings.Keys, StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);
    }

    private bool IsActionAllowed(string actionName)
    {
        return _allowedActions is null || _allowedActions.Contains(actionName);
    }

    private bool IsReservedBinding(InputBindingDescriptor binding)
    {
        if (_allowedDeviceKinds is not null && !_allowedDeviceKinds.Contains(binding.DeviceKind))
        {
            return true;
        }

        if (_isReserved is not null && _isReserved(binding))
        {
            return true;
        }

        if (_reservedBindings is null)
        {
            return false;
        }

        for (var i = 0; i < _reservedBindings.Length; i++)
        {
            if (AreConflicting(_reservedBindings[i], binding))
            {
                return true;
            }
        }

        return false;
    }

    private static InputBindingDescriptor[]? BuildReservedBindings(IReadOnlyCollection<InputBindingDescriptor>? reserved)
    {
        if (reserved is null || reserved.Count == 0)
        {
            return null;
        }

        var list = new List<InputBindingDescriptor>(reserved.Count);
        foreach (var item in reserved)
        {
            if (item is not null)
            {
                list.Add(item);
            }
        }

        return list.Count == 0 ? null : [.. list];
    }

    private void NotifyIfChanged(InputBindingSnapshot before)
    {
        if (!AreSnapshotsEqual(before, ExportSnapshot()))
        {
            BindingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static HashSet<string>? BuildAllowedActions(IReadOnlyCollection<string>? allowedActions)
    {
        if (allowedActions is null)
        {
            return null;
        }

        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var actionName in allowedActions)
        {
            if (!string.IsNullOrWhiteSpace(actionName))
            {
                set.Add(actionName);
            }
        }

        return set;
    }

    private static InputBindingDescriptor? GetPrimaryBinding(
        Dictionary<string, List<InputBindingDescriptor>> source,
        string actionName)
    {
        return source.TryGetValue(actionName, out var bindings) && bindings.Count > 0
            ? bindings[0]
            : null;
    }

    private static Dictionary<string, List<InputBindingDescriptor>> ToDictionary(InputBindingSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        return snapshot.Actions.ToDictionary(
            static action => action.ActionName,
            static action => action.Bindings.ToList(),
            StringComparer.Ordinal);
    }

    private static Dictionary<string, List<InputBindingDescriptor>> CloneDictionary(
        IReadOnlyDictionary<string, List<InputBindingDescriptor>> source)
    {
        return source.ToDictionary(
            static pair => pair.Key,
            static pair => pair.Value.ToList(),
            StringComparer.Ordinal);
    }

    private void RemoveBinding(List<InputBindingDescriptor> bindings, InputBindingDescriptor binding)
    {
        bindings.RemoveAll(existing => AreConflicting(existing, binding));
    }

    private void ReplaceBinding(
        List<InputBindingDescriptor> bindings,
        InputBindingDescriptor bindingToReplace,
        InputBindingDescriptor? replacement)
    {
        var index = bindings.FindIndex(existing => AreConflicting(existing, bindingToReplace));
        if (index < 0)
        {
            return;
        }

        bindings.RemoveAt(index);
        if (replacement is not null && !bindings.Exists(existing => AreConflicting(existing, replacement)))
        {
            bindings.Insert(index, replacement);
        }

        for (var i = bindings.Count - 1; i >= 0; i--)
        {
            if (i != index && AreConflicting(bindings[i], bindingToReplace))
            {
                bindings.RemoveAt(i);
            }
        }
    }

    private bool AreConflicting(InputBindingDescriptor left, InputBindingDescriptor right)
    {
        return AreEquivalent(left, right)
               || (_areBindingsConflicting is not null && _areBindingsConflicting(left, right));
    }

    private static bool AreEquivalent(InputBindingDescriptor left, InputBindingDescriptor right)
    {
        return left.DeviceKind == right.DeviceKind
               && left.BindingKind == right.BindingKind
               && string.Equals(left.Code, right.Code, StringComparison.Ordinal)
               && Nullable.Equals(left.AxisDirection, right.AxisDirection);
    }

    private List<InputBindingDescriptor> GetOrCreateBindings(string actionName)
    {
        if (!_currentBindings.TryGetValue(actionName, out var bindings))
        {
            bindings = [];
            _currentBindings[actionName] = bindings;
        }

        return bindings;
    }

    private bool AreActionsMutuallyExclusive(string firstAction, string secondAction)
    {
        return _areActionsMutuallyExclusive is null || _areActionsMutuallyExclusive(firstAction, secondAction);
    }

    private List<string> FindConflictingOwners(string excludedActionName, InputBindingDescriptor binding)
    {
        var owners = new List<string>();
        foreach (var pair in _currentBindings)
        {
            if (string.Equals(pair.Key, excludedActionName, StringComparison.Ordinal) ||
                !IsActionAllowed(pair.Key) ||
                !AreActionsMutuallyExclusive(excludedActionName, pair.Key))
            {
                continue;
            }

            if (pair.Value.Exists(existing => AreConflicting(existing, binding)))
            {
                owners.Add(pair.Key);
            }
        }

        return owners;
    }
}
