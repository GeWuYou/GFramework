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
        object? customComparer = null;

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
                customComparer = clonedComparer;
                var freshBase = new Dictionary<TKey, TValue>(source.Count, clonedComparer);
                CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            }
        }
        else
        {
            cloned = (Dictionary<TKey, TValue>)_memberwiseCloneInvoker(source);
            context.Visited[source] = cloned;
            var clonedComparer = CloneComparer(source.Comparer, context);
            if (!IsNonClonedComparer(source.Comparer))
            {
                customComparer = clonedComparer;
            }

            var freshBase = new Dictionary<TKey, TValue>(source.Count, clonedComparer);
            CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            CloneFields(source, cloned, GetDerivedCloneableInstanceFields(sourceType, baseType), context);
        }

        EnqueueDeferredDictionaryEntries(source, cloned, customComparer, context);
        return cloned;
    }

    private static void EnqueueDeferredDictionaryEntries<TKey, TValue>(
        Dictionary<TKey, TValue> source,
        Dictionary<TKey, TValue> cloned,
        object? customComparer,
        CloneContext context)
        where TKey : notnull
    {
        if (source.Count == 0)
        {
            return;
        }

        var clonedEntries = new List<KeyValuePair<TKey, TValue>>(source.Count);
        var dependencyRoots = new List<object>(source.Count + (customComparer is null ? 0 : 1));
        var transitiveValueRoots = new List<object>(source.Count);
        if (customComparer is not null)
        {
            dependencyRoots.Add(customComparer);
        }

        foreach (var pair in source)
        {
            var clonedKey = (TKey)CloneValue(pair.Key, context)!;
            var clonedValue = (TValue)CloneValue(pair.Value, context)!;
            clonedEntries.Add(new KeyValuePair<TKey, TValue>(clonedKey, clonedValue));
            if (clonedKey is not null)
            {
                dependencyRoots.Add(clonedKey);
            }

            if (clonedValue is not null)
            {
                transitiveValueRoots.Add(clonedValue);
            }
        }

        context.RegisterDeferredCollection(
            new DeferredCollectionNode(
                cloned,
                dependencyRoots,
                transitiveValueRoots,
                () => PopulateDictionary(cloned, clonedEntries),
                () => VerifyDictionary(cloned, clonedEntries)));
    }

    private static void PopulateDictionary<TKey, TValue>(
        Dictionary<TKey, TValue> cloned,
        List<KeyValuePair<TKey, TValue>> clonedEntries)
        where TKey : notnull
    {
        for (var i = 0; i < clonedEntries.Count; i++)
        {
            var entry = clonedEntries[i];
            if (!cloned.TryAdd(entry.Key, entry.Value))
            {
                throw new InvalidOperationException(
                    $"Failed to reconstruct snapshot dictionary '{typeof(Dictionary<TKey, TValue>).Name}' without key collisions.");
            }
        }
    }

    private static void VerifyDictionary<TKey, TValue>(
        Dictionary<TKey, TValue> cloned,
        List<KeyValuePair<TKey, TValue>> clonedEntries)
        where TKey : notnull
    {
        if (cloned.Count != clonedEntries.Count)
        {
            throw new InvalidOperationException(
                $"Snapshot dictionary '{typeof(Dictionary<TKey, TValue>).Name}' entry count mismatch after reconstruction.");
        }

        for (var i = 0; i < clonedEntries.Count; i++)
        {
            var entry = clonedEntries[i];
            if (!cloned.TryGetValue(entry.Key, out var storedValue) ||
                !AreClonedValuesSame(storedValue, entry.Value))
            {
                throw new InvalidOperationException(
                    $"Snapshot dictionary '{typeof(Dictionary<TKey, TValue>).Name}' failed key lookup verification after reconstruction.");
            }
        }
    }

    private static HashSet<T> CloneHashSet<T>(
        object sourceObject,
        CloneContext context)
    {
        var source = (HashSet<T>)sourceObject;
        var sourceType = source.GetType();
        var baseType = typeof(HashSet<T>);
        HashSet<T> cloned;
        object? customComparer = null;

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
                customComparer = clonedComparer;
                var freshBase = new HashSet<T>(source.Count, clonedComparer);
                CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            }
        }
        else
        {
            cloned = (HashSet<T>)_memberwiseCloneInvoker(source);
            context.Visited[source] = cloned;
            var clonedComparer = CloneComparer(source.Comparer, context);
            if (!IsNonClonedComparer(source.Comparer))
            {
                customComparer = clonedComparer;
            }

            var freshBase = new HashSet<T>(source.Count, clonedComparer);
            CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            CloneFields(source, cloned, GetDerivedCloneableInstanceFields(sourceType, baseType), context);
        }

        EnqueueDeferredHashSetItems(source, cloned, customComparer, context);
        return cloned;
    }

    private static void EnqueueDeferredHashSetItems<T>(
        HashSet<T> source,
        HashSet<T> cloned,
        object? customComparer,
        CloneContext context)
    {
        if (source.Count == 0)
        {
            return;
        }

        var clonedItems = new List<T>(source.Count);
        var dependencyRoots = new List<object>(source.Count + (customComparer is null ? 0 : 1));
        if (customComparer is not null)
        {
            dependencyRoots.Add(customComparer);
        }

        foreach (var item in source)
        {
            var clonedItem = (T)CloneValue(item, context)!;
            clonedItems.Add(clonedItem);
            if (clonedItem is not null)
            {
                dependencyRoots.Add(clonedItem);
            }
        }

        context.RegisterDeferredCollection(
            new DeferredCollectionNode(
                cloned,
                dependencyRoots,
                [],
                () => PopulateHashSet(cloned, clonedItems),
                () => VerifyHashSet(cloned, clonedItems)));
    }

    private static void PopulateHashSet<T>(HashSet<T> cloned, List<T> clonedItems)
    {
        for (var i = 0; i < clonedItems.Count; i++)
        {
            if (!cloned.Add(clonedItems[i]))
            {
                throw new InvalidOperationException(
                    $"Failed to reconstruct snapshot hash set '{typeof(HashSet<T>).Name}' without item collisions.");
            }
        }
    }

    private static void VerifyHashSet<T>(HashSet<T> cloned, List<T> clonedItems)
    {
        if (cloned.Count != clonedItems.Count)
        {
            throw new InvalidOperationException(
                $"Snapshot hash set '{typeof(HashSet<T>).Name}' item count mismatch after reconstruction.");
        }

        for (var i = 0; i < clonedItems.Count; i++)
        {
            if (!cloned.Contains(clonedItems[i]))
            {
                throw new InvalidOperationException(
                    $"Snapshot hash set '{typeof(HashSet<T>).Name}' failed item lookup verification after reconstruction.");
            }
        }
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
        object? customComparer = null;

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
                customComparer = clonedComparer;
                var freshBase = new ConcurrentDictionary<TKey, TValue>(clonedComparer);
                CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            }
        }
        else
        {
            cloned = (ConcurrentDictionary<TKey, TValue>)_memberwiseCloneInvoker(source);
            context.Visited[source] = cloned;
            var clonedComparer = CloneComparer(source.Comparer, context);
            if (!IsNonClonedComparer(source.Comparer))
            {
                customComparer = clonedComparer;
            }

            var freshBase = new ConcurrentDictionary<TKey, TValue>(clonedComparer);
            CopyDeclaredInstanceFields(freshBase, cloned, baseType);
            CloneFields(source, cloned, GetDerivedCloneableInstanceFields(sourceType, baseType), context);
        }

        EnqueueDeferredConcurrentDictionaryEntries(source, cloned, customComparer, context);
        return cloned;
    }

    private static void EnqueueDeferredConcurrentDictionaryEntries<TKey, TValue>(
        ConcurrentDictionary<TKey, TValue> source,
        ConcurrentDictionary<TKey, TValue> cloned,
        object? customComparer,
        CloneContext context)
        where TKey : notnull
    {
        var clonedEntries = new List<KeyValuePair<TKey, TValue>>();
        var dependencyRoots = new List<object>();
        var transitiveValueRoots = new List<object>();
        if (customComparer is not null)
        {
            dependencyRoots.Add(customComparer);
        }

        foreach (var pair in source)
        {
            var clonedKey = (TKey)CloneValue(pair.Key, context)!;
            var clonedValue = (TValue)CloneValue(pair.Value, context)!;
            clonedEntries.Add(new KeyValuePair<TKey, TValue>(clonedKey, clonedValue));
            if (clonedKey is not null)
            {
                dependencyRoots.Add(clonedKey);
            }

            if (clonedValue is not null)
            {
                transitiveValueRoots.Add(clonedValue);
            }
        }

        if (clonedEntries.Count == 0)
        {
            return;
        }

        context.RegisterDeferredCollection(
            new DeferredCollectionNode(
                cloned,
                dependencyRoots,
                transitiveValueRoots,
                () => PopulateConcurrentDictionary(cloned, clonedEntries),
                () => VerifyConcurrentDictionary(cloned, clonedEntries)));
    }

    private static void PopulateConcurrentDictionary<TKey, TValue>(
        ConcurrentDictionary<TKey, TValue> cloned,
        List<KeyValuePair<TKey, TValue>> clonedEntries)
        where TKey : notnull
    {
        for (var i = 0; i < clonedEntries.Count; i++)
        {
            var entry = clonedEntries[i];
            if (!cloned.TryAdd(entry.Key, entry.Value))
            {
                throw new InvalidOperationException(
                    $"Failed to reconstruct snapshot concurrent dictionary '{typeof(ConcurrentDictionary<TKey, TValue>).Name}' without key collisions.");
            }
        }
    }

    private static void VerifyConcurrentDictionary<TKey, TValue>(
        ConcurrentDictionary<TKey, TValue> cloned,
        List<KeyValuePair<TKey, TValue>> clonedEntries)
        where TKey : notnull
    {
        if (cloned.Count != clonedEntries.Count)
        {
            throw new InvalidOperationException(
                $"Snapshot concurrent dictionary '{typeof(ConcurrentDictionary<TKey, TValue>).Name}' entry count mismatch after reconstruction.");
        }

        for (var i = 0; i < clonedEntries.Count; i++)
        {
            var entry = clonedEntries[i];
            if (!cloned.TryGetValue(entry.Key, out var storedValue) ||
                !AreClonedValuesSame(storedValue, entry.Value))
            {
                throw new InvalidOperationException(
                    $"Snapshot concurrent dictionary '{typeof(ConcurrentDictionary<TKey, TValue>).Name}' failed key lookup verification after reconstruction.");
            }
        }
    }

    private static bool AreClonedValuesSame<TValue>(TValue left, TValue right) =>
        typeof(TValue).IsValueType
            ? EqualityComparer<TValue>.Default.Equals(left, right)
            : ReferenceEquals(left, right);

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
            var length = sourceArray.GetLength(0);
            if (length == 0)
            {
                return clonedArray;
            }

            var lower = sourceArray.GetLowerBound(0);
            // 按长度偏移遍历而非在最后一项后自增索引，避免非零下界数组在上界为 int.MaxValue 时发生整型溢出。
            for (var offset = 0; offset < length; offset++)
            {
                var index = lower + offset;
                var element = sourceArray.GetValue(index);
                if (element is not null)
                {
                    clonedArray.SetValue(CloneValue(element, context), index);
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
        var rank = sourceArray.Rank;
        var indices = new int[rank];
        var lowerBounds = new int[rank];
        var upperBounds = new int[rank];
        for (var d = 0; d < rank; d++)
        {
            if (sourceArray.GetLength(d) == 0)
            {
                return;
            }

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
                if (indices[dimension] < upperBounds[dimension])
                {
                    indices[dimension]++;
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

    private static void EnqueueArrayElements(Array array, Queue<object> queue)
    {
        var elementType = array.GetType().GetElementType();
        if (elementType is null || IsNonClonedLeafType(elementType))
        {
            return;
        }

        if (elementType.IsValueType && GetCloneableInstanceFields(elementType).Length == 0)
        {
            return;
        }

        if (array.Rank == 1)
        {
            var length = array.GetLength(0);
            var lower = array.GetLowerBound(0);
            for (var offset = 0; offset < length; offset++)
            {
                var element = array.GetValue(lower + offset);
                if (element is not null)
                {
                    queue.Enqueue(element);
                }
            }

            return;
        }

        EnqueueMultiDimensionalArrayElements(array, queue);
    }

    private static void EnqueueMultiDimensionalArrayElements(Array array, Queue<object> queue)
    {
        var rank = array.Rank;
        var indices = new int[rank];
        var lowerBounds = new int[rank];
        var upperBounds = new int[rank];
        for (var d = 0; d < rank; d++)
        {
            if (array.GetLength(d) == 0)
            {
                return;
            }

            lowerBounds[d] = array.GetLowerBound(d);
            upperBounds[d] = array.GetUpperBound(d);
            indices[d] = lowerBounds[d];
        }

        while (true)
        {
            var element = array.GetValue(indices);
            if (element is not null)
            {
                queue.Enqueue(element);
            }

            var dimension = rank - 1;
            while (dimension >= 0)
            {
                if (indices[dimension] < upperBounds[dimension])
                {
                    indices[dimension]++;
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
               IsBuiltInImmutableStringComparer(type) ||
               typeof(Delegate).IsAssignableFrom(type) ||
               typeof(Type).IsAssignableFrom(type) ||
               typeof(MemberInfo).IsAssignableFrom(type) ||
               typeof(Assembly).IsAssignableFrom(type) ||
               typeof(CultureInfo).IsAssignableFrom(type) ||
               typeof(CompareInfo).IsAssignableFrom(type) ||
               typeof(Encoding).IsAssignableFrom(type) ||
               typeof(WaitHandle).IsAssignableFrom(type) ||
               typeof(SafeHandle).IsAssignableFrom(type) ||
               typeof(CancellationTokenSource).IsAssignableFrom(type);
    }

    private static bool IsBuiltInImmutableStringComparer(Type type) =>
        type.IsSealed &&
        type.Assembly == typeof(StringComparer).Assembly &&
        typeof(StringComparer).IsAssignableFrom(type);

    /// <summary>
    ///     表示单个待延迟重建条目的哈希集合节点及其依赖根与一致性校验回调。
    /// </summary>
    /// <param name="collection">已创建空白副本的哈希集合实例。</param>
    /// <param name="dependencyRoots">比较器与键（或元素）构成的依赖遍历根集合。</param>
    /// <param name="transitiveValueRoots">仅在被其他节点依赖遍历经过时展开的值集合。</param>
    /// <param name="populate">填充克隆条目的回调。</param>
    /// <param name="verify">所有节点填充完成后执行的条目数量与查找一致性校验回调。</param>
    private sealed class DeferredCollectionNode(
        object collection,
        List<object> dependencyRoots,
        List<object> transitiveValueRoots,
        Action populate,
        Action verify)
    {
        /// <summary>获取关联的快照哈希集合实例。</summary>
        public object Collection { get; } = collection;

        /// <summary>获取比较器与键（或元素）依赖根列表。</summary>
        public List<object> DependencyRoots { get; } = dependencyRoots;

        /// <summary>获取供其他节点传递依赖遍历使用的字典值列表。</summary>
        public List<object> TransitiveValueRoots { get; } = transitiveValueRoots;

        /// <summary>获取填充克隆条目的回调。</summary>
        public Action Populate { get; } = populate;

        /// <summary>获取全图填充完成后的查找一致性校验回调。</summary>
        public Action Verify { get; } = verify;
    }

    /// <summary>
    ///     维护单次深拷贝过程中的引用身份映射与基于依赖拓扑序的延迟哈希集合重建队列。
    /// </summary>
    private sealed class CloneContext
    {
        private readonly List<DeferredCollectionNode> _deferredNodes = [];
        private readonly Dictionary<object, int> _deferredNodeIndexByCollection = new(ReferenceEqualityComparer.Instance);

        /// <summary>
        ///     获取源对象到快照副本的引用身份映射表。
        /// </summary>
        public Dictionary<object, object> Visited { get; } = new(ReferenceEqualityComparer.Instance);

        /// <summary>
        ///     登记一个待在全图字段克隆完成后按依赖顺序重建条目的哈希集合节点。
        /// </summary>
        /// <param name="node">待延迟重建的哈希集合节点。</param>
        public void RegisterDeferredCollection(DeferredCollectionNode node)
        {
            _deferredNodeIndexByCollection[node.Collection] = _deferredNodes.Count;
            _deferredNodes.Add(node);
        }

        /// <summary>
        ///     按比较器与键的集合内容依赖拓扑顺序填充所有延迟哈希集合，并在全部填充完成后校验键等价与查找一致性。
        /// </summary>
        public void CompleteDeferredInitializers()
        {
            if (_deferredNodes.Count == 0)
            {
                return;
            }

            BuildDependencyGraph(out var dependents, out var inDegrees);
            ExecuteInDependencyOrder(dependents, inDegrees);

            for (var i = 0; i < _deferredNodes.Count; i++)
            {
                _deferredNodes[i].Verify();
            }
        }

        private void BuildDependencyGraph(out List<int>[] dependents, out int[] inDegrees)
        {
            var count = _deferredNodes.Count;
            dependents = new List<int>[count];
            inDegrees = new int[count];
            for (var i = 0; i < count; i++)
            {
                dependents[i] = [];
            }

            for (var nodeIndex = 0; nodeIndex < count; nodeIndex++)
            {
                var dependencies = CollectDependencies(nodeIndex);
                foreach (var dependencyIndex in dependencies)
                {
                    dependents[dependencyIndex].Add(nodeIndex);
                    inDegrees[nodeIndex]++;
                }
            }
        }

        private HashSet<int> CollectDependencies(int nodeIndex)
        {
            var node = _deferredNodes[nodeIndex];
            var dependencies = new HashSet<int>();
            if (node.DependencyRoots.Count == 0)
            {
                return dependencies;
            }

            var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
            var queue = new Queue<object>(node.DependencyRoots.Count);
            for (var i = 0; i < node.DependencyRoots.Count; i++)
            {
                queue.Enqueue(node.DependencyRoots[i]);
            }

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (!visited.Add(current))
                {
                    continue;
                }

                EnqueueDependencyChildren(current, nodeIndex, dependencies, queue);
            }

            return dependencies;
        }

        private void EnqueueDependencyChildren(
            object current,
            int targetNodeIndex,
            HashSet<int> dependencies,
            Queue<object> queue)
        {
            if (_deferredNodeIndexByCollection.TryGetValue(current, out var dependencyIndex))
            {
                if (dependencyIndex != targetNodeIndex)
                {
                    dependencies.Add(dependencyIndex);
                    var dependencyNode = _deferredNodes[dependencyIndex];
                    EnqueueObjectList(dependencyNode.DependencyRoots, queue);
                    EnqueueObjectList(dependencyNode.TransitiveValueRoots, queue);
                }
            }

            var currentType = current.GetType();
            if (IsNonClonedLeafType(currentType))
            {
                return;
            }

            if (current is Array array)
            {
                EnqueueArrayElements(array, queue);
                return;
            }

            var fields = GetCloneableInstanceFields(currentType);
            for (var i = 0; i < fields.Length; i++)
            {
                var fieldValue = fields[i].GetValue(current);
                if (fieldValue is not null)
                {
                    queue.Enqueue(fieldValue);
                }
            }
        }

        private static void EnqueueObjectList(List<object> items, Queue<object> queue)
        {
            for (var i = 0; i < items.Count; i++)
            {
                queue.Enqueue(items[i]);
            }
        }

        private void ExecuteInDependencyOrder(List<int>[] dependents, int[] inDegrees)
        {
            var count = _deferredNodes.Count;
            var executed = new bool[count];
            var ready = new PriorityQueue<int, int>();
            for (var i = 0; i < count; i++)
            {
                if (inDegrees[i] == 0)
                {
                    ready.Enqueue(i, i);
                }
            }

            var executedCount = 0;
            while (executedCount < count)
            {
                if (ready.Count == 0)
                {
                    var nextCycleNode = SelectNextCycleBreaker(executed, inDegrees);
                    ready.Enqueue(nextCycleNode, nextCycleNode);
                }

                while (ready.Count > 0)
                {
                    var currentIndex = ready.Dequeue();
                    if (executed[currentIndex])
                    {
                        continue;
                    }

                    executed[currentIndex] = true;
                    executedCount++;
                    _deferredNodes[currentIndex].Populate();

                    var currentDependents = dependents[currentIndex];
                    for (var i = 0; i < currentDependents.Count; i++)
                    {
                        var dependentIndex = currentDependents[i];
                        if (executed[dependentIndex])
                        {
                            continue;
                        }

                        inDegrees[dependentIndex]--;
                        if (inDegrees[dependentIndex] == 0)
                        {
                            ready.Enqueue(dependentIndex, dependentIndex);
                        }
                    }
                }
            }
        }

        private static int SelectNextCycleBreaker(bool[] executed, int[] inDegrees)
        {
            var bestIndex = -1;
            var bestDegree = int.MaxValue;
            for (var i = 0; i < executed.Length; i++)
            {
                if (executed[i])
                {
                    continue;
                }

                if (inDegrees[i] < bestDegree)
                {
                    bestDegree = inDegrees[i];
                    bestIndex = i;
                }
            }

            return bestIndex;
        }
    }
}
