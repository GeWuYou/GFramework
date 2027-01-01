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
///     <see cref="IReadonlyStore{TState}" /> 切片选择器与 <see cref="ILocalizationService" /> 以可重绑方式绑定到原生 Godot 控件，
///     确保保留型弹窗退树自动解绑、再次入树自动恢复并同步最新值。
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

    /// <summary>将只读可绑定属性格式化后单向绑定至 <see cref="Label.Text" />。</summary>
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
        ArgumentNullException.ThrowIfNull(label);
        return scope.Bind(property, value =>
        {
            if (GodotObject.IsInstanceValid(label))
            {
                label.Text = formatter is not null ? formatter(value) : value?.ToString() ?? string.Empty;
            }
        });
    }

    /// <summary>将布尔可绑定属性单向绑定至 <see cref="CanvasItem.Visible" />。</summary>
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
        ArgumentNullException.ThrowIfNull(item);
        return scope.Bind(property, value =>
        {
            if (GodotObject.IsInstanceValid(item))
            {
                item.Visible = invert ? !value : value;
            }
        });
    }

    /// <summary>将布尔可绑定属性与切换按钮（如 <see cref="CheckButton" /> / <see cref="CheckBox" />）建立防重入双向绑定。</summary>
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
            var syncing = false;
            var propHandle = property.RegisterWithInitValue(value =>
            {
                if (syncing || !GodotObject.IsInstanceValid(toggle))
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
            });

            void OnToggled(bool pressed)
            {
                if (syncing)
                {
                    return;
                }

                syncing = true;
                try
                {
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
                propHandle.Dispose();
                if (GodotObject.IsInstanceValid(toggle))
                {
                    toggle.Toggled -= OnToggled;
                }
            });
        });
    }

    /// <summary>将双精度可绑定属性与 <see cref="global::Godot.Range" />（如 <see cref="HSlider" /> / <see cref="SpinBox" />）建立防重入双向绑定。</summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="property">可读写双精度属性。</param>
    /// <param name="range">目标数值范围控件。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Wires live Godot Range.ValueChanged signal.")]
    public static UiSubscriptionScope BindTwoWay(
        this UiSubscriptionScope scope,
        IBindableProperty<double> property,
        global::Godot.Range range)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(range);

        return scope.AddRebindable(() =>
        {
            var syncing = false;
            var propHandle = property.RegisterWithInitValue(value =>
            {
                if (syncing || !GodotObject.IsInstanceValid(range))
                {
                    return;
                }

                syncing = true;
                try
                {
                    range.SetValueNoSignal(value);
                }
                finally
                {
                    syncing = false;
                }
            });

            void OnValueChanged(double next)
            {
                if (syncing)
                {
                    return;
                }

                syncing = true;
                try
                {
                    property.Value = next;
                }
                finally
                {
                    syncing = false;
                }
            }

            range.ValueChanged += OnValueChanged;
            return new ActionDisposable(() =>
            {
                propHandle.Dispose();
                if (GodotObject.IsInstanceValid(range))
                {
                    range.ValueChanged -= OnValueChanged;
                }
            });
        });
    }

    /// <summary>将单精度可绑定属性与 <see cref="global::Godot.Range" /> 建立防重入双向绑定。</summary>
    /// <param name="scope">生命周期订阅作用域。</param>
    /// <param name="property">可读写单精度属性。</param>
    /// <param name="range">目标数值范围控件。</param>
    /// <returns>当前订阅作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Wires live Godot Range.ValueChanged signal.")]
    public static UiSubscriptionScope BindTwoWay(
        this UiSubscriptionScope scope,
        IBindableProperty<float> property,
        global::Godot.Range range)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(range);

        return scope.AddRebindable(() =>
        {
            var syncing = false;
            var propHandle = property.RegisterWithInitValue(value =>
            {
                if (syncing || !GodotObject.IsInstanceValid(range))
                {
                    return;
                }

                syncing = true;
                try
                {
                    range.SetValueNoSignal(value);
                }
                finally
                {
                    syncing = false;
                }
            });

            void OnValueChanged(double next)
            {
                if (syncing)
                {
                    return;
                }

                syncing = true;
                try
                {
                    property.Value = (float)next;
                }
                finally
                {
                    syncing = false;
                }
            }

            range.ValueChanged += OnValueChanged;
            return new ActionDisposable(() =>
            {
                propHandle.Dispose();
                if (GodotObject.IsInstanceValid(range))
                {
                    range.ValueChanged -= OnValueChanged;
                }
            });
        });
    }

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

    /// <summary>以零装箱方式将本地化键绑定至 <see cref="Label.Text" />，语言切换与保留视图重入树时自动刷新。</summary>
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
        return BindLocalizedCore(scope, localization, key, text =>
        {
            if (GodotObject.IsInstanceValid(label))
            {
                label.Text = text;
            }
        });
    }

    /// <summary>以零装箱方式将本地化键绑定至 <see cref="Button.Text" />，语言切换与保留视图重入树时自动刷新。</summary>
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
        return BindLocalizedCore(scope, localization, key, text =>
        {
            if (GodotObject.IsInstanceValid(button))
            {
                button.Text = text;
            }
        });
    }

    /// <summary>以零装箱方式将本地化键绑定至 <see cref="Control.TooltipText" />，语言切换与保留视图重入树时自动刷新。</summary>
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
        return BindLocalizedCore(scope, localization, key, text =>
        {
            if (GodotObject.IsInstanceValid(control))
            {
                control.TooltipText = text;
            }
        });
    }

    private static UiSubscriptionScope BindLocalizedCore(
        UiSubscriptionScope scope,
        ILocalizationService localization,
        string key,
        Action<string> applyText)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(applyText);

        return scope.AddRebindable(() =>
        {
            var initial = ResolveText(localization, key);
            void OnLocaleChanged(object? sender, LocaleChangedEventArgs args) =>
                applyText(ResolveText(localization, key));

            localization.LocaleChanged += OnLocaleChanged;
            applyText(initial);
            return new ActionDisposable(() => localization.LocaleChanged -= OnLocaleChanged);
        });
    }

    private static string ResolveText(ILocalizationService localization, string key) =>
        localization.TryGet(key, out var text) ? text : localization.Get(key);
}
