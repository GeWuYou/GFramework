// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;
using GFramework.Game.Abstractions.Setting.Data;
using RuntimeJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

namespace GFramework.Godot.Tests;

/// <summary>
///     <c>GFramework.Godot.Tests</c> 共享的源生成 JSON 上下文，覆盖内置设置模型与基础原语，
///     遵循零反射 NativeAOT 序列化契约。
/// </summary>
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(AudioSettings))]
[JsonSerializable(typeof(GraphicsSettings))]
[JsonSerializable(typeof(LocalizationSettings))]
[JsonSerializable(typeof(InputBindingsSettings))]
[JsonSerializable(typeof(AccessibilitySettings))]
internal sealed partial class GodotTestsJsonContext : JsonSerializerContext
{
    /// <summary>创建基于本测试源生成上下文的零反射 <see cref="RuntimeJsonSerializer" />。</summary>
    /// <returns>配置完成的零反射 JSON 序列化器。</returns>
    internal static RuntimeJsonSerializer CreateSerializer() => new(Default);
}
