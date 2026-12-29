// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using DodgeTheCreeps.Advanced.Content;
using DodgeTheCreeps.Advanced.Core.Settings;
using GFramework.Game.Data;
using RuntimeJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

namespace DodgeTheCreeps.Advanced.Progress;

/// <summary>
///     <c>DodgeTheCreeps.Advanced</c> 示例共享的源生成 JSON 上下文，覆盖存档、偏好设置、内容偏好与 Mod JSON 对象。
/// </summary>
[JsonSerializable(typeof(DodgeProgress))]
[JsonSerializable(typeof(DodgePreferences))]
[JsonSerializable(typeof(DodgeContentPreferences))]
[JsonSerializable(typeof(JsonObject))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(bool))]
internal sealed partial class DodgeAdvancedJsonContext : JsonSerializerContext
{
    /// <summary>创建零反射运行时 JSON 序列化器。</summary>
    internal static RuntimeJsonSerializer CreateSerializer() => new(Default);

    /// <summary>创建零反射存档文档编解码器。</summary>
    internal static JsonSaveDocumentCodec CreateCodec() => new(Default);
}
