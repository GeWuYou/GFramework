// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;

namespace GFramework.Networking.Steam.Loopback;

/// <summary>
///     本机回环 Steam 协调文件的源码生成 JSON 序列化上下文，避免反射序列化触发 NativeAOT/裁剪告警。
/// </summary>
[JsonSerializable(typeof(LoopbackSteamPlatform.MockLobbyRecord))]
[JsonSerializable(typeof(LoopbackSteamPlatform.MockInviteRecord))]
[JsonSerializable(typeof(LoopbackSteamPlatform.MockLobbyChatLog))]
[JsonSerializable(typeof(LoopbackSteamSocketsBackend.LoopbackHostRouteRecord))]
internal sealed partial class LoopbackSteamJsonContext : JsonSerializerContext;
