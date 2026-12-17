// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Analyzers.Reflection;

/// <summary>
///     Represents the resolved per-file <c>gframework_reflection.*</c> policy read from <c>.editorconfig</c>.
/// </summary>
/// <param name="ForbidReflection">Whether <c>GF_Reflect_001</c> enforcement is active for the file.</param>
/// <param name="AllowEmbeddedResources">Whether <c>Assembly</c> embedded manifest resource reads are allowed.</param>
/// <param name="ForbidReflectionJson">Whether reflection-based <c>System.Text.Json</c> APIs are forbidden.</param>
/// <param name="ForbidDynamic">Whether C# <see langword="dynamic" /> declarations and operations are forbidden.</param>
internal readonly record struct ReflectionPolicy(
    bool ForbidReflection,
    bool AllowEmbeddedResources,
    bool ForbidReflectionJson,
    bool ForbidDynamic);
