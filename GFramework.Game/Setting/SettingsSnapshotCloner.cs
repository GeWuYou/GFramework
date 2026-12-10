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
///     而是基于 <see cref="object.MemberwiseClone" /> 递归克隆可变引用字段与集合，并对哈希集合（及其派生类型）重建哈希桶，
///     从而同时保留构造期只读字段、原始 <see cref="GFramework.Game.Abstractions.Data.IVersionedData.LastModified" /> 时间戳、
///     引用键查找能力与循环引用安全。
/// </remarks>
internal static class SettingsSnapshotCloner
{
    private static readonly Func<object, object> _memberwiseCloneInvoker =
        (Func<object, object>)Delegate.CreateDelegate(
            typeof(Func<object, object>),
            typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Object.MemberwiseClone could not be resolved."));

    private static readonly ConcurrentDictionary<Type, FieldInfo[]> _cloneableFieldsCache = new();
    private static readonly ConcurrentDictionary<(Type Type, Type StopType), FieldInfo[]> _derivedCloneableFieldsCache = new();
    private static readonly ConcurrentDictionary<Type, FieldInfo[]> _declaredInstanceFieldsCache = new();
    private static readonly ConcurrentDictionary<Type, Func<object, CloneContext, object>?> _hashedCollectionClonersCache = new();

    private static readonly MethodInfo _cloneDictionaryMethod =
        typeof(SettingsSnapshotCloner).GetMethod(nameof(CloneDictionary), BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("CloneDictionary method could not be resolved.");

    private static readonly MethodInfo _cloneHashSetMethod =
        typeof(SettingsSnapshotCloner).GetMethod(nameof(CloneHashSet), BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("CloneHashSet method could not be resolved.");

    private static readonly MethodInfo _cloneConcurrentDictionaryMethod =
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
        var context = new CloneContext();
        var root = (ISettingsData)CloneValue(source, context)!;
        // 待全图对象与比较器字段均完成替换后再统一重插哈希集合条目，避免循环比较器按未完成字段计算哈希值。
        context.CompleteDeferredInitializers();
        return root;
    }

    private static object? CloneValue(object? value, CloneContext context)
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

        // 除不可变叶子类型外，包含自定义装箱结构体在内的所有对象都创建独立副本并登记 visited，
        // 避免通过接口/object 持有的可变装箱结构体（即便仅含值类型或 string 字段）在快照后被实时修改污染。
        if (context.Visited.TryGetValue(value, out var existing))
        {
            return existing;
        }

        if (value is Array sourceArray)
        {
            return CloneArray(sourceArray, context);
        }

        if (TryCloneHashedCollection(value, type, context, out var clonedCollection))
        {
            return clonedCollection;
        }

        var fields = GetCloneableInstanceFields(type);
        // 先创建浅拷贝并登记到 visited，既保留所有只读字段和时间戳，又能安全断开循环引用。
        var clone = _memberwiseCloneInvoker(value);
        context.Visited[value] = clone;
        CloneFields(value, clone, fields, context);
        return clone;
    }

    private static void CloneFields(
        object source,
        object clone,
        FieldInfo[] fields,
        CloneContext context)
    {
        for (var i = 0; i < fields.Length; i++)
        {
            var field = fields[i];
            var fieldValue = field.GetValue(source);
            if (fieldValue is null)
            {
                continue;
            }

            var clonedFieldValue = CloneValue(fieldValue, context);
            if (!ReferenceEquals(clonedFieldValue, fieldValue))
            {
                field.SetValue(clone, clonedFieldValue);
            }
        }
    }

    private static bool TryCloneHashedCollection(
        object value,
        Type type,
        CloneContext context,
        out object? cloned)
    {
        var cloner = _hashedCollectionClonersCache.GetOrAdd(type, CreateHashedCollectionCloner);
        if (cloner is null)
        {
            cloned = null;
            return false;
        }

        cloned = cloner(value, context);
        return true;
    }

    private static Func<object, CloneContext, object>? CreateHashedCollectionCloner(Type type)
    {
        // 沿继承链查找基类哈希集合，使派生字典/集合同样走重建条目路径而非直接复制内部哈希桶。
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            if (!current.IsGenericType)
            {
                continue;
            }

            var definition = current.GetGenericTypeDefinition();
            MethodInfo? genericMethod;
            if (definition == typeof(Dictionary<,>))
            {
                genericMethod = _cloneDictionaryMethod;
            }
            else if (definition == typeof(HashSet<>))
            {
                genericMethod = _cloneHashSetMethod;
            }
            else if (definition == typeof(ConcurrentDictionary<,>))
            {
                genericMethod = _cloneConcurrentDictionaryMethod;
            }
            else
            {
                continue;
            }

            var closedMethod = genericMethod.MakeGenericMethod(current.GetGenericArguments());
            return (Func<object, CloneContext, object>)Delegate.CreateDelegate(
                typeof(Func<object, CloneContext, object>),
                closedMethod);
        }

        return null;
    }

    private static Dictionary<TKey, TValue> CloneDictionary<TKey, TValue>(
        object sourceObject,
        CloneContext context)
        where TKey : notnull
    {
        var source = (Dictionary<TKey, TValue>)sourceObject;
        var sourceType = source.GetType();
        var baseType = typeof(Dictionary<TKey, TValue>);
        Dictionary<TKey, TValue> cloned;

        if (sourceType == baseType)
        {
            if (IsNonClonedComparer(source.Comparer))
            {
                cloned = new Dictionary<TKey, TValue>(source.Count, source.Comparer);
                context.Visited[source] = cloned;
            }
            else
            {
                // 先登记 visited 再克隆自定义比较器，避免比较器回指当前字典造成循环递归。
                cloned = [];
                context.Visited[source] = cloned;
                var clonedComparer = CloneComparer(source.Comparer, context);
                var freshBase = new Dictionary<TKey, TValue>(source.Count, clonedComparer);
                CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            }
        }
        else
        {
            cloned = (Dictionary<TKey, TValue>)_memberwiseCloneInvoker(source);
            context.Visited[source] = cloned;
            var clonedComparer = CloneComparer(source.Comparer, context);
            var freshBase = new Dictionary<TKey, TValue>(source.Count, clonedComparer);
            CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            CloneFields(source, cloned, GetDerivedCloneableInstanceFields(sourceType, baseType), context);
        }

        EnqueueDeferredDictionaryEntries(source, cloned, context);
        return cloned;
    }

    private static void EnqueueDeferredDictionaryEntries<TKey, TValue>(
        Dictionary<TKey, TValue> source,
        Dictionary<TKey, TValue> cloned,
        CloneContext context)
        where TKey : notnull
    {
        if (source.Count == 0)
        {
            return;
        }

        var clonedEntries = new List<KeyValuePair<TKey, TValue>>(source.Count);
        foreach (var pair in source)
        {
            var clonedKey = (TKey)CloneValue(pair.Key, context)!;
            var clonedValue = (TValue)CloneValue(pair.Value, context)!;
            clonedEntries.Add(new KeyValuePair<TKey, TValue>(clonedKey, clonedValue));
        }

        context.EnqueueDeferredInitializer(() =>
        {
            for (var i = 0; i < clonedEntries.Count; i++)
            {
                var entry = clonedEntries[i];
                cloned[entry.Key] = entry.Value;
            }
        });
    }

    private static HashSet<T> CloneHashSet<T>(
        object sourceObject,
        CloneContext context)
    {
        var source = (HashSet<T>)sourceObject;
        var sourceType = source.GetType();
        var baseType = typeof(HashSet<T>);
        HashSet<T> cloned;

        if (sourceType == baseType)
        {
            if (IsNonClonedComparer(source.Comparer))
            {
                cloned = new HashSet<T>(source.Count, source.Comparer);
                context.Visited[source] = cloned;
            }
            else
            {
                cloned = [];
                context.Visited[source] = cloned;
                var clonedComparer = CloneComparer(source.Comparer, context);
                var freshBase = new HashSet<T>(source.Count, clonedComparer);
                CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            }
        }
        else
        {
            cloned = (HashSet<T>)_memberwiseCloneInvoker(source);
            context.Visited[source] = cloned;
            var clonedComparer = CloneComparer(source.Comparer, context);
            var freshBase = new HashSet<T>(source.Count, clonedComparer);
            CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            CloneFields(source, cloned, GetDerivedCloneableInstanceFields(sourceType, baseType), context);
        }

        EnqueueDeferredHashSetItems(source, cloned, context);
        return cloned;
    }

    private static void EnqueueDeferredHashSetItems<T>(
        HashSet<T> source,
        HashSet<T> cloned,
        CloneContext context)
    {
        if (source.Count == 0)
        {
            return;
        }

        var clonedItems = new List<T>(source.Count);
        foreach (var item in source)
        {
            clonedItems.Add((T)CloneValue(item, context)!);
        }

        context.EnqueueDeferredInitializer(() =>
        {
            for (var i = 0; i < clonedItems.Count; i++)
            {
                cloned.Add(clonedItems[i]);
            }
        });
    }

    private static ConcurrentDictionary<TKey, TValue> CloneConcurrentDictionary<TKey, TValue>(
        object sourceObject,
        CloneContext context)
        where TKey : notnull
    {
        var source = (ConcurrentDictionary<TKey, TValue>)sourceObject;
        var sourceType = source.GetType();
        var baseType = typeof(ConcurrentDictionary<TKey, TValue>);
        ConcurrentDictionary<TKey, TValue> cloned;

        // ConcurrentDictionary<TKey, TValue>.Comparer 在 .NET 8.0+ 均可用（与项目最低目标框架 net8.0 一致）。
        if (sourceType == baseType)
        {
            if (IsNonClonedComparer(source.Comparer))
            {
                cloned = new ConcurrentDictionary<TKey, TValue>(source.Comparer);
                context.Visited[source] = cloned;
            }
            else
            {
                cloned = new ConcurrentDictionary<TKey, TValue>();
                context.Visited[source] = cloned;
                var clonedComparer = CloneComparer(source.Comparer, context);
                var freshBase = new ConcurrentDictionary<TKey, TValue>(clonedComparer);
                CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            }
        }
        else
        {
            cloned = (ConcurrentDictionary<TKey, TValue>)_memberwiseCloneInvoker(source);
            context.Visited[source] = cloned;
            var clonedComparer = CloneComparer(source.Comparer, context);
            var freshBase = new ConcurrentDictionary<TKey, TValue>(clonedComparer);
            CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            CloneFields(source, cloned, GetDerivedCloneableInstanceFields(sourceType, baseType), context);
        }

        EnqueueDeferredConcurrentDictionaryEntries(source, cloned, context);
        return cloned;
    }

    private static void EnqueueDeferredConcurrentDictionaryEntries<TKey, TValue>(
        ConcurrentDictionary<TKey, TValue> source,
        ConcurrentDictionary<TKey, TValue> cloned,
        CloneContext context)
        where TKey : notnull
    {
        var clonedEntries = new List<KeyValuePair<TKey, TValue>>();
        foreach (var pair in source)
        {
            var clonedKey = (TKey)CloneValue(pair.Key, context)!;
            var clonedValue = (TValue)CloneValue(pair.Value, context)!;
            clonedEntries.Add(new KeyValuePair<TKey, TValue>(clonedKey, clonedValue));
        }

        if (clonedEntries.Count == 0)
        {
            return;
        }

        context.EnqueueDeferredInitializer(() =>
        {
            for (var i = 0; i < clonedEntries.Count; i++)
            {
                var entry = clonedEntries[i];
                cloned[entry.Key] = entry.Value;
            }
        });
    }

    private static IEqualityComparer<T>? CloneComparer<T>(
        IEqualityComparer<T>? comparer,
        CloneContext context)
    {
        if (comparer is null || IsNonClonedComparer(comparer))
        {
            return comparer;
        }

        return (IEqualityComparer<T>)CloneValue(comparer, context)!;
    }

    private static bool IsNonClonedComparer<T>(IEqualityComparer<T> comparer)
    {
        if (ReferenceEquals(comparer, EqualityComparer<T>.Default) ||
            ReferenceEquals(comparer, ReferenceEqualityComparer.Instance))
        {
            return true;
        }

        return IsNonClonedLeafType(comparer.GetType());
    }

    private static void CopyDeclaredInstanceFields(object source, object target, Type declaringType)
    {
        var declaredFields = _declaredInstanceFieldsCache.GetOrAdd(
            declaringType,
            static t => t.GetFields(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly));

        for (var i = 0; i < declaredFields.Length; i++)
        {
            var field = declaredFields[i];
            field.SetValue(target, field.GetValue(source));
        }
    }

    private static Array CloneArray(Array sourceArray, CloneContext context)
    {
        var clonedArray = (Array)sourceArray.Clone();
        context.Visited[sourceArray] = clonedArray;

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
                    clonedArray.SetValue(CloneValue(element, context), i);
                }
            }

            return clonedArray;
        }

        CloneMultiDimensionalArray(sourceArray, clonedArray, context);
        return clonedArray;
    }

    private static void CloneMultiDimensionalArray(
        Array sourceArray,
        Array clonedArray,
        CloneContext context)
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
                clonedArray.SetValue(CloneValue(element, context), indices);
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
        return _cloneableFieldsCache.GetOrAdd(
            type,
            static t => ComputeCloneableInstanceFields(t, typeof(object), []));
    }

    private static FieldInfo[] GetDerivedCloneableInstanceFields(Type type, Type stopType)
    {
        return _derivedCloneableFieldsCache.GetOrAdd(
            (type, stopType),
            static key => ComputeCloneableInstanceFields(key.Type, key.StopType, []));
    }

    private static FieldInfo[] ComputeCloneableInstanceFields(Type type, Type stopType, HashSet<Type> visiting)
    {
        if (IsNonClonedLeafType(type))
        {
            return [];
        }

        var fields = new List<FieldInfo>();
        for (var current = type; current is not null && current != stopType; current = current.BaseType)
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
            return ComputeCloneableInstanceFields(fieldType, typeof(object), visiting).Length > 0;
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

        return type == typeof(ReferenceEqualityComparer) ||
               typeof(Delegate).IsAssignableFrom(type) ||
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

    /// <summary>
    ///     维护单次深拷贝过程中的引用身份映射与延迟哈希集合条目重建队列。
    /// </summary>
    private sealed class CloneContext
    {
        private readonly List<Action> _deferredInitializers = [];

        /// <summary>
        ///     获取源对象到快照副本的引用身份映射表。
        /// </summary>
        public Dictionary<object, object> Visited { get; } = new(ReferenceEqualityComparer.Instance);

        /// <summary>
        ///     登记一个在全图对象与比较器字段均完成克隆后执行的延迟初始化动作。
        /// </summary>
        /// <param name="initializer">延迟执行的哈希集合填充回调。</param>
        public void EnqueueDeferredInitializer(Action initializer) => _deferredInitializers.Add(initializer);

        /// <summary>
        ///     按后序依赖顺序执行所有已登记的延迟哈希集合条目填充回调。
        /// </summary>
        public void CompleteDeferredInitializers()
        {
            for (var i = 0; i < _deferredInitializers.Count; i++)
            {
                _deferredInitializers[i]();
            }
        }
    }
}
