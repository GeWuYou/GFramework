// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Typography;

namespace GFramework.Godot.Tests.Typography;

/// <summary>
///     验证 <see cref="GodotCjkFontAtlasManager" /> 的超采样档位量化、OpenType <c>wght</c>/<c>tnum</c> 标签编码与字重归一化、
///     Gettext <c>.po</c> 字形提取及时间分片/空闲帧预热队列调度。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotCjkFontAtlasManagerTests
{
    private const string SamplePoContent = """
        # Translation header
        msgid ""
        msgstr ""
        "Project-Id-Version: FrameworkTest 1.0\n"
        "Content-Type: text/plain; charset=UTF-8\n"

        #: ui/menu.cs:10
        msgid "Start Game"
        msgstr "开始游戏"

        msgid "Confirm \"Exit\"?\nNext line"
        msgstr ""
        "确认\"退出\"？\n"
        "开始新的旅程"

        msgid "Item"
        msgid_plural "Items"
        msgstr[0] "道具"
        msgstr[1] "道具列表"
        """;

    /// <summary>验证单精度与双精度超采样倍率正确量化到固定档位 1.0 / 1.5 / 2.0。</summary>
    [Test]
    public void QuantizeOversampling_Should_SnapToFixedBuckets()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(float.NaN), Is.EqualTo(1.0f));
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(-1.0f), Is.EqualTo(1.0f));
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(0.8f), Is.EqualTo(1.0f));
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(1.24f), Is.EqualTo(1.0f));
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(1.25f), Is.EqualTo(1.5f));
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(1.5f), Is.EqualTo(1.5f));
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(1.74f), Is.EqualTo(1.5f));
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(1.75f), Is.EqualTo(2.0f));
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(3.2f), Is.EqualTo(2.0f));

            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(double.PositiveInfinity), Is.EqualTo(1.0d));
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(1.30d), Is.EqualTo(1.5d));
            Assert.That(GodotCjkFontAtlasManager.QuantizeOversampling(2.50d), Is.EqualTo(2.0d));
        });
    }

    /// <summary>验证 OpenType 4 字符标签编码与字重归一化边界校验。</summary>
    [Test]
    public void OpenTypeTagAndWeightHelpers_Should_EncodeAndClamp()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotCjkFontAtlasManager.EncodeOpenTypeTag("wght"), Is.EqualTo(GodotCjkFontAtlasManager.WeightAxisTag));
            Assert.That(GodotCjkFontAtlasManager.EncodeOpenTypeTag("tnum"), Is.EqualTo(GodotCjkFontAtlasManager.TabularNumeralsFeatureTag));
            Assert.Throws<ArgumentException>(() => GodotCjkFontAtlasManager.EncodeOpenTypeTag("wgh"));
            Assert.Throws<ArgumentException>(() => GodotCjkFontAtlasManager.EncodeOpenTypeTag("weight"));
            Assert.Throws<ArgumentException>(() => GodotCjkFontAtlasManager.EncodeOpenTypeTag("中文测试"));

            Assert.That(GodotCjkFontAtlasManager.NormalizeWeight(float.NaN), Is.EqualTo(GodotCjkFontAtlasManager.DefaultFontWeight));
            Assert.That(GodotCjkFontAtlasManager.NormalizeWeight(-50f), Is.EqualTo(GodotCjkFontAtlasManager.MinFontWeight));
            Assert.That(GodotCjkFontAtlasManager.NormalizeWeight(1500f), Is.EqualTo(GodotCjkFontAtlasManager.MaxFontWeight));
            Assert.That(GodotCjkFontAtlasManager.NormalizeWeight(600f), Is.EqualTo(600f));
        });
    }

    /// <summary>验证 CJK 标量判定与从 Gettext <c>.po</c> 内容中跳过头部元数据并提取去重译文字形。</summary>
    [Test]
    public void ExtractPoGlyphs_Should_SkipHeaderAndCommentsAndDeduplicateInOrder()
    {
        var glyphs = GodotCjkFontAtlasManager.ExtractPoGlyphs(SamplePoContent);
        var cjkOnly = GodotCjkFontAtlasManager.ExtractUniqueGlyphs("ABC 123 こんにちは 한글 漢字！", includeAscii: false, cjkOnly: true);

        Assert.Multiple(() =>
        {
            Assert.That(glyphs, Is.EqualTo("开始游戏确认退出？新的旅程道具列表"));
            Assert.That(glyphs, Does.Not.Contain("P"));
            Assert.That(glyphs, Does.Not.Contain("U"));
            Assert.That(cjkOnly, Is.EqualTo("こんにちは한글漢字！"));
            Assert.That(GodotCjkFontAtlasManager.IsCjkRune(new Rune('汉')), Is.True);
            Assert.That(GodotCjkFontAtlasManager.IsCjkRune(new Rune('あ')), Is.True);
            Assert.That(GodotCjkFontAtlasManager.IsCjkRune(new Rune('한')), Is.True);
            Assert.That(GodotCjkFontAtlasManager.IsCjkRune(new Rune('A')), Is.False);
        });
    }

    /// <summary>验证时间分片预热队列的预算分割、去重、跨字号分批、空闲帧守卫与重置行为。</summary>
    [Test]
    public void TimeSlicedPrewarm_Should_RespectBudgetDeduplicateAndHonorIdleGuard()
    {
        var batches = new List<(string Glyphs, int FontSize)>();
        var manager = new GodotCjkFontAtlasManager(defaultGlyphsPerSlice: 4, (glyphs, size) => batches.Add((glyphs, size)));

        var addedPo = manager.EnqueuePoContent(SamplePoContent, fontSize: 16);
        var addedDup = manager.EnqueueGlyphs("开始游戏", fontSize: 16);
        var addedOtherSize = manager.EnqueueGlyphs("开始", fontSize: 24);

        // 帧耗时超过预算（20ms > 12ms）时应跳过预热。
        var skipped = manager.StepPrewarmOnIdle(lastFrameDeltaSeconds: 0.020f, maxFrameBudgetSeconds: 0.012f);
        // 帧空闲（6ms <= 12ms）时推进 4 个字形。
        var slice1 = manager.StepPrewarmOnIdle(lastFrameDeltaSeconds: 0.006f, maxFrameBudgetSeconds: 0.012f);

        // 继续排空全部队列。
        var totalDrained = slice1;
        while (!manager.IsIdle)
        {
            totalDrained += manager.StepPrewarm(maxGlyphs: 6);
        }

        Assert.Multiple(() =>
        {
            Assert.That(addedPo, Is.EqualTo(17));
            Assert.That(addedDup, Is.EqualTo(0));
            Assert.That(addedOtherSize, Is.EqualTo(2));
            Assert.That(skipped, Is.EqualTo(0));
            Assert.That(slice1, Is.EqualTo(4));
            Assert.That(totalDrained, Is.EqualTo(19));
            Assert.That(manager.PrewarmedGlyphCount, Is.EqualTo(19));
            Assert.That(manager.PendingGlyphCount, Is.EqualTo(0));
            Assert.That(batches[0], Is.EqualTo(("开始游戏", 16)));
            Assert.That(batches[^1], Is.EqualTo(("开始", 24)));
        });

        // Reset 清空历史后允许重新入队同一批字形。
        manager.Reset();
        var reAdded = manager.EnqueueGlyphs("开始", fontSize: 16);
        Assert.Multiple(() =>
        {
            Assert.That(manager.PrewarmedGlyphCount, Is.EqualTo(0));
            Assert.That(reAdded, Is.EqualTo(2));
            Assert.That(manager.EnqueuePoFile(string.Empty, fontSize: 16), Is.EqualTo(0));
        });
    }

    /// <summary>验证 <see cref="GodotCjkFontAtlasManager.ClearPending" /> 仅撤销尚未预热的待处理字形去重记录，保留已完成预热的字形历史。</summary>
    [Test]
    public void ClearPending_Should_AllowReEnqueueingCancelledGlyphsWhileKeepingPrewarmedHistory()
    {
        var warmed = new List<string>();
        var manager = new GodotCjkFontAtlasManager(defaultGlyphsPerSlice: 2, (glyphs, _) => warmed.Add(glyphs));

        Assert.That(manager.EnqueueGlyphs("甲乙丙丁", fontSize: 18), Is.EqualTo(4));
        Assert.That(manager.StepPrewarm(maxGlyphs: 2), Is.EqualTo(2));

        // 撤销尚未预热的 "丙丁"，已预热的 "甲乙" 应继续去重，而 "丙丁" 应允许重新入队。
        manager.ClearPending();
        var reEnqueued = manager.EnqueueGlyphs("甲乙丙丁", fontSize: 18);
        var drained = manager.StepPrewarm(maxGlyphs: 4);

        Assert.Multiple(() =>
        {
            Assert.That(reEnqueued, Is.EqualTo(2));
            Assert.That(drained, Is.EqualTo(2));
            Assert.That(warmed, Is.EqualTo(["甲乙", "丙丁"]));
            Assert.That(manager.PrewarmedGlyphCount, Is.EqualTo(4));
        });
    }
}
