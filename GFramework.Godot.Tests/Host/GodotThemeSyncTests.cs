// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Host;

namespace GFramework.Godot.Tests.Host;

/// <summary>
///     验证 <see cref="GodotThemeSync" /> 在合并默认主题后仅补齐未被项目主题覆写的默认字体槽位，并在缺失默认字体时安全跳过。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotThemeSyncTests
{
    /// <summary>
    ///     验证项目主题缺少默认字体时跳过默认主题同步且不执行任何写入。
    /// </summary>
    [Test]
    public void ApplyDefaultThemeFallbackCore_WithoutProjectFont_Should_ReturnFalseAndSkipMutations()
    {
        var backend = new FakeThemeFallbackBackend(hasProjectDefaultFont: false);
        var applied = GodotThemeSync.ApplyDefaultThemeFallbackCore(backend);

        Assert.Multiple(() =>
        {
            Assert.That(applied, Is.False);
            Assert.That(backend.Merged, Is.False);
            Assert.That(backend.AppliedFontSlots, Is.Empty);
        });
    }

    /// <summary>
    ///     验证项目主题存在默认字体时先合并主题，再仅对项目主题未显式覆写的默认字体槽位写入回退字体。
    /// </summary>
    [Test]
    public void ApplyDefaultThemeFallbackCore_WithProjectFont_Should_FillOnlyNonOverriddenSlots()
    {
        var backend = new FakeThemeFallbackBackend(
            hasProjectDefaultFont: true,
            defaultFonts: new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["Label"] = ["font"],
                ["RichTextLabel"] = ["normal_font", "bold_font", "mono_font"],
            },
            overriddenSlots: [("RichTextLabel", "mono_font")]);

        var applied = GodotThemeSync.ApplyDefaultThemeFallbackCore(backend);

        Assert.Multiple(() =>
        {
            Assert.That(applied, Is.True);
            Assert.That(backend.Merged, Is.True);
            Assert.That(backend.AppliedFontSlots, Is.EquivalentTo((string[])
            [
                "Label:font",
                "RichTextLabel:normal_font",
                "RichTextLabel:bold_font",
            ]));
        });
    }

    /// <summary>验证空参数守卫。</summary>
    [Test]
    public void PublicEntryPoints_WhenArgumentsNull_Should_ThrowArgumentNullException()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => GodotThemeSync.ApplyWindowTheme(null!, null!));
            Assert.Throws<ArgumentNullException>(() => GodotThemeSync.ApplyDefaultThemeFallback(null!));
        });
    }

    private sealed class FakeThemeFallbackBackend(
        bool hasProjectDefaultFont,
        Dictionary<string, string[]>? defaultFonts = null,
        IEnumerable<(string TypeName, string FontName)>? overriddenSlots = null)
        : IGodotThemeFallbackBackend
    {
        private readonly Dictionary<string, string[]> _defaultFonts = defaultFonts ?? [];
        private readonly HashSet<(string TypeName, string FontName)> _overridden = [.. overriddenSlots ?? []];

        public bool Merged
        {
            get;
            private set;
        }

        public List<string> AppliedFontSlots { get; } = [];

        public bool HasProjectDefaultFont => hasProjectDefaultFont;

        public void ApplyFallbackFontAndMerge() => Merged = true;

        public IEnumerable<string> GetDefaultThemeFontTypes() => _defaultFonts.Keys;

        public IEnumerable<string> GetDefaultThemeFontNames(string typeName) =>
            _defaultFonts.TryGetValue(typeName, out var names) ? names : [];

        public bool ProjectThemeHasFont(string fontName, string typeName) =>
            _overridden.Contains((typeName, fontName));

        public void SetDefaultThemeFont(string fontName, string typeName) =>
            AppliedFontSlots.Add($"{typeName}:{fontName}");
    }
}
