// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using GFramework.Core.Abstractions.Utility.Numeric;

namespace GFramework.Core.Utility.Numeric;

/// <summary>
/// 基于后缀阈值表的数值缩写规则。
/// </summary>
public sealed class NumericSuffixFormatRule : INumericFormatRule
{
    private const int MaxStackFormatLength = 32;
    private const int MaxStackOutputLength = 128;

    private readonly NumericSuffixThreshold[] _thresholds;
    private readonly double[] _doubleDivisors;
    private readonly decimal?[] _decimalPromoteThresholds;
    private readonly double[] _doublePromoteThresholds;

    /// <summary>
    /// 初始化后缀缩写规则。
    /// </summary>
    /// <param name="name">规则名称。</param>
    /// <param name="thresholds">阈值表。</param>
    public NumericSuffixFormatRule(string name, IEnumerable<NumericSuffixThreshold> thresholds)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(thresholds);

        Name = name;
        _thresholds = [.. thresholds.OrderBy(entry => entry.Divisor)];

        if (_thresholds.Length == 0)
        {
            throw new ArgumentException("至少需要一个缩写阈值。", nameof(thresholds));
        }

        ValidateThresholds(_thresholds);

        _doubleDivisors = new double[_thresholds.Length];
        _decimalPromoteThresholds = new decimal?[Math.Max(0, _thresholds.Length - 1)];
        _doublePromoteThresholds = new double[Math.Max(0, _thresholds.Length - 1)];
        for (var i = 0; i < _thresholds.Length; i++)
        {
            _doubleDivisors[i] = (double)_thresholds[i].Divisor;
        }

        for (var i = 0; i < _thresholds.Length - 1; i++)
        {
            _decimalPromoteThresholds[i] = TryDivideDecimal(_thresholds[i + 1].Divisor, _thresholds[i].Divisor);
            _doublePromoteThresholds[i] = _decimalPromoteThresholds[i] is { } promoteThreshold
                ? (double)promoteThreshold
                : _doubleDivisors[i + 1] / _doubleDivisors[i];
        }
    }

    /// <summary>
    /// 默认国际缩写规则，使用标准的K、M、B、T后缀表示千、百万、十亿、万亿。
    /// </summary>
    public static NumericSuffixFormatRule InternationalCompact
    {
        get;
    } = new(
        "compact",
        [
            new NumericSuffixThreshold(1_000m, "K"),
            new NumericSuffixThreshold(1_000_000m, "M"),
            new NumericSuffixThreshold(1_000_000_000m, "B"),
            new NumericSuffixThreshold(1_000_000_000_000m, "T"),
        ]);

    /// <summary>
    /// 获取此格式化规则的名称。
    /// </summary>
    public string Name
    {
        get;
    }

    /// <summary>
    /// 尝试将指定的数值按照当前规则进行格式化。
    /// </summary>
    /// <typeparam name="T">数值的类型</typeparam>
    /// <param name="value">要格式化的数值</param>
    /// <param name="options">格式化选项，包含小数位数、舍入模式等设置</param>
    /// <param name="result">格式化后的字符串结果</param>
    /// <returns>如果格式化成功则返回true；如果输入无效或格式化失败则返回false</returns>
    public bool TryFormat<T>(T value, NumericFormatOptions options, out string result)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!ReferenceEquals(options, NumericDisplayFormatter.DefaultOptions))
        {
            NumericDisplayFormatter.NormalizeOptions(options);
        }

        if (typeof(T) == typeof(int))
            return TryFormatDecimal(Unsafe.As<T, int>(ref value), options, out result);
        if (typeof(T) == typeof(long))
            return TryFormatDecimal(Unsafe.As<T, long>(ref value), options, out result);
        if (typeof(T) == typeof(double))
            return TryFormatDoubleValue(Unsafe.As<T, double>(ref value), options, out result);
        if (typeof(T) == typeof(float))
            return TryFormatFloatValue(Unsafe.As<T, float>(ref value), options, out result);
        if (typeof(T) == typeof(decimal))
            return TryFormatDecimal(Unsafe.As<T, decimal>(ref value), options, out result);
        if (typeof(T) == typeof(uint))
            return TryFormatDecimal(Unsafe.As<T, uint>(ref value), options, out result);
        if (typeof(T) == typeof(ulong))
            return TryFormatDecimal(Unsafe.As<T, ulong>(ref value), options, out result);
        if (typeof(T) == typeof(short))
            return TryFormatDecimal(Unsafe.As<T, short>(ref value), options, out result);
        if (typeof(T) == typeof(ushort))
            return TryFormatDecimal(Unsafe.As<T, ushort>(ref value), options, out result);
        if (typeof(T) == typeof(byte))
            return TryFormatDecimal(Unsafe.As<T, byte>(ref value), options, out result);
        if (typeof(T) == typeof(sbyte))
            return TryFormatDecimal(Unsafe.As<T, sbyte>(ref value), options, out result);
        if (typeof(T) == typeof(nint))
            return TryFormatDecimal(Unsafe.As<T, nint>(ref value), options, out result);
        if (typeof(T) == typeof(nuint))
            return TryFormatDecimal(Unsafe.As<T, nuint>(ref value), options, out result);
        if (typeof(T) == typeof(BigInteger))
            return TryFormatBigInteger(Unsafe.As<T, BigInteger>(ref value), options, out result);

        return TryFormatBoxed(value, options, out result);
    }

    private bool TryFormatBoxed<T>(T value, NumericFormatOptions options, out string result)
    {
        object? boxedValue = value;
        if (boxedValue is null)
        {
            result = string.Empty;
            return false;
        }

        return boxedValue switch
        {
            byte byteValue => TryFormatDecimal(byteValue, options, out result),
            sbyte sbyteValue => TryFormatDecimal(sbyteValue, options, out result),
            short shortValue => TryFormatDecimal(shortValue, options, out result),
            ushort ushortValue => TryFormatDecimal(ushortValue, options, out result),
            int intValue => TryFormatDecimal(intValue, options, out result),
            uint uintValue => TryFormatDecimal(uintValue, options, out result),
            long longValue => TryFormatDecimal(longValue, options, out result),
            ulong ulongValue => TryFormatDecimal(ulongValue, options, out result),
            nint nativeIntValue => TryFormatDecimal(nativeIntValue, options, out result),
            nuint nativeUIntValue => TryFormatDecimal(nativeUIntValue, options, out result),
            decimal decimalValue => TryFormatDecimal(decimalValue, options, out result),
            float floatValue => TryFormatFloatValue(floatValue, options, out result),
            double doubleValue => TryFormatDoubleValue(doubleValue, options, out result),
            BigInteger bigIntegerValue => TryFormatBigInteger(bigIntegerValue, options, out result),
            _ => TryFormatConvertible(boxedValue, options, out result),
        };
    }

    private bool TryFormatFloatValue(float value, NumericFormatOptions options, out string result)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            result = value.ToString(format: null, options.FormatProvider);
            return true;
        }

        return TryFormatDouble(value, options, out result);
    }

    private bool TryFormatDoubleValue(double value, NumericFormatOptions options, out string result)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            result = value.ToString(format: null, options.FormatProvider);
            return true;
        }

        return TryFormatDouble(value, options, out result);
    }

    private static void ValidateThresholds(IReadOnlyList<NumericSuffixThreshold> thresholds)
    {
        decimal? previousDivisor = null;

        foreach (var threshold in thresholds)
        {
            if (threshold.Divisor <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(thresholds), "阈值除数必须大于 0。");
            }

            if (string.IsNullOrWhiteSpace(threshold.Suffix))
            {
                throw new ArgumentException("阈值后缀不能为空。", nameof(thresholds));
            }

            if (previousDivisor.HasValue && threshold.Divisor <= previousDivisor.Value)
            {
                throw new ArgumentException("阈值除数必须严格递增。", nameof(thresholds));
            }

            previousDivisor = threshold.Divisor;
        }
    }

    private bool TryFormatConvertible(object value, NumericFormatOptions options, out string result)
    {
        if (value is not IConvertible convertible)
        {
            result = string.Empty;
            return false;
        }

        try
        {
            var decimalValue = convertible.ToDecimal(options.FormatProvider ?? CultureInfo.InvariantCulture);
            return TryFormatDecimal(decimalValue, options, out result);
        }
        catch
        {
            result = string.Empty;
            return false;
        }
    }

    private bool TryFormatBigInteger(BigInteger value, NumericFormatOptions options, out string result)
    {
        try
        {
            return TryFormatDecimal((decimal)value, options, out result);
        }
        catch (OverflowException)
        {
            return TryFormatDoubleValue((double)value, options, out result);
        }
    }

    private bool TryFormatDecimal(decimal value, NumericFormatOptions options, out string result)
    {
        var absoluteValue = Math.Abs(value);

        if (absoluteValue < options.CompactThreshold)
        {
            result = FormatPlainDecimal(value, options);
            return true;
        }

        var suffixIndex = FindThresholdIndex(absoluteValue);
        if (suffixIndex < 0)
        {
            result = FormatPlainDecimal(value, options);
            return true;
        }

        var scaledValue = RoundScaledDecimal(absoluteValue, suffixIndex, options, out suffixIndex);
        result = FormatScaledDecimal(value < 0m, scaledValue, options, suffixIndex);
        return true;
    }

    private bool TryFormatDouble(double value, NumericFormatOptions options, out string result)
    {
        var absoluteValue = Math.Abs(value);

        if (absoluteValue < (double)options.CompactThreshold)
        {
            result = FormatPlainDouble(value, options);
            return true;
        }

        var suffixIndex = FindThresholdIndex(absoluteValue);
        if (suffixIndex < 0)
        {
            result = FormatPlainDouble(value, options);
            return true;
        }

        var scaledValue = RoundScaledDouble(absoluteValue, suffixIndex, options, out suffixIndex);
        result = FormatScaledDouble(value < 0d, scaledValue, options, suffixIndex);
        return true;
    }

    private string ComposeResult(bool negative, string numericPart, int suffixIndex)
    {
        return $"{(negative ? "-" : string.Empty)}{numericPart}{_thresholds[suffixIndex].Suffix}";
    }

    private int FindThresholdIndex(decimal absoluteValue)
    {
        for (var i = _thresholds.Length - 1; i >= 0; i--)
        {
            if (absoluteValue >= _thresholds[i].Divisor)
            {
                return i;
            }
        }

        return -1;
    }

    private int FindThresholdIndex(double absoluteValue)
    {
        for (var i = _doubleDivisors.Length - 1; i >= 0; i--)
        {
            if (absoluteValue >= _doubleDivisors[i])
            {
                return i;
            }
        }

        return -1;
    }

    private decimal RoundScaledDecimal(decimal absoluteValue, int suffixIndex, NumericFormatOptions options,
        out int resolvedIndex)
    {
        resolvedIndex = suffixIndex;
        var roundedValue = RoundDecimal(absoluteValue / _thresholds[resolvedIndex].Divisor, options);

        while (resolvedIndex < _thresholds.Length - 1)
        {
            var promoteThreshold = _decimalPromoteThresholds[resolvedIndex];
            if (!promoteThreshold.HasValue || roundedValue < promoteThreshold.Value)
            {
                break;
            }

            resolvedIndex++;
            roundedValue = RoundDecimal(absoluteValue / _thresholds[resolvedIndex].Divisor, options);
        }

        return roundedValue;
    }

    private static decimal? TryDivideDecimal(decimal dividend, decimal divisor)
    {
        try
        {
            return dividend / divisor;
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    private double RoundScaledDouble(double absoluteValue, int suffixIndex, NumericFormatOptions options,
        out int resolvedIndex)
    {
        resolvedIndex = suffixIndex;
        var roundedValue = RoundDouble(absoluteValue / _doubleDivisors[resolvedIndex], options);

        while (resolvedIndex < _doubleDivisors.Length - 1)
        {
            if (roundedValue < _doublePromoteThresholds[resolvedIndex])
            {
                break;
            }

            resolvedIndex++;
            roundedValue = RoundDouble(absoluteValue / _doubleDivisors[resolvedIndex], options);
        }

        return roundedValue;
    }

    private static decimal RoundDecimal(decimal value, NumericFormatOptions options)
    {
        return Math.Round(value, options.MaxDecimalPlaces, options.MidpointRounding);
    }

    private static double RoundDouble(double value, NumericFormatOptions options)
    {
        return Math.Round(value, options.MaxDecimalPlaces, options.MidpointRounding);
    }

    private static string FormatPlainDecimal(decimal value, NumericFormatOptions options)
    {
        return FormatDecimalCore(RoundDecimal(value, options), options, options.UseGroupingBelowThreshold);
    }

    private static string FormatPlainDouble(double value, NumericFormatOptions options)
    {
        return FormatDoubleCore(RoundDouble(value, options), options, options.UseGroupingBelowThreshold);
    }

    private string FormatScaledDecimal(bool negative, decimal scaledValue, NumericFormatOptions options, int suffixIndex)
    {
        var suffix = _thresholds[suffixIndex].Suffix;
        Span<char> formatBuffer = stackalloc char[MaxStackFormatLength];
        if (TryBuildFormatSpan(options, useGrouping: false, formatBuffer, out var formatLength))
        {
            Span<char> outputBuffer = stackalloc char[MaxStackOutputLength];
            var position = 0;
            if (negative)
            {
                outputBuffer[position++] = '-';
            }

            if (scaledValue.TryFormat(outputBuffer[position..], out var written, formatBuffer[..formatLength], options.FormatProvider) &&
                position + written + suffix.Length <= outputBuffer.Length)
            {
                suffix.AsSpan().CopyTo(outputBuffer[(position + written)..]);
                return new string(outputBuffer[..(position + written + suffix.Length)]);
            }
        }

        return ComposeResult(negative, FormatDecimalCore(scaledValue, options, useGrouping: false), suffixIndex);
    }

    private string FormatScaledDouble(bool negative, double scaledValue, NumericFormatOptions options, int suffixIndex)
    {
        var suffix = _thresholds[suffixIndex].Suffix;
        Span<char> formatBuffer = stackalloc char[MaxStackFormatLength];
        if (TryBuildFormatSpan(options, useGrouping: false, formatBuffer, out var formatLength))
        {
            Span<char> outputBuffer = stackalloc char[MaxStackOutputLength];
            var position = 0;
            if (negative)
            {
                outputBuffer[position++] = '-';
            }

            if (scaledValue.TryFormat(outputBuffer[position..], out var written, formatBuffer[..formatLength], options.FormatProvider) &&
                position + written + suffix.Length <= outputBuffer.Length)
            {
                suffix.AsSpan().CopyTo(outputBuffer[(position + written)..]);
                return new string(outputBuffer[..(position + written + suffix.Length)]);
            }
        }

        return ComposeResult(negative, FormatDoubleCore(scaledValue, options, useGrouping: false), suffixIndex);
    }

    private static string FormatDecimalCore(decimal value, NumericFormatOptions options, bool useGrouping)
    {
        Span<char> formatBuffer = stackalloc char[MaxStackFormatLength];
        if (TryBuildFormatSpan(options, useGrouping, formatBuffer, out var formatLength))
        {
            Span<char> outputBuffer = stackalloc char[MaxStackOutputLength];
            if (value.TryFormat(outputBuffer, out var written, formatBuffer[..formatLength], options.FormatProvider))
            {
                return new string(outputBuffer[..written]);
            }
        }

        return value.ToString(BuildFormatString(options, useGrouping), options.FormatProvider);
    }

    private static string FormatDoubleCore(double value, NumericFormatOptions options, bool useGrouping)
    {
        Span<char> formatBuffer = stackalloc char[MaxStackFormatLength];
        if (TryBuildFormatSpan(options, useGrouping, formatBuffer, out var formatLength))
        {
            Span<char> outputBuffer = stackalloc char[MaxStackOutputLength];
            if (value.TryFormat(outputBuffer, out var written, formatBuffer[..formatLength], options.FormatProvider))
            {
                return new string(outputBuffer[..written]);
            }
        }

        return value.ToString(BuildFormatString(options, useGrouping), options.FormatProvider);
    }

    private static bool TryBuildFormatSpan(
        NumericFormatOptions options,
        bool useGrouping,
        Span<char> destination,
        out int length)
    {
        var prefixLength = useGrouping ? 3 : 1;
        if (options.MaxDecimalPlaces == 0)
        {
            if (prefixLength > destination.Length)
            {
                length = 0;
                return false;
            }

            WriteIntegerFormatPrefix(destination, useGrouping);
            length = prefixLength;
            return true;
        }

        var decimalDigits = !options.TrimTrailingZeros
            ? Math.Max(options.MaxDecimalPlaces, options.MinDecimalPlaces)
            : options.MaxDecimalPlaces;
        var totalLength = prefixLength + 1 + decimalDigits;
        if (totalLength > destination.Length)
        {
            length = 0;
            return false;
        }

        var index = WriteIntegerFormatPrefix(destination, useGrouping);
        destination[index++] = '.';
        if (!options.TrimTrailingZeros)
        {
            destination.Slice(index, decimalDigits).Fill('0');
        }
        else
        {
            var requiredDigits = options.MinDecimalPlaces;
            var optionalDigits = options.MaxDecimalPlaces - requiredDigits;
            destination.Slice(index, requiredDigits).Fill('0');
            destination.Slice(index + requiredDigits, optionalDigits).Fill('#');
        }

        length = totalLength;
        return true;
    }

    private static int WriteIntegerFormatPrefix(Span<char> destination, bool useGrouping)
    {
        if (!useGrouping)
        {
            destination[0] = '0';
            return 1;
        }

        destination[0] = '#';
        destination[1] = ',';
        destination[2] = '0';
        return 3;
    }

    private static string BuildFormatString(NumericFormatOptions options, bool useGrouping)
    {
        var integerPart = useGrouping ? "#,0" : "0";

        if (options.MaxDecimalPlaces == 0)
        {
            return integerPart;
        }

        if (!options.TrimTrailingZeros)
        {
            var fixedDigits = Math.Max(options.MaxDecimalPlaces, options.MinDecimalPlaces);
            return $"{integerPart}.{new string('0', fixedDigits)}";
        }

        var requiredDigits = new string('0', options.MinDecimalPlaces);
        var optionalDigits = new string('#', options.MaxDecimalPlaces - options.MinDecimalPlaces);
        return $"{integerPart}.{requiredDigits}{optionalDigits}";
    }
}
