// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Acceptance;

/// <summary>
///     配置 <see cref="GodotDebugConsoleOverlay" /> 的可本地化界面文案，支持宿主在语言切换时动态刷新。
/// </summary>
public sealed record GodotDebugConsoleLabels
{
    /// <summary>控制台标题栏文本。</summary>
    public string Title { get; init; } = "Debug Console";

    /// <summary>命令行输入框占位提示文本。</summary>
    public string InputPlaceholder { get; init; } = "Type /help or a slash command...";

    /// <summary>初始欢迎日志行。</summary>
    public string WelcomeMessage { get; init; } = "Debug console ready. Type /help for available commands.";

    /// <summary>复制日志按钮文本。</summary>
    public string CopyButton { get; init; } = "Copy";

    /// <summary>导出日志按钮文本。</summary>
    public string ExportButton { get; init; } = "Export";

    /// <summary>清空日志按钮文本。</summary>
    public string ClearButton { get; init; } = "Clear";

    /// <summary>关闭控制台按钮文本。</summary>
    public string CloseButton { get; init; } = "Close";

    /// <summary>复制成功提示文案。</summary>
    public string CopiedMessage { get; init; } = "Console log copied to clipboard.";
}
