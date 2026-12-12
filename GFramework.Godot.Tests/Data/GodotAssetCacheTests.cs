// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Data;

namespace GFramework.Godot.Tests.Data;

/// <summary>
///     验证 <see cref="GodotAssetCache" /> 的懒加载缓存、缺失负缓存、按类型隔离、
///     可重入变体工厂以及失效与清理语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotAssetCacheTests
{
    /// <summary>
    ///     验证命中资源仅加载一次、缺失资源负缓存避免重复探测、关闭负缓存时重新探测，且同路径不同类型互不冲突。
    /// </summary>
    [Test]
    public void TryGet_Should_CacheHitsCacheMissingAndIsolateByResourceType()
    {
        var textureStub = new StubAsset("tex-a");
        var backend = new FakeResourceLoaderBackend
        {
            Assets = { ["res://assets/unit.png"] = textureStub },
        };

        using var cache = new GodotAssetCache(backend, cacheMissing: true);

        Assert.Multiple(() =>
        {
            Assert.That(cache.TryGet<StubAsset>("res://assets/unit.png", out var first), Is.True);
            Assert.That(cache.TryGet<StubAsset>("res://assets/unit.png", out var second), Is.True);
            Assert.That(first, Is.SameAs(textureStub));
            Assert.That(second, Is.SameAs(textureStub));
            Assert.That(backend.LoadCalls, Is.EqualTo(1));

            // 同路径按不兼容类型请求不应命中已有条目或抛出转换异常。
            Assert.That(cache.TryGet<OtherStubAsset>("res://assets/unit.png", out var wrongType), Is.False);
            Assert.That(wrongType, Is.Null);

            // 缺失资源启用负缓存时只探测一次。
            Assert.That(cache.TryGet<StubAsset>("res://assets/missing.png", out _), Is.False);
            Assert.That(cache.TryGet<StubAsset>("res://assets/missing.png", out _), Is.False);
            Assert.That(backend.ExistsCallsFor("res://assets/missing.png"), Is.EqualTo(1));
        });

        using var nonNegativeCache = new GodotAssetCache(backend, cacheMissing: false);
        Assert.That(nonNegativeCache.TryGet<StubAsset>("res://assets/missing2.png", out _), Is.False);
        Assert.That(nonNegativeCache.TryGet<StubAsset>("res://assets/missing2.png", out _), Is.False);
        Assert.That(backend.ExistsCallsFor("res://assets/missing2.png"), Is.EqualTo(2));
    }

    /// <summary>
    ///     验证变体缓存支持在工厂内重入查询源资源、支持负缓存以及按路径/变体失效和整体清理。
    /// </summary>
    [Test]
    public void VariantCacheAndInvalidation_Should_SupportReentrantFactoryAndCleanup()
    {
        var backend = new FakeResourceLoaderBackend
        {
            Assets = { ["res://assets/unit.png"] = new StubAsset("source") },
        };
        using var cache = new GodotAssetCache(backend);
        var factoryCalls = 0;

        var foundFirst = cache.TryGetOrAddVariant(
            ("res://assets/unit.png", 0xFF00AAu),
            key =>
            {
                factoryCalls++;
                return cache.TryGet<StubAsset>(key.Item1, out var source)
                    ? new DerivedVariant($"{source.Name}:{key.Item2:X}")
                    : null;
            },
            out var variant1);
        var foundSecond = cache.TryGetOrAddVariant(
            ("res://assets/unit.png", 0xFF00AAu),
            _ =>
            {
                factoryCalls++;
                return new DerivedVariant("unexpected");
            },
            out var variant2);

        Assert.Multiple(() =>
        {
            Assert.That(foundFirst, Is.True);
            Assert.That(foundSecond, Is.True);
            Assert.That(variant1, Is.SameAs(variant2));
            Assert.That(variant1!.Tag, Is.EqualTo("source:FF00AA"));
            Assert.That(factoryCalls, Is.EqualTo(1));
            Assert.That(cache.CachedResourceCount, Is.EqualTo(1));
            Assert.That(cache.CachedVariantCount, Is.EqualTo(1));
        });

        Assert.That(cache.Invalidate("res://assets/unit.png"), Is.True);
        Assert.That(cache.InvalidateVariant<(string, uint), DerivedVariant>(("res://assets/unit.png", 0xFF00AAu)), Is.True);
        Assert.That(cache.CachedResourceCount, Is.Zero);
        Assert.That(cache.CachedVariantCount, Is.Zero);

        _ = cache.TryGet<StubAsset>("res://assets/unit.png", out _);
        cache.Clear();
        Assert.That(cache.CachedResourceCount, Is.Zero);
    }

    /// <summary>
    ///     验证在途变体工厂执行期间发生 <see cref="GodotAssetCache.Clear" /> 时，清理完成后不会将过期变体回填进缓存。
    /// </summary>
    [Test]
    public void Clear_DuringInFlightFactory_Should_NotRepopulateCache()
    {
        using var cache = new GodotAssetCache(new FakeResourceLoaderBackend());

        var staleFound = cache.TryGetOrAddVariant(
            "inflight-key",
            _ =>
            {
                cache.Clear();
                return new DerivedVariant("stale-result");
            },
            out var staleVariant);

        Assert.Multiple(() =>
        {
            Assert.That(staleFound, Is.True);
            Assert.That(staleVariant!.Tag, Is.EqualTo("stale-result"));
            Assert.That(cache.CachedVariantCount, Is.Zero);
        });
    }

    /// <summary>单键失效阻止旧工厂回填并保留其它键。</summary>
    [Test]
    public void Invalidate_DiscardsInFlightFactory()
    {
        using var cache = new GodotAssetCache(new FakeResourceLoaderBackend());
        cache.GetOrAddMetadata("keep", _ => 1);
        cache.GetOrAddMetadata("key", k =>
        {
            cache.GetOrAddMetadata(k, _ => 2);
            Assert.That(cache.InvalidateMetadata<string, int>(k), Is.True);
            return 3;
        });
        Assert.That(cache.GetOrAddMetadata("key", _ => 4), Is.EqualTo(4));
        Assert.That(cache.GetOrAddMetadata("keep", _ => 5), Is.EqualTo(1));
    }

    private sealed record StubAsset(string Name);

    private sealed record OtherStubAsset(int Value);

    private sealed record DerivedVariant(string Tag);

    private sealed class FakeResourceLoaderBackend : IGodotResourceLoaderBackend
    {
        private readonly Dictionary<string, int> _existsCounts = new(StringComparer.Ordinal);

        public Dictionary<string, object> Assets { get; } = new(StringComparer.Ordinal);

        public int LoadCalls
        {
            get;
            private set;
        }

        public int ExistsCallsFor(string path) => _existsCounts.GetValueOrDefault(path);

        public bool Exists(string resourcePath)
        {
            _existsCounts[resourcePath] = _existsCounts.GetValueOrDefault(resourcePath) + 1;
            return Assets.ContainsKey(resourcePath);
        }

        public object? Load(string resourcePath, Type resourceType)
        {
            LoadCalls++;
            return Assets.TryGetValue(resourcePath, out var value) && resourceType.IsInstanceOfType(value)
                ? value
                : null;
        }
    }
}
