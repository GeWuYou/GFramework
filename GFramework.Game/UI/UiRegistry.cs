// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.UI;

namespace GFramework.Game.UI;

/// <summary>
/// Registers typed view factories at the composition root. A service takes a stable copy, so later registrations
/// cannot change an existing host. Factories must reclaim native objects if they fail before returning a view lease.
/// </summary>
public sealed class UiRegistry
{
    private readonly Dictionary<string, UiRegistration> _routes = new(StringComparer.Ordinal);

    /// <summary>Registers a page or window with typed arguments and an instance-specific close context.</summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <param name="route">Definition reused at call sites.</param>
    /// <param name="factory">Factory called on the host dispatcher.</param>
    /// <returns>This registry for composition.</returns>
    /// <exception cref="ArgumentException">
    ///     <paramref name="route" /> enables <see cref="UiRouteOptions.RetainInstance" /> (use
    ///     <see cref="RegisterRetained{TArgs}" /> instead so retained views receive live close contexts and per-open rebinding).
    /// </exception>
    public UiRegistry Register<TArgs>(UiRoute<TArgs> route,
        Func<TArgs, UiViewContext, CancellationToken, Task<IUiView>> factory)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(factory);
        if (route.Options.RetainInstance)
        {
            throw new ArgumentException(
                $"UI route '{route.Key}' enables RetainInstance and must be registered via RegisterRetained so retained views receive live close contexts and per-open rebinding.",
                nameof(route));
        }

        ValidatePersistentOverlayRoute(route.Key, route.Options, nameof(route));

        Add(new UiRegistration(route.Key, route, route.Options,
            (args, handle, service, _, token) =>
                factory((TArgs)args!, new UiViewContext(handle, ct => service.CloseAsync(handle, ct)), token)));
        return this;
    }

    /// <summary>Registers a page or window that opens without caller arguments.</summary>
    /// <param name="route">Parameterless route definition reused at call sites.</param>
    /// <param name="factory">Factory called on the host dispatcher.</param>
    /// <returns>This registry for composition.</returns>
    public UiRegistry Register(UiRoute route, Func<UiViewContext, CancellationToken, Task<IUiView>> factory)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(factory);
        return Register<UiNoArgs>(route, (_, context, token) => factory(context, token));
    }

    /// <summary>
    ///     Registers a retained page or window whose single view instance is hidden on close and reused on subsequent opens,
    ///     forcing <see cref="UiRouteOptions.RetainInstance" /> to <see langword="true" /> and
    ///     <see cref="UiRouteOptions.AllowMultiple" /> to <see langword="false" /> in the stored route policy.
    /// </summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <param name="route">Definition reused at call sites.</param>
    /// <param name="factory">Factory invoked once on first open (or after native invalidation).</param>
    /// <param name="onRebind">Optional callback invoked on every subsequent reopen with fresh arguments and instance context.</param>
    /// <param name="onDisposeUnused">
    ///     Optional cleanup callback invoked on the host dispatcher during <see cref="UiService.StopAsync" /> when this retained route
    ///     was never opened, allowing framework-owned pre-created controls to be disposed without leaking.
    /// </param>
    /// <param name="onDisposeOnStop">
    ///     Optional registration-level cleanup callback invoked exactly once on the host dispatcher during
    ///     <see cref="UiService.StopAsync" /> after open and cached views are detached and disposed, suitable for
    ///     framework-owned pre-created controls whose per-open rollback must leave the control retryable.
    /// </param>
    /// <returns>This registry for composition.</returns>
    /// <exception cref="ArgumentException">
    ///     <paramref name="route" /> enables <see cref="UiRouteOptions.AllowMultiple" />, which is incompatible with
    ///     <see cref="UiRouteOptions.RetainInstance" />.
    /// </exception>
    public UiRegistry RegisterRetained<TArgs>(
        UiRoute<TArgs> route,
        Func<TArgs, UiViewContext, CancellationToken, Task<IUiView>> factory,
        Func<IUiView, TArgs, UiViewContext, CancellationToken, Task>? onRebind = null,
        Func<CancellationToken, ValueTask>? onDisposeUnused = null,
        Func<CancellationToken, ValueTask>? onDisposeOnStop = null)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(factory);
        if (route.Options.AllowMultiple)
        {
            throw new ArgumentException(
                $"Retained UI route '{route.Key}' cannot enable AllowMultiple.",
                nameof(route));
        }

        ValidatePersistentOverlayRoute(route.Key, route.Options, nameof(route));

        var retainedOptions = route.Options with
        {
            RetainInstance = true,
            AllowMultiple = false,
        };
        Add(new UiRegistration(
            route.Key,
            route,
            retainedOptions,
            (args, handle, service, _, token) =>
                factory((TArgs)args!, service.CreateRetainedViewContext(route.Key, handle), token),
            CreateDialog: null,
            Rebind: onRebind is null
                ? null
                : (view, args, handle, service, token) =>
                    onRebind(view, (TArgs)args!, service.CreateRetainedViewContext(route.Key, handle), token),
            DisposeUnused: onDisposeUnused,
            DisposeOnStop: onDisposeOnStop));
        return this;
    }

    /// <summary>
    ///     Registers a parameterless retained page or window whose single view instance is hidden on close and reused on subsequent opens.
    /// </summary>
    /// <param name="route">Parameterless route definition reused at call sites.</param>
    /// <param name="factory">Factory invoked once on first open.</param>
    /// <param name="onRebind">Optional callback invoked on every subsequent reopen with a fresh instance context.</param>
    /// <param name="onDisposeUnused">
    ///     Optional cleanup callback invoked on the host dispatcher during <see cref="UiService.StopAsync" /> when this retained route
    ///     was never opened.
    /// </param>
    /// <param name="onDisposeOnStop">
    ///     Optional registration-level cleanup callback invoked exactly once on the host dispatcher during
    ///     <see cref="UiService.StopAsync" /> after open and cached views are detached and disposed.
    /// </param>
    /// <returns>This registry for composition.</returns>
    public UiRegistry RegisterRetained(
        UiRoute route,
        Func<UiViewContext, CancellationToken, Task<IUiView>> factory,
        Func<IUiView, UiViewContext, CancellationToken, Task>? onRebind = null,
        Func<CancellationToken, ValueTask>? onDisposeUnused = null,
        Func<CancellationToken, ValueTask>? onDisposeOnStop = null)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(factory);
        return RegisterRetained<UiNoArgs>(
            route,
            (_, context, token) => factory(context, token),
            onRebind is null ? null : (view, _, context, token) => onRebind(view, context, token),
            onDisposeUnused,
            onDisposeOnStop);
    }

    /// <summary>Registers a dialog whose view submits a typed result through its explicit context.</summary>
    /// <typeparam name="TArgs">Opening argument type.</typeparam>
    /// <typeparam name="TResult">Business result type.</typeparam>
    /// <param name="route">Dialog definition reused at call sites.</param>
    /// <param name="factory">Factory called on the host dispatcher.</param>
    /// <returns>This registry for composition.</returns>
    /// <exception cref="ArgumentException">
    ///     <paramref name="route" /> enables <see cref="UiRouteOptions.RetainInstance" />, which is unsupported for
    ///     per-open typed dialog completions.
    /// </exception>
    public UiRegistry Register<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route,
        Func<TArgs, UiDialogContext<TResult>, CancellationToken, Task<IUiView>> factory)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(factory);
        if (route.Options.RetainInstance)
        {
            throw new ArgumentException(
                $"Dialog UI route '{route.Key}' cannot enable RetainInstance because dialog completions are scoped to a single open.",
                nameof(route));
        }

        Add(new UiRegistration(route.Key, route, route.Options,
            (args, handle, service, complete, token) => factory((TArgs)args!,
                new UiDialogContext<TResult>(handle, ct => service.CloseAsync(handle, ct),
                    (value, ct) => complete(value, ct)), token), () => new UiDialogCompletion<TResult>()));
        return this;
    }

    /// <summary>Registers a parameterless dialog whose view submits a typed result through its explicit context.</summary>
    /// <typeparam name="TResult">Business result type.</typeparam>
    /// <param name="route">Parameterless dialog definition reused at call sites.</param>
    /// <param name="factory">Factory called on the host dispatcher.</param>
    /// <returns>This registry for composition.</returns>
    public UiRegistry Register<TResult>(UiDialogRoute<TResult> route,
        Func<UiDialogContext<TResult>, CancellationToken, Task<IUiView>> factory)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(factory);
        return Register<UiNoArgs, TResult>(route, (_, context, token) => factory(context, token));
    }

    /// <summary>Copies registrations so an existing service has a deterministic definition set.</summary>
    internal IReadOnlyDictionary<string, UiRegistration> CopyRegistrations() =>
        new Dictionary<string, UiRegistration>(_routes, StringComparer.Ordinal);

    /// <summary>Rejects duplicate keys at registration time rather than during gameplay.</summary>
    private void Add(UiRegistration registration)
    {
        if (!_routes.TryAdd(registration.Key, registration))
            throw new InvalidOperationException($"UI route '{registration.Key}' is already registered.");
    }

    private static void ValidatePersistentOverlayRoute(string routeKey, UiRouteOptions options, string paramName)
    {
        if (options.PersistentOverlay && options.Kind == UiRouteKind.Page)
        {
            throw new ArgumentException(
                $"UI route '{routeKey}' cannot enable PersistentOverlay with Kind=Page; use UiRouteKind.Window instead.",
                paramName);
        }
    }
}
