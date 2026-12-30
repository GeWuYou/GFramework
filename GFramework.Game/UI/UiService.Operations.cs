// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Game.Abstractions.UI;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.UI;

/// <summary>Implements preparation, commit and best-effort cleanup on the service's host dispatcher.</summary>
public sealed partial class UiService
{
    /// <summary>Mounts an externally created view into the unified stack as a non-retained window.</summary>
    private async Task<IAsyncDisposable> MountExternalCoreAsync(
        IUiView view,
        string? explicitRouteKey,
        UiRouteOptions? options,
        CancellationToken cancellationToken)
    {
        if (_entries.Exists(entry => ReferenceEquals(entry.View, view)))
        {
            throw new InvalidOperationException("The external UI view is already mounted on this service.");
        }

        var effectiveOptions = BuildExternalRouteOptions(options);
        if (effectiveOptions.PauseWhileVisible && _pause is null)
        {
            throw new InvalidOperationException("Mounting an external UI view with PauseWhileVisible requires a pause manager.");
        }

        var identity = new UiInstanceHandle(_serviceId, ++_nextId);
        var routeKey = explicitRouteKey ?? string.Create(CultureInfo.InvariantCulture, $"external:{identity.InstanceId}");
        foreach (var guard in _guards)
        {
            if (!await guard.CanOpenAsync(routeKey, cancellationToken).ConfigureAwait(true))
            {
                return NoOpAsyncDisposable.Instance;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        var registration = new UiRegistration(
            routeKey,
            view,
            effectiveOptions,
            (_, _, _, _, _) => Task.FromResult(view));

        if (view is IUiOptionsAwareView configurable)
        {
            configurable.ApplyEffectiveOptions(effectiveOptions);
        }

        var entry = new Entry(identity, registration, effectiveOptions, view, identity.InstanceId, dialog: null);
        return await AttachAndOpenExternalEntryAsync(entry, routeKey, cancellationToken).ConfigureAwait(true);
    }

    private async Task<IAsyncDisposable> AttachAndOpenExternalEntryAsync(
        Entry entry,
        string routeKey,
        CancellationToken cancellationToken)
    {
        try
        {
            entry.View.SetVisible(visible: false);
            entry.FocusBookmark = _host.CaptureFocus();
            _host.Attach(entry.View, entry.Options.Layer, entry.Order);
            await entry.View.OpenAsync(cancellationToken).ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            entry.View.SetActive(active: false);

            _entries.Add(entry);
            RecomputePresentation();
            if (entry.Active)
            {
                _host.Focus(entry.View);
            }

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Mounted external UI view {RouteKey}, instance {InstanceId}", routeKey, entry.Handle.InstanceId);
            }

            return new ExternalViewMountHandle(this, entry.Handle);
        }
        catch (Exception failure)
        {
            _entries.Remove(entry);
            var errors = new List<Exception> { failure };
            await CleanupEntryAsync(entry, errors).ConfigureAwait(true);
            TryAction(RecomputePresentation, errors);
            ThrowOperationFailure(failure, errors);
            throw;
        }
    }

    private static UiRouteOptions BuildExternalRouteOptions(UiRouteOptions? options)
    {
        var baseOptions = options ?? new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            Modal = true,
            AllowBack = true,
            BlocksWorldPointerInput = true,
            BlocksWorldActionInput = true,
            CapturedActions = UiInputActionMask.Cancel,
        };
        return baseOptions with
        {
            Kind = UiRouteKind.Window,
            RetainInstance = false,
        };
    }

    /// <summary>Unmounts an externally mounted view on handle disposal without failing if already closed or stopping.</summary>
    private async ValueTask UnmountExternalViewAsync(UiInstanceHandle handle)
    {
        if (IsOwnAction(handle))
        {
            _ = await RunOwnActionCloseAsync(async () =>
            {
                if (Find(handle) is not { } ownEntry)
                {
                    return new UiOperationResult(UiOperationStatus.NoOp);
                }

                await CloseEntryAsync(ownEntry).ConfigureAwait(true);
                return new UiOperationResult(UiOperationStatus.Applied, handle);
            }, CancellationToken.None).ConfigureAwait(false);
            return;
        }

        try
        {
            await QueueAsync(async ct =>
            {
                if (Find(handle) is { } entry)
                {
                    await CloseEntryAsync(entry, cancelled: ct).ConfigureAwait(true);
                }

                return true;
            }, CancellationToken.None).ConfigureAwait(false);
        }
        catch (ObjectDisposedException)
        {
            // Service shutdown already detached and cleaned up all open entries.
        }
    }

    private sealed class ExternalViewMountHandle(UiService service, UiInstanceHandle handle) : IAsyncDisposable
    {
        private int _disposed;

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return ValueTask.CompletedTask;
            }

            return service.UnmountExternalViewAsync(handle);
        }
    }

    private sealed class NoOpAsyncDisposable : IAsyncDisposable
    {
        /// <summary>Gets the shared completed async disposable instance.</summary>
        public static readonly NoOpAsyncDisposable Instance = new();

        /// <inheritdoc />
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    /// <summary>Prepares a target before changing page history or native interaction.</summary>
    private async Task<UiOperationResult> OpenCoreAsync(UiRegistration route, UiRouteOptions effectiveOptions, object? args, bool replace,
        CancellationToken cancellationToken)
    {
        var existing = effectiveOptions.Kind != UiRouteKind.Window || effectiveOptions.AllowMultiple ? null :
            _entries.LastOrDefault(entry =>
                entry.Options.Kind == UiRouteKind.Window &&
                string.Equals(entry.Route.Key, route.Key, StringComparison.Ordinal));
        if (existing is not null && !replace)
        {
            // Window reuse preserves its original arguments and lease while bringing that instance to the front.
            existing.Order = ++_nextId;
            _host.Attach(existing.View, existing.Options.Layer, existing.Order);
            RecomputePresentation();
            if (existing.Active)
                _host.Focus(existing.View);
            return new UiOperationResult(UiOperationStatus.NoOp, existing.Handle);
        }

        ValidateRetainedOpenConstraints(route, effectiveOptions);

        foreach (var guard in _guards)
        {
            if (!await guard.CanOpenAsync(route.Key, cancellationToken).ConfigureAwait(true))
                return new UiOperationResult(UiOperationStatus.Rejected);
        }
        var replacedPages = replace ? [.. _entries.Where(static entry => entry.Options.Kind == UiRouteKind.Page)]
            : Array.Empty<Entry>();
        if (!await CanCloseAllAsync(replacedPages, cancellationToken).ConfigureAwait(true))
            return new UiOperationResult(UiOperationStatus.Rejected);
        cancellationToken.ThrowIfCancellationRequested();

        var entry = await PrepareAsync(route, effectiveOptions, args, cancellationToken).ConfigureAwait(true);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (replacedPages.Length != 0)
                await CloseAllCoreAsync(replacedPages).ConfigureAwait(true);
            _entries.Add(entry);
            RecomputePresentation();
            if (entry.Active)
                _host.Focus(entry.View);
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Opened UI route {RouteKey}, instance {InstanceId}", route.Key, entry.Handle.InstanceId);
            }
            return new UiOperationResult(UiOperationStatus.Applied, entry.Handle);
        }
        catch (Exception failure)
        {
            _entries.Remove(entry);
            var errors = new List<Exception> { failure };
            await CleanupEntryAsync(entry, errors).ConfigureAwait(true);
            TryAction(RecomputePresentation, errors);
            ThrowOperationFailure(failure, errors);
            throw;
        }
    }

    /// <summary>Mounts a hidden lease and opens it before publishing any navigation state.</summary>
    private async Task<Entry> PrepareAsync(UiRegistration route, UiRouteOptions effectiveOptions, object? args, CancellationToken cancellationToken)
    {
        var identity = new UiInstanceHandle(_serviceId, ++_nextId);
        var (view, reusedRetained) = await AcquireViewAsync(route, effectiveOptions, args, identity, cancellationToken)
            .ConfigureAwait(true);

        if (view is IUiOptionsAwareView configurable)
        {
            configurable.ApplyEffectiveOptions(effectiveOptions);
        }

        var entry = new Entry(identity, route, effectiveOptions, view, identity.InstanceId, route.CreateDialog?.Invoke());
        try
        {
            if (reusedRetained && route.Rebind is not null)
            {
                await route.Rebind(view, args, identity, this, cancellationToken).ConfigureAwait(true);
                cancellationToken.ThrowIfCancellationRequested();
            }

            view.SetVisible(visible: false);
            entry.FocusBookmark = _host.CaptureFocus();
            _host.Attach(view, effectiveOptions.Layer, entry.Order);
            await view.OpenAsync(cancellationToken).ConfigureAwait(true);
            cancellationToken.ThrowIfCancellationRequested();
            // Native attachment/readiness and opening may create children. Disable their authored input only after
            // preparation, before computing modal eligibility, without issuing duplicate lifecycle transitions.
            view.SetActive(active: false);
            return entry;
        }
        catch (Exception failure)
        {
            var errors = new List<Exception> { failure };
            await CleanupEntryAsync(entry, errors, disposeRetained: !reusedRetained).ConfigureAwait(true);
            ThrowOperationFailure(failure, errors);
            throw;
        }
    }

    private async Task<(IUiView View, bool ReusedRetained)> AcquireViewAsync(
        UiRegistration route,
        UiRouteOptions effectiveOptions,
        object? args,
        UiInstanceHandle identity,
        CancellationToken cancellationToken)
    {
        if (effectiveOptions.RetainInstance)
        {
            _activeRetainedHandles[route.Key] = identity;
        }

        if (effectiveOptions.RetainInstance &&
            _retainedViews.TryGetValue(route.Key, out var retainedView) &&
            retainedView.IsAlive)
        {
            _retainedViews.Remove(route.Key);
            return (retainedView, ReusedRetained: true);
        }

        _retainedViews.Remove(route.Key);
        try
        {
            var created = await route.Create(args, identity, this,
                (value, ct) => CompleteDialogAsync(identity, value, ct), cancellationToken).ConfigureAwait(true)
                ?? throw new InvalidOperationException($"Factory for UI route '{route.Key}' returned null.");
            if (effectiveOptions.RetainInstance)
            {
                _openedRetainedRoutes.Add(route.Key);
            }

            return (created, ReusedRetained: false);
        }
        catch
        {
            ClearActiveRetainedHandle(route.Key, identity);
            throw;
        }
    }

    /// <summary>Checks every leave guard before changing any member of a multi-view operation.</summary>
    private async Task<bool> CanCloseAllAsync(IEnumerable<Entry> entries, CancellationToken cancellationToken)
    {
        foreach (var entry in entries)
        {
            foreach (var guard in _guards)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!await guard.CanCloseAsync(ToSnapshot(entry), cancellationToken).ConfigureAwait(true))
                    return false;
            }
        }
        return true;
    }

    private void ValidateRetainedOpenConstraints(UiRegistration route, UiRouteOptions effectiveOptions)
    {
        if (!effectiveOptions.RetainInstance)
        {
            return;
        }

        if (effectiveOptions.AllowMultiple)
        {
            throw new InvalidOperationException(
                $"UI route '{route.Key}' cannot enable both RetainInstance and AllowMultiple.");
        }

        if (route.CreateDialog is not null)
        {
            throw new InvalidOperationException(
                $"Dialog UI route '{route.Key}' cannot enable RetainInstance because dialog completions are scoped to a single open.");
        }

        if (_entries.Exists(entry => string.Equals(entry.Route.Key, route.Key, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                $"Retained UI route '{route.Key}' is already open on the stack.");
        }
    }

    /// <summary>Applies guarded close once; cleanup after admission is intentionally uncancelled.</summary>
    private async Task<UiOperationResult> CloseGuardedAsync(Entry? entry, bool accepted, object? value,
        CancellationToken cancellationToken)
    {
        if (entry is null)
            return new UiOperationResult(UiOperationStatus.NoOp);
        if (!await CanCloseAllAsync([entry], cancellationToken).ConfigureAwait(true))
            return new UiOperationResult(UiOperationStatus.Rejected, entry.Handle);
        cancellationToken.ThrowIfCancellationRequested();
        await CloseEntryAsync(entry, accepted, value, disposeRetained: false, cancellationToken).ConfigureAwait(true);
        return new UiOperationResult(UiOperationStatus.Applied, entry.Handle);
    }

    /// <summary>Selects one frontmost return target, skipping HUDs while respecting a non-backable modal barrier.</summary>
    private Task<UiOperationResult> BackCoreAsync(CancellationToken cancellationToken)
    {
        foreach (var window in InFrontOrder().Where(entry => entry.Visible && entry.Options.Kind == UiRouteKind.Window))
        {
            if (window.Options.AllowBack)
                return CloseGuardedAsync(window, accepted: false, value: null, cancellationToken);
            if (window.Options.Modal)
                return Task.FromResult(new UiOperationResult(UiOperationStatus.NoOp, window.Handle));
        }
        var front = _entries.LastOrDefault(static entry => entry.Options.Kind == UiRouteKind.Page);
        if (front is null || !front.Options.AllowBack)
            return Task.FromResult(new UiOperationResult(UiOperationStatus.NoOp, front?.Handle));
        return CloseGuardedAsync(front, accepted: false, value: null, cancellationToken);
    }

    /// <summary>Creates a view context for a retained route whose <see cref="UiViewContext.CloseAsync" /> always targets the currently active open handle.</summary>
    /// <param name="routeKey">Stable retained route key.</param>
    /// <param name="handle">Handle created for the current open.</param>
    /// <returns>View context bound to the route's live active handle.</returns>
    internal UiViewContext CreateRetainedViewContext(string routeKey, UiInstanceHandle handle) =>
        new(handle, ct => CloseActiveRetainedRouteAsync(routeKey, ct));

    /// <summary>Closes the currently open instance of a retained route, or returns NoOp when already hidden/closed.</summary>
    private Task<UiOperationResult> CloseActiveRetainedRouteAsync(string routeKey, CancellationToken cancellationToken)
    {
        if (TryGetOwnActionHandle(out var ownHandle) &&
            _activeRetainedHandles.TryGetValue(routeKey, out var activeHandle) &&
            activeHandle == ownHandle)
        {
            return RunOwnActionCloseAsync(
                () => CloseGuardedAsync(Find(activeHandle), accepted: false, value: null, cancellationToken),
                cancellationToken);
        }

        return QueueAsync(
            ct => _activeRetainedHandles.TryGetValue(routeKey, out var currentHandle)
                ? CloseGuardedAsync(Find(currentHandle), accepted: false, value: null, ct)
                : Task.FromResult(new UiOperationResult(UiOperationStatus.NoOp)),
            cancellationToken);
    }

    private void ClearActiveRetainedHandle(string routeKey, UiInstanceHandle handle)
    {
        if (_activeRetainedHandles.TryGetValue(routeKey, out var current) && current == handle)
        {
            _activeRetainedHandles.Remove(routeKey);
        }
    }

    /// <summary>Queues dialog business completion like every other state mutation.</summary>
    internal Task<UiOperationResult> CompleteDialogAsync(UiInstanceHandle handle, object? value,
        CancellationToken cancellationToken)
    {
        Task<UiOperationResult> Complete(CancellationToken token)
        {
            var entry = Find(handle);
            if (entry is not null && entry.Dialog is null)
                throw new InvalidOperationException("The target UI instance is not a dialog.");
            return CloseGuardedAsync(entry, accepted: true, value, token);
        }
        return IsOwnAction(handle)
            ? RunOwnActionCloseAsync(() => Complete(cancellationToken), cancellationToken)
            : QueueAsync(Complete, cancellationToken);
    }

    /// <summary>Removes tracking before callbacks, then restores remaining native and pause state.</summary>
    private async Task CloseEntryAsync(Entry entry, bool accepted = false, object? value = null,
        bool disposeRetained = false, CancellationToken cancelled = default)
    {
        _entries.Remove(entry);
        var errors = new List<Exception>();
        await CleanupEntryAsync(entry, errors, disposeRetained).ConfigureAwait(true);
        TryAction(RecomputePresentation, errors);
        if (entry.Active || entry.Options.Modal)
        {
            TryAction(() => RestoreOrFallbackFocus(entry.FocusBookmark), errors);
        }
        if (errors.Count != 0)
        {
            var exception = new AggregateException("UI close failed after owned resources were reclaimed.", errors);
            entry.Dialog?.Fail(exception);
            throw exception;
        }
        if (cancelled.IsCancellationRequested)
            entry.Dialog?.Cancel(cancelled);
        else
            entry.Dialog?.Finish(accepted, value);
    }

    /// <summary>Restores the closed view's bookmark when still focusable; otherwise falls back to the frontmost active view.</summary>
    private void RestoreOrFallbackFocus(object? bookmark)
    {
        if (bookmark is not null)
        {
            _host.RestoreFocus(bookmark);
        }

        if (_host.CaptureFocus() is null)
        {
            var topActive = InFrontOrder().FirstOrDefault(static item => item.Active);
            if (topActive is not null)
            {
                _host.Focus(topActive.View);
            }
        }
    }

    /// <summary>Cleans every requested instance even if a preceding callback or native release fails.</summary>
    private async Task CloseAllCoreAsync(IEnumerable<Entry> entries, bool disposeRetained = false)
    {
        var errors = new List<Exception>();
        foreach (var entry in entries.OrderByDescending(static item => item.Order))
        {
            try
            {
                await CloseEntryAsync(entry, disposeRetained: disposeRetained).ConfigureAwait(true);
            }
            catch (Exception exception)
            {
                errors.Add(exception);
            }
        }
        if (errors.Count != 0)
            throw new AggregateException("One or more UI views failed during cleanup.", errors);
    }

    /// <summary>Detaches and disposes all hidden retained views and any never-opened owned retained registrations when the service shuts down.</summary>
    private async Task DisposeRetainedViewsAsync()
    {
        var errors = new List<Exception>();
        if (_retainedViews.Count != 0)
        {
            var retained = _retainedViews.Values.ToArray();
            _retainedViews.Clear();
            foreach (var view in retained)
            {
                TryAction(() => _host.Detach(view), errors);
                try
                {
                    await view.DisposeAsync().ConfigureAwait(true);
                }
                catch (Exception exception)
                {
                    errors.Add(exception);
                }
            }
        }

        foreach (var registration in _registrations.Values)
        {
            if (!registration.Options.RetainInstance)
            {
                continue;
            }

            if (registration.DisposeUnused is { } disposeUnused &&
                _openedRetainedRoutes.Add(registration.Key))
            {
                try
                {
                    await disposeUnused(CancellationToken.None).ConfigureAwait(true);
                }
                catch (Exception exception)
                {
                    errors.Add(exception);
                }
            }

            if (registration.DisposeOnStop is { } disposeOnStop &&
                _disposedOnStopRoutes.Add(registration.Key))
            {
                try
                {
                    await disposeOnStop(CancellationToken.None).ConfigureAwait(true);
                }
                catch (Exception exception)
                {
                    errors.Add(exception);
                }
            }
        }

        if (errors.Count != 0)
        {
            throw new AggregateException("One or more retained UI views failed during shutdown.", errors);
        }
    }

    /// <summary>Attempts all cleanup phases exactly once, including when opening only partially succeeded.</summary>
    private async Task CleanupEntryAsync(Entry entry, List<Exception> errors, bool disposeRetained = false)
    {
        if (entry.Released)
            return;
        entry.Released = true;
        if (entry.Options.RetainInstance)
        {
            ClearActiveRetainedHandle(entry.Route.Key, entry.Handle);
        }

        TryAction(() => entry.View.SetActive(active: false), errors);
        TryAction(() => entry.View.SetVisible(visible: false), errors);
        try
        {
            await entry.View.CloseAsync(CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            errors.Add(exception);
        }

        TryAction(() => ReleasePause(entry), errors);
        if (entry.Options.RetainInstance && !disposeRetained && entry.View.IsAlive)
        {
            // 保留实例仅隐藏并挂起交互，保留宿主挂载与节点树状态以供下次复用，避免 Pop 触发 QueueFree/Dispose。
            _retainedViews[entry.Route.Key] = entry.View;
            return;
        }

        TryAction(() => _host.Detach(entry.View), errors);
        try
        {
            await entry.View.DisposeAsync().ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            errors.Add(exception);
        }
    }

    /// <summary>Calculates page visibility, modal interaction barriers and pause requests from one committed state.</summary>
    private void RecomputePresentation()
    {
        var page = _entries.LastOrDefault(static entry => entry.Options.Kind == UiRouteKind.Page);
        var blocked = false;
        foreach (var entry in InFrontOrder())
        {
            var visible = entry.Options.Kind == UiRouteKind.Window || ReferenceEquals(entry, page);
            var active = visible && !blocked && entry.View.IsAlive;
            if (entry.Visible != visible)
            {
                entry.View.SetVisible(visible);
                entry.Visible = visible;
            }
            if (entry.Active != active)
            {
                entry.View.SetActive(active);
                entry.Active = active;
            }
            if (visible && entry.Options.PauseWhileVisible && entry.PauseToken is null)
                entry.PauseToken = _pause!.Push($"UI:{entry.Route.Key}", entry.Options.PauseGroup);
            else if (!visible)
                ReleasePause(entry);
            if (visible && entry.Options.Modal)
                blocked = true;
        }
        PublishSnapshot();
    }

    /// <summary>Releases the token owned by this exact view, never another view's pause request.</summary>
    private void ReleasePause(Entry entry)
    {
        if (entry.PauseToken is not { } token)
            return;
        entry.PauseToken = null;
        _pause!.Pop(token);
    }

    /// <summary>Records cleanup errors while preserving later release attempts.</summary>
    private static void TryAction(Action action, List<Exception> errors)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            errors.Add(exception);
        }
    }

    /// <summary>Preserves standard cancellation when cleanup succeeded, while retaining additional cleanup failures.</summary>
    private static void ThrowOperationFailure(Exception failure, List<Exception> errors)
    {
        if (errors.Count > 1)
            throw new AggregateException("UI preparation failed after best-effort cleanup.", errors);
        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Copies current state without exposing mutable native objects or runtime collections.</summary>
    private static UiViewSnapshot ToSnapshot(Entry entry) =>
        new(entry.Handle, entry.Route.Key, entry.Options, entry.Visible, entry.Active);

    /// <summary>Holds exactly one view lease and its independent navigation, focus and pause responsibilities.</summary>
    private sealed class Entry(UiInstanceHandle handle, UiRegistration route, UiRouteOptions effectiveOptions, IUiView view, long order,
        IUiDialogCompletion? dialog)
    {
        /// <summary>Gets the instance identity.</summary>
        public UiInstanceHandle Handle { get; } = handle;
        /// <summary>Gets its registered definition.</summary>
        public UiRegistration Route { get; } = route;
        /// <summary>Gets effective immutable policies for this opened instance.</summary>
        public UiRouteOptions Options { get; } = effectiveOptions;
        /// <summary>Gets the owned view lease.</summary>
        public IUiView View { get; } = view;
        /// <summary>Gets or sets its presentation order.</summary>
        public long Order { get; set; } = order;
        /// <summary>Gets its optional typed dialog completion.</summary>
        public IUiDialogCompletion? Dialog { get; } = dialog;
        /// <summary>Gets or sets its committed visibility.</summary>
        public bool Visible
        {
            get; set;
        }
        /// <summary>Gets or sets its committed input eligibility.</summary>
        public bool Active
        {
            get; set;
        }
        /// <summary>Gets or sets whether cleanup already consumed the lease.</summary>
        public bool Released
        {
            get; set;
        }
        /// <summary>Gets or sets its pause token.</summary>
        public PauseToken? PauseToken
        {
            get; set;
        }
        /// <summary>Gets or sets its native focus restoration bookmark.</summary>
        public object? FocusBookmark
        {
            get; set;
        }
    }
}
