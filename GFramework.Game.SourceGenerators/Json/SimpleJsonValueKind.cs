// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.SourceGenerators.Json;

/// <summary>
///     表示自包含只读 JSON DOM 节点的值类型分类。
///     枚举成员名称与标准 JSON 节点类别保持一致，以便现有诊断文案稳定不变。
/// </summary>
internal enum SimpleJsonValueKind
{
    /// <summary>未初始化或不存在的空节点。</summary>
    Undefined = 0,

    /// <summary>JSON 对象（<c>{ ... }</c>）。</summary>
    Object = 1,

    /// <summary>JSON 数组（<c>[ ... ]</c>）。</summary>
    Array = 2,

    /// <summary>JSON 字符串。</summary>
    String = 3,

    /// <summary>JSON 数值。</summary>
    Number = 4,

    /// <summary>JSON 布尔真值（<see langword="true" />）。</summary>
    True = 5,

    /// <summary>JSON 布尔假值（<see langword="false" />）。</summary>
    False = 6,

    /// <summary>JSON 空值（<see langword="null" />）。</summary>
    Null = 7,
}
