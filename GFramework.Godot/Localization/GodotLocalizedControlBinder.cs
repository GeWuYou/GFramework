// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Godot.Localization;

/// <summary>
///     将 Godot UI 控件（<see cref="Label" />、<see cref="Button" />、<see cref="RichTextLabel" />、<see cref="LinkButton" /> 等）
///     或任意文本应用目标绑定到本地化键、<see cref="LocalizedMessage" /> 或动态文本/键提供器（<see cref="Func{TResult}" />），
///     在语言切换（<see cref="ILocalizationService.LocaleChanged" />）时自动刷新，并在控件离树时挂起、重入场景树时自动恢复订阅并立即刷新。
/// </summary>
/// <param name="localization">本地化服务实例。</param>
/// <exception cref="ArgumentNullException"><paramref name="localization" /> 为 <see langword="null" /> 时抛出。</exception>
public sealed class GodotLocalizedControlBinder(ILocalizationService localization) : IDisposable
{
    private readonly ILocalizationService _localization = localization ?? throw new ArgumentNullException(nameof(localization));
    private readonly Dictionary<object, BindingEntry> _bindings = new(ReferenceEqualityComparer.Instance);
    private readonly List<object> _order = [];
    private bool _isLocaleSubscribed;
    private bool _disposed;

    /// <summary>获取当前仍在追踪中的绑定条目总数（含暂时离树挂起、待重入树恢复的绑定）。</summary>
    public int BindingCount => _bindings.Count;

    /// <summary>获取当前处于活跃状态（未因离树挂起）的绑定条目数量。</summary>
    public int ActiveBindingCount
    {
        get
        {
            var count = 0;
            foreach (var entry in _bindings.Values)
            {
                if (!entry.IsSuspended)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>获取当前是否已向底层本地化服务订阅 <see cref="ILocalizationService.LocaleChanged" />（用于无重复订阅断言）。</summary>
    internal bool IsLocaleSubscribed => _isLocaleSubscribed;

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
            () => ResolveKey(key, argumentsProvider),
            applyText,
            isAlive);
    }

    /// <summary>
    ///     将任意目标对象绑定到动态键/文本提供器，并立即应用一次当前文本；
    ///     当提供器返回值命中本地化目录键时自动翻译，否则将其视为已格式化动态文本直接写入。
    /// </summary>
    /// <param name="target">作为绑定身份键的目标对象。</param>
    /// <param name="textProvider">在每次刷新时返回动态本地化键或动态展示文本的委托。</param>
    /// <param name="applyText">将解析后的文本写入目标的回调。</param>
    /// <param name="isAlive">可选存活探测回调；返回 <see langword="false" /> 时自动摘除绑定。</param>
    /// <exception cref="ArgumentNullException">必填引用参数为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ObjectDisposedException">绑定器已释放时抛出。</exception>
    public void BindCustom(
        object target,
        Func<string> textProvider,
        Action<string> applyText,
        Func<bool>? isAlive = null)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(textProvider);
        ArgumentNullException.ThrowIfNull(applyText);

        BindCore(
            target,
            () => ResolveDynamicText(textProvider),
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

    /// <summary>将 <see cref="Label" /> 绑定到本地化键，并在离树时挂起、重入树时恢复订阅与立即刷新。</summary>
    /// <param name="label">目标标签控件。</param>
    /// <param name="key">本地化翻译键。</param>
    /// <param name="argumentsProvider">可选格式化参数提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Label control and TreeEntered/TreeExited signal runtime.")]
    public void BindLabel(Label label, string key, Func<object?[]>? argumentsProvider = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        BindControlWithLifecycle(label, () => ResolveKey(key, argumentsProvider), text => label.Text = text);
    }

    /// <summary>将 <see cref="Label" /> 绑定到动态键/文本提供器，并在离树时挂起、重入树时恢复订阅与立即刷新。</summary>
    /// <param name="label">目标标签控件。</param>
    /// <param name="textProvider">动态本地化键或动态展示文本提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Label control and TreeEntered/TreeExited signal runtime.")]
    public void BindLabel(Label label, Func<string> textProvider)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(textProvider);
        BindControlWithLifecycle(label, () => ResolveDynamicText(textProvider), text => label.Text = text);
    }

    /// <summary>将 <see cref="Label" /> 绑定到结构化本地化消息，并在离树时挂起、重入树时恢复订阅与立即刷新。</summary>
    /// <param name="label">目标标签控件。</param>
    /// <param name="messageProvider">本地化消息提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Label control and TreeEntered/TreeExited signal runtime.")]
    public void BindLabel(Label label, Func<LocalizedMessage> messageProvider)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(messageProvider);
        BindControlWithLifecycle(label, () => _localization.Get(messageProvider()), text => label.Text = text);
    }

    /// <summary>将 <see cref="Button" /> 绑定到本地化键，并在离树时挂起、重入树时恢复订阅与立即刷新。</summary>
    /// <param name="button">目标按钮控件。</param>
    /// <param name="key">本地化翻译键。</param>
    /// <param name="argumentsProvider">可选格式化参数提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Button control and TreeEntered/TreeExited signal runtime.")]
    public void BindButton(Button button, string key, Func<object?[]>? argumentsProvider = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        BindControlWithLifecycle(button, () => ResolveKey(key, argumentsProvider), text => button.Text = text);
    }

    /// <summary>将 <see cref="Button" /> 绑定到动态键/文本提供器，并在离树时挂起、重入树时恢复订阅与立即刷新。</summary>
    /// <param name="button">目标按钮控件。</param>
    /// <param name="textProvider">动态本地化键或动态展示文本提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Button control and TreeEntered/TreeExited signal runtime.")]
    public void BindButton(Button button, Func<string> textProvider)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(textProvider);
        BindControlWithLifecycle(button, () => ResolveDynamicText(textProvider), text => button.Text = text);
    }

    /// <summary>将 <see cref="Button" /> 绑定到结构化本地化消息，并在离树时挂起、重入树时恢复订阅与立即刷新。</summary>
    /// <param name="button">目标按钮控件。</param>
    /// <param name="messageProvider">本地化消息提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Button control and TreeEntered/TreeExited signal runtime.")]
    public void BindButton(Button button, Func<LocalizedMessage> messageProvider)
    {
        ArgumentNullException.ThrowIfNull(button);
        ArgumentNullException.ThrowIfNull(messageProvider);
        BindControlWithLifecycle(button, () => _localization.Get(messageProvider()), text => button.Text = text);
    }

    /// <summary>将 <see cref="RichTextLabel" /> 绑定到本地化键，并在离树时挂起、重入树时恢复订阅与立即刷新。</summary>
    /// <param name="label">目标富文本标签控件。</param>
    /// <param name="key">本地化翻译键。</param>
    /// <param name="argumentsProvider">可选格式化参数提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot RichTextLabel control and TreeEntered/TreeExited signal runtime.")]
    public void BindRichTextLabel(RichTextLabel label, string key, Func<object?[]>? argumentsProvider = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        BindControlWithLifecycle(label, () => ResolveKey(key, argumentsProvider), text => label.Text = text);
    }

    /// <summary>将 <see cref="RichTextLabel" /> 绑定到动态键/文本提供器，并在离树时挂起、重入树时恢复订阅与立即刷新。</summary>
    /// <param name="label">目标富文本标签控件。</param>
    /// <param name="textProvider">动态本地化键或动态展示文本提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot RichTextLabel control and TreeEntered/TreeExited signal runtime.")]
    public void BindRichTextLabel(RichTextLabel label, Func<string> textProvider)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(textProvider);
        BindControlWithLifecycle(label, () => ResolveDynamicText(textProvider), text => label.Text = text);
    }

    /// <summary>将 <see cref="RichTextLabel" /> 绑定到结构化本地化消息，并在离树时挂起、重入树时恢复订阅与立即刷新。</summary>
    /// <param name="label">目标富文本标签控件。</param>
    /// <param name="messageProvider">本地化消息提供器。</param>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot RichTextLabel control and TreeEntered/TreeExited signal runtime.")]
    public void BindRichTextLabel(RichTextLabel label, Func<LocalizedMessage> messageProvider)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(messageProvider);
        BindControlWithLifecycle(label, () => _localization.Get(messageProvider()), text => label.Text = text);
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
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        BindSupportedControl(control, () => ResolveKey(key, argumentsProvider));
    }

    /// <summary>
    ///     按具体控件类型将受支持的 Godot 控件（<see cref="Label" />、<see cref="Button" />、
    ///     <see cref="RichTextLabel" /> 或 <see cref="LinkButton" />）绑定到动态键/文本提供器。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="textProvider">动态本地化键或动态展示文本提供器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="control" /> 或 <paramref name="textProvider" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="NotSupportedException">控件类型不受内置文本绑定支持时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    public void BindControl(Control control, Func<string> textProvider)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(textProvider);
        BindSupportedControl(control, () => ResolveDynamicText(textProvider));
    }

    /// <summary>
    ///     按具体控件类型将受支持的 Godot 控件（<see cref="Label" />、<see cref="Button" />、
    ///     <see cref="RichTextLabel" /> 或 <see cref="LinkButton" />）绑定到结构化本地化消息提供器。
    /// </summary>
    /// <param name="control">目标控件。</param>
    /// <param name="messageProvider">本地化消息提供器。</param>
    /// <exception cref="ArgumentNullException"><paramref name="control" /> 或 <paramref name="messageProvider" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="NotSupportedException">控件类型不受内置文本绑定支持时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    public void BindControl(Control control, Func<LocalizedMessage> messageProvider)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(messageProvider);
        BindSupportedControl(control, () => _localization.Get(messageProvider()));
    }

    /// <summary>
    ///     解除指定目标对象的本地化绑定并断开其全部生命周期监听。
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
        SyncLocaleSubscription();
        return true;
    }

    /// <summary>
    ///     清空所有已注册的控件本地化绑定并取消语言变更订阅。
    /// </summary>
    public void Clear()
    {
        foreach (var entry in _bindings.Values)
        {
            entry.Cleanup?.Invoke();
        }

        _bindings.Clear();
        _order.Clear();
        SyncLocaleSubscription();
    }

    /// <summary>
    ///     按注册顺序刷新全部处于活跃状态的存活绑定，跳过离树挂起控件并自动摘除已失效的目标条目。
    /// </summary>
    /// <returns>本次成功刷新文本的活跃绑定数量。</returns>
    public int RefreshAll()
    {
        if (_disposed || _order.Count == 0)
        {
            return 0;
        }

        var updated = 0;
        object[] snapshot = [.. _order];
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

            if (entry.IsSuspended)
            {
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
        Clear();
    }

    /// <summary>
    ///     提供可无原生引擎测试的场景树进出生命周期绑定入口，用于验证离树挂起、重入树恢复订阅与立即刷新契约。
    /// </summary>
    /// <param name="target">目标对象。</param>
    /// <param name="textProvider">动态键或文本提供器。</param>
    /// <param name="applyText">写入文本的回调。</param>
    /// <param name="isAlive">可选存活探测回调。</param>
    /// <param name="initiallyInTree">绑定时目标是否已处于场景树中。</param>
    /// <param name="subscribeTreeExited">订阅离树事件的适配回调。</param>
    /// <param name="unsubscribeTreeExited">退订离树事件的适配回调。</param>
    /// <param name="subscribeTreeEntered">订阅进树事件的适配回调。</param>
    /// <param name="unsubscribeTreeEntered">退订进树事件的适配回调。</param>
    internal void BindWithTreeLifecycle(
        object target,
        Func<string> textProvider,
        Action<string> applyText,
        Func<bool>? isAlive,
        bool initiallyInTree,
        Action<Action> subscribeTreeExited,
        Action<Action> unsubscribeTreeExited,
        Action<Action> subscribeTreeEntered,
        Action<Action> unsubscribeTreeEntered)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(textProvider);
        ArgumentNullException.ThrowIfNull(applyText);
        ArgumentNullException.ThrowIfNull(subscribeTreeExited);
        ArgumentNullException.ThrowIfNull(unsubscribeTreeExited);
        ArgumentNullException.ThrowIfNull(subscribeTreeEntered);
        ArgumentNullException.ThrowIfNull(unsubscribeTreeEntered);

        BindWithTreeLifecycleCore(
            target,
            () => ResolveDynamicText(textProvider),
            applyText,
            isAlive,
            initiallyInTree,
            subscribeTreeExited,
            unsubscribeTreeExited,
            subscribeTreeEntered,
            unsubscribeTreeEntered);
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control runtime.")]
    private void BindSupportedControl(Control control, Func<string> resolveText)
    {
        switch (control)
        {
            case Label label:
                BindControlWithLifecycle(label, resolveText, text => label.Text = text);
                return;
            case Button button:
                BindControlWithLifecycle(button, resolveText, text => button.Text = text);
                return;
            case RichTextLabel richTextLabel:
                BindControlWithLifecycle(richTextLabel, resolveText, text => richTextLabel.Text = text);
                return;
            case LinkButton linkButton:
                BindControlWithLifecycle(linkButton, resolveText, text => linkButton.Text = text);
                return;
            default:
                throw new NotSupportedException(
                    $"Control type '{control.GetType().Name}' is not directly supported. Use BindCustom instead.");
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Requires live Godot Control TreeEntered/TreeExited signal runtime.")]
    private void BindControlWithLifecycle(Control control, Func<string> resolveText, Action<string> applyText)
    {
        ThrowIfDisposed();
        BindWithTreeLifecycleCore(
            control,
            resolveText,
            applyText,
            () => GodotObject.IsInstanceValid(control),
            control.IsInsideTree(),
            handler => control.TreeExited += handler,
            handler =>
            {
                if (GodotObject.IsInstanceValid(control))
                {
                    control.TreeExited -= handler;
                }
            },
            handler => control.TreeEntered += handler,
            handler =>
            {
                if (GodotObject.IsInstanceValid(control))
                {
                    control.TreeEntered -= handler;
                }
            });
    }

    private void BindWithTreeLifecycleCore(
        object target,
        Func<string> resolveText,
        Action<string> applyText,
        Func<bool>? isAlive,
        bool initiallyInTree,
        Action<Action> subscribeTreeExited,
        Action<Action> unsubscribeTreeExited,
        Action<Action> subscribeTreeEntered,
        Action<Action> unsubscribeTreeEntered)
    {
        BindingEntry? entry = null;

        void OnTreeExited()
        {
            if (_disposed || entry is null || !_bindings.TryGetValue(target, out var current) || !ReferenceEquals(current, entry))
            {
                return;
            }

            if (entry.IsAlive is not null && !entry.IsAlive())
            {
                Unbind(target);
                return;
            }

            entry.IsSuspended = true;
            SyncLocaleSubscription();
        }

        void OnTreeEntered()
        {
            if (_disposed || entry is null || !_bindings.TryGetValue(target, out var current) || !ReferenceEquals(current, entry))
            {
                return;
            }

            if (entry.IsAlive is not null && !entry.IsAlive())
            {
                Unbind(target);
                return;
            }

            entry.IsSuspended = false;
            SyncLocaleSubscription();
            entry.ApplyText(entry.ResolveText());
        }

        subscribeTreeExited(OnTreeExited);
        subscribeTreeEntered(OnTreeEntered);

        entry = BindCore(
            target,
            resolveText,
            applyText,
            isAlive,
            cleanup: () =>
            {
                unsubscribeTreeExited(OnTreeExited);
                unsubscribeTreeEntered(OnTreeEntered);
            },
            isSuspended: !initiallyInTree);
    }

    private BindingEntry BindCore(
        object target,
        Func<string> resolveText,
        Action<string> applyText,
        Func<bool>? isAlive,
        Action? cleanup = null,
        bool isSuspended = false)
    {
        PruneDeadEntries();

        if (_bindings.TryGetValue(target, out var existing))
        {
            existing.Cleanup?.Invoke();
        }
        else
        {
            _order.Add(target);
        }

        var entry = new BindingEntry(resolveText, applyText, isAlive, cleanup, isSuspended);
        _bindings[target] = entry;
        SyncLocaleSubscription();

        if (isAlive is null || isAlive())
        {
            applyText(resolveText());
        }
        else
        {
            Unbind(target);
        }

        return entry;
    }

    private void PruneDeadEntries()
    {
        if (_order.Count == 0)
        {
            return;
        }

        for (var i = _order.Count - 1; i >= 0; i--)
        {
            var target = _order[i];
            if (_bindings.TryGetValue(target, out var entry) && entry.IsAlive is not null && !entry.IsAlive())
            {
                _bindings.Remove(target);
                _order.RemoveAt(i);
                entry.Cleanup?.Invoke();
            }
        }
    }

    private bool HasActiveBindings()
    {
        foreach (var entry in _bindings.Values)
        {
            if (!entry.IsSuspended)
            {
                return true;
            }
        }

        return false;
    }

    private void SyncLocaleSubscription()
    {
        var shouldSubscribe = !_disposed && HasActiveBindings();
        if (shouldSubscribe && !_isLocaleSubscribed)
        {
            _localization.LocaleChanged += OnLocaleChanged;
            _isLocaleSubscribed = true;
        }
        else if (!shouldSubscribe && _isLocaleSubscribed)
        {
            _localization.LocaleChanged -= OnLocaleChanged;
            _isLocaleSubscribed = false;
        }
    }

    private string ResolveKey(string key, Func<object?[]>? argumentsProvider) =>
        argumentsProvider is null
            ? _localization.Get(key)
            : _localization.Get(key, argumentsProvider() ?? []);

    private string ResolveDynamicText(Func<string> textProvider)
    {
        var value = textProvider();
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return _localization.TryGet(value, out var translated) ? translated : value;
    }

    private void OnLocaleChanged(object? sender, LocaleChangedEventArgs e)
    {
        RefreshAll();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    private sealed class BindingEntry(
        Func<string> resolveText,
        Action<string> applyText,
        Func<bool>? isAlive,
        Action? cleanup,
        bool isSuspended)
    {
        public Func<string> ResolveText
        {
            get;
        } = resolveText;

        public Action<string> ApplyText
        {
            get;
        } = applyText;

        public Func<bool>? IsAlive
        {
            get;
        } = isAlive;

        public Action? Cleanup
        {
            get;
        } = cleanup;

        public bool IsSuspended
        {
            get;
            set;
        } = isSuspended;
    }
}
