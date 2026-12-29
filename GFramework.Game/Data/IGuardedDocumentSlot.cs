// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     定义单文件版本化文档有状态守卫槽的抽象契约，用于解耦 <see cref="GuardedSaveWorkflow{TProfile, TCheckpoint}" />
///     与具体存储实现，便于测试替身、自定义装饰器或不同序列化管线的注入。
/// </summary>
/// <typeparam name="T">文档业务模型类型。</typeparam>
public interface IGuardedDocumentSlot<T> : IDisposable
    where T : class
{
    /// <summary>
    ///     获取最近一次观察到的文档加载状态；尚未调用 <see cref="LoadAsync" /> 前返回 <see cref="DocumentLoadStatus.ReadFailed" />。
    /// </summary>
    DocumentLoadStatus Status
    {
        get;
    }

    /// <summary>
    ///     获取最近一次有效加载或保存的文档实例；无效或缺失时为 <see langword="null" />。
    /// </summary>
    T? Value
    {
        get;
    }

    /// <summary>
    ///     获取最近一次完整观察到的加载结果（含状态、指纹与错误详情）。
    /// </summary>
    DocumentLoadResult<T>? Observed
    {
        get;
    }

    /// <summary>
    ///     异步读取并刷新当前观察状态与指纹。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>完整加载结果。</returns>
    Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     依据最近一次观察到的文档指纹执行受保护保存，成功后同步更新当前观察值与指纹。
    /// </summary>
    /// <param name="data">待写入的文档对象。</param>
    /// <param name="confirmRecovery">仅当调用方已明确确认覆盖损坏或不兼容旧档时设为 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>保存结果。</returns>
    Task<DocumentSaveResult> SaveAsync(
        T data,
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     在确认磁盘内容指纹与最近一次观察完全一致后删除文档，并将槽位重置为 <see cref="DocumentLoadStatus.Missing" />。
    /// </summary>
    /// <param name="confirmRecovery">仅当调用方已明确确认删除损坏或不兼容旧档时设为 <see langword="true" />。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    Task<DocumentDeleteResult> DeleteObservedAsync(
        bool confirmRecovery = false,
        CancellationToken cancellationToken = default);
}
