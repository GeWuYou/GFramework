// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using GFramework.Cqrs.Internal;
using NUnit.Framework;

namespace GFramework.Cqrs.Tests.Cqrs;

/// <summary>
///     验证 <see cref="WeakTypePairCache{TValue}" /> 对嵌套在非可回收泛型类型中的可回收程序集实参不会形成强引用钉死。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class WeakTypePairCacheCollectibilityTests
{
    /// <summary>
    ///     验证外层类型为非可回收泛型（如 <see cref="List{T}" />）而泛型实参来自可回收程序集时，缓存不阻止 ALC 回收。
    /// </summary>
    [Test]
    public void GetOrAdd_WithGenericOverCollectibleType_ShouldNotPinCollectibleAssembly()
    {
        var cache = new WeakTypePairCache<object>();
        var weakAssembly = PopulateWithGenericOverCollectibleType(cache);

        for (var i = 0; i < 10 && weakAssembly.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        Assert.That(weakAssembly.IsAlive, Is.False);
        GC.KeepAlive(cache);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference PopulateWithGenericOverCollectibleType(WeakTypePairCache<object> cache)
    {
        var dynamicAssembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("WeakTypePairCacheCollectibleProbe"),
            AssemblyBuilderAccess.RunAndCollect);
        var module = dynamicAssembly.DefineDynamicModule("WeakTypePairCacheCollectibleProbe");
        var payloadType = module.DefineType(
            "CollectiblePlugin.PayloadDto",
            TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class).CreateType()!;

        var wrappedType = typeof(List<>).MakeGenericType(payloadType);
        Assert.That(wrappedType.Assembly.IsCollectible, Is.False);
        Assert.That(payloadType.Assembly.IsCollectible, Is.True);

        _ = cache.GetOrAdd(typeof(string), wrappedType, static (_, _) => new object());
        _ = cache.GetOrAdd(wrappedType, typeof(int), static (_, _) => new object());

        return new WeakReference(payloadType.Assembly);
    }
}
