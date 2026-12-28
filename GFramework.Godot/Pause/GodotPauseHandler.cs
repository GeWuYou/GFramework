// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using Godot;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Godot.Pause;

/// <summary>
///     Godot 引擎的暂停处理器，响应暂停栈状态变化并控制 <see cref="SceneTree.Paused" />，
///     同时支持通过 <see cref="BindGroup" /> 将任意 <see cref="PauseGroup" /> 映射到特定 <see cref="Node" /> 的 <see cref="Node.ProcessMode" />。
/// </summary>
/// <param name="tree">场景树。</param>
/// <param name="logger">可选日志记录器；未提供时使用空日志记录器。</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="tree" /> 为 <see langword="null" /> 时抛出。
/// </exception>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
public class GodotPauseHandler(SceneTree tree, ILogger<GodotPauseHandler>? logger) : IPauseHandler
{
    private readonly SceneTree _tree = tree ?? throw new ArgumentNullException(nameof(tree));
    private readonly ILogger<GodotPauseHandler> _logger = logger ?? NullLogger<GodotPauseHandler>.Instance;
    private readonly PauseGroupBindingTable<Node> _groupBindings = new(
        isValid: static node => GodotObject.IsInstanceValid(node) && !node.IsQueuedForDeletion(),
        getMode: static node => node.ProcessMode,
        setMode: static (node, mode) => node.ProcessMode = mode);

    /// <summary>
    ///     创建 Godot 暂停处理器。
    /// </summary>
    /// <param name="tree">场景树。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="tree" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public GodotPauseHandler(SceneTree tree)
        : this(tree, logger: null)
    {
    }

    /// <summary>
    /// 处理器优先级
    /// </summary>
    public int Priority => 0;

    /// <summary>
    ///     将指定节点绑定到目标暂停组；当该组进入暂停态时将节点切换至 <paramref name="pausedMode" />，恢复时还原至 <paramref name="resumedMode" />。
    /// </summary>
    /// <param name="group">要监听的暂停组（如 <see cref="PauseGroup.Gameplay" /> 或 <see cref="PauseGroup.Animation" />）。</param>
    /// <param name="node">受控的目标节点。</param>
    /// <param name="pausedMode">暂停时应用的处理模式（默认 <see cref="Node.ProcessModeEnum.Disabled" />）。</param>
    /// <param name="resumedMode">恢复时应用的处理模式；为 <see langword="null" /> 时自动记录绑定瞬间节点的当前 <see cref="Node.ProcessMode" />。</param>
    /// <param name="currentlyPaused">可选初始暂停态；为 <see langword="true" /> 时立即应用 <paramref name="pausedMode" />。</param>
    /// <returns>用于解除该组绑定的句柄。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="node" /> 为 <see langword="null" /> 时抛出。</exception>
    public IDisposable BindGroup(
        PauseGroup group,
        Node node,
        Node.ProcessModeEnum pausedMode = Node.ProcessModeEnum.Disabled,
        Node.ProcessModeEnum? resumedMode = null,
        bool currentlyPaused = false)
    {
        ArgumentNullException.ThrowIfNull(node);
        return _groupBindings.Bind(group, node, pausedMode, resumedMode, currentlyPaused);
    }

    /// <summary>
    ///     解除指定节点在目标暂停组上的绑定。
    /// </summary>
    /// <param name="group">暂停组。</param>
    /// <param name="node">目标节点。</param>
    /// <returns>成功找到并解除返回 <see langword="true" />。</returns>
    public bool UnbindGroup(PauseGroup group, Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return _groupBindings.Unbind(group, node);
    }

    /// <summary>
    ///     清除所有暂停组节点绑定。
    /// </summary>
    public void UnbindAll() => _groupBindings.Clear();

    /// <summary>
    /// 当暂停状态变化时调用
    /// </summary>
    /// <param name="group">暂停组</param>
    /// <param name="isPaused">是否暂停</param>
    public void OnPauseStateChanged(PauseGroup group, bool isPaused)
    {
        // Global 组控制 Godot 场景树全局暂停。
        if (group == PauseGroup.Global)
        {
            _tree.Paused = isPaused;
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("SceneTree.Paused = {IsPaused}", isPaused);
            }
        }

        _groupBindings.Apply(group, isPaused);
    }

    /// <summary>
    ///     纯托管的暂停组到节点处理模式映射表，供 <see cref="GodotPauseHandler" /> 与无头单元测试复用。
    /// </summary>
    /// <typeparam name="TTarget">受控节点目标类型。</typeparam>
    internal sealed class PauseGroupBindingTable<TTarget>(
        Func<TTarget, bool> isValid,
        Func<TTarget, Node.ProcessModeEnum> getMode,
        Action<TTarget, Node.ProcessModeEnum> setMode)
        where TTarget : class
    {
        private readonly Dictionary<PauseGroup, List<GroupBinding>> _bindings = [];
        private readonly Dictionary<PauseGroup, bool> _groupPausedStates = [];

        /// <summary>绑定目标对象到指定暂停组并返回可释放的解绑句柄。</summary>
        public IDisposable Bind(
            PauseGroup group,
            TTarget target,
            Node.ProcessModeEnum pausedMode = Node.ProcessModeEnum.Disabled,
            Node.ProcessModeEnum? resumedMode = null,
            bool currentlyPaused = false)
        {
            ArgumentNullException.ThrowIfNull(target);
            var effectiveResumed = resumedMode ?? FindExistingResumedMode(target) ?? getMode(target);
            if (!_bindings.TryGetValue(group, out var list))
            {
                list = [];
                _bindings[group] = list;
            }

            var existingIndex = list.FindIndex(entry => ReferenceEquals(entry.Target, target));
            var binding = new GroupBinding(target, pausedMode, effectiveResumed);
            if (existingIndex >= 0)
            {
                list[existingIndex] = binding;
            }
            else
            {
                list.Add(binding);
            }

            if (currentlyPaused)
            {
                _groupPausedStates[group] = true;
            }

            RecomputeTargetMode(target);
            return new UnbindHandle(this, group, target);
        }

        /// <summary>从指定暂停组移除目标对象并重新计算其聚合暂停模式。</summary>
        public bool Unbind(PauseGroup group, TTarget target)
        {
            if (!_bindings.TryGetValue(group, out var list))
            {
                return false;
            }

            GroupBinding? removedBinding = null;
            for (var i = list.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(list[i].Target, target))
                {
                    removedBinding = list[i];
                    list.RemoveAt(i);
                }
            }

            if (list.Count == 0)
            {
                _bindings.Remove(group);
            }

            if (removedBinding is null)
            {
                return false;
            }

            if (isValid(target))
            {
                var remainingMode = ResolveEffectiveModeForTarget(target, removedBinding.Value.ResumedMode);
                setMode(target, remainingMode);
            }

            return true;
        }

        /// <summary>将指定组的暂停/恢复状态应用到全部有效绑定目标（跨多组聚合计算），并自动清理已失效条目。</summary>
        public void Apply(PauseGroup group, bool isPaused)
        {
            _groupPausedStates[group] = isPaused;
            if (!_bindings.TryGetValue(group, out var list) || list.Count == 0)
            {
                return;
            }

            for (var i = list.Count - 1; i >= 0; i--)
            {
                var entry = list[i];
                if (!isValid(entry.Target))
                {
                    list.RemoveAt(i);
                    continue;
                }

                RecomputeTargetMode(entry.Target);
            }

            if (list.Count == 0)
            {
                _bindings.Remove(group);
            }
        }

        /// <summary>获取指定暂停组当前持有的绑定数量。</summary>
        public int GetBindingCount(PauseGroup group) =>
            _bindings.TryGetValue(group, out var list) ? list.Count : 0;

        /// <summary>清空全部绑定与分组暂停状态缓存。</summary>
        public void Clear()
        {
            _bindings.Clear();
            _groupPausedStates.Clear();
        }

        private Node.ProcessModeEnum? FindExistingResumedMode(TTarget target)
        {
            foreach (var list in _bindings.Values)
            {
                for (var i = 0; i < list.Count; i++)
                {
                    if (ReferenceEquals(list[i].Target, target))
                    {
                        return list[i].ResumedMode;
                    }
                }
            }

            return null;
        }

        private void RecomputeTargetMode(TTarget target)
        {
            if (!isValid(target))
            {
                return;
            }

            var fallbackResumed = FindExistingResumedMode(target) ?? getMode(target);
            setMode(target, ResolveEffectiveModeForTarget(target, fallbackResumed));
        }

        private Node.ProcessModeEnum ResolveEffectiveModeForTarget(TTarget target, Node.ProcessModeEnum fallbackResumedMode)
        {
            Node.ProcessModeEnum? activePausedMode = null;
            var resolvedResumedMode = fallbackResumedMode;
            foreach (var (group, list) in _bindings)
            {
                for (var i = 0; i < list.Count; i++)
                {
                    if (!ReferenceEquals(list[i].Target, target))
                    {
                        continue;
                    }

                    resolvedResumedMode = list[i].ResumedMode;
                    if (_groupPausedStates.TryGetValue(group, out var groupPaused) && groupPaused)
                    {
                        if (activePausedMode is null || list[i].PausedMode == Node.ProcessModeEnum.Disabled)
                        {
                            activePausedMode = list[i].PausedMode;
                        }
                    }
                }
            }

            return activePausedMode ?? resolvedResumedMode;
        }

        private readonly record struct GroupBinding(
            TTarget Target,
            Node.ProcessModeEnum PausedMode,
            Node.ProcessModeEnum ResumedMode);

        private sealed class UnbindHandle(PauseGroupBindingTable<TTarget> owner, PauseGroup group, TTarget target) : IDisposable
        {
            private int _disposed;

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _disposed, 1) == 0)
                {
                    owner.Unbind(group, target);
                }
            }
        }
    }
}
