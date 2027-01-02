// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Diagnostics;
using GFramework.Godot.UI;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     默认致命错误全屏诊断覆盖层（<see cref="CanvasLayer" />）：
///     展示脱敏错误摘要与详细堆栈，提供一键复制、导出诊断包、打开导出目录与安全退出操作，
///     并在 <see cref="_ExitTree" /> 中完整解除全部按钮信号订阅，避免原生句柄或委托泄漏。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, Control, and DisplayServer runtime.")]
public partial class GodotFailureOverlay : CanvasLayer
{
    private const int DefaultOverlayLayer = 125;

    private GodotFailureOverlayLabels _labels = new();
    private GodotThemeTokens? _themeTokens;
    private string _themeTokenType = "ThemeTokens";
    private StringName? _panelThemeTypeVariation;
    private string _currentSummary = string.Empty;
    private string _currentReportText = string.Empty;
    private ColorRect? _backdrop;
    private PanelContainer? _panel;
    private Label? _titleLabel;
    private Label? _subtitleLabel;
    private Label? _summaryLabel;
    private TextEdit? _detailsEdit;
    private Label? _statusLabel;
    private Button? _copyButton;
    private Button? _exportButton;
    private Button? _openFolderButton;
    private Button? _quitButton;
    private bool _signalsBound;

    /// <summary>获取或设置可选绑定的诊断协调器；用于默认的诊断导出与打开导出目录操作。</summary>
    public GodotDiagnosticsCoordinator? Coordinator
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的自定义导出处理委托；为空时优先调用 <see cref="Coordinator" /> 导出。</summary>
    public Func<GodotDiagnosticExportResult>? ExportHandler
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的自定义打开导出目录委托；为空时优先调用 <see cref="Coordinator" /> 打开目录。</summary>
    public Func<bool>? OpenFolderHandler
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的自定义复制文本委托；为空时使用 <see cref="DisplayServer.ClipboardSet" />。</summary>
    public Action<string>? CopyHandler
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的自定义退出委托；为空时调用 <see cref="SceneTree.Quit" />。</summary>
    public Action? QuitHandler
    {
        get;
        set;
    }

    /// <summary>获取或设置界面可本地化文案集合。</summary>
    public GodotFailureOverlayLabels Labels
    {
        get => _labels;
        set
        {
            _labels = value ?? throw new ArgumentNullException(nameof(value));
            ApplyLabels();
        }
    }

    /// <summary>
    ///     获取或设置显式主题设计令牌；为 <see langword="null" /> 时自动从当前窗口或项目 <see cref="Theme" /> 读取令牌，
    ///     并在缺失时优雅降级为 <see cref="GodotThemeTokens.CreateDefaultDark" />。
    /// </summary>
    public GodotThemeTokens? ThemeTokens
    {
        get => _themeTokens;
        set
        {
            _themeTokens = value;
            ApplyThemeTokens();
        }
    }

    /// <summary>
    ///     获取或设置从活动 <see cref="Theme" /> 解析自定义令牌时使用的类型段名称（默认 <c>"ThemeTokens"</c>）。
    /// </summary>
    public string ThemeTokenType
    {
        get => _themeTokenType;
        set
        {
            _themeTokenType = string.IsNullOrWhiteSpace(value) ? "ThemeTokens" : value.Trim();
            ApplyThemeTokens();
        }
    }

    /// <summary>
    ///     获取或设置可选的主面板主题变体名称；非空且活动 <see cref="Theme" /> 定义了对应 <c>panel</c> 样式盒时，
    ///     将复用该主题变体而非写入内联样式盒覆写。
    /// </summary>
    public StringName? PanelThemeTypeVariation
    {
        get => _panelThemeTypeVariation;
        set
        {
            _panelThemeTypeVariation = value;
            ApplyThemeTokens();
        }
    }

    /// <summary>
    ///     按优先级解析致命错误覆盖层生效的主题设计令牌（纯托管可测试辅助）：
    ///     显式 <paramref name="explicitTokens" /> &gt; 活动主题 <paramref name="themeReader" /> &gt; 默认深色令牌回退。
    /// </summary>
    /// <param name="explicitTokens">调用方显式指定的主题令牌。</param>
    /// <param name="themeReader">可选的活动主题令牌读取器。</param>
    /// <returns>合并解析后的生效 <see cref="GodotThemeTokens" /> 实例。</returns>
    public static GodotThemeTokens ResolveEffectiveThemeTokens(
        GodotThemeTokens? explicitTokens,
        GodotThemeTokenReader? themeReader = null)
    {
        if (explicitTokens is not null)
        {
            return explicitTokens;
        }

        var fallback = GodotThemeTokens.CreateDefaultDark();
        return themeReader is not null
            ? GodotThemeTokens.FromReader(themeReader, fallback)
            : fallback;
    }

    /// <summary>获取当前是否正在展示致命错误覆盖层。</summary>
    public bool IsShowing => Visible;

    /// <summary>获取当前展示的完整脱敏报告文本。</summary>
    public string CurrentReportText => _currentReportText;

    /// <summary>
    ///     规范化致命错误单行摘要标题（纯托管可测试辅助）。
    /// </summary>
    /// <param name="summary">调用方提供的错误摘要。</param>
    /// <param name="exception">可选异常对象。</param>
    /// <returns>脱敏后的单行摘要标题。</returns>
    public static string FormatSummaryHeadline(string? summary, Exception? exception = null)
    {
        if (!string.IsNullOrWhiteSpace(summary))
        {
            return DiagnosticTextSanitizer.SanitizePathAndSecrets(
                GodotDiagnosticEnvironmentCollector.SanitizeSingleLine(summary, "Unexpected runtime failure."));
        }

        if (exception is not null)
        {
            var raw = string.IsNullOrWhiteSpace(exception.Message)
                ? exception.GetType().Name
                : $"{exception.GetType().Name}: {exception.Message}";
            return DiagnosticTextSanitizer.SanitizePathAndSecrets(
                GodotDiagnosticEnvironmentCollector.SanitizeSingleLine(raw, exception.GetType().Name));
        }

        return "Unexpected runtime failure.";
    }

    /// <summary>
    ///     将摘要、附加详情、异常堆栈与可选会话标识拼装为脱敏多行致命错误报告（纯托管可测试辅助）。
    /// </summary>
    /// <param name="summary">错误摘要。</param>
    /// <param name="details">可选附加诊断详情。</param>
    /// <param name="exception">可选异常对象。</param>
    /// <param name="sessionId">可选诊断会话标识。</param>
    /// <returns>可直接用于复制、展示与写入诊断包的脱敏文本。</returns>
    public static string FormatFailureReport(
        string? summary,
        string? details = null,
        Exception? exception = null,
        string? sessionId = null)
    {
        var headline = FormatSummaryHeadline(summary, exception);
        var sb = new StringBuilder(512);
        sb.AppendLine("=== Fatal Error Report ===");
        sb.AppendLine($"TimestampUtc : {DateTime.UtcNow:O}");
        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            sb.AppendLine($"SessionId    : {GodotDiagnosticEnvironmentCollector.SanitizeSingleLine(sessionId)}");
        }

        sb.AppendLine($"Summary      : {headline}");
        if (!string.IsNullOrWhiteSpace(details))
        {
            sb.AppendLine();
            sb.AppendLine("--- Details ---");
            sb.AppendLine(DiagnosticTextSanitizer.SanitizePathAndSecrets(details.Trim()));
        }

        if (exception is not null)
        {
            sb.AppendLine();
            sb.AppendLine("--- Exception ---");
            sb.AppendLine(DiagnosticTextSanitizer.SanitizePathAndSecrets(exception.ToString()));
        }

        return sb.ToString().TrimEnd();
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        Name = "GodotFailureOverlay";
        if (Layer <= 1)
        {
            Layer = DefaultOverlayLayer;
        }

        ProcessMode = ProcessModeEnum.Always;
        Visible = false;
        BuildVisualTree();
        ApplyThemeTokens();
        BindSignals();
        ApplyLabels();
        RefreshRenderedContent();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        UnbindSignals();
    }

    /// <summary>展示致命错误覆盖层并填充摘要与脱敏详情。</summary>
    /// <param name="summary">人类可读错误摘要。</param>
    /// <param name="details">可选附加详情文本。</param>
    /// <param name="exception">可选异常对象。</param>
    public void ShowFailure(string summary, string? details = null, Exception? exception = null)
    {
        _currentSummary = FormatSummaryHeadline(summary, exception);
        _currentReportText = FormatFailureReport(summary, details, exception, Coordinator?.SessionId);
        RefreshRenderedContent();
        SetStatusText(string.Empty);
        Visible = true;
        UpdateActionButtonsVisibility();
    }

    /// <summary>使用指定异常对象展示致命错误覆盖层。</summary>
    /// <param name="exception">未捕获异常对象。</param>
    /// <param name="contextSummary">可选上下文描述。</param>
    /// <exception cref="ArgumentNullException"><paramref name="exception" /> 为 <see langword="null" /> 时抛出。</exception>
    public void ShowFailure(Exception exception, string? contextSummary = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var summary = string.IsNullOrWhiteSpace(contextSummary)
            ? $"{exception.GetType().Name}: {exception.Message}"
            : $"{contextSummary}: {exception.GetType().Name}: {exception.Message}";
        ShowFailure(summary, details: null, exception);
    }

    /// <summary>隐藏致命错误覆盖层。</summary>
    public void HideOverlay()
    {
        Visible = false;
    }

    private void BuildVisualTree()
    {
        var defaultTokens = GodotThemeTokens.CreateDefaultDark();
        _backdrop = new ColorRect
        {
            Name = "FailureBackdrop",
            Color = defaultTokens.OverlayScrim,
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        _backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(_backdrop);

        var center = new CenterContainer
        {
            Name = "FailureCenter",
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _backdrop.AddChild(center);

        _panel = new PanelContainer
        {
            Name = "FailurePanel",
            CustomMinimumSize = new Vector2(680f, 420f),
            MouseFilter = Control.MouseFilterEnum.Stop,
        };
        center.AddChild(_panel);
        _panel.AddChild(BuildContentColumn());
    }

    private VBoxContainer BuildContentColumn()
    {
        var column = new VBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        column.AddThemeConstantOverride("separation", 10);

        _titleLabel = new Label();
        column.AddChild(_titleLabel);

        _subtitleLabel = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        column.AddChild(_subtitleLabel);

        _summaryLabel = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        column.AddChild(_summaryLabel);

        _detailsEdit = new TextEdit
        {
            Name = "FailureDetailsEdit",
            Editable = false,
            WrapMode = TextEdit.LineWrappingMode.Boundary,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(620f, 200f),
        };
        column.AddChild(_detailsEdit);

        _statusLabel = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        column.AddChild(_statusLabel);

        column.AddChild(BuildActionRow());
        return column;
    }

    private void ApplyThemeTokens()
    {
        var activeTheme = ResolveActiveTheme();
        var tokens = ResolveRuntimeThemeTokens(activeTheme);

        if (_backdrop is not null && GodotObject.IsInstanceValid(_backdrop))
        {
            _backdrop.Color = tokens.OverlayScrim;
        }

        ApplyPanelTheme(activeTheme, tokens);
        if (_titleLabel is not null && GodotObject.IsInstanceValid(_titleLabel))
        {
            _titleLabel.AddThemeFontSizeOverride("font_size", tokens.FontSizeSubtitle);
            _titleLabel.AddThemeColorOverride("font_color", tokens.Danger);
        }

        if (_subtitleLabel is not null && GodotObject.IsInstanceValid(_subtitleLabel))
        {
            _subtitleLabel.AddThemeColorOverride("font_color", tokens.TextMuted);
        }

        if (_summaryLabel is not null && GodotObject.IsInstanceValid(_summaryLabel))
        {
            _summaryLabel.AddThemeColorOverride("font_color", tokens.Warning);
        }

        if (_statusLabel is not null && GodotObject.IsInstanceValid(_statusLabel))
        {
            _statusLabel.AddThemeColorOverride("font_color", tokens.Success);
        }
    }

    private void ApplyPanelTheme(Theme? activeTheme, GodotThemeTokens tokens)
    {
        if (_panel is null || !GodotObject.IsInstanceValid(_panel))
        {
            return;
        }

        if (_panelThemeTypeVariation is { IsEmpty: false } variation)
        {
            _panel.ThemeTypeVariation = variation;
            if (activeTheme is not null && activeTheme.HasStylebox("panel", variation))
            {
                _panel.RemoveThemeStyleboxOverride("panel");
                return;
            }
        }
        else
        {
            _panel.ThemeTypeVariation = new StringName();
        }

        _panel.AddThemeStyleboxOverride("panel", CreateDefaultPanelStyle(tokens));
    }

    private Theme? ResolveActiveTheme()
    {
        if (IsInsideTree() && GetWindow() is { Theme: { } windowTheme })
        {
            return windowTheme;
        }

        return ThemeDB.GetProjectTheme();
    }

    private GodotThemeTokens ResolveRuntimeThemeTokens(Theme? activeTheme)
    {
        if (_themeTokens is not null)
        {
            return _themeTokens;
        }

        return activeTheme is not null
            ? GodotThemeTokens.FromTheme(activeTheme, _themeTokenType, GodotThemeTokens.CreateDefaultDark())
            : GodotThemeTokens.CreateDefaultDark();
    }

    private HBoxContainer BuildActionRow()
    {
        var row = new HBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Alignment = BoxContainer.AlignmentMode.End,
        };
        row.AddThemeConstantOverride("separation", 8);

        _copyButton = CreateActionButton("CopyDetailsButton");
        _exportButton = CreateActionButton("ExportDiagnosticsButton");
        _openFolderButton = CreateActionButton("OpenExportFolderButton");
        _quitButton = CreateActionButton("QuitApplicationButton");

        row.AddChild(_copyButton);
        row.AddChild(_exportButton);
        row.AddChild(_openFolderButton);
        row.AddChild(_quitButton);
        return row;
    }

    private static Button CreateActionButton(string name)
    {
        return new Button
        {
            Name = name,
            CustomMinimumSize = new Vector2(116f, 34f),
        };
    }

    private void BindSignals()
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

        if (_openFolderButton is not null && GodotObject.IsInstanceValid(_openFolderButton))
        {
            _openFolderButton.Pressed += OnOpenFolderPressed;
        }

        if (_quitButton is not null && GodotObject.IsInstanceValid(_quitButton))
        {
            _quitButton.Pressed += OnQuitPressed;
        }

        _signalsBound = true;
    }

    private void UnbindSignals()
    {
        if (!_signalsBound)
        {
            return;
        }

        if (_copyButton is not null && GodotObject.IsInstanceValid(_copyButton))
        {
            _copyButton.Pressed -= OnCopyPressed;
        }

        if (_exportButton is not null && GodotObject.IsInstanceValid(_exportButton))
        {
            _exportButton.Pressed -= OnExportPressed;
        }

        if (_openFolderButton is not null && GodotObject.IsInstanceValid(_openFolderButton))
        {
            _openFolderButton.Pressed -= OnOpenFolderPressed;
        }

        if (_quitButton is not null && GodotObject.IsInstanceValid(_quitButton))
        {
            _quitButton.Pressed -= OnQuitPressed;
        }

        _signalsBound = false;
    }

    private void ApplyLabels()
    {
        if (_titleLabel is not null && GodotObject.IsInstanceValid(_titleLabel))
        {
            _titleLabel.Text = _labels.Title;
        }

        if (_subtitleLabel is not null && GodotObject.IsInstanceValid(_subtitleLabel))
        {
            _subtitleLabel.Text = _labels.Subtitle;
        }

        SetButtonText(_copyButton, _labels.CopyButton);
        SetButtonText(_exportButton, _labels.ExportButton);
        SetButtonText(_openFolderButton, _labels.OpenFolderButton);
        SetButtonText(_quitButton, _labels.QuitButton);
        UpdateActionButtonsVisibility();
    }

    private void UpdateActionButtonsVisibility()
    {
        var canExport = ExportHandler is not null || Coordinator is not null;
        var canOpenFolder = OpenFolderHandler is not null || Coordinator is not null;
        if (_exportButton is not null && GodotObject.IsInstanceValid(_exportButton))
        {
            _exportButton.Visible = canExport;
        }

        if (_openFolderButton is not null && GodotObject.IsInstanceValid(_openFolderButton))
        {
            _openFolderButton.Visible = canOpenFolder;
        }
    }

    private void RefreshRenderedContent()
    {
        if (_summaryLabel is not null && GodotObject.IsInstanceValid(_summaryLabel))
        {
            _summaryLabel.Text = _currentSummary;
        }

        if (_detailsEdit is not null && GodotObject.IsInstanceValid(_detailsEdit))
        {
            _detailsEdit.Text = _currentReportText;
        }
    }

    private void SetStatusText(string text)
    {
        if (_statusLabel is not null && GodotObject.IsInstanceValid(_statusLabel))
        {
            _statusLabel.Text = text;
        }
    }

    private void OnCopyPressed()
    {
        if (CopyHandler is not null)
        {
            CopyHandler(_currentReportText);
        }
        else
        {
            DisplayServer.ClipboardSet(_currentReportText);
        }

        SetStatusText(_labels.CopiedStatus);
    }

    private void OnExportPressed()
    {
        GodotDiagnosticExportResult result;
        if (ExportHandler is not null)
        {
            result = ExportHandler();
        }
        else if (Coordinator is not null)
        {
            result = Coordinator.ExportBundleWithWatermark(
                "fatal_diag",
                [new DiagnosticBundleEntry("fatal_error.txt", _currentReportText)]);
        }
        else
        {
            SetStatusText(_labels.ExportFailedStatusPrefix + "No diagnostics coordinator is configured.");
            return;
        }

        SetStatusText(result.Succeeded
            ? _labels.ExportedStatusPrefix + result.FileNameOrError
            : _labels.ExportFailedStatusPrefix + result.FileNameOrError);
    }

    private void OnOpenFolderPressed()
    {
        var opened = OpenFolderHandler is not null
            ? OpenFolderHandler()
            : Coordinator?.OpenExportFolder() ?? false;
        SetStatusText(opened ? _labels.FolderOpenedStatus : _labels.FolderOpenFailedStatus);
    }

    private void OnQuitPressed()
    {
        if (QuitHandler is not null)
        {
            QuitHandler();
            return;
        }

        GetTree()?.Quit(1);
    }

    private static void SetButtonText(Button? button, string text)
    {
        if (button is not null && GodotObject.IsInstanceValid(button))
        {
            button.Text = text;
        }
    }

    private static StyleBoxFlat CreateDefaultPanelStyle(GodotThemeTokens tokens)
    {
        var style = new StyleBoxFlat
        {
            BgColor = tokens.Surface,
            BorderColor = tokens.Danger,
            ContentMarginLeft = tokens.PaddingLg,
            ContentMarginRight = tokens.PaddingLg,
            ContentMarginTop = tokens.PaddingLg,
            ContentMarginBottom = tokens.PaddingLg,
        };
        style.SetBorderWidthAll(Math.Max(1, tokens.FocusBorderWidth));
        style.SetCornerRadiusAll(Math.Max(0, tokens.RadiusMd));
        return style;
    }
}
