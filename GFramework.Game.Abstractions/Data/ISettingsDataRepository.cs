// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Game.Abstractions.Data;

/// <summary>
///     定义设置数据仓库接口，用于管理应用程序设置数据的异步加载、保存、删除与类型注册。
/// </summary>
public interface ISettingsDataRepository
{
    /// <summary>
    ///     异步加载指定位置的设置数据。
    /// </summary>
    /// <typeparam name="T">设置数据类型，必须实现 <see cref="IData" /> 并具有公开无参构造函数。</typeparam>
    /// <param name="location">数据位置信息。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>加载的设置数据对象；不存在时返回默认新实例。</returns>
    Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
        where T : class, IData, new();

    /// <summary>
    ///     异步保存指定位置的设置数据。
    /// </summary>
    /// <typeparam name="T">设置数据类型，必须实现 <see cref="IData" />。</typeparam>
    /// <param name="location">数据位置信息。</param>
    /// <param name="data">要保存的设置数据对象。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步保存完成的任务。</returns>
    Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
        where T : class, IData;

    /// <summary>
    ///     异步检查指定位置是否存在设置数据。
    /// </summary>
    /// <param name="location">数据位置信息。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>如果存在则返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步删除指定位置的设置数据。
    /// </summary>
    /// <param name="location">数据位置信息。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步删除完成的任务。</returns>
    Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步批量保存多个设置数据项。
    /// </summary>
    /// <param name="dataList">包含数据位置与对应设置数据对象的集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示异步批量保存完成的任务。</returns>
    Task SaveAllAsync(
        IEnumerable<(IDataLocation location, IData data)> dataList,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     异步加载所有已注册类型的设置项。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>包含所有已加载设置键值对的字典。</returns>
    Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     将指定设置位置与运行时数据类型注册到仓库类型映射表中。
    /// </summary>
    /// <param name="location">数据位置信息。</param>
    /// <param name="type">设置数据的运行时类型。</param>
    void RegisterDataType(IDataLocation location, Type type);
}
