// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using GFramework.Game.Abstractions.Setting;

namespace GFramework.Game.Setting;

/// <summary>
///     为设置数据运行时类型构造脱离实时对象的深拷贝快照克隆委托。
/// </summary>
/// <remarks>
///     该辅助类型保持非泛型，避免静态成员在泛型 <see cref="SettingsModel{TRepository}" /> 上按类型参数重复实例化。
///     快照不依赖 <see cref="GFramework.Core.Abstractions.Data.ILoadableFrom{TSource}.LoadFrom" /> 或私有无参构造函数，
///     而是基于 <see cref="object.MemberwiseClone" /> 递归克隆可变引用字段与集合，从而同时保留构造期只读字段、
///     原始 <see cref="GFramework.Game.Abstractions.Data.IVersionedData.LastModified" /> 时间戳并彻底隔离实时可变对象。
///     字段元数据按类型缓存在并发字典中，线程安全且支持自引用/循环引用图。
/// </remarks>
internal static class SettingsSnapshotCloner
{
    private static readonly Func<object, object> MemberwiseCloneInvoker =
        (Func<object, object>)Delegate.CreateDelegate(
            typeof(Func<object, object>),
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Object.MemberwiseClone could not be resolved."));

    private static readonly ConcurrentDictionary<Type, FieldInfo[]> CloneableFieldsCache = new();
    private static readonly ConcurrentDictionary<Type, Func<object, Dictionary<object, object>, object>?> HashedCollectionClonersCache = new();

    private static readonly MethodInfo CloneDictionaryMethod =
        typeof(SettingsSnapshotCloner).GetMethod(nameof(CloneDictionary), BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("CloneDictionary method could not be resolved.");

    private static readonly MethodInfo CloneHashSetMethod =
        typeof(SettingsSnapshotCloner).GetMethod(nameof(CloneHashSet), BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("CloneHashSet method could not be resolved.");

    private static readonly MethodInfo CloneConcurrentDictionaryMethod =
        typeof(SettingsSnapshotCloner).GetMethod(nameof(CloneConcurrentDictionary), BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("CloneConcurrentDictionary method could not be resolved.");

    /// <summary>
    ///     为指定的设置数据类型创建深拷贝脱离快照克隆委托。
    /// </summary>
    /// <param name="dataType">设置数据的具体运行时类型。</param>
    /// <returns>返回与实时对象完全隔离的深拷贝克隆委托。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="dataType" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    internal static Func<ISettingsData, ISettingsData> Create(Type dataType)
    {
        ArgumentNullException.ThrowIfNull(dataType);
        _ = GetCloneableInstanceFields(dataType);
        return static source => CloneDeep(source);
    }

    /// <summary>
    ///     递归深拷贝设置数据实例，隔离外层对象及其可变引用成员（如数组、列表、字典与嵌套配置对象）。
    /// </summary>
    /// <param name="source">实时设置数据实例。</param>
    /// <returns>完全脱离实时对象的深拷贝快照。</returns>
    private static ISettingsData CloneDeep(ISettingsData source)
    {
        var visited = new Dictionary<object, object>(ReferenceEqualityComparer.Instance);
        return (ISettingsData)CloneValue(source, visited)!;
    }

    private static object? CloneValue(object? value, Dictionary<object, object> visited)
    {
        if (value is null)
        {
            return null;
        }

        var type = value.GetType();
        if (IsNonClonedLeafType(type))
        {
            return value;
        }

        if (!type.IsValueType && visited.TryGetValue(value, out var existing))
        {
            return existing;
        }

        if (value is Array sourceArray)
        {
            return CloneArray(sourceArray, visited);
        }

        if (TryCloneHashedCollection(value, type, visited, out var clonedCollection))
        {
            return clonedCollection;
        }

        var fields = GetCloneableInstanceFields(type);
        if (type.IsValueType && fields.Length == 0)
        {
            return value;
        }

        // 先创建浅拷贝并登记到 visited，既保留所有只读字段和时间戳，又能安全断开循环引用。
        var clone = MemberwiseCloneInvoker(value);
        if (!type.IsValueType)
        {
            visited[value] = clone;
        }

        for (var i = 0; i < fields.Length; i++)
        {
            var field = fields[i];
            var fieldValue = field.GetValue(value);
            if (fieldValue is null)
            {
                continue;
            }

            var clonedFieldValue = CloneValue(fieldValue, visited);
            if (!ReferenceEquals(clonedFieldValue, fieldValue))
            {
                field.SetValue(clone, clonedFieldValue);
            }
        }

        return clone;
    }

    private static bool TryCloneHashedCollection(
        object value,
        Type type,
        Dictionary<object, object> visited,
        out object? cloned)
    {
        var cloner = HashedCollectionClonersCache.GetOrAdd(type, CreateHashedCollectionCloner);
        if (cloner is null)
        {
            cloned = null;
            return false;
        }

        cloned = cloner(value, visited);
        return true;
    }

    private static Func<object, Dictionary<object, object>, object>? CreateHashedCollectionCloner(Type type)
    {
        if (!type.IsGenericType)
        {
            return null;
        }

        var definition = type.GetGenericTypeDefinition();
        MethodInfo? genericMethod;
        if (definition == typeof(Dictionary<,>))
        {
            genericMethod = CloneDictionaryMethod;
        }
        else if (definition == typeof(HashSet<>))
        {
            genericMethod = CloneHashSetMethod;
        }
        else if (definition == typeof(ConcurrentDictionary<,>))
        {
            genericMethod = CloneConcurrentDictionaryMethod;
        }
        else
        {
            return null;
        }

        var closedMethod = genericMethod.MakeGenericMethod(type.GetGenericArguments());
        return (Func<object, Dictionary<object, object>, object>)Delegate.CreateDelegate(
            typeof(Func<object, Dictionary<object, object>, object>),
            closedMethod);
    }

    private static Dictionary<TKey, TValue> CloneDictionary<TKey, TValue>(
        object sourceObject,
        Dictionary<object, object> visited)
        where TKey : notnull
    {
        var source = (Dictionary<TKey, TValue>)sourceObject;
        // 重建哈希桶并重新插入深拷贝后的键，避免引用标识键复用旧哈希码导致查找失效。
        var cloned = new Dictionary<TKey, TValue>(source.Count, source.Comparer);
        visited[source] = cloned;
        foreach (var pair in source)
        {
            var clonedKey = (TKey)CloneValue(pair.Key, visited)!;
            var clonedValue = (TValue)CloneValue(pair.Value, visited)!;
            cloned[clonedKey] = clonedValue;
        }

        return cloned;
    }

    private static HashSet<T> CloneHashSet<T>(
        object sourceObject,
        Dictionary<object, object> visited)
    {
        var source = (HashSet<T>)sourceObject;
        var cloned = new HashSet<T>(source.Count, source.Comparer);
        visited[source] = cloned;
        foreach (var item in source)
        {
            cloned.Add((T)CloneValue(item, visited)!);
        }

        return cloned;
    }

    private static ConcurrentDictionary<TKey, TValue> CloneConcurrentDictionary<TKey, TValue>(
        object sourceObject,
        Dictionary<object, object> visited)
        where TKey : notnull
    {
        var source = (ConcurrentDictionary<TKey, TValue>)sourceObject;
        var cloned = new ConcurrentDictionary<TKey, TValue>(source.Comparer);
        visited[source] = cloned;
        foreach (var pair in source)
        {
            var clonedKey = (TKey)CloneValue(pair.Key, visited)!;
            var clonedValue = (TValue)CloneValue(pair.Value, visited)!;
            cloned[clonedKey] = clonedValue;
        }

        return cloned;
    }

    private static Array CloneArray(Array sourceArray, Dictionary<object, object> visited)
    {
        var clonedArray = (Array)sourceArray.Clone();
        visited[sourceArray] = clonedArray;

        var elementType = sourceArray.GetType().GetElementType();
        if (elementType is null || IsNonClonedLeafType(elementType))
        {
            return clonedArray;
        }

        if (elementType.IsValueType && GetCloneableInstanceFields(elementType).Length == 0)
        {
            return clonedArray;
        }

        if (sourceArray.Rank == 1)
        {
            var lower = sourceArray.GetLowerBound(0);
            var upper = sourceArray.GetUpperBound(0);
            for (var i = lower; i <= upper; i++)
            {
                var element = sourceArray.GetValue(i);
                if (element is not null)
                {
                    clonedArray.SetValue(CloneValue(element, visited), i);
                }
            }

            return clonedArray;
        }

        CloneMultiDimensionalArray(sourceArray, clonedArray, visited);
        return clonedArray;
    }

    private static void CloneMultiDimensionalArray(
        Array sourceArray,
        Array clonedArray,
        Dictionary<object, object> visited)
    {
        if (sourceArray.Length == 0)
        {
            return;
        }

        var rank = sourceArray.Rank;
        var indices = new int[rank];
        var lowerBounds = new int[rank];
        var upperBounds = new int[rank];
        for (var d = 0; d < rank; d++)
        {
            lowerBounds[d] = sourceArray.GetLowerBound(d);
            upperBounds[d] = sourceArray.GetUpperBound(d);
            indices[d] = lowerBounds[d];
        }

        while (true)
        {
            var element = sourceArray.GetValue(indices);
            if (element is not null)
            {
                clonedArray.SetValue(CloneValue(element, visited), indices);
            }

            var dimension = rank - 1;
            while (dimension >= 0)
            {
                indices[dimension]++;
                if (indices[dimension] <= upperBounds[dimension])
                {
                    break;
                }

                indices[dimension] = lowerBounds[dimension];
                dimension--;
            }

            if (dimension < 0)
            {
                break;
            }
        }
    }

    private static FieldInfo[] GetCloneableInstanceFields(Type type)
    {
        return CloneableFieldsCache.GetOrAdd(type, static t => ComputeCloneableInstanceFields(t, []));
    }

    private static FieldInfo[] ComputeCloneableInstanceFields(Type type, HashSet<Type> visiting)
    {
        if (IsNonClonedLeafType(type))
        {
            return [];
        }

        var fields = new List<FieldInfo>();
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            var declaredFields = current.GetFields(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);

            for (var i = 0; i < declaredFields.Length; i++)
            {
                var field = declaredFields[i];
                if (FieldMayContainMutableReference(field.FieldType, visiting))
                {
                    fields.Add(field);
                }
            }
        }

        return [.. fields];
    }

    private static bool FieldMayContainMutableReference(Type fieldType, HashSet<Type> visiting)
    {
        if (IsNonClonedLeafType(fieldType))
        {
            return false;
        }

        if (!fieldType.IsValueType)
        {
            return true;
        }

        if (!visiting.Add(fieldType))
        {
            return false;
        }

        try
        {
            return ComputeCloneableInstanceFields(fieldType, visiting).Length > 0;
        }
        finally
        {
            visiting.Remove(fieldType);
        }
    }

    private static bool IsNonClonedLeafType(Type type)
    {
        if (type.IsPrimitive || type.IsEnum || type.IsPointer)
        {
            return true;
        }

        if (type == typeof(string) ||
            type == typeof(decimal) ||
            type == typeof(DateTime) ||
            type == typeof(DateTimeOffset) ||
            type == typeof(TimeSpan) ||
            type == typeof(Guid) ||
            type == typeof(Uri) ||
            type == typeof(Version) ||
            type == typeof(IntPtr) ||
            type == typeof(UIntPtr))
        {
            return true;
        }

        return typeof(Delegate).IsAssignableFrom(type) ||
               typeof(Type).IsAssignableFrom(type) ||
               typeof(MemberInfo).IsAssignableFrom(type) ||
               typeof(Assembly).IsAssignableFrom(type) ||
               typeof(CultureInfo).IsAssignableFrom(type) ||
               typeof(CompareInfo).IsAssignableFrom(type) ||
               typeof(Encoding).IsAssignableFrom(type) ||
               typeof(StringComparer).IsAssignableFrom(type) ||
               typeof(WaitHandle).IsAssignableFrom(type) ||
               typeof(SafeHandle).IsAssignableFrom(type) ||
               typeof(CancellationTokenSource).IsAssignableFrom(type);
    }
}
