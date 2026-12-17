// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Reflection;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Reflection;

/// <summary>
///     Verifies <c>GF_Reflect_001</c> reflection gate detection, safe allowlist behavior, and <c>.editorconfig</c>
///     toggle and per-file exemption semantics.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ReflectionUsageAnalyzerTests
{
    private const string EnabledConfig = """
        root = true
        [src/**.cs]
        gframework_reflection.forbid_reflection = true
        """;

    /// <summary>
    ///     Verifies <c>GF_Reflect_001</c> stays inactive when <c>gframework_reflection.forbid_reflection</c> is unset
    ///     or explicitly <see langword="false" />.
    /// </summary>
    [Test]
    public async Task ReflectionUsage_WhenDisabledOrUnset_ReportsNoDiagnostics()
    {
        const string source = """
            using System;
            using System.Reflection;

            namespace Demo;

            public sealed class LegacyReflector
            {
                public object? Create(Type type) => Activator.CreateInstance(type);

                public MethodInfo? Find(Type type) => type.GetMethod("Run");
            }
            """;

        var unsetDiagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/LegacyReflector.cs", source)]).ConfigureAwait(false);
        Assert.That(unsetDiagnostics, Is.Empty);

        const string disabledConfig = """
            root = true
            [src/**.cs]
            gframework_reflection.forbid_reflection = false
            """;
        var disabledDiagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/LegacyReflector.cs", source)],
            disabledConfig).ConfigureAwait(false);
        Assert.That(disabledDiagnostics, Is.Empty);
    }

    /// <summary>
    ///     Verifies <c>System.Reflection</c> and <c>System.Reflection.Emit</c> APIs are flagged when enabled.
    /// </summary>
    [Test]
    public async Task SystemReflectionAndEmit_ReportsGFReflect001()
    {
        const string source = """
            using System;
            using System.Reflection;
            using System.Reflection.Emit;

            namespace Demo;

            public sealed class Reflector
            {
                private readonly BindingFlags _flags = BindingFlags.Public;

                public void Run(MethodInfo method)
                {
                    _ = typeof(Reflector).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
                    _ = typeof(Reflector).Assembly.GetTypes();
                    _ = Assembly.Load("Demo");
                    _ = method.Invoke(null, null);
                    _ = new DynamicMethod("Dyn", typeof(void), Type.EmptyTypes);
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/Reflector.cs", source)],
            EnabledConfig).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.GreaterThanOrEqualTo(7));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ForbiddenReflectionUsage, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies reflection discovery APIs on <see cref="Type" /> and <see cref="Attribute" /> are flagged.
    /// </summary>
    [Test]
    public async Task TypeAndAttributeReflection_ReportsGFReflect001()
    {
        const string source = """
            using System;

            namespace Demo;

            public sealed class TypeInspector
            {
                public void Inspect(Type target)
                {
                    _ = target.GetMethod("Run");
                    _ = target.GetProperty("Value");
                    _ = target.GetField("_state");
                    _ = target.MakeGenericType(typeof(int));
                    _ = Type.GetType("Demo.TypeInspector");
                    _ = Attribute.GetCustomAttribute(target, typeof(ObsoleteAttribute));
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/TypeInspector.cs", source)],
            EnabledConfig).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(6));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ForbiddenReflectionUsage, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies dynamic instantiation, delegate invocation/creation, expression compilation, and method-group
    ///     references to reflection APIs are flagged.
    /// </summary>
    [Test]
    public async Task ActivatorDelegateExpressionAndMethodGroup_ReportsGFReflect001()
    {
        const string source = """
            using System;
            using System.Linq.Expressions;
            using System.Runtime.CompilerServices;

            namespace Demo;

            public sealed class DynamicRuntime
            {
                public void Execute(Type type, Delegate del, Expression<Func<int>> expr)
                {
                    _ = Activator.CreateInstance<object>();
                    _ = Activator.CreateInstance(type);
                    _ = RuntimeHelpers.GetUninitializedObject(type);
                    _ = del.DynamicInvoke();
                    _ = Delegate.CreateDelegate(typeof(Action), typeof(DynamicRuntime), nameof(NoOp));
                    _ = expr.Compile();
                    Func<string, Type?> lookup = Type.GetType;
                    _ = lookup;
                }

                public static void NoOp()
                {
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/DynamicRuntime.cs", source)],
            EnabledConfig).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(7));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ForbiddenReflectionUsage, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies C# <see langword="dynamic" /> declarations and operations are flagged by default and can be
    ///     toggled off via <c>gframework_reflection.forbid_dynamic = false</c>.
    /// </summary>
    [Test]
    public async Task DynamicUsage_RespectsForbidDynamicOption()
    {
        const string source = """
            namespace Demo;

            public sealed class DynamicConsumer
            {
                public void Handle(dynamic value)
                {
                    dynamic local = value;
                    _ = local.Ping();
                }
            }
            """;

        var flagged = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/DynamicConsumer.cs", source)],
            EnabledConfig).ConfigureAwait(false);
        Assert.That(flagged.Length, Is.GreaterThanOrEqualTo(3));
        Assert.That(flagged.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ForbiddenReflectionUsage, StringComparison.Ordinal)), Is.True);

        const string allowDynamicConfig = """
            root = true
            [src/**.cs]
            gframework_reflection.forbid_reflection = true
            gframework_reflection.forbid_dynamic = false
            """;
        var allowed = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/DynamicConsumer.cs", source)],
            allowDynamicConfig).ConfigureAwait(false);
        Assert.That(allowed, Is.Empty);
    }

    /// <summary>
    ///     Verifies reflection-based <c>System.Text.Json</c> calls, non-generic <c>JsonStringEnumConverter</c>,
    ///     and <c>DefaultJsonTypeInfoResolver</c> are flagged by default and can be toggled off via
    ///     <c>gframework_reflection.forbid_reflection_json = false</c>.
    /// </summary>
    [Test]
    public async Task ReflectionJson_ReportsGFReflect001_AndAllowsOptOut()
    {
        const string forbiddenSource = """
            using System.Text.Json;
            using System.Text.Json.Serialization;
            using System.Text.Json.Serialization.Metadata;

            namespace Demo;

            [JsonConverter(typeof(JsonStringEnumConverter))]
            public enum SampleKind
            {
                Alpha,
            }

            public sealed class JsonReflector
            {
                public string Dump(SampleKind kind)
                {
                    var converter = new JsonStringEnumConverter();
                    var resolver = new DefaultJsonTypeInfoResolver();
                    _ = converter;
                    _ = resolver;
                    var text = JsonSerializer.Serialize(kind);
                    _ = JsonSerializer.Deserialize<SampleKind>(text);
                    return text;
                }
            }
            """;

        var forbiddenDiagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/JsonReflector.cs", forbiddenSource)],
            EnabledConfig).ConfigureAwait(false);
        Assert.That(forbiddenDiagnostics.Length, Is.EqualTo(5));
        Assert.That(forbiddenDiagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ForbiddenReflectionUsage, StringComparison.Ordinal)), Is.True);

        const string allowJsonConfig = """
            root = true
            [src/**.cs]
            gframework_reflection.forbid_reflection = true
            gframework_reflection.forbid_reflection_json = false
            """;
        var optedOutDiagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/JsonReflector.cs", forbiddenSource)],
            allowJsonConfig).ConfigureAwait(false);
        Assert.That(optedOutDiagnostics, Is.Empty);
    }

    /// <summary>
    ///     Verifies source-generated <c>System.Text.Json</c> overloads and generic
    ///     <c>JsonStringEnumConverter&lt;TEnum&gt;</c> are allowed when the reflection gate is enabled.
    /// </summary>
    [Test]
    public async Task SourceGeneratedJson_ReportsNoDiagnostics()
    {
        const string safeSource = """
            using System.Text.Json;
            using System.Text.Json.Serialization;
            using System.Text.Json.Serialization.Metadata;

            namespace Demo;

            [JsonConverter(typeof(JsonStringEnumConverter<SafeKind>))]
            public enum SafeKind
            {
                Alpha,
            }

            public sealed class SafeJsonCodec
            {
                public string Dump(SafeKind kind, JsonTypeInfo<SafeKind> typeInfo, JsonSerializerContext context)
                {
                    var converter = new JsonStringEnumConverter<SafeKind>();
                    _ = converter;
                    var text = JsonSerializer.Serialize(kind, typeInfo);
                    _ = JsonSerializer.Deserialize(text, typeof(SafeKind), context);
                    return text;
                }
            }
            """;

        var safeDiagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/SafeJsonCodec.cs", safeSource)],
            EnabledConfig).ConfigureAwait(false);
        Assert.That(safeDiagnostics, Is.Empty);
    }

    /// <summary>
    ///     Verifies basic runtime type identity checks and embedded manifest resource loading are allowed by default,
    ///     while disabling <c>gframework_reflection.allow_embedded_resources</c> blocks embedded resource access too.
    /// </summary>
    [Test]
    public async Task SafeTypeChecksAndEmbeddedResources_RespectAllowEmbeddedResourcesOption()
    {
        const string source = """
            using System;
            using System.IO;
            using System.Reflection;

            namespace Demo;

            public sealed class CatalogLoader
            {
                public string Describe(object value)
                {
                    Type type = value.GetType();
                    var ok = typeof(CatalogLoader).IsAssignableFrom(type);
                    return ok ? type.FullName ?? type.Name : type.Name;
                }

                public Stream? OpenResource(string name)
                {
                    var assembly = typeof(CatalogLoader).Assembly;
                    _ = assembly.GetManifestResourceNames();
                    return assembly.GetManifestResourceStream(name);
                }
            }
            """;

        var defaultDiagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/CatalogLoader.cs", source)],
            EnabledConfig).ConfigureAwait(false);
        Assert.That(defaultDiagnostics, Is.Empty);

        const string forbidEmbeddedConfig = """
            root = true
            [src/**.cs]
            gframework_reflection.forbid_reflection = true
            gframework_reflection.allow_embedded_resources = false
            """;
        var strictDiagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/CatalogLoader.cs", source)],
            forbidEmbeddedConfig).ConfigureAwait(false);
        Assert.That(strictDiagnostics.Length, Is.EqualTo(3));
        Assert.That(strictDiagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ForbiddenReflectionUsage, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies generated files and explicit per-file <c>.editorconfig</c> exemptions are respected.
    /// </summary>
    [Test]
    public async Task GeneratedCodeAndPerFileExemption_AreSkipped()
    {
        const string reflectionBody = """
            using System;

            namespace Demo;

            public sealed class Sample
            {
                public object? Make(Type type) => Activator.CreateInstance(type);
            }
            """;
        const string autoGeneratedBody = "// <auto-generated/>\n" + reflectionBody;

        const string config = """
            root = true
            [src/**.cs]
            gframework_reflection.forbid_reflection = true

            [src/ExemptBridge.cs]
            gframework_reflection.forbid_reflection = false
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [
                ("src/Generated.g.cs", reflectionBody),
                ("src/HeaderGenerated.cs", autoGeneratedBody),
                ("src/ExemptBridge.cs", reflectionBody),
                ("src/Enforced.cs", reflectionBody),
            ],
            config).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(1));
        Assert.That(diagnostics[0].Id, Is.EqualTo(AnalyzerDiagnosticIds.ForbiddenReflectionUsage));
        Assert.That(diagnostics[0].Location.SourceTree?.FilePath, Is.EqualTo("src/Enforced.cs"));
    }

    /// <summary>
    ///     Verifies dynamic casts, unary/binary operators, and compound assignments on statically typed variables
    ///     are flagged when <c>forbid_dynamic</c> is enabled and allowed when disabled.
    /// </summary>
    [Test]
    public async Task DynamicOperatorsAndConversions_RespectForbidDynamicOption()
    {
        const string source = """
            namespace Demo;

            public static class DynamicMath
            {
                public static int Add(object x) => (int)((dynamic)x + 1);

                public static int Negate(object x) => (int)(-(dynamic)x);
            }
            """;

        var flagged = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/DynamicMath.cs", source)],
            EnabledConfig).ConfigureAwait(false);
        Assert.That(flagged.Length, Is.GreaterThanOrEqualTo(2));
        Assert.That(flagged.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ForbiddenReflectionUsage, StringComparison.Ordinal)), Is.True);

        const string allowDynamicConfig = """
            root = true
            [src/**.cs]
            gframework_reflection.forbid_reflection = true
            gframework_reflection.forbid_dynamic = false
            """;
        var allowed = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/DynamicMath.cs", source)],
            allowDynamicConfig).ConfigureAwait(false);
        Assert.That(allowed, Is.Empty);
    }

    /// <summary>
    ///     Verifies partial type attributes resolve <c>.editorconfig</c> policies from each attribute's declaring
    ///     file rather than sharing <c>Locations[0]</c>, regardless of source file ordering.
    /// </summary>
    [Test]
    public async Task PartialTypeAttributes_ResolvePolicyPerDeclaringFile()
    {
        const string exemptPart = """
            using System.Text.Json.Serialization;

            namespace Demo;

            [JsonConverter(typeof(JsonStringEnumConverter))]
            public partial class SplitModel
            {
                public int First { get; set; }
            }
            """;

        const string enforcedPart = """
            using System.Text.Json.Serialization;

            namespace Demo;

            [JsonConverter(typeof(JsonStringEnumConverter))]
            public partial class SplitModel
            {
                public int Second { get; set; }
            }
            """;

        const string config = """
            root = true
            [src/**.cs]
            gframework_reflection.forbid_reflection = true

            [src/SplitModel.Exempt.cs]
            gframework_reflection.forbid_reflection = false
            """;

        var exemptFirst = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [
                ("src/SplitModel.Exempt.cs", exemptPart),
                ("src/SplitModel.Enforced.cs", enforcedPart),
            ],
            config).ConfigureAwait(false);
        Assert.That(exemptFirst.Length, Is.EqualTo(1));
        Assert.That(exemptFirst[0].Location.SourceTree?.FilePath, Is.EqualTo("src/SplitModel.Enforced.cs"));

        var enforcedFirst = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [
                ("src/SplitModel.Enforced.cs", enforcedPart),
                ("src/SplitModel.Exempt.cs", exemptPart),
            ],
            config).ConfigureAwait(false);
        Assert.That(enforcedFirst.Length, Is.EqualTo(1));
        Assert.That(enforcedFirst[0].Location.SourceTree?.FilePath, Is.EqualTo("src/SplitModel.Enforced.cs"));
    }
}
