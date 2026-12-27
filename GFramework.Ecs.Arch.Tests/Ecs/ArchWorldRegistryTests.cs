// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Arch.Core;
using GFramework.Ecs.Arch.Abstractions;

namespace GFramework.Ecs.Arch.Tests.Ecs;

/// <summary>
///     Verifies named world lifecycle, ownership isolation, and validation in <see cref="ArchWorldRegistry" />.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ArchWorldRegistryTests
{
    private static readonly string[] expected = ["physics", "ui"];

    /// <summary>
    ///     Verifies creating, looking up, and listing named worlds alongside a borrowed default world.
    /// </summary>
    [Test]
    public void GetOrCreateAndRegisterWorld_ExposeNamedWorldsAlongsideDefaultWorld()
    {
        using var defaultWorld = World.Create();
        using var borrowedWorld = World.Create();
        using var registry = new ArchWorldRegistry(defaultWorld, ownsDefaultWorld: false);

        Assert.Multiple(() =>
        {
            Assert.That(registry.DefaultWorld, Is.SameAs(defaultWorld));
            Assert.That(registry.Count, Is.Zero);
            Assert.That(registry.WorldNames, Is.Empty);
        });

        var created = registry.GetOrCreateWorld("physics", new ArchOptions { ChunkSizeInBytes = 32768 });
        var same = registry.GetOrCreateWorld("physics");
        registry.RegisterWorld("ui", borrowedWorld, ownsWorld: false);

        Assert.Multiple(() =>
        {
            Assert.That(created, Is.SameAs(same));
            Assert.That(created, Is.Not.SameAs(defaultWorld));
            Assert.That(created.BaseChunkSize, Is.EqualTo(32768));
            Assert.That(registry.GetWorld("physics"), Is.SameAs(created));
            Assert.That(registry.TryGetWorld("ui", out var resolvedUi), Is.True);
            Assert.That(resolvedUi, Is.SameAs(borrowedWorld));
            Assert.That(registry.TryGetWorld("missing", out var missing), Is.False);
            Assert.That(missing, Is.Null);
            Assert.That(registry.Count, Is.EqualTo(2));
            Assert.That(registry.WorldNames, Is.EquivalentTo(expected));
        });
    }

    /// <summary>
    ///     Verifies disposing <see cref="ArchWorldRegistry" /> disposes owned worlds while leaving borrowed worlds and a
    ///     borrowed default world intact.
    /// </summary>
    [Test]
    public void Dispose_RespectsBorrowedDefaultAndNamedWorldOwnership()
    {
        using var defaultWorld = World.Create();
        using var borrowedWorld = World.Create();
        var ownedRegistered = World.Create();

        var registry = new ArchWorldRegistry(defaultWorld, ownsDefaultWorld: false);
        var createdOwned = registry.GetOrCreateWorld("sim");
        registry.RegisterWorld("borrowed", borrowedWorld, ownsWorld: false);
        registry.RegisterWorld("owned", ownedRegistered, ownsWorld: true);

        var createdEntity = createdOwned.Create(1);
        Assert.That(createdOwned.IsAlive(createdEntity), Is.True);

        registry.Dispose();
        registry.Dispose();

        var defaultEntity = defaultWorld.Create(10);
        var borrowedEntity = borrowedWorld.Create(20);
        Assert.Multiple(() =>
        {
            Assert.That(defaultWorld.IsAlive(defaultEntity), Is.True);
            Assert.That(borrowedWorld.IsAlive(borrowedEntity), Is.True);
            Assert.That(World.Worlds, Does.Not.Contain(createdOwned));
            Assert.That(World.Worlds, Does.Not.Contain(ownedRegistered));
            Assert.Throws<ObjectDisposedException>(() => _ = registry.DefaultWorld);
            Assert.Throws<ObjectDisposedException>(() => registry.GetWorld("sim"));
            Assert.Throws<ObjectDisposedException>(() => registry.TryGetWorld("sim", out _));
        });
    }

    /// <summary>
    ///     Verifies <see cref="ArchWorldRegistry" /> disposes the default world when constructed with
    ///     <c>ownsDefaultWorld: true</c>.
    /// </summary>
    [Test]
    public void Dispose_DisposesOwnedDefaultWorld()
    {
        var ownedDefault = World.Create();
        var registry = new ArchWorldRegistry(ownedDefault, ownsDefaultWorld: true);

        registry.Dispose();

        Assert.That(World.Worlds, Does.Not.Contain(ownedDefault));
    }

    /// <summary>
    ///     Verifies <see cref="ArchWorldRegistry.RemoveWorld" /> honors <c>disposeIfOwned</c> and never disposes borrowed
    ///     worlds.
    /// </summary>
    [Test]
    public void RemoveWorld_RespectsOwnershipAndDisposeFlag()
    {
        using var defaultWorld = World.Create();
        using var borrowed = World.Create();
        using var registry = new ArchWorldRegistry(defaultWorld, ownsDefaultWorld: false);

        var ownedDisposed = registry.GetOrCreateWorld("disposed");
        var ownedDetached = registry.GetOrCreateWorld("detached");
        registry.RegisterWorld("borrowed", borrowed, ownsWorld: false);

        try
        {
            Assert.Multiple(() =>
            {
                Assert.That(registry.RemoveWorld("missing"), Is.False);
                Assert.That(registry.RemoveWorld("disposed", disposeIfOwned: true), Is.True);
                Assert.That(World.Worlds, Does.Not.Contain(ownedDisposed));
                Assert.That(registry.RemoveWorld("detached", disposeIfOwned: false), Is.True);
                Assert.That(World.Worlds, Does.Contain(ownedDetached));
                Assert.That(registry.RemoveWorld("borrowed", disposeIfOwned: true), Is.True);
                Assert.That(World.Worlds, Does.Contain(borrowed));
                Assert.That(registry.Count, Is.Zero);
            });
        }
        finally
        {
            ownedDetached.Dispose();
        }
    }

    /// <summary>
    ///     Verifies invalid names, duplicate names, invalid options, and duplicate ownership claims are rejected.
    /// </summary>
    [Test]
    public void Validation_RejectsInvalidArgumentsAndOwnershipConflicts()
    {
        Assert.Throws<ArgumentNullException>(() => _ = new ArchWorldRegistry(null!));

        using var defaultWorld = World.Create();
        using var extraWorld = World.Create();
        using var registry = new ArchWorldRegistry(defaultWorld, ownsDefaultWorld: false);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => registry.GetWorld(" "));
            Assert.Throws<KeyNotFoundException>(() => registry.GetWorld("unknown"));
            Assert.Throws<ArgumentException>(() => registry.RegisterWorld("", extraWorld));
            Assert.Throws<ArgumentNullException>(() => registry.RegisterWorld("a", null!));
            Assert.Throws<ArgumentException>(() => registry.RegisterWorld("dup-default", defaultWorld, ownsWorld: true));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                registry.GetOrCreateWorld("bad-opts", new ArchOptions { WorldCapacity = 0 }));
        });

        var owned = World.Create();
        registry.RegisterWorld("owned-a", owned, ownsWorld: true);
        Assert.Throws<InvalidOperationException>(() => registry.RegisterWorld("owned-a", extraWorld));
        Assert.Throws<ArgumentException>(() => registry.RegisterWorld("owned-b", owned, ownsWorld: true));
    }
}
