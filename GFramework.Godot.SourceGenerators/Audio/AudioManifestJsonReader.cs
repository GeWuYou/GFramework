// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace GFramework.Godot.SourceGenerators.Audio;

/// <summary>
///     零外部依赖的轻量 RFC 8259 只读 JSON 解析器，供 <see cref="AudioManifestGenerator" /> 在
///     <c>netstandard2.0</c> 源生成器宿主中安全识别与解析标准 <c>*audio_manifest*.json</c>。
/// </summary>
internal static class AudioManifestJsonReader
{
    private const int MaxDepth = 64;

    /// <summary>
    ///     表示解析后的只读 JSON 值种类。
    /// </summary>
    internal enum NodeKind
    {
        Object = 0,
        Array = 1,
        String = 2,
        Number = 3,
        Boolean = 4,
        Null = 5,
    }

    /// <summary>
    ///     表示解析后的只读 JSON 节点。
    /// </summary>
    internal sealed class JsonNode
    {
        private readonly Dictionary<string, JsonNode>? _properties;
        private readonly List<JsonNode>? _items;

        private JsonNode(
            NodeKind kind,
            Dictionary<string, JsonNode>? properties = null,
            List<JsonNode>? items = null,
            string? rawText = null)
        {
            Kind = kind;
            _properties = properties;
            _items = items;
            RawText = rawText;
        }

        public NodeKind Kind
        {
            get;
        }

        public string? RawText
        {
            get;
        }

        public IReadOnlyList<JsonNode> Items => (IReadOnlyList<JsonNode>?)_items ?? [];

        public static JsonNode CreateObject(Dictionary<string, JsonNode> properties) =>
            new(NodeKind.Object, properties: properties);

        public static JsonNode CreateArray(List<JsonNode> items) =>
            new(NodeKind.Array, items: items);

        public static JsonNode CreateString(string value) =>
            new(NodeKind.String, rawText: value);

        public static JsonNode CreateNumber(string rawNumber) =>
            new(NodeKind.Number, rawText: rawNumber);

        public static JsonNode CreatePrimitive(NodeKind kind) =>
            new(kind);

        public bool TryGetProperty(string name, out JsonNode? value)
        {
            if (_properties is not null && _properties.TryGetValue(name, out var found))
            {
                value = found;
                return true;
            }

            value = null;
            return false;
        }

        public bool TryGetInt32(out int value)
        {
            if (Kind == NodeKind.Number &&
                RawText is not null &&
                int.TryParse(RawText, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
            {
                return true;
            }

            value = 0;
            return false;
        }
    }

    /// <summary>
    ///     尝试解析完整 JSON 文本；语法非法或超出嵌套深度时返回 <see langword="false" />。
    /// </summary>
    /// <param name="json">待解析 JSON 文本。</param>
    /// <param name="root">解析成功时输出根节点。</param>
    /// <returns>成功解析完整 JSON 文档时返回 <see langword="true" />。</returns>
    public static bool TryParse(string json, out JsonNode? root)
    {
        root = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        var cursor = new Cursor(json);
        if (!cursor.IsAtEnd && cursor.Current == '\uFEFF')
        {
            cursor.Position++;
        }

        cursor.SkipWhitespace();
        if (!TryParseValue(ref cursor, depth: 0, out var parsed))
        {
            return false;
        }

        cursor.SkipWhitespace();
        if (!cursor.IsAtEnd)
        {
            return false;
        }

        root = parsed;
        return true;
    }

    private static bool TryParseValue(ref Cursor cursor, int depth, out JsonNode? node)
    {
        node = null;
        if (depth > MaxDepth)
        {
            return false;
        }

        cursor.SkipWhitespace();
        if (cursor.IsAtEnd)
        {
            return false;
        }

        return cursor.Current switch
        {
            '{' => TryParseObject(ref cursor, depth + 1, out node),
            '[' => TryParseArray(ref cursor, depth + 1, out node),
            '"' => TryParseStringNode(ref cursor, out node),
            't' => TryParseLiteral(ref cursor, "true", NodeKind.Boolean, out node),
            'f' => TryParseLiteral(ref cursor, "false", NodeKind.Boolean, out node),
            'n' => TryParseLiteral(ref cursor, "null", NodeKind.Null, out node),
            '-' or (>= '0' and <= '9') => TryParseNumber(ref cursor, out node),
            _ => false,
        };
    }

    private static bool TryParseObject(ref Cursor cursor, int depth, out JsonNode? node)
    {
        node = null;
        if (depth > MaxDepth)
        {
            return false;
        }

        cursor.Position++;
        cursor.SkipWhitespace();
        var properties = new Dictionary<string, JsonNode>(StringComparer.Ordinal);
        if (!cursor.IsAtEnd && cursor.Current == '}')
        {
            cursor.Position++;
            node = JsonNode.CreateObject(properties);
            return true;
        }

        while (!cursor.IsAtEnd)
        {
            if (!TryReadObjectProperty(ref cursor, depth, out var propertyName, out var propertyValue) ||
                propertyValue is null)
            {
                return false;
            }

            properties[propertyName] = propertyValue;
            if (!TryAdvanceContainerDelimiter(ref cursor, '}', out var closed))
            {
                return false;
            }

            if (closed)
            {
                node = JsonNode.CreateObject(properties);
                return true;
            }
        }

        return false;
    }

    private static bool TryReadObjectProperty(
        ref Cursor cursor,
        int depth,
        out string propertyName,
        out JsonNode? propertyValue)
    {
        propertyValue = null;
        cursor.SkipWhitespace();
        if (!TryParseString(ref cursor, out propertyName))
        {
            return false;
        }

        cursor.SkipWhitespace();
        if (cursor.IsAtEnd || cursor.Current != ':')
        {
            return false;
        }

        cursor.Position++;
        return TryParseValue(ref cursor, depth, out propertyValue);
    }

    private static bool TryAdvanceContainerDelimiter(ref Cursor cursor, char closingChar, out bool closed)
    {
        closed = false;
        cursor.SkipWhitespace();
        if (cursor.IsAtEnd)
        {
            return false;
        }

        if (cursor.Current == ',')
        {
            cursor.Position++;
            return true;
        }

        if (cursor.Current == closingChar)
        {
            cursor.Position++;
            closed = true;
            return true;
        }

        return false;
    }

    private static bool TryParseArray(ref Cursor cursor, int depth, out JsonNode? node)
    {
        node = null;
        if (depth > MaxDepth)
        {
            return false;
        }

        cursor.Position++;
        cursor.SkipWhitespace();
        var items = new List<JsonNode>();
        if (!cursor.IsAtEnd && cursor.Current == ']')
        {
            cursor.Position++;
            node = JsonNode.CreateArray(items);
            return true;
        }

        while (!cursor.IsAtEnd)
        {
            if (!TryParseValue(ref cursor, depth, out var item) || item is null)
            {
                return false;
            }

            items.Add(item);
            if (!TryAdvanceContainerDelimiter(ref cursor, ']', out var closed))
            {
                return false;
            }

            if (closed)
            {
                node = JsonNode.CreateArray(items);
                return true;
            }
        }

        return false;
    }

    private static bool TryParseStringNode(ref Cursor cursor, out JsonNode? node)
    {
        if (TryParseString(ref cursor, out var value))
        {
            node = JsonNode.CreateString(value);
            return true;
        }

        node = null;
        return false;
    }

    private static bool TryParseString(ref Cursor cursor, out string value)
    {
        value = string.Empty;
        if (cursor.IsAtEnd || cursor.Current != '"')
        {
            return false;
        }

        cursor.Position++;
        var sb = new StringBuilder();
        while (!cursor.IsAtEnd)
        {
            var ch = cursor.Current;
            cursor.Position++;
            if (ch == '"')
            {
                value = sb.ToString();
                return true;
            }

            if (ch < 0x20)
            {
                return false;
            }

            if (ch != '\\')
            {
                sb.Append(ch);
                continue;
            }

            if (!TryReadEscapeSequence(ref cursor, sb))
            {
                return false;
            }
        }

        return false;
    }

    private static bool TryReadEscapeSequence(ref Cursor cursor, StringBuilder sb)
    {
        if (cursor.IsAtEnd)
        {
            return false;
        }

        var escaped = cursor.Current;
        cursor.Position++;
        switch (escaped)
        {
            case '"':
            case '\\':
            case '/':
                sb.Append(escaped);
                return true;
            case 'b':
                sb.Append('\b');
                return true;
            case 'f':
                sb.Append('\f');
                return true;
            case 'n':
                sb.Append('\n');
                return true;
            case 'r':
                sb.Append('\r');
                return true;
            case 't':
                sb.Append('\t');
                return true;
            case 'u':
                return TryReadHex4(ref cursor, sb);
            default:
                return false;
        }
    }

    private static bool TryReadHex4(ref Cursor cursor, StringBuilder sb)
    {
        if (cursor.Position + 4 > cursor.Text.Length)
        {
            return false;
        }

        var hex = cursor.Text.Substring(cursor.Position, 4);
        if (!ushort.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var codeUnit))
        {
            return false;
        }

        cursor.Position += 4;
        sb.Append((char)codeUnit);
        return true;
    }

    private static bool TryParseLiteral(
        ref Cursor cursor,
        string expected,
        NodeKind kind,
        out JsonNode? node)
    {
        node = null;
        if (cursor.Position + expected.Length > cursor.Text.Length ||
            string.Compare(cursor.Text, cursor.Position, expected, 0, expected.Length, StringComparison.Ordinal) != 0)
        {
            return false;
        }

        cursor.Position += expected.Length;
        node = JsonNode.CreatePrimitive(kind);
        return true;
    }

    private static bool TryParseNumber(ref Cursor cursor, out JsonNode? node)
    {
        node = null;
        var start = cursor.Position;
        if (!cursor.IsAtEnd && cursor.Current == '-')
        {
            cursor.Position++;
        }

        if (!TryConsumeDigits(ref cursor, allowLeadingZeroOnlySingle: true))
        {
            return false;
        }

        if (!cursor.IsAtEnd && cursor.Current == '.')
        {
            cursor.Position++;
            if (!TryConsumeDigits(ref cursor, allowLeadingZeroOnlySingle: false))
            {
                return false;
            }
        }

        if (!cursor.IsAtEnd && (cursor.Current == 'e' || cursor.Current == 'E'))
        {
            cursor.Position++;
            if (!cursor.IsAtEnd && (cursor.Current == '+' || cursor.Current == '-'))
            {
                cursor.Position++;
            }

            if (!TryConsumeDigits(ref cursor, allowLeadingZeroOnlySingle: false))
            {
                return false;
            }
        }

        node = JsonNode.CreateNumber(cursor.Text.Substring(start, cursor.Position - start));
        return true;
    }

    private static bool TryConsumeDigits(ref Cursor cursor, bool allowLeadingZeroOnlySingle)
    {
        if (cursor.IsAtEnd || !IsAsciiDigit(cursor.Current))
        {
            return false;
        }

        if (allowLeadingZeroOnlySingle && cursor.Current == '0')
        {
            cursor.Position++;
            return cursor.IsAtEnd || !IsAsciiDigit(cursor.Current);
        }

        while (!cursor.IsAtEnd && IsAsciiDigit(cursor.Current))
        {
            cursor.Position++;
        }

        return true;
    }

    private static bool IsAsciiDigit(char ch) => ch >= '0' && ch <= '9';

    private struct Cursor(string text)
    {
        public readonly string Text = text;
        public int Position;

        public readonly bool IsAtEnd => Position >= Text.Length;

        public readonly char Current => Text[Position];

        public void SkipWhitespace()
        {
            while (!IsAtEnd && Text[Position] is ' ' or '\t' or '\r' or '\n')
            {
                Position++;
            }
        }
    }
}
