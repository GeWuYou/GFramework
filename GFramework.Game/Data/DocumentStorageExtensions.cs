// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Game.Data;

/// <summary>在一个服务容器中复用同一文档存储与按键锁。</summary>
public static class DocumentStorageExtensions
{
    /// <summary>登记唯一的 <see cref="IStorage" /> 单例；实例由调用者持有并在所有文档停止后释放。</summary>
    /// <param name="services">服务集合。</param>
    /// <param name="storage">调用方持有的存储单例。</param>
    /// <returns>原服务集合。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services" /> 或 <paramref name="storage" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">容器中已注册 <see cref="IStorage" /> 时抛出。</exception>
    /// <remarks>请在构建服务提供程序前调用一次，容器不接管存储实例释放。按键互斥仅限同一进程中共享此实例的文档协调器。</remarks>
    /// <example>
    /// <code>
    /// var storage = new GFramework.Game.Storage.InMemoryStorage();
    /// var services = new ServiceCollection();
    /// services.AddDocumentStorage(storage);
    /// </code>
    /// </example>
    public static IServiceCollection AddDocumentStorage(this IServiceCollection services, IStorage storage)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(storage);

        if (services.Any(static x => x.ServiceType == typeof(IStorage)))
        {
            throw new InvalidOperationException("Storage is already registered.");
        }

        return services.AddSingleton(storage);
    }
}
