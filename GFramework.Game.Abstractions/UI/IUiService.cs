// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.UI;

/// <summary>
/// Owns UI state, guarded navigation, window order and cleanup independently of an engine or Architecture.
/// Mutations are serialized; lifecycle callbacks must not await another operation on this service.
/// </summary>
public interface IUiService : IAsyncDisposable
{
    /// <summary>Gets an immutable copy of committed state and operation diagnostics.</summary>
    UiSnapshot Snapshot
    {
        get;
    }

    /// <summary>
    ///     Occurs when the committed UI stack snapshot changes (including view mount/unmount, presentation recomputation,
    ///     busy transitions, and shutdown).
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "MA0046:Use EventHandler<T> to declare events",
        Justification = "Explicit immutable snapshot callback contract exposed for lightweight UI stack observers.")]
    event Action<UiStackSnapshot>? SnapshotChanged
    {
        add
        {
        }
        remove
        {
        }
    }

    /// <summary>Gets whether at least one open instance with the specified <paramref name="routeKey" /> exists on the stack.</summary>
    /// <param name="routeKey">Stable route key to query.</param>
    /// <returns><see langword="true" /> when an open instance matches <paramref name="routeKey" />; otherwise <see langword="false" />.</returns>
    bool IsOpen(string routeKey)
    {
        if (string.IsNullOrWhiteSpace(routeKey))
        {
            return false;
        }

        var views = Snapshot.Views;
        for (var i = 0; i < views.Count; i++)
        {
            if (string.Equals(views[i].RouteKey, routeKey, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
    /// <summary>Pushes a page, hiding the previous page while retaining its navigation history.</summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <param name="route">Registered page definition.</param>
    /// <param name="args">Factory arguments.</param>
    /// <param name="cancellationToken">Cancellation of admission and preparation.</param>
    /// <returns>Operation outcome and page identity.</returns>
    Task<UiOperationResult> PushAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken = default);
    /// <summary>Prepares a page, then replaces page history; independent windows remain open.</summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <param name="route">Registered page definition.</param>
    /// <param name="args">Factory arguments.</param>
    /// <param name="cancellationToken">Cancellation of admission and preparation.</param>
    /// <returns>Operation outcome and page identity.</returns>
    Task<UiOperationResult> ReplaceAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken = default);
    /// <summary>Shows an independent window, reusing the current instance unless multiple instances are enabled.</summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <param name="route">Registered window definition.</param>
    /// <param name="args">Factory arguments.</param>
    /// <param name="cancellationToken">Cancellation of admission and preparation.</param>
    /// <returns>Operation outcome and window identity.</returns>
    Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken = default);
    /// <summary>
    ///     Shows an independent window with optional per-open presentation overrides (layer, modality, pause, back behavior).
    /// </summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <param name="route">Registered window or flexible-presentation route definition.</param>
    /// <param name="args">Factory arguments.</param>
    /// <param name="openOptions">Optional per-open presentation overrides.</param>
    /// <param name="cancellationToken">Cancellation of admission and preparation.</param>
    /// <returns>Operation outcome and window identity.</returns>
    Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, UiOpenOptions? openOptions,
        CancellationToken cancellationToken = default);
    /// <summary>Shows a dialog and waits outside the mutation queue until it closes.</summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <typeparam name="TResult">Business result type.</typeparam>
    /// <param name="route">Registered dialog definition.</param>
    /// <param name="args">Factory arguments.</param>
    /// <param name="cancellationToken">Cancellation closes this dialog before cancelling the waiter.</param>
    /// <returns>Accepted business value or a dismissed result.</returns>
    Task<DialogResult<TResult>> ShowDialogAsync<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, TArgs args,
        CancellationToken cancellationToken = default);
    /// <summary>Closes one owned instance after its leave guards accept.</summary>
    /// <param name="handle">Instance owned by this service.</param>
    /// <param name="cancellationToken">Cancellation before cleanup starts.</param>
    /// <returns>Close outcome after cleanup.</returns>
    Task<UiOperationResult> CloseAsync(UiInstanceHandle handle, CancellationToken cancellationToken = default);
    /// <summary>Closes the frontmost open instance matching <paramref name="routeKey" /> after its leave guards accept.</summary>
    /// <param name="routeKey">Stable route key to close.</param>
    /// <param name="cancellationToken">Cancellation before cleanup starts.</param>
    /// <returns>Close outcome, or <see cref="UiOperationStatus.NoOp" /> when no matching instance is open.</returns>
    Task<UiOperationResult> CloseByRouteKeyAsync(string routeKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(routeKey))
        {
            return Task.FromResult(new UiOperationResult(UiOperationStatus.NoOp));
        }

        var views = Snapshot.Views;
        for (var i = views.Count - 1; i >= 0; i--)
        {
            if (string.Equals(views[i].RouteKey, routeKey, StringComparison.Ordinal))
            {
                return CloseAsync(views[i].Handle, cancellationToken);
            }
        }

        return Task.FromResult(new UiOperationResult(UiOperationStatus.NoOp));
    }
    /// <summary>
    ///     Mounts an externally created view (such as a scene-owned gameplay modal) directly onto the unified UI stack
    ///     without pre-registering a static route, so it shares modality barriers, pause policies, cancel routing, and focus restoration.
    /// </summary>
    /// <param name="view">Externally created view lease to mount.</param>
    /// <param name="options">Optional route options; defaults to a back-enabled modal window when <see langword="null" />.</param>
    /// <param name="cancellationToken">Cancellation of admission and preparation.</param>
    /// <returns>An async disposable mount handle whose disposal idempotently unmounts the view.</returns>
    Task<IAsyncDisposable> MountExternalViewAsync(
        IUiView view,
        UiRouteOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Mounting external views is not supported by this IUiService implementation.");
    /// <summary>
    ///     Mounts an externally created view directly onto the unified UI stack under an explicit <paramref name="routeKey" />
    ///     so callers can query <see cref="IsOpen(string)" /> or close it via <see cref="CloseByRouteKeyAsync(string, CancellationToken)" />.
    /// </summary>
    /// <param name="view">Externally created view lease to mount.</param>
    /// <param name="routeKey">Stable diagnostic and lookup key for the external view.</param>
    /// <param name="options">Optional route options; defaults to a back-enabled modal window when <see langword="null" />.</param>
    /// <param name="cancellationToken">Cancellation of admission and preparation.</param>
    /// <returns>An async disposable mount handle whose disposal idempotently unmounts the view.</returns>
    Task<IAsyncDisposable> MountExternalViewAsync(
        IUiView view,
        string routeKey,
        UiRouteOptions? options = null,
        CancellationToken cancellationToken = default) =>
        MountExternalViewAsync(view, options, cancellationToken);
    /// <summary>Closes the top back-enabled window, then the top back-enabled page when no window exists.</summary>
    /// <param name="cancellationToken">Cancellation before cleanup starts.</param>
    /// <returns>Back outcome.</returns>
    Task<UiOperationResult> BackAsync(CancellationToken cancellationToken = default);
    /// <summary>Closes every non-persistent view only if all leave guards accept; routes marked <see cref="UiRouteOptions.PersistentOverlay" /> survive unless explicitly cleared.</summary>
    /// <param name="cancellationToken">Cancellation before cleanup starts.</param>
    /// <returns>Clear outcome.</returns>
    Task<UiOperationResult> ClearAsync(CancellationToken cancellationToken = default);
    /// <summary>
    ///     Closes open views after leave guards accept, optionally including routes marked with
    ///     <see cref="UiRouteOptions.PersistentOverlay" />.
    /// </summary>
    /// <param name="includePersistentOverlays">
    ///     When <see langword="true" />, also closes persistent gameplay overlays; when <see langword="false" />, preserves them.
    /// </param>
    /// <param name="cancellationToken">Cancellation before cleanup starts.</param>
    /// <returns>Clear outcome.</returns>
    Task<UiOperationResult> ClearAsync(bool includePersistentOverlays, CancellationToken cancellationToken = default) =>
        ClearAsync(cancellationToken);
    /// <summary>Dispatches to the highest eligible capturing view, using normal back behavior for unhandled Cancel.</summary>
    /// <param name="action">Semantic action.</param>
    /// <param name="cancellationToken">Cancellation of dispatch.</param>
    /// <returns>Whether any view captured the action.</returns>
    Task<bool> DispatchActionAsync(UiInputAction action, CancellationToken cancellationToken = default);
    /// <summary>Closes admission, joins accepted work, then cleans all instances without guards. Repeated calls share one result.</summary>
    /// <returns>Completion of cleanup.</returns>
    Task StopAsync();
}
