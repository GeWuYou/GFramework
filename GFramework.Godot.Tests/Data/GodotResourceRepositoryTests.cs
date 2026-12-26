// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Core.Abstractions.Bases;
using GFramework.Godot.Data;
using Godot;

namespace GFramework.Godot.Tests.Data;

/// <summary>
///     验证 <see cref="GodotResourceRepository{TKey, TResource}" /> 的纯托管仓储增删查与异常处理逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotResourceRepositoryTests
{
    /// <summary>
    ///     验证新仓储为空，且缺失键查询或删除抛出 <see cref="KeyNotFoundException" />。
    /// </summary>
    [Test]
    public void EmptyRepository_ShouldReportMissingKeys()
    {
        var repository = new GodotResourceRepository<string, StubResource>();

        Assert.Multiple(() =>
        {
            Assert.That(repository.GetAll(), Is.Empty);
            Assert.That(repository.Contains("missing"), Is.False);
            Assert.That(repository.TryGet("missing", out _), Is.False);
            Assert.That(() => repository.Get("missing"), Throws.TypeOf<KeyNotFoundException>());
            Assert.That(() => repository.Remove("missing"), Throws.TypeOf<KeyNotFoundException>());
        });
    }

    /// <summary>
    ///     验证资源的添加、读取、重复键拒绝、删除与清空流程。
    /// </summary>
    [Test]
    public void AddGetRemoveClear_ShouldManageStoredResources()
    {
        var repository = new GodotResourceRepository<string, StubResource>();
        var first = CreateStubResource("hero");
        var second = CreateStubResource("boss");

        repository.Add(first.Key, first);
        repository.Add(second.Key, second);

        Assert.Multiple(() =>
        {
            Assert.That(repository.Contains("hero"), Is.True);
            Assert.That(repository.Get("hero"), Is.SameAs(first));
            Assert.That(repository.TryGet("boss", out var found), Is.True);
            Assert.That(found, Is.SameAs(second));
            Assert.That(repository.GetAll(), Has.Count.EqualTo(2));
            Assert.That(() => repository.Add("hero", CreateStubResource("hero")), Throws.InvalidOperationException);
        });

        repository.Remove("hero");
        Assert.Multiple(() =>
        {
            Assert.That(repository.Contains("hero"), Is.False);
            Assert.That(repository.GetAll(), Has.Count.EqualTo(1));
        });

        repository.Clear();
        Assert.That(repository.GetAll(), Is.Empty);
    }

    /// <summary>
    ///     验证导出产物 <c>.remap</c> 后缀剥离与资源扩展名过滤逻辑。
    /// </summary>
    [Test]
    public void TryNormalizeResourceEntryName_ShouldStripRemapAndFilterUnsupportedEntries()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                GodotResourceRepository<string, StubResource>.TryNormalizeResourceEntryName("hero.tres", out var tres),
                Is.True);
            Assert.That(tres, Is.EqualTo("hero.tres"));

            Assert.That(
                GodotResourceRepository<string, StubResource>.TryNormalizeResourceEntryName("hero.tres.remap", out var tresRemap),
                Is.True);
            Assert.That(tresRemap, Is.EqualTo("hero.tres"));

            Assert.That(
                GodotResourceRepository<string, StubResource>.TryNormalizeResourceEntryName("boss.RES.REMAP", out var resRemap),
                Is.True);
            Assert.That(resRemap, Is.EqualTo("boss.RES"));

            Assert.That(
                GodotResourceRepository<string, StubResource>.TryNormalizeResourceEntryName("scene.tscn.remap", out _),
                Is.False);
            Assert.That(
                GodotResourceRepository<string, StubResource>.TryNormalizeResourceEntryName(".remap", out _),
                Is.False);
            Assert.That(
                GodotResourceRepository<string, StubResource>.TryNormalizeResourceEntryName("icon.png", out _),
                Is.False);
            Assert.That(
                GodotResourceRepository<string, StubResource>.TryNormalizeResourceEntryName("   ", out _),
                Is.False);
        });
    }

    /// <summary>
    ///     创建无需 Godot 原生引擎初始化的托管资源壳实例，并禁用终结器以避免原生对象析构崩溃。
    /// </summary>
    /// <param name="key">资源键。</param>
    /// <returns>托管测试资源实例。</returns>
    private static StubResource CreateStubResource(string key)
    {
        var resource = (StubResource)RuntimeHelpers.GetUninitializedObject(typeof(StubResource));
#pragma warning disable CA1816
        GC.SuppressFinalize(resource);
#pragma warning restore CA1816
        resource.Key = key;
        return resource;
    }

    /// <summary>
    ///     仅用于托管仓储测试的轻量资源类型。
    /// </summary>
    private sealed class StubResource : Resource, IHasKey<string>
    {
        /// <summary>
        ///     获取或设置资源键。
        /// </summary>
        public string Key { get; set; } = string.Empty;
    }
}
