// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     受作用域保护的输入绑定应用器：
///     在向 <see cref="IInputBindingStore" /> 合并快照、应用差量覆盖或批量重置时，自动过滤受保护动作
///     （默认保护全部 <c>ui_*</c> 动作，如 <c>ui_accept</c>、<c>ui_cancel</c>）及超出白名单的动作，
///     确保游戏级键位配置绝不会静默破坏引擎内置 UI 导航键位。
/// </summary>
public sealed class ScopedInputBindingsApplicator
{
    private readonly IInputBindingStore _store;
    private readonly string[] _protectedPrefixes;
    private readonly HashSet<string>? _protectedActions;
    private readonly HashSet<string>? _allowedActions;

    /// <summary>
    ///     使用目标输入绑定存储与可选作用域配置初始化受保护应用器。
    /// </summary>
    /// <param name="store">底层输入绑定存储。</param>
    /// <param name="options">可选作用域与受保护前缀配置；为空时使用默认 <c>ui_*</c> 保护规则。</param>
    /// <exception cref="ArgumentNullException"><paramref name="store" /> 为 <see langword="null" /> 时抛出。</exception>
    public ScopedInputBindingsApplicator(
        IInputBindingStore store,
        ScopedInputBindingsApplicatorOptions? options = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        var effective = options ?? new ScopedInputBindingsApplicatorOptions();
        _protectedPrefixes = BuildCleanList(effective.ProtectedActionPrefixes);
        _protectedActions = BuildCleanSet(effective.ProtectedActions);
        _allowedActions = BuildCleanSet(effective.AllowedActions);
    }

    /// <summary>获取底层输入绑定存储实例。</summary>
    public IInputBindingStore Store => _store;

    /// <summary>判断指定动作名称是否处于当前应用器允许修改的作用域内（非受保护且在白名单内）。</summary>
    /// <param name="actionName">逻辑动作名称。</param>
    /// <returns>允许修改返回 <see langword="true" />；受保护或超出白名单返回 <see langword="false" />。</returns>
    public bool IsActionInScope(string? actionName)
    {
        if (string.IsNullOrWhiteSpace(actionName))
        {
            return false;
        }

        var trimmed = actionName.Trim();
        if (_protectedActions is not null && _protectedActions.Contains(trimmed))
        {
            return false;
        }

        for (var i = 0; i < _protectedPrefixes.Length; i++)
        {
            if (trimmed.StartsWith(_protectedPrefixes[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return _allowedActions is null || _allowedActions.Contains(trimmed);
    }

    /// <summary>
    ///     仅合并快照中处于作用域内的动作绑定，跳过受保护动作（如 <c>ui_accept</c>）与作用域外动作。
    /// </summary>
    /// <param name="snapshot">待合并的输入绑定快照。</param>
    /// <returns>实际纳入合并的动作数量。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="snapshot" /> 为 <see langword="null" /> 时抛出。</exception>
    public int MergeSnapshot(InputBindingSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var filtered = new List<InputActionBinding>(snapshot.Actions.Count);
        for (var i = 0; i < snapshot.Actions.Count; i++)
        {
            var action = snapshot.Actions[i];
            if (action is not null && IsActionInScope(action.ActionName))
            {
                filtered.Add(action);
            }
        }

        if (filtered.Count == 0)
        {
            return 0;
        }

        _store.MergeSnapshot(new InputBindingSnapshot(filtered));
        return filtered.Count;
    }

    /// <summary>
    ///     仅将处于作用域内的差量覆盖应用到底层存储，自动剥离对受保护动作（如 <c>ui_accept</c>）的覆盖尝试，
    ///     并在应用期间完整保留所有受保护动作当前的绑定不被重置。
    /// </summary>
    /// <param name="overrides">待应用的差量覆盖字典。</param>
    /// <returns>实际传递给底层存储的合法作用域覆盖数量。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="overrides" /> 为 <see langword="null" /> 时抛出。</exception>
    public int ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)
    {
        ArgumentNullException.ThrowIfNull(overrides);

        // 先捕获所有作用域外/受保护动作的当前绑定，防止底层无白名单存储的 ApplyOverrides 重置它们。
        var snapshotBefore = _store.ExportSnapshot();
        var preservedOutOfScope = new List<InputActionBinding>();
        for (var i = 0; i < snapshotBefore.Actions.Count; i++)
        {
            var action = snapshotBefore.Actions[i];
            if (!IsActionInScope(action.ActionName))
            {
                preservedOutOfScope.Add(action);
            }
        }

        var filtered = new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal);
        foreach (var pair in overrides)
        {
            if (pair.Value is not null && IsActionInScope(pair.Key))
            {
                filtered[pair.Key] = pair.Value;
            }
        }

        _store.ApplyOverrides(filtered);

        if (preservedOutOfScope.Count > 0)
        {
            // 若底层存储未配置相同白名单且重置了受保护动作，则仅对发生变化的受保护动作执行精准恢复。
            var toRestore = new List<InputActionBinding>();
            for (var i = 0; i < preservedOutOfScope.Count; i++)
            {
                var original = preservedOutOfScope[i];
                var after = _store.GetBindings(original.ActionName);
                if (!AreBindingSequencesEqual(original.Bindings, after.Bindings))
                {
                    toRestore.Add(original);
                }
            }

            if (toRestore.Count > 0)
            {
                _store.MergeSnapshot(new InputBindingSnapshot(toRestore));
            }
        }

        return filtered.Count;
    }

    /// <summary>
    ///     仅重置作用域内的动作绑定，保持所有受保护动作（如 <c>ui_accept</c>）原样不变。
    /// </summary>
    /// <returns>已执行重置的作用域内动作数量。</returns>
    public int ResetScopedActions()
    {
        var snapshot = _store.ExportSnapshot();
        var count = 0;
        for (var i = 0; i < snapshot.Actions.Count; i++)
        {
            var actionName = snapshot.Actions[i].ActionName;
            if (IsActionInScope(actionName))
            {
                _store.ResetAction(actionName);
                count++;
            }
        }

        return count;
    }

    private static string[] BuildCleanList(IReadOnlyCollection<string>? items)
    {
        if (items is null || items.Count == 0)
        {
            return [];
        }

        var list = new List<string>(items.Count);
        foreach (var item in items)
        {
            if (!string.IsNullOrWhiteSpace(item))
            {
                list.Add(item.Trim());
            }
        }

        return [.. list];
    }

    private static HashSet<string>? BuildCleanSet(IReadOnlyCollection<string>? items)
    {
        if (items is null || items.Count == 0)
        {
            return null;
        }

        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in items)
        {
            if (!string.IsNullOrWhiteSpace(item))
            {
                set.Add(item.Trim());
            }
        }

        return set.Count == 0 ? null : set;
    }

    private static bool AreBindingSequencesEqual(
        IReadOnlyList<InputBindingDescriptor> left,
        IReadOnlyList<InputBindingDescriptor> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var i = 0; i < left.Count; i++)
        {
            if (left[i].DeviceKind != right[i].DeviceKind ||
                left[i].BindingKind != right[i].BindingKind ||
                !string.Equals(left[i].Code, right[i].Code, StringComparison.Ordinal) ||
                !Nullable.Equals(left[i].AxisDirection, right[i].AxisDirection))
            {
                return false;
            }
        }

        return true;
    }
}
