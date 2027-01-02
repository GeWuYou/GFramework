// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Logging;
using GFramework.Godot.UI;
using Microsoft.Extensions.Logging;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     配置 <see cref="GodotDiagnosticsRuntime" /> 的一站式日志、全局崩溃捕获与致命错误覆盖层接入选项。
/// </summary>
public sealed class GodotDiagnosticsRuntimeOptions
{
    /// <summary>获取或设置可选的诊断根目录路径；非空且未传入既有 <see cref="GodotDiagnosticsCoordinator" /> 时自动创建磁盘会话协调器，为空时以无磁盘纯内存模式运行。</summary>
    public string? RootDirectory
    {
        get;
        set;
    }

    /// <summary>获取或设置当前应用版本号（写入诊断会话元数据）。</summary>
    public string AppVersion { get; set; } = "unknown";

    /// <summary>获取或设置是否跳过采集 Godot 默认 <c>user://logs</c> 目录（无头/冒烟模式建议设为 <see langword="true" />）。</summary>
    public bool SkipEngineLogCollection
    {
        get;
        set;
    }

    /// <summary>获取或设置磁盘保留的最大历史会话目录数（默认 <c>5</c>）。</summary>
    public int MaxRetainedSessions { get; set; } = 5;

    /// <summary>获取或设置导出诊断包时附带的最多历史会话数（默认 <c>2</c>）。</summary>
    public int MaxExportedRecentSessions { get; set; } = 2;

    /// <summary>获取或设置内存结构化诊断事件环形缓冲上限（默认 <c>256</c>）。</summary>
    public int MaxEventEntries { get; set; } = 256;

    /// <summary>获取或设置可选显式会话标识；为空时自动生成。</summary>
    public string? SessionId
    {
        get;
        set;
    }

    /// <summary>获取或设置是否在构造时自动挂载进程级未捕获异常与未观察任务异常处理器（默认 <see langword="true" />）。</summary>
    public bool AttachGlobalCrashHandlers { get; set; } = true;

    /// <summary>获取或设置记录 <see cref="TaskScheduler.UnobservedTaskException" /> 后是否标记已观察（默认 <see langword="false" />）。</summary>
    public bool MarkUnobservedTaskObserved
    {
        get;
        set;
    }

    /// <summary>获取或设置在未观测到致命故障时释放运行时是否自动标记本次会话为正常退出（默认 <see langword="true" />）。</summary>
    public bool MarkCleanShutdownOnDispose { get; set; } = true;

    /// <summary>获取或设置创建内部 <see cref="ILoggerFactory" /> 时是否自动接入 <see cref="GodotLog.Provider" />（默认 <see langword="true" />）。</summary>
    public bool AttachGodotLogProvider { get; set; } = true;

    /// <summary>获取或设置可选的 <see cref="GodotLog.Configure" /> 配置回调。</summary>
    public Action<GodotLoggerOptions>? ConfigureLogging
    {
        get;
        set;
    }

    /// <summary>获取或设置当 <see cref="GodotLog" /> 已提前完成初始化时是否忽略重复配置异常（默认 <see langword="true" />）。</summary>
    public bool IgnoreAlreadyConfiguredLogging { get; set; } = true;

    /// <summary>获取或设置内部 <see cref="ILoggerFactory" /> 的最低日志级别（默认 <see cref="LogLevel.Information" />）。</summary>
    public LogLevel MinimumLogLevel { get; set; } = LogLevel.Information;

    /// <summary>获取或设置需要一并挂接到内部 <see cref="ILoggerFactory" /> 的附加日志提供器（运行时不接管其生命周期）。</summary>
    public IReadOnlyList<ILoggerProvider> AdditionalLoggerProviders { get; set; } = [];

    /// <summary>获取或设置记录致命故障日志时使用的分类名。</summary>
    public string FailureLoggerCategory { get; set; } = "GFramework.Godot.Diagnostics";

    /// <summary>获取或设置致命错误覆盖层使用的本地化文案集合；为空时使用默认英文文案。</summary>
    public GodotFailureOverlayLabels? OverlayLabels
    {
        get;
        set;
    }

    /// <summary>获取或设置覆盖层显式主题设计令牌；为空时优先读取活动 <see cref="Theme" /> 并按需降级至默认深色令牌。</summary>
    public GodotThemeTokens? OverlayThemeTokens
    {
        get;
        set;
    }

    /// <summary>获取或设置覆盖层从活动 <see cref="Theme" /> 解析令牌时的类型段名称（默认 <c>"ThemeTokens"</c>）。</summary>
    public string OverlayThemeTokenType { get; set; } = "ThemeTokens";

    /// <summary>获取或设置覆盖层主面板的可选主题变体名称。</summary>
    public StringName? OverlayPanelThemeTypeVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置捕获到致命异常时的附加观察回调（其内部异常会被安全隔离）。</summary>
    public Action<Exception, string>? OnFailureObserved
    {
        get;
        set;
    }

    /// <summary>获取或设置致命错误覆盖层退出按钮的自定义退出回调。</summary>
    public Action? QuitHandler
    {
        get;
        set;
    }
}
