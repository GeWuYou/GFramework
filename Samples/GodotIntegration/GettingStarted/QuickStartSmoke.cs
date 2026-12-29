// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Events;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Data;
using GFramework.Game.Runtime;
using GFramework.Game.Serializer;
using GFramework.Game.Setting;
using GFramework.Game.UI;
using GFramework.Godot.Audio;
using GFramework.Godot.Scene;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;
using GFramework.Godot.Storage;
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
        await CheckNativeSceneFactoryAsync(root).ConfigureAwait(true);
        await CheckAudioBusHierarchyAsync().ConfigureAwait(true);
        CheckToneSequence();
        await CheckRepeatedTransitionsAsync(root).ConfigureAwait(true);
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

    private static void CheckToneSequence()
    {
        var synth = new ProceduralAudio(8000);
        using var tone = synth.CreateToneSequence(0.125f, [(440f, 0.125f, 0.25f)], squareMix: 0f);
        using var longNote = synth.CreateToneSequence(0.125f, [(440f, float.MaxValue, 0.25f)], squareMix: 0f);
        using var silent = synth.CreateToneSequence(0.125f, [], squareMix: 0f);
        var pcm = tone.Data;
        Require(pcm.Length == 2000 && !pcm.AsSpan().SequenceEqual(silent.Data), "Unexpected tone or silence.");
        Require(pcm.AsSpan().SequenceEqual(longNote.Data), "A long note must fill the remaining buffer.");
        using var burst = synth.CreateBurst(0.125f, 440f, 220f, 0.5f, 0.2f);
        using var sweep = synth.CreateSweep(0.125f, 440f, 220f, 0.5f, 0.2f, 0.1f);
        using var single = synth.SynthesizeTone(0.125, 440, 220, 0.5, 0.1);
        using var chord = synth.SynthesizeChord(0.125, [440, 660], 0.3);
        using var rustle = synth.SynthesizeRustle(0.125, 0.3, 0.2);
        foreach (var stream in new[] { burst, sweep, single, chord, rustle })
        {
            Require(stream.Format == AudioStreamWav.FormatEnum.Format16Bits && stream.MixRate == 8000 && !stream.Stereo,
                "Expected mono PCM16 at the selected sample rate.");
            var data = stream.Data;
            Require(data.Length == pcm.Length && !data.AsSpan().SequenceEqual(silent.Data), "Unexpected synthesized stream.");
        }

        GD.Print("GFRAMEWORK_TONE_DURATION_PASS");
    }

    private static async Task CheckRepeatedTransitionsAsync(QuickStartRoot root)
    {
        var overlay = new TransitionProbe();
        try
        {
            await overlay.CloseAsync().ConfigureAwait(true);
            throw new InvalidDataException("A detached curtain admitted the transition.");
        }
        catch (InvalidOperationException)
        {
            // A detached overlay cannot intercept input.
        }

        root.AddChild(overlay);
        try
        {
            CheckButtonLifetime(overlay);
            for (var cycle = 0; cycle < 2; cycle++)
            {
                await overlay.CloseAsync().ConfigureAwait(true);
                Require(overlay.Tip.Visible && overlay.Tip.Modulate.A > 0.99f, "A subsequent tip remained hidden.");
                await overlay.OpenAsync().ConfigureAwait(true);
                Require(!overlay.Tip.Visible, "The tip stayed visible after opening.");
            }
        }
        finally
        {
            overlay.QueueFree();
        }

        GD.Print("GFRAMEWORK_NATIVE_TRANSITION_RECOVERY_PASS");
    }

    private static void CheckButtonLifetime(TransitionProbe overlay)
    {
        var button = new Button { Size = new Vector2(100, 100), Scale = new Vector2(0.8f, 0.8f) };
        overlay.AddChild(button);
        var origin = button.GetTransform().Origin;
        using var feedback = GodotButtonFeedback.Attach(button);
        button.EmitSignal(BaseButton.SignalName.ButtonDown);
        Require(button.GetTransform().Origin.IsEqualApprox(origin), "Centering the pivot shifted the control.");
        Require(ReferenceEquals(feedback, GodotButtonFeedback.Attach(button)), "A button received two bindings.");
        button.Disabled = true;
        button.EmitSignal(CanvasItem.SignalName.Draw);
        Require(button.PivotOffset == Vector2.Zero, "Disabled button retained its pressed pivot.");
        button.Disabled = false;
        button.EmitSignal(BaseButton.SignalName.ButtonDown);
        using var motion = new GodotSurfaceMotion(button);
        var stale = false;
        var final = 0f;
        motion.TweenHover(0f, 1f, 0.1, _ => stale = true);
        motion.TweenHover(0f, 0.5f, 0.1, value => final = value, reducedMotion: true);
        Require(final == 0.5f, "Reduced motion did not apply the target.");
        overlay.RemoveChild(button);
        try
        {
            motion.TweenHover(0f, 1f, 0.1, _ => stale = true);
            throw new InvalidDataException("An unmounted surface accepted an animation.");
        }
        catch (ObjectDisposedException)
        {
            Require(!stale, "A replaced hover track ran after cancellation.");
        }

        Require(button.PivotOffset.IsEqualApprox(Vector2.Zero) && button.GetTransform().Origin.IsEqualApprox(origin),
            "Resting transform changed after the button feedback was reset.");

        overlay.AddChild(button);
        GD.Print("GFRAMEWORK_BUTTON_SURFACE_LIFETIME_PASS");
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

    /// <summary>Verifies typed binding and ownership on the same native factory used by registry callers.</summary>
    private static async Task CheckNativeSceneFactoryAsync(QuickStartRoot root)
    {
        const string key = "native_scene";
        using var scene = new PackedScene();
        PackSceneProbe(scene);
        var registry = new GodotSceneRegistry();
        registry.Registry(key, scene);
        var factory = new GodotSceneFactory(registry);

        var freed = QuickStartSceneProbe.Freed;
        var mismatch = CaptureSceneFailure(() => factory.Create<Node2D>(scene, key, _ =>
            throw new InvalidOperationException("Mismatched root reached the binder.")));
        Require(mismatch.Message.Contains(key, StringComparison.Ordinal) &&
                mismatch.Message.Contains(nameof(Node2D), StringComparison.Ordinal) &&
                mismatch.Message.Contains(nameof(QuickStartSceneProbe), StringComparison.Ordinal),
            "The native scene mismatch lost the key or root types.");
        Require(QuickStartSceneProbe.Freed == freed + 1, "A wrong-type native scene root must be freed once.");

        var expected = new InvalidOperationException("Expected native scene binding failure.");
        var failure = CaptureSceneFailure(() => factory.Create<QuickStartSceneProbe>(scene, key, _ => throw expected));
        Require(ReferenceEquals(failure, expected) && QuickStartSceneProbe.Freed == freed + 2,
            "A binding failure must preserve the original exception and free its native scene.");

        failure = CaptureSceneFailure(() => factory.Create<QuickStartSceneProbe>(scene, key, node =>
        {
            node.Free();
            throw expected;
        }));
        Require(ReferenceEquals(failure, expected) && QuickStartSceneProbe.Freed == freed + 3,
            "A binder that already freed its root must not cause a second release.");

        await CheckInvalidBinderReturnsAsync(root, factory, scene, key).ConfigureAwait(true);
        GD.Print("GFRAMEWORK_TYPED_NATIVE_SCENE_OWNERSHIP_PASS");

        var bound = factory.Create<QuickStartSceneProbe>(scene, key, node =>
        {
            Require(node.GetParent() is null && !node.IsInsideTree(), "Native binding ran after mounting.");
            node.MouseFilter = Control.MouseFilterEnum.Ignore;
        });
        var registered = factory.Create(key);
        try
        {
            Require(bound is ControlSceneBehavior { Original: QuickStartSceneProbe probe } &&
                    probe.MouseFilter == Control.MouseFilterEnum.Ignore && string.Equals(bound.Key, key, StringComparison.Ordinal),
                "The typed native scene lost its configured root or behavior.");
            Require(registered is ControlSceneBehavior { Original: QuickStartSceneProbe } &&
                    string.Equals(registered.Key, key, StringComparison.Ordinal),
                "The registered factory no longer creates the original behavior.");
        }
        finally
        {
            await bound.OnUnloadAsync(CancellationToken.None).ConfigureAwait(true);
            await registered.OnUnloadAsync(CancellationToken.None).ConfigureAwait(true);
        }

        await WaitAsync(root, () => QuickStartSceneProbe.Freed == freed + 8).ConfigureAwait(true);
        GD.Print("GFRAMEWORK_TYPED_NATIVE_SCENE_PASS");
    }

    /// <summary>Rejects each callback that returns normally after invalidating the factory's ownership.</summary>
    private static async Task CheckInvalidBinderReturnsAsync(QuickStartRoot root, GodotSceneFactory factory,
        PackedScene scene, string key)
    {
        var parent = new Node();
        var freed = QuickStartSceneProbe.Freed;
        try
        {
            CheckReturn(static node => node.Free(), "Free");
            CheckReturn(static node => node.QueueFree(), "QueueFree");
            CheckReturn(node => parent.AddChild(node), "reparent");
            await root.ToSignal(root.GetTree(), SceneTree.SignalName.ProcessFrame);
            Require(QuickStartSceneProbe.Freed == freed + 3 && parent.GetChildCount() == 0,
                "Deferred deletion or parenting retained or released a rejected scene again.");
        }
        finally
        {
            parent.Free();
        }

        void CheckReturn(Action<QuickStartSceneProbe> bind, string operation)
        {
            var before = QuickStartSceneProbe.Freed;
            var error = CaptureSceneFailure(() => factory.Create(scene, key, bind));
            Require(error.Message.Contains(key, StringComparison.Ordinal) &&
                    error.Message.Contains("must leave its root alive and unparented", StringComparison.Ordinal),
                $"The ownership guard did not reject the {operation} callback.");
            Require(QuickStartSceneProbe.Freed == before + 1 && parent.GetChildCount() == 0,
                $"The {operation} callback left a native scene child behind or released it twice.");
        }
    }

    /// <summary>Captures the original error without treating an unexpectedly created scene as a pass.</summary>
    private static InvalidOperationException CaptureSceneFailure(Func<ISceneBehavior> create)
    {
        ISceneBehavior behavior;
        try
        {
            behavior = create();
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }

        if (behavior.Original is Node node && GodotObject.IsInstanceValid(node))
            node.Free();
        throw new InvalidOperationException("The invalid native scene was created.");
    }

    /// <summary>Compares parent gain, native mute, and reset with fixed gains on the routed children.</summary>
    private static async Task CheckAudioBusHierarchyAsync()
    {
        using var originalLayout = AudioServer.GenerateBusLayout();
        try
        {
            AudioServer.BusCount = 5;
            ConfigureBus(1, "Music", "Master", 0f);
            ConfigureBus(2, "SFX", "Master", 0f);
            ConfigureBus(3, "Interface", "SFX", -3f);
            ConfigureBus(4, "Combat", "SFX", -6f);

            var dispatcher = new SynchronizationContextGameDispatcher(SynchronizationContext.Current
                ?? throw new InvalidOperationException("Audio settings require the owning context."));
            var serializer = DemoJsonContext.CreateSerializer();
            using var storage = new GodotFileStorage(serializer);
            using var repository = new UnifiedSettingsDataRepository(storage, serializer);
            var model = new SettingsModel<UnifiedSettingsDataRepository>(new AudioLocationProvider(), repository,
                dispatcher: dispatcher);
            var audio = new GodotAudioSettings(model, new AudioBusMap());
            model.RegisterApplicator(audio);
            var settings = new SettingsSystem(model, dispatcher: dispatcher);

            var data = model.GetData<AudioSettings>();
            data.SfxVolume = 0.5f;
            await settings.ApplyAllAsync(CancellationToken.None).ConfigureAwait(true);
            CheckSfxGain(Mathf.LinearToDb(0.5f));

            // A game's separate mute toggle acts on the parent and survives changes to slider gain.
            AudioServer.SetBusMute(2, enable: true);
            await settings.ResetAllAsync(CancellationToken.None).ConfigureAwait(true);
            Require(AudioServer.IsBusMute(2) && !AudioServer.IsBusMute(3) && !AudioServer.IsBusMute(4),
                "Reset changed the separate mute state or muted individual child buses.");
            Require(Mathf.IsEqualApprox(data.SfxVolume, 0.8f), "Reset did not restore the default SFX volume.");
            CheckSfxGain(Mathf.LinearToDb(0.8f));
            AudioServer.SetBusMute(2, enable: false);
            Require(!AudioServer.IsBusMute(2), "The parent could not be unmuted.");
            GD.Print("GFRAMEWORK_AUDIO_BUS_HIERARCHY_PASS");
        }
        finally
        {
            AudioServer.SetBusLayout(originalLayout);
        }

        static void ConfigureBus(int index, string name, string send, float gainDb)
        {
            AudioServer.SetBusName(index, name);
            AudioServer.SetBusSend(index, send);
            AudioServer.SetBusVolumeDb(index, gainDb);
            AudioServer.SetBusMute(index, enable: false);
        }

        static void CheckSfxGain(float gainDb)
        {
            Require(AudioServer.GetBusSend(3) == "SFX" && AudioServer.GetBusSend(4) == "SFX",
                "The sound effects buses do not route to their common parent.");
            Require(Mathf.IsEqualApprox(AudioServer.GetBusVolumeDb(2), gainDb) &&
                    Mathf.IsEqualApprox(AudioServer.GetBusVolumeDb(3), -3f) &&
                    Mathf.IsEqualApprox(AudioServer.GetBusVolumeDb(4), -6f),
                "Applying the slider changed a child gain instead of its parent.");
        }
    }

    /// <summary>Supplies the sample settings section key without accessing storage in the audio smoke.</summary>
    private sealed class AudioLocationProvider : IDataLocationProvider
    {
        /// <inheritdoc />
        public IDataLocation GetLocation(Type type) => new DemoSettingsLocation();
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
