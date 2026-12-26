// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.SourceGenerators.Json;

/// <summary>
///     表示零依赖只读 JSON DOM 中的单个值节点，支持对象属性按名检索、数组/对象枚举、
///     原始 JSON 切片还原以及标量数值提取。
/// </summary>
[StructLayout(LayoutKind.Auto)]
internal readonly struct SimpleJsonElement
{
    private readonly string? _source;
    private readonly int _rawStart;
    private readonly int _rawLength;
    private readonly string? _stringValue;
    private readonly SimpleJsonElement[]? _arrayItems;
    private readonly SimpleJsonProperty[]? _objectProperties;
    private readonly Dictionary<string, int>? _propertyIndex;

    private SimpleJsonElement(
        SimpleJsonValueKind valueKind,
        string source,
        int rawStart,
        int rawLength,
        string? stringValue = null,
        SimpleJsonElement[]? arrayItems = null,
        SimpleJsonProperty[]? objectProperties = null,
        Dictionary<string, int>? propertyIndex = null)
    {
        ValueKind = valueKind;
        _source = source;
        _rawStart = rawStart;
        _rawLength = rawLength;
        _stringValue = stringValue;
        _arrayItems = arrayItems;
        _objectProperties = objectProperties;
        _propertyIndex = propertyIndex;
    }

    /// <summary>
    ///     获取当前节点的值类型；默认未初始化结构体为 <see cref="SimpleJsonValueKind.Undefined" />。
    /// </summary>
    public SimpleJsonValueKind ValueKind
    {
        get;
    }

    /// <summary>
    ///     构造对象类型节点，并建立按属性名 O(1) 查找的索引（同名键保留最后一次出现以匹配标准 JSON DOM 语义）。
    /// </summary>
    /// <param name="source">完整原始 JSON 文本。</param>
    /// <param name="rawStart">对象起始偏移。</param>
    /// <param name="rawLength">对象原始切片长度。</param>
    /// <param name="properties">按声明顺序排列的属性数组。</param>
    /// <returns>只读对象节点。</returns>
    internal static SimpleJsonElement CreateObject(
        string source,
        int rawStart,
        int rawLength,
        SimpleJsonProperty[] properties)
    {
        var propertyIndex = new Dictionary<string, int>(properties.Length, StringComparer.Ordinal);
        for (var i = 0; i < properties.Length; i++)
        {
            propertyIndex[properties[i].Name] = i;
        }

        return new SimpleJsonElement(
            SimpleJsonValueKind.Object,
            source,
            rawStart,
            rawLength,
            objectProperties: properties,
            propertyIndex: propertyIndex);
    }

    /// <summary>
    ///     构造数组类型节点。
    /// </summary>
    /// <param name="source">完整原始 JSON 文本。</param>
    /// <param name="rawStart">数组起始偏移。</param>
    /// <param name="rawLength">数组原始切片长度。</param>
    /// <param name="items">数组元素切片。</param>
    /// <returns>只读数组节点。</returns>
    internal static SimpleJsonElement CreateArray(
        string source,
        int rawStart,
        int rawLength,
        SimpleJsonElement[] items)
    {
        return new SimpleJsonElement(
            SimpleJsonValueKind.Array,
            source,
            rawStart,
            rawLength,
            arrayItems: items);
    }

    /// <summary>
    ///     构造字符串类型节点。
    /// </summary>
    /// <param name="source">完整原始 JSON 文本。</param>
    /// <param name="rawStart">含引号字符串的起始偏移。</param>
    /// <param name="rawLength">含引号字符串的原始切片长度。</param>
    /// <param name="decodedValue">已完成转义解码的字符串值。</param>
    /// <returns>只读字符串节点。</returns>
    internal static SimpleJsonElement CreateString(
        string source,
        int rawStart,
        int rawLength,
        string decodedValue)
    {
        return new SimpleJsonElement(
            SimpleJsonValueKind.String,
            source,
            rawStart,
            rawLength,
            stringValue: decodedValue);
    }

    /// <summary>
    ///     构造数值类型节点。
    /// </summary>
    /// <param name="source">完整原始 JSON 文本。</param>
    /// <param name="rawStart">数值字面量起始偏移。</param>
    /// <param name="rawLength">数值字面量长度。</param>
    /// <returns>只读数值节点。</returns>
    internal static SimpleJsonElement CreateNumber(string source, int rawStart, int rawLength)
    {
        return new SimpleJsonElement(SimpleJsonValueKind.Number, source, rawStart, rawLength);
    }

    /// <summary>
    ///     构造布尔类型节点。
    /// </summary>
    /// <param name="source">完整原始 JSON 文本。</param>
    /// <param name="rawStart">布尔字面量起始偏移。</param>
    /// <param name="rawLength">布尔字面量长度。</param>
    /// <param name="value">布尔值。</param>
    /// <returns>只读布尔节点。</returns>
    internal static SimpleJsonElement CreateBoolean(string source, int rawStart, int rawLength, bool value)
    {
        return new SimpleJsonElement(
            value ? SimpleJsonValueKind.True : SimpleJsonValueKind.False,
            source,
            rawStart,
            rawLength);
    }

    /// <summary>
    ///     构造空值节点。
    /// </summary>
    /// <param name="source">完整原始 JSON 文本。</param>
    /// <param name="rawStart"><see langword="null" /> 字面量起始偏移。</param>
    /// <param name="rawLength"><see langword="null" /> 字面量长度。</param>
    /// <returns>只读空值节点。</returns>
    internal static SimpleJsonElement CreateNull(string source, int rawStart, int rawLength)
    {
        return new SimpleJsonElement(SimpleJsonValueKind.Null, source, rawStart, rawLength);
    }

    /// <summary>
    ///     按精确区分大小写的键名查找对象属性。
    /// </summary>
    /// <param name="propertyName">目标属性键名。</param>
    /// <param name="value">命中时输出的属性值节点；未命中时为默认未定义节点。</param>
    /// <returns>当前节点为对象且包含该属性时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="propertyName" /> 为 <see langword="null" /> 时抛出。</exception>
    public bool TryGetProperty(string propertyName, out SimpleJsonElement value)
    {
        if (propertyName is null)
        {
            throw new ArgumentNullException(nameof(propertyName));
        }

        if (ValueKind == SimpleJsonValueKind.Object &&
            _propertyIndex is not null &&
            _objectProperties is not null &&
            _propertyIndex.TryGetValue(propertyName, out var index))
        {
            value = _objectProperties[index].Value;
            return true;
        }

        value = default;
        return false;
    }

    /// <summary>
    ///     以声明顺序返回数组节点的全部子元素。
    /// </summary>
    /// <returns>只读元素列表。</returns>
    /// <exception cref="InvalidOperationException">当前节点不是数组时抛出。</exception>
    public IReadOnlyList<SimpleJsonElement> EnumerateArray()
    {
        if (ValueKind != SimpleJsonValueKind.Array)
        {
            throw new InvalidOperationException(
                FormattableString.Invariant($"Cannot enumerate array elements on a JSON '{ValueKind}' node."));
        }

        return _arrayItems ?? [];
    }

    /// <summary>
    ///     以声明顺序返回对象节点的全部属性条目。
    /// </summary>
    /// <returns>只读属性列表。</returns>
    /// <exception cref="InvalidOperationException">当前节点不是对象时抛出。</exception>
    public IReadOnlyList<SimpleJsonProperty> EnumerateObject()
    {
        if (ValueKind != SimpleJsonValueKind.Object)
        {
            throw new InvalidOperationException(
                FormattableString.Invariant($"Cannot enumerate object properties on a JSON '{ValueKind}' node."));
        }

        return _objectProperties ?? [];
    }

    /// <summary>
    ///     读取字符串节点的已解码文本；节点为 <see langword="null" /> 时返回 <see langword="null" />。
    /// </summary>
    /// <returns>已解码字符串或 <see langword="null" />。</returns>
    /// <exception cref="InvalidOperationException">当前节点既不是字符串也不是空值时抛出。</exception>
    public string? GetString()
    {
        if (ValueKind == SimpleJsonValueKind.Null)
        {
            return null;
        }

        if (ValueKind != SimpleJsonValueKind.String)
        {
            throw new InvalidOperationException(
                FormattableString.Invariant($"Cannot read string value from a JSON '{ValueKind}' node."));
        }

        return _stringValue;
    }

    /// <summary>
    ///     读取布尔节点的布尔值。
    /// </summary>
    /// <returns>节点对应的布尔值。</returns>
    /// <exception cref="InvalidOperationException">当前节点不是布尔值时抛出。</exception>
    public bool GetBoolean()
    {
        return ValueKind switch
        {
            SimpleJsonValueKind.True => true,
            SimpleJsonValueKind.False => false,
            _ => throw new InvalidOperationException(
                FormattableString.Invariant($"Cannot read boolean value from a JSON '{ValueKind}' node.")),
        };
    }

    /// <summary>
    ///     尝试将数值节点按精确 32 位有符号整数解析（拒绝小数与指数形式以与标准 JSON 整数语义保持一致）。
    /// </summary>
    /// <param name="value">解析成功时输出的 32 位整数值。</param>
    /// <returns>节点为合法 32 位整数时返回 <see langword="true" />。</returns>
    public bool TryGetInt32(out int value)
    {
        if (ValueKind != SimpleJsonValueKind.Number)
        {
            value = 0;
            return false;
        }

        return int.TryParse(
            GetRawText(),
            NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out value);
    }

    /// <summary>
    ///     尝试将数值节点按精确 64 位有符号整数解析（拒绝小数与指数形式以与标准 JSON 整数语义保持一致）。
    /// </summary>
    /// <param name="value">解析成功时输出的 64 位整数值。</param>
    /// <returns>节点为合法 64 位整数时返回 <see langword="true" />。</returns>
    public bool TryGetInt64(out long value)
    {
        if (ValueKind != SimpleJsonValueKind.Number)
        {
            value = 0;
            return false;
        }

        return long.TryParse(
            GetRawText(),
            NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture,
            out value);
    }

    /// <summary>
    ///     尝试将数值节点解析为双精度浮点数。
    /// </summary>
    /// <param name="value">解析成功时输出的双精度浮点值。</param>
    /// <returns>节点为数值且可解析为双精度浮点数时返回 <see langword="true" />。</returns>
    public bool TryGetDouble(out double value)
    {
        if (ValueKind != SimpleJsonValueKind.Number)
        {
            value = 0d;
            return false;
        }

        return double.TryParse(
            GetRawText(),
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
            CultureInfo.InvariantCulture,
            out value);
    }

    /// <summary>
    ///     读取数值节点的双精度浮点值。
    /// </summary>
    /// <returns>解析后的双精度浮点值。</returns>
    /// <exception cref="InvalidOperationException">当前节点不是数值时抛出。</exception>
    /// <exception cref="FormatException">数值超出双精度表示范围或格式无效时抛出。</exception>
    public double GetDouble()
    {
        if (ValueKind != SimpleJsonValueKind.Number)
        {
            throw new InvalidOperationException(
                FormattableString.Invariant($"Cannot read double value from a JSON '{ValueKind}' node."));
        }

        if (!TryGetDouble(out var value))
        {
            throw new FormatException(
                FormattableString.Invariant($"JSON number '{GetRawText()}' cannot be represented as a Double."));
        }

        return value;
    }

    /// <summary>
    ///     返回当前节点在原始 JSON 文本中的精确子串切片，保留原有空白与字面量形式。
    /// </summary>
    /// <returns>原始 JSON 子串；未定义节点返回空字符串。</returns>
    public string GetRawText()
    {
        if (_source is null || _rawLength <= 0)
        {
            return string.Empty;
        }

        return _source.Substring(_rawStart, _rawLength);
    }
}
