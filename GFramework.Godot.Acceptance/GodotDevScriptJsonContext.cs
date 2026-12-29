// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     零反射开发脚本报告与单画面 UI 审计 JSON 序列化上下文。
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(GodotDevScriptReport))]
[JsonSerializable(typeof(UiAuditScreenEntry))]
internal sealed partial class GodotDevScriptJsonContext : JsonSerializerContext;
