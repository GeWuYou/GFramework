// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Game.SourceGenerators.Json;

/// <summary>
///     表示 JSON 对象中的单个名称/值属性条目。
/// </summary>
/// <remarks>
///     创建一个 JSON 对象属性条目。
/// </remarks>
/// <param name="name">已解码的属性名称。</param>
/// <param name="value">对应的属性 JSON 值节点。</param>
[StructLayout(LayoutKind.Auto)]
internal readonly struct SimpleJsonProperty(string name, SimpleJsonElement value)
{

    /// <summary>
    ///     获取已解码的属性名称。
    /// </summary>
    public string Name
    {
        get;
    } = name;

    /// <summary>
    ///     获取属性对应的 JSON 值节点。
    /// </summary>
    public SimpleJsonElement Value
    {
        get;
    } = value;
}
