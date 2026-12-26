// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;
using GFramework.Game.Abstractions.Content;

namespace GFramework.Game.Content;

/// <summary>
///     为 <see cref="ContentPackDiscovery" /> 的清单解析提供 NativeAOT 与裁剪安全的
///     <see cref="System.Text.Json" /> 源生成上下文。
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(ContentPackManifest))]
internal sealed partial class ContentPackManifestJsonContext : JsonSerializerContext;
