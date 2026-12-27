// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using Arch.Core;

namespace GFramework.Ecs.Arch.Tests.Ecs;

/// <summary>
///     Verifies deferred structural commands, FIFO playback, dead-entity guards, and handle validation in
///     <see cref="ArchCommandBuffer" />.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ArchCommandBufferTests
{
    /// <summary>
    ///     Verifies generic <c>Create</c> overloads, callback creation, and <see cref="ArchCommandBuffer.Count" /> /
    ///     <see cref="ArchCommandBuffer.IsEmpty" /> bookkeeping.
    /// </summary>
    [Test]
    public void CreateOverloads_PopulateEntitiesOnPlayback()
    {
        using var world = World.Create();
        var buffer = new ArchCommandBuffer();

        Assert.That(buffer.IsEmpty, Is.True);
        buffer.Create((target, entity) => target.Add(entity, new Health(10)));
        buffer.Create(new Health(20));
        buffer.Create(new Health(30), new Armor(5));
        buffer.Create(new Health(40), new Armor(6), new TagA(1));
        buffer.Create(new Health(50), new Armor(7), new TagA(2), new TagB(3));

        Assert.Multiple(() =>
        {
            Assert.That(buffer.Count, Is.EqualTo(5));
            Assert.That(buffer.IsEmpty, Is.False);
            Assert.That(world.Size, Is.Zero);
        });

        buffer.Playback(world);

        var healthSum = 0;
        var healthQuery = new QueryDescription().WithAll<Health>();
        world.Query(in healthQuery, (ref Health h) => healthSum += h.Value);

        Assert.Multiple(() =>
        {
            Assert.That(world.Size, Is.EqualTo(5));
            Assert.That(healthSum, Is.EqualTo(150));
            Assert.That(buffer.IsEmpty, Is.True);
            Assert.That(buffer.Count, Is.Zero);
        });
    }

    /// <summary>
    ///     Verifies <see cref="ArchCommandBuffer.CreateEntity" /> returns a <see cref="DeferredEntity" /> usable across
    ///     subsequent <c>Add</c>, <c>Set</c>, <c>Remove</c>, and <c>Destroy</c> commands in FIFO order.
    /// </summary>
    [Test]
    public void DeferredEntity_SupportsChainedMutationsInFifoOrder()
    {
        using var world = World.Create();
        var buffer = new ArchCommandBuffer();

        var survivor = buffer.CreateEntity();
        Assert.That(survivor.IsValid, Is.True);
        buffer.Add(survivor, new Health(100));
        buffer.Add(survivor, new Armor(25));
        buffer.Set(survivor, new Health(80));
        buffer.Remove<Armor>(survivor);

        var ephemeral = buffer.CreateEntity();
        buffer.Add(ephemeral, new Health(50));
        buffer.Destroy(ephemeral);

        buffer.Playback(world);

        var remainingHealth = new List<int>();
        var remainingHasArmor = false;
        var query = new QueryDescription().WithAll<Health>();
        world.Query(in query, (Entity entity, ref Health health) =>
        {
            remainingHealth.Add(health.Value);
            remainingHasArmor |= world.Has<Armor>(entity);
        });

        Assert.Multiple(() =>
        {
            Assert.That(world.Size, Is.EqualTo(1));
            Assert.That(remainingHealth, Is.EqualTo([80]));
            Assert.That(remainingHasArmor, Is.False);
        });
    }

    /// <summary>
    ///     Verifies recording structural mutations while iterating an Arch query and replaying them safely afterward.
    /// </summary>
    [Test]
    public void Playback_AppliesStructuralChangesRecordedDuringQueryIteration()
    {
        using var world = World.Create();
        var alive = world.Create(new Health(25));
        var doomed = world.Create(new Health(0));
        var buffer = new ArchCommandBuffer();

        var query = new QueryDescription().WithAll<Health>();
        world.Query(in query, (Entity entity, ref Health health) =>
        {
            if (health.Value <= 0)
            {
                buffer.Destroy(entity);
            }
            else
            {
                buffer.Add(entity, new Armor(10));
                buffer.Set(entity, new Health(health.Value + 5));
            }
        });

        buffer.Playback(world);

        Assert.Multiple(() =>
        {
            Assert.That(world.IsAlive(doomed), Is.False);
            Assert.That(world.IsAlive(alive), Is.True);
            Assert.That(world.Get<Health>(alive).Value, Is.EqualTo(30));
            Assert.That(world.Get<Armor>(alive).Value, Is.EqualTo(10));
        });
    }

    /// <summary>
    ///     Verifies dead entities, duplicate adds, and missing components on Set/Remove are handled safely without throwing.
    /// </summary>
    [Test]
    public void Playback_GuardsDeadEntitiesAndMissingComponentsGracefully()
    {
        using var world = World.Create();
        var entity = world.Create(new Health(10));
        var dead = world.Create(new Health(1));
        world.Destroy(dead);

        var buffer = new ArchCommandBuffer();
        buffer.Add(entity, new Health(99));
        buffer.Set(entity, new Armor(5));
        buffer.Remove<Armor>(entity);
        buffer.Destroy(dead);
        buffer.Add(dead, new Health(50));
        buffer.Set(dead, new Health(50));
        buffer.Remove<Health>(dead);

        Assert.DoesNotThrow(() => buffer.Playback(world));
        Assert.Multiple(() =>
        {
            Assert.That(world.Get<Health>(entity).Value, Is.EqualTo(99));
            Assert.That(world.Has<Armor>(entity), Is.False);
            Assert.That(world.IsAlive(dead), Is.False);
        });
    }

    /// <summary>
    ///     Verifies stale, foreign, or default <see cref="DeferredEntity" /> handles are rejected immediately.
    /// </summary>
    [Test]
    public void StaleOrForeignDeferredHandles_ThrowArgumentException()
    {
        using var world = World.Create();
        var first = new ArchCommandBuffer();
        var second = new ArchCommandBuffer();

        Assert.Throws<ArgumentException>(() => first.Add(default(DeferredEntity), new Health(1)));

        var handle = first.CreateEntity();
        Assert.Throws<ArgumentException>(() => second.Add(handle, new Health(1)));

        first.Clear();
        Assert.Throws<ArgumentException>(() => first.Set(handle, new Health(2)));

        var secondHandle = first.CreateEntity();
        first.Playback(world);
        Assert.Throws<ArgumentException>(() => first.Remove<Health>(secondHandle));
        Assert.Throws<ArgumentException>(() => first.Destroy(secondHandle));
    }

    /// <summary>
    ///     Verifies that an exception thrown during playback still leaves the buffer cleared, nested recordings defer to the
    ///     next playback, and reentrant playback or clear calls throw <see cref="InvalidOperationException" />.
    /// </summary>
    [Test]
    public void Playback_ClearsQueueOnErrorAndGuardsReentrancy()
    {
        using var world = World.Create();
        var buffer = new ArchCommandBuffer();

        Assert.Throws<ArgumentNullException>(() => buffer.Playback(null!));

        buffer.Create((_, _) =>
        {
            Assert.Throws<InvalidOperationException>(() => buffer.Playback(world));
            Assert.Throws<InvalidOperationException>(() => buffer.Clear());
            buffer.Create(new Health(77));
            throw new InvalidOperationException("Boom");
        });

        Assert.Throws<InvalidOperationException>(() => buffer.Playback(world));
        Assert.That(buffer.Count, Is.EqualTo(1));

        buffer.Playback(world);
        Assert.Multiple(() =>
        {
            Assert.That(buffer.IsEmpty, Is.True);
            Assert.That(world.Size, Is.EqualTo(2));
        });
    }

    /// <summary>Health test component.</summary>
    /// <param name="value">Current health.</param>
    [StructLayout(LayoutKind.Auto)]
    private struct Health(int value)
    {
        /// <summary>Gets or sets the health value.</summary>
        public int Value
        {
            get; set;
        } = value;
    }

    /// <summary>Armor test component.</summary>
    /// <param name="value">Current armor.</param>
    [StructLayout(LayoutKind.Auto)]
    private struct Armor(int value)
    {
        /// <summary>Gets or sets the armor value.</summary>
        public int Value
        {
            get; set;
        } = value;
    }

    /// <summary>First auxiliary test component.</summary>
    /// <param name="value">Tag value.</param>
    [StructLayout(LayoutKind.Auto)]
    private struct TagA(int value)
    {
        /// <summary>Gets or sets the tag value.</summary>
        public int Value
        {
            get; set;
        } = value;
    }

    /// <summary>Second auxiliary test component.</summary>
    /// <param name="value">Tag value.</param>
    [StructLayout(LayoutKind.Auto)]
    private struct TagB(int value)
    {
        /// <summary>Gets or sets the tag value.</summary>
        public int Value
        {
            get; set;
        } = value;
    }
}
