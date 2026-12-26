// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Common.Commands;

/// <summary>
///     描述一条注册到 <see cref="SlashCommandRegistry" /> 的斜杠命令元数据与处理器。
/// </summary>
public sealed class SlashCommandDefinition
{
    /// <summary>
    ///     初始化斜杠命令定义。
    /// </summary>
    /// <param name="name">主命令名（不含前导斜杠，大小写不敏感）。</param>
    /// <param name="usage">用法示例（如 <c>/spawn &lt;kind&gt; [count]</c>）。</param>
    /// <param name="description">简短说明文本。</param>
    /// <param name="handler">接收已分词参数列表并返回 <see cref="SlashCommandResult" /> 的处理委托。</param>
    /// <param name="aliases">可选别名列表（不含前导斜杠）。</param>
    /// <param name="minArguments">最少参数个数（默认 0）。</param>
    /// <param name="maxArguments">最多参数个数（为空表示不限）。</param>
    public SlashCommandDefinition(
        string name,
        string usage,
        string description,
        Func<IReadOnlyList<string>, SlashCommandResult> handler,
        IReadOnlyList<string>? aliases = null,
        int minArguments = 0,
        int? maxArguments = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentOutOfRangeException.ThrowIfNegative(minArguments);
        if (maxArguments.HasValue && maxArguments.Value < minArguments)
        {
            throw new ArgumentOutOfRangeException(nameof(maxArguments), "maxArguments cannot be less than minArguments.");
        }

        Name = name.Trim().TrimStart('/');
        if (Name.Length == 0)
        {
            throw new ArgumentException("Command name cannot be empty after trimming leading slashes.", nameof(name));
        }

        Usage = usage ?? string.Empty;
        Description = description ?? string.Empty;
        Handler = handler;
        Aliases = aliases is null ? [] : [.. aliases];
        MinArguments = minArguments;
        MaxArguments = maxArguments;
    }

    /// <summary>获取规范化后的主命令名（不含前导斜杠）。</summary>
    public string Name
    {
        get;
    }

    /// <summary>获取用法说明文本。</summary>
    public string Usage
    {
        get;
    }

    /// <summary>获取功能描述文本。</summary>
    public string Description
    {
        get;
    }

    /// <summary>获取别名列表。</summary>
    public IReadOnlyList<string> Aliases
    {
        get;
    }

    /// <summary>获取最少参数个数。</summary>
    public int MinArguments
    {
        get;
    }

    /// <summary>获取最多参数个数；为空表示不限。</summary>
    public int? MaxArguments
    {
        get;
    }

    /// <summary>获取命令执行回调。</summary>
    public Func<IReadOnlyList<string>, SlashCommandResult> Handler
    {
        get;
    }

    /// <summary>获取或初始化该命令是否对默认命令补全与帮助列表隐藏（仍可通过 <see cref="SlashCommandRegistry.Execute" /> 直接调用）。</summary>
    public bool IsHidden
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化可选的参数自动补全委托：
    ///     入参为当前命令已输入的前置参数列表与正在输入的当前参数前缀，返回匹配的候选参数文本列表。
    /// </summary>
    public Func<IReadOnlyList<string>, string, IReadOnlyList<string>>? ArgumentCompleter
    {
        get; init;
    }
}
