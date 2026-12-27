// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Tools.ApiDocExtractor.Tests;

/// <summary>
///     Enum fixture verifying enum kind classification and field extraction without <c>value__</c>.
/// </summary>
public enum SampleMode
{
    /// <summary>
    ///     Standard execution mode.
    /// </summary>
    Default = 0,

    /// <summary>
    ///     Low-latency execution mode.
    /// </summary>
    Fast = 1,

    /// <summary>
    ///     Strict validation mode.
    /// </summary>
    Strict = 2,
}
