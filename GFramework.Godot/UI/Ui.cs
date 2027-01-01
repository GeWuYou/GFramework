// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Localization;
using GFramework.Godot.Typography;

namespace GFramework.Godot.UI;

/// <summary>
///     薄型、主题优先（Theme-First）且构造即安全的原生 Godot <see cref="Control" /> 工厂：
///     直接返回原生 Godot 控件以保持 100% 引擎互操作，并在构造期固化安全滚动边距、受控表单宽度、
///     自动换行与等宽数字约束，消除命令式 UI 样板并杜绝内联样式漂移。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
public static class Ui
{
    /// <summary>创建主题驱动的垂直布局容器。</summary>
    /// <param name="variation">可选强类型主题变体（例如 <c>ThemeVariations.VBoxStandard</c>）。</param>
    /// <param name="expandFill">是否横纵同时展开填充父容器。</param>
    /// <returns>配置完成的 <see cref="VBoxContainer" />。</returns>
    public static VBoxContainer VBox(StringName? variation = null, bool expandFill = false)
    {
        var box = new VBoxContainer();
        ApplyVariationAndFill(box, variation, expandFill);
        return box;
    }

    /// <summary>创建主题驱动的水平布局容器。</summary>
    /// <param name="variation">可选强类型主题变体。</param>
    /// <param name="expandFill">是否横纵同时展开填充父容器。</param>
    /// <param name="alignment">子项主轴对齐方式。</param>
    /// <returns>配置完成的 <see cref="HBoxContainer" />。</returns>
    public static HBoxContainer HBox(
        StringName? variation = null,
        bool expandFill = false,
        BoxContainer.AlignmentMode alignment = BoxContainer.AlignmentMode.Begin)
    {
        var box = new HBoxContainer { Alignment = alignment };
        ApplyVariationAndFill(box, variation, expandFill);
        return box;
    }

    /// <summary>创建主题驱动的面板容器。</summary>
    /// <param name="variation">可选强类型主题变体（例如 <c>ThemeVariations.PanelElevated</c>）。</param>
    /// <param name="expandFill">是否横纵同时展开填充父容器。</param>
    /// <returns>配置完成的 <see cref="PanelContainer" />。</returns>
    public static PanelContainer Panel(StringName? variation = null, bool expandFill = false)
    {
        var panel = new PanelContainer();
        ApplyVariationAndFill(panel, variation, expandFill);
        return panel;
    }

    /// <summary>创建主题驱动的外边距容器。</summary>
    /// <param name="variation">可选强类型主题变体。</param>
    /// <param name="expandFill">是否横纵同时展开填充父容器。</param>
    /// <returns>配置完成的 <see cref="MarginContainer" />。</returns>
    public static MarginContainer Margin(StringName? variation = null, bool expandFill = false)
    {
        var margin = new MarginContainer();
        ApplyVariationAndFill(margin, variation, expandFill);
        return margin;
    }

    /// <summary>创建默认穿透鼠标事件的居中容器（全屏时自动调用 <c>SetAnchorsAndOffsetsPreset</c>）。</summary>
    /// <param name="fullRect">是否原子锚定到父容器全屏区域。</param>
    /// <returns>配置完成的 <see cref="CenterContainer" />。</returns>
    public static CenterContainer Center(bool fullRect = true)
    {
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        if (fullRect)
        {
            center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }

        return center;
    }

    /// <summary>创建不拦截鼠标事件的弹性占位控件。</summary>
    /// <param name="expandX">是否横向占位。</param>
    /// <param name="expandY">是否纵向占位。</param>
    /// <returns>配置完成的占位 <see cref="Control" />。</returns>
    public static Control Spacer(bool expandX = true, bool expandY = false) => new()
    {
        MouseFilter = Control.MouseFilterEnum.Ignore,
        SizeFlagsHorizontal = expandX ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin,
        SizeFlagsVertical = expandY ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin,
    };

    /// <summary>创建带安全内边距与自动换行同步的垂直滚动容器（<c>UIB004</c>）。</summary>
    /// <param name="marginVariation">可选内层边距主题变体。</param>
    /// <param name="body">输出可直接挂载行控件的内部 <see cref="VBoxContainer" />。</param>
    /// <param name="contentVariation">可选内容容器主题变体。</param>
    /// <param name="expandFill">是否横纵展开填充父容器。</param>
    /// <returns>配置完成的 <see cref="UiSafeScroll" />。</returns>
    public static UiSafeScroll SafeScroll(
        StringName? marginVariation,
        out VBoxContainer body,
        StringName? contentVariation = null,
        bool expandFill = true)
    {
        var scroll = UiSafeScroll.Create(marginVariation, contentVariation, expandFill);
        body = scroll.Content;
        return scroll;
    }

    /// <summary>创建主题驱动的单行文本标签。</summary>
    /// <param name="variation">可选主题变体。</param>
    /// <param name="alignment">水平对齐方式。</param>
    /// <param name="text">初始文本。</param>
    /// <returns>配置完成的 <see cref="Label" />。</returns>
    public static Label Label(
        StringName? variation = null,
        HorizontalAlignment alignment = HorizontalAlignment.Left,
        string? text = null)
    {
        var label = new Label
        {
            Text = text ?? string.Empty,
            HorizontalAlignment = alignment,
        };
        if (variation is not null && !variation.IsEmpty)
        {
            label.ThemeTypeVariation = variation;
        }

        return label;
    }

    /// <summary>创建默认开启智能自动换行与水平展开的段落标签（兼容预热测量）。</summary>
    /// <param name="variation">可选主题变体。</param>
    /// <param name="text">初始文本。</param>
    /// <returns>配置完成的自动换行 <see cref="Label" />。</returns>
    public static Label WrappedLabel(StringName? variation = null, string? text = null)
    {
        var label = Label(variation, HorizontalAlignment.Left, text);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return label;
    }

    /// <summary>创建自适应内容高度的自动换行富文本标签。</summary>
    /// <param name="variation">可选主题变体。</param>
    /// <param name="bbcode">可选初始 BBCode 文本。</param>
    /// <returns>配置完成的 <see cref="RichTextLabel" />。</returns>
    public static RichTextLabel WrappedRichText(StringName? variation = null, string? bbcode = null)
    {
        var rtl = new RichTextLabel
        {
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Text = bbcode ?? string.Empty,
        };
        if (variation is not null && !variation.IsEmpty)
        {
            rtl.ThemeTypeVariation = variation;
        }

        return rtl;
    }

    /// <summary>创建适用于 HUD 计时器/资源计数的等宽数字标签，并可选按样例文本锁定稳定最小宽度。</summary>
    /// <param name="variation">可选等宽数字主题变体。</param>
    /// <param name="alignment">水平对齐方式（默认右对齐）。</param>
    /// <param name="sampleTextForMinWidth">可选用于预锁最小宽度的最宽样例字符串（如 <c>"99:59:59"</c>）。</param>
    /// <param name="fontFile">可选物理字体文件（传入时自动构建带 <c>tnum=1</c> 的单层变体）。</param>
    /// <returns>配置完成的等宽数字 <see cref="Label" />。</returns>
    public static Label TabularLabel(
        StringName? variation = null,
        HorizontalAlignment alignment = HorizontalAlignment.Right,
        string? sampleTextForMinWidth = null,
        FontFile? fontFile = null)
    {
        var label = Label(variation, alignment);
        if (fontFile is not null)
        {
            var tabularFont = FontRoleFactory.CreateTabularRole(fontFile);
            label.AddThemeFontOverride("font", tabularFont);
        }

        if (!string.IsNullOrEmpty(sampleTextForMinWidth))
        {
            void RefreshSampleWidth()
            {
                if (GodotObject.IsInstanceValid(label))
                {
                    LockWidthToSample(label, sampleTextForMinWidth);
                }
            }

            if (label.IsInsideTree())
            {
                RefreshSampleWidth();
            }

            label.TreeEntered += RefreshSampleWidth;
            label.ThemeChanged += RefreshSampleWidth;
        }

        return label;
    }

    /// <summary>按给定最宽样例文本测量并锁定 <see cref="Label" /> 的水平最小宽度，防止高频数字跳动引发父容器重排。</summary>
    /// <param name="label">目标标签。</param>
    /// <param name="sampleText">最宽样例字符串（如 <c>"999,999"</c>）。</param>
    /// <param name="extraPaddingPx">额外安全宽容像素（默认 <c>4f</c>）。</param>
    public static void LockWidthToSample(Label label, string sampleText, float extraPaddingPx = 4f)
    {
        ArgumentNullException.ThrowIfNull(label);
        if (string.IsNullOrEmpty(sampleText))
        {
            return;
        }

        var font = label.GetThemeFont("font");
        var fontSize = label.GetThemeFontSize("font_size");
        if (font is null || fontSize <= 0)
        {
            return;
        }

        var measured = font.GetStringSize(sampleText, label.HorizontalAlignment, -1f, fontSize).X;
        var lockedX = MathF.Ceiling(MathF.Max(0f, measured) + MathF.Max(0f, extraPaddingPx));
        label.CustomMinimumSize = new Vector2(MathF.Max(label.CustomMinimumSize.X, lockedX), label.CustomMinimumSize.Y);
    }

    /// <summary>创建主题驱动按钮并可选挂载点击回调。</summary>
    /// <param name="variation">可选强类型主题变体。</param>
    /// <param name="text">初始按钮文案。</param>
    /// <param name="onPressed">可选点击回调。</param>
    /// <param name="minSize">可选最小逻辑尺寸。</param>
    /// <param name="toggleMode">是否开启切换开关模式。</param>
    /// <returns>配置完成的 <see cref="Button" />。</returns>
    public static Button Button(
        StringName? variation = null,
        string? text = null,
        Action? onPressed = null,
        Vector2? minSize = null,
        bool toggleMode = false)
    {
        var button = new Button
        {
            Text = text ?? string.Empty,
            ToggleMode = toggleMode,
        };
        if (variation is not null && !variation.IsEmpty)
        {
            button.ThemeTypeVariation = variation;
        }

        if (minSize.HasValue)
        {
            button.CustomMinimumSize = GodotControlAnchors.SanitizeSize(minSize.Value);
        }

        if (onPressed is not null)
        {
            button.Pressed += onPressed;
        }

        return button;
    }

    /// <summary>创建受控安全下拉选项控件（自动禁用 <c>FitToLongestItem</c>、启用省略号截断、限制弹窗高度并同步选中项提示）。</summary>
    /// <param name="width">期望受控宽度（像素，默认 <c>220f</c>）。</param>
    /// <param name="onSelected">可选选中变更回调。</param>
    /// <param name="variation">可选主题变体。</param>
    /// <returns>配置完成的 <see cref="OptionButton" />。</returns>
    public static OptionButton Dropdown(
        float width = 220f,
        Action<int>? onSelected = null,
        StringName? variation = null)
    {
        var option = new OptionButton();
        if (variation is not null && !variation.IsEmpty)
        {
            option.ThemeTypeVariation = variation;
        }

        SafeOptionButton.Configure(option, width);
        if (onSelected is not null)
        {
            option.ItemSelected += index => onSelected((int)index);
        }

        return option;
    }

    /// <summary>在父容器中追加受控两列表单行，并可选通过 <see cref="UiSubscriptionScope" /> 绑定语言切换自动刷新。</summary>
    /// <param name="parent">父容器。</param>
    /// <param name="labelOrKey">标签文本或本地化键。</param>
    /// <param name="editor">右侧交互控件。</param>
    /// <param name="scope">可选订阅生命周期作用域（传入时结合 <paramref name="localization" /> 自动刷新译文）。</param>
    /// <param name="localization">可选本地化服务。</param>
    /// <param name="role">右侧控件的表单宽度角色。</param>
    /// <param name="rowVariation">可选行容器主题变体。</param>
    /// <param name="labelVariation">可选标签主题变体。</param>
    /// <returns>创建并已挂载的行容器与左侧标签。</returns>
    public static (HBoxContainer Row, Label Label) FormRow(
        Node parent,
        string labelOrKey,
        Control editor,
        UiSubscriptionScope? scope = null,
        ILocalizationService? localization = null,
        FormFieldRole role = FormFieldRole.BoundedControl,
        StringName? rowVariation = null,
        StringName? labelVariation = null)
    {
        ArgumentNullException.ThrowIfNull(parent);
        var initialText = localization is not null ? ResolveLocalizedText(localization, labelOrKey) : labelOrKey;
        var (row, label) = UiFormField.Create(initialText, editor, role, rowVariation, labelVariation);
        parent.AddChild(row);
        if (scope is not null && localization is not null)
        {
            scope.AddRebindable(() =>
            {
                void OnLocaleChanged(object? sender, LocaleChangedEventArgs args)
                {
                    if (GodotObject.IsInstanceValid(label))
                    {
                        label.Text = ResolveLocalizedText(localization, labelOrKey);
                    }
                }

                var refreshedText = ResolveLocalizedText(localization, labelOrKey);
                localization.LocaleChanged += OnLocaleChanged;
                if (GodotObject.IsInstanceValid(label))
                {
                    label.Text = refreshedText;
                }

                return new ActionDisposable(() => localization.LocaleChanged -= OnLocaleChanged);
            });
        }

        return (row, label);
    }

    private static string ResolveLocalizedText(ILocalizationService localization, string key) =>
        localization.TryGet(key, out var text) ? text : localization.Get(key);

    private static void ApplyVariationAndFill(Control control, StringName? variation, bool expandFill)
    {
        if (variation is not null && !variation.IsEmpty)
        {
            control.ThemeTypeVariation = variation;
        }

        if (expandFill)
        {
            control.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            control.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        }
    }
}
