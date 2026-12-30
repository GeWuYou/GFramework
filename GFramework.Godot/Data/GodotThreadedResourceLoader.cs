// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace GFramework.Godot.Data;

/// <summary>
///     封装 Godot <c>ResourceLoader.LoadThreaded*</c> 的异步资源加载器，支持按规范化路径单飞去重、进度报告、取消控制与叠加场景（Additive Scene）加载。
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
    private readonly Lock _inFlightLock = new();
    private readonly Dictionary<string, InFlightLoad> _inFlight = new(StringComparer.Ordinal);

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
    ///     异步加载指定路径的 Godot 资源，并在加载过程中上报单调递增的归一化进度；
    ///     仅对同一规范化路径且同为 <see cref="ResourceLoader.CacheMode.Reuse" />、相同 <paramref name="typeHint" />
    ///     与相同 <paramref name="useSubThreads" /> 的并发请求执行单飞去重，避免重复调用 <c>RequestLoad</c> 与竞争读取；
    ///     当并发请求携带不同加载选项或前序加载正处于取消收尾阶段时，会先等待在途加载完成以避免与 Godot 原生按路径索引的线程加载器冲突，
    ///     再按调用方选项发起独立加载。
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

        var normalizedPath = NormalizeResourcePath(resourcePath);
        var normalizedTypeHint = typeHint ?? string.Empty;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (inFlight, isOwner, blockingLoad) = AcquireOrJoinInFlight(
                normalizedPath,
                normalizedTypeHint,
                useSubThreads,
                cacheMode,
                progress);
            if (blockingLoad is not null)
            {
                await WaitForIncompatibleInFlightAsync(blockingLoad, cancellationToken).ConfigureAwait(true);
                continue;
            }

            var loaded = await ExecuteOrAwaitActiveLoadAsync(
                inFlight!,
                isOwner,
                normalizedPath,
                normalizedTypeHint,
                useSubThreads,
                cacheMode,
                progress,
                cancellationToken).ConfigureAwait(true);

            return ValidateLoadedResource<TResource>(normalizedPath, loaded, progress);
        }
    }

    private static async Task WaitForIncompatibleInFlightAsync(
        InFlightLoad blockingLoad,
        CancellationToken cancellationToken)
    {
        try
        {
            _ = await (cancellationToken.CanBeCanceled
                ? blockingLoad.Task.WaitAsync(cancellationToken)
                : blockingLoad.Task).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // 前序不兼容 cacheMode 的加载结束（失败或由其调用方取消）后路径槽位已释放，重试发起独立加载。
        }
    }

    private async Task<object?> ExecuteOrAwaitActiveLoadAsync(
        InFlightLoad activeLoad,
        bool isOwner,
        string normalizedPath,
        string typeHint,
        bool useSubThreads,
        ResourceLoader.CacheMode cacheMode,
        IProgress<GodotThreadedLoadProgress>? progress,
        CancellationToken cancellationToken)
    {
        var released = 0;
        void ReleaseOnce()
        {
            if (Interlocked.Exchange(ref released, 1) == 0)
            {
                ReleaseWaiter(activeLoad, progress);
            }
        }

        // 在启动单飞任务前先登记取消回调：即使在首次同步轮询内立即取消，若已无其他等待者也能即时取消内部轮询令牌。
        var cancelRegistration = cancellationToken.CanBeCanceled
            ? cancellationToken.Register(ReleaseOnce)
            : default;

        await using (cancelRegistration.ConfigureAwait(true))
        {
            if (isOwner)
            {
                _ = ExecuteSingleFlightLoadAsync(activeLoad, normalizedPath, typeHint, useSubThreads, cacheMode);
            }

            try
            {
                return await (cancellationToken.CanBeCanceled
                    ? activeLoad.Task.WaitAsync(cancellationToken)
                    : activeLoad.Task).ConfigureAwait(true);
            }
            finally
            {
                ReleaseOnce();
            }
        }
    }

    /// <summary>
    ///     异步加载场景资源并在取消与父节点有效性检查通过后实例化并挂载至父节点（叠加场景加载），不替换当前主场景。
    ///     若父节点在等待期间已被释放或 <see cref="Node.AddChild" /> 抛出异常，则自动释放已实例化节点防止泄漏。
    /// </summary>
    /// <param name="scenePath">目标 <see cref="PackedScene" /> 路径。</param>
    /// <param name="parent">用于接收新实例化节点的父节点。</param>
    /// <param name="progress">可选进度报告接收器。</param>
    /// <param name="useSubThreads">是否允许使用子线程并行加载场景依赖。</param>
    /// <param name="cacheMode">资源缓存模式。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>已实例化并添加到 <paramref name="parent" /> 下的场景根节点。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parent" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ObjectDisposedException"><paramref name="parent" /> 在加载完成后已失效或进入删除队列时抛出。</exception>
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
            packed =>
            {
                if (!GodotObject.IsInstanceValid(parent) || parent.IsQueuedForDeletion())
                {
                    throw new ObjectDisposedException(nameof(parent), "Target parent node is no longer valid.");
                }

                return packed.Instantiate()
                    ?? throw new InvalidOperationException($"PackedScene '{scenePath}' returned null on Instantiate().");
            },
            child =>
            {
                if (!GodotObject.IsInstanceValid(parent) || parent.IsQueuedForDeletion())
                {
                    QueueFreeIfValid(child);
                    throw new ObjectDisposedException(nameof(parent), "Target parent node is no longer valid.");
                }

                try
                {
                    parent.AddChild(child);
                }
                catch
                {
                    QueueFreeIfValid(child);
                    throw;
                }
            },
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

    /// <summary>规范化资源路径以便进行一致的单飞去重键比较。</summary>
    /// <param name="resourcePath">原始资源路径。</param>
    /// <returns>去除首尾空白并统一正斜杠后的路径。</returns>
    internal static string NormalizeResourcePath(string resourcePath) =>
        resourcePath.Trim().Replace('\\', '/');

    private static bool CanShareInFlight(
        InFlightLoad existing,
        string typeHint,
        bool useSubThreads,
        ResourceLoader.CacheMode requestedCacheMode) =>
        !existing.IsCancelling &&
        existing.CacheMode == ResourceLoader.CacheMode.Reuse &&
        requestedCacheMode == ResourceLoader.CacheMode.Reuse &&
        existing.UseSubThreads == useSubThreads &&
        string.Equals(existing.TypeHint, typeHint, StringComparison.Ordinal);

    private (InFlightLoad? Entry, bool IsOwner, InFlightLoad? BlockingLoad) AcquireOrJoinInFlight(
        string normalizedPath,
        string typeHint,
        bool useSubThreads,
        ResourceLoader.CacheMode cacheMode,
        IProgress<GodotThreadedLoadProgress>? progress)
    {
        lock (_inFlightLock)
        {
            if (_inFlight.TryGetValue(normalizedPath, out var existing) && !existing.IsFinished)
            {
                if (CanShareInFlight(existing, typeHint, useSubThreads, cacheMode))
                {
                    existing.AddWaiter(progress);
                    return (existing, false, null);
                }

                return (null, false, existing);
            }

            var created = new InFlightLoad(typeHint, useSubThreads, cacheMode);
            created.AddWaiter(progress);
            _inFlight[normalizedPath] = created;
            return (created, true, null);
        }
    }

    private void ReleaseWaiter(
        InFlightLoad entry,
        IProgress<GodotThreadedLoadProgress>? progress)
    {
        CancellationTokenSource? cancelSource = null;
        lock (_inFlightLock)
        {
            var remaining = entry.RemoveWaiter(progress);
            if (remaining == 0 && !entry.IsFinished && !entry.IsCancelling)
            {
                // 仅标记取消中而不提前移出 _inFlight，由 CompleteInFlightBookkeeping 在轮询退出后统一移除，
                // 确保新到达的请求等待本次取消收尾完毕后再发起新请求，避免与 Godot 原生按路径加载器重叠。
                entry.MarkCancelling();
                cancelSource = entry.Cts;
            }
        }

        if (cancelSource is not null)
        {
            try
            {
                cancelSource.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // 后台加载已完成并释放取消源。
            }
        }
    }

    private async Task ExecuteSingleFlightLoadAsync(
        InFlightLoad inFlight,
        string normalizedPath,
        string typeHint,
        bool useSubThreads,
        ResourceLoader.CacheMode cacheMode)
    {
        object? loaded = null;
        OperationCanceledException? canceledError = null;
        Exception? faultError = null;
        try
        {
            loaded = await PollSingleFlightLoadAsync(
                inFlight,
                normalizedPath,
                typeHint,
                useSubThreads,
                cacheMode,
                inFlight.Cts.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException ex)
        {
            canceledError = ex;
        }
        catch (Exception ex)
        {
            faultError = ex;
        }
        finally
        {
            CompleteInFlightBookkeeping(normalizedPath, inFlight);
        }

        // 在移出 _inFlight 映射之后再完结共享任务，确保继续执行的后续重试不会加入已结束条目。
        if (canceledError is not null)
        {
            inFlight.TrySetCanceled(canceledError.CancellationToken);
        }
        else if (faultError is not null)
        {
            inFlight.TrySetException(faultError);
        }
        else
        {
            inFlight.TrySetResult(loaded);
        }
    }

    private async Task<object?> PollSingleFlightLoadAsync(
        InFlightLoad inFlight,
        string normalizedPath,
        string typeHint,
        bool useSubThreads,
        ResourceLoader.CacheMode cacheMode,
        CancellationToken token)
    {
        var requestError = _backend.RequestLoad(normalizedPath, typeHint, useSubThreads, cacheMode);
        if (requestError != Error.Ok)
        {
            inFlight.ReportProgress(new GodotThreadedLoadProgress(normalizedPath, 0f, GodotThreadedLoadStatus.Failed));
            throw new InvalidOperationException(
                $"Failed to request threaded load for '{normalizedPath}': {requestError}.");
        }

        var maxReportedProgress = -1f;
        while (true)
        {
            token.ThrowIfCancellationRequested();
            var status = _backend.GetStatus(normalizedPath, out var rawProgress);
            var clampedProgress = NormalizeProgress(rawProgress, maxReportedProgress);

            if (status == GodotThreadedLoadStatus.Loaded)
            {
                return _backend.GetResource(normalizedPath);
            }

            if (status is GodotThreadedLoadStatus.Failed or GodotThreadedLoadStatus.InvalidResource)
            {
                inFlight.ReportProgress(new GodotThreadedLoadProgress(normalizedPath, clampedProgress, status));
                throw new InvalidOperationException(
                    $"Threaded resource load for '{normalizedPath}' ended with status '{status}'.");
            }

            if (clampedProgress > maxReportedProgress)
            {
                maxReportedProgress = clampedProgress;
                inFlight.ReportProgress(new GodotThreadedLoadProgress(normalizedPath, clampedProgress, status));
            }

            // 保留调用方同步上下文，避免 Godot 主线程资源读取切入线程池。
            await _delayAsync(_pollInterval, token).ConfigureAwait(true);
        }
    }

    private void CompleteInFlightBookkeeping(string normalizedPath, InFlightLoad inFlight)
    {
        lock (_inFlightLock)
        {
            inFlight.MarkFinished();
            if (_inFlight.TryGetValue(normalizedPath, out var current) && ReferenceEquals(current, inFlight))
            {
                _inFlight.Remove(normalizedPath);
            }
        }

        inFlight.Cts.Dispose();
    }

    private static TResource ValidateLoadedResource<TResource>(
        string resourcePath,
        object? loaded,
        IProgress<GodotThreadedLoadProgress>? progress)
        where TResource : class
    {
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

    private static void QueueFreeIfValid(Node node)
    {
        if (GodotObject.IsInstanceValid(node) && !node.IsQueuedForDeletion())
        {
            node.QueueFree();
        }
    }

    private static float NormalizeProgress(float rawProgress, float previousMax)
    {
        var finite = float.IsFinite(rawProgress) ? Math.Clamp(rawProgress, 0f, 1f) : 0f;
        return previousMax > finite ? previousMax : finite;
    }

    private sealed class InFlightLoad(string typeHint, bool useSubThreads, ResourceLoader.CacheMode cacheMode)
    {
        private readonly TaskCompletionSource<object?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Lock _progressLock = new();
        private readonly List<IProgress<GodotThreadedLoadProgress>> _subscribers = [];
        private int _waiterCount;
        private bool _cancelling;
        private bool _finished;

        /// <summary>获取本次单飞加载请求所使用的 Godot 类型提示。</summary>
        public string TypeHint { get; } = typeHint;

        /// <summary>获取本次单飞加载请求是否启用子线程加载。</summary>
        public bool UseSubThreads { get; } = useSubThreads;

        /// <summary>获取本次单飞加载请求所使用的资源缓存模式。</summary>
        public ResourceLoader.CacheMode CacheMode { get; } = cacheMode;

        /// <summary>获取本次单飞加载的内部取消令牌源。</summary>
        public CancellationTokenSource Cts { get; } = new();

        /// <summary>获取在单飞实例创建时即发布的未完成共享加载任务，防止同步进度回调内重入读取到空结果。</summary>
        public Task<object?> Task => _completion.Task;

        /// <summary>获取本次单飞加载是否因无剩余等待者而正处于取消收尾阶段。</summary>
        public bool IsCancelling => _cancelling;

        /// <summary>获取本次单飞加载是否已终结。</summary>
        public bool IsFinished => _finished;

        /// <summary>以成功结果完结共享加载任务。</summary>
        /// <param name="result">加载得到的资源对象。</param>
        public void TrySetResult(object? result) => _completion.TrySetResult(result);

        /// <summary>以取消状态完结共享加载任务。</summary>
        /// <param name="cancellationToken">触发取消的令牌。</param>
        public void TrySetCanceled(CancellationToken cancellationToken) => _completion.TrySetCanceled(cancellationToken);

        /// <summary>以失败异常完结共享加载任务。</summary>
        /// <param name="exception">加载异常。</param>
        public void TrySetException(Exception exception) => _completion.TrySetException(exception);

        /// <summary>登记一位等待者及可选进度报告器。</summary>
        /// <param name="progress">可选进度报告器。</param>
        public void AddWaiter(IProgress<GodotThreadedLoadProgress>? progress)
        {
            _waiterCount++;
            if (progress is not null)
            {
                lock (_progressLock)
                {
                    _subscribers.Add(progress);
                }
            }
        }

        /// <summary>注销一位等待者并返回剩余活跃等待者数。</summary>
        /// <param name="progress">可选进度报告器。</param>
        /// <returns>剩余活跃等待者数量。</returns>
        public int RemoveWaiter(IProgress<GodotThreadedLoadProgress>? progress)
        {
            if (progress is not null)
            {
                lock (_progressLock)
                {
                    _subscribers.Remove(progress);
                }
            }

            return Math.Max(0, --_waiterCount);
        }

        /// <summary>标记本次单飞加载已进入取消收尾阶段，阻止新等待者继续加入。</summary>
        public void MarkCancelling() => _cancelling = true;

        /// <summary>标记本次单飞加载已结束。</summary>
        public void MarkFinished() => _finished = true;

        /// <summary>向全部当前订阅的进度接收器广播加载进度。</summary>
        /// <param name="progress">最新加载进度快照。</param>
        public void ReportProgress(GodotThreadedLoadProgress progress)
        {
            IProgress<GodotThreadedLoadProgress>[] snapshot;
            lock (_progressLock)
            {
                if (_subscribers.Count == 0)
                {
                    return;
                }

                snapshot = [.. _subscribers];
            }

            for (var i = 0; i < snapshot.Length; i++)
            {
                snapshot[i].Report(progress);
            }
        }
    }
}
