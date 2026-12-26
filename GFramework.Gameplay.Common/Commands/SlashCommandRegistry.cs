// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GFramework.Gameplay.Common.Commands;

/// <summary>
///     引擎无关的纯 C# 斜杠命令注册表：提供引号感知分词、参数数量校验、命令派发、帮助列出与前缀自动补全，
///     可复用于调试控制台、聊天指令与无头脚本运行器。
/// </summary>
public sealed class SlashCommandRegistry
{
    private readonly Dictionary<string, SlashCommandDefinition> _lookup = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<SlashCommandDefinition> _definitions = [];

    /// <summary>获取按注册顺序排列的全部主命令定义。</summary>
    public IReadOnlyList<SlashCommandDefinition> Definitions => _definitions;

    /// <summary>
    ///     注册一条斜杠命令及其别名。
    /// </summary>
    /// <param name="definition">命令定义。</param>
    /// <returns>当前注册表实例（便于链式注册）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="definition" /> 为空时抛出。</exception>
    /// <exception cref="InvalidOperationException">主命令名或任一别名已被占用时抛出。</exception>
    public SlashCommandRegistry Register(SlashCommandDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (_lookup.ContainsKey(definition.Name))
        {
            throw new InvalidOperationException($"Slash command '{definition.Name}' is already registered.");
        }

        var seenAliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var alias in definition.Aliases)
        {
            var normalizedAlias = alias?.Trim().TrimStart('/') ?? string.Empty;
            if (normalizedAlias.Length == 0)
            {
                continue;
            }

            if (_lookup.ContainsKey(normalizedAlias) ||
                string.Equals(normalizedAlias, definition.Name, StringComparison.OrdinalIgnoreCase) ||
                !seenAliases.Add(normalizedAlias))
            {
                throw new InvalidOperationException($"Slash command alias '{normalizedAlias}' conflicts with an existing command.");
            }
        }

        _definitions.Add(definition);
        _lookup[definition.Name] = definition;
        foreach (var alias in definition.Aliases)
        {
            var normalizedAlias = alias?.Trim().TrimStart('/') ?? string.Empty;
            if (normalizedAlias.Length > 0)
            {
                _lookup[normalizedAlias] = definition;
            }
        }

        return this;
    }

    /// <summary>
    ///     执行一行原始命令行输入（允许带或不带前导 <c>/</c>），完成引号分词、参数个数校验并调用已注册处理器。
    /// </summary>
    /// <param name="input">原始输入行。</param>
    /// <returns>命令执行结果。</returns>
    public SlashCommandResult Execute(string? input)
    {
        if (!TryTokenize(input, out var tokens, out var tokenizeError))
        {
            return SlashCommandResult.Fail(tokenizeError ?? "Invalid command syntax.");
        }

        if (tokens.Count == 0)
        {
            return SlashCommandResult.Fail("Empty command.");
        }

        var commandName = tokens[0].TrimStart('/');
        if (commandName.Length == 0 || !_lookup.TryGetValue(commandName, out var definition))
        {
            return SlashCommandResult.Fail($"Unknown command '/{commandName}'.");
        }

        var argCount = tokens.Count - 1;
        if (argCount < definition.MinArguments)
        {
            var hint = string.IsNullOrWhiteSpace(definition.Usage)
                ? string.Create(CultureInfo.InvariantCulture, $"/{definition.Name} expects at least {definition.MinArguments} argument(s).")
                : $"Usage: {definition.Usage}";
            return SlashCommandResult.Fail(hint);
        }

        if (definition.MaxArguments.HasValue && argCount > definition.MaxArguments.Value)
        {
            var hint = string.IsNullOrWhiteSpace(definition.Usage)
                ? string.Create(CultureInfo.InvariantCulture, $"/{definition.Name} accepts at most {definition.MaxArguments.Value} argument(s).")
                : $"Usage: {definition.Usage}";
            return SlashCommandResult.Fail(hint);
        }

        var args = argCount == 0 ? [] : SliceArguments(tokens, argCount);
        return definition.Handler(args);
    }

    private static string[] SliceArguments(IReadOnlyList<string> tokens, int argCount)
    {
        var args = new string[argCount];
        for (var i = 0; i < argCount; i++)
        {
            args[i] = tokens[i + 1];
        }

        return args;
    }

    /// <summary>
    ///     按给定输入前缀返回匹配的候选主命令列表（带前导 <c>/</c>，按 OrdinalIgnoreCase 升序）。
    /// </summary>
    /// <param name="prefix">用户输入前缀（可含或不含前导 <c>/</c>）。</param>
    /// <returns>匹配的补全建议列表。</returns>
    public IReadOnlyList<string> Complete(string? prefix)
    {
        var normalized = (prefix ?? string.Empty).Trim().TrimStart('/');
        var matches = new List<string>();
        foreach (var def in _definitions)
        {
            if (normalized.Length == 0 || def.Name.StartsWith(normalized, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add("/" + def.Name);
            }
        }

        matches.Sort(StringComparer.OrdinalIgnoreCase);
        return matches;
    }

    /// <summary>
    ///     对命令行输入执行引号与转义感知分词（支持双引号与单引号包裹含空格参数）。
    /// </summary>
    /// <param name="input">原始输入字符串。</param>
    /// <param name="tokens">成功时输出词元列表。</param>
    /// <param name="error">存在未闭合引号等语法错误时输出说明。</param>
    /// <returns>分词成功返回 <see langword="true" />。</returns>
    public static bool TryTokenize(string? input, out IReadOnlyList<string> tokens, out string? error)
    {
        var list = new List<string>();
        tokens = list;
        error = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            return true;
        }

        var current = new StringBuilder();
        var inQuotes = false;
        var quoteChar = '\0';
        var hasToken = false;

        for (var i = 0; i < input.Length; i++)
        {
            ProcessTokenizerCharacter(input, ref i, current, list, ref inQuotes, ref quoteChar, ref hasToken);
        }

        if (inQuotes)
        {
            list.Clear();
            error = "Unterminated quoted argument.";
            return false;
        }

        if (hasToken)
        {
            list.Add(current.ToString());
        }

        return true;
    }

    private static void ProcessTokenizerCharacter(
        string input,
        ref int index,
        StringBuilder current,
        List<string> tokens,
        ref bool inQuotes,
        ref char quoteChar,
        ref bool hasToken)
    {
        var ch = input[index];
        if (inQuotes)
        {
            if (ch == '\\' && index + 1 < input.Length && (input[index + 1] == quoteChar || input[index + 1] == '\\'))
            {
                current.Append(input[++index]);
            }
            else if (ch == quoteChar)
            {
                inQuotes = false;
            }
            else
            {
                current.Append(ch);
            }

            return;
        }

        if (char.IsWhiteSpace(ch))
        {
            if (hasToken)
            {
                tokens.Add(current.ToString());
                current.Clear();
                hasToken = false;
            }

            return;
        }

        if (ch is '"' or '\'')
        {
            inQuotes = true;
            quoteChar = ch;
            hasToken = true;
            return;
        }

        current.Append(ch);
        hasToken = true;
    }
}
