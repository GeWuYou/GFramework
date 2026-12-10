// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq.Expressions;
using System.Reflection;
using GFramework.Game.Abstractions.Setting;

namespace GFramework.Game.Setting;

/// <summary>
///     为设置数据运行时类型构造脱离实时对象的快照克隆委托。
/// </summary>
/// <remarks>
///     该辅助类型保持非泛型，避免静态成员在泛型 <see cref="SettingsModel{TRepository}" /> 上按类型参数重复实例化。
///     生成的委托是纯函数且线程安全，可在宿主调度线程上安全复用。
/// </remarks>
internal static class SettingsSnapshotCloner
{
    private static readonly Func<object, object> MemberwiseCloneInvoker =
        (Func<object, object>)Delegate.CreateDelegate(
            typeof(Func<object, object>),
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Object.MemberwiseClone could not be resolved."));

    /// <summary>
    ///     为指定的设置数据类型创建脱离快照克隆委托。
    /// </summary>
    /// <param name="dataType">设置数据的具体运行时类型。</param>
    /// <returns>返回新脱离实例的克隆委托，绝不回退返回实时源对象。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="dataType" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    internal static Func<ISettingsData, ISettingsData> Create(Type dataType)
    {
        ArgumentNullException.ThrowIfNull(dataType);

        var parameterlessCtor = dataType.GetConstructor(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            Type.EmptyTypes,
            modifiers: null);

        if (parameterlessCtor is not null)
        {
            var factory = Expression.Lambda<Func<ISettingsData>>(
                    Expression.Convert(Expression.New(parameterlessCtor), typeof(ISettingsData)))
                .Compile();

            return source =>
            {
                var copy = factory();
                copy.LoadFrom(source);
                return copy;
            };
        }

        if (typeof(ICloneable).IsAssignableFrom(dataType))
        {
            return static source =>
            {
                if (source is ICloneable cloneable &&
                    cloneable.Clone() is ISettingsData cloned &&
                    !ReferenceEquals(cloned, source))
                {
                    return cloned;
                }

                return CloneShallow(source);
            };
        }

        return static source => CloneShallow(source);
    }

    /// <summary>
    ///     使用 <see cref="object.MemberwiseClone" /> 创建与实时对象脱离的浅拷贝副本。
    /// </summary>
    /// <param name="source">源设置数据实例。</param>
    /// <returns>独立的设置数据副本。</returns>
    private static ISettingsData CloneShallow(ISettingsData source)
    {
        return (ISettingsData)MemberwiseCloneInvoker(source);
    }
}
