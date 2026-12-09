// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using GFramework.Core.Architectures;
using GFramework.Core.State;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Benchmarks.Core;

/// <summary>
///     测量 <see cref="StateMachine" /> 异步状态切换与 <see cref="Architecture" /> 冷启动/销毁生命周期开销。
/// </summary>
[BenchmarkCategory("Macro", "Startup")]
public class StateMachineAndStartupBenchmarks
{
    private readonly int _serviceVersion = 1;
    private StateMachine _stateMachine = null!;

    /// <summary>
    ///     初始化带有两个轻量同步状态的 <see cref="StateMachine" /> 并进入初始状态。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _stateMachine = new StateMachine(maxHistorySize: 4);
        _stateMachine.Register(new StateA());
        _stateMachine.Register(new StateB());
        _stateMachine.ChangeToAsync<StateA>().GetAwaiter().GetResult();
    }

    /// <summary>
    ///     销毁基准状态机。
    /// </summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _stateMachine.DestroyAsync().AsTask().GetAwaiter().GetResult();
    }

    /// <summary>
    ///     测量 <see cref="StateMachine.ChangeToAsync{T}" /> 完成一次往返切换（A -> B -> A）的开销。
    /// </summary>
    /// <returns>两次切换均成功时返回 <see langword="true" />。</returns>
    [Benchmark]
    public async Task<bool> StateMachine_RoundTripTransitionAsync()
    {
        var enteredB = await _stateMachine.ChangeToAsync<StateB>().ConfigureAwait(false);
        var enteredA = await _stateMachine.ChangeToAsync<StateA>().ConfigureAwait(false);
        return enteredB && enteredA;
    }

    /// <summary>
    ///     测量最小 <see cref="Architecture" /> 容器的冷启动初始化、服务解析与异步销毁全周期开销。
    /// </summary>
    /// <returns>冷启动解析服务后的标志值。</returns>
    [Benchmark]
    public async Task<int> Architecture_ColdInitializeAndDestroyAsync()
    {
        var architecture = new MinimalBenchmarkArchitecture(_serviceVersion);
        await architecture.InitializeAsync().ConfigureAwait(false);
        var service = architecture.Services.GetRequiredService<BenchmarkService>();
        var value = service.Version;
        await architecture.DestroyAsync().ConfigureAwait(false);
        return value;
    }

    /// <summary>
    ///     用于状态机切换基准的轻量状态 A。
    /// </summary>
    private sealed class StateA : StateBase;

    /// <summary>
    ///     用于状态机切换基准的轻量状态 B。
    /// </summary>
    private sealed class StateB : StateBase;

    /// <summary>
    ///     用于架构冷启动基准的轻量单例服务。
    /// </summary>
    /// <param name="version">用于防止 JIT 消除调用的版本号。</param>
    private sealed class BenchmarkService(int version)
    {
        /// <summary>
        ///     获取用于防止 JIT 消除调用的固定版本号。
        /// </summary>
        public int Version { get; } = version;
    }

    /// <summary>
    ///     用于观测架构容器冷启动与销毁路径的最小组合根。
    /// </summary>
    /// <param name="serviceVersion">注入服务的版本号。</param>
    private sealed class MinimalBenchmarkArchitecture(int serviceVersion) : Architecture
    {
        /// <inheritdoc />
        protected override void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(new BenchmarkService(serviceVersion));
        }
    }
}
