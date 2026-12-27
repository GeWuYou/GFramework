---
title: "GFramework.Ecs.Arch.Abstractions API 参考"
description: "GeWuYou.GFramework.Ecs.Arch.Abstractions 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Ecs.Arch.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Ecs.Arch.Abstractions API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Ecs.Arch.Abstractions` |
| 程序集 | `GFramework.Ecs.Arch.Abstractions` |
| 目标框架 | `netstandard2.1` |
| 命名空间数 | 10 |
| 已记录类型数 | 55 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Ecs.Arch.Abstractions`](#ns-gframework-ecs-arch-abstractions) | 6 |
| [`System.Collections.Generic`](#ns-system-collections-generic) | 4 |
| [`System.Diagnostics`](#ns-system-diagnostics) | 2 |
| [`System.Diagnostics.CodeAnalysis`](#ns-system-diagnostics-codeanalysis) | 13 |
| [`System.Runtime.CompilerServices`](#ns-system-runtime-compilerservices) | 13 |
| [`System.Runtime.InteropServices`](#ns-system-runtime-interopservices) | 2 |
| [`System.Runtime.Versioning`](#ns-system-runtime-versioning) | 7 |
| [`System.Threading.Tasks`](#ns-system-threading-tasks) | 2 |
| [`System.Threading.Tasks.TaskToAsyncResult`](#ns-system-threading-tasks-tasktoasyncresult) | 1 |
| [`(Global)`](#ns-global) | 5 |

## `GFramework.Ecs.Arch.Abstractions` {#ns-gframework-ecs-arch-abstractions}

### `ArchOptions` {#type-gframework-ecs-arch-abstractions-archoptions}

Arch ECS 配置选项

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ChunkSizeInBytes` | 单个 Chunk 的基础字节大小；默认 `16384`（与 Arch 2.2.0 默认值一致）。 |
| 属性 | `EnableStatistics` | 是否启用宿主线程采集的帧和顶层系统统计；默认关闭 |
| 属性 | `EntityCapacity` | World 初始实体容量；默认 `64`（与 Arch 2.2.0 默认值一致）。 |
| 属性 | `MinimumEntitiesPerChunk` | 每个 Chunk 至少容纳的实体数量；默认 `100`（与 Arch 2.2.0 默认值一致）。 |
| 属性 | `Priority` | Architecture 中运行时的启动顺序；系统排序由 IPrioritized 决定 |
| 属性 | `WorldCapacity` | World 初始 archetype 容量。 |

### `ArchStatisticsSnapshot` {#type-gframework-ecs-arch-abstractions-archstatisticssnapshot}

An immutable copy of counters and the latest attempted frame, safe to publish to another thread.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchStatisticsSnapshot(int entityCount, long completedFrames, long failedFrames, TimeSpan lastFrameDuration, IEnumerable<ArchSystemStatistics> systems)` | An immutable copy of counters and the latest attempted frame, safe to publish to another thread. |
| 属性 | `CompletedFrames` | Frames that completed all three phases. |
| 属性 | `EntityCount` | Entity count observed when the snapshot was captured, or at stop after runtime shutdown. |
| 属性 | `FailedFrames` | Frames terminated by a callback exception. |
| 属性 | `LastFrameDuration` | Total wall-clock duration of the latest attempted frame. |
| 属性 | `SystemCount` | Number of systems registered directly with this runtime. |
| 属性 | `Systems` | A defensive read-only copy of the latest phase measurements. |

### `ArchSystemStatistics` {#type-gframework-ecs-arch-abstractions-archsystemstatistics}

Immutable measurements of one top-level system; Group timings include its children.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchSystemStatistics(int index, string systemType, TimeSpan? beforeUpdateDuration, TimeSpan? updateDuration, TimeSpan? afterUpdateDuration, ArchUpdatePhase? failedPhase)` | Immutable measurements of one top-level system; Group timings include its children. |
| 属性 | `AfterUpdateDuration` | Elapsed post-update time, including a failing callback, or null when skipped. |
| 属性 | `BeforeUpdateDuration` | Elapsed pre-update time, including a failing callback, or null when skipped. |
| 属性 | `Completed` | Whether all three phases completed successfully in the measured frame. |
| 属性 | `FailedPhase` | The failed phase, or null when this system has not failed. |
| 属性 | `Index` | The stable position in the ordered top-level system list. |
| 属性 | `SystemType` | The system type name; nested Group children are not separately instrumented. |
| 属性 | `UpdateDuration` | Elapsed update time, including a failing callback, or null when skipped. |

### `ArchUpdatePhase` {#type-gframework-ecs-arch-abstractions-archupdatephase}

The native system callback measured or reported as failed.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AfterUpdate` | The post-update callback. |
| 字段 | `BeforeUpdate` | The pre-update callback. |
| 字段 | `Update` | The main update callback. |

### `IArchRuntime` {#type-gframework-ecs-arch-abstractions-iarchruntime}

Drives one borrowed World and its ordered native systems on the owning host thread.

> The runtime owns business start/stop, not final resource disposal. A composition root owns the World and systems. Instances cannot restart after failure or stop; callers must join frame work before stopping.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GetStatistics()` | Copies the latest frame measurements; disabled statistics return null without reading a timer. 返回：An immutable snapshot, or null when statistics were not enabled at construction. |
| 方法 | `Initialize()` | Initializes once in stable priority order; failed attempts still participate in Stop. |
| 方法 | `Stop()` | Stops attempted systems in reverse order, aggregating errors without disposing dependencies. |
| 方法 | `Update(float deltaTime)` | Runs all BeforeUpdate, then all Update, then all AfterUpdate callbacks. |

### `IArchSystemAdapter<T>` {#type-gframework-ecs-arch-abstractions-iarchsystemadapter-1}

Arch 系统适配器接口 - 通过显式 World 依赖桥接 Arch.System.ISystem&lt;T&gt;

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Update(ref T t)` | 更新系统 |

## `System.Collections.Generic` {#ns-system-collections-generic}

### `PriorityQueue<T1, T2>.UnorderedItemsCollection` {#type-system-collections-generic-priorityqueue-2-unordereditemscollection}

Enumerates the contents of a `PriorityQueue<T1, T2>`, without any ordering guarantees.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GetEnumerator()` | Returns an enumerator that iterates through the `PriorityQueue<T1, T2>.UnorderedItems`. 返回：An `Enumerator` for the `PriorityQueue<T1, T2>.UnorderedItems`. |

### `PriorityQueue<T1, T2>.UnorderedItemsCollection.Enumerator` {#type-system-collections-generic-priorityqueue-2-unordereditemscollection-enumerator}

Enumerates the element and priority pairs of a `PriorityQueue<T1, T2>`, without any ordering guarantees.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Current` | Gets the element at the current position of the enumerator. |
| 方法 | `Dispose()` | Releases all resources used by the `Enumerator`. |
| 方法 | `MoveNext()` | Advances the enumerator to the next element of the `PriorityQueue<T1, T2>.UnorderedItems`. 返回：`true` if the enumerator was successfully advanced to the next element; `false` if the enumerator has passed the end of the collection. |

### `PriorityQueue<TElement, TPriority>` {#type-system-collections-generic-priorityqueue-2}

Represents a min priority queue.

> Implements an array-backed quaternary min-heap. Each element is enqueued with an associated priority that determines the dequeue order: elements with the lowest priority get dequeued first.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PriorityQueue()` | Initializes a new instance of the `PriorityQueue<T1, T2>` class. |
| 构造函数 | `PriorityQueue(IComparer<TPriority> comparer)` | Initializes a new instance of the `PriorityQueue<T1, T2>` class with the specified custom priority comparer. |
| 构造函数 | `PriorityQueue(IEnumerable<ValueTuple<TElement, TPriority>> items)` | Initializes a new instance of the `PriorityQueue<T1, T2>` class that is populated with the specified elements and priorities. |
| 构造函数 | `PriorityQueue(IEnumerable<ValueTuple<TElement, TPriority>> items, IComparer<TPriority> comparer)` | Initializes a new instance of the `PriorityQueue<T1, T2>` class that is populated with the specified elements and priorities, and with the specified custom priority comparer. |
| 构造函数 | `PriorityQueue(int initialCapacity)` | Initializes a new instance of the `PriorityQueue<T1, T2>` class with the specified initial capacity. |
| 构造函数 | `PriorityQueue(int initialCapacity, IComparer<TPriority> comparer)` | Initializes a new instance of the `PriorityQueue<T1, T2>` class with the specified initial capacity and custom priority comparer. |
| 属性 | `Comparer` | Gets the priority comparer used by the `PriorityQueue<T1, T2>`. |
| 属性 | `Count` | Gets the number of elements contained in the `PriorityQueue<T1, T2>`. |
| 属性 | `UnorderedItems` | Gets a collection that enumerates the elements of the queue in an unordered manner. |
| 方法 | `Clear()` | Removes all items from the `PriorityQueue<T1, T2>`. |
| 方法 | `Dequeue()` | Removes and returns the minimal element from the `PriorityQueue<T1, T2>`. 返回：The minimal element of the `PriorityQueue<T1, T2>`. |
| 方法 | `DequeueEnqueue(TElement element, TPriority priority)` | Removes the minimal element and then immediately adds the specified element with associated priority to the `PriorityQueue<T1, T2>`, 返回：The minimal element removed before performing the enqueue operation. |
| 方法 | `Enqueue(TElement element, TPriority priority)` | Adds the specified element with associated priority to the `PriorityQueue<T1, T2>`. |
| 方法 | `EnqueueDequeue(TElement element, TPriority priority)` | Adds the specified element with associated priority to the `PriorityQueue<T1, T2>`, and immediately removes the minimal element, returning the result. 返回：The minimal element removed after the enqueue operation. |
| 方法 | `EnqueueRange(IEnumerable<TElement> elements, TPriority priority)` | Enqueues a sequence of elements pairs to the `PriorityQueue<T1, T2>`, all associated with the specified priority. |
| 方法 | `EnqueueRange(IEnumerable<ValueTuple<TElement, TPriority>> items)` | Enqueues a sequence of element/priority pairs to the `PriorityQueue<T1, T2>`. |
| 方法 | `EnsureCapacity(int capacity)` | Ensures that the `PriorityQueue<T1, T2>` can hold up to `capacity` items without further expansion of its backing storage. 返回：The current capacity of the `PriorityQueue<T1, T2>`. |
| 方法 | `GetFirstChildIndex(int)` | Gets the index of the first child of an element. |
| 方法 | `GetParentIndex(int)` | Gets the index of an element's parent. |
| 方法 | `Grow(int)` | Grows the priority queue to match the specified min capacity. |
| 方法 | `Heapify()` | Converts an unordered list into a heap. |
| 方法 | `InitializeComparer(IComparer<TPriority>)` | Initializes the custom comparer to be used internally by the heap. |
| 方法 | `MoveDownCustomComparer(ValueTuple<TElement, TPriority>, int)` | Moves a node down in the tree to restore heap order. |
| 方法 | `MoveDownDefaultComparer(ValueTuple<TElement, TPriority>, int)` | Moves a node down in the tree to restore heap order. |
| 方法 | `MoveUpCustomComparer(ValueTuple<TElement, TPriority>, int)` | Moves a node up in the tree to restore heap order. |
| 方法 | `MoveUpDefaultComparer(ValueTuple<TElement, TPriority>, int)` | Moves a node up in the tree to restore heap order. |
| 方法 | `Peek()` | Returns the minimal element from the `PriorityQueue<T1, T2>` without removing it. 返回：The minimal element of the `PriorityQueue<T1, T2>`. |
| 方法 | `RemoveRootNode()` | Removes the node from the root of the heap |
| 方法 | `TrimExcess()` | Sets the capacity to the actual number of items in the `PriorityQueue<T1, T2>`, if that is less than 90 percent of current capacity. |
| 方法 | `TryDequeue(ref TElement element, ref TPriority priority)` | Removes the minimal element from the `PriorityQueue<T1, T2>`, and copies it to the `element` parameter, and its associated priority to the `priority` parameter. 返回：`true` if the element is successfully removed; `false` if the `PriorityQueue<T1, T2>` is empty. |
| 方法 | `TryPeek(ref TElement element, ref TPriority priority)` | Returns a value that indicates whether there is a minimal element in the `PriorityQueue<T1, T2>`, and if one is present, copies it to the `element` parameter, and its associated priority to the `priority` parameter. The element is not removed from the `PriorityQueue<T1, T2>`. 返回：`true` if there is a minimal element; `false` if the `PriorityQueue<T1, T2>` is empty. |
| 字段 | `_comparer` | Custom comparer used to order the heap. |
| 字段 | `_nodes` | Represents an implicit heap-ordered complete d-ary tree, stored as an array. |
| 字段 | `_size` | The number of nodes in the heap. |
| 字段 | `_unorderedItems` | Lazily-initialized collection used to expose the contents of the queue. |
| 字段 | `_version` | Version updated on mutation to help validate enumerators operate on a consistent state. |
| 字段 | `Arity` | Specifies the arity of the d-ary heap, which here is quaternary. It is assumed that this value is a power of 2. |
| 字段 | `Log2Arity` | The binary logarithm of `PriorityQueue<T1, T2>.Arity`. |

### `ReferenceEqualityComparer` {#type-system-collections-generic-referenceequalitycomparer}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Instance` | Gets the singleton `ReferenceEqualityComparer` instance. |
| 方法 | `Equals(object x, object y)` | Determines whether two object references refer to the same object instance. 返回：`true` if both `x` and `y` refer to the same object instance or if both are `null`; otherwise, `false`. |
| 方法 | `GetHashCode(object obj)` | Returns a hash code for the specified object. The returned hash code is based on the object identity, not on the contents of the object. 返回：A hash code for the identity of `obj`. |

## `System.Diagnostics` {#ns-system-diagnostics}

### `StackTraceHiddenAttribute` {#type-system-diagnostics-stacktracehiddenattribute}

Types and Methods attributed with StackTraceHidden will be omitted from the stack trace text shown in StackTrace.ToString() and Exception.StackTrace

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StackTraceHiddenAttribute()` | Initializes a new instance of the `StackTraceHiddenAttribute` class. |

### `UnreachableException` {#type-system-diagnostics-unreachableexception}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UnreachableException()` | Initializes a new instance of the `UnreachableException` class with the default error message. |
| 构造函数 | `UnreachableException(string message)` | Initializes a new instance of the `UnreachableException` class with a specified error message. |
| 构造函数 | `UnreachableException(string message, Exception innerException)` | Initializes a new instance of the `UnreachableException` class with a specified error message and a reference to the inner exception that is the cause of this exception. |

## `System.Diagnostics.CodeAnalysis` {#ns-system-diagnostics-codeanalysis}

### `DynamicallyAccessedMembersAttribute` {#type-system-diagnostics-codeanalysis-dynamicallyaccessedmembersattribute}

Indicates that certain members on a specified `Type` are accessed dynamically, for example through `System.Reflection`.

> This allows tools to understand which members are being accessed during the execution of a program.
> This attribute is valid on members whose type is `Type` or `string`.
> When this attribute is applied to a location of type `string`, the assumption is that the string represents a fully qualified type name.
> When this attribute is applied to a class, interface, or struct, the members specified can be accessed dynamically on `Type` instances returned from calling `object.GetType()` on instances of that class, interface, or struct.
> If the attribute is applied to a method it's treated as a special case and it implies the attribute should be applied to the "this" parameter of the method. As such the attribute should only be used on instance methods of types assignable to System.Type (or string, but no methods will use it there).

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DynamicallyAccessedMembersAttribute(DynamicallyAccessedMemberTypes memberTypes)` | Initializes a new instance of the `DynamicallyAccessedMembersAttribute` class with the specified member types. |
| 属性 | `MemberTypes` | Gets the `DynamicallyAccessedMemberTypes` which specifies the type of members dynamically accessed. |

### `DynamicallyAccessedMemberTypes` {#type-system-diagnostics-codeanalysis-dynamicallyaccessedmembertypes}

Specifies the types of members that are dynamically accessed.

This enumeration has a `FlagsAttribute` attribute that allows a bitwise combination of its member values.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `All` | Specifies all members. |
| 字段 | `Interfaces` | Specifies all interfaces implemented by the type. |
| 字段 | `None` | Specifies no members. |
| 字段 | `NonPublicConstructors` | Specifies all non-public constructors. |
| 字段 | `NonPublicEvents` | Specifies all non-public events. |
| 字段 | `NonPublicFields` | Specifies all non-public fields. |
| 字段 | `NonPublicMethods` | Specifies all non-public methods. |
| 字段 | `NonPublicNestedTypes` | Specifies all non-public nested types. |
| 字段 | `NonPublicProperties` | Specifies all non-public properties. |
| 字段 | `PublicConstructors` | Specifies all public constructors. |
| 字段 | `PublicEvents` | Specifies all public events. |
| 字段 | `PublicFields` | Specifies all public fields. |
| 字段 | `PublicMethods` | Specifies all public methods. |
| 字段 | `PublicNestedTypes` | Specifies all public nested types. |
| 字段 | `PublicParameterlessConstructor` | Specifies the default, parameterless public constructor. |
| 字段 | `PublicProperties` | Specifies all public properties. |

### `DynamicDependencyAttribute` {#type-system-diagnostics-codeanalysis-dynamicdependencyattribute}

States a dependency that one member has on another.

> This can be used to inform tooling of a dependency that is otherwise not evident purely from metadata and IL, for example a member relied on via reflection.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DynamicDependencyAttribute(DynamicallyAccessedMemberTypes memberTypes, string typeName, string assemblyName)` | Initializes a new instance of the `DynamicDependencyAttribute` class with the specified types of members on a type in an assembly. |
| 构造函数 | `DynamicDependencyAttribute(DynamicallyAccessedMemberTypes memberTypes, Type type)` | Initializes a new instance of the `DynamicDependencyAttribute` class with the specified types of members on a `Type`. |
| 构造函数 | `DynamicDependencyAttribute(string memberSignature)` | Initializes a new instance of the `DynamicDependencyAttribute` class with the specified signature of a member on the same type as the consumer. |
| 构造函数 | `DynamicDependencyAttribute(string memberSignature, string typeName, string assemblyName)` | Initializes a new instance of the `DynamicDependencyAttribute` class with the specified signature of a member on a type in an assembly. |
| 构造函数 | `DynamicDependencyAttribute(string memberSignature, Type type)` | Initializes a new instance of the `DynamicDependencyAttribute` class with the specified signature of a member on a `Type`. |
| 属性 | `AssemblyName` | Gets the assembly name of the specified type. |
| 属性 | `Condition` | Gets or sets the condition in which the dependency is applicable, e.g. "DEBUG". |
| 属性 | `MemberSignature` | Gets the signature of the member depended on. |
| 属性 | `MemberTypes` | Gets the `DynamicallyAccessedMemberTypes` which specifies the type of members depended on. |
| 属性 | `Type` | Gets the `Type` containing the specified member. |
| 属性 | `TypeName` | Gets the full name of the type containing the specified member. |

### `ExperimentalAttribute` {#type-system-diagnostics-codeanalysis-experimentalattribute}

Indicates that an API is experimental and it may change in the future.

> This attribute allows call sites to be flagged with a diagnostic that indicates that an experimental feature is used. Authors can use this attribute to ship preview features in their assemblies.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ExperimentalAttribute(string diagnosticId)` | Initializes a new instance of the `ExperimentalAttribute` class, specifying the ID that the compiler will use when reporting a use of the API the attribute applies to. |
| 属性 | `DiagnosticId` | Gets the ID that the compiler will use when reporting a use of the API the attribute applies to. |
| 属性 | `UrlFormat` | Gets or sets the URL for corresponding documentation. The API accepts a format string instead of an actual URL, creating a generic URL that includes the diagnostic ID. |

### `MemberNotNullAttribute` {#type-system-diagnostics-codeanalysis-membernotnullattribute}

Specifies that the method or property will ensure that the listed field and property members have not-null values.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MemberNotNullAttribute(string member)` | Initializes the attribute with a field or property member. |
| 构造函数 | `MemberNotNullAttribute(string[] members)` | Initializes the attribute with the list of field and property members. |
| 属性 | `Members` | Gets field or property member names. |

### `MemberNotNullWhenAttribute` {#type-system-diagnostics-codeanalysis-membernotnullwhenattribute}

Specifies that the method or property will ensure that the listed field and property members have not-null values when returning with the specified return value condition.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MemberNotNullWhenAttribute(bool returnValue, string member)` | Initializes the attribute with the specified return value condition and a field or property member. |
| 构造函数 | `MemberNotNullWhenAttribute(bool returnValue, string[] members)` | Initializes the attribute with the specified return value condition and list of field and property members. |
| 属性 | `Members` | Gets field or property member names. |
| 属性 | `ReturnValue` | Gets the return value condition. |

### `RequiresAssemblyFilesAttribute` {#type-system-diagnostics-codeanalysis-requiresassemblyfilesattribute}

Indicates that the specified member requires assembly files to be on disk.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RequiresAssemblyFilesAttribute()` | Initializes a new instance of the `global::System.RequiresAssemblyFilesAttribute` class. |
| 构造函数 | `RequiresAssemblyFilesAttribute(string message)` | Initializes a new instance of the `global::System.RequiresAssemblyFilesAttribute` class. |
| 属性 | `Message` | Gets an optional message that contains information about the need for assembly files to be on disk. |
| 属性 | `Url` | Gets or sets an optional URL that contains more information about the member, why it requires assembly files to be on disk, and what options a consumer has to deal with it. |

### `RequiresDynamicCodeAttribute` {#type-system-diagnostics-codeanalysis-requiresdynamiccodeattribute}

Indicates that the specified method requires the ability to generate new code at runtime, for example through `System.Reflection`.

> This allows tools to understand which methods are unsafe to call when compiling ahead of time.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RequiresDynamicCodeAttribute(string message)` | Initializes a new instance of the `RequiresDynamicCodeAttribute` class with the specified message. |
| 属性 | `Message` | Gets a message that contains information about the usage of dynamic code. |
| 属性 | `Url` | Gets or sets an optional URL that contains more information about the method, why it requires dynamic code, and what options a consumer has to deal with it. |

### `RequiresUnreferencedCodeAttribute` {#type-system-diagnostics-codeanalysis-requiresunreferencedcodeattribute}

Indicates that the specified method requires dynamic access to code that is not referenced statically, for example through `System.Reflection`.

> This allows tools to understand which methods are unsafe to call when removing unreferenced code from an application.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RequiresUnreferencedCodeAttribute(string message)` | Initializes a new instance of the `RequiresUnreferencedCodeAttribute` class with the specified message. |
| 属性 | `Message` | Gets a message that contains information about the usage of unreferenced code. |
| 属性 | `Url` | Gets or sets an optional URL that contains more information about the method, why it requires unreferenced code, and what options a consumer has to deal with it. |

### `SetsRequiredMembersAttribute` {#type-system-diagnostics-codeanalysis-setsrequiredmembersattribute}

Specifies that this constructor sets all required members for the current type, and callers do not need to set any required members themselves.

### `StringSyntaxAttribute` {#type-system-diagnostics-codeanalysis-stringsyntaxattribute}

Specifies the syntax used in a string.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StringSyntaxAttribute(string syntax)` | Initializes the `StringSyntaxAttribute` with the identifier of the syntax used. |
| 构造函数 | `StringSyntaxAttribute(string syntax, object[] arguments)` | Initializes the `StringSyntaxAttribute` with the identifier of the syntax used. |
| 属性 | `Arguments` | Optional arguments associated with the specific syntax employed. |
| 属性 | `Syntax` | Gets the identifier of the syntax used. |
| 字段 | `CompositeFormat` | The syntax identifier for strings containing composite formats for string formatting. |
| 字段 | `CSharp` | The syntax identifier for strings containing C# code. |
| 字段 | `DateOnlyFormat` | The syntax identifier for strings containing date format specifiers. |
| 字段 | `DateTimeFormat` | The syntax identifier for strings containing date and time format specifiers. |
| 字段 | `EnumFormat` | The syntax identifier for strings containing `Enum` format specifiers. |
| 字段 | `FSharp` | The syntax identifier for strings containing F# code. |
| 字段 | `GuidFormat` | The syntax identifier for strings containing `Guid` format specifiers. |
| 字段 | `Json` | The syntax identifier for strings containing JavaScript Object Notation (JSON). |
| 字段 | `NumericFormat` | The syntax identifier for strings containing numeric format specifiers. |
| 字段 | `Regex` | The syntax identifier for strings containing regular expressions. |
| 字段 | `TimeOnlyFormat` | The syntax identifier for strings containing time format specifiers. |
| 字段 | `TimeSpanFormat` | The syntax identifier for strings containing `TimeSpan` format specifiers. |
| 字段 | `Uri` | The syntax identifier for strings containing URIs. |
| 字段 | `VisualBasic` | The syntax identifier for strings containing Visual Basic code. |
| 字段 | `Xml` | The syntax identifier for strings containing XML. |

### `UnconditionalSuppressMessageAttribute` {#type-system-diagnostics-codeanalysis-unconditionalsuppressmessageattribute}

Suppresses reporting of a specific rule violation, allowing multiple suppressions on a single code artifact.

> `UnconditionalSuppressMessageAttribute` is different than `SuppressMessageAttribute` in that it doesn't have a `ConditionalAttribute`. So it is always preserved in the compiled assembly.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UnconditionalSuppressMessageAttribute(string category, string checkId)` | Initializes a new instance of the `UnconditionalSuppressMessageAttribute` class, specifying the category of the tool and the identifier for an analysis rule. |
| 属性 | `Category` | Gets the category identifying the classification of the attribute. |
| 属性 | `CheckId` | Gets the identifier of the analysis tool rule to be suppressed. |
| 属性 | `Justification` | Gets or sets the justification for suppressing the code analysis message. |
| 属性 | `MessageId` | Gets or sets an optional argument expanding on exclusion criteria. |
| 属性 | `Scope` | Gets or sets the scope of the code that is relevant for the attribute. |
| 属性 | `Target` | Gets or sets a fully qualified path that represents the target of the attribute. |

### `UnscopedRefAttribute` {#type-system-diagnostics-codeanalysis-unscopedrefattribute}

Used to indicate a byref escapes and is not scoped.

> There are several cases where the C# compiler treats a `ref` as implicitly `scoped` - where the compiler does not allow the `ref` to escape the method.
> For example: `this` for `struct` instance methods.; `ref` parameters that refer to `ref` `struct` types.; `out` parameters.
> This attribute is used in those instances where the `ref` should be allowed to escape.
> Applying this attribute, in any form, has impact on consumers of the applicable API. It is necessary for API authors to understand the lifetime implications of applying this attribute and how it may impact their users.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UnscopedRefAttribute()` | Initializes a new instance of the `UnscopedRefAttribute` class. |

## `System.Runtime.CompilerServices` {#ns-system-runtime-compilerservices}

### `CallerArgumentExpressionAttribute` {#type-system-runtime-compilerservices-callerargumentexpressionattribute}

An attribute that allows parameters to receive the expression of other parameters.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CallerArgumentExpressionAttribute(string parameterName)` | Initializes a new instance of the `CallerArgumentExpressionAttribute` class. |
| 属性 | `ParameterName` | Gets the parameter name the expression is retrieved from. |

### `CollectionBuilderAttribute` {#type-system-runtime-compilerservices-collectionbuilderattribute}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CollectionBuilderAttribute(Type builderType, string methodName)` | Initialize the attribute to refer to the `methodName` method on the `builderType` type. |
| 属性 | `BuilderType` | Gets the type of the builder to use to construct the collection. |
| 属性 | `MethodName` | Gets the name of the method on the builder to use to construct the collection. |

### `CompilerFeatureRequiredAttribute` {#type-system-runtime-compilerservices-compilerfeaturerequiredattribute}

Indicates that compiler support for a particular feature is required for the location where this attribute is applied.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CompilerFeatureRequiredAttribute(string featureName)` | Creates a new instance of the `CompilerFeatureRequiredAttribute` type. |
| 属性 | `FeatureName` | The name of the compiler feature. |
| 属性 | `IsOptional` | If true, the compiler can choose to allow access to the location where this attribute is applied if it does not understand `CompilerFeatureRequiredAttribute.FeatureName`. |
| 字段 | `RefStructs` | The `CompilerFeatureRequiredAttribute.FeatureName` used for the ref structs C# feature. |
| 字段 | `RequiredMembers` | The `CompilerFeatureRequiredAttribute.FeatureName` used for the required members C# feature. |

### `DefaultInterpolatedStringHandler` {#type-system-runtime-compilerservices-defaultinterpolatedstringhandler}

Provides a handler used by the language compiler to process interpolated strings into `string` instances.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DefaultInterpolatedStringHandler(int literalLength, int formattedCount)` | Creates a handler used to translate an interpolated string into a `string`. |
| 构造函数 | `DefaultInterpolatedStringHandler(int literalLength, int formattedCount, IFormatProvider provider)` | Creates a handler used to translate an interpolated string into a `string`. |
| 构造函数 | `DefaultInterpolatedStringHandler(int literalLength, int formattedCount, IFormatProvider provider, Span<char> initialBuffer)` | Creates a handler used to translate an interpolated string into a `string`. |
| 属性 | `Text` | Gets a span of the characters appended to the handler. |
| 方法 | `AppendCustomFormatter<T>(T value, string format)` | Formats the value using the custom formatter from the provider. |
| 方法 | `AppendFormatted(object value, int alignment, string format)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted(ReadOnlySpan<char> value)` | Writes the specified character span to the handler. |
| 方法 | `AppendFormatted(ReadOnlySpan<char> value, int alignment, string format)` | Writes the specified string of chars to the handler. |
| 方法 | `AppendFormatted(string value)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted(string value, int alignment, string format)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted<T>(T value)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted<T>(T value, int alignment)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted<T>(T value, int format, string alignment)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted<T>(T value, string format)` | Writes the specified value to the handler. |
| 方法 | `AppendFormattedSlow(string value)` | Writes the specified value to the handler. |
| 方法 | `AppendLiteral(string value)` | Writes the specified string to the handler. |
| 方法 | `AppendOrInsertAlignmentIfNeeded(int startingPos, int alignment)` | Handles adding any padding required for aligning a formatted value in an interpolation expression. |
| 方法 | `Clear()` | Clears the handler. |
| 方法 | `EnsureCapacityForAdditionalChars(int)` | Ensures `DefaultInterpolatedStringHandler._chars` has the capacity to store `additionalChars` beyond `DefaultInterpolatedStringHandler._pos`. |
| 方法 | `GetDefaultLength(int literalLength, int formattedCount)` | Derives a default length with which to seed the handler. |
| 方法 | `Grow()` | Grows the size of `DefaultInterpolatedStringHandler._chars`. |
| 方法 | `Grow(int)` | Grows `DefaultInterpolatedStringHandler._chars` to have the capacity to store at least `additionalChars` beyond `DefaultInterpolatedStringHandler._pos`. |
| 方法 | `GrowCore(uint)` | Grow the size of `DefaultInterpolatedStringHandler._chars` to at least the specified `requiredMinCapacity`. |
| 方法 | `GrowThenCopySpan(ReadOnlySpan<char> value)` | Fallback for `DefaultInterpolatedStringHandler.AppendFormatted(ReadOnlySpan<char>)` for when not enough space exists in the current buffer. |
| 方法 | `GrowThenCopyString(string value)` | Fallback for fast path in `DefaultInterpolatedStringHandler.AppendLiteral(string)` when there's not enough space in the destination. |
| 方法 | `HasCustomFormatter(IFormatProvider)` | Gets whether the provider provides a custom formatter. |
| 方法 | `ToString()` | Gets the built `string`. 返回：The built string. |
| 方法 | `ToStringAndClear()` | Gets the built `string` and clears the handler. 返回：The built string. |
| 字段 | `_chars` | The span to write into. |
| 字段 | `_hasCustomFormatter` | Whether `DefaultInterpolatedStringHandler._provider` provides an ICustomFormatter. |
| 字段 | `_pos` | Position at which to write the next character. |
| 字段 | `_provider` | Optional provider to pass to IFormattable.ToString or ISpanFormattable.TryFormat calls. |
| 字段 | `GuessedLengthPerHole` | Expected average length of formatted data used for an individual interpolation expression result. |
| 字段 | `MinimumArrayPoolLength` | Minimum size array to rent from the pool. |

### `DisableRuntimeMarshallingAttribute` {#type-system-runtime-compilerservices-disableruntimemarshallingattribute}

Disables the built-in runtime managed/unmanaged marshalling subsystem for P/Invokes, Delegate types, and unmanaged function pointer invocations.

> The built-in marshalling subsystem has some behaviors that cannot be changed due to backward-compatibility requirements. This attribute allows disabling the built-in subsystem and instead uses the following rules for P/Invokes, Delegates, and unmanaged function pointer invocations:
> - All value types that do not contain reference type fields recursively (`unmanaged` in C#) are blittable - Value types that recursively have any fields that have `[StructLayout(LayoutKind.Auto)]` are disallowed from interop. - All reference types are disallowed from usage in interop scenarios. - SetLastError support in P/Invokes is disabled. - varargs support is disabled. - LCIDConversionAttribute support is disabled.

### `InterpolatedStringHandlerArgumentAttribute` {#type-system-runtime-compilerservices-interpolatedstringhandlerargumentattribute}

Indicates which arguments to a method involving an interpolated string handler should be passed to that handler.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InterpolatedStringHandlerArgumentAttribute(string argument)` | Initializes a new instance of the `InterpolatedStringHandlerArgumentAttribute` class. |
| 构造函数 | `InterpolatedStringHandlerArgumentAttribute(string[] arguments)` | Initializes a new instance of the `InterpolatedStringHandlerArgumentAttribute` class. |
| 属性 | `Arguments` | Gets the names of the arguments that should be passed to the handler. |

### `InterpolatedStringHandlerAttribute` {#type-system-runtime-compilerservices-interpolatedstringhandlerattribute}

Indicates the attributed type is to be used as an interpolated string handler.

### `IsClosedTypeAttribute` {#type-system-runtime-compilerservices-isclosedtypeattribute}

Reserved for use by a compiler for tracking metadata. This attribute should not be used by developers in source code.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `IsClosedTypeAttribute()` | Initializes the attribute. |
| 属性 | `DerivedTypes` | Gets or sets the derived types of the closed type. |

### `IsExternalInit` {#type-system-runtime-compilerservices-isexternalinit}

Reserved to be used by the compiler for tracking metadata. This class should not be used by developers in source code.

### `ModuleInitializerAttribute` {#type-system-runtime-compilerservices-moduleinitializerattribute}

Used to indicate to the compiler that a method should be called in its containing module's initializer.

> When one or more valid methods with this attribute are found in a compilation, the compiler will emit a module initializer which calls each of the attributed methods.
> Certain requirements are imposed on any method targeted with this attribute: - The method must be `static`. - The method must be an ordinary member method, as opposed to a property accessor, constructor, local function, etc. - The method must be parameterless. - The method must return `void`. - The method must not be generic or be contained in a generic type. - The method's effective accessibility must be `internal` or `public`.
> The specification for module initializers in the .NET runtime can be found here: https://github.com/dotnet/runtime/blob/main/docs/design/specs/Ecma-335-Augments.md#module-initializer

### `OverloadResolutionPriorityAttribute` {#type-system-runtime-compilerservices-overloadresolutionpriorityattribute}

Specifies the priority of a member in overload resolution. When unspecified, the default priority is 0.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `OverloadResolutionPriorityAttribute(int priority)` | Initializes a new instance of the `OverloadResolutionPriorityAttribute` class. |
| 属性 | `Priority` | The priority of the member. |

### `RequiredMemberAttribute` {#type-system-runtime-compilerservices-requiredmemberattribute}

Specifies that a type has required members or that a member is required.

### `SkipLocalsInitAttribute` {#type-system-runtime-compilerservices-skiplocalsinitattribute}

Used to indicate to the compiler that the `.locals init` flag should not be set in method headers.

## `System.Runtime.InteropServices` {#ns-system-runtime-interopservices}

### `SuppressGCTransitionAttribute` {#type-system-runtime-interopservices-suppressgctransitionattribute}

An attribute used to indicate a GC transition should be skipped when making an unmanaged function call.

> This attribute is ignored if applied to a method without the `DllImportAttribute`.
> Forgoing this transition can yield benefits when the cost of the transition is more than the execution time of the unmanaged function. However, avoiding this transition removes some of the guarantees the runtime provides through a normal P/Invoke. When exiting the managed runtime to enter an unmanaged function the GC must transition from Cooperative mode into Preemptive mode. Full details on these modes can be found at https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/clr-code-guide.md#2.1.8. Suppressing the GC transition is an advanced scenario and should not be done without fully understanding potential consequences.
> One of these consequences is an impact to Mixed-mode debugging (https://docs.microsoft.com/visualstudio/debugger/how-to-debug-in-mixed-mode). During Mixed-mode debugging, it is not possible to step into or set breakpoints in a P/Invoke that has been marked with this attribute. A workaround is to switch to native debugging and set a breakpoint in the native function. In general, usage of this attribute is not recommended if debugging the P/Invoke is important, for example stepping through the native code or diagnosing an exception thrown from the native code.
> The runtime may load the native library for method marked with this attribute in advance before the method is called for the first time. Usage of this attribute is not recommended for platform neutral libraries with conditional platform specific code.
> The P/Invoke method that this attribute is applied to must have all of the following properties: * Native function always executes for a trivial amount of time (less than 1 microsecond). * Native function does not perform a blocking syscall (e.g. any type of I/O). * Native function does not call back into the runtime (e.g. Reverse P/Invoke). * Native function does not throw exceptions. * Native function does not manipulate locks or other concurrency primitives.
> Consequences of invalid uses of this attribute: * GC starvation. * Immediate runtime termination. * Data corruption.

### `UnmanagedCallersOnlyAttribute` {#type-system-runtime-interopservices-unmanagedcallersonlyattribute}

Any method marked with `UnmanagedCallersOnlyAttribute` can be directly called from native code. The function token can be loaded to a local variable using the [address-of](https://docs.microsoft.com/dotnet/csharp/language-reference/operators/pointer-related-operators#address-of-operator-) operator in C# and passed as a callback to a native method.

> Methods marked with this attribute have the following restrictions: * Method must be marked "static". * Must not be called from managed code. * Must only have [blittable](https://docs.microsoft.com/dotnet/framework/interop/blittable-and-non-blittable-types) arguments.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `CallConvs` | Optional. If omitted, the runtime will use the default platform calling convention. |
| 字段 | `EntryPoint` | Optional. If omitted, no named export is emitted during compilation. |

## `System.Runtime.Versioning` {#ns-system-runtime-versioning}

### `ObsoletedOSPlatformAttribute` {#type-system-runtime-versioning-obsoletedosplatformattribute}

Marks APIs that were obsoleted in a given operating system version.

> Primarily used by OS bindings to indicate APIs that should not be used anymore.

### `RequiresPreviewFeaturesAttribute` {#type-system-runtime-versioning-requirespreviewfeaturesattribute}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RequiresPreviewFeaturesAttribute()` | Initializes a new instance of the `RequiresPreviewFeaturesAttribute` class. |
| 构造函数 | `RequiresPreviewFeaturesAttribute(string message)` | Initializes a new instance of the `RequiresPreviewFeaturesAttribute` class with the specified message. |
| 属性 | `Message` | Returns the optional message associated with this attribute instance. |
| 属性 | `Url` | Returns the optional URL associated with this attribute instance. |

### `SupportedOSPlatformAttribute` {#type-system-runtime-versioning-supportedosplatformattribute}

Records the operating system (and minimum version) that supports an API. Multiple attributes can be applied to indicate support on multiple operating systems.

> Callers can apply a `SupportedOSPlatformAttribute` or use guards to prevent calls to APIs on unsupported operating systems.
> A given platform should only be specified once.

### `SupportedOSPlatformGuardAttribute` {#type-system-runtime-versioning-supportedosplatformguardattribute}

Annotates a custom guard field, property or method with a supported platform name and optional version. Multiple attributes can be applied to indicate guard for multiple supported platforms.

> Callers can apply a `SupportedOSPlatformGuardAttribute` to a field, property or method and use that field, property or method in a conditional or assert statements in order to safely call platform specific APIs.
> The type of the field or property should be boolean, the method return type should be boolean in order to be used as platform guard.

### `TargetPlatformAttribute` {#type-system-runtime-versioning-targetplatformattribute}

Records the platform that the project targeted.

### `UnsupportedOSPlatformAttribute` {#type-system-runtime-versioning-unsupportedosplatformattribute}

Marks APIs that were removed in a given operating system version.

> Primarily used by OS bindings to indicate APIs that are only available in earlier versions.

### `UnsupportedOSPlatformGuardAttribute` {#type-system-runtime-versioning-unsupportedosplatformguardattribute}

Annotates the custom guard field, property or method with an unsupported platform name and optional version. Multiple attributes can be applied to indicate guard for multiple unsupported platforms.

> Callers can apply a `UnsupportedOSPlatformGuardAttribute` to a field, property or method and use that field, property or method in a conditional or assert statements as a guard to safely call APIs unsupported on those platforms.
> The type of the field or property should be boolean, the method return type should be boolean in order to be used as platform guard.

## `System.Threading.Tasks` {#ns-system-threading-tasks}

### `PolyfillExtensions` {#type-system-threading-tasks-polyfillextensions}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `get_CompletedTask()` | 继承自基类或接口文档。 |

### `TaskToAsyncResult` {#type-system-threading-tasks-tasktoasyncresult}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Begin(Task task, AsyncCallback callback, object state)` | Creates a new `IAsyncResult` from the specified `Task`, optionally invoking `callback` when the task has completed. 返回：An `IAsyncResult` to represent the task's asynchronous operation. This instance will also be passed to `callback` when it's invoked. |
| 方法 | `End(IAsyncResult asyncResult)` | Waits for the `Task` wrapped by the `IAsyncResult` returned by `TaskToAsyncResult.Begin(Task, AsyncCallback, object)` to complete. |
| 方法 | `End<T>(IAsyncResult asyncResult)` | Waits for the `Task<T>` wrapped by the `IAsyncResult` returned by `TaskToAsyncResult.Begin(Task, AsyncCallback, object)` to complete. 返回：The result of the `Task<T>` wrapped by the `IAsyncResult`. |
| 方法 | `Unwrap(IAsyncResult asyncResult)` | Extracts the underlying `Task` from an `IAsyncResult` created by `TaskToAsyncResult.Begin(Task, AsyncCallback, object)`. 返回：The `Task` wrapped by the `IAsyncResult`. |
| 方法 | `Unwrap<T>(IAsyncResult asyncResult)` | Extracts the underlying `Task<T>` from an `IAsyncResult` created by `TaskToAsyncResult.Begin(Task, AsyncCallback, object)`. 返回：The `Task<T>` wrapped by the `IAsyncResult`. |

## `System.Threading.Tasks.TaskToAsyncResult` {#ns-system-threading-tasks-tasktoasyncresult}

### `TaskAsyncResult` {#type-system-threading-tasks-tasktoasyncresult-taskasyncresult}

Provides a simple `IAsyncResult` that wraps a `Task`.

> We could use the Task as the IAsyncResult if the Task's AsyncState is the same as the object state, but that's very rare, in particular in a situation where someone cares about allocation, and always using TaskAsyncResult simplifies things and enables additional optimizations.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TaskAsyncResult(Task task, object state, AsyncCallback callback)` | Initializes the IAsyncResult with the Task to wrap and the associated object state. |
| 属性 | `AsyncState` | 继承自基类或接口文档。 |
| 属性 | `AsyncWaitHandle` | 继承自基类或接口文档。 |
| 属性 | `CompletedSynchronously` | 继承自基类或接口文档。 |
| 属性 | `IsCompleted` | 继承自基类或接口文档。 |
| 字段 | `_callback` | Callback to invoke when the wrapped task completes. |
| 字段 | `_task` | The wrapped Task. |

## `(Global)` {#ns-global}

### `Helpers` {#type-helpers}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `MaxAsync(IAsyncEnumerable<double> source, CancellationToken cancellationToken)` | Returns the maximum value in a sequence of values. 返回：The maximum value in the sequence. |
| 方法 | `MaxAsync(IAsyncEnumerable<double?> source, CancellationToken cancellationToken)` | Returns the maximum value in a sequence of nullable values. 返回：The maximum value in the sequence. |
| 方法 | `MaxAsync(IAsyncEnumerable<float?> source, CancellationToken cancellationToken)` | Returns the maximum value in a sequence of nullable values. 返回：The maximum value in the sequence. |
| 方法 | `MinAsync(IAsyncEnumerable<double> source, CancellationToken cancellationToken)` | Returns the minimum value in a sequence of values. 返回：The minimum value in the sequence. |
| 方法 | `MinAsync(IAsyncEnumerable<double?> source, CancellationToken cancellationToken)` | Returns the minimum value in a sequence of nullable values. 返回：The minimum value in the sequence. |
| 方法 | `MinAsync(IAsyncEnumerable<float?> source, CancellationToken cancellationToken)` | Returns the minimum value in a sequence of nullable values. 返回：The minimum value in the sequence. |

### `PolyfillExtensions` {#type-polyfillextensions}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `AddRange<T>(List<T> list, ReadOnlySpan<T> source)` | Adds the elements of the specified span to the end of the `List<T>`. |
| 方法 | `WaitAsync(Task task, CancellationToken cancellationToken)` | Gets a `Task` that will complete when the `task` completes or when the specified `cancellationToken` has cancellation requested. 返回：The `Task` representing the asynchronous wait. |
| 方法 | `WaitAsync(Task task, TimeSpan timeout)` | Gets a `Task` that will complete when the `task` completes or when the specified `cancellationToken` has cancellation requested. 返回：The `Task` representing the asynchronous wait. |
| 方法 | `WaitAsync(Task task, TimeSpan timeout, CancellationToken cancellationToken)` | Gets a `Task` that will complete when the `task` completes or when the specified `cancellationToken` has cancellation requested. 返回：The `Task` representing the asynchronous wait. |
| 方法 | `WaitAsync<TResult>(Task<TResult> task, CancellationToken cancellationToken)` | Gets a `Task<T>` that will complete when the `task` completes or when the specified `cancellationToken` has cancellation requested. 返回：The `Task<T>` representing the asynchronous wait. |

### `PolyfillExtensions_IntPtr` {#type-polyfillextensions-intptr}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Clamp(nint, nint, nint)` | 继承自基类或接口文档。 |

### `PolyfillExtensions_Task` {#type-polyfillextensions-task}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `WhenAll(ReadOnlySpan<Task>)` | 继承自基类或接口文档。 |
| 方法 | `WhenAll<T>(ReadOnlySpan<Task<TMethod>>)` | 继承自基类或接口文档。 |
| 方法 | `WhenAny(ReadOnlySpan<Task>)` | 继承自基类或接口文档。 |
| 方法 | `WhenAny<T>(ReadOnlySpan<Task<TMethod>>)` | 继承自基类或接口文档。 |
| 方法 | `WhenEach(IEnumerable<Task>)` | 继承自基类或接口文档。 |
| 方法 | `WhenEach<T>(IEnumerable<Task<TMethod>>)` | 继承自基类或接口文档。 |

### `PolyfillExtensions_UIntPtr` {#type-polyfillextensions-uintptr}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Clamp(nuint, nuint, nuint)` | 继承自基类或接口文档。 |
