// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace GFramework.Testing.Contracts;

/// <summary>
///     测试框架无关的纯 C# 反射、NativeAOT 与程序集边界静态源码扫描契约断言工具。
///     用于在单元测试或集成测试中以一行代码守卫 <see langword="dynamic" />、运行时 <c>System.Reflection</c> 危险调用、
///     缺少 <c>JsonTypeInfo</c>/<c>JsonSerializerContext</c> 的 <c>JsonSerializer.*</c> 调用及受限命名空间引用（如纯领域层禁止 <c>using Godot</c>）。
/// </summary>
public static partial class ReflectionGateContractAssert
{
    /// <summary>
    ///     扫描指定根目录下的全部 C# 源文件并断言不存在任何未豁免的契约违规；若存在违规则抛出携带完整明细的
    ///     <see cref="ReflectionGateViolationException" />。
    /// </summary>
    /// <param name="rootDirectory">要扫描的源码根目录绝对或相对路径。</param>
    /// <param name="options">可选扫描规则与白名单配置；为空时采用纯领域层默认配置。</param>
    /// <exception cref="ArgumentException"><paramref name="rootDirectory" /> 为空或空白时抛出。</exception>
    /// <exception cref="DirectoryNotFoundException"><paramref name="rootDirectory" /> 不存在时抛出。</exception>
    /// <exception cref="ReflectionGateViolationException">检测到至少一条未豁免违规时抛出。</exception>
    public static void AssertNoViolations(string rootDirectory, ReflectionGateOptions? options = null)
    {
        var report = Evaluate(rootDirectory, options);
        if (!report.Passed)
        {
            throw new ReflectionGateViolationException(report);
        }
    }

    /// <summary>
    ///     对内存中的源文件集合执行契约扫描并断言零违规（适合纯内存单元测试场景）。
    /// </summary>
    /// <param name="sources">键为相对路径、值为 C# 源码文本的序列。</param>
    /// <param name="options">可选扫描规则与白名单配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="sources" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ReflectionGateViolationException">检测到至少一条未豁免违规时抛出。</exception>
    public static void AssertNoViolations(
        IEnumerable<KeyValuePair<string, string>> sources,
        ReflectionGateOptions? options = null)
    {
        var report = EvaluateSources(sources, options);
        if (!report.Passed)
        {
            throw new ReflectionGateViolationException(report);
        }
    }

    /// <summary>
    ///     断言目标程序集的编译期引用列表中不包含任何以 <paramref name="forbiddenAssemblyPrefixes" /> 开头的程序集。
    /// </summary>
    /// <param name="assembly">待检查的目标程序集。</param>
    /// <param name="forbiddenAssemblyPrefixes">禁止引用的程序集名称前缀列表（不区分大小写）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="assembly" /> 或 <paramref name="forbiddenAssemblyPrefixes" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ReflectionGateViolationException">发现禁止的程序集引用时抛出。</exception>
    [RequiresUnreferencedCode("Inspects assembly references via Assembly.GetReferencedAssemblies; use static source scanning APIs in trimmed AOT binaries.")]
    public static void AssertAssemblyDoesNotReference(
        Assembly assembly,
        IEnumerable<string> forbiddenAssemblyPrefixes)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(forbiddenAssemblyPrefixes);

        var prefixes = NormalizeNonEmptyList(forbiddenAssemblyPrefixes);
        var referenced = assembly.GetReferencedAssemblies();
        var forbidden = new List<string>();

        for (var i = 0; i < referenced.Length; i++)
        {
            var name = referenced[i].Name;
            if (string.IsNullOrEmpty(name))
            {
                continue;
            }

            for (var p = 0; p < prefixes.Count; p++)
            {
                if (name.StartsWith(prefixes[p], StringComparison.OrdinalIgnoreCase))
                {
                    forbidden.Add(name);
                    break;
                }
            }
        }

        if (forbidden.Count > 0)
        {
            forbidden.Sort(StringComparer.Ordinal);
            var assemblyName = assembly.GetName().Name ?? "(unnamed)";
            throw new ReflectionGateViolationException(
                $"Assembly '{assemblyName}' references forbidden assemblies: {string.Join(", ", forbidden)}.");
        }
    }

    /// <summary>
    ///     递归扫描 <paramref name="rootDirectory" /> 下的全部 <c>.cs</c> 文件并返回结构化契约扫描报告。
    /// </summary>
    /// <param name="rootDirectory">要扫描的源码根目录路径。</param>
    /// <param name="options">可选扫描规则与白名单配置。</param>
    /// <returns>包含扫描计数与有序违规列表的 <see cref="ReflectionGateReport" />。</returns>
    /// <exception cref="ArgumentException"><paramref name="rootDirectory" /> 为空或空白时抛出。</exception>
    /// <exception cref="DirectoryNotFoundException"><paramref name="rootDirectory" /> 不存在时抛出。</exception>
    public static ReflectionGateReport Evaluate(string rootDirectory, ReflectionGateOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        var fullRoot = Path.GetFullPath(rootDirectory);
        if (!Directory.Exists(fullRoot))
        {
            throw new DirectoryNotFoundException($"Source directory not found: '{fullRoot}'.");
        }

        var resolvedOptions = options ?? new ReflectionGateOptions();
        var excludedDirs = BuildCaseInsensitiveSet(resolvedOptions.ExcludedDirectoryNames);
        var files = new List<(string RelativePath, string FullPath)>();
        CollectSourceFiles(fullRoot, fullRoot, excludedDirs, files);
        files.Sort(static (left, right) => StringComparer.Ordinal.Compare(left.RelativePath, right.RelativePath));

        var entries = new List<KeyValuePair<string, string>>(files.Count);
        for (var i = 0; i < files.Count; i++)
        {
            var (relativePath, fullPath) = files[i];
            entries.Add(new KeyValuePair<string, string>(relativePath, File.ReadAllText(fullPath, Encoding.UTF8)));
        }

        return EvaluateCore(fullRoot, entries, resolvedOptions);
    }

    /// <summary>
    ///     对单份内存 C# 源码执行静态契约检查并返回结构化报告。
    /// </summary>
    /// <param name="relativePath">用于诊断输出与白名单匹配的相对路径。</param>
    /// <param name="sourceText">完整 C# 源码文本。</param>
    /// <param name="options">可选扫描规则与白名单配置。</param>
    /// <returns>包含全部违规记录的扫描报告。</returns>
    public static ReflectionGateReport EvaluateSource(
        string relativePath,
        string sourceText,
        ReflectionGateOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentNullException.ThrowIfNull(sourceText);
        return EvaluateSources([new KeyValuePair<string, string>(relativePath, sourceText)], options);
    }

    /// <summary>
    ///     对多份内存 C# 源码执行静态契约检查并返回确定性排序的结构化报告。
    /// </summary>
    /// <param name="sources">键为相对路径、值为源码文本的集合。</param>
    /// <param name="options">可选扫描规则与白名单配置。</param>
    /// <returns>包含扫描计数与有序违规列表的 <see cref="ReflectionGateReport" />。</returns>
    public static ReflectionGateReport EvaluateSources(
        IEnumerable<KeyValuePair<string, string>> sources,
        ReflectionGateOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(sources);
        var entries = new List<KeyValuePair<string, string>>(sources);
        return EvaluateCore("<in-memory>", entries, options ?? new ReflectionGateOptions());
    }

    private static ReflectionGateReport EvaluateCore(
        string rootLabel,
        List<KeyValuePair<string, string>> entries,
        ReflectionGateOptions options)
    {
        var allowedFiles = BuildNormalizedPathSet(options.AllowedRelativeFiles);
        var allowedPrefixes = BuildNormalizedPrefixList(options.AllowedPathPrefixes);
        var forbiddenPrefixes = NormalizeNonEmptyList(options.ForbiddenNamespacePrefixes);
        var jsonMarkers = NormalizeNonEmptyList(options.AllowedJsonMetadataMarkers);
        var violations = new List<ReflectionGateViolation>();
        var scannedCount = 0;
        var skippedCount = 0;

        for (var i = 0; i < entries.Count; i++)
        {
            var relativePath = NormalizeRelativePath(entries[i].Key);
            if (ShouldSkipFile(relativePath, options, allowedFiles, allowedPrefixes))
            {
                skippedCount++;
                continue;
            }

            scannedCount++;
            ScanSingleSource(relativePath, entries[i].Value ?? string.Empty, options, forbiddenPrefixes, jsonMarkers, violations);
        }

        violations.Sort(CompareViolations);
        return new ReflectionGateReport(rootLabel, scannedCount, skippedCount, violations.AsReadOnly());
    }

    private static void ScanSingleSource(
        string relativePath,
        string sourceText,
        ReflectionGateOptions options,
        List<string> forbiddenPrefixes,
        List<string> jsonMarkers,
        List<ReflectionGateViolation> violations)
    {
        var masked = MaskCommentsAndLiterals(sourceText);

        if (options.ForbidDynamic)
        {
            ScanDynamicKeyword(relativePath, masked, options, violations);
        }

        if (options.ForbidRuntimeReflection)
        {
            ScanRuntimeReflection(relativePath, masked, options, violations);
        }

        if (options.ForbidReflectionJsonSerializer)
        {
            ScanReflectionJsonSerializer(relativePath, masked, options, jsonMarkers, violations);
        }

        for (var i = 0; i < forbiddenPrefixes.Count; i++)
        {
            ScanForbiddenNamespace(relativePath, masked, forbiddenPrefixes[i], options, violations);
        }
    }

    private static void ScanDynamicKeyword(
        string relativePath,
        string masked,
        ReflectionGateOptions options,
        List<ReflectionGateViolation> violations)
    {
        foreach (Match match in DynamicKeywordRegex.Matches(masked))
        {
            TryAddViolation(
                violations,
                options,
                ReflectionGateOptions.DynamicRuleId,
                relativePath,
                GetLineNumber(masked, match.Index),
                match.Value,
                "Avoid 'dynamic' in AOT-compatible code; use strongly typed contracts or generics.");
        }
    }

    private static void ScanRuntimeReflection(
        string relativePath,
        string masked,
        ReflectionGateOptions options,
        List<ReflectionGateViolation> violations)
    {
        foreach (Match match in SystemReflectionNamespaceRegex.Matches(masked))
        {
            TryAddViolation(
                violations,
                options,
                ReflectionGateOptions.RuntimeReflectionRuleId,
                relativePath,
                GetLineNumber(masked, match.Index),
                match.Value.Trim(),
                "Avoid runtime System.Reflection usage in AOT-compatible code; prefer source generation or explicit registrations.");
        }

        foreach (Match match in DangerousReflectionCallRegex.Matches(masked))
        {
            TryAddViolation(
                violations,
                options,
                ReflectionGateOptions.RuntimeReflectionRuleId,
                relativePath,
                GetLineNumber(masked, match.Index),
                match.Value.Trim(),
                "Avoid runtime reflection API calls that break NativeAOT/trimming; use explicit factories or source-generated metadata.");
        }
    }

    private static void ScanReflectionJsonSerializer(
        string relativePath,
        string masked,
        ReflectionGateOptions options,
        List<string> jsonMarkers,
        List<ReflectionGateViolation> violations)
    {
        foreach (Match match in JsonSerializerCallRegex.Matches(masked))
        {
            if (!TryFindInvocationOpenParen(masked, match.Index + match.Length, out var openParenIndex))
            {
                continue;
            }

            var argsSlice = ExtractBalancedParenthesisContent(masked, openParenIndex);
            var arguments = SplitTopLevelArguments(argsSlice);
            if (HasExplicitJsonMetadataArgument(arguments, jsonMarkers))
            {
                continue;
            }

            var matchedCall = masked.Substring(match.Index, openParenIndex - match.Index + 1).Trim();
            TryAddViolation(
                violations,
                options,
                ReflectionGateOptions.ReflectionJsonRuleId,
                relativePath,
                GetLineNumber(masked, match.Index),
                matchedCall,
                "Pass a source-generated JsonTypeInfo<T> or JsonSerializerContext to JsonSerializer calls to avoid reflection fallback.");
        }
    }

    private static bool TryFindInvocationOpenParen(string text, int afterMethodName, out int openParenIndex)
    {
        var pos = SkipWhitespace(text, afterMethodName);
        if (pos < text.Length && text[pos] == '<')
        {
            var angleDepth = 0;
            while (pos < text.Length)
            {
                var ch = text[pos++];
                if (ch == '<')
                {
                    angleDepth++;
                }
                else if (ch == '>')
                {
                    angleDepth--;
                    if (angleDepth == 0)
                    {
                        break;
                    }
                }
                else if (ch == ';')
                {
                    openParenIndex = -1;
                    return false;
                }
            }

            if (angleDepth != 0)
            {
                openParenIndex = -1;
                return false;
            }

            pos = SkipWhitespace(text, pos);
        }

        if (pos < text.Length && text[pos] == '(')
        {
            openParenIndex = pos;
            return true;
        }

        openParenIndex = -1;
        return false;
    }

    private static void ScanForbiddenNamespace(
        string relativePath,
        string masked,
        string prefix,
        ReflectionGateOptions options,
        List<ReflectionGateViolation> violations)
    {
        var searchIndex = 0;
        while (searchIndex < masked.Length)
        {
            var index = masked.IndexOf(prefix, searchIndex, StringComparison.Ordinal);
            if (index < 0)
            {
                break;
            }

            searchIndex = index + prefix.Length;
            if (!IsValidNamespaceStart(masked, index))
            {
                continue;
            }

            var endIndex = index + prefix.Length;
            var isQualifiedUsage = endIndex < masked.Length && masked[endIndex] == '.';
            var isUsingDirective = IsExactUsingNamespaceDirective(masked, index, endIndex);
            if (!isQualifiedUsage && !isUsingDirective)
            {
                continue;
            }

            TryAddViolation(
                violations,
                options,
                ReflectionGateOptions.ForbiddenNamespaceRuleId,
                relativePath,
                GetLineNumber(masked, index),
                isQualifiedUsage ? prefix + "." : prefix,
                $"Forbidden namespace reference '{prefix}' violates layer isolation boundary.");
        }
    }

    private static bool IsValidNamespaceStart(string text, int index)
    {
        if (index == 0)
        {
            return true;
        }

        var prev = text[index - 1];
        return !IsIdentifierChar(prev) && prev != '.';
    }

    private static bool IsExactUsingNamespaceDirective(string text, int startIndex, int endIndex)
    {
        var after = SkipWhitespace(text, endIndex);
        if (after >= text.Length || text[after] != ';')
        {
            return false;
        }

        var lineStart = text.LastIndexOf('\n', Math.Max(0, startIndex - 1)) + 1;
        var statementPrefix = text.AsSpan(lineStart, startIndex - lineStart).Trim();
        return statementPrefix is "using" or "global using" or "using static" or "global using static" ||
               statementPrefix.StartsWith("using ", StringComparison.Ordinal) ||
               statementPrefix.StartsWith("global using ", StringComparison.Ordinal);
    }

    private static bool HasExplicitJsonMetadataArgument(List<string> arguments, List<string> jsonMarkers)
    {
        if (arguments.Count < 2)
        {
            return false;
        }

        for (var i = 1; i < arguments.Count; i++)
        {
            var arg = arguments[i];
            if (arg.StartsWith("jsonTypeInfo:", StringComparison.OrdinalIgnoreCase) ||
                arg.StartsWith("context:", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (arg.Contains("JsonSerializerOptions", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            for (var m = 0; m < jsonMarkers.Count; m++)
            {
                if (arg.Contains(jsonMarkers[m], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void TryAddViolation(
        List<ReflectionGateViolation> violations,
        ReflectionGateOptions options,
        string ruleId,
        string relativePath,
        int lineNumber,
        string matchedText,
        string message)
    {
        if (options.IsExempt is not null && options.IsExempt(relativePath, ruleId))
        {
            return;
        }

        violations.Add(new ReflectionGateViolation(ruleId, relativePath, lineNumber, matchedText, message));
    }

    private static int CompareViolations(ReflectionGateViolation left, ReflectionGateViolation right)
    {
        var pathCompare = StringComparer.Ordinal.Compare(left.RelativePath, right.RelativePath);
        if (pathCompare != 0)
        {
            return pathCompare;
        }

        var lineCompare = left.LineNumber.CompareTo(right.LineNumber);
        if (lineCompare != 0)
        {
            return lineCompare;
        }

        return StringComparer.Ordinal.Compare(left.RuleId, right.RuleId);
    }

    [GeneratedRegex(
        @"(?<![.@])\bdynamic\b(?!\s*:)",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex DynamicKeywordRegex
    {
        get;
    }

    [GeneratedRegex(
        @"\bSystem\.Reflection(?:\.[A-Za-z0-9_]+)?\b",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex SystemReflectionNamespaceRegex
    {
        get;
    }

    [GeneratedRegex(
        @"\b(?:Activator\.CreateInstance|Type\.GetType|RuntimeHelpers\.RunClassConstructor|Assembly\.(?:Load(?:From|File|WithPartialName)?|Get(?:Executing|Calling|Entry)Assembly))\s*(?:<[^<>()]+>)?\s*\(|(?:typeof\s*\([^)]+\)|\.GetType\s*\(\s*\))\s*\.Get(?:Property|Field|Event)\s*\(|\.(?:MakeGenericType|MakeGenericMethod|GetMethod|GetMethods|GetProperties|GetFields|GetConstructor|GetConstructors|GetMembers|GetCustomAttribute|GetCustomAttributes|InvokeMember)\s*(?:<[^<>()]+>)?\s*\(|\b(?:DynamicMethod|ILGenerator|AssemblyBuilder)\b",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex DangerousReflectionCallRegex
    {
        get;
    }

    [GeneratedRegex(
        @"\bJsonSerializer\.(?:Serialize(?:Async|ToUtf8Bytes|ToNode|ToDocument|ToElement)?|Deserialize(?:Async|AsyncEnumerable)?)\b",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex JsonSerializerCallRegex
    {
        get;
    }
}
