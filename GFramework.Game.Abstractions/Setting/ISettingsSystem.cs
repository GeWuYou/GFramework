// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0



namespace GFramework.Game.Abstractions.Setting;

/// <summary>
///     定义设置系统的接口，提供应用各种设置的方法
/// </summary>
public interface ISettingsSystem
{
    /// <summary>
    ///     应用所有可应用的设置
    /// </summary>
    /// <returns>表示异步操作的任务</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    Task ApplyAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     应用指定类型的设置（泛型版本）
    /// </summary>
    /// <typeparam name="T">设置类型，必须是class且实现IResetApplyAbleSettings接口</typeparam>
    /// <returns>表示异步操作的任务</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    Task ApplyAsync<T>(CancellationToken cancellationToken = default) where T : class, IResetApplyAbleSettings;

    /// <summary>
    ///     保存所有设置
    /// </summary>
    /// <returns>表示异步操作的任务</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    Task SaveAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     请求以合并写盘方式保存所有设置。
    /// </summary>
    /// <param name="cancellationToken">取消调用方的等待；已受理的写入循环仍会继续完成。</param>
    /// <returns>表示本次请求对应的合并保存周期完成的任务。</returns>
    Task RequestSaveAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     冲刷并等待所有已请求的合并设置写入完成。
    /// </summary>
    /// <param name="cancellationToken">取消调用方的等待。</param>
    /// <returns>表示冲刷完成的异步任务。</returns>
    Task FlushAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     立即停止接收新的合并设置写入请求，等待初始化与最后一批待写修订落盘。
    /// </summary>
    /// <param name="cancellationToken">取消调用方的等待。</param>
    /// <returns>在宿主退出前需要等待完成的异步任务。</returns>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     放弃尚未落盘的挂起设置修订标记，允许后续停止或释放流程跳过失败重试。
    /// </summary>
    void DiscardPending();

    /// <summary>
    ///     重置指定类型的设置数据，并重新应用所有关联到该数据类型的已注册应用器。
    /// </summary>
    /// <typeparam name="T">设置数据类型，必须为实现 <see cref="ISettingsData" /> 且具备无参构造函数的引用类型。</typeparam>
    /// <returns>表示异步操作的任务。</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    Task ResetAsync<T>(CancellationToken cancellationToken = default) where T : class, ISettingsData, new();

    /// <summary>
    ///     重置所有设置
    /// </summary>
    /// <returns>表示异步操作的任务</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    Task ResetAllAsync(CancellationToken cancellationToken = default);
}
