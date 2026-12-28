// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;

namespace GFramework.Godot.Versioning;

/// <summary>
///     通用游戏版本号与提交哈希格式化工具：
///     与 MSBuild 可选生成的 <c>BuildVersionInfo</c> 配合使用，为标题画面、日志与诊断包提供一致的版本展示格式。
/// </summary>
public static class GameVersionFormatter
{
    private const string DefaultFallbackVersion = "0.0.0-dev";
    private const string UnknownCommitToken = "unknown";
    private const int DefaultCommitLength = 7;

    /// <summary>
    ///     提取不含 <c>+metadata</c> 后缀的短版本号，并可选附加前缀（例如 <c>"v1.2.3"</c>）。
    /// </summary>
    /// <param name="version">原始版本字符串或信息版本号。</param>
    /// <param name="prefix">可选版本前缀（默认 <c>"v"</c>；传 <see langword="null" /> 或空串时不加前缀）。</param>
    /// <returns>规范化后的短版本文本。</returns>
    public static string FormatShort(string? version, string? prefix = "v")
    {
        var normalized = StripBuildMetadata(version);
        if (string.IsNullOrEmpty(normalized))
        {
            normalized = DefaultFallbackVersion;
        }

        if (string.IsNullOrEmpty(prefix))
        {
            return normalized;
        }

        return normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? normalized
            : prefix + normalized;
    }

    /// <summary>
    ///     将版本号与可选短 Git 提交哈希格式化为紧凑展示串（例如 <c>"v1.2.3 (a1b2c3d)"</c>）。
    ///     若提交哈希为空或为 <c>"unknown"</c>，则仅返回短版本号。
    /// </summary>
    /// <param name="version">语义化版本号。</param>
    /// <param name="gitCommitShort">可选 Git 提交哈希（支持完整或短哈希）。</param>
    /// <param name="prefix">可选版本前缀（默认 <c>"v"</c>）。</param>
    /// <returns>适合展示在标题画面角落或关于弹窗的版本文本。</returns>
    public static string FormatDisplay(string? version, string? gitCommitShort = null, string? prefix = "v")
    {
        var shortVersion = FormatShort(version, prefix);
        var commit = NormalizeCommitShort(gitCommitShort);
        return string.IsNullOrEmpty(commit)
            ? shortVersion
            : $"{shortVersion} ({commit})";
    }

    /// <summary>
    ///     格式化完整的诊断信息版本串（优先采用合法的 <paramref name="informationalVersion" />，
    ///     否则由 <paramref name="version" /> 与 <paramref name="gitCommitShort" /> 拼接为 <c>version+commit</c>）。
    /// </summary>
    /// <param name="version">主版本号。</param>
    /// <param name="gitCommitShort">可选 Git 短提交哈希。</param>
    /// <param name="informationalVersion">可选完整信息版本号。</param>
    /// <returns>不含多余空白与控制字符的诊断版本串。</returns>
    public static string FormatFull(
        string? version,
        string? gitCommitShort = null,
        string? informationalVersion = null)
    {
        var cleanedInfo = CleanToken(informationalVersion);
        if (!string.IsNullOrEmpty(cleanedInfo))
        {
            return cleanedInfo;
        }

        var baseVersion = StripBuildMetadata(version);
        if (string.IsNullOrEmpty(baseVersion))
        {
            baseVersion = DefaultFallbackVersion;
        }

        var commit = NormalizeCommitShort(gitCommitShort);
        return string.IsNullOrEmpty(commit)
            ? baseVersion
            : $"{baseVersion}+{commit}";
    }

    /// <summary>
    ///     去除 SemVer 文本中的 <c>+build-metadata</c> 后缀并裁剪空白。
    /// </summary>
    /// <param name="version">原始版本字符串。</param>
    /// <returns>不含构建元数据的版本核心文本；输入为空白时返回空字符串。</returns>
    public static string StripBuildMetadata(string? version)
    {
        var cleaned = CleanToken(version);
        if (string.IsNullOrEmpty(cleaned))
        {
            return string.Empty;
        }

        var plusIndex = cleaned.IndexOf('+', StringComparison.Ordinal);
        return plusIndex >= 0 ? cleaned[..plusIndex].Trim() : cleaned;
    }

    /// <summary>
    ///     规范化 Git 提交哈希：去除空白与前导 <c>g</c> 前缀、识别 <c>unknown</c> 占位值，
    ///     并在长度超过 <paramref name="maxLength" /> 时截断为短哈希。
    /// </summary>
    /// <param name="commit">原始提交哈希。</param>
    /// <param name="maxLength">保留最大长度（默认 7，夹取至 <c>[4, 40]</c>）。</param>
    /// <returns>规范化后的小写短哈希；无效或未知时返回空字符串。</returns>
    public static string NormalizeCommitShort(string? commit, int maxLength = DefaultCommitLength)
    {
        var cleaned = CleanToken(commit);
        if (string.IsNullOrEmpty(cleaned) ||
            string.Equals(cleaned, UnknownCommitToken, StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        var clamped = Math.Clamp(maxLength, 4, 40);
        return cleaned.Length > clamped
            ? cleaned[..clamped].ToLowerInvariant()
            : cleaned.ToLowerInvariant();
    }

    private static string CleanToken(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        var trimmed = raw.Trim();
        var builder = new StringBuilder(trimmed.Length);
        foreach (var ch in trimmed)
        {
            if (!char.IsControl(ch))
            {
                builder.Append(ch);
            }
        }

        return builder.ToString();
    }
}
