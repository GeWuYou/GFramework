// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Data;

/// <summary>
///     表示单文件版本化文档删除操作的结果。
/// </summary>
/// <param name="Succeeded">是否成功删除（目标本就不存在也视为成功）。</param>
/// <param name="Error">删除失败时的底层 I/O 或权限异常。</param>
public sealed record DocumentDeleteResult(
    bool Succeeded,
    Exception? Error = null);
