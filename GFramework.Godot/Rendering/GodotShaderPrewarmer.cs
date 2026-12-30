// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace GFramework.Godot.Rendering;

/// <summary>
///     着色器管线预热节点：在加载画面期间将一组 <see cref="ShaderMaterial" /> 分批挂载到极小不可见离屏四边形上绘制若干帧，
///     提前触发 GPU 着色器编译，消除首战首次触发特效时的卡顿尖峰。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and GPU CanvasItem rendering.")]
public partial class GodotShaderPrewarmer : CanvasLayer
{
    /// <summary>
    ///     延后挂载临时预热四边形回调的处理决策（纯托管可测试辅助枚举）。
    /// </summary>
    internal enum DeferredAttachDecision
    {
        /// <summary>旧代次回调：忽略且绝不破坏新代次仍在使用的临时四边形。</summary>
        IgnoreStale,

        /// <summary>当前代次已离树/停机：释放孤儿临时四边形。</summary>
        DisposeOrphan,

        /// <summary>当前代次有效且仍在树中：安全挂载临时四边形。</summary>
        Attach,
    }

    /// <summary>
    ///     预热工作项类型（纯托管可测试辅助枚举）。
    /// </summary>
    internal enum PrewarmItemKind
    {
        /// <summary>使用极小离屏 <see cref="ColorRect" /> 预热的普通 2D 材质。</summary>
        CanvasMaterial,

        /// <summary>使用极小离屏一次性 <see cref="GpuParticles2D" /> 预热的粒子管线材质。</summary>
        GpuParticles,
    }

    private readonly List<PrewarmWorkItem> _pending = [];
    private ColorRect? _quad;
    private GpuParticles2D? _particles;
    private int _currentIndex;
    private int _totalCount;
    private int _framesOnCurrent;
    private int _framesPerMaterial = 2;
    private int _running;
    private int _postDrawQueued;
    private long _generation;
    private long _scheduledAttachGeneration;
    private long _scheduledParticleAttachGeneration;
    private bool _subscribedPostDraw;

    /// <summary>获取已完成预热的材质数量。</summary>
    public int CompletedCount => _currentIndex;

    /// <summary>获取本次预热队列的材质总数。</summary>
    public int TotalCount => _totalCount;

    /// <summary>获取当前预热是否正在进行。</summary>
    public bool IsRunning => Volatile.Read(ref _running) != 0;

    /// <summary>当单个材质完成预热时触发。</summary>
    public event EventHandler<ShaderPrewarmProgressEventArgs>? ProgressChanged;

    /// <summary>当队列内全部材质完成预热时触发。</summary>
    public event EventHandler? PrewarmCompleted;

    /// <summary>启动一批材质的逐帧 GPU 预热。</summary>
    /// <param name="materials">待预热的着色器材质集合。</param>
    /// <param name="framesPerMaterial">每个材质停留绘制的帧数（至少为 1，默认 <c>2</c>）。</param>
    public void StartPrewarm(IEnumerable<Material> materials, int framesPerMaterial = 2)
    {
        ArgumentNullException.ThrowIfNull(materials);
        StartPrewarm(materials, particleEntries: null, framesPerMaterial);
    }

    /// <summary>
    ///     同时启动普通 2D 材质与 <see cref="GpuParticles2D" /> 粒子管线材质的逐帧 GPU 预热。
    /// </summary>
    /// <param name="materials">可选待预热的普通 2D 材质集合。</param>
    /// <param name="particleEntries">可选待预热的 <see cref="GpuParticles2D" /> 管线条目集合。</param>
    /// <param name="framesPerMaterial">每个条目停留绘制的帧数（至少为 1，默认 <c>2</c>）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="framesPerMaterial" /> 小于 1 时抛出。</exception>
    public void StartPrewarm(
        IEnumerable<Material>? materials,
        IEnumerable<ShaderPrewarmParticleEntry>? particleEntries,
        int framesPerMaterial = 2)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(framesPerMaterial, 1);

        // 递增代次使上一轮已排队的延迟主线程回调自动失效，防止重启时跳过索引 0。
        Interlocked.Increment(ref _generation);
        Volatile.Write(ref _postDrawQueued, 0);

        PopulatePendingWorkItems(materials, particleEntries);
        _totalCount = _pending.Count;
        _framesPerMaterial = framesPerMaterial;
        _currentIndex = 0;
        _framesOnCurrent = 0;

        if (_pending.Count == 0)
        {
            CompleteEmptyPrewarm();
            return;
        }

        Volatile.Write(ref _running, 1);
        if (IsInsideTree() && !IsQueuedForDeletion())
        {
            ApplyCurrentWorkItem();
            EnsurePostDrawSubscribed();
        }
    }

    private void PopulatePendingWorkItems(
        IEnumerable<Material>? materials,
        IEnumerable<ShaderPrewarmParticleEntry>? particleEntries)
    {
        _pending.Clear();
        if (materials is not null)
        {
            foreach (var material in materials)
            {
                if (material is not null)
                {
                    _pending.Add(PrewarmWorkItem.ForCanvas(material));
                }
            }
        }

        if (particleEntries is not null)
        {
            foreach (var entry in particleEntries)
            {
                if (entry is not null && entry.ProcessMaterial is not null)
                {
                    _pending.Add(PrewarmWorkItem.ForParticles(entry));
                }
            }
        }
    }

    private void CompleteEmptyPrewarm()
    {
        Volatile.Write(ref _running, 0);
        _scheduledAttachGeneration = 0;
        _scheduledParticleAttachGeneration = 0;
        StopPrewarmSubscription();
        DisposeTemporaryNodes();
        PrewarmCompleted?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>仅启动一批 <see cref="GpuParticles2D" /> 粒子过程材质的逐帧 GPU 预热。</summary>
    /// <param name="processMaterials">待预热的粒子过程材质集合（如 <see cref="ParticleProcessMaterial" />）。</param>
    /// <param name="framesPerMaterial">每个粒子材质停留发射并绘制的帧数（至少为 1，默认 <c>2</c>）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="processMaterials" /> 为 <see langword="null" /> 时抛出。</exception>
    public void StartParticlePrewarm(IEnumerable<Material> processMaterials, int framesPerMaterial = 2)
    {
        ArgumentNullException.ThrowIfNull(processMaterials);
        var entries = new List<ShaderPrewarmParticleEntry>();
        foreach (var material in processMaterials)
        {
            if (material is not null)
            {
                entries.Add(new ShaderPrewarmParticleEntry(material));
            }
        }

        StartPrewarm(materials: null, entries, framesPerMaterial);
    }

    /// <summary>仅启动一批完整 <see cref="ShaderPrewarmParticleEntry" /> 粒子管线条目的逐帧 GPU 预热。</summary>
    /// <param name="particleEntries">待预热的粒子管线条目集合。</param>
    /// <param name="framesPerMaterial">每个条目停留发射并绘制的帧数（至少为 1，默认 <c>2</c>）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="particleEntries" /> 为 <see langword="null" /> 时抛出。</exception>
    public void StartParticlePrewarm(IEnumerable<ShaderPrewarmParticleEntry> particleEntries, int framesPerMaterial = 2)
    {
        ArgumentNullException.ThrowIfNull(particleEntries);
        StartPrewarm(materials: null, particleEntries, framesPerMaterial);
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        if (IsRunning && !IsQueuedForDeletion() && _currentIndex < _pending.Count)
        {
            ApplyCurrentWorkItem();
            EnsurePostDrawSubscribed();
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        Interlocked.Increment(ref _generation);
        Volatile.Write(ref _running, 0);
        Volatile.Write(ref _postDrawQueued, 0);
        StopPrewarmSubscription();
        _scheduledAttachGeneration = 0;
        _scheduledParticleAttachGeneration = 0;
        _pending.Clear();
        DisposeTemporaryNodes();
    }

    private void OnFramePostDraw()
    {
        // FramePostDraw 可能在渲染线程触发：此处严禁读取或修改任何 Node/SceneTree 状态，仅以原子标记合并并封送至主线程。
        if (Volatile.Read(ref _running) == 0)
        {
            return;
        }

        if (Interlocked.Exchange(ref _postDrawQueued, 1) == 0)
        {
            var scheduledGeneration = Volatile.Read(ref _generation);
            Callable.From(() => HandleFramePostDrawOnMainThread(scheduledGeneration)).CallDeferred();
        }
    }

    private void HandleFramePostDrawOnMainThread(long scheduledGeneration)
    {
        Volatile.Write(ref _postDrawQueued, 0);
        if (!ShouldProcessDeferredStep(scheduledGeneration, Volatile.Read(ref _generation), IsRunning))
        {
            if (!IsRunning)
            {
                StopPrewarmSubscription();
            }

            return;
        }

        if (!GodotObject.IsInstanceValid(this) || !IsInsideTree() || IsQueuedForDeletion())
        {
            Volatile.Write(ref _running, 0);
            StopPrewarmSubscription();
            _pending.Clear();
            DisposeTemporaryNodes();
            return;
        }

        if (_currentIndex >= _pending.Count || !IsActivePrewarmHostReady(_pending[_currentIndex].Kind))
        {
            return;
        }

        _framesOnCurrent++;
        if (_framesOnCurrent < _framesPerMaterial)
        {
            return;
        }

        _framesOnCurrent = 0;
        _currentIndex++;
        ProgressChanged?.Invoke(this, new ShaderPrewarmProgressEventArgs(_currentIndex, _totalCount));

        if (_currentIndex >= _pending.Count)
        {
            Volatile.Write(ref _running, 0);
            StopPrewarmSubscription();
            _pending.Clear();
            HideTemporaryNodes();
            PrewarmCompleted?.Invoke(this, EventArgs.Empty);
            return;
        }

        ApplyCurrentWorkItem();
    }

    /// <summary>
    ///     统计合并普通 2D 材质与粒子预热条目后的有效队列长度（纯托管可测试辅助）。
    /// </summary>
    /// <param name="canvasMaterialCount">非空 2D 材质数量。</param>
    /// <param name="particleEntryCount">非空粒子条目数量。</param>
    /// <returns>规范化后的总预热步数。</returns>
    internal static int ComputeTotalPrewarmCount(int canvasMaterialCount, int particleEntryCount) =>
        Math.Max(0, canvasMaterialCount) + Math.Max(0, particleEntryCount);

    /// <summary>
    ///     判定给定下标对应的工作项类型（纯托管可测试辅助）。
    /// </summary>
    /// <param name="index">当前队列索引。</param>
    /// <param name="canvasMaterialCount">排在队列前部的普通 2D 材质数量。</param>
    /// <returns>该索引对应的预热宿主类型。</returns>
    internal static PrewarmItemKind ResolveItemKindForIndex(int index, int canvasMaterialCount) =>
        index < Math.Max(0, canvasMaterialCount) ? PrewarmItemKind.CanvasMaterial : PrewarmItemKind.GpuParticles;

    /// <summary>
    ///     判定延后至主线程执行的预热步进回调是否仍属于当前运行代次（纯托管可测试辅助）。
    /// </summary>
    /// <param name="scheduledGeneration">排队时捕获的预热代次。</param>
    /// <param name="currentGeneration">节点当前的预热代次。</param>
    /// <param name="isRunning">预热器当前是否处于运行状态。</param>
    /// <returns>仍属于当前代次且正在运行时返回 <see langword="true" />。</returns>
    internal static bool ShouldProcessDeferredStep(long scheduledGeneration, long currentGeneration, bool isRunning) =>
        isRunning && scheduledGeneration == currentGeneration;

    /// <summary>
    ///     判定当前代次是否需要为尚未入树的预热四边形排入延迟挂载回调（纯托管可测试辅助）。
    ///     在旧挂载尚未执行前再次调用 <see cref="StartPrewarm(IEnumerable{Material}, int)" /> 时，必须为新代次重新排入挂载回调。
    /// </summary>
    /// <param name="hasParent">预热四边形是否已挂载到父节点。</param>
    /// <param name="scheduledAttachGeneration">已排队的挂载回调所属代次。</param>
    /// <param name="currentGeneration">当前运行代次。</param>
    /// <returns>需要为当前代次新排入 <c>CallDeferred</c> 挂载回调时返回 <see langword="true" />。</returns>
    internal static bool ShouldScheduleQuadAttach(bool hasParent, long scheduledAttachGeneration, long currentGeneration) =>
        !hasParent && scheduledAttachGeneration != currentGeneration;

    /// <summary>
    ///     判定延迟挂载回调执行时应忽略旧代次、释放孤儿节点还是正式挂载（纯托管可测试辅助）。
    ///     陈旧代次回调必须直接忽略而不得销毁已被新代次接管的临时四边形；空列表重启会由启动路径主动释放未用四边形。
    /// </summary>
    /// <param name="scheduledGeneration">排队时捕获的代次。</param>
    /// <param name="currentGeneration">节点当前代次。</param>
    /// <param name="isValidInTree">节点当前是否有效、在树内且未排队删除。</param>
    /// <param name="isRunning">预热器当前是否处于运行状态。</param>
    /// <returns>延迟挂载回调处理决策。</returns>
    internal static DeferredAttachDecision EvaluateDeferredAttach(
        long scheduledGeneration,
        long currentGeneration,
        bool isValidInTree,
        bool isRunning)
    {
        if (scheduledGeneration != currentGeneration)
        {
            return DeferredAttachDecision.IgnoreStale;
        }

        return isValidInTree && isRunning
            ? DeferredAttachDecision.Attach
            : DeferredAttachDecision.DisposeOrphan;
    }

    private void EnsurePostDrawSubscribed()
    {
        if (_subscribedPostDraw)
        {
            return;
        }

        RenderingServer.FramePostDraw += OnFramePostDraw;
        _subscribedPostDraw = true;
    }

    private void StopPrewarmSubscription()
    {
        if (!_subscribedPostDraw)
        {
            return;
        }

        RenderingServer.FramePostDraw -= OnFramePostDraw;
        _subscribedPostDraw = false;
    }

    private bool IsActivePrewarmHostReady(PrewarmItemKind kind)
    {
        if (kind == PrewarmItemKind.GpuParticles)
        {
            return _particles is not null && GodotObject.IsInstanceValid(_particles) && _particles.IsInsideTree();
        }

        return _quad is not null && GodotObject.IsInstanceValid(_quad) && _quad.IsInsideTree();
    }

    private void ApplyCurrentWorkItem()
    {
        if (!IsInsideTree() || IsQueuedForDeletion() || _currentIndex >= _pending.Count)
        {
            return;
        }

        var item = _pending[_currentIndex];
        if (item.Kind == PrewarmItemKind.GpuParticles && item.ParticleEntry is { } particleEntry)
        {
            HideQuad();
            EnsureParticlesAndApplyEntry(particleEntry);
            return;
        }

        HideParticles();
        if (item.CanvasMaterial is not null)
        {
            EnsureQuadAndApplyMaterial(item.CanvasMaterial);
        }
    }

    private void EnsureQuadAndApplyMaterial(Material material)
    {
        if (_quad is null || !GodotObject.IsInstanceValid(_quad))
        {
            _quad = new ColorRect
            {
                Name = "ShaderPrewarmQuad",
                Size = new Vector2(4f, 4f),
                Position = new Vector2(0f, 0f),
                Modulate = new Color(1f, 1f, 1f, 0.01f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
        }

        _quad.Material = material;
        _quad.Visible = true;

        var currentGeneration = Volatile.Read(ref _generation);
        if (ShouldScheduleQuadAttach(_quad.GetParent() is not null, _scheduledAttachGeneration, currentGeneration))
        {
            _scheduledAttachGeneration = currentGeneration;
            // 通过 CallDeferred 挂载预热节点，防止在父节点 _Ready 或树构建期间调用 AddChild 触发冲突。
            Callable.From(() => AttachQuadDeferred(currentGeneration)).CallDeferred();
        }
    }

    private void EnsureParticlesAndApplyEntry(ShaderPrewarmParticleEntry entry)
    {
        if (_particles is null || !GodotObject.IsInstanceValid(_particles))
        {
            _particles = new GpuParticles2D
            {
                Name = "ShaderPrewarmParticles",
                Position = new Vector2(2f, 2f),
                Amount = 1,
                Lifetime = 0.05,
                OneShot = true,
                Explosiveness = 1.0f,
                Modulate = new Color(1f, 1f, 1f, 0.01f),
            };
        }

        _particles.Emitting = false;
        _particles.ProcessMaterial = entry.ProcessMaterial;
        _particles.Material = entry.CanvasMaterial;
        _particles.Texture = entry.Texture;
        _particles.Visible = true;
        _particles.Restart();
        _particles.Emitting = true;

        var currentGeneration = Volatile.Read(ref _generation);
        if (ShouldScheduleQuadAttach(_particles.GetParent() is not null, _scheduledParticleAttachGeneration, currentGeneration))
        {
            _scheduledParticleAttachGeneration = currentGeneration;
            Callable.From(() => AttachParticlesDeferred(currentGeneration)).CallDeferred();
        }
    }

    private void AttachQuadDeferred(long scheduledGeneration)
    {
        var currentGeneration = Volatile.Read(ref _generation);
        var isValidInTree = GodotObject.IsInstanceValid(this) && IsInsideTree() && !IsQueuedForDeletion();
        var decision = EvaluateDeferredAttach(scheduledGeneration, currentGeneration, isValidInTree, IsRunning);

        if (decision == DeferredAttachDecision.IgnoreStale)
        {
            // 新代次已接管预热四边形（或 _ExitTree 已完成清理），陈旧回调绝不得销毁当前 _quad。
            return;
        }

        _scheduledAttachGeneration = 0;
        if (decision == DeferredAttachDecision.DisposeOrphan)
        {
            DisposeTemporaryQuad();
            return;
        }

        if (_quad is not null && GodotObject.IsInstanceValid(_quad) && _quad.GetParent() is null)
        {
            AddChild(_quad);
        }
    }

    private void AttachParticlesDeferred(long scheduledGeneration)
    {
        var currentGeneration = Volatile.Read(ref _generation);
        var isValidInTree = GodotObject.IsInstanceValid(this) && IsInsideTree() && !IsQueuedForDeletion();
        var decision = EvaluateDeferredAttach(scheduledGeneration, currentGeneration, isValidInTree, IsRunning);

        if (decision == DeferredAttachDecision.IgnoreStale)
        {
            return;
        }

        _scheduledParticleAttachGeneration = 0;
        if (decision == DeferredAttachDecision.DisposeOrphan)
        {
            DisposeTemporaryParticles();
            return;
        }

        if (_particles is not null && GodotObject.IsInstanceValid(_particles) && _particles.GetParent() is null)
        {
            AddChild(_particles);
            _particles.Restart();
            _particles.Emitting = true;
        }
    }

    private void HideTemporaryNodes()
    {
        HideQuad();
        HideParticles();
    }

    private void HideQuad()
    {
        if (_quad is not null && GodotObject.IsInstanceValid(_quad))
        {
            _quad.Material = null;
            _quad.Visible = false;
        }
    }

    private void HideParticles()
    {
        if (_particles is not null && GodotObject.IsInstanceValid(_particles))
        {
            _particles.Emitting = false;
            _particles.ProcessMaterial = null;
            _particles.Material = null;
            _particles.Texture = null;
            _particles.Visible = false;
        }
    }

    private void DisposeTemporaryNodes()
    {
        DisposeTemporaryQuad();
        DisposeTemporaryParticles();
    }

    private void DisposeTemporaryQuad()
    {
        var quad = _quad;
        _quad = null;
        if (quad is null || !GodotObject.IsInstanceValid(quad))
        {
            return;
        }

        quad.Material = null;
        if (quad.IsInsideTree())
        {
            quad.GetParent()?.RemoveChild(quad);
            if (!quad.IsQueuedForDeletion())
            {
                quad.QueueFree();
            }
        }
        else
        {
            // 尚未挂载到场景树的临时 ColorRect 若提前退出必须立即释放，避免成为原生孤儿节点泄漏。
            quad.Free();
        }
    }

    private void DisposeTemporaryParticles()
    {
        var particles = _particles;
        _particles = null;
        if (particles is null || !GodotObject.IsInstanceValid(particles))
        {
            return;
        }

        particles.Emitting = false;
        particles.ProcessMaterial = null;
        particles.Material = null;
        particles.Texture = null;
        if (particles.IsInsideTree())
        {
            particles.GetParent()?.RemoveChild(particles);
            if (!particles.IsQueuedForDeletion())
            {
                particles.QueueFree();
            }
        }
        else
        {
            particles.Free();
        }
    }

    private readonly record struct PrewarmWorkItem(
        PrewarmItemKind Kind,
        Material? CanvasMaterial,
        ShaderPrewarmParticleEntry? ParticleEntry)
    {
        public static PrewarmWorkItem ForCanvas(Material material) =>
            new(PrewarmItemKind.CanvasMaterial, material, ParticleEntry: null);

        public static PrewarmWorkItem ForParticles(ShaderPrewarmParticleEntry entry) =>
            new(PrewarmItemKind.GpuParticles, CanvasMaterial: null, entry);
    }
}
