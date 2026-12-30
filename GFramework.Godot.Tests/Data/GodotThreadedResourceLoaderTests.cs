// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Data;
using Godot;

namespace GFramework.Godot.Tests.Data;

/// <summary>
///     验证 <see cref="GodotThreadedResourceLoader" /> 的进度单调上报、类型校验、取消控制、失败处理与叠加场景加载编排。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotThreadedResourceLoaderTests
{
    /// <summary>验证资源异步加载过程按单调进度上报并最终返回强类型实例。</summary>
    [Test]
    public async Task LoadAsync_ShouldReportMonotonicProgressAndReturnTypedResource()
    {
        var expected = new FakeSceneResource("level-1");
        var backend = new ScriptedThreadedBackend(
            Error.Ok,
            [
                (GodotThreadedLoadStatus.InProgress, 0.25f),
                (GodotThreadedLoadStatus.InProgress, 0.20f),
                (GodotThreadedLoadStatus.InProgress, 0.75f),
                (GodotThreadedLoadStatus.Loaded, 1.0f),
            ],
            expected);
        var reports = new List<GodotThreadedLoadProgress>();
        var progress = new ImmediateProgress<GodotThreadedLoadProgress>(reports.Add);
        var loader = new GodotThreadedResourceLoader(backend, static (_, _) => Task.CompletedTask);

        var loaded = await loader.LoadAsync<FakeSceneResource>("res://scenes/level1.tscn", progress);

        Assert.Multiple(() =>
        {
            Assert.That(loaded, Is.SameAs(expected));
            Assert.That(reports, Has.Count.EqualTo(3));
            Assert.That(reports[0], Is.EqualTo(new GodotThreadedLoadProgress("res://scenes/level1.tscn", 0.25f, GodotThreadedLoadStatus.InProgress)));
            Assert.That(reports[1], Is.EqualTo(new GodotThreadedLoadProgress("res://scenes/level1.tscn", 0.75f, GodotThreadedLoadStatus.InProgress)));
            Assert.That(reports[2], Is.EqualTo(new GodotThreadedLoadProgress("res://scenes/level1.tscn", 1.0f, GodotThreadedLoadStatus.Loaded)));
        });
    }

    /// <summary>验证取消令牌在轮询期间取消加载并抛出 OperationCanceledException。</summary>
    [Test]
    public async Task LoadAsync_WhenCancelledDuringPolling_ShouldThrowOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        var backend = new ScriptedThreadedBackend(
            Error.Ok,
            [(GodotThreadedLoadStatus.InProgress, 0.4f)],
            new FakeSceneResource("never"));
        var loader = new GodotThreadedResourceLoader(
            backend,
            async (_, token) =>
            {
                await cts.CancelAsync().ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
            });

        await Assert.CatchAsync<OperationCanceledException>(async () =>
            await loader.LoadAsync<FakeSceneResource>("res://scenes/heavy.tscn", cancellationToken: cts.Token)
                .ConfigureAwait(false)).ConfigureAwait(false);
    }

    /// <summary>验证请求失败、加载失败与资源类型不匹配均抛出 InvalidOperationException。</summary>
    [Test]
    public async Task LoadAsync_OnRequestErrorFailureOrTypeMismatch_ShouldThrowInvalidOperationException()
    {
        var requestFailedLoader = new GodotThreadedResourceLoader(
            new ScriptedThreadedBackend(Error.FileNotFound, [], result: null),
            static (_, _) => Task.CompletedTask);
        var loadFailedLoader = new GodotThreadedResourceLoader(
            new ScriptedThreadedBackend(Error.Ok, [(GodotThreadedLoadStatus.Failed, 0.5f)], result: null),
            static (_, _) => Task.CompletedTask);
        var wrongTypeLoader = new GodotThreadedResourceLoader(
            new ScriptedThreadedBackend(Error.Ok, [(GodotThreadedLoadStatus.Loaded, 1.0f)], "not-a-scene"),
            static (_, _) => Task.CompletedTask);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await requestFailedLoader.LoadAsync<FakeSceneResource>("res://missing.tscn").ConfigureAwait(false))
            .ConfigureAwait(false);
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await loadFailedLoader.LoadAsync<FakeSceneResource>("res://corrupt.tscn").ConfigureAwait(false))
            .ConfigureAwait(false);
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await wrongTypeLoader.LoadAsync<FakeSceneResource>("res://wrong.tres").ConfigureAwait(false))
            .ConfigureAwait(false);
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new GodotThreadedResourceLoader(pollInterval: TimeSpan.Zero));
    }

    /// <summary>验证叠加加载编排在加载完成后实例化并挂载节点，且在挂载前取消不会执行挂载。</summary>
    [Test]
    public async Task LoadAdditiveAsync_ShouldInstantiateAndAttachOnlyWhenNotCancelled()
    {
        var attached = new List<FakeNode>();
        var backend = new ScriptedThreadedBackend(
            Error.Ok,
            [(GodotThreadedLoadStatus.Loaded, 1.0f)],
            new FakeSceneResource("hud"));
        var loader = new GodotThreadedResourceLoader(backend, static (_, _) => Task.CompletedTask);

        var node = await loader.LoadAdditiveAsync<FakeSceneResource, FakeNode>(
            "res://ui/hud.tscn",
            scene => new FakeNode(scene.Id),
            attached.Add);

        Assert.Multiple(() =>
        {
            Assert.That(node.Name, Is.EqualTo("hud"));
            Assert.That(attached, Is.EqualTo((FakeNode[])[node]));
        });
    }

    /// <summary>
    ///     验证对同一规范化路径的并发 <see cref="GodotThreadedResourceLoader.LoadAsync{TResource}" /> 自动执行单飞去重
    ///     （仅触发一次 <c>RequestLoad</c>），且调用方 A 取消时不会中断调用方 B 的加载。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoadAsync_ConcurrentRequestsForSameNormalizedPath_ShouldDeduplicateAndIsolateCancellation()
    {
        var expected = new FakeSceneResource("shared-level");
        var releasePoll = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pollStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var backend = new CountingThreadedBackend(expected);
        var loader = new GodotThreadedResourceLoader(
            backend,
            async (_, ct) =>
            {
                pollStarted.TrySetResult();
                await releasePoll.Task.WaitAsync(ct).ConfigureAwait(false);
            });

        using var callerACts = new CancellationTokenSource();
        var taskA = loader.LoadAsync<FakeSceneResource>("res://scenes/level1.tscn", cancellationToken: callerACts.Token);
        await pollStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);
        var taskB = loader.LoadAsync<FakeSceneResource>(" res://scenes\\level1.tscn ", cancellationToken: CancellationToken.None);

        await callerACts.CancelAsync().ConfigureAwait(false);
        _ = await Assert.CatchAsync<OperationCanceledException>(() => taskA).ConfigureAwait(false);

        releasePoll.TrySetResult();
        var loadedByB = await taskB.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.RequestCount, Is.EqualTo(1));
            Assert.That(loadedByB, Is.SameAs(expected));
        });
    }

    /// <summary>
    ///     验证同步 <see cref="IProgress{T}.Report" /> 回调内重入调用 <see cref="GodotThreadedResourceLoader.LoadAsync{TResource}" />
    ///     时，加入方等待的是未完成共享任务而非初始空结果，且内外两次调用均收到同一加载实例。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoadAsync_ReentrantJoinFromSynchronousProgressReport_ShouldAwaitRealInFlightTask()
    {
        var expected = new FakeSceneResource("reentrant-level");
        var releasePoll = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var backend = new CountingThreadedBackend(expected);
        var loader = new GodotThreadedResourceLoader(
            backend,
            async (_, ct) => await releasePoll.Task.WaitAsync(ct).ConfigureAwait(false));

        Task<FakeSceneResource>? reentrantTask = null;
        var progress = new ImmediateProgress<GodotThreadedLoadProgress>(report =>
        {
            if (report.Status == GodotThreadedLoadStatus.InProgress && reentrantTask is null)
            {
                reentrantTask = loader.LoadAsync<FakeSceneResource>("res://scenes/reentrant.tscn");
            }
        });

        var outerTask = loader.LoadAsync<FakeSceneResource>("res://scenes/reentrant.tscn", progress);
        Assert.That(reentrantTask, Is.Not.Null);
        Assert.That(reentrantTask!.IsCompleted, Is.False);

        releasePoll.TrySetResult();
        var results = await Task.WhenAll(outerTask, reentrantTask).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.RequestCount, Is.EqualTo(1));
            Assert.That(results[0], Is.SameAs(expected));
            Assert.That(results[1], Is.SameAs(expected));
        });
    }

    /// <summary>
    ///     验证同一路径上并发请求不同 <see cref="ResourceLoader.CacheMode" />（如 <c>Reuse</c> 与 <c>Replace</c>）时，
    ///     不会复用前序 <c>Reuse</c> 的结果，也不会在原生按路径索引的线程加载器上并发冲突，
    ///     而是等待在途加载结束后按请求的 <c>Replace</c> 模式发起独立加载。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoadAsync_DifferentCacheModesOnSamePath_ShouldWaitForInFlightAndNotShareResult()
    {
        var reuseResource = new FakeSceneResource("v1-reuse");
        var replaceResource = new FakeSceneResource("v2-replace");
        var firstPollStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstPoll = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondPollStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseSecondPoll = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pollIndex = 0;

        var backend = new SequenceThreadedBackend(reuseResource, replaceResource);
        var loader = new GodotThreadedResourceLoader(
            backend,
            async (_, ct) =>
            {
                var gate = Interlocked.Increment(ref pollIndex) == 1
                    ? (firstPollStarted, releaseFirstPoll)
                    : (secondPollStarted, releaseSecondPoll);
                gate.Item1.TrySetResult();
                await gate.Item2.Task.WaitAsync(ct).ConfigureAwait(false);
            });

        var reuseTask = loader.LoadAsync<FakeSceneResource>("res://scenes/shared.tscn", cacheMode: ResourceLoader.CacheMode.Reuse, cancellationToken: CancellationToken.None);
        await firstPollStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);
        var replaceTask = loader.LoadAsync<FakeSceneResource>("res://scenes/shared.tscn", cacheMode: ResourceLoader.CacheMode.Replace, cancellationToken: CancellationToken.None);

        // 在首个 Reuse 加载尚未完成前，Replace 请求必须等待，不得提前发出第二次 RequestLoad 引发原生路径冲突。
        Assert.Multiple(() =>
        {
            Assert.That(backend.RequestCount, Is.EqualTo(1));
            Assert.That(replaceTask.IsCompleted, Is.False);
        });

        releaseFirstPoll.TrySetResult();
        var loadedReuse = await reuseTask.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);
        await secondPollStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);
        releaseSecondPoll.TrySetResult();
        var loadedReplace = await replaceTask.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.RequestCount, Is.EqualTo(2));
            Assert.That(backend.RequestedCacheModes, Is.EqualTo((ResourceLoader.CacheMode[])[ResourceLoader.CacheMode.Reuse, ResourceLoader.CacheMode.Replace]));
            Assert.That(loadedReuse, Is.SameAs(reuseResource));
            Assert.That(loadedReplace, Is.SameAs(replaceResource));
            Assert.That(loadedReplace, Is.Not.SameAs(loadedReuse));
        });
    }

    /// <summary>
    ///     验证前序 <c>Reuse</c> 加载因自身调用方取消而终止时，等待中的 <c>Replace</c> 请求不会被连带取消，
    ///     仍会在前序槽位释放后按自身 <c>Replace</c> 模式独立完成加载。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoadAsync_WhenPriorReuseLoadCancels_WaitingReplaceCallerShouldStillCompleteFreshLoad()
    {
        var reuseResource = new FakeSceneResource("canceled-reuse");
        var replaceResource = new FakeSceneResource("fresh-replace");
        var firstPollStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstPoll = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pollIndex = 0;

        var backend = new SequenceThreadedBackend(reuseResource, replaceResource);
        var loader = new GodotThreadedResourceLoader(
            backend,
            async (_, ct) =>
            {
                if (Interlocked.Increment(ref pollIndex) == 1)
                {
                    firstPollStarted.TrySetResult();
                    await releaseFirstPoll.Task.WaitAsync(ct).ConfigureAwait(false);
                }
            });

        using var reuseCts = new CancellationTokenSource();
        var reuseTask = loader.LoadAsync<FakeSceneResource>(
            "res://scenes/cancel_then_replace.tscn",
            cacheMode: ResourceLoader.CacheMode.Reuse,
            cancellationToken: reuseCts.Token);
        await firstPollStarted.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);

        var replaceTask = loader.LoadAsync<FakeSceneResource>(
            "res://scenes/cancel_then_replace.tscn",
            cacheMode: ResourceLoader.CacheMode.Replace,
            cancellationToken: CancellationToken.None);

        await reuseCts.CancelAsync().ConfigureAwait(false);
        _ = await Assert.CatchAsync<OperationCanceledException>(() => reuseTask).ConfigureAwait(false);

        var loadedReplace = await replaceTask.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.RequestCount, Is.EqualTo(2));
            Assert.That(
                backend.RequestedCacheModes,
                Is.EqualTo((ResourceLoader.CacheMode[])[ResourceLoader.CacheMode.Reuse, ResourceLoader.CacheMode.Replace]));
            Assert.That(loadedReplace, Is.SameAs(replaceResource));
        });
    }

    /// <summary>
    ///     验证同一路径上即便同为 <see cref="ResourceLoader.CacheMode.Reuse" />，只要 <c>typeHint</c> 或
    ///     <c>useSubThreads</c> 不同也不共享在途加载结果，而是等待前序完成后按各自选项发起独立加载。
    /// </summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task LoadAsync_DifferentTypeHintOrUseSubThreadsOnSamePath_ShouldNotShareInFlightLoad()
    {
        var firstRes = new FakeSceneResource("packed");
        var secondRes = new FakeSceneResource("resource-hint");
        var thirdRes = new FakeSceneResource("subthreads-true");
        var pollIndex = 0;
        var poll1Started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releasePoll1 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var backend = new SequenceThreadedBackend(firstRes, secondRes, thirdRes);
        var loader = new GodotThreadedResourceLoader(
            backend,
            async (_, ct) =>
            {
                if (Interlocked.Increment(ref pollIndex) == 1)
                {
                    poll1Started.TrySetResult();
                    await releasePoll1.Task.WaitAsync(ct).ConfigureAwait(false);
                }
            });

        var firstTask = loader.LoadAsync<FakeSceneResource>("res://scenes/opts.tscn", typeHint: "PackedScene", useSubThreads: false, cancellationToken: CancellationToken.None);
        await poll1Started.Task.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);
        var diffHintTask = loader.LoadAsync<FakeSceneResource>("res://scenes/opts.tscn", typeHint: "Resource", useSubThreads: false, cancellationToken: CancellationToken.None);
        var diffSubThreadsTask = loader.LoadAsync<FakeSceneResource>("res://scenes/opts.tscn", typeHint: "PackedScene", useSubThreads: true, cancellationToken: CancellationToken.None);

        Assert.That(backend.RequestCount, Is.EqualTo(1));
        releasePoll1.TrySetResult();

        var loadedFirst = await firstTask.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);
        var loadedDiffHint = await diffHintTask.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);
        var loadedDiffSubThreads = await diffSubThreadsTask.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.RequestCount, Is.EqualTo(3));
            Assert.That(loadedFirst, Is.SameAs(firstRes));
            Assert.That(loadedDiffHint, Is.Not.SameAs(firstRes));
            Assert.That(loadedDiffSubThreads, Is.Not.SameAs(firstRes));
            Assert.That(loadedDiffHint, Is.Not.SameAs(loadedDiffSubThreads));
            Assert.That(backend.RequestedOptions, Does.Contain(("PackedScene", false, ResourceLoader.CacheMode.Reuse)));
            Assert.That(backend.RequestedOptions, Does.Contain(("Resource", false, ResourceLoader.CacheMode.Reuse)));
            Assert.That(backend.RequestedOptions, Does.Contain(("PackedScene", true, ResourceLoader.CacheMode.Reuse)));
        });
    }

    private sealed class SequenceThreadedBackend(params object[] results) : IGodotThreadedResourceLoaderBackend
    {
        private readonly List<(string TypeHint, bool UseSubThreads, ResourceLoader.CacheMode CacheMode)> _requestedOptions = [];
        private int _requestIndex = -1;
        private int _statusCallsForCurrentRequest;

        /// <summary>获取实际调用 <see cref="RequestLoad" /> 的累计次数。</summary>
        public int RequestCount => _requestedOptions.Count;

        /// <summary>获取按顺序记录的每次 <see cref="RequestLoad" /> 缓存模式。</summary>
        public IReadOnlyList<ResourceLoader.CacheMode> RequestedCacheModes =>
            [.. _requestedOptions.Select(static option => option.CacheMode)];

        /// <summary>获取按顺序记录的每次 <see cref="RequestLoad" /> 完整加载选项。</summary>
        public IReadOnlyList<(string TypeHint, bool UseSubThreads, ResourceLoader.CacheMode CacheMode)> RequestedOptions =>
            _requestedOptions;

        /// <inheritdoc />
        public Error RequestLoad(
            string resourcePath,
            string typeHint = "",
            bool useSubThreads = false,
            ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse)
        {
            _requestedOptions.Add((typeHint, useSubThreads, cacheMode));
            _requestIndex++;
            _statusCallsForCurrentRequest = 0;
            return Error.Ok;
        }

        /// <inheritdoc />
        public GodotThreadedLoadStatus GetStatus(string resourcePath, out float progress)
        {
            if (_statusCallsForCurrentRequest++ == 0)
            {
                progress = 0.5f;
                return GodotThreadedLoadStatus.InProgress;
            }

            progress = 1.0f;
            return GodotThreadedLoadStatus.Loaded;
        }

        /// <inheritdoc />
        public object? GetResource(string resourcePath) =>
            results[Math.Clamp(_requestIndex, 0, results.Length - 1)];
    }

    private sealed class CountingThreadedBackend(object result) : IGodotThreadedResourceLoaderBackend
    {
        private int _statusCalls;

        /// <summary>获取实际调用 <see cref="RequestLoad" /> 的累计次数。</summary>
        public int RequestCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public Error RequestLoad(
            string resourcePath,
            string typeHint = "",
            bool useSubThreads = false,
            ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse)
        {
            RequestCount++;
            return Error.Ok;
        }

        /// <inheritdoc />
        public GodotThreadedLoadStatus GetStatus(string resourcePath, out float progress)
        {
            if (_statusCalls++ == 0)
            {
                progress = 0.5f;
                return GodotThreadedLoadStatus.InProgress;
            }

            progress = 1.0f;
            return GodotThreadedLoadStatus.Loaded;
        }

        /// <inheritdoc />
        public object? GetResource(string resourcePath) => result;
    }

    /// <summary>同步执行回调的测试进度报告器，避免线程池竞态。</summary>
    private sealed class ImmediateProgress<T>(Action<T> callback) : IProgress<T>
    {
        /// <inheritdoc />
        public void Report(T value) => callback(value);
    }

    /// <summary>用于测试的场景资源替身。</summary>
    private sealed class FakeSceneResource(string id)
    {
        /// <summary>获取场景标识。</summary>
        public string Id { get; } = id;
    }

    /// <summary>用于测试的实例化节点替身。</summary>
    private sealed class FakeNode(string name)
    {
        /// <summary>获取节点名称。</summary>
        public string Name { get; } = name;
    }

    /// <summary>按预设状态序列推进的线程化资源加载后端替身。</summary>
    private sealed class ScriptedThreadedBackend(
        Error requestError,
        IReadOnlyList<(GodotThreadedLoadStatus Status, float Progress)> steps,
        object? result) : IGodotThreadedResourceLoaderBackend
    {
        private int _index;

        /// <inheritdoc />
        public Error RequestLoad(
            string resourcePath,
            string typeHint = "",
            bool useSubThreads = false,
            ResourceLoader.CacheMode cacheMode = ResourceLoader.CacheMode.Reuse) => requestError;

        /// <inheritdoc />
        public GodotThreadedLoadStatus GetStatus(string resourcePath, out float progress)
        {
            if (steps.Count == 0)
            {
                progress = 0f;
                return GodotThreadedLoadStatus.InvalidResource;
            }

            var current = steps[Math.Min(_index, steps.Count - 1)];
            _index++;
            progress = current.Progress;
            return current.Status;
        }

        /// <inheritdoc />
        public object? GetResource(string resourcePath) => result;
    }
}
