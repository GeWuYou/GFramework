// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Extracted public and protected API metadata for a single compiled assembly.
/// </summary>
/// <param name="AssemblyName">Simple CLR assembly name read from the PE metadata header.</param>
/// <param name="DllPath">Normalized full path of the inspected assembly file.</param>
/// <param name="Types">Deterministically ordered list of documented visible types in the assembly.</param>
public sealed record AssemblyApiMetadata(
    string AssemblyName,
    string DllPath,
    IReadOnlyList<TypeApiMetadata> Types);
