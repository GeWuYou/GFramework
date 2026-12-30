// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;
using GFramework.Game.Runtime;

namespace GFramework.Game.Tests.UI;

/// <summary>
///     Verifies v5.4.0 <see cref="IUiService" /> additions: external view mounting,
///     route-key lookup/close helpers, and <see cref="IUiService.SnapshotChanged" /> notifications.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class UiServiceExternalAndSnapshotTests
{
    private static readonly string[] ExpectedOpenRouteKeys = ["hud", "external-modal"];

    /// <summary>
    ///     Verifies that an externally mounted view participates in modal blocking, pause-while-visible,
    ///     and idempotent handle disposal without disposing the caller-owned view.
    /// </summary>
    [Test]
    public async Task MountExternalViewAsync_ShouldParticipateInModalPauseAndIdempotentDispose()
    {
        var hudRoute = new UiRoute<string>("hud");
        var hudView = new StubUiView();
        var externalView = new StubUiView();
        var host = new StubUiHost();
        var pauseManager = new PauseStackManager();
        var registry = new UiRegistry()
            .Register(hudRoute, (_, _, _) => Task.FromResult<IUiView>(hudView));

        await using var service = new UiService(registry, host, new InlineGameDispatcher(), pauseManager);
        _ = await service.PushAsync(hudRoute, "start");

        var mountHandle = await service.MountExternalViewAsync(
            externalView,
            "external-modal",
            new UiRouteOptions
            {
                Modal = true,
                PauseWhileVisible = true,
                PauseGroup = PauseGroup.Gameplay,
                AllowBack = true,
                CapturedActions = UiInputActionMask.Cancel,
            });

        Assert.Multiple(() =>
        {
            Assert.That(service.IsOpen("external-modal"), Is.True);
            Assert.That(service.Snapshot.Views.Select(static view => view.RouteKey), Is.EqualTo(ExpectedOpenRouteKeys));
            Assert.That(externalView.OpenCount, Is.EqualTo(1));
            Assert.That(externalView.Visible, Is.True);
            Assert.That(externalView.Active, Is.True);
            Assert.That(hudView.Active, Is.False);
            Assert.That(pauseManager.IsPaused(PauseGroup.Gameplay), Is.True);
            Assert.That(host.Mounted, Is.EqualTo(new IUiView[] { hudView, externalView }));
        });

        await mountHandle.DisposeAsync();
        await mountHandle.DisposeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(service.IsOpen("external-modal"), Is.False);
            Assert.That(externalView.CloseCount, Is.EqualTo(1));
            Assert.That(externalView.DisposeCount, Is.EqualTo(1));
            Assert.That(externalView.Visible, Is.False);
            Assert.That(externalView.Active, Is.False);
            Assert.That(hudView.Active, Is.True);
            Assert.That(pauseManager.IsPaused(PauseGroup.Gameplay), Is.False);
            Assert.That(host.Mounted, Is.EqualTo(new IUiView[] { hudView }));
        });
    }

    /// <summary>
    ///     Verifies external view guard checks, duplicate-mount rejection, BackAsync closing,
    ///     default generated route keys, and post-stop disposal safety.
    /// </summary>
    [Test]
    public async Task MountExternalViewAsync_ShouldEnforceGuardsDuplicatesBackAndStopSafety()
    {
        var guard = new StubUiGuard { CanOpen = false };
        var host = new StubUiHost();
        await using var service = new UiService(new UiRegistry(), host, new InlineGameDispatcher(), guards: [guard]);

        var rejectedView = new StubUiView();
        var rejectedHandle = await service.MountExternalViewAsync(rejectedView, "blocked-overlay");
        Assert.Multiple(() =>
        {
            Assert.That(service.IsOpen("blocked-overlay"), Is.False);
            Assert.That(rejectedView.OpenCount, Is.Zero);
            Assert.That(host.Mounted, Is.Empty);
        });
        await rejectedHandle.DisposeAsync();

        guard.CanOpen = true;
        var view = new StubUiView();
        var handle = await service.MountExternalViewAsync(view, new UiRouteOptions { AllowBack = true });
        var assignedKey = service.Snapshot.Views.Single().RouteKey;

        Assert.That(assignedKey, Does.StartWith("external:"));
        Assert.That(service.IsOpen(assignedKey), Is.True);

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.MountExternalViewAsync(view, "duplicate-mount")).ConfigureAwait(false);

        var backResult = await service.BackAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backResult.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(service.IsOpen(assignedKey), Is.False);
            Assert.That(view.CloseCount, Is.EqualTo(1));
            Assert.That(view.DisposeCount, Is.EqualTo(1));
        });

        await handle.DisposeAsync().ConfigureAwait(false);
        Assert.That(view.CloseCount, Is.EqualTo(1));

        var secondView = new StubUiView();
        var secondHandle = await service.MountExternalViewAsync(secondView, "stop-test").ConfigureAwait(false);
        await service.StopAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(secondView.CloseCount, Is.EqualTo(1));
            Assert.That(secondView.DisposeCount, Is.EqualTo(1));
            Assert.That(service.Snapshot.IsStopping, Is.True);
        });

        await secondHandle.DisposeAsync().ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            service.MountExternalViewAsync(new StubUiView(), "after-stop")).ConfigureAwait(false);
    }

    /// <summary>
    ///     Verifies that an externally mounted view can safely dispose its own mount handle
    ///     from inside <see cref="IUiActionTarget.HandleActionAsync" /> without deadlocking the mutation queue.
    /// </summary>
    [Test]
    public async Task MountExternalViewAsync_SelfDisposeInsideHandleAction_ShouldCompleteWithoutDeadlock()
    {
        IAsyncDisposable? handle = null;
        var view = new StubUiView
        {
            Action = async (action, _) =>
            {
                if (action != UiInputAction.Cancel || handle is null)
                {
                    return false;
                }

                await handle.DisposeAsync().ConfigureAwait(false);
                return true;
            },
        };
        await using var service = new UiService(new UiRegistry(), new StubUiHost(), new InlineGameDispatcher());
        handle = await service.MountExternalViewAsync(
            view,
            "self-closing",
            new UiRouteOptions { CapturedActions = UiInputActionMask.Cancel });

        var handled = await service.DispatchActionAsync(UiInputAction.Cancel).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Multiple(() =>
        {
            Assert.That(handled, Is.True);
            Assert.That(service.IsOpen("self-closing"), Is.False);
            Assert.That(view.CloseCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     Verifies <see cref="IUiService.IsOpen" /> and <see cref="IUiService.CloseByRouteKeyAsync" />
    ///     for missing keys, multi-instance LIFO closing, and guard rejection.
    /// </summary>
    [Test]
    public async Task IsOpen_And_CloseByRouteKeyAsync_ShouldCloseFrontmostAndRespectGuards()
    {
        var panelRoute = new UiRoute<int>("panel", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            AllowMultiple = true,
            CapturedActions = UiInputActionMask.Cancel,
        });
        var first = new StubUiView();
        var second = new StubUiView();
        var guard = new StubUiGuard();
        var registry = new UiRegistry().Register(panelRoute, (index, _, _) =>
            Task.FromResult<IUiView>(index == 1 ? first : second));

        await using var service = new UiService(registry, new StubUiHost(), new InlineGameDispatcher(), guards: [guard]);

        Assert.Multiple(() =>
        {
            Assert.That(service.IsOpen(string.Empty), Is.False);
            Assert.That(service.IsOpen("   "), Is.False);
            Assert.That(service.IsOpen("panel"), Is.False);
        });

        var missingClose = await service.CloseByRouteKeyAsync("panel");
        Assert.That(missingClose.Status, Is.EqualTo(UiOperationStatus.NoOp));

        _ = await service.ShowAsync(panelRoute, 1);
        _ = await service.ShowAsync(panelRoute, 2);
        Assert.That(service.IsOpen("panel"), Is.True);

        guard.RefusedCloseKey = "panel";
        var rejected = await service.CloseByRouteKeyAsync("panel");
        Assert.Multiple(() =>
        {
            Assert.That(rejected.Status, Is.EqualTo(UiOperationStatus.Rejected));
            Assert.That(service.Snapshot.Views, Has.Count.EqualTo(2));
        });

        guard.RefusedCloseKey = null;
        var closeTop = await service.CloseByRouteKeyAsync("panel");
        Assert.Multiple(() =>
        {
            Assert.That(closeTop.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(second.CloseCount, Is.EqualTo(1));
            Assert.That(first.CloseCount, Is.Zero);
            Assert.That(service.IsOpen("panel"), Is.True);
        });
    }

    /// <summary>
    ///     Verifies that a view can safely close itself via <see cref="IUiService.CloseByRouteKeyAsync" />
    ///     inside <see cref="IUiActionTarget.HandleActionAsync" /> without deadlocking the mutation queue.
    /// </summary>
    [Test]
    public async Task CloseByRouteKeyAsync_SelfCloseInsideHandleAction_ShouldCompleteWithoutDeadlock()
    {
        var panelRoute = new UiRoute<int>("panel", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            CapturedActions = UiInputActionMask.Cancel,
        });
        var view = new StubUiView();
        var registry = new UiRegistry().Register(panelRoute, (_, _, _) => Task.FromResult<IUiView>(view));
        await using var service = new UiService(registry, new StubUiHost(), new InlineGameDispatcher());
        _ = await service.ShowAsync(panelRoute, 1);

        view.Action = async (action, ct) =>
        {
            if (action != UiInputAction.Cancel)
            {
                return false;
            }

            var result = await service.CloseByRouteKeyAsync("panel", ct).ConfigureAwait(false);
            return result.Status == UiOperationStatus.Applied;
        };

        var selfClosed = await service.DispatchActionAsync(UiInputAction.Cancel).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Multiple(() =>
        {
            Assert.That(selfClosed, Is.True);
            Assert.That(service.IsOpen("panel"), Is.False);
            Assert.That(view.CloseCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     Verifies that <see cref="IUiService.MountExternalViewAsync(IUiView, string, UiRouteOptions?, CancellationToken)" />,
    ///     <see cref="IUiService.IsOpen(string)" />, and <see cref="IUiService.CloseByRouteKeyAsync(string, CancellationToken)" />
    ///     apply consistent trimmed route-key normalization without silent mismatches on padded keys.
    /// </summary>
    [Test]
    public async Task RouteKeyNormalization_MountIsOpenAndCloseByRouteKey_ShouldMatchTrimmedKeysConsistently()
    {
        await using var service = new UiService(new UiRegistry(), new StubUiHost(), new InlineGameDispatcher());
        var externalView = new StubUiView();

        var mountHandle = await service.MountExternalViewAsync(
            externalView,
            " panel ",
            new UiRouteOptions { CapturedActions = UiInputActionMask.Cancel }).ConfigureAwait(false);

        var openWithPadded = service.IsOpen(" panel ");
        var openWithTrimmed = service.IsOpen("panel");
        var storedKey = service.Snapshot.Views.Single().RouteKey;

        externalView.Action = async (action, ct) =>
        {
            if (action != UiInputAction.Cancel)
            {
                return false;
            }

            var result = await service.CloseByRouteKeyAsync(" panel ", ct).ConfigureAwait(false);
            return result.Status == UiOperationStatus.Applied;
        };

        var selfClosedWithPadded = await service.DispatchActionAsync(UiInputAction.Cancel)
            .WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        await mountHandle.DisposeAsync().ConfigureAwait(false);

        var secondView = new StubUiView();
        var secondHandle = await service.MountExternalViewAsync(secondView, "  modal  ").ConfigureAwait(false);
        var closedWithPadded = await service.CloseByRouteKeyAsync("  modal  ").ConfigureAwait(false);
        await secondHandle.DisposeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(storedKey, Is.EqualTo("panel"));
            Assert.That(openWithPadded, Is.True);
            Assert.That(openWithTrimmed, Is.True);
            Assert.That(selfClosedWithPadded, Is.True);
            Assert.That(service.IsOpen(" panel "), Is.False);
            Assert.That(closedWithPadded.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(service.IsOpen("modal"), Is.False);
        });
    }

    /// <summary>
    ///     Verifies <see cref="IUiService.SnapshotChanged" /> publishes accurate immutable
    ///     <see cref="UiStackSnapshot" /> instances and isolates subscriber exceptions.
    /// </summary>
    [Test]
    public async Task SnapshotChanged_ShouldPublishImmutableSnapshotsAndIsolateExceptions()
    {
        var pageRoute = new UiRoute<string>("world-hud");
        var modalRoute = new UiRoute<string>("inventory", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            Modal = true,
            BlocksWorldPointerInput = true,
            BlocksWorldActionInput = true,
        });
        var registry = new UiRegistry()
            .Register(pageRoute, (_, _, _) => Task.FromResult<IUiView>(new StubUiView()))
            .Register(modalRoute, (_, _, _) => Task.FromResult<IUiView>(new StubUiView()));

        await using var service = new UiService(registry, new StubUiHost(), new InlineGameDispatcher());
        var received = new List<UiStackSnapshot>();
        var faultyCalls = 0;

        service.SnapshotChanged += _ =>
        {
            faultyCalls++;
            throw new InvalidOperationException("Subscriber failure must be isolated.");
        };
        service.SnapshotChanged += snapshot => received.Add(snapshot);

        _ = await service.PushAsync(pageRoute, "hud");
        var afterPage = received[^1];

        _ = await service.ShowAsync(modalRoute, "bag");
        var afterModal = received[^1];

        _ = await service.CloseByRouteKeyAsync("inventory");
        var afterClose = received[^1];

        await service.StopAsync();
        var afterStop = received[^1];

        var roundTripped = UiStackSnapshot.FromSnapshot(afterModal.ToUiSnapshot());
        Assert.Multiple(() =>
        {
            Assert.That(faultyCalls, Is.EqualTo(received.Count));
            Assert.That(afterPage.HasModal, Is.False);
            Assert.That(afterPage.TopVisibleView?.RouteKey, Is.EqualTo("world-hud"));
            Assert.That(afterModal.HasModal, Is.True);
            Assert.That(afterModal.BlocksWorldPointerInput, Is.True);
            Assert.That(afterModal.BlocksWorldActionInput, Is.True);
            Assert.That(afterModal.TopVisibleView?.RouteKey, Is.EqualTo("inventory"));
            Assert.That(afterClose.HasModal, Is.False);
            Assert.That(afterClose.TopVisibleView?.RouteKey, Is.EqualTo("world-hud"));
            Assert.That(afterStop.IsStopping, Is.True);
            Assert.That(afterStop.TopVisibleView, Is.Null);
            Assert.That(roundTripped.Views.Count, Is.EqualTo(afterModal.Views.Count));
            Assert.That(roundTripped.HasModal, Is.True);
            Assert.Throws<ArgumentNullException>(() => UiStackSnapshot.FromSnapshot(null!));
        });
    }

    /// <summary>
    ///     Verifies that calling <see cref="UiService.StopAsync" /> while an open mutation is in flight
    ///     closes admission immediately while publishing <see cref="IUiService.SnapshotChanged" />
    ///     strictly in order without concurrent out-of-order subscriber invocations.
    /// </summary>
    [Test]
    public async Task StopAsync_DuringInFlightOpen_ShouldPublishSnapshotChangedInOrderWithoutConcurrency()
    {
        var enteredOpen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseOpen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var route = new UiRoute<string>("slow-page");
        var view = new StubUiView
        {
            OpenAction = async _ =>
            {
                enteredOpen.TrySetResult();
                await releaseOpen.Task.ConfigureAwait(false);
            },
        };
        var registry = new UiRegistry().Register(route, (_, _, _) => Task.FromResult<IUiView>(view));
        await using var service = new UiService(registry, new StubUiHost(), new InlineGameDispatcher());

        var concurrentOverlapDetected = false;
        var inCallback = 0;
        var snapshots = new List<UiStackSnapshot>();
        service.SnapshotChanged += snapshot =>
        {
            if (Interlocked.Increment(ref inCallback) > 1)
            {
                concurrentOverlapDetected = true;
            }

            try
            {
                snapshots.Add(snapshot);
            }
            finally
            {
                Interlocked.Decrement(ref inCallback);
            }
        };

        var openTask = service.PushAsync(route, "start");
        await enteredOpen.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        var stopTask = service.StopAsync();
        var immediateStoppingState = service.Snapshot.IsStopping;
        var countBeforeRelease = snapshots.Count;

        releaseOpen.TrySetResult();
        await Task.WhenAll(openTask, stopTask).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(immediateStoppingState, Is.True);
            Assert.That(concurrentOverlapDetected, Is.False);
            Assert.That(snapshots.Count, Is.GreaterThan(countBeforeRelease));
            Assert.That(snapshots[^1].IsStopping, Is.True);
            Assert.That(snapshots[^1].Views, Is.Empty);
        });
    }

    private sealed class StubUiView : IUiView, IUiActionTarget
    {
        public Func<CancellationToken, Task>? OpenAction
        {
            get; set;
        }

        public Func<UiInputAction, CancellationToken, Task<bool>>? Action
        {
            get; set;
        }

        public bool IsAlive => DisposeCount == 0;

        public int OpenCount
        {
            get; private set;
        }

        public int CloseCount
        {
            get; private set;
        }

        public int DisposeCount
        {
            get; private set;
        }

        public bool Visible
        {
            get; private set;
        }

        public bool Active
        {
            get; private set;
        }

        public Task OpenAsync(CancellationToken cancellationToken = default)
        {
            OpenCount++;
            return OpenAction?.Invoke(cancellationToken) ?? Task.CompletedTask;
        }

        public Task CloseAsync(CancellationToken cancellationToken = default)
        {
            CloseCount++;
            return Task.CompletedTask;
        }

        public void SetVisible(bool visible) => Visible = visible;

        public void SetActive(bool active) => Active = active;

        public Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken = default) =>
            Action?.Invoke(action, cancellationToken) ?? Task.FromResult(false);

        public ValueTask DisposeAsync()
        {
            DisposeCount++;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class StubUiHost : IUiHost
    {
        public List<IUiView> Mounted { get; } = [];

        public void Attach(IUiView view, int layer, long order)
        {
            Mounted.Remove(view);
            Mounted.Add(view);
        }

        public void Detach(IUiView view) => Mounted.Remove(view);

        public object? CaptureFocus() => null;

        public void Focus(IUiView view)
        {
        }

        public void RestoreFocus(object? bookmark)
        {
        }
    }

    private sealed class StubUiGuard : IUiGuard
    {
        public bool CanOpen { get; set; } = true;

        public string? RefusedCloseKey
        {
            get; set;
        }

        public Task<bool> CanOpenAsync(string routeKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(CanOpen);

        public Task<bool> CanCloseAsync(UiViewSnapshot view, CancellationToken cancellationToken = default) =>
            Task.FromResult(!string.Equals(view.RouteKey, RefusedCloseKey, StringComparison.Ordinal));
    }
}
