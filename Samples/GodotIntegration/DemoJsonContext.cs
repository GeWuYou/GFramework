// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;
using GFramework.Game.Abstractions.Setting.Data;
using RuntimeJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

namespace GodotIntegration;

/// <summary>
///     <c>GodotIntegration</c> 示例共享的源生成 JSON 上下文，覆盖存档、偏好设置与内置设置数据类型。
/// </summary>
[JsonSerializable(typeof(DemoSave))]
[JsonSerializable(typeof(DemoPreferences))]
[JsonSerializable(typeof(AudioSettings))]
[JsonSerializable(typeof(GraphicsSettings))]
[JsonSerializable(typeof(LocalizationSettings))]
[JsonSerializable(typeof(InputBindingsSettings))]
[JsonSerializable(typeof(AccessibilitySettings))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(bool))]
internal sealed partial class DemoJsonContext : JsonSerializerContext
{
    /// <summary>创建基于示例源生成上下文的零反射 <see cref="RuntimeJsonSerializer" />。</summary>
    /// <returns>配置完成的零反射 JSON 序列化器。</returns>
    internal static RuntimeJsonSerializer CreateSerializer() => new(Default);
}
