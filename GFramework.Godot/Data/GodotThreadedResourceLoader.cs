// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Data;

/// <summary>
///     封装 Godot <c>ResourceLoader.LoadThreaded*</c> 的异步资源加载器，支持进度报告、取消控制与叠加场景（Additive Scene）加载。
/// </summary>
/// <remarks>
///     轮询等待始终保留调用方同步上下文（不使用 <c>ConfigureAwait(false)</c>），
///     确保主线程调用时 <see cref="IGodotThreadedResourceLoaderBackend.GetResource" /> 与叠加场景节点挂载在 Godot 主线程安全执行。
/// </remarks>
public sealed class GodotThreadedResourceLoader
{
    /// <summary>默认后台加载状态轮询间隔（16 毫秒，约一帧）。</summary>
    public static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMilliseconds(16);

    private readonly IGodotThreadedResourceLoaderBackend _backend;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private readonly TimeSpan _pollInterval;

    /// <summary>
    ///     创建线程化资源加载器实例。
    /// </summary>
    /// <param name="backend">可选加载后端；留空时使用 <see cref="GodotThreadedResourceLoaderBackend.Instance" />。</param>
    /// <param name="delayAsync">可选轮询等待委托；留空时使用 <see cref="Task.Delay(TimeSpan, CancellationToken)" />。</param>
    /// <param name="pollInterval">可选轮询间隔；必须为正数，留空时默认 <see cref="DefaultPollInterval" />。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pollInterval" /> 非正数时抛出。</exception>
    public GodotThreadedResourceLoader(
        IGodotThreadedResourceLoaderBackend? backend = null,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null,
        TimeSpan? pollInterval = null)
    {
        var interval = pollInterval ?? DefaultPollInterval;
        if (interval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(pollInterval), interval, "Poll interval must be positive.");
        }

        _backend = backend ?? GodotThreadedResourceLoaderBackend.Instance;
        _delayAsync = delayAsync ?? (static (delay, ct) => Task.Delay(delay, ct));
        _pollInterval = interval;
    }

    /// <summary>
    ///     异步加载指定路径的 Godot 资源，并在加载过程中上报单调递增的归一化进度。
    /// </summary>
    /// <typeparam name="TResource">期望的资源类型。</typeparam>
    /// <param name="resourcePath">目标资源路径（例如 <c>res://scenes/level.tscn</c>）。</param>
    /// <param name="progress">可选进度报告接收器。</param>
    /// <param name="typeHint">可选的 Godot 资源类型提示。</param>
    /// <param name="useSubThreads">是否允许使用子线程并行加载子资源。</param>
    /// <param name="cacheMode">资源缓存模式。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>加载完成且类型匹配的资源实例。</returns>
    /// <exception cref="ArgumentException"><paramref name="resourcePath" /> 为空或空白时抛出。</exception>
    /// <exception cref="InvalidOperationException">请求被拒绝、加载失败或资源类型不匹配时抛出。</exception>
    /// <exception cref="OperationCanceledException">加载在完成前被取消时抛出。</exception>
    public async Task<TResource> LoadAsync<TResource>(
        string resourcePath,
        IProgress<GodotThreadedLoadProgress>? progress = null,
        string typeHint = "",
        bool useSubThreads = false,
        ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse,
        CancellationToken cancellationToken = default)
        where TResource : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourcePath);
        cancellationToken.ThrowIfCancellationRequested();

        var requestError = _backend.RequestLoad(resourcePath, typeHint, useSubThreads, cacheMode);
        if (requestError != Error.Ok)
        {
            progress?.Report(new GodotThreadedLoadProgress(resourcePath, 0f, GodotThreadedLoadStatus.Failed));
            throw new InvalidOperationException(
                $"Failed to request threaded load for '{resourcePath}': {requestError}.");
        }

        var maxReportedProgress = -1f;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var status = _backend.GetStatus(resourcePath, out var rawProgress);
            var clampedProgress = NormalizeProgress(rawProgress, maxReportedProgress);

            if (status == GodotThreadedLoadStatus.Loaded)
            {
                return CompleteLoad<TResource>(resourcePath, progress);
            }

            if (status is GodotThreadedLoadStatus.Failed or GodotThreadedLoadStatus.InvalidResource)
            {
                progress?.Report(new GodotThreadedLoadProgress(resourcePath, clampedProgress, status));
                throw new InvalidOperationException(
                    $"Threaded resource load for '{resourcePath}' ended with status '{status}'.");
            }

            if (clampedProgress > maxReportedProgress)
            {
                maxReportedProgress = clampedProgress;
                progress?.Report(new GodotThreadedLoadProgress(resourcePath, clampedProgress, status));
            }

            // 保留调用方同步上下文，避免 Godot 主线程资源读取切入线程池。
            await _delayAsync(_pollInterval, cancellationToken).ConfigureAwait(true);
        }
    }

    /// <summary>
    ///     异步加载场景资源并在取消检查通过后实例化并挂载至父节点（叠加场景加载），不替换当前主场景。
    /// </summary>
    /// <param name="scenePath">目标 <see cref="PackedScene" /> 路径。</param>
    /// <param name="parent">用于接收新实例化节点的父节点。</param>
    /// <param name="progress">可选进度报告接收器。</param>
    /// <param name="useSubThreads">是否允许使用子线程并行加载场景依赖。</param>
    /// <param name="cacheMode">资源缓存模式。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>已实例化并添加到 <paramref name="parent" /> 下的场景根节点。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parent" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Requires live Godot PackedScene instantiation and Node tree runtime.")]
    public Task<Node> LoadSceneAdditiveAsync(
        string scenePath,
        Node parent,
        IProgress<GodotThreadedLoadProgress>? progress = null,
        bool useSubThreads = false,
        ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parent);
        return LoadAdditiveAsync<PackedScene, Node>(
            scenePath,
            packed => packed.Instantiate()
                ?? throw new InvalidOperationException($"PackedScene '{scenePath}' returned null on Instantiate()."),
            child => parent.AddChild(child),
            progress,
            useSubThreads,
            cacheMode,
            cancellationToken);
    }

    /// <summary>
    ///     可测试的通用叠加加载编排：异步加载资源后，仅在未取消时执行实例化与挂载回调。
    /// </summary>
    /// <typeparam name="TScene">场景资源类型。</typeparam>
    /// <typeparam name="TNode">实例化节点类型。</typeparam>
    /// <param name="scenePath">目标场景资源路径。</param>
    /// <param name="instantiate">从已加载场景创建节点实例的委托。</param>
    /// <param name="attach">将实例化节点挂载到宿主的委托。</param>
    /// <param name="progress">可选进度报告接收器。</param>
    /// <param name="useSubThreads">是否允许使用子线程加速加载。</param>
    /// <param name="cacheMode">资源缓存模式。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>已实例化并完成挂载的节点。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="instantiate" /> 或 <paramref name="attach" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public async Task<TNode> LoadAdditiveAsync<TScene, TNode>(
        string scenePath,
        Func<TScene, TNode> instantiate,
        Action<TNode> attach,
        IProgress<GodotThreadedLoadProgress>? progress = null,
        bool useSubThreads = false,
        ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse,
        CancellationToken cancellationToken = default)
        where TScene : class
        where TNode : class
    {
        ArgumentNullException.ThrowIfNull(instantiate);
        ArgumentNullException.ThrowIfNull(attach);

        var scene = await LoadAsync<TScene>(
            scenePath,
            progress,
            typeHint: nameof(PackedScene),
            useSubThreads,
            cacheMode,
            cancellationToken).ConfigureAwait(true);

        cancellationToken.ThrowIfCancellationRequested();
        var instance = instantiate(scene)
            ?? throw new InvalidOperationException($"Scene instantiator returned null for '{scenePath}'.");
        attach(instance);
        return instance;
    }

    private TResource CompleteLoad<TResource>(
        string resourcePath,
        IProgress<GodotThreadedLoadProgress>? progress)
        where TResource : class
    {
        var loaded = _backend.GetResource(resourcePath);
        if (loaded is not TResource typed)
        {
            progress?.Report(new GodotThreadedLoadProgress(resourcePath, 1f, GodotThreadedLoadStatus.Failed));
            var actualType = loaded?.GetType().Name ?? "null";
            throw new InvalidOperationException(
                $"Loaded resource '{resourcePath}' has incompatible type '{actualType}'; expected '{typeof(TResource).Name}'.");
        }

        progress?.Report(new GodotThreadedLoadProgress(resourcePath, 1f, GodotThreadedLoadStatus.Loaded));
        return typed;
    }

    private static float NormalizeProgress(float rawProgress, float previousMax)
    {
        var finite = float.IsFinite(rawProgress) ? Math.Clamp(rawProgress, 0f, 1f) : 0f;
        return previousMax > finite ? previousMax : finite;
    }
}
