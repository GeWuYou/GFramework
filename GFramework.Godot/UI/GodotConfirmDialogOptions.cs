// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Audio;

namespace GFramework.Godot.UI;

/// <summary>
///     配置 <see cref="GodotConfirmDialog" /> 的主题样式、主题变体、尺寸约束、确认防抖、弹出动效与音效反馈。
/// </summary>
public sealed class GodotConfirmDialogOptions
{
    /// <summary>获取或设置对话框面板最小宽度（像素，默认 <c>420f</c>）。</summary>
    public float MinWidth { get; set; } = 420f;

    /// <summary>获取或设置对话框面板最大宽度（像素，默认 <c>560f</c>）。</summary>
    public float MaxWidth { get; set; } = 560f;

    /// <summary>获取或设置可选面板背景样式；为空时使用主题变体或内置深色卡片样式。</summary>
    public StyleBox? PanelStyle
    {
        get;
        set;
    }

    /// <summary>获取或设置对话框面板的主题类型变体名称；非空且未显式提供 <see cref="PanelStyle" /> 时交由主题变体渲染。</summary>
    public string? PanelThemeTypeVariation
    {
        get;
        init;
    }

    /// <summary>获取或设置确认/次级按钮打开后的防误触防抖时长（毫秒，默认 <c>300</c>；设为 <c>0</c> 可禁用）。</summary>
    public int ConfirmDebounceMs { get; init; } = 300;

    /// <summary>获取或设置对话框弹出时是否播放微缩放弹出动效（默认 <see langword="true" />，自动尊重 <see cref="GodotUiMotion.GlobalReducedMotion" />）。</summary>
    public bool AnimatePopup { get; init; } = true;

    /// <summary>获取或设置可选的音效播放器，用于在打开、确认或取消时播放已注册提示音。</summary>
    public IAudioCuePlayer? AudioCuePlayer
    {
        get;
        init;
    }

    /// <summary>获取或设置打开对话框时播放的可选音效键。</summary>
    public string? OpenCueId
    {
        get;
        init;
    }

    /// <summary>获取或设置确认/次级操作时播放的可选音效键。</summary>
    public string? ConfirmCueId
    {
        get;
        init;
    }

    /// <summary>获取或设置取消操作时播放的可选音效键。</summary>
    public string? CancelCueId
    {
        get;
        init;
    }

    /// <summary>获取或设置标题标签的主题类型变体名称（默认 <c>"ConfirmDialogTitle"</c>）。</summary>
    public string TitleThemeTypeVariation { get; set; } = "ConfirmDialogTitle";

    /// <summary>获取或设置正文标签的主题类型变体名称（默认 <c>"ConfirmDialogMessage"</c>）。</summary>
    public string MessageThemeTypeVariation { get; set; } = "ConfirmDialogMessage";

    /// <summary>获取或设置普通确认按钮的主题类型变体名称。</summary>
    public string? ConfirmButtonThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置危险确认按钮的主题类型变体名称。</summary>
    public string? DestructiveButtonThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置取消按钮的主题类型变体名称。</summary>
    public string? CancelButtonThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置三态对话框次级操作按钮的主题类型变体名称。</summary>
    public string? SecondaryButtonThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置对话框面板的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="PanelThemeTypeVariation" />）。</summary>
    public StringName? PanelThemeTypeVariationName
    {
        get;
        set;
    }

    /// <summary>获取或设置标题标签的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="TitleThemeTypeVariation" />）。</summary>
    public StringName? TitleThemeTypeVariationName
    {
        get;
        set;
    }

    /// <summary>获取或设置正文标签的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="MessageThemeTypeVariation" />）。</summary>
    public StringName? MessageThemeTypeVariationName
    {
        get;
        set;
    }

    /// <summary>获取或设置普通确认按钮的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="ConfirmButtonThemeTypeVariation" />）。</summary>
    public StringName? ConfirmButtonThemeTypeVariationName
    {
        get;
        set;
    }

    /// <summary>获取或设置危险确认按钮的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="DestructiveButtonThemeTypeVariation" />）。</summary>
    public StringName? DestructiveButtonThemeTypeVariationName
    {
        get;
        set;
    }

    /// <summary>获取或设置取消按钮的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="CancelButtonThemeTypeVariation" />）。</summary>
    public StringName? CancelButtonThemeTypeVariationName
    {
        get;
        set;
    }

    /// <summary>获取或设置三态对话框次级操作按钮的强类型 <see cref="StringName" /> 主题变体（优先于 <see cref="SecondaryButtonThemeTypeVariation" />）。</summary>
    public StringName? SecondaryButtonThemeTypeVariationName
    {
        get;
        set;
    }

    /// <summary>获取或设置通过 <see cref="GodotConfirmDialog.ShowStandaloneAsync" /> 弹出时的独立 <see cref="CanvasLayer.Layer" />（默认 <c>100</c>）。</summary>
    public int StandaloneLayer { get; set; } = 100;

    /// <summary>获取或设置独立模态弹出时的背景遮罩颜色（默认半透明黑 <c>(0, 0, 0, 0.55)</c>）。</summary>
    public Color StandaloneScrimColor { get; set; } = new(0f, 0f, 0f, 0.55f);

    /// <summary>获取或设置独立模态弹出时点击背景遮罩是否自动取消/关闭对话框（默认 <see langword="false" />）。</summary>
    public bool DismissOnScrimClick
    {
        get;
        set;
    }

    /// <summary>获取或设置兼容旧版五参数签名的自定义控件装饰回调，在控件树构建完成后触发。</summary>
    public Action<PanelContainer, Label, Label, Button, Button>? CustomizeControls
    {
        get;
        set;
    }

    /// <summary>获取或设置结构化控件装饰回调（暴露主确认、可选次级按钮、取消按钮与面板），在控件树构建完成后触发。</summary>
    public Action<GodotConfirmDialogControls>? CustomizeDialogControls
    {
        get;
        init;
    }

    /// <summary>
    ///     创建当前选项实例的浅拷贝，便于基于全局默认预设按调用点微调尺寸、文案或音效键而不污染共享预设。
    /// </summary>
    /// <returns>包含相同配置字段的新 <see cref="GodotConfirmDialogOptions" /> 实例。</returns>
    public GodotConfirmDialogOptions Clone() => new()
    {
        MinWidth = MinWidth,
        MaxWidth = MaxWidth,
        PanelStyle = PanelStyle,
        PanelThemeTypeVariation = PanelThemeTypeVariation,
        ConfirmDebounceMs = ConfirmDebounceMs,
        AnimatePopup = AnimatePopup,
        AudioCuePlayer = AudioCuePlayer,
        OpenCueId = OpenCueId,
        ConfirmCueId = ConfirmCueId,
        CancelCueId = CancelCueId,
        TitleThemeTypeVariation = TitleThemeTypeVariation,
        MessageThemeTypeVariation = MessageThemeTypeVariation,
        ConfirmButtonThemeTypeVariation = ConfirmButtonThemeTypeVariation,
        DestructiveButtonThemeTypeVariation = DestructiveButtonThemeTypeVariation,
        CancelButtonThemeTypeVariation = CancelButtonThemeTypeVariation,
        SecondaryButtonThemeTypeVariation = SecondaryButtonThemeTypeVariation,
        PanelThemeTypeVariationName = PanelThemeTypeVariationName,
        TitleThemeTypeVariationName = TitleThemeTypeVariationName,
        MessageThemeTypeVariationName = MessageThemeTypeVariationName,
        ConfirmButtonThemeTypeVariationName = ConfirmButtonThemeTypeVariationName,
        DestructiveButtonThemeTypeVariationName = DestructiveButtonThemeTypeVariationName,
        CancelButtonThemeTypeVariationName = CancelButtonThemeTypeVariationName,
        SecondaryButtonThemeTypeVariationName = SecondaryButtonThemeTypeVariationName,
        StandaloneLayer = StandaloneLayer,
        StandaloneScrimColor = StandaloneScrimColor,
        DismissOnScrimClick = DismissOnScrimClick,
        CustomizeControls = CustomizeControls,
        CustomizeDialogControls = CustomizeDialogControls,
    };

    /// <summary>
    ///     创建当前选项的浅拷贝并应用非空强类型 <see cref="StringName" /> 主题变体（如源生成的 <c>ThemeVariations.*</c>），
    ///     不修改原实例与全局默认预设。
    /// </summary>
    /// <param name="panel">可选面板主题变体。</param>
    /// <param name="title">可选标题标签主题变体。</param>
    /// <param name="message">可选正文标签主题变体。</param>
    /// <param name="confirmButton">可选普通确认按钮主题变体。</param>
    /// <param name="destructiveButton">可选危险确认按钮主题变体。</param>
    /// <param name="cancelButton">可选取消按钮主题变体。</param>
    /// <param name="secondaryButton">可选次级按钮主题变体。</param>
    /// <returns>应用了指定主题变体的新 <see cref="GodotConfirmDialogOptions" /> 实例。</returns>
    public GodotConfirmDialogOptions WithThemeVariations(
        StringName? panel = null,
        StringName? title = null,
        StringName? message = null,
        StringName? confirmButton = null,
        StringName? destructiveButton = null,
        StringName? cancelButton = null,
        StringName? secondaryButton = null)
    {
        var copy = Clone();
        copy.PanelThemeTypeVariationName = panel ?? copy.PanelThemeTypeVariationName;
        copy.TitleThemeTypeVariationName = title ?? copy.TitleThemeTypeVariationName;
        copy.MessageThemeTypeVariationName = message ?? copy.MessageThemeTypeVariationName;
        copy.ConfirmButtonThemeTypeVariationName = confirmButton ?? copy.ConfirmButtonThemeTypeVariationName;
        copy.DestructiveButtonThemeTypeVariationName = destructiveButton ?? copy.DestructiveButtonThemeTypeVariationName;
        copy.CancelButtonThemeTypeVariationName = cancelButton ?? copy.CancelButtonThemeTypeVariationName;
        copy.SecondaryButtonThemeTypeVariationName = secondaryButton ?? copy.SecondaryButtonThemeTypeVariationName;
        return copy;
    }

    /// <summary>
    ///     基于指定 <see cref="GodotThemeTokens" /> 构造可复用的确认对话框默认选项预设。
    /// </summary>
    /// <param name="tokens">主题令牌。</param>
    /// <param name="audioCuePlayer">可选音效播放器。</param>
    /// <param name="openCueId">可选打开提示音键。</param>
    /// <param name="confirmCueId">可选确认提示音键。</param>
    /// <param name="cancelCueId">可选取消提示音键。</param>
    /// <returns>已配置主题卡片面板样式与音频回调的可复用预设实例。</returns>
    public static GodotConfirmDialogOptions FromThemeTokens(
        GodotThemeTokens tokens,
        IAudioCuePlayer? audioCuePlayer = null,
        string? openCueId = null,
        string? confirmCueId = null,
        string? cancelCueId = null)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        return new GodotConfirmDialogOptions
        {
            PanelStyle = GodotStyleBoxFactory.CreateCard(tokens),
            AudioCuePlayer = audioCuePlayer,
            OpenCueId = openCueId,
            ConfirmCueId = confirmCueId,
            CancelCueId = cancelCueId,
        };
    }
}
