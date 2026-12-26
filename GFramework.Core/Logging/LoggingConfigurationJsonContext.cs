// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using System.Text.Json.Serialization;

namespace GFramework.Core.Logging;

/// <summary>
///     为 <see cref="LoggingConfigurationLoader" /> 提供 NativeAOT 与裁剪安全的
///     <see cref="System.Text.Json" /> 源生成序列化上下文。
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(LoggingConfiguration))]
internal sealed partial class LoggingConfigurationJsonContext : JsonSerializerContext;
