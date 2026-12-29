// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     纯托管开发探测脚本词法解析器：支持分号与换行分隔、单双引号参数、转义与注释行。
/// </summary>
public static class GodotDevScriptParser
{
    /// <summary>
    ///     将脚本源码解析为按序编号的命令列表。
    /// </summary>
    /// <param name="script">分号或换行分隔的脚本字符串。</param>
    /// <returns>不可变命令列表；空白脚本返回空列表。</returns>
    public static IReadOnlyList<GodotDevScriptCommand> Parse(string? script)
    {
        if (string.IsNullOrWhiteSpace(script))
        {
            return [];
        }

        var commands = new List<GodotDevScriptCommand>();
        foreach (var statement in SplitStatements(script!))
        {
            var trimmed = statement.Trim();
            if (trimmed.Length == 0 ||
                trimmed[0] == '#' ||
                trimmed.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            var tokens = Tokenize(trimmed);
            if (tokens.Count == 0)
            {
                continue;
            }

            var args = tokens.Count > 1
                ? Array.AsReadOnly(tokens.GetRange(1, tokens.Count - 1).ToArray())
                : (IReadOnlyList<string>)[];
            commands.Add(new GodotDevScriptCommand(commands.Count + 1, trimmed, tokens[0], args));
        }

        return Array.AsReadOnly(commands.ToArray());
    }

    /// <summary>
    ///     解析 <c>wait</c> 命令的时长参数（如 <c>30f</c>、<c>250ms</c> 或裸整数帧数 <c>10</c>）。
    /// </summary>
    /// <param name="token">待解析的时长词元。</param>
    /// <param name="frames">解析得到的等待帧数（非帧模式为 0）。</param>
    /// <param name="milliseconds">解析得到的等待毫秒数（非毫秒模式为 0）。</param>
    /// <returns>格式有效且非负时返回 <see langword="true" />。</returns>
    public static bool TryParseWaitDuration(string? token, out int frames, out int milliseconds)
    {
        frames = 0;
        milliseconds = 0;
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var trimmed = token!.Trim();
        if (trimmed.EndsWith("ms", StringComparison.OrdinalIgnoreCase))
        {
            var number = trimmed[..^2];
            return int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out milliseconds);
        }

        if (trimmed.EndsWith("f", StringComparison.OrdinalIgnoreCase))
        {
            var number = trimmed[..^1];
            return int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out frames);
        }

        return int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out frames);
    }

    private static List<string> SplitStatements(string script)
    {
        // 先按物理行切分并过滤整行注释（# 或 //），再做引号感知的分号切分：
        // 避免注释中的英文撇号（如 "# don't"）误触发跨行引号状态，或注释中的分号（如 "# note; quit"）被误解析为可执行指令。
        var statements = new List<string>();
        foreach (var rawLine in script.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            var trimmedStart = line.TrimStart();
            if (trimmedStart.Length == 0 ||
                trimmedStart[0] == '#' ||
                trimmedStart.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            SplitLineBySemicolon(line, statements);
        }

        return statements;
    }

    private static void SplitLineBySemicolon(string line, List<string> statements)
    {
        // 在单行内以分号拆分为多条语句；单双引号内部保留分号原样，且反斜杠转义（如 \"、\\）原封不动保留给后续词法切分器解转义。
        var current = new StringBuilder();
        var quote = '\0';

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (quote != '\0')
            {
                current.Append(ch);
                if (ch == '\\' && i + 1 < line.Length)
                {
                    current.Append(line[++i]);
                }
                else if (ch == quote)
                {
                    quote = '\0';
                }

                continue;
            }

            if (ch is '"' or '\'')
            {
                quote = ch;
                current.Append(ch);
                continue;
            }

            if (ch == ';')
            {
                FlushStatement(statements, current);
                continue;
            }

            current.Append(ch);
        }

        FlushStatement(statements, current);
    }

    private static void FlushStatement(List<string> statements, StringBuilder buffer)
    {
        if (buffer.Length == 0)
        {
            return;
        }

        statements.Add(buffer.ToString());
        buffer.Clear();
    }

    private static List<string> Tokenize(string statement)
    {
        // 按空白拆分命令动词与参数；单双引号包裹的词元可包含空格与分号，引号内使用反斜杠转义下一个字符（支持空引号 "" 产生空字符串词元）。
        var tokens = new List<string>();
        var current = new StringBuilder();
        var quote = '\0';
        var hasToken = false;

        for (var i = 0; i < statement.Length; i++)
        {
            var ch = statement[i];
            if (quote != '\0')
            {
                if (ch == '\\' && i + 1 < statement.Length)
                {
                    current.Append(statement[++i]);
                    continue;
                }

                if (ch == quote)
                {
                    quote = '\0';
                    continue;
                }

                current.Append(ch);
                continue;
            }

            if (ch is '"' or '\'')
            {
                quote = ch;
                hasToken = true;
                continue;
            }

            if (char.IsWhiteSpace(ch))
            {
                FlushToken(tokens, current, ref hasToken);
                continue;
            }

            current.Append(ch);
            hasToken = true;
        }

        FlushToken(tokens, current, ref hasToken);
        return tokens;
    }

    private static void FlushToken(List<string> tokens, StringBuilder buffer, ref bool hasToken)
    {
        if (!hasToken)
        {
            return;
        }

        tokens.Add(buffer.ToString());
        buffer.Clear();
        hasToken = false;
    }
}
