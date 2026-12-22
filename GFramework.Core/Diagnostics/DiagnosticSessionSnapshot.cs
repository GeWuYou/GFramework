// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     历史诊断会话的只读快照视图，包含元数据、物理目录路径及已去 BOM 的文本产物集合。
/// </summary>
/// <param name="Metadata">该会话的持久化元数据。</param>
/// <param name="SessionDirectory">该会话对应的本地目录路径。</param>
/// <param name="Artifacts">以正斜杠相对路径为键、去除 UTF-8 BOM 后的文本内容为值的只读产物映射。</param>
public sealed record DiagnosticSessionSnapshot(
    DiagnosticSessionMetadata Metadata,
    string SessionDirectory,
    IReadOnlyDictionary<string, string> Artifacts)
{
    /// <summary>
    ///     安全读取指定相对路径的会话产物文本并剥离 UTF-8 BOM；路径非法、越界或文件不存在时返回 <see langword="null" />。
    /// </summary>
    /// <param name="relativeFileName">相对于当前会话目录的文件路径。</param>
    /// <param name="maxBytes">最大读取尾部字节数上限（默认 256 KiB）。</param>
    /// <param name="sanitize">是否同时执行用户目录脱敏（默认 <see langword="false" />）。</param>
    /// <returns>读取并去除 BOM 后的文本内容；不可读或不存在时返回 <see langword="null" />。</returns>
    public string? TryReadArtifact(string relativeFileName, int maxBytes = 256 * 1024, bool sanitize = false)
    {
        if (string.IsNullOrWhiteSpace(relativeFileName) || maxBytes <= 0)
        {
            return null;
        }

        try
        {
            var normalized = ZipDiagnosticBundleWriter.NormalizeEntryPath(relativeFileName);
            var fullSessionRoot = Path.GetFullPath(SessionDirectory);
            var targetPath = Path.GetFullPath(Path.Combine(fullSessionRoot, normalized.Replace('/', Path.DirectorySeparatorChar)));
            var rootPrefix = fullSessionRoot.EndsWith(Path.DirectorySeparatorChar)
                ? fullSessionRoot
                : fullSessionRoot + Path.DirectorySeparatorChar;
            if (!targetPath.StartsWith(rootPrefix, StringComparison.Ordinal) || !File.Exists(targetPath))
            {
                return null;
            }

            return DiagnosticTextSanitizer.ReadUtf8Tail(targetPath, maxBytes, sanitize);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }
}
