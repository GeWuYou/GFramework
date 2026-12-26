// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Core.Localization;

/// <summary>
///     基于文件系统目录的本地化表数据源，按 <c>&lt;root&gt;/&lt;locale&gt;/*.json</c> 布局加载扁平 JSON 文本表。
/// </summary>
/// <remarks>
///     使用源生成的 <see cref="LocalizationJsonContext" /> 反序列化 JSON，兼容 IL 裁剪与 NativeAOT；
///     并对 locale 标识执行路径穿越校验，禁止访问根目录之外的文件路径。
/// </remarks>
public sealed class FileLocalizationTableSource : ILocalizationTableSource
{
    private readonly string _rootPath;

    /// <summary>
    ///     使用指定本地化根目录初始化文件系统数据源。
    /// </summary>
    /// <param name="rootPath">本地化语言子目录所在的根路径。</param>
    /// <exception cref="ArgumentException">当 <paramref name="rootPath" /> 为空白时抛出。</exception>
    public FileLocalizationTableSource(string rootPath)
    {
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentException("Localization root path cannot be null or whitespace.", nameof(rootPath));
        }

        _rootPath = rootPath;
    }

    /// <summary>
    ///     获取此数据源绑定的本地化根路径。
    /// </summary>
    public string RootPath => _rootPath;

    /// <inheritdoc />
    public IReadOnlyList<string> GetAvailableLocales()
    {
        if (!Directory.Exists(_rootPath))
        {
            return [];
        }

        var directories = Directory.GetDirectories(_rootPath);
        var locales = new List<string>(directories.Length);
        foreach (var dir in directories)
        {
            var languageCode = Path.GetFileName(dir);
            if (!string.IsNullOrEmpty(languageCode))
            {
                locales.Add(languageCode);
            }
        }

        return locales.AsReadOnly();
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> LoadLocaleTables(string locale)
    {
        ValidateLocaleCode(locale, nameof(locale));

        var languagePath = ResolveLanguagePath(locale);
        var result = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
        if (!Directory.Exists(languagePath))
        {
            return result;
        }

        var jsonFiles = Directory.GetFiles(languagePath, "*.json");
        foreach (var file in jsonFiles)
        {
            var tableName = Path.GetFileNameWithoutExtension(file);
            result[tableName] = LoadJsonFile(file);
        }

        return result;
    }

    /// <summary>
    ///     校验 locale 代码不包含路径分隔符、绝对路径或路径穿越片段。
    /// </summary>
    /// <param name="locale">待校验的 locale 代码。</param>
    /// <param name="paramName">异常参数名。</param>
    internal static void ValidateLocaleCode(string locale, string paramName)
    {
        if (string.IsNullOrWhiteSpace(locale))
        {
            throw new ArgumentException("Language code cannot be null or whitespace.", paramName);
        }

        if (Path.IsPathRooted(locale)
            || locale.Contains("..", StringComparison.Ordinal)
            || locale.IndexOfAny(['/', '\\']) >= 0
            || locale.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException($"Invalid language code '{locale}'.", paramName);
        }
    }

    private string ResolveLanguagePath(string languageCode)
    {
        var rootFullPath = Path.GetFullPath(_rootPath);
        var rootPrefix = rootFullPath.EndsWith(Path.DirectorySeparatorChar)
                         || rootFullPath.EndsWith(Path.AltDirectorySeparatorChar)
            ? rootFullPath
            : rootFullPath + Path.DirectorySeparatorChar;
        var candidatePath = Path.GetFullPath(Path.Combine(rootFullPath, languageCode));
        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!candidatePath.StartsWith(rootPrefix, comparison))
        {
            throw new ArgumentException(
                $"Language code '{languageCode}' resolves outside the localization root.",
                nameof(languageCode));
        }

        return candidatePath;
    }

    private static Dictionary<string, string> LoadJsonFile(string filePath)
    {
        var json = File.ReadAllText(filePath);
        var data = JsonSerializer.Deserialize(json, LocalizationJsonContext.Default.DictionaryStringString);
        return data is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(data, StringComparer.Ordinal);
    }
}
