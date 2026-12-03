// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Events;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Runtime;
using GFramework.Game.UI;
using GFramework.Godot.UI;
using Godot;

namespace GodotIntegration.GettingStarted;

/// <summary>Bounded native checks for resource validation, typed UI routes and pending-consent shutdown.</summary>
internal static class QuickStartSmoke
{
    /// <summary>Exercises the real scene tree before the host performs its shared close operation.</summary>
    /// <param name="root">The active, isolated example host.</param>
    internal static async Task RunAsync(QuickStartRoot root)
    {
        var item = root.Items[0];
        ExpectRejected(() => QuickStartResources.CreateIndex([item, item]));
        ExpectRejected(() => QuickStartResources.CreateIndex([null!]));
        await CheckFailedStartupAsync(root).ConfigureAwait(true);
        await CheckSceneRegistrationAsync(root).ConfigureAwait(true);
        await CheckPageSubscriptionsAsync(root).ConfigureAwait(true);
        await CheckEffectiveFocusAsync(root).ConfigureAwait(true);
        var title = root.FindChild("Title", recursive: true, owned: false) as Label;
        Require(string.Equals(title?.Text, item.Title, StringComparison.Ordinal), "The page did not receive the registered resource.");

        Click(root, "OpenConfirm");
        await WaitAsync(root, () => root.FindChild("Accept", recursive: true, owned: false) is not null).ConfigureAwait(true);
        Click(root, "Accept");
        await WaitAsync(root, () => !root.IsBusy).ConfigureAwait(true);
        Require(string.Equals(root.GetNode<Label>("Status").Text, "Confirmed", StringComparison.Ordinal), "The typed dialog result was lost.");

        Click(root, "OpenConfirm");
        await WaitAsync(root, () => root.FindChild("Cancel", recursive: true, owned: false) is not null).ConfigureAwait(true);
        Click(root, "Cancel");
        await WaitAsync(root, () => !root.IsBusy).ConfigureAwait(true);
        Require(string.Equals(root.GetNode<Label>("Status").Text, "Cancelled", StringComparison.Ordinal), "The dialog dismissal was lost.");

        Click(root, "OpenConfirm");
        await WaitAsync(root, () => root.FindChild("Cancel", recursive: true, owned: false) is not null).ConfigureAwait(true);
        // The host's outer self-check joins shutdown after this method returns, avoiding a startup/stop cycle.
    }

    private static async Task CheckEffectiveFocusAsync(QuickStartRoot root)
    {
        var page = new Control();
        var background = new Control { FocusBehaviorRecursive = Control.FocusBehaviorRecursiveEnum.Disabled };
        var blocked = new Button();
        var disabled = new Button { Disabled = true };
        var hidden = new Button { Visible = false };
        var dialogAction = new Button();
        background.AddChild(blocked);
        page.AddChild(background);
        page.AddChild(disabled);
        page.AddChild(hidden);
        page.AddChild(dialogAction);
        var view = new GodotUiView(page, new UiRouteOptions());
        await using var lifetime = view.ConfigureAwait(true);
        var host = root.UiRoot;
        var previous = host.CaptureFocus();
        host.Attach(view, 20, 1);
        try
        {
            view.SetVisible(visible: true);
            host.Focus(view);
            Require(dialogAction.HasFocus(), "Mount focused a control blocked by its parent instead of the dialog.");
            host.RestoreFocus(blocked);
            host.RestoreFocus(disabled);
            host.RestoreFocus(hidden);
            Require(dialogAction.HasFocus(), "Restoration moved focus to an unavailable target.");

            background.FocusBehaviorRecursive = Control.FocusBehaviorRecursiveEnum.Inherited;
            host.RestoreFocus(blocked);
            Require(blocked.HasFocus(), "Restoration did not return focus to the eligible background button.");
            background.RemoveChild(blocked);
            try
            {
                host.Focus(view);
                host.RestoreFocus(blocked);
                Require(dialogAction.HasFocus(), "Restoration did not ignore a detached bookmark.");
            }
            finally
            {
                blocked.Free();
            }
        }
        finally
        {
            host.Detach(view);
            host.RestoreFocus(previous);
        }
    }

    private static async Task CheckPageSubscriptionsAsync(QuickStartRoot root)
    {
        var changes = new Event<int>();
        var route = new UiRoute<int>("score");
        var routes = new UiRegistry();
        var scene = GD.Load<PackedScene>("res://GettingStarted/ScorePage.tscn");
        ScorePage? opened = null;
        routes.RegisterGodotScene<ScorePage, int>(route, scene, (page, score, _) =>
        {
            page.Configure(changes, score);
            opened = page;
        });

        var dispatcher = new SynchronizationContextGameDispatcher(SynchronizationContext.Current
            ?? throw new InvalidOperationException("Native checks require the owning context."));
        var ui = new UiService(routes, root.UiRoot, dispatcher);
        await using var lifetime = ui.ConfigureAwait(true);
        var first = await OpenAndUpdateAsync(10).ConfigureAwait(true);
        await ui.CloseAsync(first).ConfigureAwait(true);
        CheckUnsubscribed(12);

        await OpenAndUpdateAsync(20).ConfigureAwait(true);
        await ui.BackAsync().ConfigureAwait(true);
        CheckUnsubscribed(22);

        await OpenAndUpdateAsync(30).ConfigureAwait(true);
        await ui.StopAsync().ConfigureAwait(true);
        Require(changes.GetListenerCount() == 0, "UI stop retained a page subscription.");

        // Simulate an external tree exit independently of a service close.
        var detachedUi = new UiService(routes, root.UiRoot, dispatcher);
        await using var detachedLifetime = detachedUi.ConfigureAwait(true);
        await detachedUi.PushAsync(route, 40).ConfigureAwait(true);
        var detached = opened ?? throw new InvalidOperationException("The exit probe did not bind.");
        Require(changes.GetListenerCount() == 1, "The exit probe did not subscribe.");
        detached.GetParent().RemoveChild(detached);
        CheckUnsubscribed(41);
        Require(string.Equals(detached.Text, "Score: 40", StringComparison.Ordinal), "The detached page handled an update.");

        async Task<UiInstanceHandle> OpenAndUpdateAsync(int score)
        {
            var result = await ui.PushAsync(route, score).ConfigureAwait(true);
            if (result.Status != UiOperationStatus.Applied || result.Handle is not { } handle || opened is not { } page)
                throw new InvalidOperationException("The score page did not open.");
            var expected = string.Create(CultureInfo.InvariantCulture, $"Score: {score}");
            Require(string.Equals(page.Text, expected, StringComparison.Ordinal) && changes.GetListenerCount() == 1,
                "A page lost its typed argument or subscribed more than once.");
            changes.Trigger(score + 1);
            expected = string.Create(CultureInfo.InvariantCulture, $"Score: {score + 1}");
            Require(string.Equals(page.Text, expected, StringComparison.Ordinal), "The open page did not receive the score update.");
            return handle;
        }

        void CheckUnsubscribed(int score)
        {
            Require(changes.GetListenerCount() == 0, "The closed page still owns a subscription.");
            changes.Trigger(score);
        }
    }

    private static async Task CheckSceneRegistrationAsync(QuickStartRoot root)
    {
        using var scene = new PackedScene();
        PackSceneProbe(scene);
        var freed = QuickStartSceneProbe.Freed;
        var wrongRoot = new UiRoute<int>("smoke_wrong_root");
        var failedBind = new UiRoute<int>("smoke_failed_bind");
        var bindFailure = new InvalidOperationException("Expected binding failure.");
        var routes = new UiRegistry();
        routes.RegisterGodotScene<QuickStartPage, int>(wrongRoot, scene, (_, _, _) =>
            throw new InvalidOperationException("The mismatched root was passed to the binder."));
        routes.RegisterGodotScene(failedBind, scene, (QuickStartSceneProbe control, int args, UiViewContext context) =>
        {
            Require(control.GetParent() is null, "The binder received a mounted root.");
            Require(args == 42 && context.Handle.InstanceId > 0, "The binder lost the route arguments or context.");
            throw bindFailure;
        });
        CheckRequiredBinder(routes, scene);
        var legacyBound = new UiRoute<int>("smoke_legacy_bound");
        var legacyNull = new UiRoute<int>("smoke_legacy_null");
        var legacyOmitted = new UiRoute<int>("smoke_legacy_omitted");
        var legacyCalled = false;
        routes.RegisterGodotScene(legacyBound, scene, (control, args, _) =>
            legacyCalled = control is QuickStartSceneProbe && args == 7);
        routes.RegisterGodotScene(legacyNull, scene, bind: null);
        routes.RegisterGodotScene(legacyOmitted, scene);

        var dispatcher = new SynchronizationContextGameDispatcher(SynchronizationContext.Current
            ?? throw new InvalidOperationException("Native checks require the owning context."));
        var ui = new UiService(routes, root.UiRoot, dispatcher);
        await using var lifetime = ui.ConfigureAwait(true);
        var mismatch = await CaptureOpenFailureAsync(ui.PushAsync(wrongRoot, 0)).ConfigureAwait(true);
        Require(mismatch.Message.Contains(wrongRoot.Key, StringComparison.Ordinal) &&
                mismatch.Message.Contains(nameof(QuickStartPage), StringComparison.Ordinal) &&
                mismatch.Message.Contains(nameof(QuickStartSceneProbe), StringComparison.Ordinal),
            "The mismatch diagnostic lost the route, expected type or actual type.");
        Require(QuickStartSceneProbe.Freed == freed + 1, "A mismatched scene root must be freed once.");

        var failure = await CaptureOpenFailureAsync(ui.PushAsync(failedBind, 42)).ConfigureAwait(true);
        Require(ReferenceEquals(failure, bindFailure), "The view factory replaced the original binding exception.");
        Require(QuickStartSceneProbe.Freed == freed + 2, "A root whose binder throws must be freed once.");
        Require(ui.Snapshot.Views.Count == 0, "A failed route retained a UI entry.");

        Require((await ui.PushAsync(legacyBound, 7).ConfigureAwait(true)).Status == UiOperationStatus.Applied && legacyCalled,
            "The legacy implicit binder no longer runs.");
        Require((await ui.PushAsync(legacyNull, 0).ConfigureAwait(true)).Status == UiOperationStatus.Applied,
            "A legacy null binder no longer opens.");
        Require((await ui.PushAsync(legacyOmitted, 0).ConfigureAwait(true)).Status == UiOperationStatus.Applied,
            "A legacy omitted binder no longer opens.");
        Require(QuickStartSceneProbe.Freed == freed + 2, "The factory freed a successfully bound root.");
        await ui.ClearAsync().ConfigureAwait(true);
        await WaitAsync(root, () => QuickStartSceneProbe.Freed == freed + 5).ConfigureAwait(true);
        await CheckBinderFailureAfterFreeAsync(root, scene, dispatcher).ConfigureAwait(true);
    }

    private static async Task CheckBinderFailureAfterFreeAsync(QuickStartRoot root, PackedScene scene,
        SynchronizationContextGameDispatcher dispatcher)
    {
        var route = new UiRoute<int>("smoke_failed_bind_after_free");
        var expected = new InvalidOperationException("Expected binding failure after releasing the root.");
        var routes = new UiRegistry();
        routes.RegisterGodotScene<QuickStartSceneProbe, int>(route, scene, (control, _, _) =>
        {
            Require(control.GetParent() is null, "The binder received a mounted root.");
            control.Free();
            throw expected;
        });

        var ui = new UiService(routes, root.UiRoot, dispatcher);
        await using var lifetime = ui.ConfigureAwait(true);
        var freed = QuickStartSceneProbe.Freed;
        var failure = await CaptureOpenFailureAsync(ui.PushAsync(route, 0)).ConfigureAwait(true);
        Require(ReferenceEquals(failure, expected),
            "The view factory replaced the original exception after the binder freed the root.");
        Require(QuickStartSceneProbe.Freed == freed + 1, "The root freed by the binder must be destroyed once.");
        Require(ui.Snapshot.Views.Count == 0, "A binder that freed its root and threw retained a UI entry.");
    }

    private static void PackSceneProbe(PackedScene scene)
    {
        var template = new QuickStartSceneProbe();
        try
        {
            Require(scene.Pack(template) == Error.Ok, "Could not pack the native scene probe.");
        }
        finally
        {
            template.Free();
        }
    }

    private static void CheckRequiredBinder(UiRegistry routes, PackedScene scene)
    {
        try
        {
            routes.RegisterGodotScene<QuickStartSceneProbe, int>(new UiRoute<int>("smoke_missing_bind"), scene, null!);
        }
        catch (ArgumentNullException error) when (string.Equals(error.ParamName, "bind", StringComparison.Ordinal))
        {
            return;
        }
        throw new InvalidOperationException("The typed overload accepted a null binder.");
    }

    private static async Task<InvalidOperationException> CaptureOpenFailureAsync(Task<UiOperationResult> operation)
    {
        try
        {
            await operation.ConfigureAwait(true);
        }
        catch (InvalidOperationException error)
        {
            return error;
        }
        throw new InvalidOperationException("The invalid scene route opened successfully.");
    }

    private static async Task CheckFailedStartupAsync(QuickStartRoot root)
    {
        var invalid = new QuickStartRoot { PageScene = root.PageScene, Items = root.Items };
        var dispatcher = new SynchronizationContextGameDispatcher(SynchronizationContext.Current
            ?? throw new InvalidOperationException("Native checks require the owning context."));
        var architecture = new QuickStartArchitecture(invalid, dispatcher);
        await using var lifetime = architecture.ConfigureAwait(true);
        try
        {
            try
            {
                await architecture.InitializeAsync().ConfigureAwait(true);
                throw new InvalidOperationException("Missing scene reference was accepted.");
            }
            catch (InvalidDataException)
            {
            }
            Require(!architecture.IsReady && invalid.GetChildCount() == 0, "Failed startup retained native children.");
        }
        finally
        {
            invalid.Free();
        }
    }

    private static void ExpectRejected(Action action)
    {
        try
        {
            action();
        }
        catch (InvalidDataException)
        {
            return;
        }
        catch (InvalidOperationException)
        {
            return;
        }
        throw new InvalidOperationException("Invalid resource registration was accepted.");
    }

    private static void Click(QuickStartRoot root, string name)
    {
        var button = root.FindChild(name, recursive: true, owned: false) as Button
            ?? throw new InvalidOperationException("Missing native button: " + name);
        button.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private static async Task WaitAsync(QuickStartRoot root, Func<bool> condition)
    {
        for (var frame = 0; frame < 300 && !condition(); frame++)
            await root.ToSignal(root.GetTree(), SceneTree.SignalName.ProcessFrame);
        Require(condition(), "Native action did not complete.");
        await root.ToSignal(root.GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
