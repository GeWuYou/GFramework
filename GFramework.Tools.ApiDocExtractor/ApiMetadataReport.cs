// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Root metadata report serialized by the API documentation extractor CLI.
/// </summary>
/// <param name="Assemblies">Extracted metadata for each requested assembly in CLI order.</param>
public sealed record ApiMetadataReport(IReadOnlyList<AssemblyApiMetadata> Assemblies);
