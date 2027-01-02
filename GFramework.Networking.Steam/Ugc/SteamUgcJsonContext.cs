// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     本地目录回环 UGC 元数据清单的源码生成 JSON 序列化上下文，确保零反射并兼容 NativeAOT 裁剪。
/// </summary>
[JsonSerializable(typeof(LoopbackUgcItemMetadata))]
internal sealed partial class SteamUgcJsonContext : JsonSerializerContext;
