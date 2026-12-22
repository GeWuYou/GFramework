// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     诊断会话日志的零反射 AOT 源生成 JSON 序列化上下文。
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(DiagnosticSessionMetadata))]
[JsonSerializable(typeof(DiagnosticCrashReport))]
internal sealed partial class DiagnosticSessionJournalJsonContext : JsonSerializerContext;
