// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GFramework.Gameplay.Common;

/// <summary>
///     纯 C#、AOT 兼容且带语法深度与词元数量上限的轻量数学/比较/布尔表达式求值器。
///     支持数值字面量、命名变量、四则与取模运算（<c>+ - * / %</c>）、一元 <c>+ - !</c>、
///     比较运算（<c>== != &lt; &lt;= &gt; &gt;=</c>）、逻辑运算（<c>&amp;&amp; ||</c>）、
///     三元条件（<c>?:</c>）、内置函数（<c>min</c>、<c>max</c>、<c>clamp</c>、<c>abs</c>、<c>floor</c>、<c>ceil</c>、<c>round</c>）
///     以及可选自定义数值函数与字符串参数函数扩展。
/// </summary>
public static class BoundedExpressionEvaluator
{
    /// <summary>默认最大递归求值深度。</summary>
    public const int DefaultMaxDepth = 32;

    /// <summary>默认最大词元数。</summary>
    public const int DefaultMaxTokens = 256;

    /// <summary>
    ///     使用字典变量表对表达式求值。
    /// </summary>
    /// <param name="expression">待求值的表达式文本。</param>
    /// <param name="variables">可选变量字典。</param>
    /// <param name="maxDepth">最大允许嵌套深度（默认 32）。</param>
    /// <param name="maxTokens">最大允许词元数量（默认 256）。</param>
    /// <returns>求值结果。</returns>
    public static double Evaluate(
        string expression,
        IReadOnlyDictionary<string, double>? variables = null,
        int maxDepth = DefaultMaxDepth,
        int maxTokens = DefaultMaxTokens)
    {
        return Evaluate(
            expression,
            variables is null
                ? null
                : name => variables.TryGetValue(name, out var val) ? val : null,
            maxDepth,
            maxTokens);
    }

    /// <summary>
    ///     使用自定义变量解析委托对表达式求值。
    /// </summary>
    /// <param name="expression">待求值的表达式文本。</param>
    /// <param name="variableResolver">变量解析回调；返回 <see langword="null" /> 表示未定义变量。</param>
    /// <param name="maxDepth">最大允许嵌套深度（默认 32）。</param>
    /// <param name="maxTokens">最大允许词元数量（默认 256）。</param>
    /// <returns>求值结果。</returns>
    public static double Evaluate(
        string expression,
        Func<string, double?>? variableResolver,
        int maxDepth = DefaultMaxDepth,
        int maxTokens = DefaultMaxTokens)
    {
        return Evaluate(
            expression,
            variableResolver,
            functionResolver: null,
            stringFunctionResolver: null,
            maxDepth,
            maxTokens);
    }

    /// <summary>
    ///     使用自定义变量、数值函数与字符串参数函数解析委托对表达式求值。
    /// </summary>
    /// <param name="expression">待求值的表达式文本。</param>
    /// <param name="variableResolver">可选变量解析回调。</param>
    /// <param name="functionResolver">可选自定义数值函数解析回调。</param>
    /// <param name="stringFunctionResolver">可选自定义字符串参数函数解析回调。</param>
    /// <param name="maxDepth">最大允许嵌套深度（默认 32）。</param>
    /// <param name="maxTokens">最大允许词元数量（默认 256）。</param>
    /// <returns>求值结果。</returns>
    public static double Evaluate(
        string expression,
        Func<string, double?>? variableResolver,
        BoundedExpressionFunctionResolver? functionResolver,
        BoundedExpressionStringFunctionResolver? stringFunctionResolver = null,
        int maxDepth = DefaultMaxDepth,
        int maxTokens = DefaultMaxTokens)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expression);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxDepth, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxTokens, 1);

        var tokens = Tokenize(expression, maxTokens);
        var parser = new Parser(
            tokens,
            variableResolver,
            functionResolver,
            stringFunctionResolver,
            maxDepth,
            validateOnly: false,
            allowCustomFunctions: true);
        var value = parser.ParseRoot();
        if (!double.IsFinite(value))
        {
            throw new FormatException("Expression evaluated to a non-finite value.");
        }

        return value;
    }

    /// <summary>
    ///     尝试对表达式求值，捕获语法错误、未知变量、除零或超限异常并返回 <see langword="false" />。
    /// </summary>
    /// <param name="expression">待求值的表达式文本。</param>
    /// <param name="value">成功时输出结果值；失败时为 <c>0</c>。</param>
    /// <param name="error">失败时输出错误描述；成功时为 <see langword="null" />。</param>
    /// <param name="variables">可选变量字典。</param>
    /// <param name="maxDepth">最大允许嵌套深度（默认 32）。</param>
    /// <param name="maxTokens">最大允许词元数量（默认 256）。</param>
    /// <returns>求值成功返回 <see langword="true" />。</returns>
    public static bool TryEvaluate(
        string expression,
        out double value,
        out string? error,
        IReadOnlyDictionary<string, double>? variables = null,
        int maxDepth = DefaultMaxDepth,
        int maxTokens = DefaultMaxTokens)
    {
        try
        {
            value = Evaluate(expression, variables, maxDepth, maxTokens);
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            value = 0.0;
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    ///     使用组合解析器尝试对表达式求值，捕获语法错误、未知变量/函数、除零或超限异常并返回 <see langword="false" />。
    /// </summary>
    /// <param name="expression">待求值的表达式文本。</param>
    /// <param name="value">成功时输出结果值；失败时为 <c>0</c>。</param>
    /// <param name="error">失败时输出错误描述；成功时为 <see langword="null" />。</param>
    /// <param name="resolvers">变量与自定义函数解析器集合。</param>
    /// <param name="maxDepth">最大允许嵌套深度（默认 32）。</param>
    /// <param name="maxTokens">最大允许词元数量（默认 256）。</param>
    /// <returns>求值成功返回 <see langword="true" />。</returns>
    public static bool TryEvaluateWithResolvers(
        string expression,
        out double value,
        out string? error,
        BoundedExpressionResolvers resolvers,
        int maxDepth = DefaultMaxDepth,
        int maxTokens = DefaultMaxTokens)
    {
        try
        {
            value = Evaluate(
                expression,
                resolvers.VariableResolver,
                resolvers.FunctionResolver,
                resolvers.StringFunctionResolver,
                maxDepth,
                maxTokens);
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            value = 0.0;
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    ///     对表达式执行静态语法、词元预算与嵌套深度校验（不触发任何变量或自定义函数求值副作用）。
    /// </summary>
    /// <param name="expression">待校验的表达式文本。</param>
    /// <param name="error">校验失败时输出错误描述；成功时为 <see langword="null" />。</param>
    /// <param name="maxDepth">最大允许嵌套深度（默认 32）。</param>
    /// <param name="maxTokens">最大允许词元数量（默认 256）。</param>
    /// <param name="allowCustomFunctions">
    ///     为 <see langword="true" /> 时允许语法合法的自定义函数与字符串参数函数调用；
    ///     为 <see langword="false" /> 时仅允许内置数学函数及其固定参数个数。
    /// </param>
    /// <returns>表达式语法与预算合法返回 <see langword="true" />。</returns>
    public static bool TryValidate(
        string expression,
        out string? error,
        int maxDepth = DefaultMaxDepth,
        int maxTokens = DefaultMaxTokens,
        bool allowCustomFunctions = true)
    {
        try
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(expression);
            ArgumentOutOfRangeException.ThrowIfLessThan(maxDepth, 1);
            ArgumentOutOfRangeException.ThrowIfLessThan(maxTokens, 1);

            var tokens = Tokenize(expression, maxTokens);
            var parser = new Parser(
                tokens,
                resolver: null,
                functionResolver: null,
                stringFunctionResolver: null,
                maxDepth,
                validateOnly: true,
                allowCustomFunctions);
            _ = parser.ParseRoot();
            error = null;
            return true;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            error = ex.Message;
            return false;
        }
    }

    private static List<Token> Tokenize(string text, int maxTokens)
    {
        var tokens = new List<Token>(16);
        var i = 0;
        while (i < text.Length)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                i++;
                continue;
            }

            if (tokens.Count >= maxTokens)
            {
                throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"Expression exceeded maximum token budget ({maxTokens})."));
            }

            tokens.Add(ReadNextToken(text, ref i));
        }

        tokens.Add(new Token(TokenKind.End, string.Empty, 0.0));
        return tokens;
    }

    private static Token ReadNextToken(string text, ref int index)
    {
        var ch = text[index];
        if (ch is '"' or '\'')
        {
            return ReadStringLiteral(text, ref index);
        }

        if (char.IsDigit(ch) || (ch == '.' && index + 1 < text.Length && char.IsDigit(text[index + 1])))
        {
            return ReadNumber(text, ref index);
        }

        if (char.IsLetter(ch) || ch == '_')
        {
            return ReadIdentifier(text, ref index);
        }

        return ReadOperator(text, ref index);
    }

    private static Token ReadStringLiteral(string text, ref int index)
    {
        var quote = text[index++];
        var sb = new StringBuilder();
        while (index < text.Length)
        {
            var ch = text[index++];
            if (ch == quote)
            {
                return new Token(TokenKind.String, sb.ToString(), 0.0);
            }

            if (ch == '\\')
            {
                if (index >= text.Length)
                {
                    throw new FormatException("Unterminated escape sequence in string literal.");
                }

                var escaped = text[index++];
                sb.Append(escaped switch
                {
                    '\\' => '\\',
                    '"' => '"',
                    '\'' => '\'',
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    _ => escaped,
                });
                continue;
            }

            sb.Append(ch);
        }

        throw new FormatException("Unterminated string literal in expression.");
    }

    private static Token ReadNumber(string text, ref int index)
    {
        var start = index;
        var hasDot = false;
        while (index < text.Length && (char.IsDigit(text[index]) || (!hasDot && text[index] == '.')))
        {
            if (text[index] == '.')
            {
                hasDot = true;
            }

            index++;
        }

        var raw = text[start..index];
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) || !double.IsFinite(parsed))
        {
            throw new FormatException($"Invalid numeric literal '{raw}'.");
        }

        return new Token(TokenKind.Number, raw, parsed);
    }

    private static Token ReadIdentifier(string text, ref int index)
    {
        var start = index;
        while (index < text.Length && (char.IsLetterOrDigit(text[index]) || text[index] is '_' or '.'))
        {
            index++;
        }

        var raw = text[start..index];
        if (string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase))
        {
            return new Token(TokenKind.Number, raw, 1.0);
        }

        if (string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase))
        {
            return new Token(TokenKind.Number, raw, 0.0);
        }

        return new Token(TokenKind.Identifier, raw, 0.0);
    }

    private static Token ReadOperator(string text, ref int index)
    {
        if (index + 1 < text.Length)
        {
            var two = text.Substring(index, 2);
            var twoKind = two switch
            {
                "==" => TokenKind.Equal,
                "!=" => TokenKind.NotEqual,
                "<=" => TokenKind.LessOrEqual,
                ">=" => TokenKind.GreaterOrEqual,
                "&&" => TokenKind.And,
                "||" => TokenKind.Or,
                _ => TokenKind.End,
            };
            if (twoKind != TokenKind.End)
            {
                index += 2;
                return new Token(twoKind, two, 0.0);
            }
        }

        var ch = text[index++];
        var kind = ch switch
        {
            '+' => TokenKind.Plus,
            '-' => TokenKind.Minus,
            '*' => TokenKind.Star,
            '/' => TokenKind.Slash,
            '%' => TokenKind.Percent,
            '!' => TokenKind.Bang,
            '<' => TokenKind.Less,
            '>' => TokenKind.Greater,
            '?' => TokenKind.Question,
            ':' => TokenKind.Colon,
            '(' => TokenKind.LParen,
            ')' => TokenKind.RParen,
            ',' => TokenKind.Comma,
            _ => throw new FormatException($"Unexpected character '{ch}' in expression."),
        };
        return new Token(kind, ch.ToString(), 0.0);
    }

    private enum TokenKind
    {
        End,
        Number,
        String,
        Identifier,
        Plus,
        Minus,
        Star,
        Slash,
        Percent,
        Bang,
        Equal,
        NotEqual,
        Less,
        LessOrEqual,
        Greater,
        GreaterOrEqual,
        And,
        Or,
        Question,
        Colon,
        LParen,
        RParen,
        Comma,
    }

    private readonly record struct Token(TokenKind Kind, string Text, double NumberValue);

    private sealed class Parser(
        List<Token> tokens,
        Func<string, double?>? resolver,
        BoundedExpressionFunctionResolver? functionResolver,
        BoundedExpressionStringFunctionResolver? stringFunctionResolver,
        int maxDepth,
        bool validateOnly,
        bool allowCustomFunctions)
    {
        private int _pos;
        private int _depth;

        private Token Current => tokens[_pos];

        public double ParseRoot()
        {
            var result = ParseTernary(evaluate: !validateOnly);
            if (Current.Kind != TokenKind.End)
            {
                throw new FormatException($"Unexpected token '{Current.Text}'.");
            }

            return result;
        }

        private double ParseTernary(bool evaluate)
        {
            EnterDepth();
            try
            {
                var cond = ParseOr(evaluate);
                if (!Match(TokenKind.Question))
                {
                    return cond;
                }

                var condTrue = evaluate && Math.Abs(cond) > 0.0;
                var whenTrue = ParseTernary(evaluate && condTrue);
                Expect(TokenKind.Colon, "Expected ':' in ternary expression.");
                var whenFalse = ParseTernary(evaluate && !condTrue);
                return condTrue ? whenTrue : whenFalse;
            }
            finally
            {
                _depth--;
            }
        }

        private double ParseOr(bool evaluate)
        {
            var left = ParseAnd(evaluate);
            while (Match(TokenKind.Or))
            {
                var leftTrue = evaluate && Math.Abs(left) > 0.0;
                var right = ParseAnd(evaluate && !leftTrue);
                left = (leftTrue || (evaluate && Math.Abs(right) > 0.0)) ? 1.0 : 0.0;
            }

            return left;
        }

        private double ParseAnd(bool evaluate)
        {
            var left = ParseEquality(evaluate);
            while (Match(TokenKind.And))
            {
                var leftTrue = evaluate && Math.Abs(left) > 0.0;
                var right = ParseEquality(leftTrue);
                left = (leftTrue && Math.Abs(right) > 0.0) ? 1.0 : 0.0;
            }

            return left;
        }

        private double ParseEquality(bool evaluate)
        {
            var left = ParseComparison(evaluate);
            while (Current.Kind is TokenKind.Equal or TokenKind.NotEqual)
            {
                var op = Current.Kind;
                _pos++;
                var right = ParseComparison(evaluate);
                if (!evaluate)
                {
                    continue;
                }

                var eq = Math.Abs(left - right) <= 1e-9;
                left = (op == TokenKind.Equal ? eq : !eq) ? 1.0 : 0.0;
            }

            return left;
        }

        private double ParseComparison(bool evaluate)
        {
            var left = ParseAdditive(evaluate);
            while (Current.Kind is TokenKind.Less or TokenKind.LessOrEqual or TokenKind.Greater or TokenKind.GreaterOrEqual)
            {
                var op = Current.Kind;
                _pos++;
                var right = ParseAdditive(evaluate);
                if (!evaluate)
                {
                    continue;
                }

                left = op switch
                {
                    TokenKind.Less => left < right ? 1.0 : 0.0,
                    TokenKind.LessOrEqual => left <= right ? 1.0 : 0.0,
                    TokenKind.Greater => left > right ? 1.0 : 0.0,
                    _ => left >= right ? 1.0 : 0.0,
                };
            }

            return left;
        }

        private double ParseAdditive(bool evaluate)
        {
            var left = ParseMultiplicative(evaluate);
            while (Current.Kind is TokenKind.Plus or TokenKind.Minus)
            {
                var op = Current.Kind;
                _pos++;
                var right = ParseMultiplicative(evaluate);
                if (!evaluate)
                {
                    continue;
                }

                left = op == TokenKind.Plus ? left + right : left - right;
            }

            return left;
        }

        private double ParseMultiplicative(bool evaluate)
        {
            var left = ParseUnary(evaluate);
            while (Current.Kind is TokenKind.Star or TokenKind.Slash or TokenKind.Percent)
            {
                var op = Current.Kind;
                _pos++;
                var right = ParseUnary(evaluate);
                if (!evaluate)
                {
                    continue;
                }

                if (op == TokenKind.Star)
                {
                    left *= right;
                    continue;
                }

                if (Math.Abs(right) <= double.Epsilon)
                {
                    throw new FormatException("Division or modulo by zero in expression.");
                }

                left = op == TokenKind.Slash ? left / right : left % right;
            }

            return left;
        }

        private double ParseUnary(bool evaluate)
        {
            EnterDepth();
            try
            {
                if (Match(TokenKind.Plus))
                {
                    return ParseUnary(evaluate);
                }

                if (Match(TokenKind.Minus))
                {
                    var inner = ParseUnary(evaluate);
                    return evaluate ? -inner : 0.0;
                }

                if (Match(TokenKind.Bang))
                {
                    var inner = ParseUnary(evaluate);
                    return evaluate ? (Math.Abs(inner) > 0.0 ? 0.0 : 1.0) : 0.0;
                }

                return ParsePrimary(evaluate);
            }
            finally
            {
                _depth--;
            }
        }

        private double ParsePrimary(bool evaluate)
        {
            if (Current.Kind == TokenKind.Number)
            {
                var val = Current.NumberValue;
                _pos++;
                return evaluate ? val : 0.0;
            }

            if (Match(TokenKind.LParen))
            {
                var inner = ParseTernary(evaluate);
                Expect(TokenKind.RParen, "Expected ')' after sub-expression.");
                return inner;
            }

            if (Current.Kind == TokenKind.Identifier)
            {
                var name = Current.Text;
                _pos++;
                if (Match(TokenKind.LParen))
                {
                    return ParseFunctionCall(name, evaluate);
                }

                if (!evaluate)
                {
                    return 0.0;
                }

                var resolved = resolver?.Invoke(name);
                if (!resolved.HasValue || !double.IsFinite(resolved.Value))
                {
                    throw new FormatException($"Unknown or non-finite variable '{name}'.");
                }

                return resolved.Value;
            }

            throw new FormatException($"Unexpected token '{Current.Text}'.");
        }

        private double ParseFunctionCall(string name, bool evaluate)
        {
            if (Current.Kind == TokenKind.String)
            {
                return ParseStringFunctionCall(name, evaluate);
            }

            var args = new List<double>(3);
            if (!Match(TokenKind.RParen))
            {
                do
                {
                    args.Add(ParseTernary(evaluate));
                }
                while (Match(TokenKind.Comma));

                Expect(TokenKind.RParen, $"Expected ')' after arguments to '{name}'.");
            }

            return EvaluateNumericFunction(name, args, evaluate);
        }

        private double ParseStringFunctionCall(string name, bool evaluate)
        {
            var args = new List<string>(2);
            do
            {
                if (Current.Kind != TokenKind.String)
                {
                    throw new FormatException($"Expected string literal argument for function '{name}'.");
                }

                args.Add(Current.Text);
                _pos++;
            }
            while (Match(TokenKind.Comma));

            Expect(TokenKind.RParen, $"Expected ')' after string arguments to '{name}'.");

            if (validateOnly)
            {
                if (!allowCustomFunctions)
                {
                    throw new FormatException($"String-argument function '{name}' is not allowed in built-in-only validation.");
                }

                return 0.0;
            }

            if (!evaluate)
            {
                return 0.0;
            }

            if (stringFunctionResolver is null)
            {
                throw new FormatException($"Unsupported string function '{name}' with {args.Count} argument(s).");
            }

            var resolved = stringFunctionResolver(name, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(args));
            if (!resolved.HasValue)
            {
                throw new FormatException($"Unsupported string function '{name}' with {args.Count} argument(s).");
            }

            if (!double.IsFinite(resolved.Value))
            {
                throw new FormatException($"Function '{name}' returned a non-finite value.");
            }

            return resolved.Value;
        }

        private double EvaluateNumericFunction(string name, List<double> args, bool evaluate)
        {
            if (TryEvaluateBuiltIn(name, args, evaluate, out var builtInValue))
            {
                return builtInValue;
            }

            if (validateOnly)
            {
                if (!allowCustomFunctions)
                {
                    throw new FormatException($"Unsupported function '{name}' with {args.Count} argument(s).");
                }

                return 0.0;
            }

            if (functionResolver is not null)
            {
                if (!evaluate)
                {
                    return 0.0;
                }

                var resolved = functionResolver(name, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(args));
                if (resolved.HasValue)
                {
                    if (!double.IsFinite(resolved.Value))
                    {
                        throw new FormatException($"Function '{name}' returned a non-finite value.");
                    }

                    return resolved.Value;
                }
            }

            throw new FormatException($"Unsupported function '{name}' with {args.Count} argument(s).");
        }

        private static bool TryEvaluateBuiltIn(string name, List<double> args, bool evaluate, out double result)
        {
            if (string.Equals(name, "abs", StringComparison.OrdinalIgnoreCase) && args.Count == 1)
            {
                result = evaluate ? Math.Abs(args[0]) : 0.0;
                return true;
            }

            if (string.Equals(name, "floor", StringComparison.OrdinalIgnoreCase) && args.Count == 1)
            {
                result = evaluate ? Math.Floor(args[0]) : 0.0;
                return true;
            }

            if (string.Equals(name, "ceil", StringComparison.OrdinalIgnoreCase) && args.Count == 1)
            {
                result = evaluate ? Math.Ceiling(args[0]) : 0.0;
                return true;
            }

            if (string.Equals(name, "round", StringComparison.OrdinalIgnoreCase) && args.Count == 1)
            {
                result = evaluate ? Math.Round(args[0], MidpointRounding.AwayFromZero) : 0.0;
                return true;
            }

            if (string.Equals(name, "min", StringComparison.OrdinalIgnoreCase) && args.Count == 2)
            {
                result = evaluate ? Math.Min(args[0], args[1]) : 0.0;
                return true;
            }

            if (string.Equals(name, "max", StringComparison.OrdinalIgnoreCase) && args.Count == 2)
            {
                result = evaluate ? Math.Max(args[0], args[1]) : 0.0;
                return true;
            }

            if (string.Equals(name, "clamp", StringComparison.OrdinalIgnoreCase) && args.Count == 3)
            {
                result = evaluate ? Math.Clamp(args[0], args[1], args[2]) : 0.0;
                return true;
            }

            result = 0.0;
            return false;
        }

        private void EnterDepth()
        {
            _depth++;
            if (_depth > maxDepth)
            {
                throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"Expression exceeded maximum nesting depth ({maxDepth})."));
            }
        }

        private bool Match(TokenKind kind)
        {
            if (Current.Kind != kind)
            {
                return false;
            }

            _pos++;
            return true;
        }

        private void Expect(TokenKind kind, string message)
        {
            if (!Match(kind))
            {
                throw new FormatException(message);
            }
        }
    }
}
