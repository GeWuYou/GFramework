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
    private readonly List<FontScaleBinding> _scaleBindings = [];
    private ILocalizationService? _localization;
    private string _currentLocale = string.Empty;
    private bool _hasSyncedLocale;

    /// <summary>获取最近一次应用的语言代码。</summary>
    public string CurrentLocale => _currentLocale;

    /// <summary>获取最近一次应用的文字缩放倍率（默认 <c>1.0f</c>）。</summary>
    public float CurrentTextScale { get; private set; } = 1.0f;

    /// <summary>按基字号与缩放倍率计算夹取后的整数像素字号（纯托管静态方法，便于单元测试）。</summary>
    /// <param name="baseSize">基准字号（像素）。</param>
    /// <param name="scale">缩放倍率。</param>
    /// <param name="minSize">最小字号下限（默认 <c>10</c>）。</param>
    /// <param name="maxSize">最大字号上限（默认 <c>96</c>）。</param>
    /// <returns>夹取后的目标整数像素字号。</returns>
    public static int ComputeScaledFontSize(int baseSize, float scale, int minSize = 10, int maxSize = 96)
    {
        var lo = Math.Max(1, minSize);
        var hi = Math.Max(lo, maxSize);
        var safeBase = Math.Max(1, baseSize);
        var safeScale = float.IsFinite(scale) && scale > 0f ? scale : 1.0f;
        return Math.Clamp((int)MathF.Round(safeBase * safeScale, MidpointRounding.AwayFromZero), lo, hi);
    }

    /// <summary>将语言代码归一为规范的主语言家族标识（如 <c>zh_CN</c> -&gt; <c>zh</c>，<c>en-US</c> -&gt; <c>en</c>）。</summary>
    /// <param name="locale">输入语言代码。</param>
    /// <returns>小写主语言家族标识；空白时返回空字符串。</returns>
    public static string ResolveLocaleFamily(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
        {
            return string.Empty;
        }

        var normalized = locale.Trim().Replace('_', '-');
        var dash = normalized.IndexOf('-', StringComparison.Ordinal);
        var primary = dash > 0 ? normalized[..dash] : normalized;
        return primary.ToLowerInvariant();
    }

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

    /// <summary>
    ///     注册一个接受统一文字缩放管理的控件及其基准字号，后续调用 <see cref="ApplyTextScale" /> 时自动更新其 <c>font_size</c> 主题覆写。
    /// </summary>
    /// <param name="control">目标控件（如 <see cref="Label" />、<see cref="Button" /> 或 <see cref="RichTextLabel" />）。</param>
    /// <param name="baseFontSize">1.0x 时的基准字号（像素）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme font_size overrides.")]
    public void RegisterFontScaleTarget(Control control, int baseFontSize)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentOutOfRangeException.ThrowIfLessThan(baseFontSize, 1);

        _scaleBindings.Add(new FontScaleBinding(new WeakReference<Control>(control), baseFontSize));
        ApplyFontSizeOverride(control, ComputeScaledFontSize(baseFontSize, CurrentTextScale));
    }

    /// <summary>按给定缩放倍率同步更新所有已注册控件的字号覆写。</summary>
    /// <param name="textScale">目标文字缩放倍率（夹取至 <c>[0.75, 1.75]</c>）。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme font_size overrides.")]
    public void ApplyTextScale(float textScale)
    {
        CurrentTextScale = float.IsFinite(textScale) ? Math.Clamp(textScale, 0.75f, 1.75f) : 1.0f;
        for (var i = _scaleBindings.Count - 1; i >= 0; i--)
        {
            var binding = _scaleBindings[i];
            if (!binding.ControlRef.TryGetTarget(out var control) || !GodotObject.IsInstanceValid(control))
            {
                _scaleBindings.RemoveAt(i);
                continue;
            }

            ApplyFontSizeOverride(control, ComputeScaledFontSize(binding.BaseFontSize, CurrentTextScale));
        }
    }

    private static void ApplyFontSizeOverride(Control control, int size)
    {
        if (control is RichTextLabel)
        {
            control.AddThemeFontSizeOverride("normal_font_size", size);
            control.AddThemeFontSizeOverride("bold_font_size", size);
            control.AddThemeFontSizeOverride("italics_font_size", size);
            control.AddThemeFontSizeOverride("bold_italics_font_size", size);
            control.AddThemeFontSizeOverride("mono_font_size", size);
        }
        else
        {
            control.AddThemeFontSizeOverride("font_size", size);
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

    private sealed class FontScaleBinding(WeakReference<Control> controlRef, int baseFontSize)
    {
        public WeakReference<Control> ControlRef { get; } = controlRef;

        public int BaseFontSize { get; } = baseFontSize;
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
