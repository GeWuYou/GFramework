// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     表示由 <see cref="GodotDevScriptParser" /> 解析出的单条开发脚本命令。
/// </summary>
/// <param name="Index">1-based 命令序号。</param>
/// <param name="RawLine">规范化后的原始命令文本。</param>
/// <param name="Verb">命令动词（首个词元）。</param>
/// <param name="Arguments">命令参数列表。</param>
public sealed record GodotDevScriptCommand(
    int Index,
    string RawLine,
    string Verb,
    IReadOnlyList<string> Arguments);
