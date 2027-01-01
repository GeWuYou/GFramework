// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     主题驱动的可折叠分区抽屉（<see cref="VBoxContainer" />）：
///     封装顶部切换标题按钮、裁剪承载容器与内层 <see cref="Body" />，通过 <see cref="GodotUiMotion.AnimateCollapsible" />
///     提供尊重 <c>ReducedMotion</c> 且自动同步换行宽度的平滑展开/收起体验。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes and runs GodotUiMotion tweens.")]
public sealed partial class CollapsibleSectionDrawer : VBoxContainer
{
    private Button? _headerButton;
    private Control? _clipHost;
    private VBoxContainer? _body;
    private Tween? _activeTween;
    private string _title = string.Empty;
    private bool _expanded = true;
    private bool _layoutHooksWired;

    /// <summary>无参构造（遵循 Godot 节点生命周期，不在构造函数中实例化子节点；请使用 <see cref="Create" /> 工厂）。</summary>
    public CollapsibleSectionDrawer()
    {
    }

    /// <summary>获取抽屉顶部切换按钮。</summary>
    public Button HeaderButton => _headerButton!;

    /// <summary>获取用于挂载抽屉内容的纵向容器。</summary>
    public VBoxContainer Body => _body!;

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
        if (_clipHost is not null && _body is not null)
        {
            _ = GodotUiMotion.AnimateCollapsible(
                owner: this,
                clipHost: _clipHost,
                content: _body,
                expand: _expanded,
                activeTween: ref _activeTween,
                reducedMotion: !animate,
                settleBounceTarget: _headerButton);
        }

        ExpandedChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        base._EnterTree();
        WireLayoutHooks();
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        if (_headerButton is null)
        {
            BuildNodes(headerVariation: null, bodyVariation: null);
        }

        WireLayoutHooks();
        if (_expanded && _clipHost is not null && _body is not null)
        {
            _ = GodotUiMotion.AnimateCollapsible(
                owner: this,
                clipHost: _clipHost,
                content: _body,
                expand: true,
                activeTween: ref _activeTween,
                reducedMotion: true);
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        UnwireLayoutHooks();
        if (_activeTween is not null && GodotObject.IsInstanceValid(_activeTween))
        {
            _activeTween.Kill();
        }

        _activeTween = null;
        base._ExitTree();
    }

    private void WireLayoutHooks()
    {
        if (_layoutHooksWired || _body is null)
        {
            return;
        }

        _layoutHooksWired = true;
        Resized += SyncExpandedLayout;
        _body.MinimumSizeChanged += SyncExpandedLayout;
    }

    private void UnwireLayoutHooks()
    {
        if (!_layoutHooksWired)
        {
            return;
        }

        _layoutHooksWired = false;
        Resized -= SyncExpandedLayout;
        if (_body is not null && GodotObject.IsInstanceValid(_body))
        {
            _body.MinimumSizeChanged -= SyncExpandedLayout;
        }
    }

    private void SyncExpandedLayout()
    {
        if (!_expanded || !IsInsideTree() || _clipHost is null || _body is null)
        {
            return;
        }

        if (_activeTween is not null && GodotObject.IsInstanceValid(_activeTween) && _activeTween.IsRunning())
        {
            return;
        }

        var hostW = _clipHost.Size.X > 1f ? _clipHost.Size.X : Size.X;
        if (hostW <= 1f)
        {
            return;
        }

        GodotUiLayoutMeasure.SyncWrappedLabelWidths(_body, hostW);
        var targetH = MathF.Max(1f, _body.GetCombinedMinimumSize().Y);
        _body.Size = new Vector2(hostW, targetH);
        _clipHost.CustomMinimumSize = new Vector2(_clipHost.CustomMinimumSize.X, targetH);
    }

    private void BuildNodes(StringName? headerVariation, StringName? bodyVariation)
    {
        _headerButton = Ui.Button(headerVariation, onPressed: Toggle);
        _headerButton.Name = "DrawerHeaderButton";
        _headerButton.Alignment = HorizontalAlignment.Left;
        _headerButton.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddChild(_headerButton);

        _clipHost = new Control
        {
            Name = "DrawerClipHost",
            ClipContents = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Visible = _expanded,
        };
        AddChild(_clipHost);

        _body = Ui.VBox(bodyVariation).WithName("DrawerBody");
        _body.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _body.Visible = _expanded;
        _clipHost.AddChild(_body);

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
