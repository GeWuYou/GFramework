// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Game.Abstractions.Audio;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     配置 <see cref="GodotSettingsModal" /> 的主题变体、视口尺寸档位、页脚按钮策略与自定义插槽工厂。
/// </summary>
/// <param name="IdealCardSize">理想卡片逻辑尺寸（像素，默认 <c>740×596</c>）。</param>
/// <param name="MinCardSize">视口缩小时卡片允许收缩的下限尺寸（像素，默认 <c>520×420</c>）。</param>
/// <param name="ViewportMargin">卡片与视口边缘保留的安全留白总和（像素，默认 <c>48f</c>）。</param>
/// <param name="BodyReservedHeight">卡片总高度中为标题、分段标签栏与页脚预留的高度（像素，默认 <c>214f</c>）。</param>
/// <param name="MinBodyHeight">中部滚动内容区最小高度（像素，默认 <c>220f</c>）。</param>
/// <param name="PanelVariation">外层卡片主题变体（例如 <c>ThemeVariations.PanelElevated</c>）。</param>
/// <param name="BodyPanelVariation">中部内容凹槽面板主题变体（例如 <c>ThemeVariations.PanelRecessed</c>）。</param>
/// <param name="RootBoxVariation">卡片内部纵向容器主题变体。</param>
/// <param name="TabBarVariation">顶部分段按钮栏容器主题变体。</param>
/// <param name="TabButtonVariation">顶部分段页签按钮主题变体。</param>
/// <param name="PageMarginVariation">滚动内容区内边距容器主题变体。</param>
/// <param name="FooterVariation">页脚横向按钮栏主题变体。</param>
/// <param name="TitleVariation">顶部标题标签主题变体。</param>
/// <param name="PrimaryButtonVariation">主操作按钮主题变体（脏态保存按钮）。</param>
/// <param name="SecondaryButtonVariation">次操作按钮主题变体（常规/非脏态按钮）。</param>
/// <param name="DangerButtonVariation">破坏性/二次确认武装态按钮主题变体。</param>
/// <param name="ShowResetAllButton">是否在页脚左侧显示带 4 秒内联二次确认的「恢复默认」按钮。</param>
/// <param name="ShowRevertButton">是否在页脚显示独立的「撤销修改」按钮（默认 <see langword="false" />）。</param>
/// <param name="ResetConfirmWindowSeconds">恢复默认按钮内联二次确认超时窗口（秒，默认 <c>4.0f</c>）。</param>
/// <param name="RevertUnsavedChangesOnCancel">未提供未保存确认弹窗时，按取消是否先回滚草稿。</param>
/// <param name="ShowBackdropScrim">是否绘制模态全屏遮罩层。</param>
/// <param name="AnimateEntrance">打开时是否播放弹窗入场动效。</param>
/// <param name="CaptureAndRestoreFocus">打开/关闭时是否自动捕获与恢复焦点。</param>
/// <param name="ModalId">可选局内子模态栈标识。</param>
/// <param name="PauseGroup">可选局内模态暂停分组。</param>
/// <param name="RowFactoryOptions">可选共享设置行工厂配置。</param>
/// <param name="AudioCuePlayer">可选音效播放器（传入时自动绑定树内按钮音效与点击/返回提示音）。</param>
/// <param name="ClickCueId">点击/武装确认音效 ID。</param>
/// <param name="BackCueId">返回/关闭音效 ID。</param>
/// <param name="ConfirmDialogOptionsFactory">可选未保存更改三态确认弹窗选项工厂。</param>
/// <param name="EagerBuildSectionPages">是否在挂载或打开时预构建全部分组页面，避免共享草稿同步或本地化刷新触及未构建页签的控件（默认 <see langword="true" />）。</param>
/// <param name="HeaderSlotBuilder">可选顶部标题区域扩展插槽构建委托。</param>
/// <param name="FooterExtraSlotBuilder">可选页脚自定义扩展插槽构建委托。</param>
/// <param name="StackCoordinator">可选局内子模态栈协调器。</param>
public sealed record GodotSettingsModalSpec(
    Vector2? IdealCardSize = null,
    Vector2? MinCardSize = null,
    float ViewportMargin = 48f,
    float BodyReservedHeight = 214f,
    float MinBodyHeight = 220f,
    StringName? PanelVariation = null,
    StringName? BodyPanelVariation = null,
    StringName? RootBoxVariation = null,
    StringName? TabBarVariation = null,
    StringName? TabButtonVariation = null,
    StringName? PageMarginVariation = null,
    StringName? FooterVariation = null,
    StringName? TitleVariation = null,
    StringName? PrimaryButtonVariation = null,
    StringName? SecondaryButtonVariation = null,
    StringName? DangerButtonVariation = null,
    bool ShowResetAllButton = true,
    bool ShowRevertButton = false,
    float ResetConfirmWindowSeconds = 4.0f,
    bool RevertUnsavedChangesOnCancel = true,
    bool ShowBackdropScrim = false,
    bool AnimateEntrance = true,
    bool CaptureAndRestoreFocus = false,
    string? ModalId = null,
    PauseGroup? PauseGroup = null,
    SettingsRowFactoryOptions? RowFactoryOptions = null,
    IAudioCuePlayer? AudioCuePlayer = null,
    string? ClickCueId = null,
    string? BackCueId = null,
    Func<GodotConfirmDialogOptions>? ConfirmDialogOptionsFactory = null,
    bool EagerBuildSectionPages = true,
    Action<VBoxContainer>? HeaderSlotBuilder = null,
    Action<HBoxContainer>? FooterExtraSlotBuilder = null,
    UiModalStackCoordinator? StackCoordinator = null)
{
    /// <summary>获取或设置是否在顶部标题栏右侧显示快捷关闭按钮（默认 <see langword="false" />）。</summary>
    public bool ShowHeaderCloseButton
    {
        get;
        init;
    }

    /// <summary>获取或设置是否在顶部分段栏与内容区之间显示状态提示横幅槽位（默认 <see langword="false" />）。</summary>
    public bool ShowStatusBanner
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置是否启用手柄肩键（LB/RB）或自定义翻页动作切换分类页签（默认 <see langword="false" />）；
    ///     启用时自动检测并守卫打开中的 <see cref="OptionButton" /> / <see cref="PopupMenu" /> 弹窗与改键监听态，防止误切页签。
    /// </summary>
    public bool EnableShoulderTabSwitch
    {
        get;
        init;
    }

    /// <summary>获取或设置顶部快捷关闭按钮的主题类型变体（为空时回退至 <see cref="SecondaryButtonVariation" />）。</summary>
    public StringName? HeaderCloseButtonVariation
    {
        get;
        init;
    }

    /// <summary>获取或设置状态提示横幅容器的主题类型变体（为空时回退至 <see cref="BodyPanelVariation" />）。</summary>
    public StringName? StatusBannerVariation
    {
        get;
        init;
    }

    /// <summary>获取或设置可选的「上一页签」InputMap 动作名（为空时响应手柄 <see cref="JoyButton.LeftShoulder" />）。</summary>
    public string? PreviousTabAction
    {
        get;
        init;
    }

    /// <summary>获取或设置可选的「下一页签」InputMap 动作名（为空时响应手柄 <see cref="JoyButton.RightShoulder" />）。</summary>
    public string? NextTabAction
    {
        get;
        init;
    }
}
