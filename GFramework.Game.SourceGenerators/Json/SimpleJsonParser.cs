// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.SourceGenerators.Json;

/// <summary>
///     零外部依赖的 RFC 8259 递归下降只读 JSON 解析器，供 <c>GFramework.Game.SourceGenerators</c> 在
///     <c>netstandard2.0</c> 及各类 Roslyn 宿主（.NET SDK / .NET Framework IDE）中无额外运行期程序集依赖地解析
///     <c>.schema.json</c> 文件。
/// </summary>
internal static class SimpleJsonParser
{
    private const int MaxDepth = 64;

    /// <summary>
    ///     解析完整 JSON 文本并返回根节点。
    /// </summary>
    /// <param name="json">待解析的 JSON 字符串。</param>
    /// <returns>解析完成的只读 JSON 根节点。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="SimpleJsonException">输入为空、包含语法错误、存在尾部非法字符或超出嵌套深度上限时抛出。</exception>
    public static SimpleJsonElement Parse(string json)
    {
        if (json is null)
        {
            throw new ArgumentNullException(nameof(json));
        }

        var reader = new ParserState(json);
        reader.SkipWhitespace();
        if (reader.IsAtEnd)
        {
            throw reader.CreateException("Unexpected end of JSON input.");
        }

        var root = reader.ParseValue(depth: 0);
        reader.SkipWhitespace();
        if (!reader.IsAtEnd)
        {
            throw reader.CreateException(
                FormattableString.Invariant($"Unexpected trailing character '{reader.Current}' after JSON root value."));
        }

        return root;
    }

    /// <summary>
    ///     封装单次 JSON 解析过程中的只读输入游标与行列位置追踪状态。
    /// </summary>
    private struct ParserState
    {
        private readonly string _json;
        private int _position;
        private int _line;
        private int _column;

        /// <summary>
        ///     使用完整 JSON 文本初始化解析游标，起始位置为第 1 行第 1 列。
        /// </summary>
        /// <param name="json">非空原始 JSON 文本。</param>
        internal ParserState(string json)
        {
            _json = json;
            _position = 0;
            _line = 1;
            _column = 1;
        }

        /// <summary>
        ///     指示当前游标是否已到达或越过输入文本末尾。
        /// </summary>
        internal readonly bool IsAtEnd => _position >= _json.Length;

        /// <summary>
        ///     获取当前游标位置的字符。调用方在读取前必须确认 <see cref="IsAtEnd" /> 为 <see langword="false" />。
        /// </summary>
        internal readonly char Current => _json[_position];

        /// <summary>
        ///     从当前游标位置解析一个 JSON 值节点。
        /// </summary>
        /// <param name="depth">当前嵌套容器深度（根节点为 0；每进入一层对象或数组递增 1，超过 <see cref="MaxDepth" /> 时抛出异常）。</param>
        /// <returns>解析得到的只读 JSON 值节点。</returns>
        /// <exception cref="SimpleJsonException">输入提前结束、遇到非法起始字符或嵌套深度超过 <see cref="MaxDepth" /> 时抛出。</exception>
        internal SimpleJsonElement ParseValue(int depth)
        {
            if (depth > MaxDepth)
            {
                throw CreateException(
                    FormattableString.Invariant($"Maximum JSON nesting depth of {MaxDepth} exceeded."));
            }

            SkipWhitespace();
            if (IsAtEnd)
            {
                throw CreateException("Unexpected end of JSON input while reading value.");
            }

            return Current switch
            {
                '{' => ParseContainerObject(depth),
                '[' => ParseContainerArray(depth),
                '"' => ParseStringElement(),
                't' => ParseLiteral("true", SimpleJsonValueKind.True),
                'f' => ParseLiteral("false", SimpleJsonValueKind.False),
                'n' => ParseLiteral("null", SimpleJsonValueKind.Null),
                '-' or (>= '0' and <= '9') => ParseNumber(),
                _ => throw CreateException(
                    FormattableString.Invariant($"Unexpected character '{Current}' while reading JSON value.")),
            };
        }

        private SimpleJsonElement ParseContainerObject(int depth)
        {
            if (depth >= MaxDepth)
            {
                throw CreateException(
                    FormattableString.Invariant($"Maximum JSON nesting depth of {MaxDepth} exceeded."));
            }

            return ParseObject(depth + 1);
        }

        private SimpleJsonElement ParseContainerArray(int depth)
        {
            if (depth >= MaxDepth)
            {
                throw CreateException(
                    FormattableString.Invariant($"Maximum JSON nesting depth of {MaxDepth} exceeded."));
            }

            return ParseArray(depth + 1);
        }

        /// <summary>
        ///     推进游标以跳过 RFC 8259 定义的空白字符（空格、制表符、回车、换行）并同步维护行列号。
        /// </summary>
        internal void SkipWhitespace()
        {
            while (!IsAtEnd)
            {
                var ch = Current;
                if (ch is ' ' or '\t' or '\r' or '\n')
                {
                    Advance();
                    continue;
                }

                break;
            }
        }

        /// <summary>
        ///     构造附带当前 1-based 行号与列号的 <see cref="SimpleJsonException" />。
        /// </summary>
        /// <param name="message">不含位置后缀的错误说明。</param>
        /// <returns>包含位置上下文的解析异常实例。</returns>
        internal readonly SimpleJsonException CreateException(string message)
        {
            return new SimpleJsonException(
                FormattableString.Invariant($"{message} (line {_line}, column {_column})"));
        }

        private SimpleJsonElement ParseObject(int nextDepth)
        {
            var start = _position;
            Advance(); // '{'
            SkipWhitespace();

            if (!IsAtEnd && Current == '}')
            {
                Advance();
                return SimpleJsonElement.CreateObject(_json, start, _position - start, []);
            }

            var properties = new List<SimpleJsonProperty>();
            while (true)
            {
                SkipWhitespace();
                if (IsAtEnd || Current != '"')
                {
                    throw CreateException("Expected a double-quoted property name in JSON object.");
                }

                var name = ParseDecodedString();
                SkipWhitespace();
                if (IsAtEnd || Current != ':')
                {
                    throw CreateException("Expected ':' after property name in JSON object.");
                }

                Advance(); // ':'
                var value = ParseValue(nextDepth);
                properties.Add(new SimpleJsonProperty(name, value));

                SkipWhitespace();
                if (IsAtEnd)
                {
                    throw CreateException("Unterminated JSON object; expected ',' or '}'.");
                }

                if (Current == ',')
                {
                    Advance();
                    continue;
                }

                if (Current == '}')
                {
                    Advance();
                    return SimpleJsonElement.CreateObject(_json, start, _position - start, [.. properties]);
                }

                throw CreateException(
                    FormattableString.Invariant($"Unexpected character '{Current}' in JSON object; expected ',' or '}}'."));
            }
        }

        private SimpleJsonElement ParseArray(int nextDepth)
        {
            var start = _position;
            Advance(); // '['
            SkipWhitespace();

            if (!IsAtEnd && Current == ']')
            {
                Advance();
                return SimpleJsonElement.CreateArray(_json, start, _position - start, []);
            }

            var items = new List<SimpleJsonElement>();
            while (true)
            {
                items.Add(ParseValue(nextDepth));
                SkipWhitespace();
                if (IsAtEnd)
                {
                    throw CreateException("Unterminated JSON array; expected ',' or ']'.");
                }

                if (Current == ',')
                {
                    Advance();
                    continue;
                }

                if (Current == ']')
                {
                    Advance();
                    return SimpleJsonElement.CreateArray(_json, start, _position - start, [.. items]);
                }

                throw CreateException(
                    FormattableString.Invariant($"Unexpected character '{Current}' in JSON array; expected ',' or ']'."));
            }
        }

        private SimpleJsonElement ParseStringElement()
        {
            var start = _position;
            var decoded = ParseDecodedString();
            return SimpleJsonElement.CreateString(_json, start, _position - start, decoded);
        }

        private string ParseDecodedString()
        {
            Advance(); // '"'
            var contentStart = _position;
            StringBuilder? builder = null;

            while (!IsAtEnd)
            {
                var ch = Current;
                if (ch == '"')
                {
                    string result;
                    if (builder is null)
                    {
                        result = _json.Substring(contentStart, _position - contentStart);
                    }
                    else
                    {
                        if (_position > contentStart)
                        {
                            builder.Append(_json, contentStart, _position - contentStart);
                        }

                        result = builder.ToString();
                    }

                    Advance();
                    return result;
                }

                if (ch < 0x20)
                {
                    throw CreateException("Unescaped control character in JSON string literal.");
                }

                if (ch == '\\')
                {
                    builder ??= new StringBuilder();
                    if (_position > contentStart)
                    {
                        builder.Append(_json, contentStart, _position - contentStart);
                    }

                    ReadEscapeSequence(builder);
                    contentStart = _position;
                    continue;
                }

                Advance();
            }

            throw CreateException("Unterminated JSON string literal.");
        }

        private void ReadEscapeSequence(StringBuilder builder)
        {
            Advance(); // '\'
            if (IsAtEnd)
            {
                throw CreateException("Unexpected end of JSON input inside string escape sequence.");
            }

            var escaped = Current;
            switch (escaped)
            {
                case '"':
                case '\\':
                case '/':
                    builder.Append(escaped);
                    Advance();
                    return;
                case 'b':
                    builder.Append('\b');
                    Advance();
                    return;
                case 'f':
                    builder.Append('\f');
                    Advance();
                    return;
                case 'n':
                    builder.Append('\n');
                    Advance();
                    return;
                case 'r':
                    builder.Append('\r');
                    Advance();
                    return;
                case 't':
                    builder.Append('\t');
                    Advance();
                    return;
                case 'u':
                    Advance();
                    AppendUnicodeEscape(builder);
                    return;
                default:
                    throw CreateException(
                        FormattableString.Invariant($"Invalid escape character '\\{escaped}' in JSON string."));
            }
        }

        private void AppendUnicodeEscape(StringBuilder builder)
        {
            var firstUnit = ReadFourHexDigits();
            if (char.IsHighSurrogate(firstUnit))
            {
                if (_position + 2 > _json.Length || _json[_position] != '\\' || _json[_position + 1] != 'u')
                {
                    throw CreateException("High surrogate Unicode escape must be followed by a low surrogate pair.");
                }

                Advance(); // '\'
                Advance(); // 'u'
                var secondUnit = ReadFourHexDigits();
                if (!char.IsLowSurrogate(secondUnit))
                {
                    throw CreateException("Invalid low surrogate in Unicode escape pair.");
                }

                builder.Append(firstUnit);
                builder.Append(secondUnit);
                return;
            }

            if (char.IsLowSurrogate(firstUnit))
            {
                throw CreateException("Unexpected unpaired low surrogate in JSON string.");
            }

            builder.Append(firstUnit);
        }

        private char ReadFourHexDigits()
        {
            var value = 0;
            for (var i = 0; i < 4; i++)
            {
                if (IsAtEnd)
                {
                    throw CreateException("Incomplete Unicode escape sequence in JSON string.");
                }

                var digit = ParseHexDigit(Current);
                if (digit < 0)
                {
                    throw CreateException(
                        FormattableString.Invariant($"Invalid hexadecimal character '{Current}' in Unicode escape."));
                }

                value = (value << 4) | digit;
                Advance();
            }

            return (char)value;
        }

        private SimpleJsonElement ParseNumber()
        {
            var start = _position;
            if (Current == '-')
            {
                Advance();
                if (IsAtEnd)
                {
                    throw CreateException("Expected digit after '-' in JSON number.");
                }
            }

            ReadIntegerDigits();
            ReadOptionalFraction();
            ReadOptionalExponent();
            return SimpleJsonElement.CreateNumber(_json, start, _position - start);
        }

        private void ReadIntegerDigits()
        {
            if (Current == '0')
            {
                Advance();
                if (!IsAtEnd && Current is >= '0' and <= '9')
                {
                    throw CreateException("Leading zeros are not allowed in JSON numbers.");
                }

                return;
            }

            if (Current is < '1' or > '9')
            {
                throw CreateException(
                    FormattableString.Invariant($"Expected digit in JSON number but found '{Current}'."));
            }

            while (!IsAtEnd && Current is >= '0' and <= '9')
            {
                Advance();
            }
        }

        private void ReadOptionalFraction()
        {
            if (IsAtEnd || Current != '.')
            {
                return;
            }

            Advance();
            if (IsAtEnd || Current is < '0' or > '9')
            {
                throw CreateException("Expected digit after decimal point in JSON number.");
            }

            while (!IsAtEnd && Current is >= '0' and <= '9')
            {
                Advance();
            }
        }

        private void ReadOptionalExponent()
        {
            if (IsAtEnd || Current is not ('e' or 'E'))
            {
                return;
            }

            Advance();
            if (!IsAtEnd && Current is '+' or '-')
            {
                Advance();
            }

            if (IsAtEnd || Current is < '0' or > '9')
            {
                throw CreateException("Expected digit in JSON number exponent.");
            }

            while (!IsAtEnd && Current is >= '0' and <= '9')
            {
                Advance();
            }
        }

        private SimpleJsonElement ParseLiteral(string expected, SimpleJsonValueKind kind)
        {
            var start = _position;
            for (var i = 0; i < expected.Length; i++)
            {
                if (IsAtEnd || Current != expected[i])
                {
                    throw CreateException(
                        FormattableString.Invariant($"Expected JSON literal '{expected}'."));
                }

                Advance();
            }

            return kind switch
            {
                SimpleJsonValueKind.True => SimpleJsonElement.CreateBoolean(_json, start, expected.Length, value: true),
                SimpleJsonValueKind.False => SimpleJsonElement.CreateBoolean(_json, start, expected.Length, value: false),
                _ => SimpleJsonElement.CreateNull(_json, start, expected.Length),
            };
        }

        private void Advance()
        {
            var ch = _json[_position++];
            if (ch == '\n')
            {
                _line++;
                _column = 1;
            }
            else
            {
                _column++;
            }
        }

        private static int ParseHexDigit(char ch)
        {
            return ch switch
            {
                >= '0' and <= '9' => ch - '0',
                >= 'a' and <= 'f' => ch - 'a' + 10,
                >= 'A' and <= 'F' => ch - 'A' + 10,
                _ => -1,
            };
        }
    }
}
