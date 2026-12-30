// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     配置 <see cref="GodotFailureOverlay" /> 的可本地化致命错误界面文案。
/// </summary>
public sealed record GodotFailureOverlayLabels
{
    /// <summary>致命错误面板标题文案。</summary>
    public string Title { get; init; } = "Unexpected Runtime Error";

    /// <summary>引导玩家收集诊断信息或退出的说明文案。</summary>
    public string Subtitle { get; init; } = "An unrecoverable error occurred. You can copy details or export a diagnostics bundle before quitting.";

    /// <summary>复制错误详情按钮文案。</summary>
    public string CopyButton { get; init; } = "Copy Details";

    /// <summary>导出诊断压缩包按钮文案。</summary>
    public string ExportButton { get; init; } = "Export Diagnostics";

    /// <summary>打开导出目录按钮文案。</summary>
    public string OpenFolderButton { get; init; } = "Open Export Folder";

    /// <summary>退出程序按钮文案。</summary>
    public string QuitButton { get; init; } = "Quit";

    /// <summary>复制成功后的状态提示文案。</summary>
    public string CopiedStatus { get; init; } = "Error details copied to clipboard.";

    /// <summary>导出成功后的状态提示前缀文案。</summary>
    public string ExportedStatusPrefix { get; init; } = "Exported diagnostics bundle: ";

    /// <summary>导出失败后的状态提示前缀文案。</summary>
    public string ExportFailedStatusPrefix { get; init; } = "Diagnostics export failed: ";

    /// <summary>打开导出目录成功后的状态提示文案。</summary>
    public string FolderOpenedStatus { get; init; } = "Opened diagnostics export folder.";

    /// <summary>打开导出目录失败后的状态提示文案。</summary>
    public string FolderOpenFailedStatus { get; init; } = "Could not open diagnostics export folder.";
}
