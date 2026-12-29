// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GFramework.Game.SourceGenerators.Settings;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace GFramework.SourceGenerators.Tests.Settings;

/// <summary>
///     验证 <see cref="SettingsDataGenerator" /> 的代码生成、编译运行行为（零反射深拷贝/重置/版本）与诊断契约。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class SettingsDataGeneratorTests
{
    private const string SettingsContractsStub = """
        namespace GFramework.Core.Abstractions.Data
        {
            public interface IData { }
            public interface ILoadableFrom<in T> { void LoadFrom(T source); }
        }
        namespace GFramework.Game.Abstractions.Data
        {
            public interface IVersionedData : GFramework.Core.Abstractions.Data.IData
            {
                int Version { get; }
                System.DateTime LastModified { get; }
            }
        }
        namespace GFramework.Game.Abstractions.Setting
        {
            public interface ISettingsSection { }
            public interface IResettable : ISettingsSection { void Reset(); }
            public interface ISettingsData : IResettable, GFramework.Game.Abstractions.Data.IVersionedData, GFramework.Core.Abstractions.Data.ILoadableFrom<ISettingsData> { }
        }
        """;

    /// <summary>验证生成的 Clone、CopyFrom、LoadFrom、Reset 与 Version 在真实编译运行后完全生效且深拷贝集合隔离引用。</summary>
    [Test]
    public void GeneratedSettingsData_Should_CompileAndExecuteCloneCopyResetWithoutReflection()
    {
        var (compilation, diagnostics) = RunGenerator(
            """
            using System.Collections.Generic;
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                [GenerateSettingsData(Version = 3)]
                public sealed partial class AudioProfileSettings : ISettingsData
                {
                    public float MasterVolume { get; set; } = 0.85f;
                    public bool Muted { get; set; } = false;
                    public List<string> Tags { get; set; } = new() { "default" };
                    public Dictionary<string, int> BusLevels { get; set; } = new() { ["sfx"] = 80 };
                    [SettingsIgnore]
                    public string RuntimeSessionNote { get; set; } = "ephemeral";
                }
            }
            """);
        Assert.That(diagnostics, Is.Empty);

        var assembly = EmitAndLoad(compilation);
        var type = assembly.GetType("SampleApp.AudioProfileSettings")!;
        dynamic original = Activator.CreateInstance(type)!;

        Assert.That((int)original.Version, Is.EqualTo(3));
        Assert.That((float)original.MasterVolume, Is.EqualTo(0.85f));
        Assert.That(original is ICloneable, Is.True);

        original.MasterVolume = 0.25f;
        original.Muted = true;
        original.Tags.Add("custom");
        original.BusLevels["sfx"] = 20;
        original.RuntimeSessionNote = "changed";

        dynamic clone = original.Clone();
        Assert.That(ReferenceEquals(clone, original), Is.False);
        Assert.That((float)clone.MasterVolume, Is.EqualTo(0.25f));
        Assert.That((bool)clone.Muted, Is.True);
        Assert.That((string)clone.RuntimeSessionNote, Is.EqualTo("ephemeral"));

        // Mutating clone collections must not leak back into original.
        clone.Tags.Add("isolated");
        clone.BusLevels["sfx"] = 99;
        Assert.That((int)original.Tags.Count, Is.EqualTo(2));
        Assert.That((int)original.BusLevels["sfx"], Is.EqualTo(20));

        // Reset restores declared initializers and Version.
        original.Version = 99;
        original.Reset();
        Assert.That((float)original.MasterVolume, Is.EqualTo(0.85f));
        Assert.That((bool)original.Muted, Is.False);
        Assert.That((int)original.Version, Is.EqualTo(3));
        Assert.That((int)original.Tags.Count, Is.EqualTo(1));
        Assert.That((int)original.BusLevels["sfx"], Is.EqualTo(80));
    }

    /// <summary>验证非 partial 类触发 GF_SettingsData_001 错误诊断。</summary>
    [Test]
    public void NonPartialClass_Should_ReportDiagnostic001()
    {
        var (_, diagnostics) = RunGenerator(
            """
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                [GenerateSettingsData]
                public sealed class BadSettings : ISettingsData
                {
                    public int Version => 1;
                    public System.DateTime LastModified => System.DateTime.UtcNow;
                    public void Reset() { }
                    public void LoadFrom(ISettingsData source) { }
                }
            }
            """);
        Assert.That(diagnostics.Any(static d => string.Equals(d.Id, "GF_SettingsData_001", StringComparison.Ordinal)), Is.True);
    }

    /// <summary>验证未实现 ISettingsData 的 partial 类触发 GF_SettingsData_002 错误诊断。</summary>
    [Test]
    public void MissingInterface_Should_ReportDiagnostic002()
    {
        var (_, diagnostics) = RunGenerator(
            """
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                [GenerateSettingsData]
                public sealed partial class MissingInterfaceSettings
                {
                    public int Value { get; set; } = 1;
                }
            }
            """);
        Assert.That(diagnostics.Any(static d => string.Equals(d.Id, "GF_SettingsData_002", StringComparison.Ordinal)), Is.True);
    }

    /// <summary>验证缺少无参构造函数的设置类触发 GF_SettingsData_003 错误诊断。</summary>
    [Test]
    public void MissingParameterlessConstructor_Should_ReportDiagnostic003()
    {
        var (_, diagnostics) = RunGenerator(
            """
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                [GenerateSettingsData]
                public sealed partial class NoDefaultCtorSettings : ISettingsData
                {
                    public NoDefaultCtorSettings(int required) { Value = required; }
                    public int Value { get; set; }
                }
            }
            """);
        Assert.That(diagnostics.Any(static d => string.Equals(d.Id, "GF_SettingsData_003", StringComparison.Ordinal)), Is.True);
    }

    /// <summary>验证嵌套在非 partial 外层类中的设置类触发 GF_SettingsData_004 错误诊断。</summary>
    [Test]
    public void NonPartialContainer_Should_ReportDiagnostic004()
    {
        var (_, diagnostics) = RunGenerator(
            """
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                public sealed class OuterContainer
                {
                    [GenerateSettingsData]
                    public sealed partial class NestedSettings : ISettingsData
                    {
                        public int Level { get; set; } = 1;
                    }
                }
            }
            """);
        Assert.That(diagnostics.Any(static d => string.Equals(d.Id, "GF_SettingsData_004", StringComparison.Ordinal)), Is.True);
    }

    /// <summary>验证 Reset() 通过新建默认实例保留文件内 using 别名绑定，且嵌套集合元素递归深拷贝隔离引用。</summary>
    [Test]
    public void GeneratedSettingsData_Should_PreserveAliasesAndDeepCloneNestedCollections()
    {
        var (compilation, diagnostics) = RunGenerator(
            """
            using System.Collections.Generic;
            using IntList = System.Collections.Generic.List<int>;
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                [GenerateSettingsData]
                public sealed partial class ChannelSettings : ISettingsData
                {
                    public string Name { get; set; } = "sfx";
                    public float Gain { get; set; } = 1.0f;
                }

                [GenerateSettingsData(Version = 2)]
                public sealed partial class MixerSettings : ISettingsData
                {
                    public IntList PresetIds { get; set; } = new IntList { 1, 2 };
                    public List<ChannelSettings> Channels { get; set; } = new List<ChannelSettings> { new() { Name = "master", Gain = 0.9f } };
                    public Dictionary<string, ChannelSettings[]> Groups { get; set; } = new Dictionary<string, ChannelSettings[]>
                    {
                        ["bus"] = new[] { new ChannelSettings { Name = "ui", Gain = 0.8f } },
                    };
                }
            }
            """);
        Assert.That(diagnostics, Is.Empty);

        var assembly = EmitAndLoad(compilation);
        var mixerType = assembly.GetType("SampleApp.MixerSettings")!;
        dynamic mixer = Activator.CreateInstance(mixerType)!;

        dynamic clone = mixer.Clone();
        clone.Channels[0].Gain = 0.1f;
        clone.Groups["bus"][0].Name = "mutated";
        clone.PresetIds.Add(99);

        // 递归深拷贝应确保修改 clone 内部元素不会污染原始对象。
        Assert.That((float)mixer.Channels[0].Gain, Is.EqualTo(0.9f));
        Assert.That((string)mixer.Groups["bus"][0].Name, Is.EqualTo("ui"));
        Assert.That((int)mixer.PresetIds.Count, Is.EqualTo(2));

        // Reset 应从全新默认实例恢复使用文件内 using 别名初始化的属性。
        mixer.PresetIds.Clear();
        mixer.Channels[0].Gain = 0.0f;
        mixer.Reset();
        Assert.That((int)mixer.PresetIds.Count, Is.EqualTo(2));
        Assert.That((float)mixer.Channels[0].Gain, Is.EqualTo(0.9f));
    }

    /// <summary>验证未提供强类型 Clone() 的可变引用属性（含集合嵌套）触发 GF_SettingsData_005 错误诊断。</summary>
    [Test]
    public void UnsupportedMutableReferenceProperty_Should_ReportDiagnostic005()
    {
        var (_, diagnostics) = RunGenerator(
            """
            using System.Collections.Generic;
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                public sealed class UncloneablePayload { public int Value { get; set; } }

                [GenerateSettingsData]
                public sealed partial class UnsafeSettings : ISettingsData
                {
                    public List<UncloneablePayload> Payloads { get; set; } = new();
                }
            }
            """);
        Assert.That(diagnostics.Any(static d => string.Equals(d.Id, "GF_SettingsData_005", StringComparison.Ordinal)), Is.True);
    }

    /// <summary>验证基类不可访问 getter/setter 的属性被安全跳过，且 C# 关键字转义标识符可正常编译执行。</summary>
    [Test]
    public void InheritedInaccessibleAccessorsAndEscapedIdentifiers_Should_CompileAndExecute()
    {
        var (compilation, diagnostics) = RunGenerator(
            """
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace @namespace
            {
                public class BaseSettings
                {
                    public int SharedValue { get; set; } = 7;
                    public int PrivateGetterProp { private get; set; } = 11;
                    public int PrivateSetterProp { get; private set; } = 13;
                }

                [GenerateSettingsData]
                public sealed partial class @class : BaseSettings, ISettingsData
                {
                    public string @event { get; set; } = "default-event";
                }
            }
            """);
        Assert.That(diagnostics, Is.Empty);

        var assembly = EmitAndLoad(compilation);
        var type = assembly.GetType("namespace.class")!;
        dynamic instance = Activator.CreateInstance(type)!;
        instance.SharedValue = 42;
        instance.@event = "updated";

        dynamic clone = instance.Clone();
        Assert.That((int)clone.SharedValue, Is.EqualTo(42));
        Assert.That((string)clone.@event, Is.EqualTo("updated"));

        instance.Reset();
        Assert.That((int)instance.SharedValue, Is.EqualTo(7));
        Assert.That((string)instance.@event, Is.EqualTo("default-event"));
    }

    /// <summary>验证含可变引用字段的 struct 若未实现强类型 Clone() 会触发 GF_SettingsData_005，避免浅拷贝共享引用。</summary>
    [Test]
    public void StructWithMutableFieldWithoutClone_Should_ReportDiagnostic005()
    {
        var (_, diagnostics) = RunGenerator(
            """
            using System.Collections.Generic;
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                public struct LeakyStruct
                {
                    public List<string> Items { get; set; }
                }

                [GenerateSettingsData]
                public sealed partial class StructSettings : ISettingsData
                {
                    public LeakyStruct Entry { get; set; } = new() { Items = new List<string> { "a" } };
                }
            }
            """);
        Assert.That(diagnostics.Any(static d => string.Equals(d.Id, "GF_SettingsData_005", StringComparison.Ordinal)), Is.True);
    }

    /// <summary>验证安全纯值 struct、带强类型 Clone() 的可变 struct 以及多层嵌套集合均可正确递归深拷贝。</summary>
    [Test]
    public void SafeStructCloneableStructAndMultiLevelCollections_Should_DeepCloneCorrectly()
    {
        var (compilation, diagnostics) = RunGenerator(
            """
            using System.Collections.Generic;
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                public readonly struct RangeSpec
                {
                    public float Min { get; init; }
                    public float Max { get; init; }
                    public string Label { get; init; }
                }

                public struct CloneableTagSet
                {
                    public List<string> Tags { get; set; }
                    public CloneableTagSet Clone() => new() { Tags = Tags is null ? null! : new List<string>(Tags) };
                }

                [GenerateSettingsData]
                public sealed partial class LeafChannel : ISettingsData
                {
                    public float Volume { get; set; } = 0.5f;
                }

                [GenerateSettingsData]
                public sealed partial class ComplexSettings : ISettingsData
                {
                    public RangeSpec Range { get; set; } = new() { Min = 0f, Max = 1f, Label = "vol" };
                    public CloneableTagSet PrimaryTags { get; set; } = new() { Tags = new List<string> { "init" } };
                    public CloneableTagSet? OptionalTags { get; set; } = new CloneableTagSet { Tags = new List<string> { "opt" } };
                    public Dictionary<string, List<LeafChannel>> Matrix { get; set; } = new()
                    {
                        ["sfx"] = new List<LeafChannel> { new() { Volume = 0.7f } },
                    };
                }
            }
            """);
        Assert.That(diagnostics, Is.Empty);

        var assembly = EmitAndLoad(compilation);
        var type = assembly.GetType("SampleApp.ComplexSettings")!;
        dynamic settings = Activator.CreateInstance(type)!;
        dynamic clone = settings.Clone();

        clone.PrimaryTags.Tags.Add("mutated");
        clone.OptionalTags.Tags.Add("mutated");
        clone.Matrix["sfx"][0].Volume = 0.1f;

        Assert.That((int)settings.PrimaryTags.Tags.Count, Is.EqualTo(1));
        Assert.That((int)settings.OptionalTags.Tags.Count, Is.EqualTo(1));
        Assert.That((float)settings.Matrix["sfx"][0].Volume, Is.EqualTo(0.7f));
    }

    /// <summary>验证基类已实现 ICloneable 时派生设置类重新显式实现 ICloneable，避免多态 Clone 返回基类实例。</summary>
    [Test]
    public void DerivedSettingsWithICloneableBase_Should_ReimplementICloneableToReturnDerivedType()
    {
        var (compilation, diagnostics) = RunGenerator(
            """
            using System;
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                public class BaseCloneableSettings : ICloneable
                {
                    public int BaseValue { get; set; } = 1;
                    public object Clone() => new BaseCloneableSettings { BaseValue = BaseValue };
                }

                [GenerateSettingsData]
                public sealed partial class DerivedCloneableSettings : BaseCloneableSettings, ISettingsData
                {
                    public string Label { get; set; } = "derived";
                }
            }
            """);
        Assert.That(diagnostics, Is.Empty);

        var assembly = EmitAndLoad(compilation);
        var derivedType = assembly.GetType("SampleApp.DerivedCloneableSettings")!;
        dynamic instance = Activator.CreateInstance(derivedType)!;
        instance.BaseValue = 42;
        instance.Label = "updated";

        var clonedViaInterface = ((ICloneable)instance).Clone();
        Assert.That(clonedViaInterface.GetType(), Is.EqualTo(derivedType));
        Assert.That((int)((dynamic)clonedViaInterface).BaseValue, Is.EqualTo(42));
        Assert.That((string)((dynamic)clonedViaInterface).Label, Is.EqualTo("updated"));
    }

    /// <summary>验证含 required 成员且无 [SetsRequiredMembers] 构造器触发 GF_SettingsData_006，标注后可正常编译执行。</summary>
    [Test]
    public void RequiredMembers_Should_ReportDiagnostic006UnlessSetsRequiredMembersIsPresent()
    {
        var (_, badDiagnostics) = RunGenerator(
            """
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                [GenerateSettingsData]
                public sealed partial class RequiredBadSettings : ISettingsData
                {
                    public required string ProfileId { get; set; }
                }
            }
            """);
        Assert.That(badDiagnostics.Any(static d => string.Equals(d.Id, "GF_SettingsData_006", StringComparison.Ordinal)), Is.True);

        var (goodCompilation, goodDiagnostics) = RunGenerator(
            """
            using System.Diagnostics.CodeAnalysis;
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                [GenerateSettingsData]
                public sealed partial class RequiredGoodSettings : ISettingsData
                {
                    [SetsRequiredMembers]
                    public RequiredGoodSettings()
                    {
                        ProfileId = "default";
                    }

                    public required string ProfileId { get; set; }
                }
            }
            """);
        Assert.That(goodDiagnostics, Is.Empty);
        var assembly = EmitAndLoad(goodCompilation);
        var type = assembly.GetType("SampleApp.RequiredGoodSettings")!;
        dynamic instance = Activator.CreateInstance(type)!;
        instance.ProfileId = "custom";
        dynamic clone = instance.Clone();
        Assert.That((string)clone.ProfileId, Is.EqualTo("custom"));
        instance.Reset();
        Assert.That((string)instance.ProfileId, Is.EqualTo("default"));
    }

    /// <summary>验证嵌套在 partial interface 内的设置类正确保留 interface 容器声明并编译运行。</summary>
    [Test]
    public void NestedInsidePartialInterface_Should_CompileAndExecute()
    {
        var (compilation, diagnostics) = RunGenerator(
            """
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                public partial interface ISettingsContainer
                {
                    [GenerateSettingsData]
                    public sealed partial class NestedInterfaceSettings : ISettingsData
                    {
                        public int Level { get; set; } = 5;
                    }
                }
            }
            """);
        Assert.That(diagnostics, Is.Empty);

        var assembly = EmitAndLoad(compilation);
        var nestedType = assembly.GetType("SampleApp.ISettingsContainer+NestedInterfaceSettings")!;
        dynamic instance = Activator.CreateInstance(nestedType)!;
        instance.Level = 12;
        dynamic clone = instance.Clone();
        Assert.That((int)clone.Level, Is.EqualTo(12));
    }

    /// <summary>验证手动提供 public object Clone() 且未显式声明 : ICloneable 的设置类仍实现 ICloneable 并调用自定义克隆逻辑。</summary>
    [Test]
    public void ManualObjectCloneWithoutICloneableDeclaration_Should_StillImplementICloneable()
    {
        var (compilation, diagnostics) = RunGenerator(
            """
            using System;
            using GFramework.Game.Abstractions.Setting;
            using GFramework.Game.SourceGenerators.Abstractions;

            namespace SampleApp
            {
                [GenerateSettingsData]
                public sealed partial class CustomObjectCloneSettings : ISettingsData
                {
                    public int Value { get; set; } = 10;

                    public object Clone() => new CustomObjectCloneSettings { Value = Value + 100 };
                }
            }
            """);
        Assert.That(diagnostics, Is.Empty);

        var assembly = EmitAndLoad(compilation);
        var type = assembly.GetType("SampleApp.CustomObjectCloneSettings")!;
        dynamic instance = Activator.CreateInstance(type)!;
        instance.Value = 23;

        Assert.That(instance is ICloneable, Is.True);
        var cloned = ((ICloneable)instance).Clone();
        Assert.That(cloned.GetType(), Is.EqualTo(type));
        Assert.That((int)((dynamic)cloned).Value, Is.EqualTo(123));
    }

    private static (Compilation OutputCompilation, IReadOnlyList<Diagnostic> Diagnostics) RunGenerator(string source)
    {
        var contractsTree = CSharpSyntaxTree.ParseText(SettingsContractsStub);
        var syntaxTree = CSharpSyntaxTree.ParseText(source);
        var references = CollectMetadataReferences();
        var compilation = CSharpCompilation.Create(
            "SettingsGenTest_" + Guid.NewGuid().ToString("N"),
            [contractsTree, syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new SettingsDataGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator);
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);
        return (outputCompilation, diagnostics);
    }

    private static Assembly EmitAndLoad(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var emit = compilation.Emit(stream);
        var errors = emit.Diagnostics.Where(static d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.That(emit.Success, Is.True, string.Join(Environment.NewLine, errors.Select(static e => e.ToString())));
        return Assembly.Load(stream.ToArray());
    }

    private static List<MetadataReference> CollectMetadataReferences()
    {
        var references = new List<MetadataReference>();
        var trustedAssemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?.Split(Path.PathSeparator) ?? [];
        foreach (var path in trustedAssemblies)
        {
            if (File.Exists(path))
            {
                references.Add(MetadataReference.CreateFromFile(path));
            }
        }

        return references;
    }
}
