// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Extensions;
using GFramework.SourceGenerators.Common.Incremental;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators;

/// <summary>
///     承载 project.godot 元数据解析与路径规范化逻辑。
/// </summary>
public sealed partial class GodotProjectMetadataGenerator
{
    private static ProjectMetadataParseResult ParseProjectFile(
        AdditionalText file,
        CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken);
        if (text is null)
        {
            return new ProjectMetadataParseResult(
                file.Path,
                EquatableArray<ProjectAutoLoadEntry>.Empty,
                EquatableArray<string>.Empty,
                EquatableArray<ProjectLayerNameEntry>.Empty,
                EquatableArray<DiagnosticInfo>.Empty,
                DefaultAudioBusLayoutPath: null);
        }

        var state = new ProjectParseState(file.Path);
        foreach (var line in text.Lines)
        {
            state.ProcessLine(line.ToString());
        }

        return state.BuildResult();
    }

    /// <summary>
    ///     逐行解析 <c>project.godot</c> 并累积各节元数据与诊断的状态对象。
    /// </summary>
    /// <param name="filePath"><c>project.godot</c> 文件路径。</param>
    private sealed class ProjectParseState(string filePath)
    {
        private readonly ImmutableArray<ProjectAutoLoadEntry>.Builder _autoLoads =
            ImmutableArray.CreateBuilder<ProjectAutoLoadEntry>();

        private readonly ImmutableArray<string>.Builder _inputActions = ImmutableArray.CreateBuilder<string>();

        private readonly ImmutableArray<ProjectLayerNameEntry>.Builder _layerNames =
            ImmutableArray.CreateBuilder<ProjectLayerNameEntry>();

        private readonly ImmutableArray<DiagnosticInfo>.Builder _diagnostics =
            ImmutableArray.CreateBuilder<DiagnosticInfo>();

        private readonly HashSet<string> _seenAutoLoads = new(StringComparer.Ordinal);
        private readonly HashSet<string> _seenInputActions = new(StringComparer.Ordinal);
        private string _currentSection = string.Empty;
        private string? _defaultAudioBusLayoutPath;
        private ProjectMultilineValueTracker _valueTracker;

        /// <summary>处理单行原始文本，跟踪多行值状态并提取节与键值条目。</summary>
        /// <param name="rawLine">原始行文本。</param>
        public void ProcessLine(string rawLine)
        {
            if (_valueTracker.IsInsideMultilineValue)
            {
                _valueTracker.ConsumeLine(rawLine);
                return;
            }

            var content = rawLine.TrimStart('\uFEFF').Trim();
            if (string.IsNullOrWhiteSpace(content) || content.StartsWith(";", StringComparison.Ordinal))
                return;

            if (TryUpdateSection(content, ref _currentSection))
                return;

            if (!TryParseAssignment(content, out var key, out var value))
                return;

            _valueTracker.ConsumeLine(value);

            if (TryCollectAudioBusLayoutPath(_currentSection, key, value, ref _defaultAudioBusLayoutPath))
                return;

            if (TryCollectAutoLoadEntry(filePath, _currentSection, key, value, _seenAutoLoads, _autoLoads, _diagnostics))
                return;

            if (TryCollectLayerNameEntry(_currentSection, key, value, _layerNames))
                return;

            TryCollectInputAction(_currentSection, key, _seenInputActions, _inputActions, _diagnostics, filePath);
        }

        /// <summary>构建不可变的纯值相等解析结果。</summary>
        /// <returns>聚合后的项目元数据模型。</returns>
        public ProjectMetadataParseResult BuildResult()
        {
            return new ProjectMetadataParseResult(
                filePath,
                new EquatableArray<ProjectAutoLoadEntry>(_autoLoads.ToImmutable()),
                new EquatableArray<string>(_inputActions.ToImmutable()),
                new EquatableArray<ProjectLayerNameEntry>(_layerNames.ToImmutable()),
                new EquatableArray<DiagnosticInfo>(_diagnostics.ToImmutable()),
                _defaultAudioBusLayoutPath);
        }
    }

    private static bool TryCollectAudioBusLayoutPath(
        string currentSection,
        string key,
        string value,
        ref string? defaultAudioBusLayoutPath)
    {
        var isAudioSectionKey =
            (string.Equals(currentSection, "audio", StringComparison.OrdinalIgnoreCase)
             && string.Equals(key, "buses/default_bus_layout", StringComparison.OrdinalIgnoreCase))
            || (string.Equals(currentSection, "audio/buses", StringComparison.OrdinalIgnoreCase)
                && string.Equals(key, "default_bus_layout", StringComparison.OrdinalIgnoreCase));
        if (!isAudioSectionKey)
            return false;

        var unquoted = UnquoteGodotString(value);
        if (!string.IsNullOrWhiteSpace(unquoted))
        {
            defaultAudioBusLayoutPath = unquoted;
        }

        return true;
    }

    private static bool TryCollectLayerNameEntry(
        string currentSection,
        string key,
        string value,
        ImmutableArray<ProjectLayerNameEntry>.Builder layerNames)
    {
        if (!string.Equals(currentSection, "layer_names", StringComparison.OrdinalIgnoreCase))
            return false;

        var slashIndex = key.IndexOf('/');
        if (slashIndex <= 0 || slashIndex + 1 >= key.Length)
            return true;

        var rawDomain = key.Substring(0, slashIndex).Trim();
        var rawLayerKey = key.Substring(slashIndex + 1).Trim();
        if (!TryMapLayerDomain(rawDomain, out var categoryIdentifier) ||
            !rawLayerKey.StartsWith("layer_", StringComparison.OrdinalIgnoreCase) ||
            !int.TryParse(
                rawLayerKey.Substring("layer_".Length),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var layerIndex) ||
            layerIndex is < 1 or > 32)
        {
            return true;
        }

        var unquoted = UnquoteGodotString(value);
        if (!string.IsNullOrWhiteSpace(unquoted))
        {
            layerNames.Add(new ProjectLayerNameEntry(categoryIdentifier, layerIndex, unquoted));
        }

        return true;
    }

    private static bool TryMapLayerDomain(string rawDomain, out string categoryIdentifier)
    {
        categoryIdentifier = rawDomain.ToLowerInvariant() switch
        {
            "2d_physics" => "Physics2D",
            "3d_physics" => "Physics3D",
            "2d_render" => "Render2D",
            "3d_render" => "Render3D",
            "2d_navigation" => "Navigation2D",
            "3d_navigation" => "Navigation3D",
            "avoidance" => "Avoidance",
            _ => string.Empty,
        };
        return categoryIdentifier.Length > 0;
    }

    private static AudioBusLayoutParseResult? ParseAudioBusLayoutFile(
        AdditionalText file,
        CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken);
        if (text is null)
            return null;

        var isAudioBusLayout = false;
        var inResourceSection = false;
        var busesByIndex = new SortedDictionary<int, string> { [0] = "Master" };

        foreach (var line in text.Lines)
        {
            var trimmed = line.ToString().TrimStart('\uFEFF').Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed[0] == ';')
                continue;

            if (trimmed.StartsWith("[gd_resource", StringComparison.Ordinal))
            {
                isAudioBusLayout = trimmed.IndexOf("type=\"AudioBusLayout\"", StringComparison.Ordinal) >= 0;
                if (!isAudioBusLayout)
                    return null;
                continue;
            }

            if (trimmed[0] == '[' && trimmed[trimmed.Length - 1] == ']')
            {
                inResourceSection = string.Equals(trimmed, "[resource]", StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (!isAudioBusLayout || !inResourceSection)
                continue;

            TryRecordAudioBusName(trimmed, busesByIndex);
        }

        if (!isAudioBusLayout)
            return null;

        return new AudioBusLayoutParseResult(
            file.Path,
            new EquatableArray<string>([.. busesByIndex.Values]));
    }

    private static void TryRecordAudioBusName(string line, SortedDictionary<int, string> busesByIndex)
    {
        if (!TryParseAssignment(line, out var key, out var value))
            return;

        if (!key.StartsWith("bus/", StringComparison.Ordinal) ||
            !key.EndsWith("/name", StringComparison.Ordinal))
        {
            return;
        }

        var indexSegment = key.Substring("bus/".Length, key.Length - "bus/".Length - "/name".Length);
        if (!int.TryParse(indexSegment, NumberStyles.None, CultureInfo.InvariantCulture, out var busIndex))
            return;

        var name = UnquoteGodotString(value);
        if (!string.IsNullOrWhiteSpace(name))
        {
            busesByIndex[busIndex] = name;
        }
    }

    private static string UnquoteGodotString(string rawValue)
    {
        var trimmed = rawValue.Trim();
        if (trimmed.StartsWith("&\"", StringComparison.Ordinal))
            trimmed = trimmed.Substring(1);

        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[trimmed.Length - 1] == '"')
            return UnescapeQuotedInner(trimmed.Substring(1, trimmed.Length - 2));

        return trimmed;
    }

    private static string UnquoteProjectKey(string rawKey)
    {
        var trimmed = rawKey.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[trimmed.Length - 1] == '"')
        {
            return UnescapeQuotedInner(trimmed.Substring(1, trimmed.Length - 2));
        }

        return trimmed;
    }

    private static string UnescapeQuotedInner(string inner)
    {
        if (inner.IndexOf('\\') < 0)
            return inner;

        var sb = new StringBuilder(inner.Length);
        for (var i = 0; i < inner.Length; i++)
        {
            if (inner[i] != '\\' || i + 1 >= inner.Length)
            {
                sb.Append(inner[i]);
                continue;
            }

            i++;
            AppendGodotEscape(sb, inner, ref i);
        }

        return sb.ToString();
    }

    private static void AppendGodotEscape(StringBuilder sb, string text, ref int index)
    {
        var escaped = text[index];
        switch (escaped)
        {
            case 'a':
                sb.Append('\a');
                return;
            case 'b':
                sb.Append('\b');
                return;
            case 'f':
                sb.Append('\f');
                return;
            case 'n':
                sb.Append('\n');
                return;
            case 'r':
                sb.Append('\r');
                return;
            case 't':
                sb.Append('\t');
                return;
            case 'v':
                sb.Append('\v');
                return;
            case '"':
            case '\'':
            case '\\':
                sb.Append(escaped);
                return;
            case 'u':
                if (TryConsumeHexEscape(text, ref index, 4, out var utf16Unit))
                {
                    sb.Append((char)utf16Unit);
                    return;
                }

                break;
            case 'U':
                if ((TryConsumeHexEscape(text, ref index, 8, out var utf32CodePoint)
                     || TryConsumeHexEscape(text, ref index, 6, out utf32CodePoint))
                    && utf32CodePoint is >= 0 and <= 0x10FFFF
                    && (utf32CodePoint < 0xD800 || utf32CodePoint > 0xDFFF))
                {
                    sb.Append(char.ConvertFromUtf32(utf32CodePoint));
                    return;
                }

                break;
        }

        sb.Append(escaped);
    }

    private static bool TryConsumeHexEscape(string text, ref int index, int hexLength, out int codePoint)
    {
        codePoint = 0;
        if (index + hexLength >= text.Length)
            return false;

        var hex = text.Substring(index + 1, hexLength);
        if (!int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out codePoint))
            return false;

        index += hexLength;
        return true;
    }

    private static bool TryUpdateSection(string content, ref string currentSection)
    {
        if (content.Length < 3 ||
            !content.StartsWith("[", StringComparison.Ordinal) ||
            !content.EndsWith("]", StringComparison.Ordinal))
        {
            return false;
        }

        var inner = content.Substring(1, content.Length - 2).Trim();
        if (inner.Length == 0 || (!char.IsLetter(inner[0]) && inner[0] != '_'))
        {
            return false;
        }

        currentSection = inner;
        return true;
    }

    private static bool TryCollectAutoLoadEntry(
        string filePath,
        string currentSection,
        string key,
        string value,
        ISet<string> seenAutoLoads,
        ImmutableArray<ProjectAutoLoadEntry>.Builder autoLoads,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics)
    {
        if (!string.Equals(currentSection, "autoload", StringComparison.OrdinalIgnoreCase))
            return false;

        var normalizedKey = UnquoteProjectKey(key);
        if (string.IsNullOrWhiteSpace(normalizedKey))
            return true;

        if (!seenAutoLoads.Add(normalizedKey))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                GodotProjectDiagnostics.DuplicateAutoLoadEntry,
                CreateFileLocationInfo(filePath),
                normalizedKey));
            return true;
        }

        autoLoads.Add(new ProjectAutoLoadEntry(
            normalizedKey,
            NormalizeProjectPath(value)));
        return true;
    }

    private static void TryCollectInputAction(
        string currentSection,
        string key,
        ISet<string> seenInputActions,
        ImmutableArray<string>.Builder inputActions,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        string filePath)
    {
        if (!string.Equals(currentSection, "input", StringComparison.OrdinalIgnoreCase))
            return;

        var normalizedKey = UnquoteProjectKey(key);
        if (string.IsNullOrWhiteSpace(normalizedKey))
            return;

        if (!seenInputActions.Add(normalizedKey))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                GodotProjectDiagnostics.DuplicateInputActionEntry,
                CreateFileLocationInfo(filePath),
                normalizedKey));
            return;
        }

        inputActions.Add(normalizedKey);
    }

    private static string NormalizeProjectPath(string rawValue)
    {
        var trimmed = rawValue.Trim();

        if (trimmed.Length >= 2 &&
            trimmed[0] == '"' &&
            trimmed[trimmed.Length - 1] == '"')
        {
            trimmed = trimmed.Substring(1, trimmed.Length - 2);
        }

        return trimmed.TrimStart('*');
    }

    private static string NormalizeResourceSuffix(string path)
    {
        var normalized = path.Replace('\\', '/').Trim();
        if (normalized.StartsWith("res://", StringComparison.OrdinalIgnoreCase))
            normalized = normalized.Substring("res://".Length);
        return normalized.TrimStart('/');
    }

    private static bool TryParseAssignment(
        string line,
        out string key,
        out string value)
    {
        key = string.Empty;
        value = string.Empty;

        var separatorIndex = FindAssignmentSeparator(line);
        if (separatorIndex <= 0)
            return false;

        key = line.Substring(0, separatorIndex).Trim();
        if (string.IsNullOrWhiteSpace(key))
            return false;

        value = line.Substring(separatorIndex + 1).Trim();
        return true;
    }

    private static int FindAssignmentSeparator(string line)
    {
        var inQuote = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '\\' && inQuote && i + 1 < line.Length)
            {
                i++;
                continue;
            }

            if (ch == '"')
            {
                inQuote = !inQuote;
                continue;
            }

            if (ch == '=' && !inQuote)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    ///     跟踪 <c>project.godot</c> 多行集合与字符串定界符嵌套深度，防止值内部以 <c>[...]</c> 起止的行误改当前节。
    /// </summary>
    private struct ProjectMultilineValueTracker
    {
        private int _bracketDepth;
        private int _braceDepth;
        private int _parenDepth;
        private bool _inString;

        /// <summary>获取当前是否正处于未闭合的多行值内部。</summary>
        public readonly bool IsInsideMultilineValue =>
            _bracketDepth > 0 || _braceDepth > 0 || _parenDepth > 0 || _inString;

        /// <summary>扫描文本片段并更新字符串、方括号、花括号与圆括号嵌套状态。</summary>
        /// <param name="segment">待扫描的文本片段。</param>
        public void ConsumeLine(string segment)
        {
            for (var i = 0; i < segment.Length; i++)
            {
                var ch = segment[i];
                if (_inString)
                {
                    if (ch == '\\' && i + 1 < segment.Length)
                    {
                        i++;
                        continue;
                    }

                    if (ch == '"')
                    {
                        _inString = false;
                    }

                    continue;
                }

                if (ch == ';')
                {
                    break;
                }

                if (ch == '"')
                {
                    _inString = true;
                }
                else if (ch == '[')
                {
                    _bracketDepth++;
                }
                else if (ch == ']' && _bracketDepth > 0)
                {
                    _bracketDepth--;
                }
                else if (ch == '{')
                {
                    _braceDepth++;
                }
                else if (ch == '}' && _braceDepth > 0)
                {
                    _braceDepth--;
                }
                else if (ch == '(')
                {
                    _parenDepth++;
                }
                else if (ch == ')' && _parenDepth > 0)
                {
                    _parenDepth--;
                }
            }
        }
    }
}
