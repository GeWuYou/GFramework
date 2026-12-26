// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GFramework.Core.Localization;

/// <summary>
///     为 <see cref="LocalizationManager" /> 的 JSON 词典加载提供 AOT 安全的 <see cref="System.Text.Json" /> 源生成上下文。
/// </summary>
[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class LocalizationJsonContext : JsonSerializerContext;
