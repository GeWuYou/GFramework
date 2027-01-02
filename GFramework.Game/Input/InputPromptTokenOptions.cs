// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Game.Input;

/// <summary>
///     配置 <see cref="InputPromptTokenExpander" /> 识别和展开输入动作提示占位符的语法、装饰器与安全回退策略。
/// </summary>
public sealed class InputPromptTokenOptions
{
    /// <summary>获取或设置占位符起始分隔符（默认 <c>"{"</c>）。</summary>
    public string OpenDelimiter
    {
        get;
        set;
    } = "{";

    /// <summary>获取或设置占位符结束分隔符（默认 <c>"}"</c>）。</summary>
    public string CloseDelimiter
    {
        get;
        set;
    } = "}";

    /// <summary>获取或设置动作令牌前缀（默认 <c>"action:"</c>，构成 <c>{action:&lt;name&gt;}</c>）。</summary>
    public string TokenPrefix
    {
        get;
        set;
    } = "action:";

    /// <summary>获取或设置令牌前缀匹配是否区分大小写（默认 <see langword="false" />）。</summary>
    public bool PrefixCaseSensitive
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置动作未找到或解析为空时的动态回退文本工厂；
    ///     优先级高于 <see cref="UnknownActionFallback" />，两者均为空时原样保留原始占位符。
    /// </summary>
    public Func<string, string>? UnknownActionFallbackFactory
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置动作未找到或解析为空时的固定回退文本；
    ///     为 <see langword="null" /> 且未设置 <see cref="UnknownActionFallbackFactory" /> 时原样保留原始占位符。
    /// </summary>
    public string? UnknownActionFallback
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置将已解析的键帽或手柄短标签包装为可读展示或富文本标签（例如 <c>[b][E][/b]</c>）的可选装饰回调；
    ///     参数依次为 <c>(动作名, 解析后的短标签, 当前设备上下文)</c>。
    /// </summary>
    public Func<string, string, InputDeviceContext, string>? PromptDecorator
    {
        get;
        set;
    }
}
