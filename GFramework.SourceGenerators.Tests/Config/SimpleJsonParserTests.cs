// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Json;

namespace GFramework.SourceGenerators.Tests.Config;

/// <summary>
///     验证零依赖内部 <see cref="SimpleJsonParser" /> 的完整 RFC 8259 语法解析、原始切片保真、
///     异常诊断与 <see cref="GFramework.Game.SourceGenerators.Config.SchemaConfigGenerator" /> 集成行为。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class SimpleJsonParserTests
{
    /// <summary>
    ///     验证转义字符串、Unicode 代理对、对象/数组原始文本切片与重复键覆盖语义。
    /// </summary>
    [Test]
    public void Parse_ShouldHandleStringsEscapesContainersAndRawSlices()
    {
        const string json = """
                            {
                              "title": "hello\nworld\t\"quoted\"\\path\/end",
                              "unicode": "\u0041\uD83D\uDE00",
                              "empty": "",
                              "arr": [1, { "k": "v" }],
                              "dup": "first",
                              "dup": "second"
                            }
                            """;

        var root = SimpleJsonParser.Parse(json);

        Assert.Multiple(() =>
        {
            Assert.That(root.ValueKind, Is.EqualTo(SimpleJsonValueKind.Object));
            Assert.That(root.TryGetProperty("title", out var title), Is.True);
            Assert.That(title.GetString(), Is.EqualTo("hello\nworld\t\"quoted\"\\path/end"));
            Assert.That(root.TryGetProperty("unicode", out var unicode), Is.True);
            Assert.That(unicode.GetString(), Is.EqualTo("A😀"));
            Assert.That(root.TryGetProperty("empty", out var empty), Is.True);
            Assert.That(empty.GetString(), Is.EqualTo(string.Empty));
            Assert.That(empty.GetRawText(), Is.EqualTo("\"\""));
            Assert.That(root.TryGetProperty("arr", out var arr), Is.True);
            Assert.That(arr.EnumerateArray(), Has.Count.EqualTo(2));
            Assert.That(arr.EnumerateArray()[1].GetRawText(), Is.EqualTo("{ \"k\": \"v\" }"));
            Assert.That(root.TryGetProperty("dup", out var dup), Is.True);
            Assert.That(dup.GetString(), Is.EqualTo("second"));
            Assert.That(root.TryGetProperty("missing", out var missing), Is.False);
            Assert.That(missing.ValueKind, Is.EqualTo(SimpleJsonValueKind.Undefined));
        });
    }

    /// <summary>
    ///     验证整数、长整数、科学计数法浮点数、负零、布尔与空值节点的类型判断与数值转换。
    /// </summary>
    [Test]
    public void Parse_ShouldHandleNumbersBooleansAndNullValues()
    {
        const string json = """
                            {
                              "intVal": -42,
                              "longVal": 9007199254740993,
                              "doubleVal": 1.5e-2,
                              "negZero": -0,
                              "flagTrue": true,
                              "flagFalse": false,
                              "nothing": null
                            }
                            """;

        var root = SimpleJsonParser.Parse(json);

        Assert.Multiple(() =>
        {
            Assert.That(root.TryGetProperty("intVal", out var intVal), Is.True);
            Assert.That(intVal.TryGetInt32(out var parsedInt), Is.True);
            Assert.That(parsedInt, Is.EqualTo(-42));
            Assert.That(root.TryGetProperty("longVal", out var longVal), Is.True);
            Assert.That(longVal.TryGetInt32(out _), Is.False);
            Assert.That(longVal.TryGetInt64(out var parsedLong), Is.True);
            Assert.That(parsedLong, Is.EqualTo(9007199254740993L));
            Assert.That(root.TryGetProperty("doubleVal", out var doubleVal), Is.True);
            Assert.That(doubleVal.TryGetInt64(out _), Is.False);
            Assert.That(doubleVal.GetDouble(), Is.EqualTo(0.015d).Within(1e-12));
            Assert.That(root.TryGetProperty("negZero", out var negZero), Is.True);
            Assert.That(negZero.TryGetInt32(out var parsedNegZero), Is.True);
            Assert.That(parsedNegZero, Is.EqualTo(0));
            Assert.That(root.TryGetProperty("flagTrue", out var flagTrue), Is.True);
            Assert.That(flagTrue.GetBoolean(), Is.True);
            Assert.That(root.TryGetProperty("flagFalse", out var flagFalse), Is.True);
            Assert.That(flagFalse.GetBoolean(), Is.False);
            Assert.That(root.TryGetProperty("nothing", out var nothing), Is.True);
            Assert.That(nothing.ValueKind, Is.EqualTo(SimpleJsonValueKind.Null));
            Assert.That(nothing.GetString(), Is.Null);
        });
    }

    /// <summary>
    ///     验证各类非法 JSON 语法（空输入、尾随逗号、前导零、孤立代理项、尾部多余字符等）均抛出 <see cref="SimpleJsonException" />。
    /// </summary>
    /// <param name="invalidJson">待校验的非法 JSON 文本。</param>
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("{")]
    [TestCase("{\"a\": 1,}")]
    [TestCase("[1, 2,]")]
    [TestCase("{\"a\": 01}")]
    [TestCase("{\"a\": 1.}")]
    [TestCase("{\"a\": 1e+}")]
    [TestCase("{\"a\": +1}")]
    [TestCase("{\"a\": tru}")]
    [TestCase("{\"a\": \"unterminated")]
    [TestCase("{\"a\": \"bad\\xescape\"}")]
    [TestCase("{\"a\": \"\\uD83D\"}")]
    [TestCase("{\"a\": \"\\uDE00\"}")]
    [TestCase("{\"a\": \"line\nbreak\"}")]
    [TestCase("{} {}")]
    public void Parse_ShouldThrowSimpleJsonExceptionForMalformedJson(string invalidJson)
    {
        Assert.Throws<SimpleJsonException>(() => SimpleJsonParser.Parse(invalidJson));
    }

    /// <summary>
    ///     验证超过最大嵌套深度的 JSON 会被拒绝以防止解析器栈溢出。
    /// </summary>
    [Test]
    public void Parse_ShouldRejectExcessiveNestingDepth()
    {
        var deepJson = new string('[', 70) + new string(']', 70);
        Assert.Throws<SimpleJsonException>(() => SimpleJsonParser.Parse(deepJson));
    }

    /// <summary>
    ///     验证非法 schema JSON 在生成器中仍上报 <c>GF_ConfigSchema_001</c> 错误诊断。
    /// </summary>
    [Test]
    public void SchemaConfigGenerator_ShouldReportInvalidSchemaJsonDiagnosticOnMalformedJson()
    {
        const string source = """
                              namespace TestApp
                              {
                                  public sealed class Dummy
                                  {
                                  }
                              }
                              """;

        const string invalidSchema = """
                                     {
                                       "type": "object",
                                       "properties": {
                                         "id": { "type": "integer" },
                                       }
                                     }
                                     """;

        var result = SchemaGeneratorTestDriver.Run(
            source,
            ("broken.schema.json", invalidSchema));

        var diagnostic = result.Results.Single().Diagnostics.Single();
        Assert.Multiple(() =>
        {
            Assert.That(diagnostic.Id, Is.EqualTo("GF_ConfigSchema_001"));
            Assert.That(diagnostic.Severity, Is.EqualTo(DiagnosticSeverity.Error));
            Assert.That(diagnostic.GetMessage(), Does.Contain("broken.schema.json"));
        });
    }
}
