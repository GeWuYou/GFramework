// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;

namespace GFramework.Game.Setting;

/// <summary>
///     基于零反射显式克隆与加载契约为设置数据构造脱离实时对象的快照克隆委托，完全兼容 NativeAOT 与 IL 裁剪。
/// </summary>
/// <remarks>
///     优先使用 <see cref="ICloneable.Clone" />（并校验返回结果非空、类型匹配且与实时实例引用隔离）；
///     泛型入口 <see cref="Create{T}" /> 直接执行 <c>new T()</c> +
///     <see cref="GFramework.Core.Abstractions.Data.ILoadableFrom{TSource}.LoadFrom" />，全程零反射；
///     运行时类型入口 <see cref="Create(Type)" /> 不使用任何反射激活或 <c>Activator.CreateInstance</c>，
///     仅支持实现 <see cref="ICloneable" /> 的设置数据类型；未实现时将在捕获快照时抛出 <see cref="NotSupportedException" />。
/// </remarks>
internal static class SettingsSnapshotCloner
{
    /// <summary>
    ///     为泛型无参构造设置数据类型创建快照克隆委托，优先遵循 <see cref="ICloneable" /> 契约；
    ///     当派生类继承了基类的 <see cref="ICloneable.Clone" /> 且未重写（返回基类实例）时，
    ///     自动回退至零反射 <c>new T()</c> + <c>LoadFrom</c>，避免派生设置类保存失败。
    /// </summary>
    /// <typeparam name="T">实现 <see cref="ISettingsData" /> 且具有公开无参构造函数的设置数据类型。</typeparam>
    /// <returns>返回与实时对象隔离的快照克隆委托。</returns>
    internal static Func<ISettingsData, ISettingsData> Create<T>()
        where T : class, ISettingsData, new()
    {
        if (typeof(ICloneable).IsAssignableFrom(typeof(T)))
        {
            return static source => CloneViaICloneableOrFallback<T>(source);
        }

        return static source => CloneViaNewAndLoadFrom<T>(source);
    }

    /// <summary>
    ///     为运行时设置数据类型创建零反射快照克隆委托。
    /// </summary>
    /// <param name="dataType">设置数据的具体运行时类型。</param>
    /// <returns>
    ///     返回与实时对象隔离的快照克隆委托；当类型未实现 <see cref="ICloneable" /> 时，
    ///     调用将抛出 <see cref="NotSupportedException" />。
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="dataType" /> 为 <see langword="null" /> 时抛出。</exception>
    internal static Func<ISettingsData, ISettingsData> Create(Type dataType)
    {
        ArgumentNullException.ThrowIfNull(dataType);

        if (typeof(ICloneable).IsAssignableFrom(dataType))
        {
            return source => CloneViaICloneable(source, dataType);
        }

        return _ => throw new NotSupportedException(
            $"Settings data type '{dataType.FullName}' must implement {nameof(ICloneable)} (or be registered via GetData<T>() / [GenerateSettingsData]) to capture a zero-reflection detached snapshot during SaveAllAsync.");
    }

    private static ISettingsData CloneViaNewAndLoadFrom<T>(ISettingsData source)
        where T : class, ISettingsData, new()
    {
        ArgumentNullException.ThrowIfNull(source);
        var copy = new T();
        copy.LoadFrom(source);
        return copy;
    }

    private static ISettingsData CloneViaICloneableOrFallback<T>(ISettingsData source)
        where T : class, ISettingsData, new()
    {
        ArgumentNullException.ThrowIfNull(source);

        var rawClone = ((ICloneable)source).Clone()
                       ?? throw new InvalidOperationException(
                           $"Settings data type '{typeof(T).FullName}' returned null from {nameof(ICloneable)}.{nameof(ICloneable.Clone)}().");

        if (ReferenceEquals(rawClone, source))
        {
            throw new InvalidOperationException(
                $"Settings data type '{typeof(T).FullName}' returned the live instance from {nameof(ICloneable)}.{nameof(ICloneable.Clone)}() instead of a detached snapshot.");
        }

        if (rawClone is T exactClone && exactClone.GetType() == typeof(T))
        {
            return exactClone;
        }

        // 若派生设置类继承了基类的 Clone() 且未重写（例如 CustomAudioSettings : AudioSettings），
        // 返回类型为 typeof(T) 的严格基类；此时无缝回退到零反射 new T() + LoadFrom(source)。
        if (rawClone.GetType().IsAssignableFrom(typeof(T)))
        {
            return CloneViaNewAndLoadFrom<T>(source);
        }

        throw new InvalidOperationException(
            $"Settings data type '{typeof(T).FullName}' returned an incompatible instance of type '{rawClone.GetType().FullName}' from {nameof(ICloneable)}.{nameof(ICloneable.Clone)}().");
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
}
