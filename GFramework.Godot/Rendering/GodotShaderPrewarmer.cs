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

        /// <summary>使用单实例 <see cref="MultiMeshInstance2D" />（开启 <c>UseCustomData</c>）预热的 2D 实例化管线材质。</summary>
        PrewarmInstanced2D,

        /// <summary>使用隐藏 <see cref="SubViewport" /> 内 1×1 <see cref="MeshInstance3D" /> 预热的 3D 材质。</summary>
        PrewarmMesh3D,
    }

    /// <summary>
    ///     描述一条待预热的 2D 实例化合批（<see cref="MultiMeshInstance2D" />）着色器材质条目。
    /// </summary>
    /// <param name="Material">待编译 <c>USE_INSTANCING</c> 变体的 2D 着色器材质。</param>
    /// <param name="Texture">可选绑定到 <see cref="MultiMeshInstance2D.Texture" /> 的采样纹理。</param>
    /// <param name="Mesh">可选自定义 2D 网格；为空时使用默认 4×4 <see cref="QuadMesh" />。</param>
    public sealed record PrewarmInstanced2DEntry(
        Material Material,
        Texture2D? Texture = null,
        Mesh? Mesh = null);

    /// <summary>
    ///     描述一条待预热的 3D 网格（<see cref="MeshInstance3D" />）着色器材质条目。
    /// </summary>
    /// <param name="Material">待编译 3D 管线变体的材质（写入 <see cref="GeometryInstance3D.MaterialOverride" />）。</param>
    /// <param name="Mesh">可选自定义 3D 网格；为空时使用默认 1×1×1 <see cref="BoxMesh" />。</param>
    public sealed record PrewarmMesh3DEntry(
        Material Material,
        Mesh? Mesh = null);

    private readonly List<PrewarmWorkItem> _pending = [];
    private ColorRect? _quad;
    private GpuParticles2D? _particles;
    private MultiMeshInstance2D? _instanced2D;
    private QuadMesh? _defaultInstanced2DMesh;
    private SubViewport? _mesh3DViewport;
    private Camera3D? _mesh3DCamera;
    private MeshInstance3D? _mesh3DInstance;
    private BoxMesh? _defaultMesh3D;
    private int _currentIndex;
    private int _totalCount;
    private int _framesOnCurrent;
    private int _framesPerMaterial = 2;
    private int _running;
    private int _postDrawQueued;
    private long _generation;
    private long _scheduledAttachGeneration;
    private long _scheduledParticleAttachGeneration;
    private long _scheduledInstanced2DAttachGeneration;
    private long _scheduledMesh3DAttachGeneration;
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
        StartPrewarm(
            materials,
            particleEntries,
            instanced2DEntries: null,
            mesh3DEntries: null,
            framesPerMaterial);
    }

    /// <summary>
    ///     同时启动普通 2D 材质、<see cref="GpuParticles2D" /> 粒子管线、2D 实例化合批材质与 3D 网格材质的逐帧 GPU 预热。
    /// </summary>
    /// <param name="materials">可选待预热的普通 2D 材质集合。</param>
    /// <param name="particleEntries">可选待预热的 <see cref="GpuParticles2D" /> 管线条目集合。</param>
    /// <param name="instanced2DEntries">可选待预热的 2D 实例化管线条目集合。</param>
    /// <param name="mesh3DEntries">可选待预热的 3D 网格材质条目集合。</param>
    /// <param name="framesPerMaterial">每个条目停留绘制的帧数（至少为 1，默认 <c>2</c>）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="framesPerMaterial" /> 小于 1 时抛出。</exception>
    public void StartPrewarm(
        IEnumerable<Material>? materials,
        IEnumerable<ShaderPrewarmParticleEntry>? particleEntries,
        IEnumerable<PrewarmInstanced2DEntry>? instanced2DEntries,
        IEnumerable<PrewarmMesh3DEntry>? mesh3DEntries = null,
        int framesPerMaterial = 2)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(framesPerMaterial, 1);

        // 递增代次使上一轮已排队的延迟主线程回调自动失效，防止重启时跳过索引 0。
        Interlocked.Increment(ref _generation);
        Volatile.Write(ref _postDrawQueued, 0);

        PopulatePendingWorkItems(materials, particleEntries, instanced2DEntries, mesh3DEntries);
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
        IEnumerable<ShaderPrewarmParticleEntry>? particleEntries,
        IEnumerable<PrewarmInstanced2DEntry>? instanced2DEntries,
        IEnumerable<PrewarmMesh3DEntry>? mesh3DEntries)
    {
        _pending.Clear();
        AppendWorkItems(materials, static item => item is not null, static item => PrewarmWorkItem.ForCanvas(item));
        AppendWorkItems(particleEntries, static item => item is { ProcessMaterial: not null }, static item => PrewarmWorkItem.ForParticles(item));
        AppendWorkItems(instanced2DEntries, static item => item is { Material: not null }, static item => PrewarmWorkItem.ForInstanced2D(item));
        AppendWorkItems(mesh3DEntries, static item => item is { Material: not null }, static item => PrewarmWorkItem.ForMesh3D(item));
    }

    private void AppendWorkItems<TSource>(
        IEnumerable<TSource>? items,
        Func<TSource, bool> isValid,
        Func<TSource, PrewarmWorkItem> createItem)
    {
        if (items is null)
        {
            return;
        }

        foreach (var item in items)
        {
            if (isValid(item))
            {
                _pending.Add(createItem(item));
            }
        }
    }

    private void CompleteEmptyPrewarm()
    {
        Volatile.Write(ref _running, 0);
        ResetScheduledAttachGenerations();
        StopPrewarmSubscription();
        DisposeTemporaryNodes();
        PrewarmCompleted?.Invoke(this, EventArgs.Empty);
    }

    private void ResetScheduledAttachGenerations()
    {
        _scheduledAttachGeneration = 0;
        _scheduledParticleAttachGeneration = 0;
        _scheduledInstanced2DAttachGeneration = 0;
        _scheduledMesh3DAttachGeneration = 0;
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

    /// <summary>仅启动一批 2D 实例化合批（<see cref="MultiMeshInstance2D" />）着色器材质的逐帧 GPU 预热。</summary>
    /// <param name="materials">待预热的 2D 实例化着色器材质集合。</param>
    /// <param name="framesPerMaterial">每个材质停留绘制的帧数（至少为 1，默认 <c>2</c>）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="materials" /> 为 <see langword="null" /> 时抛出。</exception>
    public void StartInstanced2DPrewarm(IEnumerable<Material> materials, int framesPerMaterial = 2)
    {
        ArgumentNullException.ThrowIfNull(materials);
        var entries = new List<PrewarmInstanced2DEntry>();
        foreach (var material in materials)
        {
            if (material is not null)
            {
                entries.Add(new PrewarmInstanced2DEntry(material));
            }
        }

        StartPrewarm(materials: null, particleEntries: null, entries, mesh3DEntries: null, framesPerMaterial);
    }

    /// <summary>仅启动一批完整 <see cref="PrewarmInstanced2DEntry" /> 2D 实例化条目的逐帧 GPU 预热。</summary>
    /// <param name="entries">待预热的 2D 实例化管线条目集合。</param>
    /// <param name="framesPerMaterial">每个条目停留绘制的帧数（至少为 1，默认 <c>2</c>）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="entries" /> 为 <see langword="null" /> 时抛出。</exception>
    public void StartInstanced2DPrewarm(IEnumerable<PrewarmInstanced2DEntry> entries, int framesPerMaterial = 2)
    {
        ArgumentNullException.ThrowIfNull(entries);
        StartPrewarm(materials: null, particleEntries: null, entries, mesh3DEntries: null, framesPerMaterial);
    }

    /// <summary>仅启动一批 3D 网格（<see cref="MeshInstance3D" />）材质的逐帧 GPU 预热。</summary>
    /// <param name="materials">待预热的 3D 材质集合。</param>
    /// <param name="framesPerMaterial">每个材质停留绘制的帧数（至少为 1，默认 <c>2</c>）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="materials" /> 为 <see langword="null" /> 时抛出。</exception>
    public void StartMesh3DPrewarm(IEnumerable<Material> materials, int framesPerMaterial = 2)
    {
        ArgumentNullException.ThrowIfNull(materials);
        var entries = new List<PrewarmMesh3DEntry>();
        foreach (var material in materials)
        {
            if (material is not null)
            {
                entries.Add(new PrewarmMesh3DEntry(material));
            }
        }

        StartPrewarm(materials: null, particleEntries: null, instanced2DEntries: null, entries, framesPerMaterial);
    }

    /// <summary>仅启动一批完整 <see cref="PrewarmMesh3DEntry" /> 3D 网格材质条目的逐帧 GPU 预热。</summary>
    /// <param name="entries">待预热的 3D 网格材质条目集合。</param>
    /// <param name="framesPerMaterial">每个条目停留绘制的帧数（至少为 1，默认 <c>2</c>）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="entries" /> 为 <see langword="null" /> 时抛出。</exception>
    public void StartMesh3DPrewarm(IEnumerable<PrewarmMesh3DEntry> entries, int framesPerMaterial = 2)
    {
        ArgumentNullException.ThrowIfNull(entries);
        StartPrewarm(materials: null, particleEntries: null, instanced2DEntries: null, entries, framesPerMaterial);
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
        ResetScheduledAttachGenerations();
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
        ComputeTotalPrewarmCount(canvasMaterialCount, particleEntryCount, instanced2DCount: 0, mesh3DCount: 0);

    /// <summary>
    ///     统计合并普通 2D、粒子、2D 实例化与 3D 网格四类预热条目后的有效队列长度（纯托管可测试辅助）。
    /// </summary>
    /// <param name="canvasMaterialCount">非空普通 2D 材质数量。</param>
    /// <param name="particleEntryCount">非空粒子条目数量。</param>
    /// <param name="instanced2DCount">非空 2D 实例化条目数量。</param>
    /// <param name="mesh3DCount">非空 3D 网格材质条目数量。</param>
    /// <returns>规范化后的总预热步数。</returns>
    internal static int ComputeTotalPrewarmCount(
        int canvasMaterialCount,
        int particleEntryCount,
        int instanced2DCount,
        int mesh3DCount) =>
        Math.Max(0, canvasMaterialCount) +
        Math.Max(0, particleEntryCount) +
        Math.Max(0, instanced2DCount) +
        Math.Max(0, mesh3DCount);

    /// <summary>
    ///     判定给定下标对应的工作项类型（纯托管可测试辅助）。
    /// </summary>
    /// <param name="index">当前队列索引。</param>
    /// <param name="canvasMaterialCount">排在队列前部的普通 2D 材质数量。</param>
    /// <returns>该索引对应的预热宿主类型。</returns>
    internal static PrewarmItemKind ResolveItemKindForIndex(int index, int canvasMaterialCount) =>
        index < Math.Max(0, canvasMaterialCount) ? PrewarmItemKind.CanvasMaterial : PrewarmItemKind.GpuParticles;

    /// <summary>
    ///     判定四类混合队列中给定下标对应的预热宿主类型（纯托管可测试辅助）。
    /// </summary>
    /// <param name="index">当前队列索引。</param>
    /// <param name="canvasMaterialCount">排在第 1 段的普通 2D 材质数量。</param>
    /// <param name="particleEntryCount">排在第 2 段的粒子条目数量。</param>
    /// <param name="instanced2DCount">排在第 3 段的 2D 实例化条目数量。</param>
    /// <returns>该索引对应的预热宿主类型。</returns>
    internal static PrewarmItemKind ResolveItemKindForIndex(
        int index,
        int canvasMaterialCount,
        int particleEntryCount,
        int instanced2DCount)
    {
        var canvasEnd = Math.Max(0, canvasMaterialCount);
        if (index < canvasEnd)
        {
            return PrewarmItemKind.CanvasMaterial;
        }

        var particleEnd = canvasEnd + Math.Max(0, particleEntryCount);
        if (index < particleEnd)
        {
            return PrewarmItemKind.GpuParticles;
        }

        var instancedEnd = particleEnd + Math.Max(0, instanced2DCount);
        return index < instancedEnd ? PrewarmItemKind.PrewarmInstanced2D : PrewarmItemKind.PrewarmMesh3D;
    }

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

    private bool IsActivePrewarmHostReady(PrewarmItemKind kind) =>
        kind switch
        {
            PrewarmItemKind.GpuParticles =>
                _particles is not null && GodotObject.IsInstanceValid(_particles) && _particles.IsInsideTree(),
            PrewarmItemKind.PrewarmInstanced2D =>
                _instanced2D is not null && GodotObject.IsInstanceValid(_instanced2D) && _instanced2D.IsInsideTree(),
            PrewarmItemKind.PrewarmMesh3D =>
                _mesh3DViewport is not null &&
                GodotObject.IsInstanceValid(_mesh3DViewport) &&
                _mesh3DViewport.IsInsideTree() &&
                _mesh3DInstance is not null &&
                GodotObject.IsInstanceValid(_mesh3DInstance) &&
                _mesh3DInstance.IsInsideTree(),
            _ => _quad is not null && GodotObject.IsInstanceValid(_quad) && _quad.IsInsideTree(),
        };

    private void ApplyCurrentWorkItem()
    {
        if (!IsInsideTree() || IsQueuedForDeletion() || _currentIndex >= _pending.Count)
        {
            return;
        }

        var item = _pending[_currentIndex];
        HideTemporaryNodes();
        switch (item.Kind)
        {
            case PrewarmItemKind.GpuParticles when item.ParticleEntry is { } particleEntry:
                EnsureParticlesAndApplyEntry(particleEntry);
                break;
            case PrewarmItemKind.PrewarmInstanced2D when item.Instanced2DEntry is { } instancedEntry:
                EnsureInstanced2DAndApplyEntry(instancedEntry);
                break;
            case PrewarmItemKind.PrewarmMesh3D when item.Mesh3DEntry is { } mesh3DEntry:
                EnsureMesh3DAndApplyEntry(mesh3DEntry);
                break;
            default:
                if (item.CanvasMaterial is not null)
                {
                    EnsureQuadAndApplyMaterial(item.CanvasMaterial);
                }

                break;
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
        ScheduleHostAttachIfNeeded(_quad, ref _scheduledAttachGeneration, AttachQuadDeferred);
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
        ScheduleHostAttachIfNeeded(_particles, ref _scheduledParticleAttachGeneration, AttachParticlesDeferred);
    }

    private void AttachQuadDeferred(long scheduledGeneration)
    {
        if (TryBeginDeferredAttach(scheduledGeneration, ref _scheduledAttachGeneration, DisposeTemporaryQuad) &&
            _quad is not null && GodotObject.IsInstanceValid(_quad) && _quad.GetParent() is null)
        {
            AddChild(_quad);
        }
    }

    private void AttachParticlesDeferred(long scheduledGeneration)
    {
        if (TryBeginDeferredAttach(scheduledGeneration, ref _scheduledParticleAttachGeneration, DisposeTemporaryParticles) &&
            _particles is not null && GodotObject.IsInstanceValid(_particles) && _particles.GetParent() is null)
        {
            AddChild(_particles);
            _particles.Restart();
            _particles.Emitting = true;
        }
    }

    private void EnsureInstanced2DAndApplyEntry(PrewarmInstanced2DEntry entry)
    {
        var mesh = entry.Mesh ?? EnsureDefaultInstanced2DMesh();
        if (_instanced2D is null || !GodotObject.IsInstanceValid(_instanced2D))
        {
            _instanced2D = new MultiMeshInstance2D
            {
                Name = "ShaderPrewarmInstanced2D",
                Position = new Vector2(2f, 2f),
                Modulate = new Color(1f, 1f, 1f, 0.01f),
                Multimesh = CreateSingleInstanceMultiMesh2D(mesh),
            };
        }
        else if (_instanced2D.Multimesh is not null && !ReferenceEquals(_instanced2D.Multimesh.Mesh, mesh))
        {
            _instanced2D.Multimesh.Mesh = mesh;
        }

        _instanced2D.Material = entry.Material;
        _instanced2D.Texture = entry.Texture;
        _instanced2D.Visible = true;
        ScheduleHostAttachIfNeeded(_instanced2D, ref _scheduledInstanced2DAttachGeneration, AttachInstanced2DDeferred);
    }

    private QuadMesh EnsureDefaultInstanced2DMesh() =>
        _defaultInstanced2DMesh ??= new QuadMesh { Size = new Vector2(4f, 4f) };

    private static MultiMesh CreateSingleInstanceMultiMesh2D(Mesh mesh)
    {
        // Godot 要求在写入 InstanceCount 前配置 TransformFormat、UseColors 与 UseCustomData，否则会拒绝变更。
        var multiMesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform2D,
            UseColors = true,
            UseCustomData = true,
            Mesh = mesh,
            InstanceCount = 1,
            VisibleInstanceCount = 1,
        };
        multiMesh.SetInstanceTransform2D(0, Transform2D.Identity);
        multiMesh.SetInstanceColor(0, Colors.White);
        multiMesh.SetInstanceCustomData(0, Colors.White);
        return multiMesh;
    }

    private void EnsureMesh3DAndApplyEntry(PrewarmMesh3DEntry entry)
    {
        var mesh = entry.Mesh ?? EnsureDefaultMesh3D();
        if (_mesh3DViewport is null || !GodotObject.IsInstanceValid(_mesh3DViewport) ||
            _mesh3DInstance is null || !GodotObject.IsInstanceValid(_mesh3DInstance))
        {
            DisposeTemporaryMesh3D();
            _mesh3DViewport = new SubViewport
            {
                Name = "ShaderPrewarmMesh3DViewport",
                Size = new Vector2I(4, 4),
                OwnWorld3D = true,
                TransparentBg = true,
                Disable3D = false,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
            };
            _mesh3DCamera = new Camera3D
            {
                Name = "ShaderPrewarmCamera3D",
                Position = new Vector3(0f, 0f, 2f),
                Current = true,
            };
            _mesh3DInstance = new MeshInstance3D
            {
                Name = "ShaderPrewarmMesh3D",
                Position = Vector3.Zero,
                Mesh = mesh,
            };
            _mesh3DViewport.AddChild(_mesh3DCamera);
            _mesh3DViewport.AddChild(_mesh3DInstance);
        }

        _mesh3DInstance.Mesh = mesh;
        _mesh3DInstance.MaterialOverride = entry.Material;
        _mesh3DInstance.Visible = true;
        _mesh3DViewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        ScheduleHostAttachIfNeeded(_mesh3DViewport, ref _scheduledMesh3DAttachGeneration, AttachMesh3DDeferred);
    }

    private BoxMesh EnsureDefaultMesh3D() =>
        _defaultMesh3D ??= new BoxMesh { Size = Vector3.One };

    private void ScheduleHostAttachIfNeeded(Node host, ref long scheduledAttachGeneration, Action<long> attachCallback)
    {
        var currentGeneration = Volatile.Read(ref _generation);
        if (!ShouldScheduleQuadAttach(host.GetParent() is not null, scheduledAttachGeneration, currentGeneration))
        {
            return;
        }

        scheduledAttachGeneration = currentGeneration;
        // 通过 CallDeferred 挂载预热节点，防止在父节点 _Ready 或树构建期间调用 AddChild 触发冲突。
        Callable.From(() => attachCallback(currentGeneration)).CallDeferred();
    }

    private bool TryBeginDeferredAttach(
        long scheduledGeneration,
        ref long scheduledAttachGeneration,
        Action disposeOrphan)
    {
        var currentGeneration = Volatile.Read(ref _generation);
        var isValidInTree = GodotObject.IsInstanceValid(this) && IsInsideTree() && !IsQueuedForDeletion();
        var decision = EvaluateDeferredAttach(scheduledGeneration, currentGeneration, isValidInTree, IsRunning);
        if (decision == DeferredAttachDecision.IgnoreStale)
        {
            // 新代次已接管预热宿主（或 _ExitTree 已完成清理），陈旧回调绝不得销毁当前宿主。
            return false;
        }

        scheduledAttachGeneration = 0;
        if (decision == DeferredAttachDecision.DisposeOrphan)
        {
            disposeOrphan();
            return false;
        }

        return true;
    }

    private void AttachInstanced2DDeferred(long scheduledGeneration)
    {
        if (TryBeginDeferredAttach(scheduledGeneration, ref _scheduledInstanced2DAttachGeneration, DisposeTemporaryInstanced2D) &&
            _instanced2D is not null && GodotObject.IsInstanceValid(_instanced2D) && _instanced2D.GetParent() is null)
        {
            AddChild(_instanced2D);
        }
    }

    private void AttachMesh3DDeferred(long scheduledGeneration)
    {
        if (TryBeginDeferredAttach(scheduledGeneration, ref _scheduledMesh3DAttachGeneration, DisposeTemporaryMesh3D) &&
            _mesh3DViewport is not null && GodotObject.IsInstanceValid(_mesh3DViewport) && _mesh3DViewport.GetParent() is null)
        {
            AddChild(_mesh3DViewport);
        }
    }

    private void HideTemporaryNodes()
    {
        HideQuad();
        HideParticles();
        HideInstanced2D();
        HideMesh3D();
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

    private void HideInstanced2D()
    {
        if (_instanced2D is not null && GodotObject.IsInstanceValid(_instanced2D))
        {
            _instanced2D.Material = null;
            _instanced2D.Texture = null;
            _instanced2D.Visible = false;
        }
    }

    private void HideMesh3D()
    {
        if (_mesh3DInstance is not null && GodotObject.IsInstanceValid(_mesh3DInstance))
        {
            _mesh3DInstance.MaterialOverride = null;
            _mesh3DInstance.Visible = false;
        }

        if (_mesh3DViewport is not null && GodotObject.IsInstanceValid(_mesh3DViewport))
        {
            _mesh3DViewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        }
    }

    private void DisposeTemporaryNodes()
    {
        DisposeTemporaryQuad();
        DisposeTemporaryParticles();
        DisposeTemporaryInstanced2D();
        DisposeTemporaryMesh3D();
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
        ReleaseTemporaryNode(quad);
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
        ReleaseTemporaryNode(particles);
    }

    private void DisposeTemporaryInstanced2D()
    {
        var instanced = _instanced2D;
        _instanced2D = null;
        _defaultInstanced2DMesh = null;
        if (instanced is null || !GodotObject.IsInstanceValid(instanced))
        {
            return;
        }

        instanced.Material = null;
        instanced.Texture = null;
        instanced.Multimesh = null;
        ReleaseTemporaryNode(instanced);
    }

    private void DisposeTemporaryMesh3D()
    {
        var viewport = _mesh3DViewport;
        var meshInstance = _mesh3DInstance;
        _mesh3DViewport = null;
        _mesh3DCamera = null;
        _mesh3DInstance = null;
        _defaultMesh3D = null;

        if (meshInstance is not null && GodotObject.IsInstanceValid(meshInstance))
        {
            meshInstance.MaterialOverride = null;
            meshInstance.Mesh = null;
        }

        if (viewport is null || !GodotObject.IsInstanceValid(viewport))
        {
            return;
        }

        viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        ReleaseTemporaryNode(viewport);
    }

    private static void ReleaseTemporaryNode(Node node)
    {
        if (node.IsInsideTree())
        {
            node.GetParent()?.RemoveChild(node);
            if (!node.IsQueuedForDeletion())
            {
                node.QueueFree();
            }
        }
        else
        {
            // 尚未挂载到场景树的临时节点若提前退出必须立即释放，避免成为原生孤儿节点泄漏。
            node.Free();
        }
    }

    private readonly record struct PrewarmWorkItem(
        PrewarmItemKind Kind,
        Material? CanvasMaterial,
        ShaderPrewarmParticleEntry? ParticleEntry,
        PrewarmInstanced2DEntry? Instanced2DEntry,
        PrewarmMesh3DEntry? Mesh3DEntry)
    {
        public static PrewarmWorkItem ForCanvas(Material material) =>
            new(PrewarmItemKind.CanvasMaterial, material, ParticleEntry: null, Instanced2DEntry: null, Mesh3DEntry: null);

        public static PrewarmWorkItem ForParticles(ShaderPrewarmParticleEntry entry) =>
            new(PrewarmItemKind.GpuParticles, CanvasMaterial: null, entry, Instanced2DEntry: null, Mesh3DEntry: null);

        public static PrewarmWorkItem ForInstanced2D(PrewarmInstanced2DEntry entry) =>
            new(PrewarmItemKind.PrewarmInstanced2D, CanvasMaterial: null, ParticleEntry: null, entry, Mesh3DEntry: null);

        public static PrewarmWorkItem ForMesh3D(PrewarmMesh3DEntry entry) =>
            new(PrewarmItemKind.PrewarmMesh3D, CanvasMaterial: null, ParticleEntry: null, Instanced2DEntry: null, entry);
    }
}
