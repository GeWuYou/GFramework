// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Gameplay.Common.Commands;

/// <summary>
///     描述一条注册到 <see cref="SlashCommandRegistry" /> 的斜杠命令元数据、执行门控谓词、分类标签与同步/异步处理器。
/// </summary>
public sealed class SlashCommandDefinition
{
    private static readonly IReadOnlySet<string> EmptyTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private IReadOnlySet<string> _tags = EmptyTags;

    /// <summary>
    ///     初始化同步斜杠命令定义。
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
        : this(
            name,
            usage,
            description,
            handler ?? throw new ArgumentNullException(nameof(handler)),
            asyncHandler: null,
            aliases,
            minArguments,
            maxArguments)
    {
    }

    /// <summary>
    ///     初始化异步斜杠命令定义（通过 <see cref="SlashCommandRegistry.ExecuteAsync" /> 执行）。
    /// </summary>
    /// <param name="name">主命令名（不含前导斜杠，大小写不敏感）。</param>
    /// <param name="usage">用法示例。</param>
    /// <param name="description">简短说明文本。</param>
    /// <param name="asyncHandler">接收已分词参数列表与取消令牌并异步返回 <see cref="SlashCommandResult" /> 的处理委托。</param>
    /// <param name="aliases">可选别名列表（不含前导斜杠）。</param>
    /// <param name="minArguments">最少参数个数（默认 0）。</param>
    /// <param name="maxArguments">最多参数个数（为空表示不限）。</param>
    public SlashCommandDefinition(
        string name,
        string usage,
        string description,
        Func<IReadOnlyList<string>, CancellationToken, Task<SlashCommandResult>> asyncHandler,
        IReadOnlyList<string>? aliases = null,
        int minArguments = 0,
        int? maxArguments = null)
        : this(
            name,
            usage,
            description,
            handler: null,
            asyncHandler ?? throw new ArgumentNullException(nameof(asyncHandler)),
            aliases,
            minArguments,
            maxArguments)
    {
    }

    private SlashCommandDefinition(
        string name,
        string usage,
        string description,
        Func<IReadOnlyList<string>, SlashCommandResult>? handler,
        Func<IReadOnlyList<string>, CancellationToken, Task<SlashCommandResult>>? asyncHandler,
        IReadOnlyList<string>? aliases,
        int minArguments,
        int? maxArguments)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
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
        AsyncHandler = asyncHandler;
        Handler = handler ?? CreateAsyncOnlyFallbackHandler(Name);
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

    /// <summary>获取同步命令执行回调；异步命令同步调用时将返回明确提示改用 <see cref="SlashCommandRegistry.ExecuteAsync" /> 的失败结果。</summary>
    public Func<IReadOnlyList<string>, SlashCommandResult> Handler
    {
        get;
    }

    /// <summary>获取可选的异步命令执行回调；同步命令为 <see langword="null" />。</summary>
    public Func<IReadOnlyList<string>, CancellationToken, Task<SlashCommandResult>>? AsyncHandler
    {
        get;
    }

    /// <summary>获取当前命令是否为异步命令。</summary>
    public bool IsAsync => AsyncHandler is not null;

    /// <summary>获取或初始化该命令是否对默认命令补全与帮助列表隐藏（仍可通过 <see cref="SlashCommandRegistry.Execute" /> 直接调用）。</summary>
    public bool IsHidden
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化可选的执行前置门控谓词；在 <see cref="SlashCommandRegistry.Execute" /> 与
    ///     <see cref="SlashCommandRegistry.ExecuteAsync" /> 调用处理器前执行，返回 <see langword="false" /> 时拒绝执行该命令。
    /// </summary>
    public Func<bool>? CanExecute
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化当 <see cref="CanExecute" /> 返回 <see langword="false" /> 时向调用方展示的拒绝说明；
    ///     为空时自动生成默认不可用提示。
    /// </summary>
    public string? GuardFailureMessage
    {
        get; init;
    }

    /// <summary>
    ///     获取或初始化命令关联的只读标签集合（大小写不敏感，例如 <c>"diagnostics"</c>、<c>"cheat"</c>、<c>"session"</c>），
    ///     便于宿主按标签筛选可见性、权限或分类帮助页而不向框架注入具体业务规则。
    /// </summary>
    public IReadOnlySet<string> Tags
    {
        get => _tags;
        init => _tags = NormalizeTags(value);
    }

    /// <summary>
    ///     获取或初始化可选的参数自动补全委托：
    ///     入参为当前命令已输入的前置参数列表与正在输入的当前参数前缀，返回匹配的候选参数文本列表。
    /// </summary>
    public Func<IReadOnlyList<string>, string, IReadOnlyList<string>>? ArgumentCompleter
    {
        get; init;
    }

    /// <summary>判断当前命令是否包含指定标签（大小写不敏感）。</summary>
    /// <param name="tag">待检查的标签名。</param>
    /// <returns>包含该标签返回 <see langword="true" />。</returns>
    public bool HasTag(string? tag)
    {
        return !string.IsNullOrWhiteSpace(tag) && _tags.Contains(tag.Trim());
    }

    internal static IReadOnlySet<string> NormalizeTags(IEnumerable<string>? tags)
    {
        if (tags is null)
        {
            return EmptyTags;
        }

        var normalized = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tag in tags)
        {
            if (!string.IsNullOrWhiteSpace(tag))
            {
                normalized.Add(tag.Trim());
            }
        }

        return normalized.Count == 0 ? EmptyTags : normalized;
    }

    private static Func<IReadOnlyList<string>, SlashCommandResult> CreateAsyncOnlyFallbackHandler(string commandName)
    {
        var message = $"Command '/{commandName}' is asynchronous and must be executed via ExecuteAsync.";
        return _ => SlashCommandResult.Fail(message);
    }
}
