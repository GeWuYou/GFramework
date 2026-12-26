// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.IO;
using System.Reflection;
using GFramework.Core.SourceGenerators.Enums;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GFramework.SourceGenerators.Tests.Enums;

/// <summary>
///     验证 <see cref="EnumExtensionsGenerator" /> 的零分配快速辅助方法（<c>ToStringFast</c>、
///     <c>TryParseFast</c>、<c>IsDefinedFast</c>、<c>GetValues</c> 与固定参数 <c>IsIn</c> 重载）的生成、编译与运行行为。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class EnumExtensionsGeneratorFastHelpersTests
{
    private const string AttributeStubSource = """
        using System;

        namespace GFramework.Core.SourceGenerators.Abstractions.Enums
        {
            [AttributeUsage(AttributeTargets.Enum)]
            public sealed class GenerateEnumExtensionsAttribute : Attribute
            {
                public bool GenerateIsMethods { get; set; } = true;
                public bool GenerateIsInMethod { get; set; } = true;
                public bool GenerateFastHelpers { get; set; }
                public bool GenerateToStringFast { get; set; }
                public bool GenerateTryParseFast { get; set; }
                public bool GenerateIsDefinedFast { get; set; }
                public bool GenerateDefinedValues { get; set; }
            }
        }
        """;
    /// <summary>
    ///     验证启用 <c>GenerateFastHelpers</c> 后，包含别名枚举值的枚举可零错误编译并正确执行全部生成方法。
    /// </summary>
    [Test]
    public void GenerateFastHelpers_ShouldCompileAndExecuteWithDuplicateValues()
    {
        const string source = """
            using System;
            using GFramework.Core.SourceGenerators.Abstractions.Enums;

            namespace SampleApp
            {
                [GenerateEnumExtensions(GenerateFastHelpers = true)]
                public enum SampleState
                {
                    Idle = 0,
                    Running = 1,
                    Active = 1,
                    Stopped = 2,
                }

                public static class Probe
                {
                    public static string Run()
                    {
                        var ok1 = SampleState.Running.ToStringFast() == "Running";
                        var ok2 = ((SampleState)99).ToStringFast() == "99";
                        var ok3 = SampleStateExtensions.TryParseFast("Active".AsSpan(), out var parsed) && parsed == SampleState.Active;
                        var ok4 = SampleStateExtensions.TryParseFast("stopped", out var parsedIgnoreCase, ignoreCase: true) && parsedIgnoreCase == SampleState.Stopped;
                        var ok5 = !SampleStateExtensions.TryParseFast("Missing", out _);
                        var ok6 = SampleState.Idle.IsDefinedFast() && !((SampleState)99).IsDefinedFast();
                        var ok7 = SampleStateExtensions.GetValues().Length == 4;
                        var ok8 = SampleState.Stopped.IsIn(SampleState.Idle, SampleState.Stopped)
                            && SampleState.Running.IsIn(SampleState.Idle, SampleState.Running, SampleState.Stopped)
                            && SampleState.Idle.IsIn(SampleState.Idle, SampleState.Running, SampleState.Stopped, SampleState.Active);
                        return $"{ok1},{ok2},{ok3},{ok4},{ok5},{ok6},{ok7},{ok8}";
                    }
                }
            }
            """;

        var result = CompileAndRunProbe(source);
        Assert.That(result, Is.EqualTo("True,True,True,True,True,True,True,True"));
    }

    /// <summary>
    ///     验证可单独启用单个快速辅助开关而不生成其余辅助方法。
    /// </summary>
    [Test]
    public void IndividualFastSwitches_ShouldEmitOnlyRequestedMembers()
    {
        const string source = """
            using GFramework.Core.SourceGenerators.Abstractions.Enums;

            namespace SampleApp
            {
                [GenerateEnumExtensions(GenerateIsMethods = false, GenerateIsInMethod = false, GenerateToStringFast = true, GenerateIsDefinedFast = true)]
                public enum MinimalMode
                {
                    Alpha,
                    Beta,
                }
            }
            """;

        var driver = CreateDriver(source, out var outputCompilation, out var diagnostics);
        _ = driver;

        Assert.That(diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);
        var generated = outputCompilation.SyntaxTrees.Last().ToString();
        Assert.Multiple(() =>
        {
            Assert.That(generated, Does.Contain("ToStringFast"));
            Assert.That(generated, Does.Contain("IsDefinedFast"));
            Assert.That(generated, Does.Not.Contain("TryParseFast"));
            Assert.That(generated, Does.Not.Contain("GetValues"));
        });
    }

    /// <summary>
    ///     验证包含 C# 关键字成员（如 <c>@default</c>）及 <c>DefinedFast</c> 成员时仍可零错误编译与运行。
    /// </summary>
    [Test]
    public void KeywordMemberAndDefinedFastMember_ShouldCompileAndExecute()
    {
        const string source = """
            using GFramework.Core.SourceGenerators.Abstractions.Enums;

            namespace SampleApp
            {
                [GenerateEnumExtensions(GenerateFastHelpers = true)]
                public enum KeywordState
                {
                    @default = 0,
                    DefinedFast = 1,
                    In = 2,
                }

                public static class Probe
                {
                    public static string Run()
                    {
                        var name = KeywordState.@default.ToStringFast();
                        var parsedOk = KeywordStateExtensions.TryParseFast("default", out var parsed) && parsed == KeywordState.@default;
                        var defaultIsDefined = KeywordState.@default.IsDefinedFast();
                        var definedFastIsDefined = KeywordState.DefinedFast.IsDefinedFast();
                        var unknownIsDefined = !((KeywordState)99).IsDefinedFast();
                        var perMemberCheck = KeywordState.DefinedFast.IsDefinedFastValue() && !KeywordState.@default.IsDefinedFastValue();
                        var inMemberCheck = KeywordState.In.IsIn() && !KeywordState.@default.IsIn();
                        return $"{name},{parsedOk},{defaultIsDefined},{definedFastIsDefined},{unknownIsDefined},{perMemberCheck},{inMemberCheck},{KeywordStateExtensions.GetValues().Length}";
                    }
                }
            }
            """;

        var result = CompileAndRunProbe(source);
        Assert.That(result, Is.EqualTo("default,True,True,True,True,True,True,3"));
    }

    /// <summary>
    ///     验证不同命名空间下的同名枚举不会发生 HintName 冲突，且 <see langword="internal" /> 枚举生成匹配可见性的扩展类并零错误编译。
    /// </summary>
    [Test]
    public void SameShortNameAcrossNamespacesAndInternalEnum_ShouldCompileWithoutCollisionOrAccessibilityError()
    {
        const string source = """
            using GFramework.Core.SourceGenerators.Abstractions.Enums;

            namespace SampleAlpha
            {
                [GenerateEnumExtensions]
                public enum Status
                {
                    Ready,
                }
            }

            namespace SampleBeta
            {
                [GenerateEnumExtensions]
                internal enum Status
                {
                    Busy,
                }
            }

            namespace SampleApp
            {
                using SampleAlpha;
                using SampleBeta;

                public static class Probe
                {
                    public static string Run()
                    {
                        var a = SampleAlpha.Status.Ready.IsReady();
                        var b = SampleBeta.Status.Busy.IsBusy();
                        return $"{a},{b}";
                    }
                }
            }
            """;

        var result = CompileAndRunProbe(source);
        Assert.That(result, Is.EqualTo("True,True"));
    }

    /// <summary>
    ///     验证命名空间点号与下划线边界不同的枚举（如 <c>A.B_C</c> 与 <c>A_B.C</c>）不会发生 HintName 冲突。
    /// </summary>
    [Test]
    public void NamespaceAndUnderscoreBoundaries_ShouldGenerateDistinctHintNamesWithoutCollision()
    {
        const string underscoreNamespace = "A_B";
        var source = $$"""
            using GFramework.Core.SourceGenerators.Abstractions.Enums;

            namespace A
            {
                [GenerateEnumExtensions]
                public enum B_C
                {
                    First,
                }
            }

            namespace {{underscoreNamespace}}
            {
                [GenerateEnumExtensions]
                public enum C
                {
                    Second,
                }
            }

            namespace SampleApp
            {
                using A;
                using {{underscoreNamespace}};

                public static class Probe
                {
                    public static string Run()
                    {
                        return $"{A.B_C.First.IsFirst()},{A_B.C.Second.IsSecond()}";
                    }
                }
            }
            """;

        var result = CompileAndRunProbe(source);
        Assert.That(result, Is.EqualTo("True,True"));
    }

    private const string NestedEnumsAndNullableIsInSource = """
        #nullable enable
        using GFramework.Core.SourceGenerators.Abstractions.Enums;

        namespace SampleApp
        {
            public sealed class OuterA
            {
                [GenerateEnumExtensions(GenerateFastHelpers = true)]
                public enum Status
                {
                    Ready,
                    Done,
                }
            }

            internal sealed class OuterB
            {
                [GenerateEnumExtensions(GenerateFastHelpers = true)]
                public enum Status
                {
                    Waiting,
                    Failed,
                }
            }

            public sealed class GenericBox<T> where T : class
            {
                [GenerateEnumExtensions(GenerateFastHelpers = true)]
                public enum Mode
                {
                    Fast,
                    Safe,
                }
            }

            public sealed class PrivateOwner
            {
                [GenerateEnumExtensions]
                private enum HiddenKind
                {
                    Secret,
                }

                public static int Touch() => (int)HiddenKind.Secret;
            }

            public static class Probe
            {
                public static string Run()
                {
                    var aOk = OuterA.Status.Ready.IsReady()
                        && !OuterA.Status.Ready.IsIn(null)
                        && OuterA.Status.Done.IsIn(OuterA.Status.Ready, OuterA.Status.Done)
                        && OuterA__Status_NestedExtensions.GetValues().Length == 2;
                    var bOk = OuterB.Status.Waiting.IsWaiting()
                        && OuterB__Status_NestedExtensions.TryParseFast((string?)null, out _) == false
                        && OuterB__Status_NestedExtensions.GetValues().Length == 2;
                    var gOk = GenericBox<string>.Mode.Fast.IsFast()
                        && GenericBox<string>.Mode.Safe.IsIn(GenericBox<string>.Mode.Fast, GenericBox<string>.Mode.Safe)
                        && GenericBox_1__Mode_NestedExtensions.GetValues<string>().Length == 2;
                    return $"{aOk},{bOk},{gOk},{PrivateOwner.Touch()}";
                }
            }
        }
        """;

    /// <summary>
    ///     验证嵌套枚举（含不同外层容器同名枚举、泛型外层容器及 <see langword="internal" />/<see langword="private" /> 可见性）
    ///     生成无冲突扩展类、启用 <c>#nullable enable</c>，且 <c>IsIn(null)</c> 与快速辅助方法均可零警告编译运行。
    /// </summary>
    [Test]
    public void NestedEnumsAndNullableIsIn_ShouldCompileAndExecuteWithoutCollisions()
    {
        _ = CreateDriver(NestedEnumsAndNullableIsInSource, out var outputCompilation, out var diagnostics);
        Assert.That(diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);

        var generatedTexts = outputCompilation.SyntaxTrees
            .Where(static tree => tree.FilePath.EndsWith(".EnumExtensions.g.cs", StringComparison.Ordinal))
            .Select(static tree => tree.ToString())
            .ToArray();
        Assert.That(generatedTexts, Has.Length.EqualTo(3));
        Assert.That(generatedTexts, Has.All.Contain("#nullable enable"));

        var result = CompileAndRunProbe(NestedEnumsAndNullableIsInSource);
        Assert.That(result, Is.EqualTo("True,True,True,0"));
    }

    private const string TopLevelAndNestedUnderscoreCollisionSource = """
        #nullable enable
        using GFramework.Core.SourceGenerators.Abstractions.Enums;

        namespace SampleApp
        {
            [GenerateEnumExtensions(GenerateFastHelpers = true)]
            public enum Outer_Status
            {
                TopA,
                TopB,
            }

            public sealed class Outer
            {
                [GenerateEnumExtensions(GenerateFastHelpers = true)]
                public enum Status
                {
                    NestedA,
                    NestedB,
                    NestedC,
                }
            }

            public sealed class A
            {
                [GenerateEnumExtensions(GenerateFastHelpers = true)]
                public enum B_C
                {
                    First,
                }
            }

            public sealed class A_B
            {
                [GenerateEnumExtensions(GenerateFastHelpers = true)]
                public enum C
                {
                    Second,
                    Third,
                }
            }

            public static class Probe
            {
                public static string Run()
                {
                    var topOk = Outer_Status.TopA.IsTopA()
                        && Outer_Status.TopB.ToStringFast() == "TopB"
                        && Outer_StatusExtensions.GetValues().Length == 2
                        && Outer_StatusExtensions.TryParseFast("TopA", out var topParsed)
                        && topParsed == Outer_Status.TopA;
                    var nestedOk = Outer.Status.NestedA.IsNestedA()
                        && Outer.Status.NestedC.ToStringFast() == "NestedC"
                        && Outer__Status_NestedExtensions.GetValues().Length == 3
                        && Outer__Status_NestedExtensions.TryParseFast("NestedB", out var nestedParsed)
                        && nestedParsed == Outer.Status.NestedB;
                    var splitOneOk = A.B_C.First.IsFirst()
                        && A__B_0C_NestedExtensions.GetValues().Length == 1;
                    var splitTwoOk = A_B.C.Second.IsSecond()
                        && A_0B__C_NestedExtensions.GetValues().Length == 2;
                    return $"{topOk},{nestedOk},{splitOneOk},{splitTwoOk}";
                }
            }
        }
        """;

    /// <summary>
    ///     验证同命名空间内顶层带下划线枚举（如 <c>Outer_Status</c>）、嵌套枚举（如 <c>Outer.Status</c>）以及不同下划线切分嵌套枚举
    ///     （如 <c>A.B_C</c> 与 <c>A_B.C</c>）在启用 <c>GenerateFastHelpers</c> 时不会发生扩展类名或无参 <c>GetValues()</c> 冲突。
    /// </summary>
    [Test]
    public void TopLevelUnderscoreAndNestedEnums_ShouldNotCollideWithFastHelpers()
    {
        _ = CreateDriver(TopLevelAndNestedUnderscoreCollisionSource, out var outputCompilation, out var diagnostics);
        Assert.That(diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);

        var compilerDiagnostics = outputCompilation
            .GetDiagnostics()
            .Where(static d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.That(
            compilerDiagnostics,
            Is.Empty,
            string.Join(Environment.NewLine, compilerDiagnostics.Select(static d => d.ToString())));

        var result = CompileAndRunProbe(TopLevelAndNestedUnderscoreCollisionSource);
        Assert.That(result, Is.EqualTo("True,True,True,True"));
    }

    /// <summary>
    ///     运行 <see cref="EnumExtensionsGenerator" />、编译生成结果并执行 <c>SampleApp.Probe.Run()</c> 返回结果字符串。
    /// </summary>
    /// <param name="source">包含目标枚举与 <c>SampleApp.Probe</c> 的测试源码。</param>
    /// <returns><c>SampleApp.Probe.Run()</c> 的返回值。</returns>
    private static string CompileAndRunProbe(string source)
    {
        _ = CreateDriver(source, out var outputCompilation, out var generatorDiagnostics);
        Assert.That(generatorDiagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error), Is.Empty);

        using var peStream = new MemoryStream();
        var emitResult = outputCompilation.Emit(peStream);
        Assert.That(
            emitResult.Success,
            Is.True,
            string.Join(Environment.NewLine, emitResult.Diagnostics.Select(static d => d.ToString())));

        var assembly = Assembly.Load(peStream.ToArray());
        var probeType = assembly.GetType("SampleApp.Probe", throwOnError: true)!;
        var method = probeType.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
        return (string)method.Invoke(obj: null, parameters: null)!;
    }

    /// <summary>
    ///     使用内联特性桩与测试源码创建 Roslyn 编译并运行 <see cref="EnumExtensionsGenerator" />。
    /// </summary>
    /// <param name="source">测试消费端源码。</param>
    /// <param name="outputCompilation">运行生成器后的输出编译。</param>
    /// <param name="diagnostics">生成器产生的诊断集合。</param>
    /// <returns>执行后的 <see cref="GeneratorDriver" /> 实例。</returns>
    private static GeneratorDriver CreateDriver(
        string source,
        out Compilation outputCompilation,
        out ImmutableArray<Diagnostic> diagnostics)
    {
        var stubTree = CSharpSyntaxTree.ParseText(AttributeStubSource, path: "AttributeStub.cs");
        var syntaxTree = CSharpSyntaxTree.ParseText(source, path: "Consumer.cs");
        var references = CreateReferences();
        var compilation = CSharpCompilation.Create(
            "EnumFastHelpersTestAssembly",
            [stubTree, syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(new EnumExtensionsGenerator().AsSourceGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out outputCompilation, out diagnostics);
        return driver;
    }

    /// <summary>
    ///     从当前运行时受信任平台程序集加载内存编译所需的元数据引用。
    /// </summary>
    /// <returns>不可变元数据引用数组。</returns>
    private static ImmutableArray<MetadataReference> CreateReferences()
    {
        var trustedAssemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?
                                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                                ?? [];
        return [.. trustedAssemblies.Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))];
    }
}
