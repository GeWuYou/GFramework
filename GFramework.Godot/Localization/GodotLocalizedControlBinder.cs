// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Godot.Localization;

/// <summary>
///     将 Godot UI 控件（<see cref="Label" />、<see cref="Button" />、<see cref="RichTextLabel" /> 等）
///     或任意文本应用目标绑定到本地化键或 <see cref="LocalizedMessage" />，
///     在语言切换（<see cref="ILocalizationService.LocaleChanged" />）时自动刷新并在控件失效或离树时清理绑定。
/// </summary>
public sealed class GodotLocalizedControlBinder : IDisposable
{
    private readonly ILocalizationService _localization;
    private readonly Dictionary<object, BindingEntry> _bindings = new(ReferenceEqualityComparer.Instance);
    private readonly List<object> _order = [];
    private bool _disposed;

    /// <summary>
    ///     使用指定本地化服务初始化控件本地化绑定器并订阅语言变更事件。
    /// </summary>
    /// <param name="localization">本地化服务实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="localization" /> 为 <see langword="null" /> 时抛出。</exception>
    public GodotLocalizedControlBinder(ILocalizationService localization)
    {
        _localization = localization ?? throw new ArgumentNullException(nameof(localization));
        _localization.LocaleChanged += OnLocaleChanged;
    }

    /// <summary>
    ///     获取当前仍在追踪中的绑定条目数量。
    /// </summary>
    public int BindingCount => _bindings.Count;

    /// <summary>
    ///     将任意目标对象绑定到指定本地化键与文本写入委托，并立即应用一次当前语言文本。
    /// </summary>
    /// <param name="target">作为绑定身份键的目标对象（重复绑定同一目标会覆盖旧绑定）。</param>
    /// <param name="key">本地化翻译键。</param>
    /// <param name="applyText">将解析后的本地化文本写入目标的回调。</param>
    /// <param name="argumentsProvider">可选的动态格式化参数提供器，在每次刷新时求值。</param>
    /// <param name="isAlive">可选存活探测回调；返回 <see langword="false" /> 时自动摘除绑定。</param>
    /// <exception cref="ArgumentNullException">必填引用参数为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或空白时抛出。</exception>
    /// <exception cref="ObjectDisposedException">绑定器已释放时抛出。</exception>
    public void BindCustom(
        object target,
        string key,
        Action<string> applyText,
        Func<object?[]>? argumentsProvider = null,
        Func<bool>? isAlive = null)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(target);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(applyText);

        BindCore(
            target,
            () => argumentsProvider is null
                ? _localization.Get(key)
                : _localization.Get(key, argumentsProvider() ?? []),
            applyText,
            isAlive);
    }

    /// <summary>
    ///     将任意目标对象绑定到动态 <see cref="LocalizedMessage" /> 提供器，并立即应用一次当前语言文本。
    /// </summary>
    /// <param name="target">作为绑定身份键的目标对象。</param>
    /// <param name="messageProvider">在每次刷新时返回结构化本地化消息的委托。</param>
    /// <param name="applyText">将解析后的文本写入目标的回调。</param>
    /// <param name="isAlive">可选存活探测回调；返回 <see langword="false" /> 时自动摘除绑定。</param>
    /// <exception cref="ArgumentNullException">必填引用参数为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ObjectDisposedException">绑定器已释放时抛出。</exception>
    public void BindMessage(
        object target,
        Func<LocalizedMessage> messageProvider,
        Action<string> applyText,
        Func<bool>? isAlive = null)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(messageProvider);
        ArgumentNullException.ThrowIfNull(applyText);

        BindCore(
            target,
            () => _localization.Get(messageProvider()),
            applyText,
            isAlive);
    }

    /// <summary>将 <see cref="Label" /> 绑定到本地化键并在离树时自动解绑。</summary>
    /// <param name="label">目标标签控件。</param>
    /// <param name="key">本地化翻译键。</param>
    /// <param name="argumentsProvider">可选格式化参数提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Label control and TreeExited signal runtime.")]
    public void BindLabel(Label label, string key, Func<object?[]>? argumentsProvider = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        BindControlWithLifecycle(label, key, text => label.Text = text, argumentsProvider);
    }

    /// <summary>将 <see cref="Label" /> 绑定到结构化本地化消息并在离树时自动解绑。</summary>
    /// <param name="label">目标标签控件。</param>
    /// <param name="messageProvider">本地化消息提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Label control and TreeExited signal runtime.")]
    public void BindLabel(Label label, Func<LocalizedMessage> messageProvider)
    {
        ArgumentNullException.ThrowIfNull(label);
        BindControlMessageWithLifecycle(label, messageProvider, text => label.Text = text);
    }

    /// <summary>将 <see cref="Button" /> 绑定到本地化键并在离树时自动解绑。</summary>
    /// <param name="button">目标按钮控件。</param>
    /// <param name="key">本地化翻译键。</param>
    /// <param name="argumentsProvider">可选格式化参数提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Button control and TreeExited signal runtime.")]
    public void BindButton(Button button, string key, Func<object?[]>? argumentsProvider = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        BindControlWithLifecycle(button, key, text => button.Text = text, argumentsProvider);
    }

    /// <summary>将 <see cref="Button" /> 绑定到结构化本地化消息并在离树时自动解绑。</summary>
    /// <param name="button">目标按钮控件。</param>
    /// <param name="messageProvider">本地化消息提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Button control and TreeExited signal runtime.")]
    public void BindButton(Button button, Func<LocalizedMessage> messageProvider)
    {
        ArgumentNullException.ThrowIfNull(button);
        BindControlMessageWithLifecycle(button, messageProvider, text => button.Text = text);
    }

    /// <summary>将 <see cref="RichTextLabel" /> 绑定到本地化键并在离树时自动解绑。</summary>
    /// <param name="label">目标富文本标签控件。</param>
    /// <param name="key">本地化翻译键。</param>
    /// <param name="argumentsProvider">可选格式化参数提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot RichTextLabel control and TreeExited signal runtime.")]
    public void BindRichTextLabel(RichTextLabel label, string key, Func<object?[]>? argumentsProvider = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        BindControlWithLifecycle(label, key, text => label.Text = text, argumentsProvider);
    }

    /// <summary>将 <see cref="RichTextLabel" /> 绑定到结构化本地化消息并在离树时自动解绑。</summary>
    /// <param name="label">目标富文本标签控件。</param>
    /// <param name="messageProvider">本地化消息提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot RichTextLabel control and TreeExited signal runtime.")]
    public void BindRichTextLabel(RichTextLabel label, Func<LocalizedMessage> messageProvider)
    {
        ArgumentNullException.ThrowIfNull(label);
        BindControlMessageWithLifecycle(label, messageProvider, text => label.Text = text);
    }

    /// <summary>
    ///     按具体控件类型将受支持的 Godot 控件（<see cref="Label" />、<see cref="Button" />、
    ///     <see cref="RichTextLabel" /> 或 <see cref="LinkButton" />）绑定到本地化键。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="key">本地化翻译键。</param>
    /// <param name="argumentsProvider">可选格式化参数提供器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="control" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="NotSupportedException">控件类型不受内置文本绑定支持时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    public void BindControl(Control control, string key, Func<object?[]>? argumentsProvider = null)
    {
        ArgumentNullException.ThrowIfNull(control);
        switch (control)
        {
            case Label label:
                BindLabel(label, key, argumentsProvider);
                return;
            case Button button:
                BindButton(button, key, argumentsProvider);
                return;
            case RichTextLabel richTextLabel:
                BindRichTextLabel(richTextLabel, key, argumentsProvider);
                return;
            case LinkButton linkButton:
                BindControlWithLifecycle(linkButton, key, text => linkButton.Text = text, argumentsProvider);
                return;
            default:
                throw new NotSupportedException(
                    $"Control type '{control.GetType().Name}' is not directly supported. Use BindCustom instead.");
        }
    }

    /// <summary>
    ///     解除指定目标对象的本地化绑定。
    /// </summary>
    /// <param name="target">此前绑定的目标对象。</param>
    /// <returns>存在并成功移除时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool Unbind(object target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!_bindings.Remove(target, out var entry))
        {
            return false;
        }

        entry.Cleanup?.Invoke();
        _order.Remove(target);
        return true;
    }

    /// <summary>
    ///     清空所有已注册的控件本地化绑定。
    /// </summary>
    public void Clear()
    {
        foreach (var entry in _bindings.Values)
        {
            entry.Cleanup?.Invoke();
        }

        _bindings.Clear();
        _order.Clear();
    }

    /// <summary>
    ///     按注册顺序刷新全部存活绑定，并自动摘除已失效的目标条目。
    /// </summary>
    /// <returns>本次成功刷新文本的存活绑定数量。</returns>
    public int RefreshAll()
    {
        if (_disposed || _order.Count == 0)
        {
            return 0;
        }

        var updated = 0;
        var snapshot = _order.ToArray();
        foreach (var target in snapshot)
        {
            if (!_bindings.TryGetValue(target, out var entry))
            {
                continue;
            }

            if (entry.IsAlive is not null && !entry.IsAlive())
            {
                Unbind(target);
                continue;
            }

            entry.ApplyText(entry.ResolveText());
            updated++;
        }

        return updated;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _localization.LocaleChanged -= OnLocaleChanged;
        Clear();
    }

    private void BindCore(
        object target,
        Func<string> resolveText,
        Action<string> applyText,
        Func<bool>? isAlive,
        Action? cleanup = null)
    {
        if (_bindings.TryGetValue(target, out var existing))
        {
            existing.Cleanup?.Invoke();
        }
        else
        {
            _order.Add(target);
        }

        var entry = new BindingEntry(resolveText, applyText, isAlive, cleanup);
        _bindings[target] = entry;
        if (isAlive is null || isAlive())
        {
            applyText(resolveText());
        }
        else
        {
            Unbind(target);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control lifecycle runtime.")]
    private void BindControlWithLifecycle(
        Control control,
        string key,
        Action<string> applyText,
        Func<object?[]>? argumentsProvider)
    {
        ThrowIfDisposed();
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        void OnTreeExited() => Unbind(control);
        control.TreeExited += OnTreeExited;
        BindCore(
            control,
            () => argumentsProvider is null
                ? _localization.Get(key)
                : _localization.Get(key, argumentsProvider() ?? []),
            applyText,
            () => GodotObject.IsInstanceValid(control),
            () =>
            {
                if (GodotObject.IsInstanceValid(control))
                {
                    control.TreeExited -= OnTreeExited;
                }
            });
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control lifecycle runtime.")]
    private void BindControlMessageWithLifecycle(
        Control control,
        Func<LocalizedMessage> messageProvider,
        Action<string> applyText)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(messageProvider);
        void OnTreeExited() => Unbind(control);
        control.TreeExited += OnTreeExited;
        BindCore(
            control,
            () => _localization.Get(messageProvider()),
            applyText,
            () => GodotObject.IsInstanceValid(control),
            () =>
            {
                if (GodotObject.IsInstanceValid(control))
                {
                    control.TreeExited -= OnTreeExited;
                }
            });
    }

    private void OnLocaleChanged(object? sender, LocaleChangedEventArgs e)
    {
        RefreshAll();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    private sealed record BindingEntry(
        Func<string> ResolveText,
        Action<string> ApplyText,
        Func<bool>? IsAlive,
        Action? Cleanup);
}
