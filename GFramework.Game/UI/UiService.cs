// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.UI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Game.UI;

/// <summary>
/// Standalone UI runtime with explicit factories, host, dispatcher and optional pause manager.
/// The runtime owns view leases until close/stop; the host owns native mounting and focus. A task chain orders all
/// mutations, including dialog completion, while waiting for a user's dialog result never holds that chain.
/// </summary>
public sealed partial class UiService : IUiService
{
    private readonly Guid _serviceId = Guid.NewGuid();
    private readonly IReadOnlyDictionary<string, UiRegistration> _registrations;
    private readonly IUiHost _host;
    private readonly IGameDispatcher _dispatcher;
    private readonly IPauseStackManager? _pause;
    private readonly ILogger _logger;
    private readonly List<IUiGuard> _guards;
    private readonly List<Entry> _entries = [];
    private readonly Dictionary<string, IUiView> _retainedViews = new(StringComparer.Ordinal);
    private readonly Dictionary<string, UiInstanceHandle> _activeRetainedHandles = new(StringComparer.Ordinal);
    private readonly HashSet<string> _openedRetainedRoutes = new(StringComparer.Ordinal);
    private readonly HashSet<string> _disposedOnStopRoutes = new(StringComparer.Ordinal);
    private readonly AsyncLocal<bool> _executing = new();
    private readonly AsyncLocal<ActionScope?> _actionScope = new();
    private readonly System.Threading.Lock _queueLock = new();
    private Task _tail = Task.CompletedTask;
    private Task? _stopTask;
    private long _nextId;
    private volatile bool _stopping;
    private UiSnapshot _snapshot = new([], IsBusy: false, IsStopping: false);

    /// <summary>Creates an independent UI host. Dependencies are externally owned; view leases are service-owned.</summary>
    /// <param name="routes">Typed registration set copied for this service.</param>
    /// <param name="host">Native mounting and focus adapter.</param>
    /// <param name="dispatcher">Dispatcher used for every factory, lifecycle callback and host operation.</param>
    /// <param name="pause">Optional pause stack; required when a route requests pause.</param>
    /// <param name="logger">Optional standard diagnostic logger.</param>
    /// <param name="guards">Stable admission/close policies evaluated in enumeration order.</param>
    public UiService(UiRegistry routes, IUiHost host, IGameDispatcher dispatcher,
        IPauseStackManager? pause = null, ILogger<UiService>? logger = null, IEnumerable<IUiGuard>? guards = null)
    {
        ArgumentNullException.ThrowIfNull(routes);
        _registrations = routes.CopyRegistrations();
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _pause = pause;
        _logger = logger ?? NullLogger<UiService>.Instance;
        _guards = guards?.ToList() ?? [];
        if (_registrations.Values.Any(static registration => registration.Options.PauseWhileVisible) && pause is null)
            throw new ArgumentException("A pause manager is required by the registered UI pause policy.", nameof(pause));
    }

    /// <inheritdoc />
    public UiSnapshot Snapshot => Volatile.Read(ref _snapshot);

    /// <inheritdoc />
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "MA0046:Use EventHandler<T> to declare events",
        Justification = "Explicit immutable snapshot callback contract exposed for lightweight UI stack observers.")]
    public event Action<UiStackSnapshot>? SnapshotChanged;

    /// <inheritdoc />
    public bool IsOpen(string routeKey)
    {
        if (string.IsNullOrWhiteSpace(routeKey))
        {
            return false;
        }

        var normalizedKey = routeKey.Trim();
        var views = Snapshot.Views;
        for (var i = 0; i < views.Count; i++)
        {
            if (RouteKeyMatches(views[i].RouteKey, routeKey, normalizedKey))
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    public Task<UiOperationResult> PushAsync<TArgs>(UiRoute<TArgs> route, TArgs args,
        CancellationToken cancellationToken = default) =>
        QueueAsync(ct => OpenResolvedAsync(route, UiRouteKind.Page, args, replace: false, openOptions: null, ct), cancellationToken);

    /// <inheritdoc />
    public Task<UiOperationResult> ReplaceAsync<TArgs>(UiRoute<TArgs> route, TArgs args,
        CancellationToken cancellationToken = default) =>
        QueueAsync(ct => OpenResolvedAsync(route, UiRouteKind.Page, args, replace: true, openOptions: null, ct), cancellationToken);

    /// <inheritdoc />
    public Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args,
        CancellationToken cancellationToken = default) =>
        ShowAsync(route, args, openOptions: null, cancellationToken);

    /// <inheritdoc />
    public Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, UiOpenOptions? openOptions,
        CancellationToken cancellationToken = default) =>
        QueueAsync(ct => OpenResolvedAsync(route, UiRouteKind.Window, args, replace: false, openOptions, ct), cancellationToken);

    /// <inheritdoc />
    public async Task<DialogResult<TResult>> ShowDialogAsync<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route,
        TArgs args, CancellationToken cancellationToken = default)
    {
        UiDialogCompletion<TResult>? completion = null;
        UiInstanceHandle? handle = null;
        var opened = await QueueAsync(async ct =>
        {
            var (definition, effectiveOptions) = Resolve(route, UiRouteKind.Window, openOptions: null);
            if (definition.CreateDialog is null)
                throw new InvalidOperationException("Register a dialog with the typed dialog factory overload before showing it.");
            var result = await OpenCoreAsync(definition, effectiveOptions, args, replace: false, ct).ConfigureAwait(true);
            handle = result.Handle;
            if (handle is { } identity)
                completion = Find(identity)?.Dialog as UiDialogCompletion<TResult>
                    ?? throw new InvalidOperationException("The route was not registered as a typed dialog.");
            return result;
        }, cancellationToken).ConfigureAwait(false);
        if (opened.Status == UiOperationStatus.Rejected || completion is null || handle is null)
            return new DialogResult<TResult>(Accepted: false, default);

        var registration = cancellationToken.Register(() => RequestDialogCancellation(handle.Value, cancellationToken));

        // Observe cancellation outside the mutation chain. Cleanup is queued, then its completion releases the waiter.
        await using (registration.ConfigureAwait(false))
        {
            return await completion.Task.ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public Task<UiOperationResult> CloseAsync(UiInstanceHandle handle, CancellationToken cancellationToken = default)
    {
        ValidateHandle(handle);
        if (IsOwnAction(handle))
            return RunOwnActionCloseAsync(() => CloseGuardedAsync(Find(handle), accepted: false, value: null, cancellationToken), cancellationToken);
        return QueueAsync(ct => CloseGuardedAsync(Find(handle), accepted: false, value: null, ct), cancellationToken);
    }

    /// <inheritdoc />
    public Task<UiOperationResult> CloseByRouteKeyAsync(string routeKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(routeKey))
        {
            return Task.FromResult(new UiOperationResult(UiOperationStatus.NoOp));
        }

        var normalizedKey = routeKey.Trim();
        if (TryGetOwnActionHandle(out var ownHandle) &&
            Find(ownHandle) is { } ownEntry &&
            RouteKeyMatches(ownEntry.Route.Key, routeKey, normalizedKey))
        {
            return RunOwnActionCloseAsync(
                () => CloseGuardedAsync(ownEntry, accepted: false, value: null, cancellationToken),
                cancellationToken);
        }

        return QueueAsync(
            ct =>
            {
                var target = InFrontOrder().FirstOrDefault(
                    entry => RouteKeyMatches(entry.Route.Key, routeKey, normalizedKey));
                return CloseGuardedAsync(target, accepted: false, value: null, ct);
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<IAsyncDisposable> MountExternalViewAsync(
        IUiView view,
        UiRouteOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(view);
        return QueueAsync(
            ct => MountExternalCoreAsync(view, explicitRouteKey: null, options, ct),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<IAsyncDisposable> MountExternalViewAsync(
        IUiView view,
        string routeKey,
        UiRouteOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentException.ThrowIfNullOrWhiteSpace(routeKey);
        return QueueAsync(
            ct => MountExternalCoreAsync(view, routeKey.Trim(), options, ct),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<UiOperationResult> BackAsync(CancellationToken cancellationToken = default) =>
        QueueAsync(BackCoreAsync, cancellationToken);

    /// <inheritdoc />
    public Task<UiOperationResult> ClearAsync(CancellationToken cancellationToken = default) =>
        ClearAsync(includePersistentOverlays: false, cancellationToken);

    /// <inheritdoc />
    public Task<UiOperationResult> ClearAsync(bool includePersistentOverlays, CancellationToken cancellationToken = default) =>
        QueueAsync(async ct =>
        {
            var targets = includePersistentOverlays
                ? [.. _entries]
                : _entries.Where(static entry => !entry.Options.PersistentOverlay).ToArray();
            if (!await CanCloseAllAsync(targets, ct).ConfigureAwait(true))
                return new UiOperationResult(UiOperationStatus.Rejected);
            var hadTargets = targets.Length != 0;
            await CloseAllCoreAsync(targets).ConfigureAwait(true);
            return new UiOperationResult(hadTargets ? UiOperationStatus.Applied : UiOperationStatus.NoOp);
        }, cancellationToken);

    /// <inheritdoc />
    public Task<bool> DispatchActionAsync(UiInputAction action, CancellationToken cancellationToken = default) =>
        QueueAsync(async ct =>
        {
            var owner = InFrontOrder().FirstOrDefault(entry => entry.Visible && entry.Active && Captures(entry.Options, action));
            if (owner is null)
                return false;
            var handled = false;
            var actionScope = new ActionScope(owner.Handle);
            _actionScope.Value = actionScope;
            try
            {
                if (owner.View is IUiActionTarget target)
                    handled = await target.HandleActionAsync(action, ct).ConfigureAwait(true);
            }
            finally
            {
                // Child execution contexts may outlive this callback; they must not retain inline mutation permission.
                actionScope.Active = false;
                _actionScope.Value = null;
            }
            if (!handled && action == UiInputAction.Cancel && owner.Options.AllowBack && Find(owner.Handle) is not null)
                await CloseGuardedAsync(owner, accepted: false, value: null, ct).ConfigureAwait(true);
            return true;
        }, cancellationToken);

    /// <inheritdoc />
    public Task StopAsync()
    {
        RejectReentrancy();
        lock (_queueLock)
        {
            if (!_stopping)
            {
                _stopping = true;
                Volatile.Write(ref _snapshot, Snapshot with
                {
                    IsStopping = true,
                });
            }

            return _stopTask ??= AppendAsync(async _ =>
            {
                var errors = new List<Exception>();
                try
                {
                    await CloseAllCoreAsync([.. _entries], disposeRetained: true).ConfigureAwait(true);
                }
                catch (Exception ex)
                {
                    errors.Add(ex);
                }

                try
                {
                    await DisposeRetainedViewsAsync().ConfigureAwait(true);
                }
                catch (Exception ex)
                {
                    errors.Add(ex);
                }

                if (errors.Count == 1)
                {
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(errors[0]).Throw();
                }

                if (errors.Count > 1)
                {
                    throw new AggregateException("UI service shutdown encountered multiple cleanup failures.", errors);
                }

                return true;
            }, CancellationToken.None);
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => new(StopAsync());

    private Task<UiOperationResult> OpenResolvedAsync<TArgs>(
        UiRoute<TArgs> route,
        UiRouteKind expected,
        TArgs args,
        bool replace,
        UiOpenOptions? openOptions,
        CancellationToken cancellationToken)
    {
        var (registration, effectiveOptions) = Resolve(route, expected, openOptions);
        return OpenCoreAsync(registration, effectiveOptions, args, replace, cancellationToken);
    }

    /// <summary>Checks typed definition identity before erasing its factory arguments.</summary>
    private (UiRegistration Registration, UiRouteOptions EffectiveOptions) Resolve<TArgs>(
        UiRoute<TArgs> route,
        UiRouteKind expected,
        UiOpenOptions? openOptions)
    {
        ArgumentNullException.ThrowIfNull(route);
        if (!_registrations.TryGetValue(route.Key, out var registration) || !ReferenceEquals(registration.Definition, route))
            throw new InvalidOperationException($"UI route '{route.Key}' is not registered with this definition.");
        if (route.Options.Kind != expected && !route.Options.AllowFlexiblePresentation)
            throw new ArgumentException($"UI route '{route.Key}' requires {route.Options.Kind} operations.", nameof(route));

        var effective = BuildEffectiveOptions(registration.Options, expected, openOptions);
        if (effective.PersistentOverlay && effective.Kind == UiRouteKind.Page)
            throw new ArgumentException($"UI route '{route.Key}' cannot enable PersistentOverlay when opened as a Page; open it as a Window instead.", nameof(route));
        if (effective.PauseWhileVisible && _pause is null)
            throw new InvalidOperationException($"UI route '{route.Key}' requires a pause manager when PauseWhileVisible is enabled.");
        return (registration, effective);
    }

    private static UiRouteOptions BuildEffectiveOptions(
        UiRouteOptions baseOptions,
        UiRouteKind targetKind,
        UiOpenOptions? openOptions)
    {
        if (baseOptions.Kind == targetKind && openOptions is null)
        {
            return baseOptions;
        }

        return baseOptions with
        {
            Kind = targetKind,
            Modal = openOptions?.Modal ?? baseOptions.Modal,
            Layer = openOptions?.Layer ?? baseOptions.Layer,
            PauseWhileVisible = openOptions?.PauseWhileVisible ?? baseOptions.PauseWhileVisible,
            AllowBack = openOptions?.AllowBack ?? baseOptions.AllowBack,
            PersistentOverlay = openOptions?.PersistentOverlay ?? baseOptions.PersistentOverlay,
        };
    }

    /// <summary>Rejects cross-host handles even when the local numeric identity happens to match.</summary>
    private void ValidateHandle(UiInstanceHandle handle)
    {
        if (handle.ServiceId != _serviceId)
            throw new ArgumentException("The UI handle belongs to a different service.", nameof(handle));
    }

    /// <summary>Finds one service-owned instance on the mutation dispatcher.</summary>
    private Entry? Find(UiInstanceHandle handle) => _entries.Find(entry => entry.Handle == handle);

    /// <summary>Orders visible interaction candidates using the same visual ordering passed to the host.</summary>
    private IEnumerable<Entry> InFrontOrder() =>
        _entries.OrderByDescending(static entry => entry.Options.Layer).ThenByDescending(static entry => entry.Order);

    /// <summary>Matches a stored route key against either the raw or trimmed lookup key using ordinal comparison.</summary>
    private static bool RouteKeyMatches(string storedKey, string rawKey, string normalizedKey) =>
        string.Equals(storedKey, rawKey, StringComparison.Ordinal) ||
        string.Equals(storedKey, normalizedKey, StringComparison.Ordinal);

    /// <summary>Maps semantic actions without depending on any engine event type.</summary>
    private static bool Captures(UiRouteOptions options, UiInputAction action) => action switch
    {
        UiInputAction.Cancel => options.CapturedActions.HasFlag(UiInputActionMask.Cancel),
        UiInputAction.Confirm => options.CapturedActions.HasFlag(UiInputActionMask.Confirm),
        _ => false,
    };
}
