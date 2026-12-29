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
    ///     获取或设置默认命令可见性过滤器；在 <see cref="GetVisibleDefinitions()" /> 与 <see cref="Complete(string?)" /> 中生效。
    ///     返回 <see langword="false" /> 的命令将从帮助展示与自动补全中隐藏。
    /// </summary>
    public Func<SlashCommandDefinition, bool>? DefaultVisibilityFilter
    {
        get;
        set;
    }

    /// <summary>获取按注册顺序排列的非隐藏主命令定义（适用于帮助页展示）。</summary>
    /// <returns>所有可见命令定义列表。</returns>
    public IReadOnlyList<SlashCommandDefinition> GetVisibleDefinitions() =>
        GetVisibleDefinitions(visibilityFilter: null);

    /// <summary>获取按注册顺序排列且通过可见性过滤器的主命令定义。</summary>
    /// <param name="visibilityFilter">可选附加可见性过滤谓词；为空时仅应用 <see cref="SlashCommandDefinition.IsHidden" /> 与 <see cref="DefaultVisibilityFilter" />。</param>
    /// <returns>符合可见性条件的主命令定义列表。</returns>
    public IReadOnlyList<SlashCommandDefinition> GetVisibleDefinitions(
        Func<SlashCommandDefinition, bool>? visibilityFilter)
    {
        var visible = new List<SlashCommandDefinition>(_definitions.Count);
        for (var i = 0; i < _definitions.Count; i++)
        {
            if (IsDefinitionVisible(_definitions[i], visibilityFilter))
            {
                visible.Add(_definitions[i]);
            }
        }

        return visible;
    }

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
    ///     按给定输入前缀返回匹配的补全建议列表：
    ///     若输入处于命令名位置，返回非隐藏主命令列表（带前导 <c>/</c>）；
    ///     若命令名后已包含空格且目标命令注册了 <see cref="SlashCommandDefinition.ArgumentCompleter" />，返回补全后的完整命令行建议。
    /// </summary>
    /// <param name="prefix">用户输入前缀（可含或不含前导 <c>/</c>）。</param>
    /// <returns>匹配的补全建议列表（按 OrdinalIgnoreCase 升序）。</returns>
    public IReadOnlyList<string> Complete(string? prefix) => Complete(prefix, visibilityFilter: null);

    /// <summary>
    ///     按给定输入前缀与可选可见性过滤器返回匹配的补全建议列表。
    /// </summary>
    /// <param name="prefix">用户输入前缀（可含或不含前导 <c>/</c>）。</param>
    /// <param name="visibilityFilter">可选附加可见性过滤谓词。</param>
    /// <returns>匹配的补全建议列表（按 OrdinalIgnoreCase 升序）。</returns>
    public IReadOnlyList<string> Complete(string? prefix, Func<SlashCommandDefinition, bool>? visibilityFilter)
    {
        var raw = prefix ?? string.Empty;
        if (TryBuildArgumentCompletions(raw, fullLine: true, visibilityFilter, out var argSuggestions))
        {
            return argSuggestions;
        }

        var normalized = raw.Trim().TrimStart('/');
        var matches = new List<string>();
        foreach (var def in _definitions)
        {
            if (!IsDefinitionVisible(def, visibilityFilter))
            {
                continue;
            }

            if (normalized.Length == 0 || def.Name.StartsWith(normalized, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add("/" + def.Name);
            }
        }

        matches.Sort(StringComparer.OrdinalIgnoreCase);
        return matches;
    }

    /// <summary>
    ///     当输入已包含命令名与空格时，返回当前参数位的原始候选参数列表（不含命令前缀）。
    /// </summary>
    /// <param name="input">当前完整命令行输入。</param>
    /// <returns>按 OrdinalIgnoreCase 升序排列的候选参数列表；不可补全时返回空列表。</returns>
    public IReadOnlyList<string> CompleteArguments(string? input)
    {
        return TryBuildArgumentCompletions(input ?? string.Empty, fullLine: false, visibilityFilter: null, out var results)
            ? results
            : [];
    }

    private bool IsDefinitionVisible(
        SlashCommandDefinition definition,
        Func<SlashCommandDefinition, bool>? visibilityFilter)
    {
        if (definition.IsHidden)
        {
            return false;
        }

        if (DefaultVisibilityFilter is not null && !DefaultVisibilityFilter(definition))
        {
            return false;
        }

        return visibilityFilter is null || visibilityFilter(definition);
    }

    private bool TryBuildArgumentCompletions(
        string raw,
        bool fullLine,
        Func<SlashCommandDefinition, bool>? visibilityFilter,
        out IReadOnlyList<string> suggestions)
    {
        suggestions = [];
        var trimmedStart = raw.TrimStart();
        if (!ContainsWhitespace(trimmedStart))
        {
            return false;
        }

        var trailingSpace = raw.Length > 0 && char.IsWhiteSpace(raw[^1]);
        if (!TryTokenize(trimmedStart, out var tokens, out _) || tokens.Count == 0)
        {
            return false;
        }

        var commandName = tokens[0].TrimStart('/');
        if (commandName.Length == 0 ||
            !_lookup.TryGetValue(commandName, out var definition) ||
            !IsDefinitionVisible(definition, visibilityFilter) ||
            definition.ArgumentCompleter is null)
        {
            return false;
        }

        var precedingCount = trailingSpace ? tokens.Count - 1 : Math.Max(0, tokens.Count - 2);
        var currentArg = trailingSpace || tokens.Count <= 1 ? string.Empty : tokens[^1];
        var precedingArgs = precedingCount == 0 ? [] : SliceArguments(tokens, precedingCount);
        var candidates = definition.ArgumentCompleter(precedingArgs, currentArg);
        if (candidates is null || candidates.Count == 0)
        {
            return true;
        }

        var linePrefix = fullLine ? BuildCommandLinePrefix(tokens[0], precedingArgs) : string.Empty;
        var results = new List<string>(candidates.Count);
        for (var i = 0; i < candidates.Count; i++)
        {
            var item = candidates[i];
            if (string.IsNullOrWhiteSpace(item))
            {
                continue;
            }

            if (currentArg.Length > 0 && !item.StartsWith(currentArg, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            results.Add(fullLine ? linePrefix + FormatCompletionToken(item) : item);
        }

        results.Sort(StringComparer.OrdinalIgnoreCase);
        suggestions = results;
        return true;
    }

    private static string BuildCommandLinePrefix(string commandToken, string[] precedingArgs)
    {
        var sb = new StringBuilder();
        var cmd = commandToken.StartsWith('/') ? commandToken : "/" + commandToken;
        sb.Append(cmd).Append(' ');
        for (var i = 0; i < precedingArgs.Length; i++)
        {
            sb.Append(FormatCompletionToken(precedingArgs[i])).Append(' ');
        }

        return sb.ToString();
    }

    private static bool ContainsWhitespace(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (char.IsWhiteSpace(value[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static string FormatCompletionToken(string token)
    {
        var needsQuoting = token.Length == 0;
        for (var i = 0; !needsQuoting && i < token.Length; i++)
        {
            var ch = token[i];
            if (char.IsWhiteSpace(ch) || ch is '"' or '\'')
            {
                needsQuoting = true;
            }
        }

        if (!needsQuoting)
        {
            return token;
        }

        var sb = new StringBuilder(token.Length + 4);
        sb.Append('"');
        for (var i = 0; i < token.Length; i++)
        {
            var ch = token[i];
            if (ch is '\\' or '"')
            {
                sb.Append('\\');
            }

            sb.Append(ch);
        }

        sb.Append('"');
        return sb.ToString();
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
