// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.ObjectModel;
using System.Text.Json.Nodes;

namespace GFramework.Game.Data;

/// <summary>
/// Immutable directed schema graph shared by game and mod payloads. Only monotonic routes toward the
/// target are legal. A unique shortest route is selected; equal shortest routes require an explicit version path.
/// </summary>
public sealed class SaveMigrationGraph
{
    private readonly IReadOnlyDictionary<(int From, int To), SaveMigrationStep> _steps;

    /// <summary>Captures all declared edges; later caller collection changes cannot alter this policy.</summary>
    /// <param name="steps">Explicitly implemented edges, or <see langword="null" /> for an empty graph.</param>
    public SaveMigrationGraph(IEnumerable<SaveMigrationStep>? steps = null)
    {
        var indexed = new Dictionary<(int From, int To), SaveMigrationStep>();
        foreach (var step in steps ?? [])
        {
            ArgumentNullException.ThrowIfNull(step, nameof(steps));
            if (!indexed.TryAdd((step.FromVersion, step.ToVersion), step))
            {
                throw new ArgumentException("A migration edge can only be registered once.", nameof(steps));
            }
        }

        _steps = indexed;
    }

    /// <summary>
    ///     Returns a new immutable <see cref="SaveMigrationGraph" /> containing all existing edges plus the specified
    ///     synchronous in-place conversion step.
    /// </summary>
    /// <param name="fromVersion">Positive source schema version.</param>
    /// <param name="toVersion">Different positive destination schema version.</param>
    /// <param name="description">Human-readable conversion/loss explanation.</param>
    /// <param name="convertInPlace">Synchronous in-place JSON transformation callback.</param>
    /// <param name="isLossy">Whether confirmation is required even for an upward conversion.</param>
    /// <returns>A new <see cref="SaveMigrationGraph" /> including the registered in-place step.</returns>
    public SaveMigrationGraph WithInPlaceStep(
        int fromVersion,
        int toVersion,
        string description,
        Func<JsonObject, JsonObject> convertInPlace,
        bool isLossy = false)
    {
        var step = SaveMigrationStep.InPlace(fromVersion, toVersion, description, convertInPlace, isLossy);
        return new SaveMigrationGraph(_steps.Values.Append(step));
    }

    /// <summary>Plans a deterministic monotonic conversion without running any callbacks.</summary>
    /// <param name="fromVersion">Source version.</param>
    /// <param name="toVersion">Target version.</param>
    /// <param name="versionPath">Optional complete path including source and target.</param>
    /// <returns>Immutable selected conversion edges.</returns>
    public IReadOnlyList<SaveMigrationStep> Plan(int fromVersion, int toVersion, IReadOnlyList<int>? versionPath = null)
    {
        if (fromVersion < 1 || toVersion < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(fromVersion));
        }

        if (versionPath is not null)
        {
            return ResolveExplicitPath(fromVersion, toVersion, versionPath);
        }

        if (fromVersion == toVersion)
        {
            return [];
        }

        if (!TryFindShortestPath(fromVersion, toVersion, out var shortestPath, out var failureReason))
        {
            throw new InvalidOperationException(failureReason);
        }

        return ResolveExplicitPath(fromVersion, toVersion, shortestPath);
    }

    /// <summary>
    ///     Attempts to plan a deterministic monotonic conversion without throwing on missing, invalid, or ambiguous paths.
    /// </summary>
    /// <param name="fromVersion">Source version.</param>
    /// <param name="toVersion">Target version.</param>
    /// <param name="plan">
    ///     When this method returns <see langword="true" />, receives the immutable selected conversion edges;
    ///     otherwise receives an empty list.
    /// </param>
    /// <param name="versionPath">Optional complete explicit path including source and target.</param>
    /// <returns><see langword="true" /> when a unique valid monotonic route was resolved; otherwise <see langword="false" />.</returns>
    public bool TryPlan(
        int fromVersion,
        int toVersion,
        out IReadOnlyList<SaveMigrationStep> plan,
        IReadOnlyList<int>? versionPath = null) =>
        TryPlanCore(fromVersion, toVersion, versionPath, out plan, out _);

    /// <summary>Attempts to plan a route and returns a diagnostic reason when planning fails.</summary>
    internal bool TryPlanCore(
        int fromVersion,
        int toVersion,
        IReadOnlyList<int>? versionPath,
        out IReadOnlyList<SaveMigrationStep> plan,
        out string? failureReason)
    {
        if (fromVersion < 1 || toVersion < 1)
        {
            plan = [];
            failureReason = string.Create(
                CultureInfo.InvariantCulture,
                $"Migration versions must be positive (from: {fromVersion}, to: {toVersion}).");
            return false;
        }

        if (versionPath is not null)
        {
            return TryResolveExplicitPath(fromVersion, toVersion, versionPath, out plan, out failureReason);
        }

        if (fromVersion == toVersion)
        {
            plan = [];
            failureReason = null;
            return true;
        }

        if (!TryFindShortestPath(fromVersion, toVersion, out var shortestPath, out failureReason))
        {
            plan = [];
            return false;
        }

        return TryResolveExplicitPath(fromVersion, toVersion, shortestPath, out plan, out failureReason);
    }

    /// <summary>
    /// Visits each schema node once and counts shortest routes up to two. This avoids enumerating exponentially
    /// many paths in a branching schema DAG, including the important missing-target case.
    /// </summary>
    private bool TryFindShortestPath(
        int fromVersion,
        int toVersion,
        out ReadOnlyCollection<int> path,
        out string? failureReason)
    {
        var outgoing = _steps.Values.GroupBy(static edge => edge.FromVersion)
            .ToDictionary(static group => group.Key, static group => group.OrderBy(static edge => edge.ToVersion).ToArray());
        var distances = new Dictionary<int, int> { [fromVersion] = 0 };
        var routeCounts = new Dictionary<int, int> { [fromVersion] = 1 };
        var predecessor = new Dictionary<int, int>();
        var pending = new Queue<int>();
        pending.Enqueue(fromVersion);

        while (pending.TryDequeue(out var version))
        {
            if (version == toVersion)
            {
                break;
            }

            if (!outgoing.TryGetValue(version, out var edges))
            {
                continue;
            }

            ExpandVersionEdges(version, toVersion, edges, distances, routeCounts, predecessor, pending);
        }

        if (!routeCounts.TryGetValue(toVersion, out var count))
        {
            path = Array.AsReadOnly(Array.Empty<int>());
            failureReason = string.Create(
                CultureInfo.InvariantCulture,
                $"No migration path exists from {fromVersion} to {toVersion}.");
            return false;
        }

        if (count != 1)
        {
            path = Array.AsReadOnly(Array.Empty<int>());
            failureReason = "Migration path is ambiguous; supply an explicit version path.";
            return false;
        }

        var result = new List<int> { toVersion };
        while (result[^1] != fromVersion)
        {
            result.Add(predecessor[result[^1]]);
        }

        result.Reverse();
        path = result.AsReadOnly();
        failureReason = null;
        return true;
    }

    private static void ExpandVersionEdges(
        int version,
        int toVersion,
        SaveMigrationStep[] edges,
        Dictionary<int, int> distances,
        Dictionary<int, int> routeCounts,
        Dictionary<int, int> predecessor,
        Queue<int> pending)
    {
        foreach (var edge in edges)
        {
            if (!MovesToward(version, edge.ToVersion, toVersion))
            {
                continue;
            }

            var distance = distances[version] + 1;
            if (!distances.TryGetValue(edge.ToVersion, out var known))
            {
                distances.Add(edge.ToVersion, distance);
                routeCounts.Add(edge.ToVersion, routeCounts[version]);
                predecessor.Add(edge.ToVersion, version);
                pending.Enqueue(edge.ToVersion);
            }
            else if (known == distance)
            {
                routeCounts[edge.ToVersion] = Math.Min(2, routeCounts[edge.ToVersion] + routeCounts[version]);
            }
        }
    }

    /// <summary>Infers the highest declared destination schema version across registered edges, or <see langword="null" /> when empty.</summary>
    internal int? InferHighestTargetVersion()
    {
        if (_steps.Count == 0)
        {
            return null;
        }

        var highest = 0;
        foreach (var step in _steps.Values)
        {
            if (step.ToVersion > highest)
            {
                highest = step.ToVersion;
            }
        }

        return highest > 0 ? highest : null;
    }

    /// <summary>
    ///     Executes synchronous in-place migration steps directly on <paramref name="workingBlock" /> without cloning
    ///     or allocating <see cref="Task" /> instances.
    /// </summary>
    /// <param name="workingBlock">Caller-owned mutable versioned block.</param>
    /// <param name="path">Planned migration steps consisting exclusively of synchronous in-place steps.</param>
    /// <returns>The mutated <paramref name="workingBlock" /> updated to the destination version.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="workingBlock" /> or <paramref name="path" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    ///     A step is asynchronous, the source version mismatches, or a callback returns <see langword="null" />.
    /// </exception>
    public static SaveDataBlock ConvertInPlace(SaveDataBlock workingBlock, IReadOnlyList<SaveMigrationStep> path)
    {
        ArgumentNullException.ThrowIfNull(workingBlock);
        ArgumentNullException.ThrowIfNull(path);
        if (workingBlock.Data is null)
        {
            throw new InvalidOperationException("Migration source data cannot be null.");
        }

        var expectedVersion = workingBlock.Version;
        for (var i = 0; i < path.Count; i++)
        {
            var step = path[i];
            if (step is null || step.ConvertInPlace is null)
            {
                throw new InvalidOperationException(
                    "ConvertInPlace requires all planned steps to be synchronous in-place migrations.");
            }

            if (expectedVersion != step.FromVersion)
            {
                throw new InvalidOperationException("Migration source version changed.");
            }

            expectedVersion = step.ToVersion;
        }

        for (var i = 0; i < path.Count; i++)
        {
            ApplyInPlaceStep(workingBlock, path[i]);
        }

        return workingBlock;
    }

    /// <summary>Executes only the planned edges on private block copies and verifies every declared output version.</summary>
    /// <param name="source">Source versioned block.</param>
    /// <param name="path">Planned migration steps returned by <see cref="Plan" />.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A newly converted independent <see cref="SaveDataBlock" />.</returns>
    public static async Task<SaveDataBlock> ConvertAsync(SaveDataBlock source,
        IReadOnlyList<SaveMigrationStep> path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(path);
        var workingCopy = source.Clone();
        return await ConvertOwnedAsync(workingCopy, path, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    ///     Executes planned edges on a caller-owned <see cref="SaveDataBlock" /> without an upfront clone.
    ///     Synchronous in-place steps mutate <paramref name="workingBlock" /> directly with zero <see cref="Task" />
    ///     or deep-clone overhead.
    /// </summary>
    internal static ValueTask<SaveDataBlock> ConvertOwnedAsync(
        SaveDataBlock workingBlock,
        IReadOnlyList<SaveMigrationStep> path,
        CancellationToken cancellationToken = default)
    {
        for (var i = 0; i < path.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var step = path[i];
            if (step.ConvertInPlace is not null)
            {
                ApplyInPlaceStep(workingBlock, step);
                continue;
            }

            return ConvertRemainingAsync(workingBlock, path, i, cancellationToken);
        }

        return ValueTask.FromResult(workingBlock);
    }

    private static async ValueTask<SaveDataBlock> ConvertRemainingAsync(
        SaveDataBlock current,
        IReadOnlyList<SaveMigrationStep> path,
        int startIndex,
        CancellationToken cancellationToken)
    {
        for (var i = startIndex; i < path.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var step = path[i];
            if (step.ConvertInPlace is not null)
            {
                ApplyInPlaceStep(current, step);
                continue;
            }

            if (current.Version != step.FromVersion)
            {
                throw new InvalidOperationException("Migration source version changed.");
            }

            var converted = await step.ConvertAsync!(current.Clone(), cancellationToken).ConfigureAwait(false);
            if (converted is null || converted.Data is null || converted.Version != step.ToVersion)
            {
                throw new InvalidOperationException("A migration returned null data or the wrong declared version.");
            }

            current = converted.Clone();
        }

        return current;
    }

    private static void ApplyInPlaceStep(SaveDataBlock current, SaveMigrationStep step)
    {
        if (current.Version != step.FromVersion)
        {
            throw new InvalidOperationException("Migration source version changed.");
        }

        var convertedData = step.ConvertInPlace!(current.Data)
            ?? throw new InvalidOperationException("A migration returned null data or the wrong declared version.");

        current.Data = convertedData;
        current.Version = step.ToVersion;
    }

    /// <summary>Validates every explicit edge instead of treating a caller-selected route as trusted configuration.</summary>
    private ReadOnlyCollection<SaveMigrationStep> ResolveExplicitPath(int fromVersion, int toVersion, IReadOnlyList<int> versions)
    {
        if (!TryResolveExplicitPath(fromVersion, toVersion, versions, out var resolved, out var reason))
        {
            throw new ArgumentException(reason, nameof(versions));
        }

        return (ReadOnlyCollection<SaveMigrationStep>)resolved;
    }

    private bool TryResolveExplicitPath(
        int fromVersion,
        int toVersion,
        IReadOnlyList<int> versions,
        out IReadOnlyList<SaveMigrationStep> resolved,
        out string? failureReason)
    {
        if (versions.Count == 0 || versions[0] != fromVersion || versions[^1] != toVersion)
        {
            resolved = [];
            failureReason = "An explicit path must include the source and target versions.";
            return false;
        }

        var result = new List<SaveMigrationStep>(Math.Max(0, versions.Count - 1));
        for (var index = 1; index < versions.Count; index++)
        {
            if (!MovesToward(versions[index - 1], versions[index], toVersion) ||
                !_steps.TryGetValue((versions[index - 1], versions[index]), out var step))
            {
                resolved = [];
                failureReason = "An explicit path contains an undeclared or non-monotonic edge.";
                return false;
            }

            result.Add(step);
        }

        resolved = result.AsReadOnly();
        failureReason = null;
        return true;
    }

    /// <summary>Restricts conversion to progress toward the target without overshooting or reversing direction.</summary>
    private static bool MovesToward(int from, int to, int target) =>
        target > from ? to > from && to <= target : to < from && to >= target;
}
