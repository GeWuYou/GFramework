// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Godot.UI;

/// <summary>
///     主题驱动的可折叠分区抽屉（<see cref="VBoxContainer" />）：
///     封装顶部切换标题按钮、原生 <see cref="GodotCollapsibleContainer" /> 内容宿主与内层 <see cref="Body" />，
///     仅在过渡动画期间临时裁剪、展开静止态自动释放 <c>ClipContents</c> 并在全局字号缩放或语言变更后自动重测换行高度。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes and runs GodotCollapsibleContainer transitions.")]
public sealed partial class CollapsibleSectionDrawer : VBoxContainer
{
    private Button? _headerButton;
    private GodotCollapsibleContainer? _contentHost;
    private VBoxContainer? _body;
    private string _title = string.Empty;
    private bool _expanded = true;

    /// <summary>无参构造（遵循 Godot 节点生命周期，不在构造函数中实例化子节点；请使用 <see cref="Create" /> 工厂）。</summary>
    public CollapsibleSectionDrawer()
    {
    }

    /// <summary>获取抽屉顶部切换按钮。</summary>
    public Button HeaderButton => _headerButton!;

    /// <summary>获取用于挂载抽屉内容的纵向容器。</summary>
    public VBoxContainer Body => _body!;

    /// <summary>获取承载 <see cref="Body" /> 的原生可折叠容器宿主。</summary>
    public GodotCollapsibleContainer ContentHost => _contentHost!;

    /// <summary>获取当前抽屉是否处于展开态。</summary>
    public bool IsExpanded => _expanded;

    /// <summary>当抽屉展开/收起状态变化时触发（可通过 <see cref="IsExpanded" /> 读取最新状态）。</summary>
    public event EventHandler? ExpandedChanged;

    /// <summary>创建并装配一个主题驱动的可折叠分区抽屉实例。</summary>
    /// <param name="title">标题文本。</param>
    /// <param name="initiallyExpanded">是否默认展开（默认 <see langword="true" />）。</param>
    /// <param name="headerVariation">可选标题按钮主题变体。</param>
    /// <param name="bodyVariation">可选正文容器主题变体。</param>
    /// <param name="drawerVariation">可选外层抽屉容器主题变体。</param>
    /// <returns>已完成内部节点树装配的 <see cref="CollapsibleSectionDrawer" />。</returns>
    public static CollapsibleSectionDrawer Create(
        string title = "",
        bool initiallyExpanded = true,
        StringName? headerVariation = null,
        StringName? bodyVariation = null,
        StringName? drawerVariation = null)
    {
        var drawer = new CollapsibleSectionDrawer
        {
            _title = title ?? string.Empty,
            _expanded = initiallyExpanded,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        if (drawerVariation is not null && !drawerVariation.IsEmpty)
        {
            drawer.ThemeTypeVariation = drawerVariation;
        }

        drawer.BuildNodes(headerVariation, bodyVariation);
        return drawer;
    }

    /// <summary>更新抽屉标题文本（保留当前展开/收起指示箭头）。</summary>
    /// <param name="title">最新标题。</param>
    public void SetTitle(string title)
    {
        _title = title ?? string.Empty;
        UpdateHeaderText();
    }

    /// <summary>切换展开与收起状态。</summary>
    public void Toggle() => SetExpanded(!_expanded, animate: true);

    /// <summary>设置抽屉展开状态，并可选以动画过渡。</summary>
    /// <param name="expanded">目标展开状态。</param>
    /// <param name="animate">是否播放补间动画（受 <see cref="GodotUiMotion.GlobalReducedMotion" /> 约束）。</param>
    public void SetExpanded(bool expanded, bool animate = true)
    {
        if (_expanded == expanded)
        {
            return;
        }

        _expanded = expanded;
        UpdateHeaderText();
        if (_contentHost is not null)
        {
            var bounceHeader = !expanded && animate && !GodotUiMotion.GlobalReducedMotion;
            _contentHost.SetExpanded(
                _expanded,
                animate: animate,
                onCompleted: bounceHeader ? () => GodotUiMotion.PlayCollapsibleSettleBounce(_headerButton) : null);
        }

        ExpandedChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>强制按当前抽屉宽度、字号与正文内容重新测量并刷新展开布局。</summary>
    public void RefreshLayout() => _contentHost?.InvalidateContentLayout();

    /// <summary>绑定本地化服务以在语言切换后自动重测抽屉正文换行高度。</summary>
    /// <param name="localization">本地化服务实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="localization" /> 为 <see langword="null" /> 时抛出。</exception>
    public void BindLocalization(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _contentHost?.BindLocalization(localization);
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        base._EnterTree();
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        if (_headerButton is null)
        {
            BuildNodes(headerVariation: null, bodyVariation: null);
        }

        if (_expanded)
        {
            _contentHost?.InvalidateContentLayout();
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        base._ExitTree();
    }

    private void BuildNodes(StringName? headerVariation, StringName? bodyVariation)
    {
        _headerButton = Ui.Button(headerVariation, onPressed: Toggle);
        _headerButton.Name = "DrawerHeaderButton";
        _headerButton.Alignment = HorizontalAlignment.Left;
        _headerButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(_headerButton);

        _contentHost = new GodotCollapsibleContainer
        {
            Name = "DrawerClipHost",
        };
        AddChild(_contentHost);

        _body = Ui.VBox(bodyVariation).WithName("DrawerBody");
        _body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _contentHost.MountContent(_body, initiallyExpanded: _expanded);

        UpdateHeaderText();
    }

    private void UpdateHeaderText()
    {
        if (_headerButton is not null && GodotObject.IsInstanceValid(_headerButton))
        {
            var chevron = _expanded ? "▾ " : "▸ ";
            _headerButton.Text = chevron + _title;
        }
    }
}
