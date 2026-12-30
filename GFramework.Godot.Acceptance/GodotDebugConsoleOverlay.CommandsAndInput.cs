// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using GFramework.Gameplay.Common.Commands;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     <see cref="GodotDebugConsoleOverlay" /> 的手柄切换、前缀补全与内置 <c>/help</c>、<c>/clear</c> 命令辅助实现。
/// </summary>
public partial class GodotDebugConsoleOverlay
{
    /// <summary>
    ///     判定手柄按键事件是否命中控制台切换单键或双键组合（纯托管可测试辅助）。
    /// </summary>
    /// <param name="pressedButton">本次刚按下的手柄按键。</param>
    /// <param name="primaryButton">配置的主切换按键。</param>
    /// <param name="secondaryButton">配置的辅助组合按键；设为 <see cref="JoyButton.Invalid" /> 表示单键触发。</param>
    /// <param name="isButtonHeld">查询指定手柄按键当前是否处于按住状态的委托。</param>
    /// <returns>命中切换组合时返回 <see langword="true" />。</returns>
    public static bool IsGamepadToggleChordTriggered(
        JoyButton pressedButton,
        JoyButton primaryButton,
        JoyButton secondaryButton,
        Func<JoyButton, bool> isButtonHeld)
    {
        ArgumentNullException.ThrowIfNull(isButtonHeld);
        if (pressedButton == JoyButton.Invalid || primaryButton == JoyButton.Invalid)
        {
            return false;
        }

        if (secondaryButton == JoyButton.Invalid || secondaryButton == primaryButton)
        {
            return pressedButton == primaryButton;
        }

        if (pressedButton == primaryButton)
        {
            return isButtonHeld(secondaryButton);
        }

        if (pressedButton == secondaryButton)
        {
            return isButtonHeld(primaryButton);
        }

        return false;
    }

    /// <summary>
    ///     判定控制台打开时是否应在 <c>_Input</c> 阶段直接消费鼠标按钮事件（纯托管可测试辅助）。
    /// </summary>
    /// <param name="pressed">按钮是否处于按下状态。</param>
    /// <param name="isInsideConsolePanel">鼠标位置是否位于控制台面板内部。</param>
    /// <returns>应由控制台在 <c>_Input</c> 阶段直接消费返回 <see langword="true" />。</returns>
    internal static bool ShouldConsumeOpenMouseButton(bool pressed, bool isInsideConsolePanel)
    {
        return pressed && !isInsideConsolePanel;
    }

    /// <summary>
    ///     在保留用户输入命令前缀（包括前导 <c>/</c> 与已输入的命令及前序参数）的前提下应用补全建议（纯托管可测试辅助）。
    /// </summary>
    /// <param name="currentInput">当前输入框中的原始文本。</param>
    /// <param name="suggestion">选中的补全建议项。</param>
    /// <returns>应用补全后的完整命令行文本。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="suggestion" /> 为 <see langword="null" /> 时抛出。</exception>
    public static string ApplySuggestionText(string? currentInput, GodotDebugConsoleSuggestion suggestion)
    {
        ArgumentNullException.ThrowIfNull(suggestion);
        var current = currentInput ?? string.Empty;
        var insert = suggestion.InsertText ?? string.Empty;
        if (insert.Length == 0)
        {
            return current;
        }

        var suffix = suggestion.AppendSpaceOnAccept && !insert.EndsWith(' ') ? " " : string.Empty;
        var trimmedCurrent = current.TrimStart();
        if (trimmedCurrent.Length == 0)
        {
            return insert + suffix;
        }

        var lastWhitespaceIndex = FindLastWhitespaceIndex(current);
        if (lastWhitespaceIndex < 0 || lastWhitespaceIndex < current.Length - trimmedCurrent.Length)
        {
            // 当前仍处于首词元（命令名）补全阶段：若用户输入了前导 '/' 而建议文本未带 '/'，则保留前导 '/'。
            var leadingSpaces = current[..(current.Length - trimmedCurrent.Length)];
            var preserveSlash = trimmedCurrent.StartsWith('/') && !insert.StartsWith('/');
            return preserveSlash
                ? leadingSpaces + "/" + insert + suffix
                : leadingSpaces + insert + suffix;
        }

        var prefix = current[..(lastWhitespaceIndex + 1)];
        var trimmedPrefix = prefix.TrimStart();
        if (IsFullLineReplacement(trimmedCurrent, trimmedPrefix, insert))
        {
            return insert + suffix;
        }

        return prefix + insert + suffix;
    }

    /// <summary>
    ///     生成内置 <c>/help</c> 命令的帮助文本，自动合并内置命令与 <paramref name="registry" /> 中可见命令（纯托管可测试辅助）。
    /// </summary>
    /// <param name="registry">可选斜杠命令注册表。</param>
    /// <param name="visibilityFilter">可选命令可见性过滤谓词。</param>
    /// <param name="topic">可选查询的特定命令名（为空时列出全部可见命令）。</param>
    /// <returns>格式化后的帮助文本。</returns>
    public static string FormatBuiltInHelpText(
        SlashCommandRegistry? registry,
        Func<SlashCommandDefinition, bool>? visibilityFilter = null,
        string? topic = null)
    {
        var normalizedTopic = topic?.Trim().TrimStart('/') ?? string.Empty;
        var visibleDefs = registry is not null
            ? registry.GetVisibleDefinitions(visibilityFilter)
            : [];

        if (normalizedTopic.Length > 0)
        {
            return FormatSingleCommandHelp(normalizedTopic, visibleDefs);
        }

        var sb = new StringBuilder(256);
        sb.AppendLine("Available commands:");
        var hasCustomHelp = HasCommandNamed(visibleDefs, "help");
        var hasCustomClear = HasCommandNamed(visibleDefs, "clear");
        if (!hasCustomHelp)
        {
            sb.AppendLine("  /help [command]  —  Show available commands or details for one command.");
        }

        if (!hasCustomClear)
        {
            sb.AppendLine("  /clear  —  Clear the console output buffer.");
        }

        for (var i = 0; i < visibleDefs.Count; i++)
        {
            AppendCommandHelpLine(sb, visibleDefs[i]);
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>
    ///     构建默认补全列表：合并 <see cref="SlashCommandRegistry.Complete(string?, Func{SlashCommandDefinition, bool}?)" />
    ///     结果与内置 <c>/help</c>、<c>/clear</c> 命令（纯托管可测试辅助）。
    /// </summary>
    /// <param name="rawInput">用户输入前缀。</param>
    /// <param name="registry">可选斜杠命令注册表。</param>
    /// <param name="visibilityFilter">可选命令可见性过滤器。</param>
    /// <param name="includeBuiltIns">是否包含内置 <c>/help</c> 与 <c>/clear</c> 建议。</param>
    /// <returns>合并去重后的补全建议列表。</returns>
    internal static IReadOnlyList<GodotDebugConsoleSuggestion> BuildDefaultSuggestions(
        string rawInput,
        SlashCommandRegistry? registry,
        Func<SlashCommandDefinition, bool>? visibilityFilter,
        bool includeBuiltIns)
    {
        var matches = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (registry is not null)
        {
            var registryMatches = registry.Complete(rawInput, visibilityFilter);
            for (var i = 0; i < registryMatches.Count; i++)
            {
                if (seen.Add(registryMatches[i]))
                {
                    matches.Add(registryMatches[i]);
                }
            }
        }

        if (includeBuiltIns && !ContainsInnerWhitespace(rawInput))
        {
            var normalized = (rawInput ?? string.Empty).Trim().TrimStart('/');
            TryAddBuiltInCompletion(matches, seen, "help", normalized);
            TryAddBuiltInCompletion(matches, seen, "clear", normalized);
        }

        matches.Sort(StringComparer.OrdinalIgnoreCase);
        var result = new List<GodotDebugConsoleSuggestion>(matches.Count);
        for (var i = 0; i < matches.Count; i++)
        {
            result.Add(new GodotDebugConsoleSuggestion(matches[i], AppendSpaceOnAccept: true));
        }

        return result;
    }

    /// <summary>
    ///     解析输入文本是否命中内置 <c>/help</c> 或 <c>/clear</c> 命令（纯托管可测试辅助）。
    /// </summary>
    /// <param name="trimmedInput">已裁剪首尾空白的命令行输入。</param>
    /// <param name="commandName">命中时输出规范化命令名（<c>"help"</c> 或 <c>"clear"</c>）。</param>
    /// <param name="argument">命中时输出可选参数文本。</param>
    /// <returns>匹配内置命令时返回 <see langword="true" />。</returns>
    internal static bool TryParseBuiltInCommand(string trimmedInput, out string commandName, out string? argument)
    {
        commandName = string.Empty;
        argument = null;
        if (string.IsNullOrWhiteSpace(trimmedInput))
        {
            return false;
        }

        var normalized = trimmedInput.TrimStart('/');
        var firstSpace = -1;
        for (var i = 0; i < normalized.Length; i++)
        {
            if (char.IsWhiteSpace(normalized[i]))
            {
                firstSpace = i;
                break;
            }
        }

        var head = firstSpace < 0 ? normalized : normalized[..firstSpace];
        var tail = firstSpace < 0 ? null : normalized[(firstSpace + 1)..].Trim();
        if (string.Equals(head, "clear", StringComparison.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrEmpty(tail))
            {
                return false;
            }

            commandName = "clear";
            return true;
        }

        if (string.Equals(head, "help", StringComparison.OrdinalIgnoreCase))
        {
            commandName = "help";
            argument = string.IsNullOrEmpty(tail) ? null : tail;
            return true;
        }

        return false;
    }

    private bool TryExecuteBuiltInCommand(string trimmed, out SlashCommandResult result)
    {
        result = default!;
        if (!TryParseBuiltInCommand(trimmed, out var commandName, out var argument))
        {
            return false;
        }

        if (string.Equals(commandName, "clear", StringComparison.Ordinal))
        {
            if (RegistryHasCommand(_options.Registry, "clear"))
            {
                return false;
            }

            ClearOutput();
            result = SlashCommandResult.Ok(string.Empty);
            return true;
        }

        if (string.Equals(commandName, "help", StringComparison.Ordinal))
        {
            if (RegistryHasCommand(_options.Registry, "help"))
            {
                return false;
            }

            result = SlashCommandResult.Ok(
                FormatBuiltInHelpText(_options.Registry, _options.CommandVisibilityFilter, argument));
            return true;
        }

        return false;
    }

    private static bool RegistryHasCommand(SlashCommandRegistry? registry, string commandName)
    {
        if (registry is null)
        {
            return false;
        }

        var defs = registry.Definitions;
        for (var i = 0; i < defs.Count; i++)
        {
            if (string.Equals(defs[i].Name, commandName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            foreach (var alias in defs[i].Aliases)
            {
                var normalizedAlias = alias?.Trim().TrimStart('/') ?? string.Empty;
                if (string.Equals(normalizedAlias, commandName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string FormatSingleCommandHelp(string topic, IReadOnlyList<SlashCommandDefinition> visibleDefs)
    {
        for (var i = 0; i < visibleDefs.Count; i++)
        {
            var def = visibleDefs[i];
            if (string.Equals(def.Name, topic, StringComparison.OrdinalIgnoreCase) || HasAlias(def, topic))
            {
                var sb = new StringBuilder(128);
                AppendCommandHelpLine(sb, def);
                return sb.ToString().TrimEnd();
            }
        }

        if (string.Equals(topic, "help", StringComparison.OrdinalIgnoreCase))
        {
            return "  /help [command]  —  Show available commands or details for one command.";
        }

        if (string.Equals(topic, "clear", StringComparison.OrdinalIgnoreCase))
        {
            return "  /clear  —  Clear the console output buffer.";
        }

        return $"Unknown command '/{topic}'. Type /help to list available commands.";
    }

    private static void AppendCommandHelpLine(StringBuilder sb, SlashCommandDefinition def)
    {
        var signature = string.IsNullOrWhiteSpace(def.Usage) ? "/" + def.Name : def.Usage;
        sb.Append("  ").Append(signature);
        if (!string.IsNullOrWhiteSpace(def.Description))
        {
            sb.Append("  —  ").Append(def.Description);
        }

        sb.AppendLine();
    }

    private static bool HasCommandNamed(IReadOnlyList<SlashCommandDefinition> defs, string name)
    {
        for (var i = 0; i < defs.Count; i++)
        {
            if (string.Equals(defs[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAlias(SlashCommandDefinition def, string topic)
    {
        foreach (var alias in def.Aliases)
        {
            var normalized = alias?.Trim().TrimStart('/') ?? string.Empty;
            if (string.Equals(normalized, topic, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static void TryAddBuiltInCompletion(
        List<string> matches,
        HashSet<string> seen,
        string name,
        string normalizedPrefix)
    {
        if (normalizedPrefix.Length == 0 || name.StartsWith(normalizedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var entry = "/" + name;
            if (seen.Add(entry))
            {
                matches.Add(entry);
            }
        }
    }

    private static bool ContainsInnerWhitespace(string? rawInput)
    {
        var trimmedStart = (rawInput ?? string.Empty).TrimStart();
        for (var i = 0; i < trimmedStart.Length; i++)
        {
            if (char.IsWhiteSpace(trimmedStart[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static int FindLastWhitespaceIndex(string text)
    {
        for (var i = text.Length - 1; i >= 0; i--)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool IsFullLineReplacement(string trimmedCurrent, string trimmedPrefix, string insert)
    {
        if (insert.StartsWith(trimmedPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (insert.StartsWith('/') && !trimmedCurrent.StartsWith('/'))
        {
            var withSlash = "/" + trimmedPrefix;
            if (insert.StartsWith(withSlash, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
