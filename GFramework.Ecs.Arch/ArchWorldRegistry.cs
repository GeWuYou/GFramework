// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using Arch.Core;

namespace GFramework.Ecs.Arch;

/// <summary>
///     Thread-safe registry managing named Arch <see cref="World" /> instances alongside a default <see cref="World" />.
/// </summary>
/// <param name="defaultWorld">The default world exposed by <see cref="DefaultWorld" />.</param>
/// <param name="ownsDefaultWorld">
///     <see langword="true" /> if this registry owns and should dispose <paramref name="defaultWorld" /> on
///     <see cref="Dispose" />; <see langword="false" /> if <paramref name="defaultWorld" /> is borrowed from an external
///     owner such as a DI container.
/// </param>
public sealed class ArchWorldRegistry(World defaultWorld, bool ownsDefaultWorld = false) : IArchWorldRegistry
{
    private readonly World _defaultWorld = defaultWorld ?? throw new ArgumentNullException(nameof(defaultWorld));
    private readonly bool _ownsDefaultWorld = ownsDefaultWorld;
#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly Dictionary<string, WorldEntry> _worlds = new(StringComparer.Ordinal);
    private bool _disposed;

    /// <inheritdoc />
    public World DefaultWorld
    {
        get
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _defaultWorld;
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyCollection<string> WorldNames
    {
        get
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                var names = new string[_worlds.Count];
                _worlds.Keys.CopyTo(names, 0);
                return Array.AsReadOnly(names);
            }
        }
    }

    /// <inheritdoc />
    public int Count
    {
        get
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                return _worlds.Count;
            }
        }
    }

    /// <inheritdoc />
    public World GetWorld(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_worlds.TryGetValue(name, out var entry))
            {
                return entry.World;
            }
        }

        throw new KeyNotFoundException(
$"No Arch world is registered under the name '{name}'.");
    }

    /// <inheritdoc />
    public bool TryGetWorld(string name, [NotNullWhen(true)] out World? world)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!string.IsNullOrWhiteSpace(name) && _worlds.TryGetValue(name, out var entry))
            {
                world = entry.World;
                return true;
            }
        }

        world = null;
        return false;
    }

    /// <inheritdoc />
    public void RegisterWorld(string name, World world, bool ownsWorld = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(world);

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_worlds.ContainsKey(name))
            {
                throw new InvalidOperationException(
$"An Arch world named '{name}' is already registered.");
            }

            ValidateOwnership(world, ownsWorld);
            _worlds.Add(name, new WorldEntry(world, ownsWorld));
        }
    }

    /// <inheritdoc />
    public World GetOrCreateWorld(string name, ArchOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var captured = ArchEcsModule.CaptureOptions(options);

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_worlds.TryGetValue(name, out var existing))
            {
                return existing.World;
            }

            var created = World.Create(
                chunkSizeInBytes: captured.ChunkSizeInBytes,
                minimumAmountOfEntitiesPerChunk: captured.MinimumEntitiesPerChunk,
                archetypeCapacity: captured.WorldCapacity,
                entityCapacity: captured.EntityCapacity);
            _worlds.Add(name, new WorldEntry(created, Owned: true));
            return created;
        }
    }

    /// <inheritdoc />
    public bool RemoveWorld(string name, bool disposeIfOwned = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        WorldEntry removed;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (!_worlds.Remove(name, out removed))
            {
                return false;
            }
        }

        if (disposeIfOwned && removed.Owned)
        {
            removed.World.Dispose();
        }

        return true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        List<World>? toDispose = null;
        bool disposeDefault;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_worlds.Count > 0)
            {
                toDispose = new List<World>(_worlds.Count);
                foreach (var entry in _worlds.Values)
                {
                    if (entry.Owned)
                    {
                        toDispose.Add(entry.World);
                    }
                }

                _worlds.Clear();
            }

            disposeDefault = _ownsDefaultWorld;
        }

        DisposeWorlds(toDispose, disposeDefault ? _defaultWorld : null);
    }

    /// <summary>
    ///     Rejects duplicate ownership claims on the same <see cref="World" /> instance to prevent double disposal.
    /// </summary>
    /// <param name="world">The world being registered.</param>
    /// <param name="ownsWorld">Whether the caller is transferring ownership to this registry.</param>
    private void ValidateOwnership(World world, bool ownsWorld)
    {
        if (!ownsWorld)
        {
            return;
        }

        if (ReferenceEquals(world, _defaultWorld))
        {
            throw new ArgumentException(
                "Cannot transfer ownership of the default world through RegisterWorld.",
                nameof(ownsWorld));
        }

        foreach (var entry in _worlds.Values)
        {
            if (entry.Owned && ReferenceEquals(entry.World, world))
            {
                throw new ArgumentException(
                    "The supplied world instance is already owned by another registration.",
                    nameof(ownsWorld));
            }
        }
    }

    /// <summary>
    ///     Disposes all owned worlds outside the lock, aggregating any exceptions so no world is leaked.
    /// </summary>
    /// <param name="ownedWorlds">Owned named worlds to dispose, if any.</param>
    /// <param name="ownedDefaultWorld">The owned default world to dispose, or <see langword="null" /> when borrowed.</param>
    private static void DisposeWorlds(List<World>? ownedWorlds, World? ownedDefaultWorld)
    {
        List<Exception>? errors = null;
        if (ownedWorlds is not null)
        {
            foreach (var world in ownedWorlds)
            {
                TryDisposeWorld(world, ref errors);
            }
        }

        if (ownedDefaultWorld is not null)
        {
            TryDisposeWorld(ownedDefaultWorld, ref errors);
        }

        if (errors is { Count: > 0 })
        {
            throw new AggregateException("One or more owned Arch worlds failed to dispose.", errors);
        }
    }

    /// <summary>
    ///     Attempts to dispose a single world and records any exception without interrupting remaining disposals.
    /// </summary>
    private static void TryDisposeWorld(World world, ref List<Exception>? errors)
    {
        try
        {
            world.Dispose();
        }
        catch (Exception error)
        {
            errors ??= [];
            errors.Add(error);
        }
    }

    /// <summary>
    ///     Stores a registered world alongside its disposal ownership flag.
    /// </summary>
    /// <param name="World">The registered world instance.</param>
    /// <param name="Owned">Whether this registry owns disposal of <paramref name="World" />.</param>
    [StructLayout(LayoutKind.Auto)]
    private readonly record struct WorldEntry(World World, bool Owned);
}
