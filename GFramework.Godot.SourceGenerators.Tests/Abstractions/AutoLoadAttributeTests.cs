// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Reflection;
using GFramework.Godot.SourceGenerators.Tests.Core;

namespace GFramework.Godot.SourceGenerators.Tests.Abstractions;

/// <summary>
///     验证由 <see cref="GodotProjectMetadataGenerator" /> 通过 <c>RegisterPostInitializationOutput</c> 注入的
///     <c>AutoLoadAttribute</c> 参数约束。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class AutoLoadAttributeTests
{
    private static readonly Lazy<Type> EmittedAttributeType = new(CompileEmittedAutoLoadAttributeType);

    /// <summary>
    ///     验证构造函数会保留合法的 AutoLoad 名称。
    /// </summary>
    [Test]
    public void Constructor_Should_Store_Name_When_Name_Is_Valid()
    {
        var attribute = Activator.CreateInstance(EmittedAttributeType.Value, "GameServices")!;
        var name = (string?)EmittedAttributeType.Value.GetProperty("Name")!.GetValue(attribute);

        Assert.That(name, Is.EqualTo("GameServices"));
    }

    /// <summary>
    ///     验证构造函数会拒绝空引用。
    /// </summary>
    [Test]
    public void Constructor_Should_Throw_When_Name_Is_Null()
    {
        var invocation = Assert.Throws<TargetInvocationException>(() =>
            Activator.CreateInstance(EmittedAttributeType.Value, [null]));

        Assert.That(invocation!.InnerException, Is.InstanceOf<ArgumentNullException>());
        var exception = (ArgumentNullException)invocation.InnerException!;
        Assert.That(exception.ParamName, Is.EqualTo("name"));
    }

    /// <summary>
    ///     验证构造函数会拒绝空字符串与仅空白字符串。
    /// </summary>
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("\t")]
    public void Constructor_Should_Throw_When_Name_Is_Empty_Or_Whitespace(string name)
    {
        var invocation = Assert.Throws<TargetInvocationException>(() =>
            Activator.CreateInstance(EmittedAttributeType.Value, name));

        Assert.That(invocation!.InnerException, Is.InstanceOf<ArgumentException>());
        var exception = (ArgumentException)invocation.InnerException!;
        Assert.Multiple(() =>
        {
            Assert.That(exception.ParamName, Is.EqualTo("name"));
            Assert.That(exception.Message, Does.Contain("empty or whitespace"));
        });
    }

    private static Type CompileEmittedAutoLoadAttributeType()
    {
        _ = AdditionalTextGeneratorTestDriver.RunAndCompile<GodotProjectMetadataGenerator>(
            [("Stub.cs", "namespace Probe { public sealed class Empty { } }")],
            [],
            out var compilation);

        using var peStream = new MemoryStream();
        var emit = compilation.Emit(peStream);
        Assert.That(emit.Success, Is.True, string.Join(Environment.NewLine, emit.Diagnostics));

        var assembly = Assembly.Load(peStream.ToArray());
        var type = assembly.GetType("GFramework.Godot.SourceGenerators.Abstractions.AutoLoadAttribute", throwOnError: true)!;
        Assert.That(type.IsNotPublic, Is.True, "Post-init AutoLoadAttribute must be internal.");
        return type;
    }
}
