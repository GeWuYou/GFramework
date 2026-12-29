// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;
using GFramework.Core.Abstractions.Diagnostics;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     Godot 诊断导出条目的源码生成 JSON 序列化上下文，避免反射序列化触发 NativeAOT/裁剪告警。
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(RuntimePerformanceSnapshot))]
internal sealed partial class GodotDiagnosticJsonContext : JsonSerializerContext;
