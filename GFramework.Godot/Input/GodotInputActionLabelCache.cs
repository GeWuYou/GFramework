// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.Input;
using GFramework.Gameplay.Common.Input;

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
    private readonly bool _hasCustomFormatter;
    private readonly Func<Key, ILocalizationService?, string>? _localizedKeyFormatter;
    private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<string>> _allLabelsCache = new(StringComparer.Ordinal);
    private readonly Dictionary<(string ActionName, InputDeviceKind Device, ControllerGlyphFamily Family, bool Compact), string> _deviceCache = [];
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
        _hasCustomFormatter = formatter is not null;
        _formatter = formatter ?? DefaultFormatBinding;
        _store.BindingsChanged += OnBindingsChanged;
        _localization?.LocaleChanged += OnLocaleChanged;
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

    /// <summary>
    ///     按目标输入设备族与手柄布局家族获取指定动作的最佳键帽/手柄提示标签（优先匹配同设备族绑定，未命中时回退至首个绑定），
    ///     结果按 <c>(actionName, preferredDevice, family, compact)</c> 缓存并在绑定或语言变更时自动失效。
    /// </summary>
    /// <param name="actionName">动作名称。</param>
    /// <param name="preferredDevice">优先展示的输入设备族（如 <see cref="InputDeviceKind.Gamepad" /> 或 <see cref="InputDeviceKind.KeyboardMouse" />）。</param>
    /// <param name="family">手柄按键提示布局家族（默认 <see cref="ControllerGlyphFamily.Xbox" />）。</param>
    /// <param name="compact">是否使用紧凑键帽/手柄符号格式。</param>
    /// <param name="unboundFallback">动作无绑定时的回退文本。</param>
    /// <returns>格式化后的按键提示标签。</returns>
    public string GetPrimaryLabel(
        string actionName,
        InputDeviceKind preferredDevice,
        ControllerGlyphFamily family = ControllerGlyphFamily.Xbox,
        bool compact = false,
        string unboundFallback = "")
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

        var key = (actionName, preferredDevice, family, compact);
        if (_deviceCache.TryGetValue(key, out var cached))
        {
            return cached.Length > 0 ? cached : unboundFallback;
        }

        var bindings = _store.GetBindings(actionName).Bindings;
        InputBindingDescriptor? selected = null;
        for (var i = 0; i < bindings.Count; i++)
        {
            if (bindings[i].DeviceKind == preferredDevice && bindings[i].BindingKind != InputBindingKind.Unbound)
            {
                selected = bindings[i];
                break;
            }
        }

        if (selected is null && bindings.Count > 0 && bindings[0].BindingKind != InputBindingKind.Unbound)
        {
            selected = bindings[0];
        }

        var formatted = selected is null
            ? string.Empty
            : FormatBindingForDevice(selected, family, compact);
        _deviceCache[key] = formatted;
        return formatted.Length > 0 ? formatted : unboundFallback;
    }

    /// <summary>
    ///     将本地化文案模板中的 <c>%ACTION%</c> 动态动作占位符替换为当前缓存的主按键标签（支持 <c>%%</c> 转义字面百分号）。
    /// </summary>
    /// <param name="template">包含 <c>%action_name%</c> 占位符的本地化文案模板。</param>
    /// <param name="unboundFallback">动作未绑定时的回退文本。</param>
    /// <returns>完成动态按键替换后的最终文案。</returns>
    public string SubstituteActionTokens(string? template, string unboundFallback = "")
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return SubstituteActionTokens(template, actionName => GetPrimaryLabel(actionName, unboundFallback));
    }

    /// <summary>
    ///     按指定活跃设备与手柄布局家族，将本地化文案模板中的 <c>%ACTION%</c> 动态占位符替换为对应设备的键帽或手柄提示标签。
    /// </summary>
    /// <param name="template">包含 <c>%action_name%</c> 占位符的本地化文案模板。</param>
    /// <param name="preferredDevice">优先展示的输入设备族。</param>
    /// <param name="family">手柄按键提示布局家族。</param>
    /// <param name="compact">是否使用紧凑键帽/手柄符号格式。</param>
    /// <param name="unboundFallback">动作未绑定时的回退文本。</param>
    /// <returns>完成动态按键替换后的最终文案。</returns>
    public string SubstituteActionTokens(
        string? template,
        InputDeviceKind preferredDevice,
        ControllerGlyphFamily family = ControllerGlyphFamily.Xbox,
        bool compact = false,
        string unboundFallback = "")
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return SubstituteActionTokens(
            template,
            actionName => GetPrimaryLabel(actionName, preferredDevice, family, compact, unboundFallback));
    }

    /// <summary>
    ///     纯托管动态动作占位符替换辅助方法：单趟扫描模板并将合法的 <c>%ACTION%</c>（允许字母、数字、<c>_</c>、<c>.</c>、<c>-</c>）
    ///     委托给 <paramref name="labelResolver" /> 解析；<c>%%</c> 转义为单个 <c>%</c>，未闭合或非法片段原样保留。
    /// </summary>
    /// <param name="template">待替换的文案模板。</param>
    /// <param name="labelResolver">根据动作名返回展示标签的解析委托。</param>
    /// <returns>替换后的字符串；模板为空时返回空字符串。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="labelResolver" /> 为 <see langword="null" /> 时抛出。</exception>
    public static string SubstituteActionTokens(string? template, Func<string, string> labelResolver)
    {
        ArgumentNullException.ThrowIfNull(labelResolver);
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }

        var firstPercent = template.IndexOf('%', StringComparison.Ordinal);
        if (firstPercent < 0)
        {
            return template;
        }

        var builder = new StringBuilder(template.Length + 16);
        var index = 0;
        while (index < template.Length)
        {
            var start = template.IndexOf('%', index);
            if (start < 0)
            {
                builder.Append(template, index, template.Length - index);
                break;
            }

            if (start > index)
            {
                builder.Append(template, index, start - index);
            }

            if (start + 1 < template.Length && template[start + 1] == '%')
            {
                builder.Append('%');
                index = start + 2;
                continue;
            }

            var end = template.IndexOf('%', start + 1);
            if (end <= start + 1)
            {
                builder.Append('%');
                index = start + 1;
                continue;
            }

            var tokenLength = end - start - 1;
            if (!IsValidActionToken(template, start + 1, tokenLength))
            {
                builder.Append('%');
                index = start + 1;
                continue;
            }

            var actionName = template.Substring(start + 1, tokenLength);
            builder.Append(labelResolver(actionName) ?? string.Empty);
            index = end + 1;
        }

        return builder.ToString();
    }

    /// <summary>手动清空缓存、递增 <see cref="CacheVersion" /> 并广播 <see cref="Invalidated" /> 事件。</summary>
    public void Invalidate()
    {
        _cache.Clear();
        _allLabelsCache.Clear();
        _deviceCache.Clear();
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
        _localization?.LocaleChanged -= OnLocaleChanged;

        _cache.Clear();
        _allLabelsCache.Clear();
        _deviceCache.Clear();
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

    private string FormatBindingForDevice(InputBindingDescriptor binding, ControllerGlyphFamily family, bool compact)
    {
        if (_hasCustomFormatter)
        {
            return _formatter(binding) ?? string.Empty;
        }

        if (binding.BindingKind == InputBindingKind.Key && _localizedKeyFormatter is not null)
        {
            try
            {
                var parsed = GodotKeyboardBinding.Parse(binding.Code);
                return FormatComboWithLocalizedHook(parsed.Code, parsed.Modifiers, binding.DisplayName);
            }
            catch (ArgumentException)
            {
                // 回退到通用格式化器。
            }
        }

        return GodotGamepadGlyphFormatting.FormatBinding(binding, family, compact);
    }

    private static bool IsValidActionToken(string source, int startIndex, int length)
    {
        for (var i = 0; i < length; i++)
        {
            var ch = source[startIndex + i];
            var valid = char.IsAsciiLetterOrDigit(ch) || ch is '_' or '.' or '-';
            if (!valid)
            {
                return false;
            }
        }

        return length > 0;
    }
}
