// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using Godot;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Godot.Pause;

/// <summary>
/// Godot 引擎的暂停处理器
/// 响应暂停栈状态变化，控制 SceneTree.Paused
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
public class GodotPauseHandler : IPauseHandler
{
    private readonly SceneTree _tree;
    private readonly ILogger<GodotPauseHandler> _logger;

    /// <summary>
    /// 创建 Godot 暂停处理器。
    /// </summary>
    /// <param name="tree">场景树。</param>
    public GodotPauseHandler(SceneTree tree)
        : this(tree, logger: null)
    {
    }

    /// <summary>
    /// 创建带可选日志记录器的 Godot 暂停处理器。
    /// </summary>
    /// <param name="tree">场景树。</param>
    /// <param name="logger">可选日志记录器；未提供时使用空日志记录器。</param>
    public GodotPauseHandler(SceneTree tree, ILogger<GodotPauseHandler>? logger)
    {
        _tree = tree ?? throw new ArgumentNullException(nameof(tree));
        _logger = logger ?? NullLogger<GodotPauseHandler>.Instance;
    }

    /// <summary>
    /// 处理器优先级
    /// </summary>
    public int Priority => 0;

    /// <summary>
    /// 当暂停状态变化时调用
    /// </summary>
    /// <param name="group">暂停组</param>
    /// <param name="isPaused">是否暂停</param>
    public void OnPauseStateChanged(PauseGroup group, bool isPaused)
    {
        // 只有 Global 组影响 Godot 的全局暂停
        if (group == PauseGroup.Global)
        {
            _tree.Paused = isPaused;
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("SceneTree.Paused = {IsPaused}", isPaused);
            }
        }
    }
}
