// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using GFramework.Godot.SourceGenerators.Localization;
using GFramework.Godot.SourceGenerators.Tests.Core;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GFramework.Godot.SourceGenerators.Tests.Localization;

/// <summary>
///     验证 <see cref="PoLocalizationGenerator" /> 的解析、强类型访问器发射、跨语言诊断与消费者编译契约。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class PoLocalizationGeneratorTests
{
    private const string LocalizationServiceStub = """
        using System;

        namespace GFramework.Core.Abstractions.Localization
        {
            public interface ILocalizationService
            {
                string Get(string? key, params object?[] arguments);
            }
        }

        namespace GFramework.Godot.Localization
        {
            public sealed class GodotLocalizationService : GFramework.Core.Abstractions.Localization.ILocalizationService
            {
                public string Get(string? key, params object?[] arguments)
                    => arguments.Length == 0 ? key ?? string.Empty : $"{key}:{string.Join(",", arguments)}";
            }
        }
        """;

    private const string SampleZhPo = """
        msgid ""
        msgstr ""
        "Language: zh_CN\n"

        msgid "app.title"
        msgstr "示例应用"

        msgid "menu.continue_run"
        msgstr "继续 {0} · 第 {1} 天 {{保留花括号}}"

        msgid "app.intro.skip_hint"
        msgstr "按任意键跳过"
        """;

    private const string SampleEnPo = """
        msgid ""
        msgstr ""
        "Language: en\n"

        msgid "app.title"
        msgstr "Sample App"

        msgid "menu.continue_run"
        msgstr "Continue {0} · Day {1} {{literal}}"

        msgid "app.intro.skip_hint"
        msgstr "Press any key to skip"
        """;

    private const string SampleConsumer = """
        using GFramework.Godot.Generated;
        using GFramework.Godot.Localization;

        namespace SampleConsumer
        {
            public static class Probe
            {
                public static string Call(GodotLocalizationService service)
                {
                    var k1 = LocalizationKeys.App.Title;
                    var k2 = LocalizationKeys.App.IntroSkipHint;
                    var t1 = service.Typed().App.Title();
                    var t2 = service.Typed().Menu.ContinueRun("Story", 3);
                    return $"{k1}|{k2}|{t1}|{t2}";
                }
            }
        }
        """;

    /// <summary>
    ///     验证生成器按一级前缀分组输出常量键与精确参数个数的强类型访问器，且消费端正确编译。
    /// </summary>
    [Test]
    public void Generator_ShouldEmitKeysAndArityCheckedAccessor()
    {
        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<PoLocalizationGenerator>(
            [("Stubs.cs", LocalizationServiceStub), ("Consumer.cs", SampleConsumer)],
            [("localization/zh_CN/system.po", SampleZhPo), ("localization/en/system.po", SampleEnPo)],
            out var outputCompilation);

        Assert.That(result.Diagnostics, Is.Empty);
        var sources = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result);
        var compileErrors = outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(sources.ContainsKey("GFramework_Godot_Generated_LocalizationKeys.g.cs"), Is.True);
            Assert.That(sources.ContainsKey("GFramework_Godot_Generated_LocalizationAccessor.g.cs"), Is.True);
            Assert.That(sources["GFramework_Godot_Generated_LocalizationKeys.g.cs"], Does.Contain("public const string IntroSkipHint = \"app.intro.skip_hint\";"));
            Assert.That(sources["GFramework_Godot_Generated_LocalizationKeys.g.cs"], Does.Contain("AllPrefixes = global::System.Collections.Immutable.ImmutableArray.Create<string>(\"app.\", \"menu.\");"));
            Assert.That(sources["GFramework_Godot_Generated_LocalizationKeys.g.cs"], Does.Contain("public const string RawKeyPattern = "));
            Assert.That(sources["GFramework_Godot_Generated_LocalizationAccessor.g.cs"], Does.Contain("public string ContinueRun(object? arg0, object? arg1)"));
            Assert.That(compileErrors, Is.Empty);
        });
    }

    /// <summary>
    ///     验证调用强类型访问器时传入错误参数个数会在 C# 编译期报错。
    /// </summary>
    [Test]
    public void TypedAccessor_WrongArity_ShouldFailConsumerCompilation()
    {
        const string zhPo = """
            msgid ""
            msgstr ""
            "Language: zh_CN\n"

            msgid "menu.welcome"
            msgstr "你好 {0}，等级 {1}"
            """;

        const string badConsumer = """
            using GFramework.Godot.Generated;
            using GFramework.Godot.Localization;

            namespace SampleConsumer
            {
                public static class BadProbe
                {
                    public static string Call(GodotLocalizationService service) => service.Typed().Menu.Welcome("OnlyOne");
                }
            }
            """;

        var result = AdditionalTextGeneratorTestDriver.Run<PoLocalizationGenerator>(
            LocalizationServiceStub + "\n" + badConsumer,
            ("localization/zh_CN/ui.po", zhPo));

        var sources = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result);
        var compileDiagnostics = CompileWithGenerated(
            [LocalizationServiceStub, badConsumer],
            sources.Values);
        Assert.That(
            compileDiagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error && string.Equals(d.Id, "CS7036", StringComparison.Ordinal)),
            Is.True);
    }

    /// <summary>
    ///     验证重复键、跨语言缺键、占位符数量不一致及非法花括号会分别报告对应诊断。
    /// </summary>
    [Test]
    public void Generator_ShouldReportConsistencyAndFormatDiagnostics()
    {
        const string zhPo = """
            msgid ""
            msgstr ""
            "Language: zh_CN\n"

            msgid "hud.ore"
            msgstr "资源 {0}/{1}"

            msgid "hud.ore"
            msgstr "重复条目"

            msgid "hud.only_zh"
            msgstr "仅中文"

            msgid "hud.broken"
            msgstr "未闭合 {0"
            """;

        const string enPo = """
            msgid ""
            msgstr ""
            "Language: en\n"

            msgid "hud.ore"
            msgstr "Ore {0}"

            msgid "hud.broken"
            msgstr "Broken"
            """;

        var result = AdditionalTextGeneratorTestDriver.Run<PoLocalizationGenerator>(
            "namespace SampleConsumer { public sealed class Dummy { } }",
            ("localization/zh_CN/hud.po", zhPo),
            ("localization/en/hud.po", enPo));

        var ids = result.Diagnostics.Select(static d => d.Id).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(ids, Does.Contain("GF_GodotL10n_001"));
            Assert.That(ids, Does.Contain("GF_GodotL10n_002"));
            Assert.That(ids, Does.Contain("GF_GodotL10n_003"));
            Assert.That(ids, Does.Contain("GF_GodotL10n_005"));
        });
    }

    /// <summary>
    ///     验证多行键、保留类型名冲突、空语言文件及非法对齐占位符均可安全处理且生成代码零编译错误。
    /// </summary>
    [Test]
    public void Generator_ShouldSanitizeMultilineKeysReserveTypeNamesAndCheckEmptyLocales()
    {
        const string enPo = """
            msgid ""
            msgstr ""
            "Language: en\n"

            msgid "x\npublic static void Injected() {}\n///"
            msgstr "Safe {0,abc}"

            msgid "hud.hud_group_accessor"
            msgstr "Reserved member"

            msgid "hud.foo-bar"
            msgstr "Collision A"

            msgid "hud.foo_bar"
            msgstr "Collision B"

            msgid "localization_keys.title"
            msgstr "Reserved group"
            """;

        const string emptyFrPo = """
            msgid ""
            msgstr ""
            "Language: fr\n"
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<PoLocalizationGenerator>(
            [("Stubs.cs", LocalizationServiceStub)],
            [("localization/en/ui.po", enPo), ("localization/fr/ui.po", emptyFrPo)],
            out var outputCompilation);

        var genIds = result.Diagnostics.Select(static d => d.Id).ToArray();
        var compileErrors = outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(genIds, Does.Contain("GF_GodotL10n_002"));
            Assert.That(genIds, Does.Contain("GF_GodotL10n_004"));
            Assert.That(genIds, Does.Contain("GF_GodotL10n_005"));
            Assert.That(compileErrors, Is.Empty);
        });
    }

    private const string MsgCtxtEnPo = """
        msgid ""
        msgstr ""
        "Language: en\n"

        msgid "app.title"
        msgstr "Sample App"

        msgctxt "menu"
        msgid "open"
        msgstr "Open Menu"

        msgctxt "chest"
        msgid "open"
        msgstr "Open Chest"

        msgctxt "combat"
        msgid "ui.confirm"
        msgstr "Attack"

        msgctxt "shop"
        msgid "ui.confirm"
        msgstr "Buy"
        """;

    private const string MsgCtxtZhPo = """
        msgid ""
        msgstr ""
        "Language: zh_CN\n"

        msgid "app.title"
        msgstr "示例应用"

        msgctxt "menu"
        msgid "open"
        msgstr "打开菜单"

        msgctxt "chest"
        msgid "open"
        msgstr "打开宝箱"

        msgctxt "combat"
        msgid "ui.confirm"
        msgstr "攻击"

        msgctxt "shop"
        msgid "ui.confirm"
        msgstr "购买"
        """;

    private const string MsgCtxtMissingInZhPo = """
        msgid ""
        msgstr ""
        "Language: zh_CN\n"

        msgid "app.title"
        msgstr "示例应用"

        msgctxt "menu"
        msgid "open"
        msgstr "打开菜单"
        """;

    private const string DuplicateContextPo = """
        msgid ""
        msgstr ""
        "Language: en\n"

        msgctxt "menu"
        msgid "open"
        msgstr "Open A"

        msgctxt "menu"
        msgid "open"
        msgstr "Open B"
        """;

    /// <summary>
    ///     验证 <c>msgctxt</c> 上下文键不会产生重复键误报（<c>GF_GodotL10n_001</c>）或标识符冲突（<c>GF_GodotL10n_004</c>），
    ///     不生成会静默丢弃上下文的 <c>_service.Get("open")</c> 访问器，同时保留对上下文词条的重复键与缺失键诊断。
    /// </summary>
    [Test]
    public void Generator_ShouldSupportMsgCtxtWithoutFalseDuplicateDiagnostics()
    {
        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<PoLocalizationGenerator>(
            [("Stubs.cs", LocalizationServiceStub)],
            [("localization/en/ui.po", MsgCtxtEnPo), ("localization/zh_CN/ui.po", MsgCtxtZhPo)],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToArray();
        var sources = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result);
        var keysSource = sources["GFramework_Godot_Generated_LocalizationKeys.g.cs"];
        var accessorSource = sources["GFramework_Godot_Generated_LocalizationAccessor.g.cs"];

        var dupResult = AdditionalTextGeneratorTestDriver.Run<PoLocalizationGenerator>(
            "namespace SampleConsumer { public sealed class Dummy { } }",
            ("localization/en/dup.po", DuplicateContextPo));

        var missingContextResult = AdditionalTextGeneratorTestDriver.Run<PoLocalizationGenerator>(
            "namespace SampleConsumer { public sealed class Dummy { } }",
            ("localization/en/ui.po", MsgCtxtEnPo),
            ("localization/zh_CN/ui.po", MsgCtxtMissingInZhPo));

        Assert.Multiple(() =>
        {
            Assert.That(result.Diagnostics, Is.Empty);
            Assert.That(compileErrors, Is.Empty);
            Assert.That(keysSource, Does.Contain("public const string Title = \"app.title\";"));
            Assert.That(accessorSource, Does.Contain("_service.Get(\"app.title\")"));
            Assert.That(keysSource, Does.Not.Contain("\"open\""));
            Assert.That(keysSource, Does.Not.Contain("\"ui.confirm\""));
            Assert.That(accessorSource, Does.Not.Contain("_service.Get(\"open\")"));
            Assert.That(accessorSource, Does.Not.Contain("_service.Get(\"ui.confirm\")"));
            Assert.That(dupResult.Diagnostics.Select(static d => d.Id), Is.EqualTo(["GF_GodotL10n_001"]));
            Assert.That(missingContextResult.Diagnostics.Select(static d => d.Id), Has.Some.EqualTo("GF_GodotL10n_002"));
        });
    }

    /// <summary>
    ///     验证复数条目（<c>msgid_plural</c> / <c>msgstr[0..N]</c>）、空译文占位条目、BOM 头部与命名占位符（<c>{name}</c>）
    ///     均不会产生 <c>GF_GodotL10n_003</c> 或 <c>GF_GodotL10n_005</c> 误报。
    /// </summary>
    [Test]
    public void Generator_ShouldHandlePluralsEmptyTranslationsAndNamedPlaceholdersWithoutFalseDiagnostics()
    {
        const string enPo = "\uFEFF" + """
            msgid ""
            msgstr ""
            "Language: en\n"
            "Plural-Forms: nplurals=2; plural=(n != 1);\n"

            msgid "inv.item_count"
            msgid_plural "inv.item_count_plural"
            msgstr[0] "One item"
            msgstr[1] "{0} items"
            " in bag"

            msgid "combat.hit_log"
            msgstr "{attacker_name} dealt {damage:0} damage to {target.name}"

            msgid "hud.pending"
            msgstr "Wave {0}/{1}"
            """;

        const string zhPo = """
            msgid ""
            msgstr ""
            "Language: zh_CN\n"
            "Plural-Forms: nplurals=1; plural=0;\n"

            msgid "inv.item_count"
            msgid_plural "inv.item_count_plural"
            msgstr[0] "{0} 件物品"

            msgid "combat.hit_log"
            msgstr "{attacker_name} 对 {target.name} 造成了 {damage:0} 点伤害"

            msgid "hud.pending"
            msgstr ""
            """;

        var result = AdditionalTextGeneratorTestDriver.RunAndCompile<PoLocalizationGenerator>(
            [("Stubs.cs", LocalizationServiceStub)],
            [("localization/en/game.po", enPo), ("localization/zh_CN/game.po", zhPo)],
            out var outputCompilation);

        var compileErrors = outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToArray();
        var accessorSource = AdditionalTextGeneratorTestDriver.ToGeneratedSourceMap(result)["GFramework_Godot_Generated_LocalizationAccessor.g.cs"];

        Assert.Multiple(() =>
        {
            Assert.That(result.Diagnostics, Is.Empty);
            Assert.That(compileErrors, Is.Empty);
            Assert.That(accessorSource, Does.Contain("public string ItemCount(object? arg0)"));
            Assert.That(accessorSource, Does.Contain("public string HitLog()"));
            Assert.That(accessorSource, Does.Contain("public string Pending(object? arg0, object? arg1)"));
        });
    }

    private static ImmutableArray<Diagnostic> CompileWithGenerated(
        IEnumerable<string> userSources,
        IEnumerable<string> generatedSources)
    {
        var trees = userSources.Select(static text => CSharpSyntaxTree.ParseText(text)).ToList();
        trees.AddRange(generatedSources.Select(static text => CSharpSyntaxTree.ParseText(text)));
        var trustedAssemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?
                                .Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                                ?? [];
        var references = trustedAssemblies
            .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToArray();

        var compilation = CSharpCompilation.Create(
            "PoLocalizationConsumerCompilation",
            trees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return compilation.GetDiagnostics();
    }
}
