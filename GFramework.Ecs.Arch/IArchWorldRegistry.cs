// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Arch.Core;

namespace GFramework.Ecs.Arch;

/// <summary>
///     Manages named <see cref="World" /> instances alongside a canonical <see cref="DefaultWorld" />.
/// </summary>
/// <remarks>
///     Implementations dispose only worlds whose ownership they hold (such as worlds created through
///     <see cref="GetOrCreateWorld" /> or registered with <c>ownsWorld: true</c>), leaving borrowed worlds such as a
///     DI-owned default world intact for their external owner.
/// </remarks>
public interface IArchWorldRegistry : IDisposable
{
    /// <summary>
    ///     Gets the default Arch <see cref="World" /> associated with this registry.
    /// </summary>
    World DefaultWorld
    {
        get;
    }

    /// <summary>
    ///     Gets a snapshot of all currently registered named world identifiers (excluding <see cref="DefaultWorld" />).
    /// </summary>
    IReadOnlyCollection<string> WorldNames
    {
        get;
    }

    /// <summary>
    ///     Gets the number of currently registered named worlds (excluding <see cref="DefaultWorld" />).
    /// </summary>
    int Count
    {
        get;
    }

    /// <summary>
    ///     Gets the registered world with the specified <paramref name="name" />.
    /// </summary>
    /// <param name="name">The non-empty ordinal world name.</param>
    /// <returns>The registered <see cref="World" /> instance.</returns>
    /// <exception cref="ArgumentException"><paramref name="name" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException">No world is registered under <paramref name="name" />.</exception>
    /// <exception cref="ObjectDisposedException">The registry has been disposed.</exception>
    World GetWorld(string name);

    /// <summary>
    ///     Attempts to retrieve the registered world with the specified <paramref name="name" />.
    /// </summary>
    /// <param name="name">The ordinal world name to look up.</param>
    /// <param name="world">
    ///     When this method returns <see langword="true" />, contains the registered <see cref="World" />; otherwise
    ///     <see langword="null" />.
    /// </param>
    /// <returns><see langword="true" /> if a world with <paramref name="name" /> exists; otherwise <see langword="false" />.</returns>
    /// <exception cref="ObjectDisposedException">The registry has been disposed.</exception>
    bool TryGetWorld(string name, [NotNullWhen(true)] out World? world);

    /// <summary>
    ///     Registers an existing <see cref="World" /> under <paramref name="name" />.
    /// </summary>
    /// <param name="name">The non-empty ordinal world name.</param>
    /// <param name="world">The world instance to register.</param>
    /// <param name="ownsWorld">
    ///     <see langword="true" /> to transfer disposal ownership of <paramref name="world" /> to this registry;
    ///     <see langword="false" /> to borrow it without disposing it on removal or registry teardown.
    /// </param>
    /// <exception cref="ArgumentException">
    ///     <paramref name="name" /> is <see langword="null" />, empty, or whitespace, or <paramref name="ownsWorld" />
    ///     conflicts with existing ownership of the same <see cref="World" /> instance.
    /// </exception>
    /// <exception cref="ArgumentNullException"><paramref name="world" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">A world is already registered under <paramref name="name" />.</exception>
    /// <exception cref="ObjectDisposedException">The registry has been disposed.</exception>
    void RegisterWorld(string name, World world, bool ownsWorld = false);

    /// <summary>
    ///     Returns the existing world registered under <paramref name="name" />, or creates and registers a new owned
    ///     <see cref="World" /> configured by <paramref name="options" />.
    /// </summary>
    /// <param name="name">The non-empty ordinal world name.</param>
    /// <param name="options">Optional world sizing configuration used only when creating a new world.</param>
    /// <returns>The existing or newly created <see cref="World" /> instance.</returns>
    /// <exception cref="ArgumentException"><paramref name="name" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="options" /> contains non-positive capacity values.</exception>
    /// <exception cref="ObjectDisposedException">The registry has been disposed.</exception>
    World GetOrCreateWorld(string name, ArchOptions? options = null);

    /// <summary>
    ///     Removes the named world from the registry and optionally disposes it when owned by the registry.
    /// </summary>
    /// <param name="name">The non-empty ordinal world name.</param>
    /// <param name="disposeIfOwned">
    ///     <see langword="true" /> to dispose the removed world if this registry owns it; <see langword="false" /> to
    ///     detach it without disposal.
    /// </param>
    /// <returns><see langword="true" /> if a world with <paramref name="name" /> was removed; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentException"><paramref name="name" /> is <see langword="null" />, empty, or whitespace.</exception>
    /// <exception cref="ObjectDisposedException">The registry has been disposed.</exception>
    bool RemoveWorld(string name, bool disposeIfOwned = true);
}
