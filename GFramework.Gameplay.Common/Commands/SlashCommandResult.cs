// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Common.Commands;

/// <summary>
///     表示斜杠命令的一次执行结果。
/// </summary>
/// <param name="Succeeded">命令是否执行成功。</param>
/// <param name="Message">面向操作者的反馈或错误描述。</param>
public readonly record struct SlashCommandResult(bool Succeeded, string Message)
{
    /// <summary>创建成功结果。</summary>
    /// <param name="message">成功消息。</param>
    /// <returns>成功的命令结果。</returns>
    public static SlashCommandResult Ok(string message = "") => new(Succeeded: true, message ?? string.Empty);

    /// <summary>创建失败结果。</summary>
    /// <param name="message">错误说明。</param>
    /// <returns>失败的命令结果。</returns>
    public static SlashCommandResult Fail(string message) => new(Succeeded: false, message ?? string.Empty);
}
