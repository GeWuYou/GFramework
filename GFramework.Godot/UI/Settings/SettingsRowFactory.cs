// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     统一构建常见 Godot 设置项行控件（分组标题、开关、滑条、下拉选项、动作按钮与自定义控件行）的工厂，
///     保持不同设置分组之间的对齐规范与主题一致性，并返回行标签（<see cref="Label" />）与交互控件句柄以支持运行期本地化文案刷新。
/// </summary>
/// <param name="options">可选的尺寸与主题变体配置。</param>
public sealed class SettingsRowFactory(SettingsRowFactoryOptions? options = null)
{
    private readonly SettingsRowFactoryOptions _options = options ?? new SettingsRowFactoryOptions();

    /// <summary>获取当前工厂生效的布局配置。</summary>
    public SettingsRowFactoryOptions Options => _options;

    /// <summary>将浮点比例（例如 <c>0.0..1.0</c>）格式化为整数百分比文本（如 <c>"80%"</c>）。</summary>
    /// <param name="ratio">原始比例值。</param>
    /// <returns>格式化后的百分比字符串。</returns>
    public static string FormatPercentage(double ratio)
    {
        var safe = double.IsFinite(ratio) ? ratio : 0d;
        var percent = (int)Math.Round(safe * 100d, MidpointRounding.AwayFromZero);
        return string.Create(CultureInfo.InvariantCulture, $"{percent}%");
    }

    /// <summary>将数值格式化为固定小数位文本。</summary>
    /// <param name="value">原始数值。</param>
    /// <param name="decimals">保留小数位数（夹取至 <c>[0, 4]</c>）。</param>
    /// <returns>不变区域格式化的数值字符串。</returns>
    public static string FormatDecimal(double value, int decimals = 2)
    {
        var safe = double.IsFinite(value) ? value : 0d;
        var clamped = Math.Clamp(decimals, 0, 4);
        return safe.ToString(string.Create(CultureInfo.InvariantCulture, $"F{clamped}"), CultureInfo.InvariantCulture);
    }

    /// <summary>将滑条输入值夹取并对齐到合法范围 <c>[min, max]</c>。</summary>
    /// <param name="value">待夹取数值。</param>
    /// <param name="min">最小值。</param>
    /// <param name="max">最大值。</param>
    /// <returns>处于 <c>[min, max]</c> 内的有限数值。</returns>
    /// <exception cref="ArgumentException">当 <paramref name="min" /> 大于 <paramref name="max" /> 或包含非有限值时抛出。</exception>
    public static double ClampSliderValue(double value, double min, double max)
    {
        if (!double.IsFinite(min) || !double.IsFinite(max) || min > max)
        {
            throw new ArgumentException("Slider range must be finite with min <= max.", nameof(min));
        }

        if (!double.IsFinite(value))
        {
            return min;
        }

        return Math.Clamp(value, min, max);
    }

    /// <summary>创建用于分隔设置子组的标题标签。</summary>
    /// <param name="title">分组标题文本。</param>
    /// <returns>配置好的 <see cref="Label" /> 控件。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public Label CreateSectionHeader(string title)
    {
        ArgumentNullException.ThrowIfNull(title);
        var label = new Label
        {
            Text = title,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        ApplyThemeVariation(label, _options.SectionHeaderVariation, _options.SectionHeaderVariationName);

        return label;
    }

    /// <summary>创建带布尔开关（<see cref="CheckButton" />）的设置行。</summary>
    /// <param name="label">设置项展示标签。</param>
    /// <param name="initialValue">初始开关状态。</param>
    /// <param name="onChanged">状态切换时的回调。</param>
    /// <param name="tooltip">可选悬停提示文本。</param>
    /// <returns>行容器、标题 <see cref="Label" /> 与内部 <see cref="CheckButton" /> 控件。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public (HBoxContainer Row, Label Label, CheckButton Toggle) CreateToggleRow(
        string label,
        bool initialValue,
        Action<bool> onChanged,
        string? tooltip = null)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        var toggle = new CheckButton
        {
            ButtonPressed = initialValue,
            TooltipText = tooltip ?? string.Empty,
        };
        toggle.Toggled += pressed => onChanged(pressed);
        var (row, titleLabel) = CreateCustomRow(label, toggle, tooltip);
        return (row, titleLabel, toggle);
    }

    /// <summary>创建带水平滑条（<see cref="HSlider" />）与实时数值读数的设置行。</summary>
    /// <param name="spec">滑条规格配置。</param>
    /// <returns>行容器、标题 <see cref="Label" />、滑条与数值读数标签。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public (HBoxContainer Row, Label Label, HSlider Slider, Label ValueLabel) CreateSliderRow(SettingsSliderRowSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (spec.OnChanged is null)
        {
            throw new ArgumentException("SettingsSliderRowSpec.OnChanged cannot be null.", nameof(spec));
        }

        if (!double.IsFinite(spec.Step) || spec.Step <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(spec), "Slider step must be a positive finite number.");
        }

        var clampedInitial = ClampSliderValue(spec.InitialValue, spec.Min, spec.Max);
        var formatter = spec.ValueFormatter ?? (static v => FormatDecimal(v));

        var editorBox = new HBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(_options.ControlMinWidth, 0f),
        };
        ApplyEditorContainerStyle(editorBox);

        var slider = new HSlider
        {
            MinValue = spec.Min,
            MaxValue = spec.Max,
            Step = spec.Step,
            Value = clampedInitial,
            Scrollable = _options.SliderScrollable,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            TooltipText = spec.Tooltip ?? string.Empty,
        };

        var valueLabel = new Label
        {
            Text = formatter(clampedInitial),
            HorizontalAlignment = HorizontalAlignment.Right,
            CustomMinimumSize = new Vector2(_options.SliderValueMinWidth, 0f),
        };

        slider.ValueChanged += newValue =>
        {
            valueLabel.Text = formatter(newValue);
            spec.OnChanged(newValue);
        };

        editorBox.AddChild(slider);
        editorBox.AddChild(valueLabel);

        var (row, titleLabel) = CreateCustomRow(spec.Label, editorBox, spec.Tooltip);
        return (row, titleLabel, slider, valueLabel);
    }

    /// <summary>创建带下拉选项列表（<see cref="OptionButton" />）的设置行。</summary>
    /// <param name="label">设置项展示标签。</param>
    /// <param name="items">选项展示文本列表。</param>
    /// <param name="selectedIndex">初始选中索引。</param>
    /// <param name="onSelected">选择变更时的回调。</param>
    /// <param name="tooltip">可选悬停提示文本。</param>
    /// <returns>行容器、标题 <see cref="Label" /> 与内部 <see cref="OptionButton" /> 控件。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public (HBoxContainer Row, Label Label, OptionButton Option) CreateOptionRow(
        string label,
        IReadOnlyList<string> items,
        int selectedIndex,
        Action<int> onSelected,
        string? tooltip = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(onSelected);

        var option = CreateConfiguredOptionButton(items, selectedIndex, onSelected, tooltip);
        var (row, titleLabel) = CreateCustomRow(label, option, tooltip);
        return (row, titleLabel, option);
    }

    /// <summary>创建带单个动作按钮（<see cref="Button" />）的设置行。</summary>
    /// <param name="label">设置项展示标签。</param>
    /// <param name="buttonText">按钮展示文本。</param>
    /// <param name="onPressed">按钮点击回调。</param>
    /// <param name="tooltip">可选悬停提示文本。</param>
    /// <returns>行容器、标题 <see cref="Label" /> 与内部 <see cref="Button" /> 控件。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public (HBoxContainer Row, Label Label, Button Button) CreateActionRow(
        string label,
        string buttonText,
        Action onPressed,
        string? tooltip = null)
    {
        ArgumentNullException.ThrowIfNull(onPressed);
        var button = new Button
        {
            Text = buttonText ?? string.Empty,
            CustomMinimumSize = new Vector2(_options.ControlMinWidth, 0f),
            TooltipText = tooltip ?? string.Empty,
        };
        button.Pressed += onPressed;
        var (row, titleLabel) = CreateCustomRow(label, button, tooltip);
        return (row, titleLabel, button);
    }

    /// <summary>创建左标签、右自定义编辑控件的标准两列设置行。</summary>
    /// <param name="label">设置项展示标签。</param>
    /// <param name="editorControl">右侧交互控件。</param>
    /// <param name="tooltip">可选悬停提示文本。</param>
    /// <returns>装配完成的 <see cref="HBoxContainer" /> 与左侧标题 <see cref="Label" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public (HBoxContainer Row, Label Label) CreateCustomRow(string label, Control editorControl, string? tooltip = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(editorControl);

        var row = new HBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, _options.RowMinHeight),
            TooltipText = tooltip ?? string.Empty,
        };
        ApplyRowContainerStyle(row);

        var titleLabel = new Label
        {
            Text = label,
            CustomMinimumSize = new Vector2(_options.LabelMinWidth, 0f),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            TooltipText = tooltip ?? string.Empty,
        };
        ApplyThemeVariation(titleLabel, _options.RowLabelVariation, _options.RowLabelVariationName);

        row.AddChild(titleLabel);
        row.AddChild(editorControl);
        return (row, titleLabel);
    }

    /// <summary>
    ///     使用 <see cref="SettingsRowFactoryOptions.RowWrapper" /> 包装指定行控件；未配置包装委托时原样返回。
    /// </summary>
    /// <param name="row">原始行控件。</param>
    /// <returns>包装后的外层控件或原始行控件。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="row" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Wraps live Godot Control nodes.")]
    public Control WrapRow(Control row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return _options.RowWrapper?.Invoke(row) ?? row;
    }

    /// <summary>
    ///     创建支持可选副标题/提示说明以及自定义卡片外层包装（<see cref="SettingsRowFactoryOptions.RowWrapper" />）的自定义设置行。
    /// </summary>
    /// <param name="label">主标题展示文本。</param>
    /// <param name="editorControl">右侧交互控件。</param>
    /// <param name="subtitle">可选显示在主标题下方的副标题/说明文本。</param>
    /// <param name="tooltip">可选悬停提示文本。</param>
    /// <returns>包装后的根节点、内部水平行容器、主标题标签以及可选副标题标签。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public (Control Root, HBoxContainer Row, Label Label, Label? SubtitleLabel) CreateLabeledRow(
        string label,
        Control editorControl,
        string? subtitle = null,
        string? tooltip = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(editorControl);

        var row = new HBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, _options.RowMinHeight),
            TooltipText = tooltip ?? string.Empty,
        };
        ApplyRowContainerStyle(row);

        var titleLabel = new Label
        {
            Text = label,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            TooltipText = tooltip ?? string.Empty,
        };
        ApplyThemeVariation(titleLabel, _options.RowLabelVariation, _options.RowLabelVariationName);

        Label? subtitleLabel = null;
        if (string.IsNullOrWhiteSpace(subtitle))
        {
            titleLabel.CustomMinimumSize = new Vector2(_options.LabelMinWidth, 0f);
            row.AddChild(titleLabel);
        }
        else
        {
            var labelColumn = new VBoxContainer
            {
                CustomMinimumSize = new Vector2(_options.LabelMinWidth, 0f),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            };
            ApplyLabelColumnStyle(labelColumn);
            subtitleLabel = new Label
            {
                Text = subtitle,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                TooltipText = tooltip ?? string.Empty,
            };
            ApplyThemeVariation(subtitleLabel, _options.SubtitleLabelVariation, _options.SubtitleLabelVariationName);

            labelColumn.AddChild(titleLabel);
            labelColumn.AddChild(subtitleLabel);
            row.AddChild(labelColumn);
        }

        row.AddChild(editorControl);
        return (WrapRow(row), row, titleLabel, subtitleLabel);
    }

    /// <summary>创建支持可选副标题与自定义卡片包装的布尔开关设置行。</summary>
    /// <param name="label">主标题文本。</param>
    /// <param name="initialValue">初始开关状态。</param>
    /// <param name="onChanged">切换回调。</param>
    /// <param name="subtitle">可选副标题/提示说明文本。</param>
    /// <param name="tooltip">可选悬停提示文本。</param>
    /// <returns>包装后的根节点、行容器、主标题标签、可选副标题标签与开关控件。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public (Control Root, HBoxContainer Row, Label Label, Label? SubtitleLabel, CheckButton Toggle) CreateToggleRowWithHint(
        string label,
        bool initialValue,
        Action<bool> onChanged,
        string? subtitle = null,
        string? tooltip = null)
    {
        ArgumentNullException.ThrowIfNull(onChanged);
        var toggle = new CheckButton
        {
            ButtonPressed = initialValue,
            TooltipText = tooltip ?? string.Empty,
        };
        toggle.Toggled += pressed => onChanged(pressed);
        var (root, row, titleLabel, subtitleLabel) = CreateLabeledRow(label, toggle, subtitle, tooltip);
        return (root, row, titleLabel, subtitleLabel, toggle);
    }

    /// <summary>创建支持可选副标题（来自 <see cref="SettingsSliderRowSpec.Subtitle" />）与自定义卡片包装的滑条设置行。</summary>
    /// <param name="spec">滑条规格配置。</param>
    /// <returns>包装后的根节点、行容器、主标题标签、可选副标题标签、滑条控件与数值读数标签。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public (Control Root, HBoxContainer Row, Label Label, Label? SubtitleLabel, HSlider Slider, Label ValueLabel) CreateSliderRowWithHint(
        SettingsSliderRowSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (spec.OnChanged is null)
        {
            throw new ArgumentException("SettingsSliderRowSpec.OnChanged cannot be null.", nameof(spec));
        }

        if (!double.IsFinite(spec.Step) || spec.Step <= 0d)
        {
            throw new ArgumentOutOfRangeException(nameof(spec), "Slider step must be a positive finite number.");
        }

        var clampedInitial = ClampSliderValue(spec.InitialValue, spec.Min, spec.Max);
        var formatter = spec.ValueFormatter ?? (static v => FormatDecimal(v));

        var editorBox = new HBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(_options.ControlMinWidth, 0f),
        };
        ApplyEditorContainerStyle(editorBox);

        var slider = new HSlider
        {
            MinValue = spec.Min,
            MaxValue = spec.Max,
            Step = spec.Step,
            Value = clampedInitial,
            Scrollable = _options.SliderScrollable,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            TooltipText = spec.Tooltip ?? string.Empty,
        };

        var valueLabel = new Label
        {
            Text = formatter(clampedInitial),
            HorizontalAlignment = HorizontalAlignment.Right,
            CustomMinimumSize = new Vector2(_options.SliderValueMinWidth, 0f),
        };

        slider.ValueChanged += newValue =>
        {
            valueLabel.Text = formatter(newValue);
            spec.OnChanged(newValue);
        };

        editorBox.AddChild(slider);
        editorBox.AddChild(valueLabel);

        var (root, row, titleLabel, subtitleLabel) = CreateLabeledRow(spec.Label, editorBox, spec.Subtitle, spec.Tooltip);
        return (root, row, titleLabel, subtitleLabel, slider, valueLabel);
    }

    /// <summary>创建支持可选副标题与自定义卡片包装的下拉选项设置行。</summary>
    /// <param name="label">主标题文本。</param>
    /// <param name="items">选项展示文本列表。</param>
    /// <param name="selectedIndex">初始选中索引。</param>
    /// <param name="onSelected">选择变更回调。</param>
    /// <param name="subtitle">可选副标题/提示说明文本。</param>
    /// <param name="tooltip">可选悬停提示文本。</param>
    /// <returns>包装后的根节点、行容器、主标题标签、可选副标题标签与下拉控件。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public (Control Root, HBoxContainer Row, Label Label, Label? SubtitleLabel, OptionButton Option) CreateOptionRowWithHint(
        string label,
        IReadOnlyList<string> items,
        int selectedIndex,
        Action<int> onSelected,
        string? subtitle = null,
        string? tooltip = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(onSelected);

        var option = CreateConfiguredOptionButton(items, selectedIndex, onSelected, tooltip);
        var (root, row, titleLabel, subtitleLabel) = CreateLabeledRow(label, option, subtitle, tooltip);
        return (root, row, titleLabel, subtitleLabel, option);
    }

    /// <summary>创建支持可选副标题与自定义卡片包装的动作按钮设置行。</summary>
    /// <param name="label">主标题文本。</param>
    /// <param name="buttonText">按钮展示文本。</param>
    /// <param name="onPressed">点击回调。</param>
    /// <param name="subtitle">可选副标题/提示说明文本。</param>
    /// <param name="tooltip">可选悬停提示文本。</param>
    /// <returns>包装后的根节点、行容器、主标题标签、可选副标题标签与按钮控件。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public (Control Root, HBoxContainer Row, Label Label, Label? SubtitleLabel, Button Button) CreateActionRowWithHint(
        string label,
        string buttonText,
        Action onPressed,
        string? subtitle = null,
        string? tooltip = null)
    {
        ArgumentNullException.ThrowIfNull(onPressed);
        var button = new Button
        {
            Text = buttonText ?? string.Empty,
            CustomMinimumSize = new Vector2(_options.ControlMinWidth, 0f),
            TooltipText = tooltip ?? string.Empty,
        };
        button.Pressed += onPressed;
        var (root, row, titleLabel, subtitleLabel) = CreateLabeledRow(label, button, subtitle, tooltip);
        return (root, row, titleLabel, subtitleLabel, button);
    }

    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    private OptionButton CreateConfiguredOptionButton(
        IReadOnlyList<string> items,
        int selectedIndex,
        Action<int> onSelected,
        string? tooltip)
    {
        var option = new OptionButton
        {
            TooltipText = tooltip ?? string.Empty,
        };
        SafeOptionButton.Configure(
            option,
            width: _options.ControlMinWidth,
            maxPopupViewportRatio: _options.OptionMaxPopupViewportRatio,
            maxPopupHeight: _options.OptionMaxPopupHeight,
            fitToLongestItem: _options.OptionFitToLongestItem,
            expandFill: _options.OptionExpandFill,
            syncSelectedTooltip: string.IsNullOrWhiteSpace(tooltip));

        for (var i = 0; i < items.Count; i++)
        {
            option.AddItem(items[i] ?? string.Empty, i);
        }

        if (items.Count > 0)
        {
            option.Selected = Math.Clamp(selectedIndex, 0, items.Count - 1);
            if (string.IsNullOrWhiteSpace(tooltip))
            {
                SafeOptionButton.SyncSelectedItemTooltip(option);
            }
        }

        option.ItemSelected += index => onSelected((int)index);
        return option;
    }

    /// <summary>
    ///     判定副标题标签列容器是否应回退写入内联 <c>separation=2</c> 常量覆写（纯托管可测试辅助）：
    ///     当配置了标签列容器变体或副标题主题变体时跳过内联覆写，交由项目主题变体统一控制间距。
    /// </summary>
    /// <param name="labelColumnVariation">标签列容器字符串变体名称。</param>
    /// <param name="hasLabelColumnVariationName">是否配置了非空标签列容器 <see cref="StringName" /> 变体。</param>
    /// <param name="subtitleLabelVariation">副标题标签字符串变体名称。</param>
    /// <param name="hasSubtitleLabelVariationName">是否配置了非空副标题标签 <see cref="StringName" /> 变体。</param>
    /// <returns>均未配置主题变体、需要应用默认内联 <c>separation=2</c> 时返回 <see langword="true" />。</returns>
    internal static bool ShouldApplyInlineSubtitleSeparation(
        string? labelColumnVariation,
        bool hasLabelColumnVariationName,
        string? subtitleLabelVariation,
        bool hasSubtitleLabelVariationName) =>
        !hasLabelColumnVariationName &&
        string.IsNullOrWhiteSpace(labelColumnVariation) &&
        !hasSubtitleLabelVariationName &&
        string.IsNullOrWhiteSpace(subtitleLabelVariation);

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme properties.")]
    private void ApplyLabelColumnStyle(VBoxContainer labelColumn)
    {
        var hasColumnName = HasNonEmptyStringName(_options.LabelColumnVariationName);
        var hasSubtitleName = HasNonEmptyStringName(_options.SubtitleLabelVariationName);
        ApplyThemeVariation(labelColumn, _options.LabelColumnVariation, _options.LabelColumnVariationName);
        if (ShouldApplyInlineSubtitleSeparation(
                _options.LabelColumnVariation,
                hasColumnName,
                _options.SubtitleLabelVariation,
                hasSubtitleName))
        {
            labelColumn.AddThemeConstantOverride("separation", 2);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme properties.")]
    private void ApplyRowContainerStyle(HBoxContainer row)
    {
        if (ApplyThemeVariation(row, _options.RowContainerVariation, _options.RowContainerVariationName))
        {
            return;
        }

        row.AddThemeConstantOverride("separation", _options.RowSeparation);
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control theme properties.")]
    private void ApplyEditorContainerStyle(HBoxContainer editorBox)
    {
        if (ApplyThemeVariation(editorBox, _options.EditorContainerVariation, _options.EditorContainerVariationName))
        {
            return;
        }

        editorBox.AddThemeConstantOverride("separation", Math.Max(4, _options.RowSeparation / 2));
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot StringName native state.")]
    private static bool HasNonEmptyStringName(StringName? variationName) =>
        variationName is not null && !variationName.IsEmpty;

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot Control ThemeTypeVariation.")]
    private static bool ApplyThemeVariation(Control control, string? textVariation, StringName? nameVariation)
    {
        if (HasNonEmptyStringName(nameVariation))
        {
            control.ThemeTypeVariation = nameVariation!;
            return true;
        }

        if (!string.IsNullOrWhiteSpace(textVariation))
        {
            control.ThemeTypeVariation = textVariation;
            return true;
        }

        return false;
    }
}
