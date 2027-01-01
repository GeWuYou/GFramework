// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.Audio;

namespace GFramework.Godot.UI;

/// <summary>
///     槽位驱动的统一 Godot 模态弹窗外壳：
///     通过极薄装配在任意宿主 <see cref="Control" /> 上自动提供全屏原子锚点（<c>SetAnchorsAndOffsetsPreset</c>）、
///     可选遮罩层、居中卡片槽位（<see cref="Card" />）、<c>720p + ExtraLarge</c> / <c>1280×800</c> 视口自适应钳位、
///     焦点捕获/恢复、<see cref="GodotUiMotion.AnimatePopup(Control, bool, double, float, float)" /> 与退树自动解绑，同时兼容 <c>IUiService</c> 路由与局内子弹窗。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates and orchestrates live Godot Control hierarchy and Viewport signals.")]
public sealed class GodotModalShell : IDisposable
{
    private readonly Control _host;
    private readonly GodotModalShellSpec _spec;
    private readonly UiModalStackCoordinator? _stackCoordinator;
    private readonly Action? _onDismissRequested;
    private readonly Func<bool>? _beforeCancel;
    private Control? _previousFocusOwner;
    private UiModalEntry? _registeredEntry;
    private bool _disposed;

    private GodotModalShell(
        Control host,
        ColorRect? backdrop,
        CenterContainer center,
        PanelContainer card,
        GodotModalShellSpec spec,
        UiModalStackCoordinator? stackCoordinator,
        Action? onDismissRequested,
        Func<bool>? beforeCancel)
    {
        _host = host;
        Backdrop = backdrop;
        Center = center;
        Card = card;
        _spec = spec;
        _stackCoordinator = stackCoordinator;
        _onDismissRequested = onDismissRequested;
        _beforeCancel = beforeCancel;
        Scope = new UiSubscriptionScope();
    }

    /// <summary>获取可选全屏半透明遮罩层（未启用时为 <see langword="null" />）。</summary>
    public ColorRect? Backdrop
    {
        get;
    }

    /// <summary>获取内部居中布局容器。</summary>
    public CenterContainer Center
    {
        get;
    }

    /// <summary>获取供业务填充标题/正文/底栏的居中卡片面板槽位。</summary>
    public PanelContainer Card
    {
        get;
    }

    /// <summary>获取与宿主进/退树生命周期自动联动的订阅作用域。</summary>
    public UiSubscriptionScope Scope
    {
        get;
    }

    /// <summary>在指定宿主 <see cref="Control" /> 上构建并绑定模态外壳。</summary>
    /// <param name="host">宿主弹窗根节点。</param>
    /// <param name="spec">外壳规格配置。</param>
    /// <param name="stackCoordinator">可选局内子模态栈协调器。</param>
    /// <param name="onDismissRequested">可选关闭请求回调（点击遮罩或按取消键时调用）。</param>
    /// <param name="beforeCancel">可选取消前置拦截钩子。</param>
    /// <returns>装配完成的 <see cref="GodotModalShell" /> 控制器。</returns>
    public static GodotModalShell Build(
        Control host,
        GodotModalShellSpec? spec = null,
        UiModalStackCoordinator? stackCoordinator = null,
        Action? onDismissRequested = null,
        Func<bool>? beforeCancel = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        var resolved = spec ?? new GodotModalShellSpec();

        host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        host.MouseFilter = resolved.ShowBackdropScrim
            ? Control.MouseFilterEnum.Stop
            : Control.MouseFilterEnum.Ignore;

        ColorRect? backdrop = null;
        if (resolved.ShowBackdropScrim)
        {
            backdrop = new ColorRect
            {
                Name = "ModalBackdrop",
                Color = resolved.BackdropColor ?? GodotThemeTokens.CreateDefaultDark().OverlayScrim,
                MouseFilter = Control.MouseFilterEnum.Stop,
            };
            backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            host.AddChild(backdrop);
        }

        var center = Ui.Center(fullRect: true).WithName("ModalCenter");
        host.AddChild(center);

        var card = Ui.Panel(resolved.CardVariation).WithName("ModalCard");
        card.MouseFilter = Control.MouseFilterEnum.Stop;
        if (resolved.PreferredSize.X > 0f || resolved.PreferredSize.Y > 0f)
        {
            card.CustomMinimumSize = GodotControlAnchors.SanitizeSize(resolved.PreferredSize);
        }

        center.AddChild(card);

        var shell = new GodotModalShell(host, backdrop, center, card, resolved, stackCoordinator, onDismissRequested, beforeCancel);
        shell.WireLifecycle();
        return shell;
    }

    /// <summary>执行打开流程：捕获焦点、钳位卡片至视口安全区、压入局内模态栈并播放入场弹窗动效。</summary>
    /// <param name="initialFocus">可选打开后需聚焦的首个交互控件。</param>
    public void OnOpen(Control? initialFocus = null)
    {
        if (_disposed || !GodotObject.IsInstanceValid(_host))
        {
            return;
        }

        if (_spec.CaptureAndRestoreFocus)
        {
            _previousFocusOwner = GodotFocusHelper.CaptureFocusOwner(_host);
        }

        if (_spec.AudioCuePlayer is { } audioPlayer)
        {
            GodotUiAudioBinder.AttachTree(_host, (cueId, _) => audioPlayer.PlaySfx(cueId));
        }

        if (_stackCoordinator is not null && !string.IsNullOrWhiteSpace(_spec.ModalId) && _registeredEntry is null)
        {
            var entry = new UiModalEntry(
                _spec.ModalId!,
                () => _onDismissRequested?.Invoke(),
                _spec.DismissOnCancel,
                _beforeCancel,
                _spec.PauseGroup);
            if (_stackCoordinator.Push(entry))
            {
                _registeredEntry = entry;
            }
        }

        ClampToViewport();
        if (_spec.AnimateEntrance && GodotObject.IsInstanceValid(Card))
        {
            _ = GodotUiMotion.AnimatePopup(Card);
        }

        if (initialFocus is not null && GodotObject.IsInstanceValid(initialFocus))
        {
            initialFocus.CallDeferred(Control.MethodName.GrabFocus);
        }
    }

    /// <summary>执行关闭流程：仅移出本外壳成功注册的局内模态栈条目并按需恢复打开前焦点。</summary>
    public void OnClose()
    {
        ReleaseStackRegistration();

        if (_spec.CaptureAndRestoreFocus && GodotObject.IsInstanceValid(_host))
        {
            GodotFocusHelper.RestoreFocusOrFallback(_previousFocusOwner, fallbackRoot: null, viewportContext: _host);
            _previousFocusOwner = null;
        }
    }

    /// <summary>按当前逻辑视口尺寸与档位钳位卡片尺寸，避免在 1280×720+ExtraLarge 或 1280×800 下溢出。</summary>
    public void ClampToViewport()
    {
        if (_disposed || !GodotObject.IsInstanceValid(_host) || !_host.IsInsideTree() || !GodotObject.IsInstanceValid(Card))
        {
            return;
        }

        var preferred = ResolvePreferredSize();
        _ = GodotUiLayoutMeasure.ClampAndResetModal(Card, preferred, _spec.ViewportMargin, center: false);
    }

    /// <summary>处理取消动作（先尝试前置钩子，再按 <c>DismissOnCancel</c> 通知关闭回调）。</summary>
    /// <returns>若本次取消已被消费则返回 <see langword="true" />。</returns>
    public bool HandleCancel()
    {
        if (_beforeCancel is not null && _beforeCancel())
        {
            return true;
        }

        if (!_spec.DismissOnCancel)
        {
            return true;
        }

        _onDismissRequested?.Invoke();
        return true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        OnClose();
        Scope.Dispose();
    }

    private Vector2 ResolvePreferredSize()
    {
        if (_spec.PreferredSize.X > 0f || _spec.PreferredSize.Y > 0f)
        {
            return _spec.PreferredSize;
        }

        var (_, maxWidth) = GodotUiLayoutMeasure.GetModalWidthBounds(_spec.WidthTier);
        return new Vector2(maxWidth, 0f);
    }

    private void ReleaseStackRegistration()
    {
        var entry = _registeredEntry;
        _registeredEntry = null;
        if (entry is not null)
        {
            _ = _stackCoordinator?.Remove(entry);
        }
    }

    private void WireLifecycle()
    {
        Scope.AddRebindable(() => new ActionDisposable(ReleaseStackRegistration));
        Scope.OnViewportResized(_host, ClampToViewport);
        if (Backdrop is not null && _spec.DismissOnBackdropClick)
        {
            Scope.AddRebindable(() =>
            {
                void OnBackdropInput(InputEvent ev)
                {
                    if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                    {
                        _onDismissRequested?.Invoke();
                    }
                }

                Backdrop.GuiInput += OnBackdropInput;
                return new ActionDisposable(() =>
                {
                    if (GodotObject.IsInstanceValid(Backdrop))
                    {
                        Backdrop.GuiInput -= OnBackdropInput;
                    }
                });
            });
        }

        Scope.BindToTreeLifecycle(_host);
    }
}
