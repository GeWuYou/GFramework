// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     受作用域保护的输入绑定应用器：
///     在向 <see cref="IInputBindingStore" /> 合并快照、应用差量覆盖或批量重置时，先在隔离沙箱中结合目标存储的
///     <see cref="InputRebindOptions" /> 构造并校验作用域内变更，再以非破坏性方式仅更新作用域内动作，
///     确保受保护动作（默认保护全部 <c>ui_*</c> 动作，如 <c>ui_accept</c>、<c>ui_cancel</c>）
///     在任何成功或失败路径下都绝不会被临时重置、篡改或发出瞬态重置事件。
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
    ///     先校验再合并快照中处于作用域内的动作绑定，跳过受保护动作（如 <c>ui_accept</c>）与作用域外动作。
    /// </summary>
    /// <param name="snapshot">待合并的输入绑定快照。</param>
    /// <returns>实际纳入合并的动作数量。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="snapshot" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">作用域内包含非法绑定编码时在写回底层存储前抛出。</exception>
    public int MergeSnapshot(InputBindingSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var filtered = new List<InputActionBinding>(snapshot.Actions.Count);
        for (var i = 0; i < snapshot.Actions.Count; i++)
        {
            var action = snapshot.Actions[i];
            if (action is null || !IsActionInScope(action.ActionName))
            {
                continue;
            }

            ValidateActionBindings(action.Bindings);
            filtered.Add(action);
        }

        if (filtered.Count == 0)
        {
            return 0;
        }

        _store.MergeSnapshot(new InputBindingSnapshot(filtered));
        return filtered.Count;
    }

    /// <summary>
    ///     在隔离沙箱中继承底层存储的 <see cref="InputRebindOptions" />（保留键、单键模式与互斥规则）并先校验覆盖项，
    ///     再仅将作用域内变更写回底层存储：受保护动作（如 <c>ui_accept</c>）全程不被触碰、不被重置、也不会触发瞬态变更事件；
    ///     若任一作用域内绑定无效，将在修改底层存储前抛出异常以保持原子性。
    /// </summary>
    /// <param name="overrides">待应用的差量覆盖字典。</param>
    /// <returns>实际纳入作用域应用的合法覆盖数量。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="overrides" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">作用域内包含非法绑定描述符或无法解析的 Godot 绑定编码时在修改底层存储前抛出。</exception>
    public int ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)
    {
        ArgumentNullException.ThrowIfNull(overrides);

        var filtered = new Dictionary<string, InputBindingDescriptor>(StringComparer.Ordinal);
        foreach (var pair in overrides)
        {
            if (pair.Value is null || !IsActionInScope(pair.Key))
            {
                continue;
            }

            ValidateBindingDescriptor(pair.Value);
            filtered[pair.Key] = pair.Value;
        }

        // 在隔离沙箱中继承目标存储的保留键、单键模式与互斥配置，先从当前作用域状态起算再应用覆盖，
        // 确保被保留键规则拒绝的条目能够保住该动作的既有自定义绑定且绝不触碰受保护动作。
        var currentScoped = FilterToScopedActions(_store.ExportSnapshot());
        var scopedDefaults = CaptureScopedDefaultSnapshot();
        var sandbox = new InputBindingStore(scopedDefaults, GetStoreRebindOptions());
        sandbox.ImportSnapshot(currentScoped);
        sandbox.ApplyOverrides(filtered);
        var scopedResult = sandbox.ExportSnapshot();

        if (scopedResult.Actions.Count > 0)
        {
            _store.MergeSnapshot(scopedResult);
        }

        RemoveScopedActionsAbsentFrom(currentScoped, scopedResult);
        return filtered.Count;
    }

    /// <summary>
    ///     仅重置作用域内的动作绑定（包含移除运行期新增的作用域内临时动作），同时保持所有受保护动作（如 <c>ui_accept</c>）原样不变。
    /// </summary>
    /// <returns>已执行重置或清理的作用域内动作数量。</returns>
    public int ResetScopedActions()
    {
        var currentScoped = FilterToScopedActions(_store.ExportSnapshot());
        if (TryCaptureDefaultSnapshotFromStore(out var defaultSnapshot))
        {
            var scopedDefaults = FilterToScopedActions(defaultSnapshot);
            if (scopedDefaults.Actions.Count > 0)
            {
                _store.MergeSnapshot(scopedDefaults);
            }

            var removedRuntimeCount = RemoveScopedActionsAbsentFrom(currentScoped, scopedDefaults);
            return scopedDefaults.Actions.Count + removedRuntimeCount;
        }

        var count = 0;
        for (var i = 0; i < currentScoped.Actions.Count; i++)
        {
            _store.ResetAction(currentScoped.Actions[i].ActionName);
            count++;
        }

        return count;
    }

    private int RemoveScopedActionsAbsentFrom(
        InputBindingSnapshot previousScoped,
        InputBindingSnapshot targetScoped)
    {
        if (previousScoped.Actions.Count == 0)
        {
            return 0;
        }

        var retained = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < targetScoped.Actions.Count; i++)
        {
            retained.Add(targetScoped.Actions[i].ActionName);
        }

        var removed = 0;
        for (var i = 0; i < previousScoped.Actions.Count; i++)
        {
            var actionName = previousScoped.Actions[i].ActionName;
            if (!retained.Contains(actionName))
            {
                _store.ResetAction(actionName);
                removed++;
            }
        }

        return removed;
    }

    private InputRebindOptions? GetStoreRebindOptions() => _store switch
    {
        GodotInputBindingStore godotStore => godotStore.RebindOptions,
        InputBindingStore memoryStore => memoryStore.RebindOptions,
        _ => null,
    };

    private InputBindingSnapshot CaptureScopedDefaultSnapshot()
    {
        if (TryCaptureDefaultSnapshotFromStore(out var defaultSnapshot))
        {
            return FilterToScopedActions(defaultSnapshot);
        }

        return FilterToScopedActions(_store.ExportSnapshot());
    }

    private bool TryCaptureDefaultSnapshotFromStore(out InputBindingSnapshot defaultSnapshot)
    {
        InputBindingDraft? draft = _store switch
        {
            GodotInputBindingStore godotStore => godotStore.CreateDraft(),
            InputBindingStore memoryStore => memoryStore.CreateDraft(),
            _ => null,
        };

        if (draft is null)
        {
            defaultSnapshot = null!;
            return false;
        }

        draft.ResetAll();
        defaultSnapshot = draft.ExportSnapshot();
        return true;
    }

    private InputBindingSnapshot FilterToScopedActions(InputBindingSnapshot source)
    {
        var scoped = new List<InputActionBinding>(source.Actions.Count);
        for (var i = 0; i < source.Actions.Count; i++)
        {
            var action = source.Actions[i];
            if (action is not null && IsActionInScope(action.ActionName))
            {
                scoped.Add(action);
            }
        }

        return new InputBindingSnapshot(scoped);
    }

    private static void ValidateActionBindings(IReadOnlyList<InputBindingDescriptor> bindings)
    {
        for (var i = 0; i < bindings.Count; i++)
        {
            var descriptor = bindings[i];
            if (descriptor is not null)
            {
                ValidateBindingDescriptor(descriptor);
            }
        }
    }

    private static void ValidateBindingDescriptor(InputBindingDescriptor descriptor)
    {
        if (descriptor.BindingKind == InputBindingKind.Unbound)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(descriptor.Code))
        {
            throw new ArgumentException("Input binding code cannot be empty.", nameof(descriptor));
        }

        switch (descriptor.BindingKind)
        {
            case InputBindingKind.Key:
                _ = GodotKeyboardBinding.Parse(descriptor.Code);
                break;
            case InputBindingKind.MouseButton:
                var mouseRaw = GodotInputBindingCodec.ParseSingleSegment(descriptor.Code, "mouse");
                if (mouseRaw == (int)MouseButton.None || !Enum.IsDefined((MouseButton)mouseRaw))
                {
                    throw new ArgumentException($"Binding code '{descriptor.Code}' is not a valid mouse button.", nameof(descriptor));
                }

                break;
            case InputBindingKind.GamepadButton:
                _ = GodotInputBindingCodec.ParseSingleSegment(descriptor.Code, "joy-button");
                break;
            case InputBindingKind.GamepadAxis:
                _ = GodotInputBindingCodec.ParseJoyAxisCode(descriptor.Code);
                break;
            default:
                throw new ArgumentException($"Unsupported binding kind '{descriptor.BindingKind}'.", nameof(descriptor));
        }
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
}
