// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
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
[ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
public class GodotPauseHandler : IPauseHandler
{
    private static readonly SceneTreeRegistrationTracker<SceneTree, GodotPauseHandler> TreeTracker = new();

    private readonly SceneTree _tree;
    private readonly ILogger<GodotPauseHandler> _logger;
    private readonly PauseGroupBindingTable<Node> _groupBindings = new(
        isValid: static node => GodotObject.IsInstanceValid(node) && !node.IsQueuedForDeletion(),
        getMode: static node => node.ProcessMode,
        setMode: static (node, mode) => node.ProcessMode = mode);

    /// <summary>
    ///     创建 Godot 暂停处理器，并在对应 <see cref="SceneTree" /> 尚未登记主处理器时自动记录弱引用映射以便运行时复用去重。
    /// </summary>
    /// <param name="tree">场景树。</param>
    /// <param name="logger">可选日志记录器；未提供时使用空日志记录器。</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="tree" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public GodotPauseHandler(SceneTree tree, ILogger<GodotPauseHandler>? logger)
    {
        _tree = tree ?? throw new ArgumentNullException(nameof(tree));
        _logger = logger ?? NullLogger<GodotPauseHandler>.Instance;
        _ = TreeTracker.TryTrackPrimary(_tree, this);
    }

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

    /// <summary>获取当前处理器绑定的目标场景树实例（供运行时装配去重使用）。</summary>
    internal SceneTree TargetTree => _tree;

    /// <summary>获取全局按 <see cref="SceneTree" /> 去重追踪表（供宿主生命周期装配使用）。</summary>
    internal static SceneTreeRegistrationTracker<SceneTree, GodotPauseHandler> SharedTreeTracker => TreeTracker;

    /// <summary>
    ///     查询指定 <see cref="SceneTree" /> 是否已有存活的主 <see cref="GodotPauseHandler" /> 实例及其是否由运行时托管创建。
    /// </summary>
    /// <param name="tree">目标场景树。</param>
    /// <param name="handler">若存在存活实例则输出该处理器。</param>
    /// <param name="isRuntimeManaged">输出该主处理器是否由框架运行时创建托管。</param>
    /// <returns>命中存活处理器返回 <see langword="true" />。</returns>
    internal static bool TryGetTrackedForTree(
        SceneTree tree,
        [NotNullWhen(true)] out GodotPauseHandler? handler,
        out bool isRuntimeManaged) =>
        TreeTracker.TryGetPrimary(tree, out handler, out isRuntimeManaged);

    /// <summary>
    ///     由框架运行时创建并标记为运行时托管的主 <see cref="GodotPauseHandler" /> 实例。
    /// </summary>
    /// <param name="tree">目标场景树。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <returns>新创建的运行时托管暂停处理器。</returns>
    internal static GodotPauseHandler CreateRuntimeManaged(SceneTree tree, ILogger<GodotPauseHandler>? logger)
    {
        var handler = new GodotPauseHandler(tree, logger);
        TreeTracker.MarkPrimaryRuntimeManaged(tree, handler);
        return handler;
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
        // Global 组控制 Godot 场景树全局暂停；若已处于目标状态则跳过冗余原生写入与重复日志。
        if (group == PauseGroup.Global && _tree.Paused != isPaused)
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
    ///     纯托管的按场景树去重追踪器：使用弱引用同时追踪每棵场景树的主暂停处理器以及
    ///     <c>(IPauseStackManager, SceneTree)</c> 注册所有权，确保手动注册与 <c>AddGodotGameRuntime</c> 自动装配不会重复注册或重复注销。
    /// </summary>
    /// <typeparam name="TTree">场景树标识类型。</typeparam>
    /// <typeparam name="THandler">暂停处理器类型。</typeparam>
    internal sealed class SceneTreeRegistrationTracker<TTree, THandler>
        where TTree : class
        where THandler : class
    {
        private readonly System.Threading.Lock _lock = new();
        private readonly ConditionalWeakTable<TTree, PrimarySlot> _primaryByTree = [];
        private readonly ConditionalWeakTable<object, List<ManagerTreeEntry>> _registrationsByManager = [];

        /// <summary>
        ///     为指定场景树记录首个存活的主暂停处理器；若该场景树已有存活主处理器则保持原映射不变。
        /// </summary>
        /// <param name="tree">目标场景树。</param>
        /// <param name="handler">待登记的暂停处理器。</param>
        /// <param name="isRuntimeManaged">是否由框架运行时自动创建托管。</param>
        /// <returns>成功作为该场景树主处理器登记返回 <see langword="true" />；已存在其他存活主处理器返回 <see langword="false" />。</returns>
        public bool TryTrackPrimary(TTree tree, THandler handler, bool isRuntimeManaged = false)
        {
            ArgumentNullException.ThrowIfNull(tree);
            ArgumentNullException.ThrowIfNull(handler);
            lock (_lock)
            {
                var slot = _primaryByTree.GetOrCreateValue(tree);
                if (slot.HandlerRef is not null &&
                    slot.HandlerRef.TryGetTarget(out var existing) &&
                    !ReferenceEquals(existing, handler))
                {
                    return false;
                }

                slot.HandlerRef = new WeakReference<THandler>(handler);
                slot.IsRuntimeManaged = isRuntimeManaged;
                return true;
            }
        }

        /// <summary>
        ///     将指定场景树当前的匹配主处理器标记为运行时托管创建。
        /// </summary>
        /// <param name="tree">目标场景树。</param>
        /// <param name="handler">当前主处理器实例。</param>
        public void MarkPrimaryRuntimeManaged(TTree tree, THandler handler)
        {
            ArgumentNullException.ThrowIfNull(tree);
            ArgumentNullException.ThrowIfNull(handler);
            lock (_lock)
            {
                if (_primaryByTree.TryGetValue(tree, out var slot) &&
                    slot.HandlerRef is not null &&
                    slot.HandlerRef.TryGetTarget(out var existing) &&
                    ReferenceEquals(existing, handler))
                {
                    slot.IsRuntimeManaged = true;
                }
            }
        }

        /// <summary>
        ///     查询指定场景树当前是否已有存活的主暂停处理器。
        /// </summary>
        /// <param name="tree">目标场景树。</param>
        /// <param name="handler">命中的存活主处理器。</param>
        /// <returns>找到存活实例返回 <see langword="true" />。</returns>
        public bool TryGetPrimary(TTree tree, [NotNullWhen(true)] out THandler? handler) =>
            TryGetPrimary(tree, out handler, out _);

        /// <summary>
        ///     查询指定场景树当前是否已有存活的主暂停处理器，并报告其是否由运行时托管创建。
        /// </summary>
        /// <param name="tree">目标场景树。</param>
        /// <param name="handler">命中的存活主处理器。</param>
        /// <param name="isRuntimeManaged">该主处理器是否由运行时托管创建。</param>
        /// <returns>找到存活实例返回 <see langword="true" />。</returns>
        public bool TryGetPrimary(
            TTree tree,
            [NotNullWhen(true)] out THandler? handler,
            out bool isRuntimeManaged)
        {
            ArgumentNullException.ThrowIfNull(tree);
            lock (_lock)
            {
                if (_primaryByTree.TryGetValue(tree, out var slot) &&
                    slot.HandlerRef is not null &&
                    slot.HandlerRef.TryGetTarget(out var existing))
                {
                    handler = existing;
                    isRuntimeManaged = slot.IsRuntimeManaged;
                    return true;
                }

                handler = null;
                isRuntimeManaged = false;
                return false;
            }
        }

        /// <summary>
        ///     仅当指定处理器仍是目标场景树的当前主处理器时解除追踪（用于运行时自建处理器销毁后允许后续重建）。
        /// </summary>
        /// <param name="tree">目标场景树。</param>
        /// <param name="handler">待解除追踪的处理器。</param>
        /// <returns>成功解除匹配追踪返回 <see langword="true" />。</returns>
        public bool UntrackPrimary(TTree tree, THandler handler)
        {
            ArgumentNullException.ThrowIfNull(tree);
            ArgumentNullException.ThrowIfNull(handler);
            lock (_lock)
            {
                if (!_primaryByTree.TryGetValue(tree, out var slot) ||
                    slot.HandlerRef is null ||
                    !slot.HandlerRef.TryGetTarget(out var existing) ||
                    !ReferenceEquals(existing, handler))
                {
                    return false;
                }

                slot.HandlerRef = null;
                slot.IsRuntimeManaged = false;
                return true;
            }
        }

        /// <summary>
        ///     仅当指定处理器仍是目标场景树由运行时托管创建的当前主处理器时解除追踪（不触碰业务手动创建的主处理器）。
        /// </summary>
        /// <param name="tree">目标场景树。</param>
        /// <param name="handler">待解除追踪的处理器。</param>
        /// <returns>命中运行时托管主处理器并解除追踪返回 <see langword="true" />。</returns>
        public bool UntrackPrimaryIfRuntimeManaged(TTree tree, THandler handler)
        {
            ArgumentNullException.ThrowIfNull(tree);
            ArgumentNullException.ThrowIfNull(handler);
            lock (_lock)
            {
                if (!_primaryByTree.TryGetValue(tree, out var slot) ||
                    !slot.IsRuntimeManaged ||
                    slot.HandlerRef is null ||
                    !slot.HandlerRef.TryGetTarget(out var existing) ||
                    !ReferenceEquals(existing, handler))
                {
                    return false;
                }

                slot.HandlerRef = null;
                slot.IsRuntimeManaged = false;
                return true;
            }
        }

        /// <summary>
        ///     为 <c>(manager, tree)</c> 递增共享暂停处理器注册引用计数：
        ///     首次获取时返回 <see langword="true" />（调用方负责执行一次 <see cref="IPauseStackManager.RegisterHandler" />）；
        ///     已有活跃持有者时递增引用计数并返回 <see langword="false" />，确保多个运行时共享同一场景树时不会重复注册，
        ///     且仅在最后一个持有者释放时才允许注销处理器。
        /// </summary>
        /// <param name="manager">暂停栈管理器实例。</param>
        /// <param name="tree">目标场景树。</param>
        /// <param name="handler">待注册处理器实例。</param>
        /// <param name="existingHandler">若已存在占用者，则输出当前已注册的处理器实例。</param>
        /// <returns>首次创建共享注册返回 <see langword="true" />；复用既有共享注册并递增引用计数返回 <see langword="false" />。</returns>
        public bool TryAcquireRegistration(
            object manager,
            TTree tree,
            THandler handler,
            out THandler? existingHandler)
        {
            ArgumentNullException.ThrowIfNull(manager);
            ArgumentNullException.ThrowIfNull(tree);
            ArgumentNullException.ThrowIfNull(handler);
            lock (_lock)
            {
                var entries = _registrationsByManager.GetOrCreateValue(manager);
                PruneDeadEntriesLocked(entries);
                for (var i = 0; i < entries.Count; i++)
                {
                    if (entries[i].TreeRef.TryGetTarget(out var registeredTree) &&
                        ReferenceEquals(registeredTree, tree) &&
                        entries[i].HandlerRef.TryGetTarget(out var registeredHandler))
                    {
                        entries[i].RefCount++;
                        existingHandler = registeredHandler;
                        return false;
                    }
                }

                entries.Add(new ManagerTreeEntry(
                    new WeakReference<TTree>(tree),
                    new WeakReference<THandler>(handler),
                    refCount: 1));
                existingHandler = null;
                return true;
            }
        }

        /// <summary>
        ///     递减 <c>(manager, tree, handler)</c> 的共享注册引用计数；
        ///     仅当最后一个持有者释放（引用计数归零）时移除条目并返回 <see langword="true" />，指示调用方安全注销处理器。
        /// </summary>
        /// <param name="manager">暂停栈管理器实例。</param>
        /// <param name="tree">目标场景树。</param>
        /// <param name="handler">原注册处理器实例。</param>
        /// <returns>引用计数归零且应当执行注销时返回 <see langword="true" />；仍有其他持有者或未找到条目返回 <see langword="false" />。</returns>
        public bool ReleaseRegistration(object manager, TTree tree, THandler handler)
        {
            ArgumentNullException.ThrowIfNull(manager);
            ArgumentNullException.ThrowIfNull(tree);
            ArgumentNullException.ThrowIfNull(handler);
            lock (_lock)
            {
                if (!_registrationsByManager.TryGetValue(manager, out var entries))
                {
                    return false;
                }

                PruneDeadEntriesLocked(entries);
                for (var i = entries.Count - 1; i >= 0; i--)
                {
                    if (entries[i].TreeRef.TryGetTarget(out var registeredTree) &&
                        ReferenceEquals(registeredTree, tree) &&
                        entries[i].HandlerRef.TryGetTarget(out var registeredHandler) &&
                        ReferenceEquals(registeredHandler, handler))
                    {
                        entries[i].RefCount--;
                        if (entries[i].RefCount > 0)
                        {
                            return false;
                        }

                        entries.RemoveAt(i);
                        return true;
                    }
                }

                return false;
            }
        }

        private static void PruneDeadEntriesLocked(List<ManagerTreeEntry> entries)
        {
            for (var i = entries.Count - 1; i >= 0; i--)
            {
                if (!entries[i].TreeRef.TryGetTarget(out _) || !entries[i].HandlerRef.TryGetTarget(out _))
                {
                    entries.RemoveAt(i);
                }
            }
        }

        private sealed class PrimarySlot
        {
            public WeakReference<THandler>? HandlerRef
            {
                get;
                set;
            }

            public bool IsRuntimeManaged
            {
                get;
                set;
            }
        }

        private sealed class ManagerTreeEntry(
            WeakReference<TTree> treeRef,
            WeakReference<THandler> handlerRef,
            int refCount)
        {
            public WeakReference<TTree> TreeRef { get; } = treeRef;

            public WeakReference<THandler> HandlerRef { get; } = handlerRef;

            public int RefCount
            {
                get;
                set;
            } = refCount;
        }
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
