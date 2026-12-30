// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators.Scene;

/// <summary>
///     表示 <c>.tscn</c> 引擎节点类型名及其基类简单名链的纯值相等描述。
/// </summary>
/// <param name="TypeName">场景文件中声明的 Godot 引擎类名。</param>
/// <param name="BaseTypeNames">包含自身在内的基类简单名列表。</param>
internal readonly record struct GodotTypeHierarchyEntry(
    string TypeName,
    EquatableArray<string> BaseTypeNames);
