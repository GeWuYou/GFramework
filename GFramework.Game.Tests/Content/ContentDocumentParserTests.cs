// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Yaml.Content;
using YamlDotNet.Core;

namespace GFramework.Game.Tests.Content;

/// <summary>
///     验证内容包 YAML 解析器对危险自引用锚点映射键能够抛出可捕获异常而不触发栈溢出。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ContentDocumentParserTests
{
    /// <summary>
    ///     验证自引用锚点序列作为映射键时，<see cref="ContentDocumentParser.Parse" /> 会抛出可捕获异常
    ///     而不是触发无法捕获的 <see cref="StackOverflowException" />（CVE-2026-142212）。
    /// </summary>
    /// <param name="yamlText">包含自引用锚点映射键的恶意 YAML 文本。</param>
    [TestCase("&a [*a]: 1")]
    [TestCase("? &a [*a]\n: 1")]
    [TestCase("- ? &a [*a]\n  : 1")]
    public void Parse_Should_Throw_Catchable_Exception_For_SelfAliasing_MappingKey(string yamlText)
    {
        var exception = Assert.Catch<Exception>(() => ContentDocumentParser.Parse(yamlText));

        Assert.That(
            exception,
            Is.InstanceOf<InvalidOperationException>().Or.InstanceOf<YamlException>());
    }
}
