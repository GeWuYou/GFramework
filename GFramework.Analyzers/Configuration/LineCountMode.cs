// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Analyzers.Configuration;

/// <summary>
///     Specifies how source lines are counted for file and partial-type size rules.
/// </summary>
internal enum LineCountMode
{
    /// <summary>
    ///     Counts all physical lines matching <c>wc -l</c> and Python <c>splitlines()</c>.
    /// </summary>
    Physical = 0,

    /// <summary>
    ///     Counts only lines that contain at least one non-whitespace character.
    /// </summary>
    NonBlank = 1,
}
