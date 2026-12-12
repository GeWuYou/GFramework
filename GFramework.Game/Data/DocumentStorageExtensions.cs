// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Game.Data;

/// <summary>在一个服务容器中复用同一文档存储与按键锁。</summary>
public static class DocumentStorageExtensions
{
    /// <summary>登记唯一的存储实例。实例由调用者持有并在所有文档停止后释放。</summary>
    /// <typeparam name="TStorage">同时实现存储和快照接口的类型。</typeparam>
    /// <param name="services">服务集合。</param>
    /// <param name="storage">调用方持有的单例。</param>
    /// <returns>原服务集合。</returns>
    /// <exception cref="InvalidOperationException">已有任一存储接口注册。</exception>
    /// <exception cref="ArgumentNullException">services 或 storage 为空引用。</exception>
    /// <remarks>请在构建服务提供程序前调用一次。两个接口引用同一实例，容器不接管其释放。按键互斥仅限同一进程中共享此实例的文档协调器。</remarks>
    /// <example>
    /// <code>
    /// var storage = new GFramework.Game.Storage.InMemoryStorage();
    /// var services = new ServiceCollection();
    /// services.AddDocumentStorage(storage);
    /// </code>
    /// </example>
    public static IServiceCollection AddDocumentStorage<TStorage>(this IServiceCollection services, TStorage storage)
        where TStorage : class, IStorage, IStorageBackup =>
        AddDocumentStorage(services, (IStorage)storage);

    /// <summary>为只公开基本存储接口的工厂结果登记同一个存储及其备份能力。释放仍由调用者负责。</summary>
    /// <param name="services">服务集合。</param>
    /// <param name="storage">同时支持快照的存储。</param>
    /// <returns>原服务集合。</returns>
    /// <exception cref="ArgumentNullException">任一参数为空。</exception>
    /// <exception cref="ArgumentException">缺少备份接口。</exception>
    /// <exception cref="InvalidOperationException">任一接口已注册。</exception>
    public static IServiceCollection AddDocumentStorage(this IServiceCollection services, IStorage storage)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(storage);
        if (storage is not IStorageBackup backup)
        {
            throw new ArgumentException("Storage must support backups.", nameof(storage));
        }

        if (services.Any(x => x.ServiceType == typeof(IStorage) || x.ServiceType == typeof(IStorageBackup)))
        {
            throw new InvalidOperationException("Storage is already registered.");
        }

        return services.AddSingleton<IStorage>(storage).AddSingleton<IStorageBackup>(backup);
    }
}
