// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.UI;

/// <summary>
///     An immutable snapshot of the unified UI stack state published via <see cref="IUiService.SnapshotChanged" />,
///     safe to inspect from any thread without touching native UI nodes.
/// </summary>
/// <param name="Views">Open views ordered ascending by <c>(Layer, Order)</c>.</param>
/// <param name="IsBusy">Whether a queued mutation operation is currently executing.</param>
/// <param name="IsStopping">Whether service shutdown has closed admission.</param>
public sealed record UiStackSnapshot(IReadOnlyList<UiViewSnapshot> Views, bool IsBusy, bool IsStopping)
{
    /// <summary>Gets whether any visible view blocks gameplay pointer input.</summary>
    public bool BlocksWorldPointerInput => Views.Any(static view => view.Visible && view.Options.BlocksWorldPointerInput);

    /// <summary>Gets whether any visible view blocks gameplay action input.</summary>
    public bool BlocksWorldActionInput => Views.Any(static view => view.Visible && view.Options.BlocksWorldActionInput);

    /// <summary>Gets whether at least one visible modal view is currently open on the stack.</summary>
    public bool HasModal => Views.Any(static view => view.Visible && view.Options.Modal);

    /// <summary>Gets the frontmost visible view on the stack, or <see langword="null" /> when no view is visible.</summary>
    public UiViewSnapshot? TopVisibleView
    {
        get
        {
            for (var i = Views.Count - 1; i >= 0; i--)
            {
                if (Views[i].Visible)
                {
                    return Views[i];
                }
            }

            return null;
        }
    }

    /// <summary>Creates a <see cref="UiStackSnapshot" /> from an existing <see cref="UiSnapshot" />.</summary>
    /// <param name="snapshot">Source UI snapshot.</param>
    /// <returns>Equivalent immutable stack snapshot.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="snapshot" /> is <see langword="null" />.</exception>
    public static UiStackSnapshot FromSnapshot(UiSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return new UiStackSnapshot(snapshot.Views, snapshot.IsBusy, snapshot.IsStopping);
    }

    /// <summary>Converts this stack snapshot into a <see cref="UiSnapshot" />.</summary>
    /// <returns>Equivalent <see cref="UiSnapshot" />.</returns>
    public UiSnapshot ToUiSnapshot() => new(Views, IsBusy, IsStopping);
}
