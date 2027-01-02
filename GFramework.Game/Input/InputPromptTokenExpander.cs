// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using GFramework.Game.Abstractions.Input;

namespace GFramework.Game.Input;

/// <summary>
///     零引擎、零反射、无正则表达式分配的输入提示符令牌展开器：
///     单趟线性扫描本地化模板文本并将 <c>{action:&lt;name&gt;}</c>（或自定义分隔符与前缀）
///     展开为当前输入设备的可读键标或富文本提示标签；支持双分隔符与反斜杠转义、安全处理嵌套分隔符与未知动作回退。
/// </summary>
public sealed class InputPromptTokenExpander
{
    private static readonly InputDeviceContext DefaultKeyboardContext = new(InputDeviceKind.KeyboardMouse);

    private readonly string _openDelimiter;
    private readonly string _closeDelimiter;
    private readonly string _tokenPrefix;
    private readonly StringComparison _prefixComparison;
    private readonly Func<string, string>? _unknownActionFallbackFactory;
    private readonly string? _unknownActionFallback;
    private readonly Func<string, string, InputDeviceContext, string>? _promptDecorator;
    private readonly bool _sameDelimiters;

    /// <summary>获取使用默认 <c>{action:&lt;name&gt;}</c> 语法的共享展开器实例。</summary>
    public static InputPromptTokenExpander Default
    {
        get;
    } = new();

    /// <summary>使用指定或默认配置初始化输入提示符令牌展开器。</summary>
    /// <param name="options">可选语法、装饰器与未知动作回退配置；为空时使用默认 <c>{action:&lt;name&gt;}</c> 语法。</param>
    /// <exception cref="ArgumentException">分隔符为空或 <see cref="InputPromptTokenOptions.TokenPrefix" /> 为 <see langword="null" /> 时抛出。</exception>
    public InputPromptTokenExpander(InputPromptTokenOptions? options = null)
    {
        var effective = options ?? new InputPromptTokenOptions();
        if (string.IsNullOrEmpty(effective.OpenDelimiter))
        {
            throw new ArgumentException("OpenDelimiter cannot be null or empty.", nameof(options));
        }

        if (string.IsNullOrEmpty(effective.CloseDelimiter))
        {
            throw new ArgumentException("CloseDelimiter cannot be null or empty.", nameof(options));
        }

        ArgumentNullException.ThrowIfNull(effective.TokenPrefix, nameof(options));

        _openDelimiter = effective.OpenDelimiter;
        _closeDelimiter = effective.CloseDelimiter;
        _tokenPrefix = effective.TokenPrefix;
        _prefixComparison = effective.PrefixCaseSensitive
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;
        _unknownActionFallbackFactory = effective.UnknownActionFallbackFactory;
        _unknownActionFallback = effective.UnknownActionFallback;
        _promptDecorator = effective.PromptDecorator;
        _sameDelimiters = string.Equals(_openDelimiter, _closeDelimiter, StringComparison.Ordinal);
    }

    /// <summary>获取当前生效的起始分隔符。</summary>
    public string OpenDelimiter => _openDelimiter;

    /// <summary>获取当前生效的结束分隔符。</summary>
    public string CloseDelimiter => _closeDelimiter;

    /// <summary>获取当前生效的动作令牌前缀。</summary>
    public string TokenPrefix => _tokenPrefix;

    /// <summary>
    ///     使用指定设备上下文与动作解析回调展开模板中的输入提示符令牌。
    /// </summary>
    /// <param name="template">待展开的本地化或提示文案模板。</param>
    /// <param name="deviceContext">当前活跃输入设备上下文；为 <see langword="null" /> 时默认视为键鼠设备。</param>
    /// <param name="actionResolver">根据动作名与设备上下文返回短标签的解析委托；返回空或 <see langword="null" /> 时触发未知动作回退。</param>
    /// <returns>展开后的最终展示文本；模板为空或 <see langword="null" /> 时返回空字符串。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="actionResolver" /> 为 <see langword="null" /> 时抛出。</exception>
    public string Expand(
        string? template,
        InputDeviceContext? deviceContext,
        Func<string, InputDeviceContext, string?> actionResolver)
    {
        ArgumentNullException.ThrowIfNull(actionResolver);
        if (string.IsNullOrEmpty(template))
        {
            return string.Empty;
        }

        if (!MayContainTokenOrEscape(template))
        {
            return template;
        }

        var context = deviceContext ?? DefaultKeyboardContext;
        return ExpandCore(template, context, actionResolver);
    }

    /// <summary>
    ///     使用指定输入设备族与动作解析回调展开模板中的输入提示符令牌。
    /// </summary>
    /// <param name="template">待展开的提示文案模板。</param>
    /// <param name="deviceKind">目标输入设备族。</param>
    /// <param name="actionResolver">根据动作名与设备族返回短标签的解析委托。</param>
    /// <returns>展开后的最终展示文本。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="actionResolver" /> 为 <see langword="null" /> 时抛出。</exception>
    public string Expand(
        string? template,
        InputDeviceKind deviceKind,
        Func<string, InputDeviceKind, string?> actionResolver)
    {
        ArgumentNullException.ThrowIfNull(actionResolver);
        return Expand(
            template,
            new InputDeviceContext(deviceKind),
            (actionName, ctx) => actionResolver(actionName, ctx.DeviceKind));
    }

    /// <summary>
    ///     使用无设备上下文参数的动作解析回调展开模板中的输入提示符令牌。
    /// </summary>
    /// <param name="template">待展开的提示文案模板。</param>
    /// <param name="actionResolver">根据动作名返回短标签的解析委托。</param>
    /// <returns>展开后的最终展示文本。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="actionResolver" /> 为 <see langword="null" /> 时抛出。</exception>
    public string Expand(string? template, Func<string, string?> actionResolver)
    {
        ArgumentNullException.ThrowIfNull(actionResolver);
        return Expand(template, DefaultKeyboardContext, (actionName, _) => actionResolver(actionName));
    }

    /// <summary>
    ///     直接从 <see cref="IInputBindingStore" /> 按目标设备上下文选择最佳绑定并展开模板中的输入提示符令牌。
    /// </summary>
    /// <param name="template">待展开的提示文案模板。</param>
    /// <param name="bindingStore">输入绑定存储。</param>
    /// <param name="deviceContext">目标设备上下文；为 <see langword="null" /> 时默认优先键鼠绑定。</param>
    /// <param name="bindingFormatter">可选绑定描述符格式化委托；为空时默认读取 <see cref="InputBindingDescriptor.DisplayName" />。</param>
    /// <returns>展开后的最终展示文本。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bindingStore" /> 为 <see langword="null" /> 时抛出。</exception>
    public string Expand(
        string? template,
        IInputBindingStore bindingStore,
        InputDeviceContext? deviceContext = null,
        Func<InputBindingDescriptor, InputDeviceContext, string?>? bindingFormatter = null)
    {
        ArgumentNullException.ThrowIfNull(bindingStore);
        var context = deviceContext ?? DefaultKeyboardContext;
        return Expand(
            template,
            context,
            (actionName, ctx) => ResolveFromStore(bindingStore, actionName, ctx, bindingFormatter));
    }

    /// <summary>
    ///     结合 <see cref="IInputBindingStore" /> 与 <see cref="IInputDeviceTracker" /> 展开模板中的输入提示符令牌。
    /// </summary>
    /// <param name="template">待展开的提示文案模板。</param>
    /// <param name="bindingStore">输入绑定存储。</param>
    /// <param name="deviceTracker">活跃输入设备追踪器。</param>
    /// <param name="bindingFormatter">可选绑定描述符格式化委托。</param>
    /// <returns>展开后的最终展示文本。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bindingStore" /> 或 <paramref name="deviceTracker" /> 为 <see langword="null" /> 时抛出。</exception>
    public string Expand(
        string? template,
        IInputBindingStore bindingStore,
        IInputDeviceTracker deviceTracker,
        Func<InputBindingDescriptor, InputDeviceContext, string?>? bindingFormatter = null)
    {
        ArgumentNullException.ThrowIfNull(bindingStore);
        ArgumentNullException.ThrowIfNull(deviceTracker);
        return Expand(template, bindingStore, deviceTracker.CurrentDevice, bindingFormatter);
    }

    private bool MayContainTokenOrEscape(string template)
    {
        if (template.Contains(_openDelimiter, StringComparison.Ordinal))
        {
            return true;
        }

        return !_sameDelimiters && template.Contains(_closeDelimiter, StringComparison.Ordinal);
    }

    private string ExpandCore(
        string template,
        InputDeviceContext context,
        Func<string, InputDeviceContext, string?> actionResolver)
    {
        var builder = new StringBuilder(template.Length + 16);
        var pos = 0;
        var length = template.Length;

        while (pos < length)
        {
            if (TryConsumeEscape(template, ref pos, builder))
            {
                continue;
            }

            if (MatchesAt(template, pos, _openDelimiter, StringComparison.Ordinal))
            {
                if (TryExpandTokenAt(template, ref pos, context, actionResolver, builder))
                {
                    continue;
                }

                builder.Append(_openDelimiter);
                pos += _openDelimiter.Length;
                continue;
            }

            builder.Append(template[pos]);
            pos++;
        }

        return builder.ToString();
    }

    private bool TryConsumeEscape(string template, ref int pos, StringBuilder builder)
    {
        if (template[pos] == '\\' && MatchesAt(template, pos + 1, _openDelimiter, StringComparison.Ordinal))
        {
            builder.Append(_openDelimiter);
            pos += 1 + _openDelimiter.Length;
            return true;
        }

        if (MatchesAt(template, pos, _openDelimiter, StringComparison.Ordinal) &&
            MatchesAt(template, pos + _openDelimiter.Length, _openDelimiter, StringComparison.Ordinal))
        {
            builder.Append(_openDelimiter);
            pos += _openDelimiter.Length * 2;
            return true;
        }

        if (!_sameDelimiters &&
            MatchesAt(template, pos, _closeDelimiter, StringComparison.Ordinal) &&
            MatchesAt(template, pos + _closeDelimiter.Length, _closeDelimiter, StringComparison.Ordinal))
        {
            builder.Append(_closeDelimiter);
            pos += _closeDelimiter.Length * 2;
            return true;
        }

        return false;
    }

    private bool TryExpandTokenAt(
        string template,
        ref int pos,
        InputDeviceContext context,
        Func<string, InputDeviceContext, string?> actionResolver,
        StringBuilder builder)
    {
        var prefixStart = pos + _openDelimiter.Length;
        if (!MatchesAt(template, prefixStart, _tokenPrefix, _prefixComparison))
        {
            return false;
        }

        var nameStart = prefixStart + _tokenPrefix.Length;
        var closeIndex = template.IndexOf(_closeDelimiter, nameStart, StringComparison.Ordinal);
        if (closeIndex <= nameStart)
        {
            return false;
        }

        // 若闭合分隔符之前出现嵌套起始分隔符，则放弃外层并让内层令牌按正常线性扫描继续展开。
        var nestedOpen = template.IndexOf(_openDelimiter, nameStart, closeIndex - nameStart, StringComparison.Ordinal);
        if (nestedOpen >= 0)
        {
            return false;
        }

        var nameLength = closeIndex - nameStart;
        if (!IsValidActionName(template, nameStart, nameLength))
        {
            return false;
        }

        var actionName = template[nameStart..closeIndex];
        var resolved = actionResolver(actionName, context);
        if (!string.IsNullOrEmpty(resolved))
        {
            var output = _promptDecorator is not null
                ? _promptDecorator(actionName, resolved, context) ?? string.Empty
                : resolved;
            builder.Append(output);
        }
        else
        {
            AppendFallback(builder, template, pos, closeIndex + _closeDelimiter.Length - pos, actionName);
        }

        pos = closeIndex + _closeDelimiter.Length;
        return true;
    }

    private void AppendFallback(StringBuilder builder, string template, int tokenStart, int tokenLength, string actionName)
    {
        if (_unknownActionFallbackFactory is not null)
        {
            builder.Append(_unknownActionFallbackFactory(actionName) ?? string.Empty);
            return;
        }

        if (_unknownActionFallback is not null)
        {
            builder.Append(_unknownActionFallback);
            return;
        }

        builder.Append(template, tokenStart, tokenLength);
    }

    private static string? ResolveFromStore(
        IInputBindingStore store,
        string actionName,
        InputDeviceContext context,
        Func<InputBindingDescriptor, InputDeviceContext, string?>? bindingFormatter)
    {
        var bindings = store.GetBindings(actionName).Bindings;
        if (bindings.Count == 0)
        {
            return null;
        }

        var preferredDevice = context.DeviceKind == InputDeviceKind.Unknown
            ? InputDeviceKind.KeyboardMouse
            : context.DeviceKind;
        InputBindingDescriptor? selected = null;
        for (var i = 0; i < bindings.Count; i++)
        {
            var candidate = bindings[i];
            if (candidate.BindingKind == InputBindingKind.Unbound)
            {
                continue;
            }

            if (candidate.DeviceKind == preferredDevice)
            {
                selected = candidate;
                break;
            }

            selected ??= candidate;
        }

        if (selected is null)
        {
            return null;
        }

        if (bindingFormatter is not null)
        {
            return bindingFormatter(selected, context);
        }

        return string.IsNullOrWhiteSpace(selected.DisplayName) ? selected.Code : selected.DisplayName;
    }

    private static bool MatchesAt(string source, int index, string value, StringComparison comparison)
    {
        if (value.Length == 0)
        {
            return true;
        }

        if (index < 0 || index + value.Length > source.Length)
        {
            return false;
        }

        return source.AsSpan(index, value.Length).Equals(value.AsSpan(), comparison);
    }

    private static bool IsValidActionName(string source, int startIndex, int length)
    {
        if (length <= 0)
        {
            return false;
        }

        for (var i = 0; i < length; i++)
        {
            var ch = source[startIndex + i];
            if (char.IsWhiteSpace(ch) || char.IsControl(ch))
            {
                return false;
            }
        }

        return true;
    }
}
