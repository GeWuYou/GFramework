// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     动作键帽标签缓存：订阅 <see cref="IInputBindingStore.BindingsChanged" /> 及可选 <see cref="ILocalizationService.LocaleChanged" />，
///     在热路径以 <c>O(1)</c> 返回格式化后的主按键与全部按键提示文本，避免每帧重复解析绑定编码与拼接字符串。
/// </summary>
/// <remarks>
///     <b>线程安全约定</b>：本类型非线程安全，读取、手动失效（<see cref="Invalidate" />）、变更回调
///     以及 <see cref="Dispose" /> 均须在 Godot 主线程或由调用方通过外部锁串行执行。
///     调用 <see cref="Dispose" /> 后继续调用读取方法将抛出 <see cref="ObjectDisposedException" />。
/// </remarks>
public sealed class GodotInputActionLabelCache : IDisposable
{
    private readonly IInputBindingStore _store;
    private readonly ILocalizationService? _localization;
    private readonly Func<InputBindingDescriptor, string> _formatter;
    private readonly Func<Key, ILocalizationService?, string>? _localizedKeyFormatter;
    private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<string>> _allLabelsCache = new(StringComparer.Ordinal);
    private bool _disposed;

    /// <summary>使用输入绑定存储与可选格式化委托初始化动作标签缓存。</summary>
    /// <param name="store">输入绑定存储。</param>
    /// <param name="formatter">可选绑定描述符格式化委托；为空时自动解析键盘逻辑/物理键与修饰键组合。</param>
    public GodotInputActionLabelCache(
        IInputBindingStore store,
        Func<InputBindingDescriptor, string>? formatter = null)
        : this(store, localization: null, formatter: formatter, localizedKeyFormatter: null)
    {
    }

    /// <summary>
    ///     使用输入绑定存储、可选本地化服务与键帽格式化钩子初始化动作标签缓存；
    ///     语言切换时自动清空缓存并递增 <see cref="CacheVersion" />。
    /// </summary>
    /// <param name="store">输入绑定存储。</param>
    /// <param name="localization">可选本地化服务；非空时自动订阅其 <see cref="ILocalizationService.LocaleChanged" /> 事件。</param>
    /// <param name="formatter">可选完整绑定描述符格式化委托；设置后优先于 <paramref name="localizedKeyFormatter" />。</param>
    /// <param name="localizedKeyFormatter">可选键盘键码本地化格式化钩子（例如将 <see cref="Key.Space" /> 映射为本地化“空格”文案）。</param>
    public GodotInputActionLabelCache(
        IInputBindingStore store,
        ILocalizationService? localization,
        Func<InputBindingDescriptor, string>? formatter = null,
        Func<Key, ILocalizationService?, string>? localizedKeyFormatter = null)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _localization = localization;
        _localizedKeyFormatter = localizedKeyFormatter;
        _formatter = formatter ?? DefaultFormatBinding;
        _store.BindingsChanged += OnBindingsChanged;
        if (_localization is not null)
        {
            _localization.LocaleChanged += OnLocaleChanged;
        }
    }

    /// <summary>当底层绑定或语言变更导致缓存失效清空时触发。</summary>
    public event EventHandler? Invalidated;

    /// <summary>获取当前缓存的主键帽条目数量。</summary>
    public int CachedCount => _cache.Count;

    /// <summary>获取单调递增的缓存版本号，每次失效（绑定变更、语言切换或手动 <see cref="Invalidate" />）后加 1。</summary>
    public long CacheVersion
    {
        get;
        private set;
    }

    /// <summary>获取指定动作主绑定的格式化键帽标签；未绑定时返回 <paramref name="unboundFallback" />。</summary>
    /// <param name="actionName">动作名称。</param>
    /// <param name="unboundFallback">动作无主绑定时的回退文本。</param>
    /// <returns>格式化键帽标签。</returns>
    public string GetPrimaryLabel(string actionName, string unboundFallback = "")
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

        if (_cache.TryGetValue(actionName, out var cached))
        {
            return cached.Length > 0 ? cached : unboundFallback;
        }

        var bindings = _store.GetBindings(actionName).Bindings;
        var binding = bindings.Count > 0 ? bindings[0] : null;
        var formatted = binding is null ? string.Empty : (_formatter(binding) ?? string.Empty);
        _cache[actionName] = formatted;
        return formatted.Length > 0 ? formatted : unboundFallback;
    }

    /// <summary>
    ///     获取指定动作所有有效绑定格式化后的键帽标签集合（自动去重并忽略空白结果，结果按动作缓存）。
    /// </summary>
    /// <param name="actionName">动作名称。</param>
    /// <returns>格式化后的键帽标签只读列表；无绑定时返回空列表。</returns>
    public IReadOnlyList<string> GetAllLabels(string actionName)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

        if (_allLabelsCache.TryGetValue(actionName, out var cached))
        {
            return cached;
        }

        var bindings = _store.GetBindings(actionName).Bindings;
        if (bindings.Count == 0)
        {
            _allLabelsCache[actionName] = [];
            return [];
        }

        var labels = new List<string>(bindings.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < bindings.Count; i++)
        {
            var formatted = _formatter(bindings[i]);
            if (!string.IsNullOrWhiteSpace(formatted) && seen.Add(formatted))
            {
                labels.Add(formatted);
            }
        }

        IReadOnlyList<string> result = labels.Count == 0 ? [] : labels;
        _allLabelsCache[actionName] = result;
        return result;
    }

    /// <summary>手动清空缓存、递增 <see cref="CacheVersion" /> 并广播 <see cref="Invalidated" /> 事件。</summary>
    public void Invalidate()
    {
        _cache.Clear();
        _allLabelsCache.Clear();
        CacheVersion++;
        Invalidated?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _store.BindingsChanged -= OnBindingsChanged;
        if (_localization is not null)
        {
            _localization.LocaleChanged -= OnLocaleChanged;
        }

        _cache.Clear();
        _allLabelsCache.Clear();
    }

    private void OnBindingsChanged(object? sender, EventArgs e) => Invalidate();

    private void OnLocaleChanged(object? sender, LocaleChangedEventArgs e) => Invalidate();

    private string DefaultFormatBinding(InputBindingDescriptor binding)
    {
        if (binding.BindingKind == InputBindingKind.Key)
        {
            try
            {
                var parsed = GodotKeyboardBinding.Parse(binding.Code);
                if (_localizedKeyFormatter is not null)
                {
                    return FormatComboWithLocalizedHook(parsed.Code, parsed.Modifiers, binding.DisplayName);
                }

                return GodotKeyFormatting.FormatKeyCombo(parsed.Code, parsed.Modifiers, binding.DisplayName, static k => k.ToString());
            }
            catch (ArgumentException)
            {
                // 非 GodotKeyboardBinding 编码格式时回退到 DisplayName。
            }
        }

        return string.IsNullOrWhiteSpace(binding.DisplayName) ? binding.Code : binding.DisplayName;
    }

    private string FormatComboWithLocalizedHook(Key key, KeyModifierMask modifiers, string fallbackDisplay)
    {
        var baseLabel = _localizedKeyFormatter!(key, _localization);
        if (string.IsNullOrWhiteSpace(baseLabel))
        {
            return GodotKeyFormatting.FormatKeyCombo(key, modifiers, fallbackDisplay, static k => k.ToString());
        }

        if (key == Key.None || modifiers == (KeyModifierMask)0)
        {
            return baseLabel;
        }

        var parts = new List<string>(5);
        if (modifiers.HasFlag(KeyModifierMask.MaskCtrl))
        {
            parts.Add("Ctrl");
        }

        if (modifiers.HasFlag(KeyModifierMask.MaskAlt))
        {
            parts.Add("Alt");
        }

        if (modifiers.HasFlag(KeyModifierMask.MaskShift))
        {
            parts.Add("Shift");
        }

        if (modifiers.HasFlag(KeyModifierMask.MaskMeta))
        {
            parts.Add("Meta");
        }

        parts.Add(baseLabel);
        return string.Join('+', parts);
    }
}
