// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0



namespace GFramework.Game.Abstractions.Setting;

/// <summary>
///     设置模型接口：
///     - 管理 Settings Data 的生命周期
///     - 管理并编排 Settings Applicator
///     - 管理 Settings Migration
/// </summary>
public interface ISettingsModel
{
    /// <summary>
    /// 获取一个布尔值，指示当前对象是否已初始化。
    /// </summary>
    /// <returns>
    /// 如果对象已初始化，则返回 true；否则返回 false。
    /// </returns>
    public bool IsInitialized
    {
        get;
    }
    // =========================
    // Data
    // =========================

    /// <summary>
    ///     获取指定类型的设置数据（唯一实例）
    /// </summary>
    /// <typeparam name="T">设置数据类型，必须继承自ISettingsData并具有无参构造函数</typeparam>
    /// <returns>指定类型的设置数据实例</returns>
    T GetData<T>() where T : class, ISettingsData, new();

    /// <summary>
    ///     获取所有已创建的设置数据
    /// </summary>
    /// <returns>所有已创建的设置数据集合</returns>
    IEnumerable<ISettingsData> AllData();


    // =========================
    // Applicator
    // =========================

    /// <summary>
    ///     注册设置应用器
    /// </summary>
    /// <typeparam name="T">设置数据类型，必须实现IResetApplyAbleSettings接口且具有无参构造函数</typeparam>
    /// <param name="applicator">要注册的设置应用器</param>
    /// <returns>当前设置模型实例，支持链式调用</returns>
    ISettingsModel RegisterApplicator<T>(T applicator) where T : class, IResetApplyAbleSettings;


    /// <summary>
    ///     获取指定类型的设置应用器
    /// </summary>
    /// <typeparam name="T">要获取的设置应用器类型，必须继承自IResetApplyAbleSettings</typeparam>
    /// <returns>设置应用器实例，如果不存在则返回null</returns>
    T? GetApplicator<T>() where T : class, IResetApplyAbleSettings;


    /// <summary>
    ///     获取所有设置应用器
    /// </summary>
    /// <returns>所有设置应用器的集合</returns>
    IEnumerable<IResetApplyAbleSettings> AllApplicators();


    // =========================
    // Migration
    // =========================

    /// <summary>
    ///     注册设置迁移器
    /// </summary>
    /// <param name="migration">要注册的设置迁移器</param>
    /// <returns>当前设置模型实例，支持链式调用</returns>
    ISettingsModel RegisterMigration(ISettingsMigration migration);


    // =========================
    // Lifecycle
    // =========================

    /// <summary>
    ///     初始化所有设置数据（加载 + 迁移）
    /// </summary>
    /// <returns>异步操作任务</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     保存所有设置数据
    /// </summary>
    /// <returns>异步操作任务</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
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
    ///     应用所有设置
    /// </summary>
    /// <returns>异步操作任务</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    Task ApplyAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     重置指定类型的设置
    /// </summary>
    /// <typeparam name="T">要重置的设置类型，必须实现IResettable接口并具有无参构造函数</typeparam>
    void Reset<T>() where T : class, ISettingsData, new();


    /// <summary>
    ///     重置所有设置数据与应用器
    /// </summary>
    void ResetAll();
}
