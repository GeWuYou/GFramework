// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Nodes;

namespace GFramework.Game.Data;

/// <summary>
/// One explicitly implemented schema edge. The callback is a pure document transformation: it must not
/// persist data, mutate a live game, or depend on unavailable mod code. Opposite edges are registered separately.
/// </summary>
public sealed class SaveMigrationStep
{
    /// <summary>Creates an asynchronous forward or backward conversion edge.</summary>
    /// <param name="fromVersion">Positive source schema version.</param>
    /// <param name="toVersion">Different positive destination schema version.</param>
    /// <param name="description">Human-readable conversion/loss explanation.</param>
    /// <param name="convertAsync">Pure callback returning an independent block at the declared version.</param>
    /// <param name="isLossy">Whether confirmation is required even for an upward conversion.</param>
    public SaveMigrationStep(int fromVersion, int toVersion, string description,
        Func<SaveDataBlock, CancellationToken, Task<SaveDataBlock>> convertAsync, bool isLossy = false)
    {
        ValidateHeader(fromVersion, toVersion, description);
        FromVersion = fromVersion;
        ToVersion = toVersion;
        Description = description;
        ConvertAsync = convertAsync ?? throw new ArgumentNullException(nameof(convertAsync));
        IsLossy = isLossy;
    }

    /// <summary>
    ///     Creates a synchronous in-place forward or backward conversion edge operating directly on the working
    ///     <see cref="JsonObject" /> payload, avoiding per-step <see cref="Task" /> allocation and redundant deep clones.
    /// </summary>
    /// <param name="fromVersion">Positive source schema version.</param>
    /// <param name="toVersion">Different positive destination schema version.</param>
    /// <param name="description">Human-readable conversion/loss explanation.</param>
    /// <param name="convertInPlace">
    ///     Synchronous callback that mutates or replaces the working <see cref="JsonObject" /> and returns the resulting object.
    /// </param>
    /// <param name="isLossy">Whether confirmation is required even for an upward conversion.</param>
    public SaveMigrationStep(
        int fromVersion,
        int toVersion,
        string description,
        Func<JsonObject, JsonObject> convertInPlace,
        bool isLossy = false)
    {
        ValidateHeader(fromVersion, toVersion, description);
        FromVersion = fromVersion;
        ToVersion = toVersion;
        Description = description;
        ConvertInPlace = convertInPlace ?? throw new ArgumentNullException(nameof(convertInPlace));
        IsLossy = isLossy;
    }

    /// <summary>Creates a synchronous in-place schema migration step.</summary>
    /// <param name="fromVersion">Positive source schema version.</param>
    /// <param name="toVersion">Different positive destination schema version.</param>
    /// <param name="description">Human-readable conversion/loss explanation.</param>
    /// <param name="convertInPlace">Synchronous in-place JSON transformation callback.</param>
    /// <param name="isLossy">Whether confirmation is required even for an upward conversion.</param>
    /// <returns>A new synchronous in-place <see cref="SaveMigrationStep" />.</returns>
    public static SaveMigrationStep InPlace(
        int fromVersion,
        int toVersion,
        string description,
        Func<JsonObject, JsonObject> convertInPlace,
        bool isLossy = false) =>
        new(fromVersion, toVersion, description, convertInPlace, isLossy);

    /// <summary>Gets the source schema version.</summary>
    public int FromVersion
    {
        get;
    }

    /// <summary>Gets the destination schema version.</summary>
    public int ToVersion
    {
        get;
    }

    /// <summary>Gets the explanation displayed in preparation results.</summary>
    public string Description
    {
        get;
    }

    /// <summary>Gets whether this conversion can discard information.</summary>
    public bool IsLossy
    {
        get;
    }

    /// <summary>Gets whether this step executes synchronously in place on the working <see cref="JsonObject" />.</summary>
    public bool IsSynchronousInPlace => ConvertInPlace is not null;

    /// <summary>Gets the owner-provided pure asynchronous conversion, or <see langword="null" /> for in-place steps.</summary>
    internal Func<SaveDataBlock, CancellationToken, Task<SaveDataBlock>>? ConvertAsync
    {
        get;
    }

    /// <summary>Gets the owner-provided synchronous in-place JSON conversion, or <see langword="null" /> for async steps.</summary>
    internal Func<JsonObject, JsonObject>? ConvertInPlace
    {
        get;
    }

    private static void ValidateHeader(int fromVersion, int toVersion, string description)
    {
        if (fromVersion < 1 || toVersion < 1 || fromVersion == toVersion)
        {
            throw new ArgumentException("Migration edges require distinct positive versions.", nameof(toVersion));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(description);
    }
}
