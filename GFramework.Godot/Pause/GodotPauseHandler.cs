// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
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
    ///     同时维护分组到目标集合以及目标到分组条目的双向引用索引，使 <see cref="Apply" /> 按受影响节点数呈线性复杂度。
    /// </summary>
    /// <typeparam name="TTarget">受控节点目标类型。</typeparam>
    /// <param name="isValid">判断目标实例是否仍有效的回调。</param>
    /// <param name="getMode">读取目标当前处理模式的回调。</param>
    /// <param name="setMode">设置目标处理模式的回调。</param>
    internal sealed class PauseGroupBindingTable<TTarget>(
        Func<TTarget, bool> isValid,
        Func<TTarget, Node.ProcessModeEnum> getMode,
        Action<TTarget, Node.ProcessModeEnum> setMode)
        where TTarget : class
    {
        private readonly Dictionary<PauseGroup, HashSet<TTarget>> _groupTargets = [];
        private readonly Dictionary<TTarget, TargetBindings> _targetBindings = new(ReferenceTargetComparer.Instance);
        private readonly Dictionary<PauseGroup, bool> _groupPausedStates = [];

        /// <summary>
        ///     绑定目标对象到指定暂停组并返回可释放的解绑句柄。
        /// </summary>
        /// <param name="group">目标暂停组。</param>
        /// <param name="target">受控目标对象。</param>
        /// <param name="pausedMode">暂停时应用的处理模式。</param>
        /// <param name="resumedMode">恢复时应用的处理模式；为 <see langword="null" /> 时沿用既有或初始模式。</param>
        /// <param name="currentlyPaused">绑定时该组是否已处于暂停态。</param>
        /// <returns>释放时解除该组绑定的句柄。</returns>
        public IDisposable Bind(
            PauseGroup group,
            TTarget target,
            Node.ProcessModeEnum pausedMode = Node.ProcessModeEnum.Disabled,
            Node.ProcessModeEnum? resumedMode = null,
            bool currentlyPaused = false)
        {
            ArgumentNullException.ThrowIfNull(target);
            if (!_targetBindings.TryGetValue(target, out var state))
            {
                state = new TargetBindings();
                _targetBindings[target] = state;
            }

            var effectiveResumed = resumedMode
                ?? (state.Groups.TryGetValue(group, out var existingEntry)
                    ? existingEntry.ResumedMode
                    : state.GetFallbackResumedMode() ?? getMode(target));
            state.Groups[group] = new GroupEntry(pausedMode, effectiveResumed);

            if (!_groupTargets.TryGetValue(group, out var targets))
            {
                targets = new HashSet<TTarget>(ReferenceTargetComparer.Instance);
                _groupTargets[group] = targets;
            }

            targets.Add(target);

            if (currentlyPaused)
            {
                _groupPausedStates[group] = true;
            }

            RecomputeTargetMode(target, state);
            return new UnbindHandle(this, group, target);
        }

        /// <summary>
        ///     从指定暂停组移除目标对象并重新计算其聚合暂停模式。
        /// </summary>
        /// <param name="group">目标暂停组。</param>
        /// <param name="target">受控目标对象。</param>
        /// <returns>成功找到并解除返回 <see langword="true" />。</returns>
        public bool Unbind(PauseGroup group, TTarget target)
        {
            if (!_targetBindings.TryGetValue(target, out var state) || !state.Groups.Remove(group, out var removed))
            {
                return false;
            }

            if (_groupTargets.TryGetValue(group, out var targets))
            {
                targets.Remove(target);
                if (targets.Count == 0)
                {
                    _groupTargets.Remove(group);
                }
            }

            if (state.Groups.Count == 0)
            {
                _targetBindings.Remove(target);
            }

            if (isValid(target))
            {
                var remainingMode = ResolveEffectiveModeForTarget(state, removed.ResumedMode);
                setMode(target, remainingMode);
            }

            return true;
        }

        /// <summary>
        ///     将指定组的暂停/恢复状态应用到全部有效绑定目标（按目标索引做跨组聚合计算），并自动清理已失效条目。
        /// </summary>
        /// <param name="group">发生状态变化的暂停组。</param>
        /// <param name="isPaused">新的暂停状态。</param>
        public void Apply(PauseGroup group, bool isPaused)
        {
            _groupPausedStates[group] = isPaused;
            if (!_groupTargets.TryGetValue(group, out var targets) || targets.Count == 0)
            {
                return;
            }

            List<TTarget>? invalidTargets = null;
            foreach (var target in targets)
            {
                if (!isValid(target))
                {
                    invalidTargets ??= [];
                    invalidTargets.Add(target);
                    continue;
                }

                if (_targetBindings.TryGetValue(target, out var state))
                {
                    RecomputeTargetMode(target, state);
                }
            }

            if (invalidTargets is not null)
            {
                PruneInvalidTargets(group, invalidTargets);
            }
        }

        /// <summary>
        ///     获取指定暂停组当前持有的绑定数量。
        /// </summary>
        /// <param name="group">目标暂停组。</param>
        /// <returns>该暂停组当前有效登记的绑定数量。</returns>
        public int GetBindingCount(PauseGroup group) =>
            _groupTargets.TryGetValue(group, out var targets) ? targets.Count : 0;

        /// <summary>
        ///     清空全部绑定与分组暂停状态缓存。
        /// </summary>
        public void Clear()
        {
            _groupTargets.Clear();
            _targetBindings.Clear();
            _groupPausedStates.Clear();
        }

        private void PruneInvalidTargets(PauseGroup triggerGroup, List<TTarget> invalidTargets)
        {
            for (var i = 0; i < invalidTargets.Count; i++)
            {
                var invalid = invalidTargets[i];
                if (_targetBindings.Remove(invalid, out var deadState))
                {
                    foreach (var boundGroup in deadState.Groups.Keys)
                    {
                        RemoveTargetFromGroup(boundGroup, invalid);
                    }
                }
                else
                {
                    RemoveTargetFromGroup(triggerGroup, invalid);
                }
            }
        }

        private void RemoveTargetFromGroup(PauseGroup group, TTarget target)
        {
            if (!_groupTargets.TryGetValue(group, out var targets))
            {
                return;
            }

            targets.Remove(target);
            if (targets.Count == 0)
            {
                _groupTargets.Remove(group);
            }
        }

        private void RecomputeTargetMode(TTarget target, TargetBindings state)
        {
            if (!isValid(target))
            {
                return;
            }

            var fallbackResumed = state.GetFallbackResumedMode() ?? getMode(target);
            setMode(target, ResolveEffectiveModeForTarget(state, fallbackResumed));
        }

        private Node.ProcessModeEnum ResolveEffectiveModeForTarget(
            TargetBindings state,
            Node.ProcessModeEnum fallbackResumedMode)
        {
            Node.ProcessModeEnum? activePausedMode = null;
            var resolvedResumedMode = fallbackResumedMode;
            foreach (var (group, entry) in state.Groups)
            {
                resolvedResumedMode = entry.ResumedMode;
                if (_groupPausedStates.TryGetValue(group, out var groupPaused) && groupPaused)
                {
                    if (activePausedMode is null || entry.PausedMode == Node.ProcessModeEnum.Disabled)
                    {
                        activePausedMode = entry.PausedMode;
                    }
                }
            }

            return activePausedMode ?? resolvedResumedMode;
        }

        private sealed class TargetBindings
        {
            public Dictionary<PauseGroup, GroupEntry> Groups { get; } = [];

            public Node.ProcessModeEnum? GetFallbackResumedMode()
            {
                foreach (var entry in Groups.Values)
                {
                    return entry.ResumedMode;
                }

                return null;
            }
        }

        [StructLayout(LayoutKind.Auto)]
        private readonly record struct GroupEntry(
            Node.ProcessModeEnum PausedMode,
            Node.ProcessModeEnum ResumedMode);

        private sealed class ReferenceTargetComparer : IEqualityComparer<TTarget>
        {
            public static readonly ReferenceTargetComparer Instance = new();

            public bool Equals(TTarget? x, TTarget? y) => ReferenceEquals(x, y);

            public int GetHashCode(TTarget obj) => ReferenceEqualityComparer.Instance.GetHashCode(obj);
        }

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
