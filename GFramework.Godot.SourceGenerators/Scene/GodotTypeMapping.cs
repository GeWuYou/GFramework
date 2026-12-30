// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.SourceGenerators.Scene;

/// <summary>
///     表示 <c>.tscn</c> 引擎节点类型名与对应 C# <c>Godot.*</c> 类型名的纯值相等映射。
/// </summary>
/// <param name="TscnTypeName">场景文件中声明的 Godot 引擎类名。</param>
/// <param name="CSharpTypeName">对应的 C# 类名。</param>
internal readonly record struct GodotTypeMapping(
    string TscnTypeName,
    string CSharpTypeName);
