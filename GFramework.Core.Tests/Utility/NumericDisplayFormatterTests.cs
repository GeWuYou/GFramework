// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Numerics;
using GFramework.Core.Abstractions.Utility.Numeric;
using GFramework.Core.Extensions;
using GFramework.Core.Utility.Numeric;

namespace GFramework.Core.Tests.Utility;

[TestFixture]
[Category("Unit")]
public class NumericDisplayFormatterTests
{
    [Test]
    public void FormatCompact_ShouldReturnPlainText_WhenValueIsBelowThreshold()
    {
        var result = NumericDisplay.FormatCompact(950);

        Assert.That(result, Is.EqualTo("950"));
    }

    [Test]
    public void FormatCompact_ShouldFormatInt_AsCompactText()
    {
        var result = NumericDisplay.FormatCompact(1_200);

        Assert.That(result, Is.EqualTo("1.2K"));
    }

    [Test]
    public void FormatCompact_ShouldFormatLong_AsCompactText()
    {
        var result = NumericDisplay.FormatCompact(1_000_000L);

        Assert.That(result, Is.EqualTo("1M"));
    }

    [Test]
    public void FormatCompact_ShouldFormatDecimal_AsCompactText()
    {
        var result = NumericDisplay.FormatCompact(1_234.56m);

        Assert.That(result, Is.EqualTo("1.2K"));
    }

    [Test]
    public void FormatCompact_ShouldFormatNegativeValues()
    {
        var result = NumericDisplay.FormatCompact(-1_250);

        Assert.That(result, Is.EqualTo("-1.3K"));
    }

    [Test]
    public void FormatCompact_ShouldPromoteRoundedBoundary_ToNextSuffix()
    {
        var result = NumericDisplay.FormatCompact(999_950);

        Assert.That(result, Is.EqualTo("1M"));
    }

    [Test]
    public void Format_ShouldRespectFormatProvider()
    {
        var result = NumericDisplay.Format(1_234.5m, new NumericFormatOptions
        {
            CompactThreshold = 10_000m,
            FormatProvider = CultureInfo.GetCultureInfo("de-DE"),
        });

        Assert.That(result, Is.EqualTo("1234,5"));
    }

    [Test]
    public void Format_ShouldUseGroupingBelowThreshold_WhenEnabled()
    {
        var result = NumericDisplay.Format(12_345, new NumericFormatOptions
        {
            CompactThreshold = 1_000_000m,
            UseGroupingBelowThreshold = true,
            FormatProvider = CultureInfo.InvariantCulture,
        });

        Assert.That(result, Is.EqualTo("12,345"));
    }

    [Test]
    public void Format_ShouldSupportCustomSuffixRule()
    {
        var rule = new NumericSuffixFormatRule("custom",
        [
            new NumericSuffixThreshold(10m, "X"),
            new NumericSuffixThreshold(100m, "Y"),
        ]);

        var result = NumericDisplay.Format(123, new NumericFormatOptions
        {
            Rule = rule,
            CompactThreshold = 10m,
            FormatProvider = CultureInfo.InvariantCulture,
        });

        Assert.That(result, Is.EqualTo("1.2Y"));
    }

    /// <summary>验证自定义阈值除数比例超出 decimal 表示范围时仍可正常构造并格式化。</summary>
    [Test]
    public void SuffixRule_ShouldAllowExtremeDivisorRatios_WithoutConstructorOverflow()
    {
        var rule = new NumericSuffixFormatRule("extreme",
        [
            new NumericSuffixThreshold(0.1m, "A"),
            new NumericSuffixThreshold(decimal.MaxValue, "B"),
        ]);

        var options = new NumericFormatOptions
        {
            Rule = rule,
            CompactThreshold = 1m,
            FormatProvider = CultureInfo.InvariantCulture,
        };

        Assert.Multiple(() =>
        {
            Assert.That(NumericDisplay.Format(0m, options), Is.EqualTo("0"));
            Assert.That(NumericDisplay.Format(0.5m, options), Is.EqualTo("0.5"));
            Assert.That(NumericDisplay.Format(decimal.MaxValue, options), Is.EqualTo("1B"));
        });
    }

    /// <summary>验证可精确表示的 decimal 阈值比例在 double 舍入进位判断中不因二进制浮点除法误差失效。</summary>
    [Test]
    public void SuffixRule_ShouldPreserveExactDecimalPromotionRatio_ForDoubleValues()
    {
        var rule = new NumericSuffixFormatRule("exact-ratio",
        [
            new NumericSuffixThreshold(0.7m, "A"),
            new NumericSuffixThreshold(2.1m, "B"),
        ]);

        var options = new NumericFormatOptions
        {
            Rule = rule,
            CompactThreshold = 0.7m,
            MaxDecimalPlaces = 0,
            FormatProvider = CultureInfo.InvariantCulture,
        };

        Assert.That(NumericDisplay.Format(2.09d, options), Is.EqualTo("1B"));
    }

    [Test]
    public void Format_ShouldHandlePositiveInfinity()
    {
        var result = NumericDisplay.Format(double.PositiveInfinity, new NumericFormatOptions
        {
            FormatProvider = CultureInfo.InvariantCulture,
        });

        Assert.That(result, Is.EqualTo("Infinity"));
    }

    [Test]
    public void Format_ObjectOverload_ShouldDispatchToNumericFormatter()
    {
        var result = NumericDisplay.Format((object)1_234m);

        Assert.That(result, Is.EqualTo("1.2K"));
    }

    [Test]
    public void ToCompactString_ShouldUseNumericExtension()
    {
        var result = 15_320.ToCompactString();

        Assert.That(result, Is.EqualTo("15.3K"));
    }

    /// <summary>验证运行时对象重载覆盖全部内置数值类型与非数值回退路径。</summary>
    [Test]
    public void Format_ObjectOverload_ShouldHandleAllNumericPrimitivesAndFallbacks()
    {
        var options = new NumericFormatOptions { FormatProvider = CultureInfo.InvariantCulture };

        Assert.Multiple(() =>
        {
            Assert.That(NumericDisplay.Format((object)(byte)200, options), Is.EqualTo("200"));
            Assert.That(NumericDisplay.Format((object)(sbyte)-12, options), Is.EqualTo("-12"));
            Assert.That(NumericDisplay.Format((object)(short)2_500, options), Is.EqualTo("2.5K"));
            Assert.That(NumericDisplay.Format((object)(ushort)3_500, options), Is.EqualTo("3.5K"));
            Assert.That(NumericDisplay.Format((object)4_500, options), Is.EqualTo("4.5K"));
            Assert.That(NumericDisplay.Format((object)5_500u, options), Is.EqualTo("5.5K"));
            Assert.That(NumericDisplay.Format((object)6_500L, options), Is.EqualTo("6.5K"));
            Assert.That(NumericDisplay.Format((object)7_500UL, options), Is.EqualTo("7.5K"));
            Assert.That(NumericDisplay.Format((object)(nint)8_500, options), Is.EqualTo("8.5K"));
            Assert.That(NumericDisplay.Format((object)(nuint)9_500, options), Is.EqualTo("9.5K"));
            Assert.That(NumericDisplay.Format((object)1_500f, options), Is.EqualTo("1.5K"));
            Assert.That(NumericDisplay.Format((object)2_500d, options), Is.EqualTo("2.5K"));
            Assert.That(NumericDisplay.Format((object)new BigInteger(1_200_000), options), Is.EqualTo("1.2M"));
            Assert.That(NumericDisplay.FormatCompact((object)12_500, 1, CultureInfo.InvariantCulture), Is.EqualTo("12.5K"));
            Assert.That(NumericDisplay.Format((object)"plain-text", options), Is.EqualTo("plain-text"));
            Assert.That(NumericDisplay.Format((object)new DateOnly(2026, 1, 2), options), Is.EqualTo("01/02/2026"));
        });
    }

    /// <summary>验证 BigInteger 超出 decimal 范围、浮点特殊值与进位逻辑。</summary>
    [Test]
    public void Format_ShouldHandleBigIntegerOverflowSpecialFloatsAndDoublePromotion()
    {
        var options = new NumericFormatOptions { FormatProvider = CultureInfo.InvariantCulture };
        var huge = BigInteger.Pow(10, 35);
        var astronomical = BigInteger.Pow(10, 400);

        Assert.Multiple(() =>
        {
            Assert.That(NumericDisplay.Format(huge, options), Does.EndWith("T"));
            Assert.That(NumericDisplay.Format(astronomical, options), Is.EqualTo("Infinity"));
            Assert.That(NumericDisplay.Format(float.NaN, options), Is.EqualTo("NaN"));
            Assert.That(NumericDisplay.Format(float.NegativeInfinity, options), Is.EqualTo("-Infinity"));
            Assert.That(NumericDisplay.Format(999_950d, options), Is.EqualTo("1M"));
            Assert.That(NumericDisplay.Format(-2_500d, options), Is.EqualTo("-2.5K"));
            Assert.That(NumericDisplay.Format(500d, options), Is.EqualTo("500"));
        });
    }

    /// <summary>验证小数位固定显示、零小数位与自定义 IConvertible / 非数值规则回退。</summary>
    [Test]
    public void SuffixRule_ShouldRespectDecimalOptionsAndCustomConvertibles()
    {
        var rule = NumericSuffixFormatRule.InternationalCompact;
        var fixedDecimals = new NumericFormatOptions
        {
            MaxDecimalPlaces = 2,
            MinDecimalPlaces = 1,
            TrimTrailingZeros = false,
            FormatProvider = CultureInfo.InvariantCulture,
        };
        var zeroDecimals = new NumericFormatOptions
        {
            MaxDecimalPlaces = 0,
            FormatProvider = CultureInfo.InvariantCulture,
        };
        var highThresholdBelowFirstRule = new NumericFormatOptions
        {
            CompactThreshold = 100m,
            FormatProvider = CultureInfo.InvariantCulture,
        };

        Assert.Multiple(() =>
        {
            Assert.That(rule.Name, Is.EqualTo("compact"));
            Assert.That(NumericDisplay.Format(1_200, fixedDecimals), Is.EqualTo("1.20K"));
            Assert.That(NumericDisplay.Format(1_200, zeroDecimals), Is.EqualTo("1K"));
            Assert.That(NumericDisplay.Format(500m, highThresholdBelowFirstRule), Is.EqualTo("500"));
            Assert.That(NumericDisplay.Format(500d, highThresholdBelowFirstRule), Is.EqualTo("500"));
            Assert.That(rule.TryFormat<object?>(value: null, zeroDecimals, out var nullRes), Is.False);
            Assert.That(nullRes, Is.Empty);
            Assert.That(rule.TryFormat(new CustomConvertible(1_500m), fixedDecimals, out var convRes), Is.True);
            Assert.That(convRes, Is.EqualTo("1.50K"));
            Assert.That(rule.TryFormat(new ThrowingConvertible(), zeroDecimals, out _), Is.False);
            Assert.That(rule.TryFormat(new object(), zeroDecimals, out _), Is.False);
        });
    }

    /// <summary>验证格式化器与后缀规则对非法参数抛出明确异常。</summary>
    [Test]
    public void FormatterAndRule_ShouldValidateArgumentsAndOptions()
    {
        var formatter = new NumericDisplayFormatter();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => _ = new NumericDisplayFormatter(null!));
            Assert.Throws<ArgumentNullException>(() => formatter.Format((object)null!));
            Assert.Throws<ArgumentNullException>(() => formatter.Format<string>(null!));
            Assert.Throws<ArgumentOutOfRangeException>(() => formatter.Format(10, new NumericFormatOptions { MaxDecimalPlaces = -1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => formatter.Format(10, new NumericFormatOptions { MinDecimalPlaces = -1 }));
            Assert.Throws<ArgumentException>(() => formatter.Format(10, new NumericFormatOptions { MinDecimalPlaces = 3, MaxDecimalPlaces = 1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => formatter.Format(10, new NumericFormatOptions { CompactThreshold = 0m }));
            Assert.Throws<ArgumentOutOfRangeException>(() => formatter.Format(10, new NumericFormatOptions { Style = (NumericDisplayStyle)99 }));
            Assert.Throws<ArgumentException>(() => _ = new NumericSuffixFormatRule(string.Empty, [new NumericSuffixThreshold(10m, "K")]));
            Assert.Throws<ArgumentNullException>(() => _ = new NumericSuffixFormatRule("bad", null!));
            Assert.Throws<ArgumentException>(() => _ = new NumericSuffixFormatRule("empty", []));
            Assert.Throws<ArgumentOutOfRangeException>(() => _ = new NumericSuffixFormatRule("zero", [new NumericSuffixThreshold(0m, "K")]));
            Assert.Throws<ArgumentException>(() => _ = new NumericSuffixFormatRule("blank", [new NumericSuffixThreshold(10m, " ")]));
            Assert.Throws<ArgumentException>(() => _ = new NumericSuffixFormatRule("dup",
                [new NumericSuffixThreshold(10m, "A"), new NumericSuffixThreshold(10m, "B")]));
        });
    }

    /// <summary>验证自定义规则返回 false 时 NumericDisplayFormatter 回退至默认字符串格式化。</summary>
    [Test]
    public void Formatter_WhenRuleReturnsFalse_FallsBackToDefaultFormatting()
    {
        var formatter = new NumericDisplayFormatter(new RejectingRule());

        var result = formatter.Format(42, new NumericFormatOptions { FormatProvider = CultureInfo.InvariantCulture });

        Assert.That(result, Is.EqualTo("42"));
    }

    /// <summary>始终返回 false 以验证格式化器回退路径的测试规则。</summary>
    private sealed class RejectingRule : INumericFormatRule
    {
        /// <inheritdoc />
        public string Name => "reject";

        /// <inheritdoc />
        public bool TryFormat<T>(T value, NumericFormatOptions options, out string result)
        {
            result = string.Empty;
            return false;
        }
    }

    /// <summary>支持转换为 decimal 的自定义测试数值类型。</summary>
    private sealed class CustomConvertible(decimal value) : IConvertible
    {
        /// <inheritdoc />
        public TypeCode GetTypeCode() => TypeCode.Decimal;

        /// <inheritdoc />
        public decimal ToDecimal(IFormatProvider? provider) => value;

        /// <inheritdoc />
        public bool ToBoolean(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public byte ToByte(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public char ToChar(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public DateTime ToDateTime(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public double ToDouble(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public short ToInt16(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public int ToInt32(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public long ToInt64(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public sbyte ToSByte(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public float ToSingle(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public string ToString(IFormatProvider? provider) => value.ToString(provider);

        /// <inheritdoc />
        public object ToType(Type conversionType, IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public ushort ToUInt16(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public uint ToUInt32(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc />
        public ulong ToUInt64(IFormatProvider? provider) => throw new NotSupportedException();
    }

    /// <summary>转换时总是抛出异常的测试 IConvertible 类型。</summary>
    private sealed class ThrowingConvertible : IConvertible
    {
        /// <inheritdoc />
        public TypeCode GetTypeCode() => TypeCode.Object;

        /// <inheritdoc />
        public decimal ToDecimal(IFormatProvider? provider) => throw new InvalidCastException("cannot convert");

        /// <inheritdoc />
        public bool ToBoolean(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public byte ToByte(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public char ToChar(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public DateTime ToDateTime(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public double ToDouble(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public short ToInt16(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public int ToInt32(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public long ToInt64(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public sbyte ToSByte(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public float ToSingle(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public string ToString(IFormatProvider? provider) => "throwing";

        /// <inheritdoc />
        public object ToType(Type conversionType, IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public ushort ToUInt16(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public uint ToUInt32(IFormatProvider? provider) => throw new InvalidCastException();

        /// <inheritdoc />
        public ulong ToUInt64(IFormatProvider? provider) => throw new InvalidCastException();
    }
}
