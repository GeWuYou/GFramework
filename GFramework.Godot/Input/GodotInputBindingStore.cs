// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using GFramework.Gameplay.Common.Input;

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

    /// <summary>从物理键码构造绑定描述符（不依赖当前键盘布局且在 CJK IME 激活时仍可命中），不需要初始化引擎。</summary>
    /// <param name="key">不含修饰符的有效物理键码。</param>
    /// <param name="location">可选左右键位位置（默认 <see cref="KeyLocation.Unspecified" />）。</param>
    /// <returns>可传给重绑存储的物理键盘绑定描述。</returns>
    /// <exception cref="ArgumentOutOfRangeException">键值或键位位置未定义或为空时抛出。</exception>
    public static InputBindingDescriptor PhysicalKey(Key key, KeyLocation location = KeyLocation.Unspecified)
    {
        if (key is Key.None or Key.Unknown || !Enum.IsDefined(key))
        {
            throw new ArgumentOutOfRangeException(nameof(key));
        }

        if (!Enum.IsDefined(location))
        {
            throw new ArgumentOutOfRangeException(nameof(location));
        }

        var binding = new GodotKeyboardBinding(key, GodotKeyboardBinding.MatchMode.Physical, Location: location);
        return new InputBindingDescriptor(
            InputDeviceKind.KeyboardMouse,
            InputBindingKind.Key,
            binding.ToCode(),
            key.ToString());
    }

    /// <summary>尝试从输入绑定描述符提取不含修饰符的物理键码。</summary>
    /// <param name="binding">待解析的绑定描述。</param>
    /// <param name="key">成功时返回物理键码，否则为 <see cref="Key.None" />。</param>
    /// <returns>属于无修饰物理键绑定时返回 <see langword="true" />。</returns>
    public static bool TryGetPhysicalKey(InputBindingDescriptor? binding, out Key key) =>
        TryGetPhysicalKey(binding, out key, out _);

    /// <summary>尝试从输入绑定描述符提取不含修饰符的物理键码及可选左右键位位置。</summary>
    /// <param name="binding">待解析的绑定描述。</param>
    /// <param name="key">成功时返回物理键码，否则为 <see cref="Key.None" />。</param>
    /// <param name="location">成功时返回物理键位位置，否则为 <see cref="KeyLocation.Unspecified" />。</param>
    /// <returns>属于无修饰物理键绑定时返回 <see langword="true" />。</returns>
    public static bool TryGetPhysicalKey(InputBindingDescriptor? binding, out Key key, out KeyLocation location)
    {
        key = Key.None;
        location = KeyLocation.Unspecified;
        if (binding is not { DeviceKind: InputDeviceKind.KeyboardMouse, BindingKind: InputBindingKind.Key })
        {
            return false;
        }

        if (!GodotKeyboardBinding.TryParse(binding.Code, out var parsed) ||
            parsed.Mode != GodotKeyboardBinding.MatchMode.Physical ||
            parsed.Modifiers != (KeyModifierMask)0 ||
            parsed.Code is Key.None or Key.Unknown ||
            !Enum.IsDefined(parsed.Code))
        {
            return false;
        }

        key = parsed.Code;
        location = parsed.Location;
        return true;
    }

    /// <summary>尝试从输入绑定描述符提取不含修饰符、未限定左右位置的单键码（同时兼容逻辑键与物理键绑定）。</summary>
    /// <param name="binding">待解析的绑定描述。</param>
    /// <param name="key">成功时返回键码，否则为 <see cref="Key.None" />。</param>
    /// <returns>属于无修饰单键绑定时返回 <see langword="true" />。</returns>
    public static bool TryGetKey(InputBindingDescriptor? binding, out Key key)
    {
        if (TryGetLogicalKey(binding, out key))
        {
            return true;
        }

        if (TryGetPhysicalKey(binding, out var physicalKey, out var location) &&
            location == KeyLocation.Unspecified)
        {
            key = physicalKey;
            return true;
        }

        key = Key.None;
        return false;
    }

    /// <summary>
    ///     为逻辑键盘绑定构造独立的伴生纯物理键 <see cref="InputEventKey" />（<c>Keycode = Key.None, PhysicalKeycode = key</c>），
    ///     便于在自定义 <c>InputMap</c> 装配流程中为动作附加 CJK IME 兜底事件；非逻辑键盘绑定返回 <see langword="null" />。
    /// </summary>
    /// <param name="binding">原始逻辑键盘绑定描述符。</param>
    /// <returns>纯物理键原生事件；不适用时返回 <see langword="null" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Constructs native Godot InputEventKey instances.")]
    public static InputEventKey? CreatePhysicalFallbackEvent(InputBindingDescriptor binding)
    {
        ArgumentNullException.ThrowIfNull(binding);
        return GodotInputBindingCodec.TryCreatePhysicalFallbackEvent(binding);
    }

    /// <summary>从 Godot 鼠标按键构造绑定描述符，无需初始化原生引擎。</summary>
    /// <param name="button">有效的鼠标按键枚举（不能为 <see cref="global::Godot.MouseButton.None" />）。</param>
    /// <returns>可传给重绑存储的鼠标按键绑定描述。</returns>
    /// <exception cref="ArgumentOutOfRangeException">鼠标按键未定义或为 <see cref="global::Godot.MouseButton.None" /> 时抛出。</exception>
    public static InputBindingDescriptor MouseButton(MouseButton button)
    {
        if (button == global::Godot.MouseButton.None || !Enum.IsDefined(button))
        {
            throw new ArgumentOutOfRangeException(nameof(button));
        }

        return new InputBindingDescriptor(
            InputDeviceKind.KeyboardMouse,
            InputBindingKind.MouseButton,
            string.Create(CultureInfo.InvariantCulture, $"mouse:{(int)button}"),
            button.ToString());
    }

    /// <summary>尝试从输入绑定描述符无损提取 Godot 鼠标按键枚举。</summary>
    /// <param name="binding">待解析的输入绑定描述符。</param>
    /// <param name="button">成功时返回对应鼠标按键，否则为 <see cref="global::Godot.MouseButton.None" />。</param>
    /// <returns>属于合法鼠标按键绑定时返回 <see langword="true" />。</returns>
    public static bool TryGetMouseButton(InputBindingDescriptor? binding, out MouseButton button)
    {
        button = global::Godot.MouseButton.None;
        if (binding is not { DeviceKind: InputDeviceKind.KeyboardMouse, BindingKind: InputBindingKind.MouseButton })
        {
            return false;
        }

        try
        {
            var raw = GodotInputBindingCodec.ParseSingleSegment(binding.Code, "mouse");
            var parsed = (MouseButton)raw;
            if (parsed == global::Godot.MouseButton.None || !Enum.IsDefined(parsed))
            {
                return false;
            }

            button = parsed;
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
    private readonly GodotInputDeviceHysteresisTracker _hysteresisTracker;
    private readonly InputRebindOptions? _options;
    private readonly InputRebindOptions? _effectiveOptions;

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
        : this(
            new GodotInputMapBackend(options is GodotInputRebindOptions { AppendPhysicalKeyFallbackForLogicalKeys: true }),
            options)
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
        _effectiveOptions = CreateEffectiveOptions(options);
        _state = new InputBindingStore(CaptureSnapshotFromBackend(), _effectiveOptions);
        _deviceTracker = new InputDeviceTracker();
        _hysteresisTracker = new GodotInputDeviceHysteresisTracker();
        _hysteresisTracker.DeviceChanged += OnHysteresisDeviceChanged;
        _hysteresisTracker.ControllerFamilyChanged += OnHysteresisControllerFamilyChanged;
    }

    /// <summary>
    ///     判定两条绑定在启用逻辑键伴生纯物理键兜底模式时是否会触发同一底层物理按键冲突（纯托管可测核心）。
    /// </summary>
    /// <param name="left">左侧绑定描述。</param>
    /// <param name="right">右侧绑定描述。</param>
    /// <returns>完全相等或逻辑键的伴生纯物理键与另一侧绑定重合时返回 <see langword="true" />。</returns>
    internal static bool AreBindingsConflictingWithPhysicalFallback(
        InputBindingDescriptor left,
        InputBindingDescriptor right)
    {
        if (left.DeviceKind != right.DeviceKind ||
            left.BindingKind != right.BindingKind ||
            !Nullable.Equals(left.AxisDirection, right.AxisDirection))
        {
            return false;
        }

        if (string.Equals(left.Code, right.Code, StringComparison.Ordinal))
        {
            return true;
        }

        if (left.DeviceKind != InputDeviceKind.KeyboardMouse || left.BindingKind != InputBindingKind.Key)
        {
            return false;
        }

        var leftFallback = GodotInputBindingCodec.TryCreatePhysicalFallbackDescriptor(left);
        if (leftFallback is not null && string.Equals(leftFallback.Code, right.Code, StringComparison.Ordinal))
        {
            return true;
        }

        var rightFallback = GodotInputBindingCodec.TryCreatePhysicalFallbackDescriptor(right);
        return rightFallback is not null && string.Equals(left.Code, rightFallback.Code, StringComparison.Ordinal);
    }

    private static InputRebindOptions? CreateEffectiveOptions(InputRebindOptions? options)
    {
        if (options is not GodotInputRebindOptions { AppendPhysicalKeyFallbackForLogicalKeys: true } godotOptions)
        {
            return options;
        }

        var customConflict = godotOptions.AreBindingsConflicting;
        var customReserved = godotOptions.IsReserved;
        return new InputRebindOptions
        {
            SingleBindingPerAction = godotOptions.SingleBindingPerAction,
            AllowedActions = godotOptions.AllowedActions,
            AllowedDeviceKinds = godotOptions.AllowedDeviceKinds,
            ReservedBindings = godotOptions.ReservedBindings,
            AreActionsMutuallyExclusive = godotOptions.AreActionsMutuallyExclusive,
            IsReserved = customReserved is null
                ? null
                : binding => customReserved(binding) ||
                             (GodotInputBindingCodec.TryCreatePhysicalFallbackDescriptor(binding) is { } fallback &&
                              customReserved(fallback)),
            AreBindingsConflicting = customConflict is null
                ? AreBindingsConflictingWithPhysicalFallback
                : (left, right) => AreBindingsConflictingWithPhysicalFallback(left, right) ||
                                   customConflict(left, right),
        };
    }

    /// <inheritdoc />
    public event EventHandler? BindingsChanged;

    /// <summary>当经由迟滞追踪器触发的活跃输入设备类型切换时触发。</summary>
    public event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged;

    /// <summary>当活跃手柄键位提示布局家族（含热插拔变化）变更时触发。</summary>
    public event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ControllerFamilyChanged;

    /// <inheritdoc />
    public InputDeviceContext CurrentDevice => _deviceTracker.CurrentDevice;

    /// <summary>获取当前活跃的手柄键位提示布局家族（Xbox/Steam Deck、PlayStation 或 Nintendo）。</summary>
    public ControllerGlyphFamily ActiveControllerFamily => _hysteresisTracker.ActiveControllerFamily;

    /// <summary>获取内置的迟滞设备与热插拔手柄布局追踪器。</summary>
    public GodotInputDeviceHysteresisTracker DeviceHysteresisTracker => _hysteresisTracker;

    /// <summary>获取初始化当前存储时生效的重绑作用域与保留键选项（未配置时为 <see langword="null" />）。</summary>
    public InputRebindOptions? RebindOptions => _options;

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

    /// <summary>
    ///     在指定绑定槽位（主键槽位 <c>0</c> 或次键槽位 <c>&gt;= 1</c>）上执行无重复冲突互换重绑，
    ///     仅将实际变更的动作同步回底层 Godot <c>InputMap</c>。
    /// </summary>
    /// <param name="actionName">目标动作名称。</param>
    /// <param name="binding">新的输入绑定描述。</param>
    /// <param name="slotIndex">目标槽位索引（<c>0</c> 表示主绑定，<c>1</c> 表示第一副绑定；默认 <c>0</c>）。</param>
    /// <param name="swapIfTaken">冲突时是否自动互换；为 <see langword="false" /> 时仅探测冲突并拒绝修改。</param>
    /// <returns>包含是否实际变更、冲突/互换动作名与前后绑定的重绑结果。</returns>
    public InputRebindResult RebindWithConflictSwap(
        string actionName,
        InputBindingDescriptor binding,
        int slotIndex = 0,
        bool swapIfTaken = true)
    {
        ReloadFromBackend();
        var before = _state.ExportSnapshot();
        var result = _state.RebindWithConflictSwap(actionName, binding, slotIndex, swapIfTaken);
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

    /// <summary>
    ///     导出作用域内相对默认基线发生任意槽位变化（包含主绑定与副绑定）的完整绑定列表覆盖表。
    /// </summary>
    /// <returns>动作名称到完整绑定列表的只读字典。</returns>
    public IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides()
    {
        ReloadFromBackend();
        return _state.ExportAllSlotOverrides();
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

    /// <summary>
    ///     应用全槽位（主绑定与副绑定）覆盖表并仅将实际变更的动作增量写回底层 Godot <c>InputMap</c>。
    /// </summary>
    /// <param name="slotOverrides">动作名称到完整绑定列表的映射。</param>
    /// <exception cref="ArgumentNullException"><paramref name="slotOverrides" /> 为 <see langword="null" /> 时抛出。</exception>
    public void ApplyAllSlotOverrides(IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> slotOverrides)
    {
        ArgumentNullException.ThrowIfNull(slotOverrides);

        ReloadFromBackend();
        var before = _state.ExportSnapshot();
        _state.ApplyAllSlotOverrides(slotOverrides);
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
    ///     当通过 <see cref="GodotInputRebindOptions.AppendPhysicalKeyFallbackForLogicalKeys" /> 启用了物理键兜底模式时，
    ///     为作用域内尚未经重绑改写且缺少伴生纯物理键事件的默认逻辑键动作非破坏性地补齐兜底事件（不触发 <see cref="BindingsChanged" />）。
    /// </summary>
    /// <returns>本次实际补齐了伴生纯物理键事件的动作数量；未启用兜底模式或全部动作已齐全时返回 <c>0</c>。</returns>
    public int EnsurePhysicalKeyFallbacks() =>
        EnsurePhysicalKeyFallbacks(actionFilter: null);

    /// <summary>
    ///     按附加作用域过滤器（与存储自身 <see cref="InputRebindOptions.AllowedActions" /> 取交集）补齐默认逻辑键的伴生纯物理键兜底事件。
    /// </summary>
    /// <param name="actionFilter">可选附加动作过滤谓词（例如来自 <see cref="ScopedInputBindingsApplicator.IsActionInScope" />）。</param>
    /// <returns>本次实际补齐了伴生纯物理键事件的动作数量。</returns>
    internal int EnsurePhysicalKeyFallbacks(Func<string, bool>? actionFilter)
    {
        return _backend is GodotInputMapBackend.IPhysicalKeyFallbackBackend fallbackBackend
            ? fallbackBackend.EnsurePhysicalKeyFallbacks(
                _options?.AllowedActions,
                _options?.AreActionsMutuallyExclusive,
                actionFilter)
            : 0;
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
            options: _effectiveOptions,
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

    /// <summary>
    ///     使用带迟滞滤波的规则（摇杆 <c>0.35f</c>、鼠标位移 <c>144px²</c>）从原生输入事件更新活跃设备与手柄布局家族，
    ///     有效避免摇杆轻微漂移或鼠标微颤导致 UI 图标闪烁。
    /// </summary>
    /// <param name="inputEvent">原生输入事件。</param>
    /// <returns>若触发设备切换或手柄家族变更返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Inspects native Godot InputEvent instances.")]
    public bool UpdateDeviceFromInputWithHysteresis(InputEvent inputEvent)
    {
        var changed = _hysteresisTracker.ProcessInputEvent(inputEvent);
        if (changed)
        {
            _deviceTracker.Update(_hysteresisTracker.CurrentDevice);
        }

        return changed;
    }

    /// <summary>
    ///     转发手柄热插拔事件以同步已连接手柄的控制器布局家族并在必要时触发 <see cref="ControllerFamilyChanged" />。
    /// </summary>
    /// <param name="device">手柄设备索引。</param>
    /// <param name="connected">连接为 <see langword="true" />，断开为 <see langword="false" />。</param>
    /// <param name="joyName">可选手柄展示名称。</param>
    /// <param name="joyGuid">可选手柄 SDL GUID。</param>
    public void NotifyJoyConnectionChanged(long device, bool connected, string? joyName = null, string? joyGuid = null)
    {
        _hysteresisTracker.HandleJoyConnectionChanged(device, connected, joyName, joyGuid);
    }

    /// <summary>
    ///     订阅 Godot <c>Input.JoyConnectionChanged</c> 信号以自动跟踪手柄热插拔布局家族，返回释放时自动退订的句柄。
    /// </summary>
    /// <returns>退订句柄。</returns>
    [ExcludeFromCodeCoverage(Justification = "Subscribes to live Godot Input.JoyConnectionChanged signal.")]
    public IDisposable AttachJoyConnectionChanged() => _hysteresisTracker.AttachJoyConnectionChanged();

    private void OnHysteresisDeviceChanged(object? sender, InputDeviceChangedEventArgs args)
    {
        _deviceTracker.Update(args.Device);
        DeviceChanged?.Invoke(this, args);
    }

    private void OnHysteresisControllerFamilyChanged(object? sender, ControllerGlyphFamilyChangedEventArgs args)
    {
        ControllerFamilyChanged?.Invoke(this, args);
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
