// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Game.Abstractions.Setting;

/// <summary>
///     设置模型接口：
///     - 管理 Settings Data 的生命周期（加载、合并写盘、冲刷、停止、放弃挂起变更与异步释放）
///     - 管理并暴露 Settings Applicator 注册表（由 <see cref="ISettingsSystem" /> 统一编排应用）
/// </summary>
public interface ISettingsModel : IAsyncDisposable
{
    /// <summary>
    ///     获取一个布尔值，指示当前设置模型是否已完成初始化。
    /// </summary>
    bool IsInitialized
    {
        get;
    }

    /// <summary>
    ///     获取一个布尔值，指示当前设置模型是否仍在接收新的合并保存请求（未进入停止或释放阶段）。
    /// </summary>
    bool IsAcceptingChanges
    {
        get;
    }

    // =========================
    // Data
    // =========================

    /// <summary>
    ///     获取指定类型的设置数据（唯一实例）。
    /// </summary>
    /// <typeparam name="T">设置数据类型，必须继承自 <see cref="ISettingsData" /> 并具有公开无参构造函数。</typeparam>
    /// <returns>指定类型的设置数据实例。</returns>
    T GetData<T>() where T : class, ISettingsData, new();

    /// <summary>
    ///     获取所有已创建的设置数据。
    /// </summary>
    /// <returns>所有已创建的设置数据集合。</returns>
    IEnumerable<ISettingsData> AllData();

    // =========================
    // Applicator
    // =========================

    /// <summary>
    ///     注册设置应用器。
    /// </summary>
    /// <typeparam name="T">设置应用器类型，必须实现 <see cref="IResetApplyAbleSettings" />。</typeparam>
    /// <param name="applicator">要注册的设置应用器。</param>
    /// <returns>当前设置模型实例，支持链式调用。</returns>
    ISettingsModel RegisterApplicator<T>(T applicator) where T : class, IResetApplyAbleSettings;

    /// <summary>
    ///     获取指定类型的设置应用器。
    /// </summary>
    /// <typeparam name="T">要获取的设置应用器类型。</typeparam>
    /// <returns>设置应用器实例，如果不存在则返回 <see langword="null" />。</returns>
    T? GetApplicator<T>() where T : class, IResetApplyAbleSettings;

    /// <summary>
    ///     获取所有已注册的设置应用器。
    /// </summary>
    /// <returns>所有设置应用器的集合。</returns>
    IEnumerable<IResetApplyAbleSettings> AllApplicators();

    // =========================
    // Lifecycle
    // =========================

    /// <summary>
    ///     初始化所有设置数据（从底层仓库加载并回填至已注册设置实例）。
    /// </summary>
    /// <param name="cancellationToken">用于取消准入或等待的取消令牌。</param>
    /// <returns>表示初始化完成的异步任务。</returns>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     立即保存所有设置数据。
    /// </summary>
    /// <param name="cancellationToken">用于取消准入或等待的取消令牌。</param>
    /// <returns>表示保存完成的异步任务。</returns>
    Task SaveAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     请求以合并写盘方式保存所有设置数据。
    /// </summary>
    /// <remarks>
    ///     当高频修改（如连续拖动音量滑块）触发多次请求时，仅保持单一串行写入循环，
    ///     并将等待期间的所有新修改合并为一次后续快照写入，避免队列堆积。
    /// </remarks>
    /// <param name="cancellationToken">取消调用方的等待；已受理的写入循环仍会继续完成以保护数据一致性。</param>
    /// <returns>在至少覆盖本次请求修订的写入完成后完成的任务。</returns>
    Task RequestSaveAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     等待当前进行中的合并保存循环完成；若存在尚未持久化的待写修订（例如上次写入失败后），则立即发起一次写入并等待完成。
    /// </summary>
    /// <param name="cancellationToken">取消调用方的等待。</param>
    /// <returns>所有已请求设置修订均已落盘后完成的任务。</returns>
    Task FlushAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     立即停止接收新的合并保存请求，等待在途初始化并冲刷最后一批待写设置；失败后可重复调用重试。
    /// </summary>
    /// <param name="cancellationToken">取消调用方的等待。</param>
    /// <returns>在宿主退出前需要等待完成的任务。</returns>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     放弃尚未落盘的挂起修改标记，使后续 <see cref="FlushAsync" />、<see cref="StopAsync" /> 或
    ///     <see cref="IAsyncDisposable.DisposeAsync" /> 可在明确放弃重试时顺利完成释放。
    /// </summary>
    void DiscardPending();

    /// <summary>
    ///     重置指定类型的设置数据。
    /// </summary>
    /// <typeparam name="T">要重置的设置数据类型。</typeparam>
    void Reset<T>() where T : class, ISettingsData, new();

    /// <summary>
    ///     重置所有设置数据与应用器。
    /// </summary>
    void ResetAll();
}
