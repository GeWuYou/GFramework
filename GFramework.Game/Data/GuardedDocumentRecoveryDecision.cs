// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Data;

/// <summary>
///     表示面向强类型守卫文档槽的恢复决策结果，可在选择覆写策略时携带替代文档实例。
/// </summary>
/// <typeparam name="T">文档业务模型类型。</typeparam>
/// <param name="Action">要执行的恢复动作。</param>
/// <param name="Replacement">当 <paramref name="Action" /> 为 <see cref="GuardedDocumentRecoveryAction.OverwriteWithReplacement" /> 时使用的替代文档实例。</param>
public readonly record struct GuardedDocumentRecoveryDecision<T>(
    GuardedDocumentRecoveryAction Action,
    T? Replacement = null)
    where T : class;

/// <summary>
///     提供用于构造 <see cref="GuardedDocumentRecoveryDecision{T}" /> 的静态工厂方法，支持泛型类型推断。
/// </summary>
public static class GuardedDocumentRecoveryDecision
{
    /// <summary>创建保留原文档不作写入/删除的恢复决策。</summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <returns>保留决策。</returns>
    public static GuardedDocumentRecoveryDecision<T> Preserve<T>()
        where T : class =>
        new(GuardedDocumentRecoveryAction.Preserve);

    /// <summary>创建重新尝试加载的恢复决策。</summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <returns>重试决策。</returns>
    public static GuardedDocumentRecoveryDecision<T> Retry<T>()
        where T : class =>
        new(GuardedDocumentRecoveryAction.Retry);

    /// <summary>创建使用指定替代文档覆写损坏/不兼容文档的恢复决策。</summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="replacement">替代文档实例。</param>
    /// <returns>覆写决策。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="replacement" /> 为 <see langword="null" /> 时抛出。</exception>
    public static GuardedDocumentRecoveryDecision<T> Overwrite<T>(T replacement)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(replacement);
        return new(GuardedDocumentRecoveryAction.OverwriteWithReplacement, replacement);
    }

    /// <summary>创建删除损坏/不兼容文档的恢复决策。</summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <returns>删除决策。</returns>
    public static GuardedDocumentRecoveryDecision<T> DeleteCorrupt<T>()
        where T : class =>
        new(GuardedDocumentRecoveryAction.DeleteCorrupt);
}
