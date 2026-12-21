// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using BenchmarkDotNet.Attributes;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine;
using GFramework.Core.Coroutine.Instructions;

namespace GFramework.Benchmarks.Core;

/// <summary>
///     以 BenchmarkDotNet 复现并量化 <see cref="CoroutineScheduler" /> 在等待态、多优先级推进态与短生命周期嵌套抖动下的帧更新性能。
/// </summary>
[BenchmarkCategory("Micro", "Allocation", "Macro")]
public class CoroutineSchedulerBenchmarks
{
    private static readonly IYieldInstruction ReadyInstruction = new ProbeInstruction(done: true);
    private static readonly IYieldInstruction WaitingInstruction = new ProbeInstruction(done: false);

    private CoroutineScheduler _waitingScheduler = null!;
    private CoroutineScheduler _delayWaitingScheduler = null!;
    private CoroutineScheduler _readyScheduler = null!;
    private CoroutineScheduler _churnScheduler = null!;

    /// <summary>
    ///     获取或设置并发活跃协程数量。
    /// </summary>
    [Params(100, 1_000, 10_000)]
    public int ActiveCoroutines
    {
        get; set;
    }

    /// <summary>
    ///     初始化等待态、就绪推进态与抖动复用调度器，并预热内部槽位。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _waitingScheduler = new CoroutineScheduler(new ProbeTimeSource(), initialCapacity: ActiveCoroutines);
        _delayWaitingScheduler = new CoroutineScheduler(new ProbeTimeSource(), initialCapacity: ActiveCoroutines);
        _readyScheduler = new CoroutineScheduler(new ProbeTimeSource(), initialCapacity: ActiveCoroutines);
        _churnScheduler = new CoroutineScheduler(new ProbeTimeSource(), initialCapacity: 256);

        for (var i = 0; i < ActiveCoroutines; i++)
        {
            var priority = (CoroutinePriority)(i % 5);
            _waitingScheduler.Run(Repeat(WaitingInstruction), priority: priority);
            _delayWaitingScheduler.Run(RepeatDelay(), priority: priority);
            _readyScheduler.Run(Repeat(ReadyInstruction), priority: priority);
        }

        _waitingScheduler.Update();
        _delayWaitingScheduler.Update();
        _readyScheduler.Update();
    }

    /// <summary>
    ///     释放所有基准调度器。
    /// </summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _waitingScheduler.Dispose();
        _delayWaitingScheduler.Dispose();
        _readyScheduler.Dispose();
        _churnScheduler.Dispose();
    }

    /// <summary>
    ///     测量等待态协程的单帧扫描开销（稳态应保持零分配）。
    /// </summary>
    /// <returns>当前活跃协程数。</returns>
    [Benchmark]
    public int Update_Waiting()
    {
        _waitingScheduler.Update();
        return _waitingScheduler.ActiveCoroutineCount;
    }

    /// <summary>
    ///     测量处于 <see cref="Delay" /> 定时停泊队列中的协程单帧推进开销（仅在最小堆到期时出队）。
    /// </summary>
    /// <returns>当前活跃协程数。</returns>
    [Benchmark]
    public int Update_DelayWaiting()
    {
        _delayWaitingScheduler.Update();
        return _delayWaitingScheduler.ActiveCoroutineCount;
    }

    /// <summary>
    ///     测量混合优先级就绪协程的单帧推进开销（稳态应保持零分配）。
    /// </summary>
    /// <returns>当前活跃协程数。</returns>
    [Benchmark]
    public int Update_MixedPriorityReady()
    {
        _readyScheduler.Update();
        return _readyScheduler.ActiveCoroutineCount;
    }

    /// <summary>
    ///     测量短生命周期嵌套协程批次启动并完全排空时的槽位复用开销。
    /// </summary>
    /// <returns>调度器最终槽位容量。</returns>
    [Benchmark]
    public int Churn_ShortLivedNestedBatch()
    {
        const int batchSize = 64;
        for (var i = 0; i < batchSize; i++)
        {
            _churnScheduler.Run(ParentFlow());
        }

        while (_churnScheduler.ActiveCoroutineCount > 0)
        {
            _churnScheduler.Update();
        }

        return _churnScheduler.SlotCapacity;
    }

    private static IEnumerator<IYieldInstruction> Repeat(IYieldInstruction instruction)
    {
        while (true)
        {
            yield return instruction;
        }
    }

    private static IEnumerator<IYieldInstruction> RepeatDelay()
    {
        while (true)
        {
            yield return new Delay(10.0);
        }
    }

    private static IEnumerator<IYieldInstruction> ParentFlow()
    {
        yield return new WaitForCoroutine(ChildFlow());
    }

    private static IEnumerator<IYieldInstruction> ChildFlow()
    {
        yield return ReadyInstruction;
    }

    /// <summary>
    ///     提供固定 60 FPS 步进的确定性时间源，隔离时钟系统调用抖动。
    /// </summary>
    private sealed class ProbeTimeSource : ITimeSource
    {
        /// <inheritdoc />
        public double CurrentTime
        {
            get; private set;
        }

        /// <inheritdoc />
        public double DeltaTime => 1.0 / 60.0;

        /// <inheritdoc />
        public void Update()
        {
            CurrentTime += DeltaTime;
        }
    }

    /// <summary>
    ///     复用的无状态等待指令，确保基准仅观测调度器自身开销。
    /// </summary>
    /// <param name="done">指示当前指令是否已就绪。</param>
    private sealed class ProbeInstruction(bool done) : IYieldInstruction
    {
        /// <inheritdoc />
        public bool IsDone => done;

        /// <inheritdoc />
        public void Update(double deltaTime)
        {
        }
    }
}
