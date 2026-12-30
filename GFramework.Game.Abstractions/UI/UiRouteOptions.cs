// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;

namespace GFramework.Game.Abstractions.UI;

/// <summary>
/// Declares a route's presentation and interaction policy once, independently of its native view.
/// Higher layers appear above lower layers; newer instances win within a layer. Visual order does not imply modality.
/// </summary>
public sealed record UiRouteOptions
{
    /// <summary>Gets whether the route is a page or an independent window.</summary>
    public UiRouteKind Kind { get; init; } = UiRouteKind.Page;
    /// <summary>Gets the visual layer; higher values appear above lower values.</summary>
    public int Layer
    {
        get; init;
    }
    /// <summary>Gets whether lower visible views lose interaction while this view is open.</summary>
    public bool Modal
    {
        get; init;
    }
    /// <summary>Gets whether visible instances prevent gameplay pointer input.</summary>
    public bool BlocksWorldPointerInput
    {
        get; init;
    }
    /// <summary>Gets whether visible instances prevent gameplay action input.</summary>
    public bool BlocksWorldActionInput
    {
        get; init;
    }
    /// <summary>Gets semantic actions captured by this route. Cancel defaults to normal back behavior.</summary>
    public UiInputActionMask CapturedActions { get; init; } = UiInputActionMask.Cancel;
    /// <summary>Gets whether visibility owns a pause request, released when hidden or closed.</summary>
    public bool PauseWhileVisible
    {
        get; init;
    }
    /// <summary>Gets the group affected by the optional pause request.</summary>
    public PauseGroup PauseGroup { get; init; } = PauseGroup.Global;
    /// <summary>Gets whether the native view should continue processing while gameplay is paused.</summary>
    public bool ContinueProcessingWhenPaused { get; init; } = true;
    /// <summary>Gets whether a window route may have multiple instances. Page pushes always create history entries.</summary>
    public bool AllowMultiple
    {
        get; init;
    }
    /// <summary>Gets whether the default back operation may close this view.</summary>
    public bool AllowBack { get; init; } = true;
    /// <summary>
    ///     Gets whether this route may be opened either as a <see cref="UiRouteKind.Page" /> (via Push/Replace)
    ///     or as an independent <see cref="UiRouteKind.Window" /> (via Show) without registering duplicate routes.
    /// </summary>
    public bool AllowFlexiblePresentation
    {
        get; init;
    }

    /// <summary>
    ///     Gets whether closing or popping this route retains its underlying native view instance hidden in memory
    ///     instead of disposing/freeing it, allowing subsequent opens to reuse the same instance.
    /// </summary>
    public bool RetainInstance
    {
        get; init;
    }

    /// <summary>
    ///     Gets an optional per-route override controlling whether a backdrop scrim is rendered behind this view.
    ///     When <see langword="null" />, the host defaults to showing a scrim whenever <see cref="Modal" /> is <see langword="true" />.
    /// </summary>
    public bool? ShowScrim
    {
        get; init;
    }

    /// <summary>
    ///     Gets an optional per-route override controlling whether clicking the backdrop scrim dismisses this view.
    ///     When <see langword="null" />, the host's default scrim-dismiss setting is used.
    /// </summary>
    public bool? DismissOnScrimClick
    {
        get; init;
    }

    /// <summary>
    ///     Gets whether this route represents a persistent gameplay overlay (such as a HUD or status layer) that
    ///     survives page transitions (<c>PushAsync</c>/<c>ReplaceAsync</c>) and standard <c>ClearAsync()</c> calls
    ///     until explicitly closed via <c>CloseAsync</c>, <c>ClearAsync(includePersistentOverlays: true)</c>, or <c>StopAsync</c>.
    ///     Requires <see cref="Kind" /> to be <see cref="UiRouteKind.Window" /> (non-page); configuring
    ///     <see cref="PersistentOverlay" /> on a <see cref="UiRouteKind.Page" /> route is rejected with <see cref="ArgumentException" />.
    /// </summary>
    public bool PersistentOverlay
    {
        get; init;
    }
}
