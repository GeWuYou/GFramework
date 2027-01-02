// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Abstractions.Property;
using GFramework.Core.Abstractions.StateManagement;

namespace GFramework.Godot.UI;

/// <summary>
///     基于 <see cref="UiSubscriptionScope" /> 的薄型响应式绑定适配器：
///     面向设置页、元进度与商店等慢速状态，将 <see cref="IReadonlyBindableProperty{T}" />、<see cref="IBindableProperty{T}" />、
///     <see cref="IReadonlyStore{TState}" /> 切片选择器与 <see cref="ILocalizationService" /> 以可重绑方式绑定到原生 Godot 控件；
///     所有原生控件写入均确保在宿主 UI 线程上派发，并在退树或解绑后自动丢弃迟到的跨线程排队回调。
/// </summary>
public static class UiReactiveBindingExtensions
{
    /// <summary>以可重绑方式订阅只读可绑定属性，并在首次挂载及每次重绑时立即派发当前值。</summary>
    /// <typeparam name="T">属性值类型。</typeparam>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="property">只读可绑定属性。</param>
    /// <param name="onValue">值到达回调。</param>
    /// <returns>当前订阅作用域以便链式调用。</returns>
    public static UiSubscriptionScope Bind<T>(
        this UiSubscriptionScope scope,
        IReadonlyBindableProperty<T> property,
        Action<T> onValue)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(onValue);
        return scope.AddRebindable(() => property.RegisterWithInitValue(onValue));
    }

    /// <summary>将只读可绑定属性格式化后单向绑定至 <see cref="Label.Text" />（跨线程变更自动切回 UI 线程，解绑后丢弃迟到更新）。</summary>
    /// <typeparam name="T">属性值类型。</typeparam>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="property">只读可绑定属性。</param>
    /// <param name="label">目标标签控件。</param>
    /// <param name="formatter">可选格式化委托；为空时调用 <c>ToString()</c>。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Label.Text property.")]
    public static UiSubscriptionScope BindText<T>(
        this UiSubscriptionScope scope,
        IReadonlyBindableProperty<T> property,
        Label label,
        Func<T, string>? formatter = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(label);
        return BindToGodotControl(
            scope,
            property,
            label,
            value => label.Text = formatter is not null ? formatter(value) : value?.ToString() ?? string.Empty);
    }

    /// <summary>将布尔可绑定属性单向绑定至 <see cref="CanvasItem.Visible" />（跨线程变更自动切回 UI 线程，解绑后丢弃迟到更新）。</summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="property">布尔只读可绑定属性。</param>
    /// <param name="item">目标可见画布项。</param>
    /// <param name="invert">是否取反显示（为 <see langword="true" /> 时属性为假才显示）。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot CanvasItem.Visible property.")]
    public static UiSubscriptionScope BindVisible(
        this UiSubscriptionScope scope,
        IReadonlyBindableProperty<bool> property,
        CanvasItem item,
        bool invert = false)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(item);
        return BindToGodotControl(
            scope,
            property,
            item,
            value => item.Visible = invert ? !value : value);
    }

    /// <summary>将布尔可绑定属性与切换按钮（如 <see cref="CheckButton" /> / <see cref="CheckBox" />）建立主线程安全的防重入双向绑定。</summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="property">可读写布尔属性。</param>
    /// <param name="toggle">目标切换按钮。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Wires live Godot BaseButton.Toggled signal.")]
    public static UiSubscriptionScope BindTwoWay(
        this UiSubscriptionScope scope,
        IBindableProperty<bool> property,
        BaseButton toggle)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(toggle);

        return scope.AddRebindable(() =>
        {
            var gate = new UiDispatchGate();
            var syncing = false;
            var propHandle = property.RegisterWithInitValue(value =>
                gate.Dispatch(toggle, () =>
                {
                    if (syncing)
                    {
                        return;
                    }

                    syncing = true;
                    try
                    {
                        toggle.SetPressedNoSignal(value);
                    }
                    finally
                    {
                        syncing = false;
                    }
                }));

            void OnToggled(bool pressed)
            {
                if (syncing)
                {
                    return;
                }

                syncing = true;
                try
                {
                    gate.AdvanceSequence();
                    property.Value = pressed;
                }
                finally
                {
                    syncing = false;
                }
            }

            toggle.Toggled += OnToggled;
            return new ActionDisposable(() =>
            {
                gate.Cancel();
                propHandle.Dispose();
                if (GodotObject.IsInstanceValid(toggle))
                {
                    toggle.Toggled -= OnToggled;
                }
            });
        });
    }

    /// <summary>将双精度可绑定属性与 <see cref="global::Godot.Range" /> 建立主线程安全的防重入双向绑定。</summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="property">可读写双精度属性。</param>
    /// <param name="range">目标数值范围控件。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Wires live Godot Range.ValueChanged signal.")]
    public static UiSubscriptionScope BindTwoWay(
        this UiSubscriptionScope scope,
        IBindableProperty<double> property,
        global::Godot.Range range) =>
        BindRangeTwoWayCore(scope, property, range, static v => v, static d => d);

    /// <summary>将单精度可绑定属性与 <see cref="global::Godot.Range" /> 建立主线程安全的防重入双向绑定。</summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="property">可读写单精度属性。</param>
    /// <param name="range">目标数值范围控件。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Wires live Godot Range.ValueChanged signal.")]
    public static UiSubscriptionScope BindTwoWay(
        this UiSubscriptionScope scope,
        IBindableProperty<float> property,
        global::Godot.Range range) =>
        BindRangeTwoWayCore(scope, property, range, static v => v, static d => (float)d);

    /// <summary>
    ///     基于切片选择器订阅 <see cref="IReadonlyStore{TState}" />：仅在首次挂载/重绑以及所选切片相对上次值实际变化时触发回调，
    ///     过滤无关状态分支更新引发的无效界面重绘。
    /// </summary>
    /// <typeparam name="TState">Store 状态根类型。</typeparam>
    /// <typeparam name="TSlice">关注的状态切片类型。</typeparam>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="store">只读状态容器。</param>
    /// <param name="selector">从状态根提取切片的纯函数。</param>
    /// <param name="onChanged">切片变化时的回调。</param>
    /// <param name="comparer">可选切片相等比较器。</param>
    /// <returns>当前订阅作用域。</returns>
    public static UiSubscriptionScope BindSelected<TState, TSlice>(
        this UiSubscriptionScope scope,
        IReadonlyStore<TState> store,
        Func<TState, TSlice> selector,
        Action<TSlice> onChanged,
        IEqualityComparer<TSlice>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(selector);
        ArgumentNullException.ThrowIfNull(onChanged);

        var effectiveComparer = comparer ?? EqualityComparer<TSlice>.Default;
        return scope.AddRebindable(() =>
        {
            var hasLast = false;
            TSlice last = default!;
            return store.SubscribeWithInitValue(state =>
            {
                var next = selector(state);
                if (hasLast && effectiveComparer.Equals(last, next))
                {
                    return;
                }

                last = next;
                hasLast = true;
                onChanged(next);
            });
        });
    }

    /// <summary>以零装箱方式将本地化键绑定至 <see cref="Label.Text" />，语言切换与保留视图重入树时自动在 UI 线程刷新。</summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="localization">本地化服务。</param>
    /// <param name="label">目标标签控件。</param>
    /// <param name="key">本地化键。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Label.Text property.")]
    public static UiSubscriptionScope BindLocalizedText(
        this UiSubscriptionScope scope,
        ILocalizationService localization,
        Label label,
        string key)
    {
        ArgumentNullException.ThrowIfNull(label);
        return BindLocalizedCore(scope, localization, label, key, text => label.Text = text, argumentsProvider: null);
    }

    /// <summary>
    ///     将本地化键与动态格式化参数提供器绑定至 <see cref="Label.Text" />，在首次挂载、语言切换及保留视图重入树时重新求值参数并在 UI 线程刷新。
    /// </summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="localization">本地化服务。</param>
    /// <param name="label">目标标签控件。</param>
    /// <param name="key">本地化键。</param>
    /// <param name="argumentsProvider">每次刷新时提供复合格式化参数的委托。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Label.Text property.")]
    public static UiSubscriptionScope BindLocalizedText(
        this UiSubscriptionScope scope,
        ILocalizationService localization,
        Label label,
        string key,
        Func<object?[]> argumentsProvider)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(argumentsProvider);
        return BindLocalizedCore(scope, localization, label, key, text => label.Text = text, argumentsProvider);
    }

    /// <summary>以零装箱方式将本地化键绑定至 <see cref="Button.Text" />，语言切换与保留视图重入树时自动在 UI 线程刷新。</summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="localization">本地化服务。</param>
    /// <param name="button">目标按钮控件。</param>
    /// <param name="key">本地化键。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Button.Text property.")]
    public static UiSubscriptionScope BindLocalizedText(
        this UiSubscriptionScope scope,
        ILocalizationService localization,
        Button button,
        string key)
    {
        ArgumentNullException.ThrowIfNull(button);
        return BindLocalizedCore(scope, localization, button, key, text => button.Text = text, argumentsProvider: null);
    }

    /// <summary>
    ///     将本地化键与动态格式化参数提供器绑定至 <see cref="Button.Text" />，在首次挂载、语言切换及保留视图重入树时重新求值参数并在 UI 线程刷新。
    /// </summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="localization">本地化服务。</param>
    /// <param name="button">目标按钮控件。</param>
    /// <param name="key">本地化键。</param>
    /// <param name="argumentsProvider">每次刷新时提供复合格式化参数的委托。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Button.Text property.")]
    public static UiSubscriptionScope BindLocalizedText(
        this UiSubscriptionScope scope,
        ILocalizationService localization,
        Button button,
        string key,
        Func<object?[]> argumentsProvider)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(argumentsProvider);
        return BindLocalizedCore(scope, localization, button, key, text => button.Text = text, argumentsProvider);
    }

    /// <summary>以零装箱方式将本地化键绑定至 <see cref="RichTextLabel.Text" />，语言切换与保留视图重入树时自动在 UI 线程刷新。</summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="localization">本地化服务。</param>
    /// <param name="richTextLabel">目标富文本标签控件。</param>
    /// <param name="key">本地化键。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot RichTextLabel.Text property.")]
    public static UiSubscriptionScope BindLocalizedText(
        this UiSubscriptionScope scope,
        ILocalizationService localization,
        RichTextLabel richTextLabel,
        string key)
    {
        ArgumentNullException.ThrowIfNull(richTextLabel);
        return BindLocalizedCore(
            scope,
            localization,
            richTextLabel,
            key,
            text => richTextLabel.Text = text,
            argumentsProvider: null);
    }

    /// <summary>
    ///     将本地化键与动态格式化参数提供器绑定至 <see cref="RichTextLabel.Text" />，在首次挂载、语言切换及保留视图重入树时重新求值参数并在 UI 线程刷新。
    /// </summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="localization">本地化服务。</param>
    /// <param name="richTextLabel">目标富文本标签控件。</param>
    /// <param name="key">本地化键。</param>
    /// <param name="argumentsProvider">每次刷新时提供复合格式化参数的委托。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot RichTextLabel.Text property.")]
    public static UiSubscriptionScope BindLocalizedText(
        this UiSubscriptionScope scope,
        ILocalizationService localization,
        RichTextLabel richTextLabel,
        string key,
        Func<object?[]> argumentsProvider)
    {
        ArgumentNullException.ThrowIfNull(richTextLabel);
        ArgumentNullException.ThrowIfNull(argumentsProvider);
        return BindLocalizedCore(
            scope,
            localization,
            richTextLabel,
            key,
            text => richTextLabel.Text = text,
            argumentsProvider);
    }

    /// <summary>以零装箱方式将本地化键绑定至 <see cref="Control.TooltipText" />，语言切换与保留视图重入树时自动在 UI 线程刷新。</summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="localization">本地化服务。</param>
    /// <param name="control">目标控件。</param>
    /// <param name="key">本地化键。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control.TooltipText property.")]
    public static UiSubscriptionScope BindLocalizedTooltip(
        this UiSubscriptionScope scope,
        ILocalizationService localization,
        Control control,
        string key)
    {
        ArgumentNullException.ThrowIfNull(control);
        return BindLocalizedCore(scope, localization, control, key, text => control.TooltipText = text, argumentsProvider: null);
    }

    /// <summary>
    ///     将本地化键与动态格式化参数提供器绑定至 <see cref="Control.TooltipText" />，语言切换与保留视图重入树时自动在 UI 线程刷新。
    /// </summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="localization">本地化服务。</param>
    /// <param name="control">目标控件。</param>
    /// <param name="key">本地化键。</param>
    /// <param name="argumentsProvider">每次刷新时提供复合格式化参数的委托。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control.TooltipText property.")]
    public static UiSubscriptionScope BindLocalizedTooltip(
        this UiSubscriptionScope scope,
        ILocalizationService localization,
        Control control,
        string key,
        Func<object?[]> argumentsProvider)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(argumentsProvider);
        return BindLocalizedCore(scope, localization, control, key, text => control.TooltipText = text, argumentsProvider);
    }

    [ExcludeFromCodeCoverage(Justification = "Dispatches live Godot Control property updates on UI thread.")]
    private static UiSubscriptionScope BindToGodotControl<TValue, TTarget>(
        UiSubscriptionScope scope,
        IReadonlyBindableProperty<TValue> property,
        TTarget target,
        Action<TValue> applyOnUiThread)
        where TTarget : GodotObject
    {
        return scope.AddRebindable(() =>
        {
            var gate = new UiDispatchGate();
            var handle = property.RegisterWithInitValue(value =>
                gate.Dispatch(target, () => applyOnUiThread(value)));
            return new ActionDisposable(() =>
            {
                gate.Cancel();
                handle.Dispose();
            });
        });
    }

    [ExcludeFromCodeCoverage(Justification = "Wires live Godot Range.ValueChanged signal on UI thread.")]
    private static UiSubscriptionScope BindRangeTwoWayCore<TValue>(
        UiSubscriptionScope scope,
        IBindableProperty<TValue> property,
        global::Godot.Range range,
        Func<TValue, double> toDouble,
        Func<double, TValue> fromDouble)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(range);

        return scope.AddRebindable(() =>
        {
            var gate = new UiDispatchGate();
            var syncing = false;
            var propHandle = property.RegisterWithInitValue(value =>
                gate.Dispatch(range, () =>
                {
                    if (syncing)
                    {
                        return;
                    }

                    syncing = true;
                    try
                    {
                        range.SetValueNoSignal(toDouble(value));
                    }
                    finally
                    {
                        syncing = false;
                    }
                }));

            void OnValueChanged(double next)
            {
                if (syncing)
                {
                    return;
                }

                syncing = true;
                try
                {
                    gate.AdvanceSequence();
                    property.Value = fromDouble(next);
                }
                finally
                {
                    syncing = false;
                }
            }

            range.ValueChanged += OnValueChanged;
            return new ActionDisposable(() =>
            {
                gate.Cancel();
                propHandle.Dispose();
                if (GodotObject.IsInstanceValid(range))
                {
                    range.ValueChanged -= OnValueChanged;
                }
            });
        });
    }

    [ExcludeFromCodeCoverage(Justification = "Dispatches live Godot localized text updates on UI thread.")]
    private static UiSubscriptionScope BindLocalizedCore(
        UiSubscriptionScope scope,
        ILocalizationService localization,
        GodotObject target,
        string key,
        Action<string> applyText,
        Func<object?[]>? argumentsProvider) =>
        BindLocalizedTargetCore(
            scope,
            localization,
            () => GodotObject.IsInstanceValid(target),
            key,
            applyText,
            argumentsProvider);

    /// <summary>
    ///     提供可无原生引擎测试的响应式本地化绑定核心（含动态参数求值、语言切换刷新与离树/重绑生命周期管理）。
    /// </summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="localization">本地化服务。</param>
    /// <param name="isAlive">目标对象存活探测委托。</param>
    /// <param name="key">本地化翻译键。</param>
    /// <param name="applyText">写入本地化文本的回调。</param>
    /// <param name="argumentsProvider">可选动态格式化参数提供器。</param>
    /// <returns>当前订阅作用域。</returns>
    internal static UiSubscriptionScope BindLocalizedTargetCore(
        UiSubscriptionScope scope,
        ILocalizationService localization,
        Func<bool> isAlive,
        string key,
        Action<string> applyText,
        Func<object?[]>? argumentsProvider = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(isAlive);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(applyText);

        return scope.AddRebindable(() =>
        {
            var gate = new UiDispatchGate();
            var initial = ResolveText(localization, key, argumentsProvider);
            void OnLocaleChanged(object? sender, LocaleChangedEventArgs args)
            {
                var updated = ResolveText(localization, key, argumentsProvider);
                gate.Dispatch(isAlive, () => applyText(updated));
            }

            localization.LocaleChanged += OnLocaleChanged;
            gate.Dispatch(isAlive, () => applyText(initial));
            return new ActionDisposable(() =>
            {
                gate.Cancel();
                localization.LocaleChanged -= OnLocaleChanged;
            });
        });
    }

    private static string ResolveText(
        ILocalizationService localization,
        string key,
        Func<object?[]>? argumentsProvider)
    {
        if (argumentsProvider is not null)
        {
            return localization.Get(key, argumentsProvider() ?? []);
        }

        return localization.TryGet(key, out var text) ? text : localization.Get(key);
    }

    /// <summary>
    ///     记录订阅建立时的宿主 UI 线程与同步上下文，以单调递增序号保证较早排队的跨线程推送不会覆盖更新的同步 UI 写入，
    ///     并在退树或解绑后自动丢弃全部迟到任务。
    /// </summary>
    internal sealed class UiDispatchGate(int uiThreadId, SynchronizationContext? syncContext)
    {
        private readonly int _uiThreadId = uiThreadId;
        private readonly SynchronizationContext? _syncContext = syncContext;
        private int _cancelled;
        private long _sequence;

        public UiDispatchGate()
            : this(System.Environment.CurrentManagedThreadId, SynchronizationContext.Current)
        {
        }

        public void Cancel()
        {
            Volatile.Write(ref _cancelled, 1);
            _ = Interlocked.Increment(ref _sequence);
        }

        public void AdvanceSequence() => _ = Interlocked.Increment(ref _sequence);

        [ExcludeFromCodeCoverage(Justification = "Checks live GodotObject.IsInstanceValid before applying control mutation.")]
        public void Dispatch(GodotObject target, Action mutation) =>
            Dispatch(() => GodotObject.IsInstanceValid(target), mutation);

        public void Dispatch(Func<bool> isAlive, Action mutation)
        {
            if (Volatile.Read(ref _cancelled) != 0)
            {
                return;
            }

            var seq = Interlocked.Increment(ref _sequence);
            if (System.Environment.CurrentManagedThreadId == _uiThreadId)
            {
                ApplyIfCurrent(seq, isAlive, mutation);
                return;
            }

            if (_syncContext is not null)
            {
                _syncContext.Post(_ => ApplyIfCurrent(seq, isAlive, mutation), state: null);
                return;
            }

            DispatchDeferred(seq, isAlive, mutation);
        }

        private void ApplyIfCurrent(long seq, Func<bool> isAlive, Action mutation)
        {
            if (Volatile.Read(ref _cancelled) == 0 &&
                Volatile.Read(ref _sequence) == seq &&
                isAlive())
            {
                mutation();
            }
        }

        [ExcludeFromCodeCoverage(Justification = "Marshals off-thread updates via Godot Callable.CallDeferred when no SynchronizationContext is captured.")]
        private void DispatchDeferred(long seq, Func<bool> isAlive, Action mutation) =>
            Callable.From(() => ApplyIfCurrent(seq, isAlive, mutation)).CallDeferred();
    }
}
