// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;

namespace GFramework.Godot.Logging;

/// <summary>
///     Godot 日志配置反序列化的源码生成 JSON 上下文，避免反射绑定触发 NativeAOT/裁剪告警。
/// </summary>
[JsonSerializable(typeof(GodotLoggerSettingsLoader.GodotLoggerSettingsDocument))]
internal sealed partial class GodotLoggerSettingsJsonContext : JsonSerializerContext;
