// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Tools.ApiDocExtractor.Tests;

/// <summary>
///     Internal top-level fixture type that must be completely excluded from extracted metadata.
/// </summary>
internal sealed class HiddenInternalFixture
{
    /// <summary>
    ///     Gets an internal value that must never appear in extracted metadata.
    /// </summary>
    public int SecretValue { get; } = 7;

    /// <summary>
    ///     Public nested type inside an internal enclosing type, which must also be excluded.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.All)]
    public sealed class PublicNestedInsideInternal
    {
        /// <summary>
        ///     Gets a marker property on the hidden nested type.
        /// </summary>
        public string Tag { get; } = nameof(PublicNestedInsideInternal);
    }
}
