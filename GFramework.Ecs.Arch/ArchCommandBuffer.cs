// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using Arch.Core;

namespace GFramework.Ecs.Arch;

/// <summary>
///     Records deferred Arch structural changes safely while iterating queries and replays them in FIFO order during
///     <see cref="Playback" />.
/// </summary>
/// <remarks>
///     All operations use statically compiled generic delegates with no runtime reflection, preserving full NativeAOT and
///     trimming compatibility. During playback, <see cref="Destroy(Entity)" />, <see cref="Add{T}(Entity, T)" />,
///     <see cref="Set{T}(Entity, T)" />, and <see cref="Remove{T}(Entity)" /> guard against dead entities so earlier
///     structural commands in the same batch never crash later commands.
/// </remarks>
public sealed class ArchCommandBuffer
{
    private static long _nextBufferId;

    private readonly long _bufferId = Interlocked.Increment(ref _nextBufferId);
    private readonly List<Action<World, Entity[]?>> _commands = [];
    private int _deferredEntityCount;
    private int _version = 1;
    private bool _playingBack;

    /// <summary>
    ///     Gets the number of queued commands waiting for <see cref="Playback" />.
    /// </summary>
    public int Count => _commands.Count;

    /// <summary>
    ///     Gets a value indicating whether no commands are currently queued.
    /// </summary>
    public bool IsEmpty => _commands.Count == 0;

    /// <summary>
    ///     Queues creation of an empty entity and returns a <see cref="DeferredEntity" /> handle that can be referenced by
    ///     subsequent commands in the same batch.
    /// </summary>
    /// <returns>A placeholder handle valid until the next <see cref="Playback" /> or <see cref="Clear" /> call.</returns>
    public DeferredEntity CreateEntity()
    {
        var slotIndex = _deferredEntityCount++;
        _commands.Add((world, created) => created![slotIndex] = world.Create());
        return new DeferredEntity(_bufferId, slotIndex, _version);
    }

    /// <summary>
    ///     Queues creation of an empty entity and optionally invokes <paramref name="configure" /> on the created entity
    ///     during playback.
    /// </summary>
    /// <param name="configure">Optional callback invoked with the target <see cref="World" /> and newly created <see cref="Entity" />.</param>
    public void Create(Action<World, Entity>? configure = null)
    {
        _commands.Add((world, _) =>
        {
            var entity = world.Create();
            configure?.Invoke(world, entity);
        });
    }

    /// <summary>
    ///     Queues creation of an entity with one initial component.
    /// </summary>
    /// <typeparam name="T0">The initial component type.</typeparam>
    /// <param name="component0">The initial component value.</param>
    public void Create<T0>(T0 component0)
    {
        _commands.Add((world, _) => world.Create<T0>(component0));
    }

    /// <summary>
    ///     Queues creation of an entity with two initial components.
    /// </summary>
    /// <typeparam name="T0">The first component type.</typeparam>
    /// <typeparam name="T1">The second component type.</typeparam>
    /// <param name="component0">The first component value.</param>
    /// <param name="component1">The second component value.</param>
    public void Create<T0, T1>(T0 component0, T1 component1)
    {
        _commands.Add((world, _) => world.Create<T0, T1>(component0, component1));
    }

    /// <summary>
    ///     Queues creation of an entity with three initial components.
    /// </summary>
    /// <typeparam name="T0">The first component type.</typeparam>
    /// <typeparam name="T1">The second component type.</typeparam>
    /// <typeparam name="T2">The third component type.</typeparam>
    /// <param name="component0">The first component value.</param>
    /// <param name="component1">The second component value.</param>
    /// <param name="component2">The third component value.</param>
    public void Create<T0, T1, T2>(T0 component0, T1 component1, T2 component2)
    {
        _commands.Add((world, _) => world.Create<T0, T1, T2>(component0, component1, component2));
    }

    /// <summary>
    ///     Queues creation of an entity with four initial components.
    /// </summary>
    /// <typeparam name="T0">The first component type.</typeparam>
    /// <typeparam name="T1">The second component type.</typeparam>
    /// <typeparam name="T2">The third component type.</typeparam>
    /// <typeparam name="T3">The fourth component type.</typeparam>
    /// <param name="component0">The first component value.</param>
    /// <param name="component1">The second component value.</param>
    /// <param name="component2">The third component value.</param>
    /// <param name="component3">The fourth component value.</param>
    public void Create<T0, T1, T2, T3>(T0 component0, T1 component1, T2 component2, T3 component3)
    {
        _commands.Add((world, _) => world.Create<T0, T1, T2, T3>(component0, component1, component2, component3));
    }

    /// <summary>
    ///     Queues destruction of <paramref name="entity" />. No-ops during playback if the entity is no longer alive.
    /// </summary>
    /// <param name="entity">The entity to destroy.</param>
    public void Destroy(Entity entity)
    {
        _commands.Add((world, _) => ApplyDestroy(world, entity));
    }

    /// <summary>
    ///     Queues destruction of a deferred entity created earlier in the same batch.
    /// </summary>
    /// <param name="entity">The deferred entity handle returned by <see cref="CreateEntity" />.</param>
    /// <exception cref="ArgumentException"><paramref name="entity" /> does not belong to the active batch of this buffer.</exception>
    public void Destroy(DeferredEntity entity)
    {
        var slotIndex = ValidateDeferredEntity(entity);
        _commands.Add((world, created) => ApplyDestroy(world, created![slotIndex]));
    }

    /// <summary>
    ///     Queues adding <paramref name="component" /> to <paramref name="entity" />. Updates the existing component if
    ///     already present, and no-ops if the entity is no longer alive.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="entity">The target entity.</param>
    /// <param name="component">The component value to add or assign.</param>
    public void Add<T>(Entity entity, T component)
    {
        _commands.Add((world, _) => ApplyAdd(world, entity, component));
    }

    /// <summary>
    ///     Queues adding <paramref name="component" /> to a deferred entity created earlier in the same batch.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="entity">The deferred entity handle returned by <see cref="CreateEntity" />.</param>
    /// <param name="component">The component value to add or assign.</param>
    /// <exception cref="ArgumentException"><paramref name="entity" /> does not belong to the active batch of this buffer.</exception>
    public void Add<T>(DeferredEntity entity, T component)
    {
        var slotIndex = ValidateDeferredEntity(entity);
        _commands.Add((world, created) => ApplyAdd(world, created![slotIndex], component));
    }

    /// <summary>
    ///     Queues replacing <paramref name="component" /> on <paramref name="entity" />. No-ops during playback if the entity
    ///     is not alive or does not currently have component <typeparamref name="T" />.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="entity">The target entity.</param>
    /// <param name="component">The replacement component value.</param>
    public void Set<T>(Entity entity, T component)
    {
        _commands.Add((world, _) => ApplySet(world, entity, component));
    }

    /// <summary>
    ///     Queues replacing <paramref name="component" /> on a deferred entity created earlier in the same batch.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="entity">The deferred entity handle returned by <see cref="CreateEntity" />.</param>
    /// <param name="component">The replacement component value.</param>
    /// <exception cref="ArgumentException"><paramref name="entity" /> does not belong to the active batch of this buffer.</exception>
    public void Set<T>(DeferredEntity entity, T component)
    {
        var slotIndex = ValidateDeferredEntity(entity);
        _commands.Add((world, created) => ApplySet(world, created![slotIndex], component));
    }

    /// <summary>
    ///     Queues removal of component <typeparamref name="T" /> from <paramref name="entity" />. No-ops during playback if
    ///     the entity is not alive or does not have component <typeparamref name="T" />.
    /// </summary>
    /// <typeparam name="T">The component type to remove.</typeparam>
    /// <param name="entity">The target entity.</param>
    public void Remove<T>(Entity entity)
    {
        _commands.Add((world, _) => ApplyRemove<T>(world, entity));
    }

    /// <summary>
    ///     Queues removal of component <typeparamref name="T" /> from a deferred entity created earlier in the same batch.
    /// </summary>
    /// <typeparam name="T">The component type to remove.</typeparam>
    /// <param name="entity">The deferred entity handle returned by <see cref="CreateEntity" />.</param>
    /// <exception cref="ArgumentException"><paramref name="entity" /> does not belong to the active batch of this buffer.</exception>
    public void Remove<T>(DeferredEntity entity)
    {
        var slotIndex = ValidateDeferredEntity(entity);
        _commands.Add((world, created) => ApplyRemove<T>(world, created![slotIndex]));
    }

    /// <summary>
    ///     Discards all queued commands and invalidates all <see cref="DeferredEntity" /> handles from the current batch.
    /// </summary>
    /// <exception cref="InvalidOperationException">Called reentrantly while <see cref="Playback" /> is executing.</exception>
    public void Clear()
    {
        if (_playingBack)
        {
            throw new InvalidOperationException("ArchCommandBuffer cannot be cleared while playing back.");
        }

        _commands.Clear();
        _deferredEntityCount = 0;
        _version++;
    }

    /// <summary>
    ///     Executes all queued commands against <paramref name="world" /> in FIFO order.
    /// </summary>
    /// <param name="world">The target Arch world to mutate.</param>
    /// <exception cref="ArgumentNullException"><paramref name="world" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">Called reentrantly while <see cref="Playback" /> is already executing.</exception>
    /// <remarks>
    ///     The pending queue is detached and cleared before executing commands, so the buffer remains empty even if a command
    ///     throws, and any commands recorded by a <see cref="Create(Action{World, Entity}?)" /> callback are safely buffered
    ///     for the next playback pass.
    /// </remarks>
    public void Playback(World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (_playingBack)
        {
            throw new InvalidOperationException("ArchCommandBuffer cannot be played back reentrantly.");
        }

        if (_commands.Count == 0)
        {
            return;
        }

        var batch = _commands.ToArray();
        var deferredCount = _deferredEntityCount;
        _commands.Clear();
        _deferredEntityCount = 0;
        _version++;

        var createdEntities = deferredCount > 0 ? new Entity[deferredCount] : null;
        _playingBack = true;
        try
        {
            for (var index = 0; index < batch.Length; index++)
            {
                batch[index](world, createdEntities);
            }
        }
        finally
        {
            _playingBack = false;
        }
    }

    /// <summary>
    ///     Validates that a deferred entity handle belongs to the current unflushed batch of this buffer.
    /// </summary>
    /// <param name="entity">The deferred entity handle to validate.</param>
    /// <returns>The validated batch slot index.</returns>
    /// <exception cref="ArgumentException">The handle is invalid, stale, or belongs to a different buffer.</exception>
    private int ValidateDeferredEntity(DeferredEntity entity)
    {
        if (entity.BufferId != _bufferId ||
            entity.Version != _version ||
            entity.Index < 0 ||
            entity.Index >= _deferredEntityCount)
        {
            throw new ArgumentException(
                "The deferred entity handle is invalid, belongs to another command buffer, or has already been flushed.",
                nameof(entity));
        }

        return entity.Index;
    }

    /// <summary>
    ///     Destroys an entity only when it is still alive.
    /// </summary>
    private static void ApplyDestroy(World world, Entity entity)
    {
        if (world.IsAlive(entity))
        {
            world.Destroy(entity);
        }
    }

    /// <summary>
    ///     Adds or updates a component on an entity only when it is still alive.
    /// </summary>
    private static void ApplyAdd<T>(World world, Entity entity, T component)
    {
        if (!world.IsAlive(entity))
        {
            return;
        }

        if (world.Has<T>(entity))
        {
            world.Set<T>(entity, component);
        }
        else
        {
            world.Add<T>(entity, component);
        }
    }

    /// <summary>
    ///     Updates an existing component on an entity only when it is alive and already owns the component.
    /// </summary>
    private static void ApplySet<T>(World world, Entity entity, T component)
    {
        if (world.IsAlive(entity) && world.Has<T>(entity))
        {
            world.Set<T>(entity, component);
        }
    }

    /// <summary>
    ///     Removes a component from an entity only when it is alive and currently owns the component.
    /// </summary>
    private static void ApplyRemove<T>(World world, Entity entity)
    {
        if (world.IsAlive(entity) && world.Has<T>(entity))
        {
            world.Remove<T>(entity);
        }
    }
}
