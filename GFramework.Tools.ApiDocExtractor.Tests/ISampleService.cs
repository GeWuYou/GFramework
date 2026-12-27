// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Tools.ApiDocExtractor.Tests;

/// <summary>
///     Interface fixture verifying interface kind classification and member signatures.
/// </summary>
public interface ISampleService
{
    /// <summary>
    ///     Gets the service display name.
    /// </summary>
    string Name
    {
        get;
    }

    /// <summary>
    ///     Executes a named command against the service.
    /// </summary>
    /// <param name="command">Command identifier.</param>
    /// <returns><see langword="true" /> when the command succeeded.</returns>
    bool Execute(string command);
}
