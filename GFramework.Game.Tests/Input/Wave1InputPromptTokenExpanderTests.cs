// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

namespace GFramework.Game.Tests.Input;

/// <summary>
///     验证无头输入提示符令牌展开器 <see cref="InputPromptTokenExpander" /> 的默认/自定义语法、
///     转义、嵌套分隔符处理、未知动作回退、富文本装饰器与 <see cref="IInputBindingStore" /> 集成契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1InputPromptTokenExpanderTests
{
    /// <summary>验证默认 {action:&lt;name&gt;} 令牌在不同输入设备下正确展开并保留普通格式化占位符。</summary>
    [Test]
    public void Expand_DefaultSyntax_ShouldResolveByDeviceAndPreserveCompositeFormatPlaceholders()
    {
        var expander = InputPromptTokenExpander.Default;
        var template = "Press {action:interact} or {ACTION:dash} ({0}%)";

        var kbText = expander.Expand(template, InputDeviceKind.KeyboardMouse, ResolveSampleAction);
        var padText = expander.Expand(template, InputDeviceKind.Gamepad, ResolveSampleAction);
        var defaultDeviceText = expander.Expand(
            template,
            deviceContext: null,
            static (name, ctx) => ResolveSampleAction(name, ctx.DeviceKind));

        var plain = "No tokens here";
        var plainResult = expander.Expand(plain, static _ => "X");

        Assert.Multiple(() =>
        {
            Assert.That(kbText, Is.EqualTo("Press E or Space ({0}%)"));
            Assert.That(padText, Is.EqualTo("Press A or RT ({0}%)"));
            Assert.That(defaultDeviceText, Is.EqualTo("Press E or Space ({0}%)"));
            Assert.That(plainResult, Is.SameAs(plain));
            Assert.That(expander.Expand(template: null, static _ => "X"), Is.EqualTo(string.Empty));
            Assert.That(expander.Expand(string.Empty, static _ => "X"), Is.EqualTo(string.Empty));
        });
    }

    /// <summary>验证双分隔符转义、反斜杠转义、嵌套分隔符及非法/未闭合占位符的安全处理。</summary>
    [Test]
    public void Expand_EscapesNestedAndMalformedTokens_ShouldNeverThrowOrCorruptText()
    {
        var expander = InputPromptTokenExpander.Default;

        var doubled = expander.Expand("Literal {{action:interact}} and {action:interact}", ResolveKeyboardOnly);
        var backslashed = expander.Expand(@"Literal \{action:interact} path C:\game\save", ResolveKeyboardOnly);
        var nestedNonToken = expander.Expand("Outer {group {action:interact}}", ResolveKeyboardOnly);
        var nestedMalformed = expander.Expand("{action:outer {action:interact}}", ResolveKeyboardOnly);
        var malformed = expander.Expand("Unclosed {action:interact empty {action:} space {action:a b}", ResolveKeyboardOnly);

        Assert.Multiple(() =>
        {
            Assert.That(doubled, Is.EqualTo("Literal {action:interact} and E"));
            Assert.That(backslashed, Is.EqualTo(@"Literal {action:interact} path C:\game\save"));
            Assert.That(nestedNonToken, Is.EqualTo("Outer {group E}"));
            Assert.That(nestedMalformed, Is.EqualTo("{action:outer E}"));
            Assert.That(malformed, Is.EqualTo("Unclosed {action:interact empty {action:} space {action:a b}"));
        });
    }

    /// <summary>验证自定义分隔符/前缀、大小写敏感选项、富文本装饰器与未知动作回退优先级。</summary>
    [Test]
    public void Expand_CustomOptionsDecoratorAndFallbacks_ShouldApplyConfiguredRules()
    {
        var richExpander = new InputPromptTokenExpander(new InputPromptTokenOptions
        {
            OpenDelimiter = "[[",
            CloseDelimiter = "]]",
            TokenPrefix = "key:",
            PrefixCaseSensitive = true,
            UnknownActionFallback = "UNBOUND",
            PromptDecorator = static (_, label, ctx) =>
                ctx.DeviceKind == InputDeviceKind.Gamepad ? $"[b]({label})[/b]" : $"[b][{label}][/b]",
        });

        var factoryExpander = new InputPromptTokenExpander(new InputPromptTokenOptions
        {
            UnknownActionFallback = "IGNORED",
            UnknownActionFallbackFactory = static name => $"<{name}>",
        });

        var symmetricExpander = new InputPromptTokenExpander(new InputPromptTokenOptions
        {
            OpenDelimiter = "%",
            CloseDelimiter = "%",
            TokenPrefix = string.Empty,
        });

        var kbExpanded = richExpander.Expand(
            "Hit [[key:interact]] / [[KEY:interact]] / [[key:missing]] / [[[[key:interact]]]]",
            new InputDeviceContext(InputDeviceKind.KeyboardMouse),
            static (name, ctx) => ResolveSampleAction(name, ctx.DeviceKind));
        var padExpanded = richExpander.Expand(
            "Hit [[key:interact]]",
            new InputDeviceContext(InputDeviceKind.Gamepad),
            static (name, ctx) => ResolveSampleAction(name, ctx.DeviceKind));
        var factoryResult = factoryExpander.Expand("Missing {action:unknown_cmd}", ResolveKeyboardOnly);
        var defaultFallback = InputPromptTokenExpander.Default.Expand("Missing {action:unknown_cmd}", ResolveKeyboardOnly);
        var symmetricResult = symmetricExpander.Expand("100%% %interact%", ResolveKeyboardOnly);

        Assert.Multiple(() =>
        {
            Assert.That(kbExpanded, Is.EqualTo("Hit [b][E][/b] / [[KEY:interact]] / UNBOUND / [[key:interact]]"));
            Assert.That(padExpanded, Is.EqualTo("Hit [b](A)[/b]"));
            Assert.That(factoryResult, Is.EqualTo("Missing <unknown_cmd>"));
            Assert.That(defaultFallback, Is.EqualTo("Missing {action:unknown_cmd}"));
            Assert.That(symmetricResult, Is.EqualTo("100% E"));
            Assert.Throws<ArgumentException>(() => _ = new InputPromptTokenExpander(new InputPromptTokenOptions { OpenDelimiter = string.Empty }));
            Assert.Throws<ArgumentException>(() => _ = new InputPromptTokenExpander(new InputPromptTokenOptions { CloseDelimiter = string.Empty }));
            Assert.Throws<ArgumentNullException>(() => _ = new InputPromptTokenExpander(new InputPromptTokenOptions { TokenPrefix = null! }));
        });
    }

    /// <summary>验证直接结合 InputBindingStore 与 InputDeviceTracker 时按设备切换、改键与跨设备回退工作。</summary>
    [Test]
    public void Expand_WithInputBindingStoreAndDeviceTracker_ShouldFollowActiveDeviceAndRebinds()
    {
        var defaults = new InputBindingSnapshot(
        [
            new InputActionBinding(
                "interact",
                [
                    new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:69", "E"),
                    new InputBindingDescriptor(InputDeviceKind.Gamepad, InputBindingKind.GamepadButton, "joy-button:0", "A"),
                ]),
            new InputActionBinding(
                "quicksave",
                [
                    new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:4194336", "F5"),
                ]),
        ]);

        var store = new InputBindingStore(defaults);
        var tracker = new InputDeviceTracker();
        var expander = InputPromptTokenExpander.Default;

        tracker.Update(new InputDeviceContext(InputDeviceKind.KeyboardMouse));
        var kbPrompt = expander.Expand("Press {action:interact} / {action:quicksave}", store, tracker);

        tracker.Update(new InputDeviceContext(InputDeviceKind.Gamepad, deviceIndex: 0, deviceName: "Xbox Controller"));
        var padPrompt = expander.Expand("Press {action:interact} / {action:quicksave}", store, tracker);

        store.TrySetPrimaryBinding(
            "interact",
            new InputBindingDescriptor(InputDeviceKind.KeyboardMouse, InputBindingKind.Key, "key:70", "F"));
        tracker.Update(new InputDeviceContext(InputDeviceKind.KeyboardMouse));
        var reboundPrompt = expander.Expand("Press {action:interact}", store, tracker);

        Assert.Multiple(() =>
        {
            Assert.That(kbPrompt, Is.EqualTo("Press E / F5"));
            Assert.That(padPrompt, Is.EqualTo("Press A / F5"));
            Assert.That(reboundPrompt, Is.EqualTo("Press F"));
        });
    }

    /// <summary>验证面对大量未闭合与嵌套畸形 {action: 前缀时保持单趟线性扫描且尾部合法令牌仍能准确展开。</summary>
    [Test]
    public void Expand_ManyUnclosedAndNestedMalformedTokens_ShouldStayLinearAndExpandTrailingValidToken()
    {
        const int repeatCount = 10_000;
        var prefix = string.Concat(Enumerable.Repeat("{action:", repeatCount));
        var unclosedOnly = prefix + "unterminated";
        var nestedWithTrailingValid = prefix + "{action:interact}";

        var unclosedResult = InputPromptTokenExpander.Default.Expand(unclosedOnly, ResolveKeyboardOnly);
        var trailingResult = InputPromptTokenExpander.Default.Expand(nestedWithTrailingValid, ResolveKeyboardOnly);

        Assert.Multiple(() =>
        {
            Assert.That(unclosedResult, Is.EqualTo(unclosedOnly));
            Assert.That(trailingResult, Is.EqualTo(prefix + "E"));
        });
    }

    private static string? ResolveKeyboardOnly(string actionName) =>
        ResolveSampleAction(actionName, InputDeviceKind.KeyboardMouse);

    private static string? ResolveSampleAction(string actionName, InputDeviceKind deviceKind) => (actionName, deviceKind) switch
    {
        ("interact", InputDeviceKind.Gamepad) => "A",
        ("interact", _) => "E",
        ("dash", InputDeviceKind.Gamepad) => "RT",
        ("dash", _) => "Space",
        _ => null,
    };
}
