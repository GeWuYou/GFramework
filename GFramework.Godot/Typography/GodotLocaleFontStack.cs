// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Godot.Typography;

/// <summary>
///     语言感知的 Godot 字体回退栈协调器：
///     按当前语言代码重排 <see cref="FontVariation" /> 的主字体与回退链顺序（就地更新而不破坏已绑定主题引用与 OpenType 字重轴），
///     并可选订阅 <see cref="ILocalizationService.LocaleChanged" /> 自动同步。
/// </summary>
public sealed class GodotLocaleFontStack : IDisposable
{
    private readonly List<VariationBinding> _bindings = [];
    private ILocalizationService? _localization;
    private string _currentLocale = string.Empty;
    private bool _hasSyncedLocale;

    /// <summary>获取最近一次应用的语言代码。</summary>
    public string CurrentLocale => _currentLocale;

    /// <summary>
    ///     根据语言代码解析匹配的字体键顺序：先尝试完整语言码（如 <c>zh-CN</c> / <c>zh_CN</c>），再尝试主语言前缀（如 <c>zh</c>），最后回退至默认顺序。
    /// </summary>
    /// <param name="locale">当前语言代码。</param>
    /// <param name="defaultOrder">默认字体资源键/路径顺序。</param>
    /// <param name="localeOverrides">按语言码或语言前缀配置的优先顺序映射表。</param>
    /// <returns>按优先级排列的字体键列表。</returns>
    public static IReadOnlyList<string> ResolveFallbackOrder(
        string? locale,
        IReadOnlyList<string> defaultOrder,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides = null)
    {
        ArgumentNullException.ThrowIfNull(defaultOrder);
        if (string.IsNullOrWhiteSpace(locale) || localeOverrides is null || localeOverrides.Count == 0)
        {
            return defaultOrder;
        }

        var normalized = locale.Trim().Replace('_', '-');
        if (TryFindOverride(localeOverrides, normalized, out var exact))
        {
            return exact;
        }

        var dash = normalized.IndexOf('-', StringComparison.Ordinal);
        if (dash > 0 && TryFindOverride(localeOverrides, normalized[..dash], out var prefix))
        {
            return prefix;
        }

        return defaultOrder;
    }

    /// <summary>
    ///     注册一个由本栈托管的 <see cref="FontVariation" /> 槽位，每次语言切换时自动按解析出的字体顺序就地刷新其主字体与回退链。
    /// </summary>
    /// <param name="variation">要就地维护的 <see cref="FontVariation" /> 实例。</param>
    /// <param name="defaultOrder">默认字体路径顺序。</param>
    /// <param name="localeOverrides">按语言码覆盖的字体顺序映射。</param>
    /// <param name="fontLoader">可选字体加载器；为空时使用 <see cref="ResourceLoader.Load{T}" />。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot FontVariation native resources.")]
    public void RegisterVariation(
        FontVariation variation,
        IReadOnlyList<string> defaultOrder,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides = null,
        Func<string, Font?>? fontLoader = null)
    {
        ArgumentNullException.ThrowIfNull(variation);
        ArgumentNullException.ThrowIfNull(defaultOrder);

        var loader = fontLoader ?? LoadFontResource;
        var binding = new VariationBinding(
            new WeakReference<FontVariation>(variation),
            defaultOrder,
            localeOverrides,
            loader);
        _bindings.Add(binding);
        if (_hasSyncedLocale &&
            ApplyVariationOrder(variation, ResolveFallbackOrder(_currentLocale, defaultOrder, localeOverrides), loader))
        {
            binding.SyncedLocale = _currentLocale;
        }
    }

    /// <summary>
    ///     绑定到统一本地化服务，立即按当前语言同步所有已注册字体槽位，并在后续语言切换时自动刷新。
    /// </summary>
    /// <param name="localization">统一本地化服务。</param>
    public void Bind(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        Unbind();
        _localization = localization;
        _localization.LocaleChanged += OnLocaleChanged;
        SyncLocale(_localization.CurrentLocale);
    }

    /// <summary>解除与本地化服务的语言变更事件订阅。</summary>
    public void Unbind()
    {
        _localization?.LocaleChanged -= OnLocaleChanged;
        _localization = null;
    }

    /// <summary>按指定语言代码立即同步所有已注册字体槽位；对尚未成功应用的槽位保留同语言重试能力。</summary>
    /// <param name="locale">目标语言代码。</param>
    public void SyncLocale(string locale)
    {
        var normalized = locale ?? string.Empty;
        _currentLocale = normalized;
        _hasSyncedLocale = true;
        for (var i = _bindings.Count - 1; i >= 0; i--)
        {
            var binding = _bindings[i];
            if (!binding.VariationRef.TryGetTarget(out var variation) || !GodotObject.IsInstanceValid(variation))
            {
                _bindings.RemoveAt(i);
                continue;
            }

            if (string.Equals(binding.SyncedLocale, normalized, StringComparison.Ordinal))
            {
                continue;
            }

            if (ApplyVariationOrder(
                    variation,
                    ResolveFallbackOrder(normalized, binding.DefaultOrder, binding.LocaleOverrides),
                    binding.FontLoader))
            {
                binding.SyncedLocale = normalized;
            }
        }
    }

    /// <inheritdoc />
    public void Dispose() => Unbind();

    private void OnLocaleChanged(object? sender, LocaleChangedEventArgs e) => SyncLocale(e.CurrentLocale);

    private static bool TryFindOverride(
        IReadOnlyDictionary<string, IReadOnlyList<string>> overrides,
        string candidate,
        out IReadOnlyList<string> order)
    {
        foreach (var pair in overrides)
        {
            if (string.Equals(pair.Key.Replace('_', '-'), candidate, StringComparison.OrdinalIgnoreCase))
            {
                order = pair.Value;
                return true;
            }
        }

        order = [];
        return false;
    }

    [ExcludeFromCodeCoverage(Justification = "Calls live Godot ResourceLoader.")]
    private static Font? LoadFontResource(string path) =>
        !string.IsNullOrWhiteSpace(path) && ResourceLoader.Exists(path) ? ResourceLoader.Load<Font>(path) : null;

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot FontVariation BaseFont and Fallbacks.")]
    private static bool ApplyVariationOrder(
        FontVariation variation,
        IReadOnlyList<string> paths,
        Func<string, Font?> fontLoader)
    {
        if (!GodotObject.IsInstanceValid(variation))
        {
            return false;
        }

        var loaded = new List<Font>(paths.Count);
        for (var i = 0; i < paths.Count; i++)
        {
            if (fontLoader(paths[i]) is { } font)
            {
                loaded.Add(font);
            }
        }

        if (loaded.Count == 0)
        {
            return false;
        }

        variation.BaseFont = loaded[0];
        var fallbacks = new global::Godot.Collections.Array<Font>();
        for (var i = 1; i < loaded.Count; i++)
        {
            fallbacks.Add(loaded[i]);
        }

        variation.Fallbacks = fallbacks;
        return true;
    }

    private sealed class VariationBinding(
        WeakReference<FontVariation> variationRef,
        IReadOnlyList<string> defaultOrder,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides,
        Func<string, Font?> fontLoader)
    {
        public WeakReference<FontVariation> VariationRef { get; } = variationRef;

        public IReadOnlyList<string> DefaultOrder { get; } = defaultOrder;

        public IReadOnlyDictionary<string, IReadOnlyList<string>>? LocaleOverrides { get; } = localeOverrides;

        public Func<string, Font?> FontLoader { get; } = fontLoader;

        public string? SyncedLocale
        {
            get;
            set;
        }
    }
}
