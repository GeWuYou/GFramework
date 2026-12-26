// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     提供基于 Godot `InputMap` 的输入绑定存储实现。
/// </summary>
/// <remarks>
///     该类型把 Godot 原生 `InputEvent` / `InputMap` 适配到 `GFramework.Game.Abstractions.Input` 契约。
///     项目可以直接用它做受作用域保护的重绑定、差量覆盖导入导出、变更通知，以及“当前活跃设备”识别。
/// </remarks>
public sealed class GodotInputBindingStore : IInputBindingStore, IInputDeviceTracker
{
    /// <summary>从旧配置的单个逻辑键构造绑定，不需要初始化引擎。</summary>
    /// <param name="key">不含修饰符的有效逻辑键。</param>
    /// <returns>可传给重绑存储的键盘描述。</returns>
    /// <exception cref="ArgumentOutOfRangeException">键值未定义或为空。</exception>
    public static InputBindingDescriptor LogicalKey(Key key)
    {
        if (key is Key.None or Key.Unknown || !Enum.IsDefined(key))
        {
            throw new ArgumentOutOfRangeException(nameof(key));
        }

        var binding = new GodotKeyboardBinding(key, GodotKeyboardBinding.MatchMode.Logical);
        return new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key,
            binding.ToCode(), key.ToString());
    }

    /// <summary>仅接受能无损写回单键字段的逻辑键，避免丢失物理键或修饰符。</summary>
    /// <param name="binding">待转换的绑定。</param>
    /// <param name="key">成功时返回逻辑键，否则为无键。</param>
    /// <returns>是否能写回单键字段。</returns>
    public static bool TryGetLogicalKey(InputBindingDescriptor? binding, out Key key)
    {
        key = Key.None;
        if (binding is not { DeviceKind: InputDeviceKind.KeyboardMouse, BindingKind: InputBindingKind.Key })
        {
            return false;
        }

        try
        {
            var parsed = GodotKeyboardBinding.Parse(binding.Code);
            if (parsed.Mode != GodotKeyboardBinding.MatchMode.Logical || parsed.Modifiers != (KeyModifierMask)0 ||
                parsed.Location != KeyLocation.Unspecified || parsed.Code is Key.None or Key.Unknown ||
                !Enum.IsDefined(parsed.Code))
            {
                return false;
            }

            key = parsed.Code;
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private readonly IGodotInputMapBackend _backend;
    private readonly InputBindingStore _state;
    private readonly InputDeviceTracker _deviceTracker;
    private readonly InputRebindOptions? _options;

    /// <summary>
    ///     初始化一个基于全局 `InputMap` 的输入绑定存储。
    /// </summary>
    public GodotInputBindingStore()
        : this(new GodotInputMapBackend(), options: null)
    {
    }

    /// <summary>
    ///     使用可选的重绑作用域与保留键选项初始化基于全局 `InputMap` 的输入绑定存储。
    /// </summary>
    /// <param name="options">可选的重绑作用域与保留键配置。</param>
    public GodotInputBindingStore(InputRebindOptions? options)
        : this(new GodotInputMapBackend(), options)
    {
    }

    /// <summary>
    ///     初始化一个可测试的输入绑定存储。
    /// </summary>
    /// <param name="backend">要使用的 `InputMap` 后端。</param>
    internal GodotInputBindingStore(IGodotInputMapBackend backend)
        : this(backend, options: null)
    {
    }

    /// <summary>
    ///     初始化一个带重绑选项的可测试输入绑定存储。
    /// </summary>
    /// <param name="backend">要使用的 `InputMap` 后端。</param>
    /// <param name="options">可选的重绑作用域与保留键配置。</param>
    internal GodotInputBindingStore(IGodotInputMapBackend backend, InputRebindOptions? options)
    {
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
        _options = options;
        _state = new InputBindingStore(CaptureSnapshotFromBackend(), options);
        _deviceTracker = new InputDeviceTracker();
    }

    /// <inheritdoc />
    public event EventHandler? BindingsChanged;

    /// <inheritdoc />
    public InputDeviceContext CurrentDevice => _deviceTracker.CurrentDevice;

    /// <inheritdoc />
    public InputActionBinding GetBindings(string actionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);
        return CreateActionBinding(actionName);
    }

    /// <inheritdoc />
    public InputBindingSnapshot ExportSnapshot()
    {
        ReloadFromBackend();
        return _state.ExportSnapshot();
    }

    /// <inheritdoc />
    public void ImportSnapshot(InputBindingSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        ReloadFromBackend();
        var before = _state.ExportSnapshot();
        var snapshotActionNames = snapshot.Actions
            .Select(static action => action.ActionName)
            .ToHashSet(StringComparer.Ordinal);
        var removedActionNames = before.Actions
            .Select(static action => action.ActionName)
            .Where(actionName => !snapshotActionNames.Contains(actionName))
            .ToArray();

        foreach (var actionName in removedActionNames)
        {
            _backend.SetBindings(actionName, []);
        }

        foreach (var action in snapshot.Actions)
        {
            ApplyActionBindings(action);
        }

        ReloadFromBackend();
        NotifyIfChanged(before);
    }

    /// <inheritdoc />
    public void MergeSnapshot(InputBindingSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        ReloadFromBackend();
        var before = _state.ExportSnapshot();
        _state.MergeSnapshot(snapshot);
        var after = _state.ExportSnapshot();

        if (!InputBindingStore.AreSnapshotsEqual(before, after))
        {
            ApplyChangedActions(before, after);
            ReloadFromBackend();
            NotifyIfChanged(before);
        }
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
        ReloadFromBackend();
        var before = _state.ExportSnapshot();
        var result = _state.TrySetPrimaryBinding(actionName, binding, swapIfTaken);
        if (!result.Changed)
        {
            return result;
        }

        ApplyChangedActions(before, _state.ExportSnapshot());
        ReloadFromBackend();
        NotifyIfChanged(before);
        return result;
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()
    {
        ReloadFromBackend();
        return _state.ExportOverrides();
    }

    /// <inheritdoc />
    public void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)
    {
        ArgumentNullException.ThrowIfNull(overrides);

        ReloadFromBackend();
        var before = _state.ExportSnapshot();
        _state.ApplyOverrides(overrides);
        var after = _state.ExportSnapshot();

        if (!InputBindingStore.AreSnapshotsEqual(before, after))
        {
            ApplyChangedActions(before, after);
            ReloadFromBackend();
            NotifyIfChanged(before);
        }
    }

    /// <inheritdoc />
    public void ResetAction(string actionName)
    {
        ReloadFromBackend();
        var before = _state.ExportSnapshot();
        _backend.ResetAction(actionName);
        ReloadFromBackend();
        NotifyIfChanged(before);
    }

    /// <inheritdoc />
    public void ResetAll()
    {
        ReloadFromBackend();
        var before = _state.ExportSnapshot();
        _backend.ResetAll();
        ReloadFromBackend();
        NotifyIfChanged(before);
    }

    /// <summary>
    ///     基于当前 Godot `InputMap` 状态与默认基线创建一份隔离的输入绑定事务草稿，
    ///     提交时一次性同步回底层 `InputMap` 并仅触发一次 <see cref="BindingsChanged" />。
    /// </summary>
    /// <returns>可编辑、提交或回滚的输入绑定草稿。</returns>
    public InputBindingDraft CreateDraft()
    {
        ReloadFromBackend();
        return new InputBindingDraft(
            defaultSnapshot: _state.ExportDefaultSnapshot(),
            baselineSnapshot: _state.ExportSnapshot(),
            options: _options,
            commitAction: ImportSnapshot);
    }

    /// <summary>
    ///     将输入绑定草稿的当前快照原子同步回底层 `InputMap`。
    /// </summary>
    /// <param name="draft">要提交的绑定草稿。</param>
    /// <exception cref="ArgumentNullException"><paramref name="draft" /> 为空时抛出。</exception>
    public void ApplyDraft(InputBindingDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ImportSnapshot(draft.ExportSnapshot());
    }

    /// <summary>
    ///     使用 Godot 原生输入事件更新当前活跃设备上下文。
    /// </summary>
    /// <param name="inputEvent">原生输入事件。</param>
    public void UpdateDeviceFromInput(InputEvent inputEvent)
    {
        var context = GodotInputBindingCodec.GetDeviceContext(inputEvent);
        _deviceTracker.Update(context);
    }

    private void ApplyActionBindings(InputActionBinding actionBinding)
    {
        _backend.SetBindings(actionBinding.ActionName, actionBinding.Bindings);
    }

    /// <summary>
    ///     仅将前后快照之间发生实际变更（含新增、修改与移除）的动作同步回底层后端，
    ///     避免全表覆盖无关动作或清除未映射的原生事件。
    /// </summary>
    /// <param name="before">修改前快照。</param>
    /// <param name="after">修改后快照。</param>
    private void ApplyChangedActions(InputBindingSnapshot before, InputBindingSnapshot after)
    {
        var previousByAction = before.Actions.ToDictionary(
            static action => action.ActionName,
            static action => action.Bindings,
            StringComparer.Ordinal);
        var remainingActions = after.Actions
            .Select(static action => action.ActionName)
            .ToHashSet(StringComparer.Ordinal);

        // 先复位或移除已在内存状态中消失的运行时动作，避免 ReloadFromBackend 将旧绑定重新读回。
        foreach (var previousAction in before.Actions)
        {
            if (!remainingActions.Contains(previousAction.ActionName))
            {
                _backend.ResetAction(previousAction.ActionName);
            }
        }

        foreach (var actionBinding in after.Actions)
        {
            if (previousByAction.TryGetValue(actionBinding.ActionName, out var previousBindings) &&
                InputBindingStore.AreBindingListsEqual(previousBindings, actionBinding.Bindings))
            {
                continue;
            }

            ApplyActionBindings(actionBinding);
        }
    }

    private void NotifyIfChanged(InputBindingSnapshot before)
    {
        if (!InputBindingStore.AreSnapshotsEqual(before, _state.ExportSnapshot()))
        {
            BindingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private InputBindingSnapshot CaptureSnapshotFromBackend()
    {
        var actions = _backend.GetActionNames()
            .Select(CreateActionBinding)
            .ToArray();

        return new InputBindingSnapshot(actions);
    }

    private InputActionBinding CreateActionBinding(string actionName)
    {
        return new InputActionBinding(actionName, [.. _backend.GetBindings(actionName)]);
    }

    private void ReloadFromBackend()
    {
        _state.SyncFromExternalSnapshot(CaptureSnapshotFromBackend());
    }
}
