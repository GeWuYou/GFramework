// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.UI;

namespace GFramework.Game.UI;

/// <summary>Erases factory argument types only inside the runtime after typed route identity is checked.</summary>
/// <param name="Key">Stable route key.</param>
/// <param name="Definition">Exact registered definition object.</param>
/// <param name="Options">Immutable route policies.</param>
/// <param name="Create">Typed factory adapter.</param>
/// <param name="CreateDialog">Optional typed dialog completion factory.</param>
/// <param name="Rebind">Optional per-open rebind callback invoked when reusing a retained view instance with fresh arguments and context.</param>
/// <param name="DisposeUnused">Optional shutdown cleanup callback invoked on the host dispatcher when a retained route with owned resources was never opened before <see cref="UiService.StopAsync" />.</param>
/// <param name="DisposeOnStop">Optional registration-level shutdown cleanup callback invoked exactly once on the host dispatcher during <see cref="UiService.StopAsync" /> after open and cached views have been detached and disposed (regardless of whether the route was opened or canceled during preparation).</param>
internal sealed record UiRegistration(string Key, object Definition, UiRouteOptions Options,
    Func<object?, UiInstanceHandle, UiService, Func<object?, CancellationToken, Task<UiOperationResult>>,
        CancellationToken, Task<IUiView>> Create,
    Func<IUiDialogCompletion>? CreateDialog = null,
    Func<IUiView, object?, UiInstanceHandle, UiService, CancellationToken, Task>? Rebind = null,
    Func<CancellationToken, ValueTask>? DisposeUnused = null,
    Func<CancellationToken, ValueTask>? DisposeOnStop = null);
