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
    public static IServiceCollection AddDocumentStorage<TStorage>(this IServiceCollection services, TStorage storage)
        where TStorage : class, IStorage, IStorageBackup
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(storage);
        if (services.Any(x => x.ServiceType == typeof(IStorage) || x.ServiceType == typeof(IStorageBackup)))
        {
            throw new InvalidOperationException("Storage is already registered.");
        }

        return services.AddSingleton<IStorage>(storage).AddSingleton<IStorageBackup>(storage);
    }
}
