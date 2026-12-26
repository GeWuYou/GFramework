// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Runtime.InteropServices;

namespace GFramework.Ecs.Arch;

/// <summary>
///     Opaque placeholder handle representing an entity scheduled for deferred creation by an
///     <see cref="ArchCommandBuffer" />.
/// </summary>
/// <remarks>
///     A <see cref="DeferredEntity" /> is valid only for the owning <see cref="ArchCommandBuffer" /> batch that created it
///     and becomes invalid once <see cref="ArchCommandBuffer.Playback" /> or <see cref="ArchCommandBuffer.Clear" /> runs.
/// </remarks>
[StructLayout(LayoutKind.Auto)]
public readonly record struct DeferredEntity
{
    /// <summary>
    ///     Initializes a deferred entity placeholder bound to one command buffer batch.
    /// </summary>
    /// <param name="bufferId">The owning command buffer identity.</param>
    /// <param name="index">The slot index within the current deferred creation batch.</param>
    /// <param name="version">The command buffer batch version.</param>
    internal DeferredEntity(long bufferId, int index, int version)
    {
        BufferId = bufferId;
        Index = index;
        Version = version;
    }

    /// <summary>
    ///     Gets the owning command buffer identity.
    /// </summary>
    internal long BufferId
    {
        get;
    }

    /// <summary>
    ///     Gets the zero-based slot index within the current deferred creation batch.
    /// </summary>
    internal int Index
    {
        get;
    }

    /// <summary>
    ///     Gets the command buffer batch version that issued this placeholder.
    /// </summary>
    internal int Version
    {
        get;
    }

    /// <summary>
    ///     Gets a value indicating whether this handle was issued by an <see cref="ArchCommandBuffer" />.
    /// </summary>
    public bool IsValid => BufferId != 0 && Version != 0 && Index >= 0;

    /// <inheritdoc />
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"DeferredEntity({BufferId}:{Index}:{Version})");
}
