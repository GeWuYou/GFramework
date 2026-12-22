// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     诊断文本与日志读取清洗工具：
///     使用编译期生成正则对 Windows、Linux 与 macOS 用户目录前缀执行零反射脱敏，
///     并提供带 UTF-8 BOM 剥离与并发共享读取支持的尾部日志读取能力。
/// </summary>
public static partial class DiagnosticTextSanitizer
{
    private const string RedactedUserDirectory = "<USER_DIR>";
    private const int DefaultTailMaxBytes = 256 * 1024;
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly string[] LocalUserProfilePrefixes = BuildLocalUserProfilePrefixes();

    /// <summary>
    ///     移除字符串开头的 UTF-8 字节顺序标记（<c>\uFEFF</c>）。
    /// </summary>
    /// <param name="text">待处理的原始文本；为 <see langword="null" /> 或空串时返回空字符串。</param>
    /// <returns>移除前导 BOM 后的文本。</returns>
    public static string StripUtf8Bom(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return text[0] == '\uFEFF' ? text.TrimStart('\uFEFF') : text;
    }

    /// <summary>
    ///     移除前导 UTF-8 BOM 并将本机用户主目录前缀脱敏为 <c>&lt;USER_DIR&gt;</c>，同时保留相对子路径以便问题定位。
    /// </summary>
    /// <param name="text">待脱敏的原始日志、路径或异常文本。</param>
    /// <returns>完成 BOM 清理与用户目录脱敏后的文本。</returns>
    public static string SanitizePathAndSecrets(string? text)
    {
        var cleaned = StripUtf8Bom(text);
        if (cleaned.Length == 0)
        {
            return string.Empty;
        }

        cleaned = ReplaceLocalUserProfiles(cleaned);
        cleaned = WindowsUserHomeRegex().Replace(cleaned, RedactedUserDirectory);
        cleaned = LinuxUserHomeRegex().Replace(cleaned, RedactedUserDirectory);
        cleaned = MacOsUserHomeRegex().Replace(cleaned, RedactedUserDirectory);
        return cleaned;
    }

    /// <summary>
    ///     以 <see cref="FileShare.ReadWrite" /> 并发共享模式读取 UTF-8 文本文件的尾部内容，
    ///     在超出字节上限时自动对齐到首个换行符之后并前置截断提示，同时剥离 UTF-8 BOM 并按需执行路径脱敏。
    /// </summary>
    /// <param name="filePath">目标日志或诊断文件路径。</param>
    /// <param name="maxBytes">最多读取的尾部字节数上限（默认 256 KiB）。</param>
    /// <param name="sanitize">是否对读取结果执行 <see cref="SanitizePathAndSecrets" />（默认开启）。</param>
    /// <returns>读取并清洗后的 UTF-8 文本内容。</returns>
    /// <exception cref="ArgumentException">当 <paramref name="filePath" /> 为空或仅包含空白字符时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">当 <paramref name="maxBytes" /> 小于或等于 0 时抛出。</exception>
    public static string ReadUtf8Tail(string filePath, int maxBytes = DefaultTailMaxBytes, bool sanitize = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);

        using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete);

        var fileLength = stream.Length;
        if (fileLength == 0)
        {
            return string.Empty;
        }

        var truncated = fileLength > maxBytes;
        var bytesToRead = truncated ? maxBytes : (int)fileLength;
        var startsAtLineBoundary = false;
        if (truncated)
        {
            // 回退多 1 字节探测前导字符是否为换行符，避免恰好落在行首时误丢完整首行。
            stream.Seek(-(bytesToRead + 1L), SeekOrigin.End);
            startsAtLineBoundary = stream.ReadByte() == '\n';
        }

        var buffer = new byte[bytesToRead];
        var totalRead = 0;
        while (totalRead < bytesToRead)
        {
            var read = stream.Read(buffer, totalRead, bytesToRead - totalRead);
            if (read <= 0)
            {
                break;
            }

            totalRead += read;
        }

        var content = StripUtf8Bom(Utf8NoBom.GetString(buffer, 0, totalRead));
        if (truncated)
        {
            if (!startsAtLineBoundary)
            {
                var firstNewline = content.IndexOf('\n', StringComparison.Ordinal);
                if (firstNewline >= 0)
                {
                    content = content[(firstNewline + 1)..];
                }
            }

            var fileName = Path.GetFileName(filePath);
            var header = string.Create(
                CultureInfo.InvariantCulture,
                $"... (truncated to last {maxBytes / 1024} KB of {fileName}) ...\n");
            content = header + content;
        }

        return sanitize ? SanitizePathAndSecrets(content) : content;
    }

    private static string[] BuildLocalUserProfilePrefixes()
    {
        string raw;
        try
        {
            raw = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }
        catch (PlatformNotSupportedException)
        {
            return [];
        }

        var trimmed = raw.Trim().TrimEnd('/', '\\');
        if (trimmed.Length < 4 || (trimmed.Length == 2 && trimmed[1] == ':'))
        {
            return [];
        }

        var variants = new HashSet<string>(StringComparer.Ordinal)
        {
            trimmed,
            trimmed.Replace('\\', '/'),
            trimmed.Replace('/', '\\'),
        };

        var result = new string[variants.Count];
        variants.CopyTo(result);
        Array.Sort(result, static (left, right) => right.Length.CompareTo(left.Length));
        return result;
    }

    private static string ReplaceLocalUserProfiles(string text)
    {
        var current = text;
        for (var i = 0; i < LocalUserProfilePrefixes.Length; i++)
        {
            var prefix = LocalUserProfilePrefixes[i];
            var comparison = prefix.Length >= 2 && prefix[1] == ':'
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;
            current = ReplacePrefixAtBoundaries(current, prefix, comparison);
        }

        return current;
    }

    /// <summary>
    ///     仅在满足前后路径/词法边界的位置将指定前缀替换为 <c>&lt;USER_DIR&gt;</c>，
    ///     并在跳过无效部分匹配时完整保留前导与中间原文。
    /// </summary>
    /// <param name="text">待脱敏的原始文本。</param>
    /// <param name="prefix">待匹配的用户目录前缀。</param>
    /// <param name="comparison">字符串比较模式。</param>
    /// <returns>替换后的文本；若不存在合法边界匹配则返回原文。</returns>
    internal static string ReplacePrefixAtBoundaries(string text, string prefix, StringComparison comparison)
    {
        var copyStart = 0;
        var searchIndex = 0;
        StringBuilder? builder = null;
        while (searchIndex < text.Length)
        {
            var matchIndex = text.IndexOf(prefix, searchIndex, comparison);
            if (matchIndex < 0)
            {
                break;
            }

            var endIndex = matchIndex + prefix.Length;
            var leadingOk = matchIndex == 0 || IsLeadingBoundary(text[matchIndex - 1]);
            var trailingOk = endIndex == text.Length || IsTrailingBoundary(text[endIndex]);
            if (leadingOk && trailingOk)
            {
                builder ??= new StringBuilder(text.Length);
                builder.Append(text, copyStart, matchIndex - copyStart);
                builder.Append(RedactedUserDirectory);
                copyStart = endIndex;
                searchIndex = endIndex;
                continue;
            }

            searchIndex = matchIndex + 1;
        }

        if (builder is null)
        {
            return text;
        }

        builder.Append(text, copyStart, text.Length - copyStart);
        return builder.ToString();
    }

    private static bool IsLeadingBoundary(char ch) =>
        char.IsWhiteSpace(ch) || ch is '"' or '\'' or '=' or ':' or '(' or '[' or '{' or '<' or ',' or ';';

    private static bool IsTrailingBoundary(char ch) =>
        char.IsWhiteSpace(ch) || ch is '\\' or '/' or '"' or '\'' or ',' or ';' or ':' or ')' or ']' or '}' or '>';

    // Partial properties require C# 13; the same source must compile for the net8 C# 12 target.
    [SuppressMessage("Style", "MA0190",
        Justification = "A partial method keeps GeneratedRegex compatible with every supported target compiler, including C# 12.")]
    [GeneratedRegex(@"(?<=[""'])[A-Za-z]:[\\/]Users[\\/][^\s\\/:*?""'<>|\r\n]+(?: [^\s\\/:*?""'<>|\r\n]+)*(?=[\\/""'])|[A-Za-z]:\\Users\\[^\s\\/:*?""'<>|\r\n=;,()\[\]{}]+(?: [^\s\\/:*?""'<>|\r\n=;,()\[\]{}]+){0,2}(?=\\)|[A-Za-z]:/Users/[^\s\\/:*?""'<>|\r\n=;,()\[\]{}]+(?: [^\s\\/:*?""'<>|\r\n=;,()\[\]{}]+){0,2}(?=/)|[A-Za-z]:[\\/]Users[\\/][^\\/\s""']+", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex WindowsUserHomeRegex();

    [SuppressMessage("Style", "MA0190",
        Justification = "A partial method keeps GeneratedRegex compatible with every supported target compiler, including C# 12.")]
    [GeneratedRegex(@"(?<=[""'])/home/[^\s/\\:*?""'<>|\r\n]+(?: [^\s/\\:*?""'<>|\r\n]+)*(?=[/""'])|/home/[^\s/\\:*?""'<>|\r\n=;,()\[\]{}]+(?: [^\s/\\:*?""'<>|\r\n=;,()\[\]{}]+){0,2}(?=/)|/home/[^/\s""']+", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LinuxUserHomeRegex();

    [SuppressMessage("Style", "MA0190",
        Justification = "A partial method keeps GeneratedRegex compatible with every supported target compiler, including C# 12.")]
    [GeneratedRegex(@"(?<=[""'])/Users/[^\s/\\:*?""'<>|\r\n]+(?: [^\s/\\:*?""'<>|\r\n]+)*(?=[/""'])|/Users/[^\s/\\:*?""'<>|\r\n=;,()\[\]{}]+(?: [^\s/\\:*?""'<>|\r\n=;,()\[\]{}]+){0,2}(?=/)|/Users/[^/\s""']+", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex MacOsUserHomeRegex();
}
