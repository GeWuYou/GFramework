// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Gameplay.Common.Commands;
using GFramework.Godot.Input;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     通用下拉式斜杠命令调试控制台覆盖层（<see cref="CanvasLayer" />）：
///     原生接入 <see cref="SlashCommandRegistry" /> 或异步命令执行器，支持历史记录上下翻阅、Tab 前缀补全、
///     日志复制/导出/清空与开关焦点恢复，且不绑定任何特定游戏美术风格。
/// </summary>
/// <remarks>
///     控制台打开时会通过全屏 <see cref="Control.MouseFilterEnum.Stop" /> 透明遮罩拦截全部 GUI 与
///     <see cref="Node._UnhandledInput" /> 鼠标事件，并在 <see cref="Node._Input" /> 阶段直接消费面板区域外的鼠标按下与移动事件；
///     面板区域内的鼠标事件会保留进入 Godot GUI 阶段以维持按钮、输入框与日志选择交互。若游戏世界脚本在 <see cref="Node._Input" />
///     直接监听鼠标点击，应同时订阅 <see cref="OpenStateChanged" /> 或检查 <see cref="IsOpen" /> 暂停世界输入。
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, Control, and Input runtime.")]
public partial class GodotDebugConsoleOverlay : CanvasLayer
{
    private readonly List<string> _plainLogLines = [];
    private readonly List<string> _formattedLogLines = [];
    private readonly List<string> _history = [];
    private GodotDebugConsoleOptions _options = new();
    private int _historyCursor = -1;
    private string _historyDraft = string.Empty;
    private bool _outputViewDirty;
    private Control? _previousFocusOwner;
    private PanelContainer? _panel;
    private VBoxContainer? _quickDockHost;
    private Control? _mountedQuickDock;
    private Label? _titleLabel;
    private RichTextLabel? _outputView;
    private LineEdit? _inputEdit;
    private ItemList? _suggestionList;
    private Button? _copyButton;
    private Button? _exportButton;
    private Button? _clearButton;
    private Button? _closeButton;
    private IReadOnlyList<GodotDebugConsoleSuggestion> _currentSuggestions = [];
    private string? _cachedToggleAction;
    private StringName? _cachedToggleActionName;

    /// <summary>当控制台打开或关闭状态发生变化时触发；订阅方可通过 <see cref="IsOpen" /> 读取最新状态。</summary>
    public event EventHandler? OpenStateChanged;

    /// <summary>获取控制台当前是否处于打开状态。</summary>
    public bool IsOpen => Visible;

    /// <summary>获取当前缓冲的纯文本日志行只读视图。</summary>
    public IReadOnlyList<string> LogLines => _plainLogLines;

    /// <summary>获取当前历史命令列表只读视图。</summary>
    public IReadOnlyList<string> CommandHistory => _history;

    /// <summary>使用新选项配置控制台，并刷新面板样式、快捷停靠插槽、文案与导出按钮可用状态。</summary>
    /// <param name="options">控制台配置。</param>
    public void Configure(GodotDebugConsoleOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        Layer = _options.Layer;
        ApplyPanelStyle();
        ApplyQuickDockSlot();
        ApplyLabels(_options.Labels);
    }

    /// <summary>更新控制台的可本地化文案（例如在语言切换回调中调用）。</summary>
    /// <param name="labels">新的文案集合。</param>
    public void ApplyLabels(GodotDebugConsoleLabels labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        _options.Labels = labels;
        if (_titleLabel is not null && GodotObject.IsInstanceValid(_titleLabel))
        {
            _titleLabel.Text = labels.Title;
        }

        if (_inputEdit is not null && GodotObject.IsInstanceValid(_inputEdit))
        {
            _inputEdit.PlaceholderText = labels.InputPlaceholder;
        }

        SetButtonText(_copyButton, labels.CopyButton);
        SetButtonText(_exportButton, labels.ExportButton);
        SetButtonText(_clearButton, labels.ClearButton);
        SetButtonText(_closeButton, labels.CloseButton);
        if (_exportButton is not null && GodotObject.IsInstanceValid(_exportButton))
        {
            _exportButton.Visible = _options.ExportLogHandler is not null;
        }
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        Name = "GodotDebugConsoleOverlay";
        Layer = _options.Layer;
        ProcessMode = ProcessModeEnum.Always;
        Visible = false;
        SetProcess(enable: false);
        BuildVisualTree();
        ApplyLabels(_options.Labels);
        _outputViewDirty = _formattedLogLines.Count > 0;
        if (!string.IsNullOrWhiteSpace(_options.Labels.WelcomeMessage))
        {
            AppendLine(_options.Labels.WelcomeMessage, "#8BE3E8");
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!Visible || !_outputViewDirty)
        {
            SetProcess(enable: false);
            return;
        }

        if (!HasActiveOutputSelection())
        {
            FlushBufferedLinesToOutputView();
            SetProcess(enable: false);
        }
    }

    /// <summary>切换控制台显隐状态。</summary>
    public void Toggle()
    {
        if (Visible)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>打开控制台并聚焦命令行输入框。</summary>
    public void Open()
    {
        if (Visible)
        {
            return;
        }

        _previousFocusOwner = GetViewport()?.GuiGetFocusOwner();
        Visible = true;
        if (_outputViewDirty)
        {
            FlushBufferedLinesToOutputView();
        }

        _historyCursor = -1;
        HideSuggestions();
        OpenStateChanged?.Invoke(this, EventArgs.Empty);
        Callable.From(FocusInputLine).CallDeferred();
    }

    /// <summary>关闭控制台并恢复打开前的控件焦点。</summary>
    public void Close()
    {
        if (!Visible)
        {
            return;
        }

        Visible = false;
        HideSuggestions();
        OpenStateChanged?.Invoke(this, EventArgs.Empty);
        if (_previousFocusOwner is not null &&
            GodotObject.IsInstanceValid(_previousFocusOwner) &&
            _previousFocusOwner.IsInsideTree() &&
            _previousFocusOwner.IsVisibleInTree() &&
            !_previousFocusOwner.IsQueuedForDeletion() &&
            _previousFocusOwner.GetFocusModeWithOverride() != Control.FocusModeEnum.None &&
            _previousFocusOwner is not BaseButton { Disabled: true })
        {
            _previousFocusOwner.GrabFocus();
        }

        _previousFocusOwner = null;
    }

    /// <summary>清空控制台输出缓冲区与视图。</summary>
    public void ClearOutput()
    {
        _plainLogLines.Clear();
        _formattedLogLines.Clear();
        _outputViewDirty = false;
        if (_outputView is not null && GodotObject.IsInstanceValid(_outputView))
        {
            _outputView.Clear();
        }
    }

    /// <summary>返回所有缓冲日志拼接而成的纯文本。</summary>
    /// <returns>按换行符拼接的日志文本。</returns>
    public string GetPlainTextLog() => string.Join('\n', _plainLogLines);

    /// <summary>向控制台输出一行带十六进制颜色的文本并写入纯文本环形缓冲。</summary>
    /// <param name="message">日志消息。</param>
    /// <param name="hexColor">BBCode 颜色值（默认浅灰白）。</param>
    public void AppendLine(string message, string hexColor = "#D8E4EC")
    {
        if (message is null)
        {
            return;
        }

        var maxLines = Math.Max(16, _options.MaxLogLines);
        var lines = message.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var newStartIndex = _formattedLogLines.Count;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            _plainLogLines.Add(line);
            var escaped = line.Replace("[", "[lb]", StringComparison.Ordinal);
            _formattedLogLines.Add($"[color={hexColor}]{escaped}[/color]\n");
        }

        var removedCount = 0;
        if (_plainLogLines.Count > maxLines)
        {
            removedCount = _plainLogLines.Count - maxLines;
            _plainLogLines.RemoveRange(0, removedCount);
            _formattedLogLines.RemoveRange(0, removedCount);
            newStartIndex = Math.Max(0, newStartIndex - removedCount);
        }

        if (!Visible || _outputView is null || !GodotObject.IsInstanceValid(_outputView))
        {
            _outputViewDirty = true;
            return;
        }

        // 用户正在选区复制日志时延迟全部输出视图写入，避免 AppendText/RemoveParagraph/Clear 滚动或清空选区；
        // 同时启用 _Process 在选区取消后自动刷新挂起日志。
        if (HasActiveOutputSelection())
        {
            _outputViewDirty = true;
            SetProcess(enable: true);
            return;
        }

        if (_outputViewDirty)
        {
            FlushBufferedLinesToOutputView();
            return;
        }

        ApplyIncrementalOutputUpdate(removedCount, newStartIndex);
    }

    private bool HasActiveOutputSelection()
    {
        return _outputView is not null &&
               GodotObject.IsInstanceValid(_outputView) &&
               !string.IsNullOrEmpty(_outputView.GetSelectedText());
    }

    private void ApplyIncrementalOutputUpdate(int removedCount, int newStartIndex)
    {
        if (_outputView is null || !GodotObject.IsInstanceValid(_outputView))
        {
            _outputViewDirty = true;
            return;
        }

        if (newStartIndex == 0 && removedCount > 0)
        {
            FlushBufferedLinesToOutputView();
            return;
        }

        for (var i = 0; i < removedCount; i++)
        {
            if (!_outputView.RemoveParagraph(0))
            {
                FlushBufferedLinesToOutputView();
                return;
            }
        }

        for (var i = newStartIndex; i < _formattedLogLines.Count; i++)
        {
            _outputView.AppendText(_formattedLogLines[i]);
        }
    }

    private void FlushBufferedLinesToOutputView()
    {
        if (_outputView is null || !GodotObject.IsInstanceValid(_outputView))
        {
            _outputViewDirty = true;
            return;
        }

        _outputView.Clear();
        for (var i = 0; i < _formattedLogLines.Count; i++)
        {
            _outputView.AppendText(_formattedLogLines[i]);
        }

        _outputViewDirty = false;
    }

    /// <summary>提交并执行一行斜杠命令（可由 UI 回车或自动化验收脚本直接调用）。</summary>
    /// <param name="rawInput">原始命令行文本。</param>
    /// <returns>结构化命令执行结果。</returns>
    public async Task<SlashCommandResult> SubmitCommandAsync(string rawInput)
    {
        var trimmed = (rawInput ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return SlashCommandResult.Ok(string.Empty);
        }

        RecordHistory(trimmed);
        AppendLine($"> {trimmed}", "#E8C97A");

        try
        {
            var result = await ExecuteCommandCoreAsync(trimmed).ConfigureAwait(true);
            if (!string.IsNullOrWhiteSpace(result.Message))
            {
                AppendLine(result.Message, result.Succeeded ? "#C8F0EC" : "#F28474");
            }

            return result;
        }
        catch (Exception ex)
        {
            var err = $"Command error: {ex.Message}";
            AppendLine(err, "#F28474");
            return SlashCommandResult.Fail(err);
        }
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (IsActionToggleTriggered(@event) || IsGamepadToggleEventTriggered(@event))
        {
            Toggle();
            GetViewport()?.SetInputAsHandled();
            return;
        }

        if (@event is InputEventKey { Pressed: true } keyEvent)
        {
            if (IsKeyboardToggleTriggered(keyEvent))
            {
                Toggle();
                GetViewport()?.SetInputAsHandled();
                return;
            }

            if (Visible && HandleOpenKeyInput(keyEvent))
            {
                GetViewport()?.SetInputAsHandled();
                return;
            }
        }

        if (Visible && _options.BlockWorldInputWhenOpen && ShouldConsumeOpenInput(@event))
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _ShortcutInput(InputEvent @event)
    {
        if (Visible && _options.BlockWorldInputWhenOpen)
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (Visible && _options.BlockWorldInputWhenOpen)
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && _options.BlockWorldInputWhenOpen)
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    private bool ShouldConsumeOpenInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseButton)
        {
            return ShouldConsumeOpenMouseButton(mouseButton.Pressed, IsPointInsideConsolePanel(mouseButton.Position));
        }

        if (@event is InputEventMouseMotion mouseMotion)
        {
            return !IsPointInsideConsolePanel(mouseMotion.Position);
        }

        if (@event is InputEventKey)
        {
            var isInputFocused = _inputEdit is not null &&
                                 GodotObject.IsInstanceValid(_inputEdit) &&
                                 _inputEdit.HasFocus();
            return !isInputFocused;
        }

        return @event is InputEventJoypadButton or InputEventJoypadMotion or InputEventAction or InputEventPanGesture or InputEventMagnifyGesture;
    }

    private bool IsPointInsideConsolePanel(Vector2 viewportPosition)
    {
        return _panel is not null &&
               GodotObject.IsInstanceValid(_panel) &&
               _panel.GetGlobalRect().HasPoint(viewportPosition);
    }

    private Task<SlashCommandResult> ExecuteCommandCoreAsync(string trimmed)
    {
        if (_options.EnableBuiltInCommands && TryExecuteBuiltInCommand(trimmed, out var builtInResult))
        {
            return Task.FromResult(builtInResult);
        }

        if (_options.AsyncCommandExecutor is not null)
        {
            return _options.AsyncCommandExecutor(trimmed);
        }

        if (_options.Registry is not null)
        {
            return Task.FromResult(_options.Registry.Execute(trimmed));
        }

        return Task.FromResult(SlashCommandResult.Fail("No command registry or executor is configured."));
    }

    private bool IsActionToggleTriggered(InputEvent @event)
    {
        if (string.IsNullOrWhiteSpace(_options.ToggleActionName))
        {
            return false;
        }

        if (@event is InputEventKey { Echo: true })
        {
            return false;
        }

        var actionName = ResolveToggleActionName(_options.ToggleActionName);
        return InputMap.HasAction(actionName) && @event.IsActionPressed(actionName, allowEcho: false);
    }

    private bool IsGamepadToggleEventTriggered(InputEvent @event)
    {
        if (!_options.EnableGamepadToggle || @event is not InputEventJoypadButton { Pressed: true } joyButton)
        {
            return false;
        }

        return IsGamepadToggleChordTriggered(
            joyButton.ButtonIndex,
            _options.GamepadTogglePrimaryButton,
            _options.GamepadToggleSecondaryButton,
            button => global::Godot.Input.IsJoyButtonPressed(joyButton.Device, button));
    }

    private bool IsKeyboardToggleTriggered(InputEventKey keyEvent)
    {
        if (keyEvent.Echo || !string.IsNullOrWhiteSpace(_options.ToggleActionName))
        {
            return false;
        }

        var isTextInputFocused = GetViewport()?.GuiGetFocusOwner() is LineEdit or TextEdit or CodeEdit;
        return IsDefaultToggleKey(
            keyEvent.Keycode,
            keyEvent.PhysicalKeycode,
            keyEvent.KeyLabel,
            keyEvent.Unicode,
            Visible,
            isTextInputFocused);
    }

    /// <summary>
    ///     判定默认控制台切换快捷键（<c>`</c>、<c>~</c>、<c>F10</c> 及中文 IME 常见全角点 <c>·</c>），
    ///     当控制台未打开且焦点位于外部文本输入控件时抑制字符切换键以免打断输入（纯托管可测试辅助）。
    /// </summary>
    /// <param name="keycode">逻辑键码。</param>
    /// <param name="physicalKeycode">物理键码。</param>
    /// <param name="keyLabel">键盘布局标签键码。</param>
    /// <param name="unicode">事件 Unicode 码点。</param>
    /// <param name="isConsoleOpen">控制台当前是否处于打开状态。</param>
    /// <param name="isTextInputFocused">当前焦点是否位于外部文本输入控件。</param>
    /// <returns>应切换控制台显隐状态时返回 <see langword="true" />。</returns>
    internal static bool IsDefaultToggleKey(
        Key keycode,
        Key physicalKeycode,
        Key keyLabel,
        long unicode,
        bool isConsoleOpen,
        bool isTextInputFocused)
    {
        if (GodotImeKeyHelper.MatchesKey(keycode, physicalKeycode, Key.F10, keyLabel))
        {
            return true;
        }

        var isBacktickOrTilde =
            GodotImeKeyHelper.MatchesKey(keycode, physicalKeycode, Key.Quoteleft, keyLabel) ||
            GodotImeKeyHelper.MatchesKey(keycode, physicalKeycode, Key.Asciitilde, keyLabel) ||
            unicode is '`' or '~' or '\u00B7';
        if (!isBacktickOrTilde)
        {
            return false;
        }

        return isConsoleOpen || !isTextInputFocused;
    }

    private bool HandleOpenKeyInput(InputEventKey keyEvent)
    {
        if (keyEvent.Keycode == Key.Escape)
        {
            if (_suggestionList is { Visible: true })
            {
                HideSuggestions();
            }
            else
            {
                Close();
            }

            return true;
        }

        if (keyEvent.Keycode == Key.Tab)
        {
            AcceptSelectedSuggestion();
            return true;
        }

        if (keyEvent.Keycode == Key.Up)
        {
            if (_suggestionList is { Visible: true } && _currentSuggestions.Count > 0)
            {
                MoveSuggestionSelection(-1);
                return true;
            }

            NavigateHistory(-1);
            return true;
        }

        if (keyEvent.Keycode == Key.Down)
        {
            if (_suggestionList is { Visible: true } && _currentSuggestions.Count > 0)
            {
                MoveSuggestionSelection(1);
                return true;
            }

            NavigateHistory(1);
            return true;
        }

        return false;
    }

    private void MoveSuggestionSelection(int delta)
    {
        if (_suggestionList is null || !GodotObject.IsInstanceValid(_suggestionList) || _currentSuggestions.Count == 0)
        {
            return;
        }

        var selected = _suggestionList.GetSelectedItems();
        var currentIndex = selected.Length > 0 ? selected[0] : 0;
        var nextIndex = (currentIndex + delta + _currentSuggestions.Count) % _currentSuggestions.Count;
        _suggestionList.Select(nextIndex);
        _suggestionList.EnsureCurrentIsVisible();
    }

    private void BuildVisualTree()
    {
        var inputShield = new Control
        {
            Name = "DebugConsoleInputShield",
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        inputShield.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(inputShield);

        var panel = new PanelContainer
        {
            Name = "DebugConsolePanel",
            AnchorLeft = 0f,
            AnchorRight = 1f,
            AnchorTop = 0f,
            AnchorBottom = 0.42f,
            OffsetLeft = 20f,
            OffsetRight = -20f,
            OffsetTop = 12f,
            OffsetBottom = 0f,
            CustomMinimumSize = new Vector2(480f, 260f),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        panel.AddThemeStyleboxOverride(CachedNames.Panel, _options.PanelStyle ?? CreateDefaultPanelStyle());
        inputShield.AddChild(panel);
        _panel = panel;

        var rootCol = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        rootCol.AddThemeConstantOverride(CachedNames.Separation, 8);
        panel.AddChild(rootCol);

        rootCol.AddChild(BuildHeaderRow());
        _quickDockHost = new VBoxContainer
        {
            Name = "QuickDockHost",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Visible = false,
        };
        rootCol.AddChild(_quickDockHost);
        ApplyQuickDockSlot();
        rootCol.AddChild(BuildOutputView());
        rootCol.AddChild(BuildSuggestionList());
        rootCol.AddChild(BuildInputEdit());
    }

    private void ApplyPanelStyle()
    {
        if (_panel is not null && GodotObject.IsInstanceValid(_panel))
        {
            _panel.AddThemeStyleboxOverride(CachedNames.Panel, _options.PanelStyle ?? CreateDefaultPanelStyle());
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

    private HBoxContainer BuildHeaderRow()
    {
        var row = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride(CachedNames.Separation, 6);
        _titleLabel = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(_titleLabel);

        _copyButton = CreateToolButton(OnCopyPressed);
        _exportButton = CreateToolButton(OnExportPressed);
        _clearButton = CreateToolButton(ClearOutput);
        _closeButton = CreateToolButton(Close);
        row.AddChild(_copyButton);
        row.AddChild(_exportButton);
        row.AddChild(_clearButton);
        row.AddChild(_closeButton);
        return row;
    }

    private RichTextLabel BuildOutputView()
    {
        _outputView = new RichTextLabel
        {
            Name = "ConsoleOutput",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            BbcodeEnabled = true,
            ScrollFollowing = true,
            SelectionEnabled = true,
            FocusMode = Control.FocusModeEnum.None,
        };
        return _outputView;
    }

    private ItemList BuildSuggestionList()
    {
        _suggestionList = new ItemList
        {
            Name = "ConsoleSuggestions",
            Visible = false,
            CustomMinimumSize = new Vector2(0f, 84f),
            FocusMode = Control.FocusModeEnum.None,
        };
        _suggestionList.ItemActivated += OnSuggestionActivated;
        return _suggestionList;
    }

    private LineEdit BuildInputEdit()
    {
        _inputEdit = new LineEdit
        {
            Name = "ConsoleInputEdit",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, 34f),
            KeepEditingOnTextSubmit = true,
            CaretBlink = true,
        };
        _inputEdit.TextSubmitted += OnInputSubmitted;
        _inputEdit.TextChanged += RefreshSuggestions;
        return _inputEdit;
    }

    private static Button CreateToolButton(Action onPressed)
    {
        var button = new Button
        {
            CustomMinimumSize = new Vector2(56f, 26f),
            FocusMode = Control.FocusModeEnum.None,
        };
        button.Pressed += onPressed;
        return button;
    }

    private static void SetButtonText(Button? button, string text)
    {
        if (button is not null && GodotObject.IsInstanceValid(button))
        {
            button.Text = text;
        }
    }

    private void OnInputSubmitted(string submittedText)
    {
        if (_inputEdit is not null && GodotObject.IsInstanceValid(_inputEdit))
        {
            _inputEdit.Text = string.Empty;
        }

        _historyCursor = -1;
        HideSuggestions();
        _ = SubmitCommandAsync(submittedText);
    }

    private void RefreshSuggestions(string rawInput)
    {
        if (_suggestionList is null || !GodotObject.IsInstanceValid(_suggestionList))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(rawInput))
        {
            HideSuggestions();
            return;
        }

        var suggestions = ResolveSuggestions(rawInput);
        _currentSuggestions = suggestions;
        _suggestionList.Clear();
        if (suggestions.Count == 0)
        {
            _suggestionList.Visible = false;
            return;
        }

        for (var i = 0; i < suggestions.Count; i++)
        {
            var item = suggestions[i];
            var display = string.IsNullOrWhiteSpace(item.DisplayText) ? item.InsertText : item.DisplayText;
            var label = string.IsNullOrWhiteSpace(item.Description) ? display : $"{display}  —  {item.Description}";
            _suggestionList.AddItem(label);
        }

        _suggestionList.Select(0);
        _suggestionList.Visible = true;
    }

    private IReadOnlyList<GodotDebugConsoleSuggestion> ResolveSuggestions(string rawInput)
    {
        if (_options.CompletionProvider is not null)
        {
            return _options.CompletionProvider(rawInput);
        }

        return BuildDefaultSuggestions(
            rawInput,
            _options.Registry,
            _options.CommandVisibilityFilter,
            _options.EnableBuiltInCommands);
    }

    private void AcceptSelectedSuggestion()
    {
        if (_inputEdit is null || !GodotObject.IsInstanceValid(_inputEdit))
        {
            return;
        }

        if (_currentSuggestions.Count == 0)
        {
            RefreshSuggestions(_inputEdit.Text);
        }

        if (_currentSuggestions.Count > 0)
        {
            var index = 0;
            if (_suggestionList is not null && GodotObject.IsInstanceValid(_suggestionList))
            {
                var selected = _suggestionList.GetSelectedItems();
                if (selected.Length > 0 && selected[0] >= 0 && selected[0] < _currentSuggestions.Count)
                {
                    index = selected[0];
                }
            }

            ApplySuggestion(_currentSuggestions[index]);
        }
    }

    private void OnSuggestionActivated(long index)
    {
        if (index >= 0 && index < _currentSuggestions.Count)
        {
            ApplySuggestion(_currentSuggestions[(int)index]);
        }
    }

    private void ApplySuggestion(GodotDebugConsoleSuggestion suggestion)
    {
        if (_inputEdit is null || !GodotObject.IsInstanceValid(_inputEdit))
        {
            return;
        }

        var text = ApplySuggestionText(_inputEdit.Text, suggestion);
        _inputEdit.Text = text;
        _inputEdit.CaretColumn = text.Length;
        HideSuggestions();
        FocusInputLine();
    }

    private void HideSuggestions()
    {
        _currentSuggestions = [];
        if (_suggestionList is not null && GodotObject.IsInstanceValid(_suggestionList))
        {
            _suggestionList.Clear();
            _suggestionList.Visible = false;
        }
    }

    private void OnCopyPressed()
    {
        DisplayServer.ClipboardSet(GetPlainTextLog());
        AppendLine(_options.Labels.CopiedMessage, "#8BE3E8");
    }

    private void OnExportPressed()
    {
        var path = _options.ExportLogHandler?.Invoke(GetPlainTextLog());
        if (!string.IsNullOrWhiteSpace(path))
        {
            AppendLine($"Exported: {path}", "#8BE3E8");
        }
    }

    private void FocusInputLine()
    {
        if (Visible && _inputEdit is not null && GodotObject.IsInstanceValid(_inputEdit))
        {
            _inputEdit.GrabFocus();
            _inputEdit.CaretColumn = _inputEdit.Text.Length;
        }
    }

    private void RecordHistory(string entry)
    {
        if (_history.Count > 0 && string.Equals(_history[^1], entry, StringComparison.Ordinal))
        {
            return;
        }

        _history.Add(entry);
        var maxEntries = Math.Max(8, _options.MaxHistoryEntries);
        if (_history.Count > maxEntries)
        {
            _history.RemoveAt(0);
        }
    }

    private void NavigateHistory(int direction)
    {
        if (_history.Count == 0 || _inputEdit is null || !GodotObject.IsInstanceValid(_inputEdit))
        {
            return;
        }

        if (_historyCursor < 0)
        {
            if (direction > 0)
            {
                return;
            }

            _historyDraft = _inputEdit.Text;
            _historyCursor = _history.Count - 1;
        }
        else if (_historyCursor + direction >= _history.Count)
        {
            _historyCursor = -1;
            _inputEdit.Text = _historyDraft;
            _inputEdit.CaretColumn = _historyDraft.Length;
            return;
        }
        else
        {
            _historyCursor = Math.Clamp(_historyCursor + direction, 0, _history.Count - 1);
        }

        var selected = _history[_historyCursor];
        _inputEdit.Text = selected;
        _inputEdit.CaretColumn = selected.Length;
    }

    private static StyleBoxFlat CreateDefaultPanelStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.04f, 0.05f, 0.08f, 0.94f),
            BorderColor = new Color(0.35f, 0.42f, 0.52f, 0.85f),
            ContentMarginLeft = 14f,
            ContentMarginRight = 14f,
            ContentMarginTop = 10f,
            ContentMarginBottom = 10f,
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(4);
        return style;
    }

    private StringName ResolveToggleActionName(string actionName)
    {
        if (!string.Equals(_cachedToggleAction, actionName, StringComparison.Ordinal))
        {
            _cachedToggleAction = actionName;
            _cachedToggleActionName = new StringName(actionName);
        }

        return _cachedToggleActionName!;
    }

    private static class CachedNames
    {
        /// <summary>面板样式盒主题名。</summary>
        public static readonly StringName Panel = new("panel");

        /// <summary>容器子项间距主题常量名。</summary>
        public static readonly StringName Separation = new("separation");
    }
}
