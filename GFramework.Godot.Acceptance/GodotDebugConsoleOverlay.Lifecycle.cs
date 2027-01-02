// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     承载 <see cref="GodotDebugConsoleOverlay" /> 的退树信号清理生命周期与子类扩展钩子，
///     使定制控制台无需依赖硬编码子节点名或索引侵入内部视觉树。
/// </summary>
public partial class GodotDebugConsoleOverlay
{
    private bool _signalsBound;

    /// <summary>获取输入拦截全屏遮罩节点（在视觉树构建完成后可用）。</summary>
    protected Control? InputShieldPanel => _inputShield;

    /// <summary>获取控制台主体面板容器（在视觉树构建完成后可用）。</summary>
    protected PanelContainer? ConsolePanel => _panel;

    /// <summary>获取控制台标题与工具按钮行容器（在视觉树构建完成后可用）。</summary>
    protected HBoxContainer? HeaderRow => _headerRow;

    /// <summary>获取控制台日志富文本输出控件（在视觉树构建完成后可用）。</summary>
    protected RichTextLabel? OutputView => _outputView;

    /// <summary>获取控制台命令补全列表控件（在视觉树构建完成后可用）。</summary>
    protected ItemList? SuggestionList => _suggestionList;

    /// <summary>获取控制台命令输入框控件（在视觉树构建完成后可用）。</summary>
    protected LineEdit? InputEdit => _inputEdit;

    /// <summary>
    ///     当控制台内置视觉树构建完成后调用；子类可覆写此钩子挂载自定义补全浮窗、额外按钮或布局调整。
    /// </summary>
    protected virtual void OnConsoleBuilt()
    {
    }

    /// <summary>
    ///     当控制台完成构建或调用 <see cref="Configure(GodotDebugConsoleOptions)" /> 刷新样式后调用；
    ///     子类可覆写此钩子统一应用主题变体与自定义外观。
    /// </summary>
    protected virtual void ApplyConsoleTheme()
    {
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        if (!_signalsBound && _panel is not null && GodotObject.IsInstanceValid(_panel))
        {
            BindControlSignals();
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        UnbindControlSignals();
    }

    private void ApplyPanelStyle()
    {
        if (_panel is not null && GodotObject.IsInstanceValid(_panel))
        {
            _panel.AddThemeStyleboxOverride(CachedNames.Panel, _options.PanelStyle ?? CreateDefaultPanelStyle());
            ApplyConsoleTheme();
        }
    }

    private void ApplyQuickDockSlot()
    {
        if (_quickDockHost is null || !GodotObject.IsInstanceValid(_quickDockHost))
        {
            return;
        }

        if (_mountedQuickDock is not null &&
            !ReferenceEquals(_mountedQuickDock, _options.QuickDockSlot) &&
            GodotObject.IsInstanceValid(_mountedQuickDock) &&
            _mountedQuickDock.GetParent() == _quickDockHost)
        {
            _quickDockHost.RemoveChild(_mountedQuickDock);
        }

        _mountedQuickDock = _options.QuickDockSlot;
        if (_mountedQuickDock is not null && GodotObject.IsInstanceValid(_mountedQuickDock))
        {
            if (_mountedQuickDock.GetParent() is { } oldParent && oldParent != _quickDockHost)
            {
                oldParent.RemoveChild(_mountedQuickDock);
            }

            if (_mountedQuickDock.GetParent() != _quickDockHost)
            {
                _quickDockHost.AddChild(_mountedQuickDock);
            }

            _quickDockHost.Visible = true;
        }
        else
        {
            _quickDockHost.Visible = false;
        }
    }

    private void BindControlSignals()
    {
        if (_signalsBound)
        {
            return;
        }

        if (_copyButton is not null && GodotObject.IsInstanceValid(_copyButton))
        {
            _copyButton.Pressed += OnCopyPressed;
        }

        if (_exportButton is not null && GodotObject.IsInstanceValid(_exportButton))
        {
            _exportButton.Pressed += OnExportPressed;
        }

        if (_clearButton is not null && GodotObject.IsInstanceValid(_clearButton))
        {
            _clearButton.Pressed += ClearOutput;
        }

        if (_closeButton is not null && GodotObject.IsInstanceValid(_closeButton))
        {
            _closeButton.Pressed += Close;
        }

        if (_suggestionList is not null && GodotObject.IsInstanceValid(_suggestionList))
        {
            _suggestionList.ItemActivated += OnSuggestionActivated;
        }

        if (_inputEdit is not null && GodotObject.IsInstanceValid(_inputEdit))
        {
            _inputEdit.TextSubmitted += OnInputSubmitted;
            _inputEdit.TextChanged += RefreshSuggestions;
        }

        _signalsBound = true;
    }

    private void UnbindControlSignals()
    {
        if (!_signalsBound)
        {
            return;
        }

        _signalsBound = false;
        _ = ExecuteSignalUnbindPlan(
            (IsValid: _copyButton is not null && GodotObject.IsInstanceValid(_copyButton), Unbind: () => _copyButton!.Pressed -= OnCopyPressed),
            (IsValid: _exportButton is not null && GodotObject.IsInstanceValid(_exportButton), Unbind: () => _exportButton!.Pressed -= OnExportPressed),
            (IsValid: _clearButton is not null && GodotObject.IsInstanceValid(_clearButton), Unbind: () => _clearButton!.Pressed -= ClearOutput),
            (IsValid: _closeButton is not null && GodotObject.IsInstanceValid(_closeButton), Unbind: () => _closeButton!.Pressed -= Close),
            (IsValid: _suggestionList is not null && GodotObject.IsInstanceValid(_suggestionList), Unbind: () => _suggestionList!.ItemActivated -= OnSuggestionActivated),
            (IsValid: _inputEdit is not null && GodotObject.IsInstanceValid(_inputEdit), Unbind: () => _inputEdit!.TextSubmitted -= OnInputSubmitted),
            (IsValid: _inputEdit is not null && GodotObject.IsInstanceValid(_inputEdit), Unbind: () => _inputEdit!.TextChanged -= RefreshSuggestions));
    }

    /// <summary>
    ///     按有效状态逐项执行信号解绑动作并返回实际解绑计数（纯托管可测试辅助）。
    /// </summary>
    /// <param name="entries">待解绑条目的有效性标记与解绑回调数组。</param>
    /// <returns>成功执行的解绑次数。</returns>
    internal static int ExecuteSignalUnbindPlan(params (bool IsValid, Action Unbind)[] entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var unboundCount = 0;
        for (var i = 0; i < entries.Length; i++)
        {
            if (entries[i].IsValid)
            {
                entries[i].Unbind();
                unboundCount++;
            }
        }

        return unboundCount;
    }
}
