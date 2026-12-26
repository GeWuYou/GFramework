// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Core.Abstractions.Storage;

namespace GFramework.Game.Data;

/// <summary>
///     为共享同一 <see cref="IStorage" /> 实例与文档键的 <see cref="VersionedDocumentStore{T}" /> 提供进程内按键串行化闸门。
/// </summary>
/// <remarks>
///     使用 <see cref="ConditionalWeakTable{TKey, TValue}" /> 将按键信号量表绑定到存储实例生命周期，
///     既能防止同一进程内多个文档存储实例针对同一键并发通过相同指纹检查并互相覆盖，也不会在存储释放后滞留内存。
/// </remarks>
internal static class VersionedDocumentStoreLocks
{
    private static readonly ConditionalWeakTable<IStorage, ConcurrentDictionary<string, SemaphoreSlim>> _locksByStorage = [];

    /// <summary>
    ///     获取指定存储实例与规范化文档键对应的进程内串行化信号量。
    /// </summary>
    /// <param name="storage">底层存储实例。</param>
    /// <param name="key">文档存储键。</param>
    /// <returns>共享的 <see cref="SemaphoreSlim" /> 实例。</returns>
    internal static SemaphoreSlim GetGate(IStorage storage, string key)
    {
        var keyMap = _locksByStorage.GetValue(
            storage,
            static _ => new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.Ordinal));
        return keyMap.GetOrAdd(NormalizeLockKey(key), static _ => new SemaphoreSlim(1, 1));
    }

    private static string NormalizeLockKey(string key)
    {
        var normalized = key.Trim().Replace('\\', '/');
        while (normalized.Contains("//", StringComparison.Ordinal))
        {
            normalized = normalized.Replace("//", "/", StringComparison.Ordinal);
        }

        // 保留 Godot 虚拟路径前缀中的双斜杠语义（user://、res://），仅折叠后续冗余分隔符。
        if (normalized.StartsWith("user:/", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "user://" + normalized["user:/".Length..];
        }
        else if (normalized.StartsWith("res:/", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "res://" + normalized["res:/".Length..];
        }

        return OperatingSystem.IsWindows() ? normalized.ToUpperInvariant() : normalized;
    }
}
