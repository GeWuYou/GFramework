// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using GFramework.Analyzers.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Analyzers.Configuration;

/// <summary>
///     Reads and validates <c>.editorconfig</c> options for <c>GFramework.Analyzers</c>, emitting
///     <c>GF_Config_001</c> when an explicit configuration entry cannot be parsed.
/// </summary>
internal static class AnalyzerOptionsReader
{
    /// <summary>
    ///     Reads a non-negative integer limit option where <c>0</c>, <c>none</c>, or absence disables the rule.
    /// </summary>
    /// <param name="options">The syntax-tree analyzer options.</param>
    /// <param name="key">The <c>.editorconfig</c> option key.</param>
    /// <param name="tree">The syntax tree used as diagnostic location if invalid.</param>
    /// <param name="reportDiagnostic">Callback invoked when the value is invalid.</param>
    /// <returns>The configured positive ceiling, or <see langword="null" /> when disabled or invalid.</returns>
    public static int? ReadOptionalLimit(
        AnalyzerConfigOptions options,
        string key,
        SyntaxTree tree,
        Action<Diagnostic>? reportDiagnostic)
    {
        if (!options.TryGetValue(key, out var rawValue))
        {
            return null;
        }

        var trimmed = rawValue.Trim();
        if (trimmed.Length == 0 || string.Equals(trimmed, "none", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed >= 0)
        {
            return parsed == 0 ? null : parsed;
        }

        ReportInvalidOption(reportDiagnostic, tree, key, trimmed, "a non-negative integer or 'none'");
        return null;
    }

    /// <summary>
    ///     Reads a boolean option with a fallback default when absent or invalid.
    /// </summary>
    /// <param name="options">The syntax-tree analyzer options.</param>
    /// <param name="key">The <c>.editorconfig</c> option key.</param>
    /// <param name="defaultValue">Default value when the key is unset or invalid.</param>
    /// <param name="tree">The syntax tree used as diagnostic location if invalid.</param>
    /// <param name="reportDiagnostic">Callback invoked when the value is invalid.</param>
    /// <returns>The parsed boolean value or <paramref name="defaultValue" />.</returns>
    public static bool ReadBoolean(
        AnalyzerConfigOptions options,
        string key,
        bool defaultValue,
        SyntaxTree tree,
        Action<Diagnostic>? reportDiagnostic)
    {
        var nullable = ReadNullableBoolean(options, key, tree, reportDiagnostic);
        return nullable ?? defaultValue;
    }

    /// <summary>
    ///     Reads an optional tri-state boolean option (<see langword="null" /> when unset or invalid).
    /// </summary>
    /// <param name="options">The syntax-tree analyzer options.</param>
    /// <param name="key">The <c>.editorconfig</c> option key.</param>
    /// <param name="tree">The syntax tree used as diagnostic location if invalid.</param>
    /// <param name="reportDiagnostic">Callback invoked when the value is invalid.</param>
    /// <returns>The parsed boolean, or <see langword="null" /> when unset or invalid.</returns>
    public static bool? ReadNullableBoolean(
        AnalyzerConfigOptions options,
        string key,
        SyntaxTree tree,
        Action<Diagnostic>? reportDiagnostic)
    {
        if (!options.TryGetValue(key, out var rawValue))
        {
            return null;
        }

        var trimmed = rawValue.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (bool.TryParse(trimmed, out var parsed))
        {
            return parsed;
        }

        ReportInvalidOption(reportDiagnostic, tree, key, trimmed, "'true' or 'false'");
        return null;
    }

    /// <summary>
    ///     Reads the <see cref="LineCountMode" /> option, defaulting to <see cref="LineCountMode.Physical" />.
    /// </summary>
    /// <param name="options">The syntax-tree analyzer options.</param>
    /// <param name="tree">The syntax tree used as diagnostic location if invalid.</param>
    /// <param name="reportDiagnostic">Callback invoked when the value is invalid.</param>
    /// <returns>The resolved line-counting mode.</returns>
    public static LineCountMode ReadLineCountMode(
        AnalyzerConfigOptions options,
        SyntaxTree tree,
        Action<Diagnostic>? reportDiagnostic)
    {
        if (!options.TryGetValue(AnalyzerOptionKeys.CountMode, out var rawValue))
        {
            return LineCountMode.Physical;
        }

        var trimmed = rawValue.Trim();
        if (trimmed.Length == 0 || string.Equals(trimmed, "physical", StringComparison.OrdinalIgnoreCase))
        {
            return LineCountMode.Physical;
        }

        if (string.Equals(trimmed, "non_blank", StringComparison.OrdinalIgnoreCase))
        {
            return LineCountMode.NonBlank;
        }

        ReportInvalidOption(reportDiagnostic, tree, AnalyzerOptionKeys.CountMode, trimmed, "'physical' or 'non_blank'");
        return LineCountMode.Physical;
    }

    /// <summary>
    ///     Reports <c>GF_Config_001</c> at the start of <paramref name="tree" /> when a callback is provided.
    /// </summary>
    /// <param name="reportDiagnostic">Optional diagnostic sink.</param>
    /// <param name="tree">Target syntax tree.</param>
    /// <param name="key">Option key.</param>
    /// <param name="invalidValue">Invalid option value.</param>
    /// <param name="expectedDescription">Human-readable description of accepted values.</param>
    public static void ReportInvalidOption(
        Action<Diagnostic>? reportDiagnostic,
        SyntaxTree tree,
        string key,
        string invalidValue,
        string expectedDescription)
    {
        if (reportDiagnostic is null)
        {
            return;
        }

        var location = Location.Create(tree, TextSpan.FromBounds(0, 0));
        reportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.InvalidConfigurationOption,
            location,
            key,
            invalidValue,
            expectedDescription));
    }
}
