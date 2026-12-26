// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using GFramework.Game.Abstractions.Setting;

namespace GFramework.Game.Setting;

/// <summary>
///     基于框架显式克隆与加载契约为设置数据构造脱离实时对象的快照克隆委托。
/// </summary>
/// <remarks>
///     优先使用 <see cref="ICloneable.Clone" />（并校验返回结果非空、类型匹配且与实时实例引用隔离）；
///     泛型入口 <see cref="Create{T}" /> 直接执行 <c>new T()</c> +
///     <see cref="GFramework.Core.Abstractions.Data.ILoadableFrom{TSource}.LoadFrom" />，全程零反射且完全兼容 NativeAOT；
///     运行时类型入口 <see cref="Create(Type)" /> 不使用 <c>Expression.Compile()</c>，在未实现 <see cref="ICloneable" /> 时
///     通过公开无参构造函数或值类型默认实例创建副本，并调用 <see cref="GFramework.Core.Abstractions.Data.ILoadableFrom{TSource}.LoadFrom" />；
///     若两者均不可用，则在捕获快照时抛出 <see cref="NotSupportedException" />。
/// </remarks>
internal static class SettingsSnapshotCloner
{
    /// <summary>
    ///     为泛型无参构造设置数据类型创建快照克隆委托，优先遵循 <see cref="ICloneable" /> 契约。
    /// </summary>
    /// <typeparam name="T">实现 <see cref="ISettingsData" /> 且具有公开无参构造函数的设置数据类型。</typeparam>
    /// <returns>返回与实时对象隔离的快照克隆委托。</returns>
    internal static Func<ISettingsData, ISettingsData> Create<T>()
        where T : class, ISettingsData, new()
    {
        if (typeof(ICloneable).IsAssignableFrom(typeof(T)))
        {
            return static source => CloneViaICloneable(source, typeof(T));
        }

        return static source =>
        {
            var copy = new T();
            copy.LoadFrom(source);
            return copy;
        };
    }

    /// <summary>
    ///     为运行时设置数据类型创建快照克隆委托。
    /// </summary>
    /// <param name="dataType">设置数据的具体运行时类型。</param>
    /// <returns>
    ///     返回与实时对象隔离的快照克隆委托；当类型既未实现 <see cref="ICloneable" />
    ///     也无公开无参构造函数（且非值类型）时，调用将抛出 <see cref="NotSupportedException" />。
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="dataType" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    internal static Func<ISettingsData, ISettingsData> Create(Type dataType)
    {
        ArgumentNullException.ThrowIfNull(dataType);

        if (typeof(ICloneable).IsAssignableFrom(dataType))
        {
            return source => CloneViaICloneable(source, dataType);
        }

        var factory = TryCreateParameterlessFactory(dataType);
        if (factory is not null)
        {
            return source =>
            {
                var copy = factory();
                copy.LoadFrom(source);
                return copy;
            };
        }

        return _ => throw new NotSupportedException(
            $"Settings data type '{dataType.FullName}' must either implement {nameof(ICloneable)} or expose a public parameterless constructor to capture a detached snapshot during SaveAllAsync.");
    }

    private static ISettingsData CloneViaICloneable(ISettingsData source, Type expectedType)
    {
        ArgumentNullException.ThrowIfNull(source);

        var rawClone = ((ICloneable)source).Clone()
                       ?? throw new InvalidOperationException(
                           $"Settings data type '{expectedType.FullName}' returned null from {nameof(ICloneable)}.{nameof(ICloneable.Clone)}().");

        if (ReferenceEquals(rawClone, source))
        {
            throw new InvalidOperationException(
                $"Settings data type '{expectedType.FullName}' returned the live instance from {nameof(ICloneable)}.{nameof(ICloneable.Clone)}() instead of a detached snapshot.");
        }

        if (rawClone is not ISettingsData clonedData || rawClone.GetType() != expectedType)
        {
            throw new InvalidOperationException(
                $"Settings data type '{expectedType.FullName}' returned an incompatible instance of type '{rawClone.GetType().FullName}' from {nameof(ICloneable)}.{nameof(ICloneable.Clone)}().");
        }

        return clonedData;
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2070:'this' argument does not satisfy 'DynamicallyAccessedMembersAttribute' in call to target method.",
        Justification = "Generic SettingsModel.GetData<T>() uses new T() directly and ICloneable settings types use Clone() without reflection; runtime parameterless construction is only a fallback for settings data registered solely through non-generic applicators whose instance was already constructed by the caller.")]
    private static Func<ISettingsData>? TryCreateParameterlessFactory(Type dataType)
    {
        if (dataType.IsAbstract || dataType.IsInterface || dataType.ContainsGenericParameters)
        {
            return null;
        }

        var constructor = dataType.GetConstructor(
            BindingFlags.Instance | BindingFlags.Public,
            binder: null,
            Type.EmptyTypes,
            modifiers: null);
        if (constructor is not null)
        {
            return () => (ISettingsData)constructor.Invoke(parameters: null);
        }

        if (dataType.IsValueType)
        {
            return () => CreateDefaultValueTypeInstance(dataType);
        }

        return null;
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2067:Target parameter argument does not satisfy 'DynamicallyAccessedMembersAttribute' in call to target method.",
        Justification = "Value types always support zero-initialized default creation without custom constructors, and the caller already instantiated this runtime settings value type.")]
    private static ISettingsData CreateDefaultValueTypeInstance(Type valueType) =>
        (ISettingsData)Activator.CreateInstance(valueType)!;
}
