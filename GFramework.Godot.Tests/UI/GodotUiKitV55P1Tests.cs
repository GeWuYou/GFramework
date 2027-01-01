// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using GFramework.Core.Abstractions.Property;
using GFramework.Core.Abstractions.StateManagement;
using GFramework.Core.Property;
using GFramework.Godot.Acceptance;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 v5.5.0 P1 套件的纯托管核心：内联二次确认控制器、响应式切片绑定适配器、
///     悬浮卡延迟状态机、HUD 避让矩形注册表、顺序焦点链与提升至 <c>Acceptance</c> 的三项 UI 审计探针。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiKitV55P1Tests
{
    private static readonly int[] ExpectedBoundValues = [1, 2, 3];
    private static readonly int[] ExpectedSliceValues = [10, 20, 20];
    private static readonly string[] ExpectedOrderedDispatchValues = ["fresh_B"];

    /// <summary>验证 <see cref="InlineConfirmButtonController" /> 的首次武装、超时自动复位与窗口内二次确认。</summary>
    [Test]
    public void InlineConfirmButtonController_ShouldArmExpireAndConfirm()
    {
        var controller = new InlineConfirmButtonController(confirmWindowSeconds: 4.0f);
        var stateChanges = 0;
        controller.StateChanged += (_, _) => stateChanges++;

        Assert.Multiple(() =>
        {
            Assert.That(controller.ConfirmWindowSeconds, Is.EqualTo(4.0f));
            Assert.That(controller.IsArmed, Is.False);
            Assert.That(controller.ConfirmOrArm(), Is.False);
            Assert.That(controller.IsArmed, Is.True);
            Assert.That(controller.Step(2.0f), Is.False);
            Assert.That(controller.RemainingSeconds, Is.EqualTo(2.0f).Within(0.001f));
            Assert.That(controller.Step(2.5f), Is.True);
            Assert.That(controller.IsArmed, Is.False);
            Assert.That(controller.ConfirmOrArm(), Is.False);
            Assert.That(controller.ConfirmOrArm(), Is.True);
            Assert.That(controller.IsArmed, Is.False);
            Assert.That(stateChanges, Is.EqualTo(4));
        });

        var fallback = new InlineConfirmButtonController(confirmWindowSeconds: -1f);
        Assert.That(fallback.ConfirmWindowSeconds, Is.EqualTo(4.0f));
    }

    /// <summary>验证 <see cref="UiReactiveBindingExtensions.Bind{T}" /> 与 <see cref="UiReactiveBindingExtensions.BindSelected{TState,TSlice}" /> 去重与重绑周期。</summary>
    [Test]
    public void UiReactiveBindingExtensions_ShouldDeliverInitDeduplicateSlicesAndRebind()
    {
        var property = new BindableProperty<int>(1);
        var store = new FakeReadonlyStore<TestUiState>(new TestUiState(Gold: 10, Noise: 0));
        var boundValues = new List<int>();
        var sliceValues = new List<int>();

        using var scope = new UiSubscriptionScope();
        scope.Bind(property, boundValues.Add);
        scope.BindSelected(store, static s => s.Gold, sliceValues.Add);

        property.Value = 2;
        store.Push(new TestUiState(Gold: 10, Noise: 1));
        store.Push(new TestUiState(Gold: 20, Noise: 2));

        var rebindSubCount = 0;
        var rebindUnsubCount = 0;
        scope.AddRebindableAction(() => rebindSubCount++, () => rebindUnsubCount++);

        scope.DetachActive();
        property.Value = 3;
        store.Push(new TestUiState(Gold: 20, Noise: 3));

        scope.Rebind();
        Assert.Multiple(() =>
        {
            Assert.That(boundValues, Is.EqualTo(ExpectedBoundValues));
            Assert.That(sliceValues, Is.EqualTo(ExpectedSliceValues));
            Assert.That(rebindSubCount, Is.EqualTo(2));
            Assert.That(rebindUnsubCount, Is.EqualTo(1));
        });
    }

    /// <summary>验证 <see cref="HoverCardDelayController" /> 的延迟显示、切锚点瞬切、移出宽限与卡片悬停保活。</summary>
    [Test]
    public void HoverCardDelayController_ShouldRespectShowDelayGraceAndCardHover()
    {
        var controller = new HoverCardDelayController(showDelaySeconds: 0.2f, hideGraceSeconds: 0.1f);
        Assert.That(controller.OnTriggerEnter("card_a"), Is.False);
        Assert.That(controller.Step(0.1f), Is.False);
        Assert.That(controller.IsVisible, Is.False);

        Assert.That(controller.Step(0.12f), Is.True);
        Assert.That(controller.ActiveKey, Is.EqualTo("card_a"));

        Assert.That(controller.OnTriggerEnter("card_b"), Is.True);
        Assert.That(controller.ActiveKey, Is.EqualTo("card_b"));

        controller.OnTriggerLeave("card_b");
        controller.SetPointerInsideCard(inside: true);
        Assert.That(controller.Step(0.5f), Is.False);
        Assert.That(controller.IsVisible, Is.True);

        controller.SetPointerInsideCard(inside: false);
        Assert.That(controller.Step(0.15f), Is.True);
        Assert.That(controller.IsVisible, Is.False);
    }

    /// <summary>验证 <see cref="HoverCardDelayController.OnTriggerLeave" /> 忽略旧卡片的迟到移出通知，不会误关当前新卡片。</summary>
    [Test]
    public void HoverCardDelayController_ShouldIgnoreStaleLeaveAfterSwitchingCards()
    {
        var controller = new HoverCardDelayController(showDelaySeconds: 0.2f, hideGraceSeconds: 0.1f);
        Assert.That(controller.OnTriggerEnter("card_a"), Is.False);
        Assert.That(controller.Step(0.25f), Is.True);
        Assert.That(controller.ActiveKey, Is.EqualTo("card_a"));

        Assert.That(controller.OnTriggerEnter("card_b"), Is.True);
        Assert.That(controller.ActiveKey, Is.EqualTo("card_b"));

        controller.OnTriggerLeave("card_a");
        Assert.That(controller.Step(0.5f), Is.False);
        Assert.That(controller.IsVisible, Is.True);
        Assert.That(controller.ActiveKey, Is.EqualTo("card_b"));
    }

    /// <summary>验证 <see cref="UiReactiveBindingExtensions.UiDispatchGate" /> 的单调序号防覆盖与取消丢弃。</summary>
    [Test]
    public void UiDispatchGate_ShouldDropStaleOffThreadPostsAndCancelledMutations()
    {
        var syncContext = new QueuedSyncContext();
        var gate = new UiReactiveBindingExtensions.UiDispatchGate(
            System.Environment.CurrentManagedThreadId,
            syncContext);
        var applied = new List<string>();

        RunOnBackgroundThread(() => gate.Dispatch(static () => true, () => applied.Add("stale_A")));
        gate.Dispatch(static () => true, () => applied.Add("fresh_B"));
        syncContext.Drain();

        RunOnBackgroundThread(() => gate.Dispatch(static () => true, () => applied.Add("stale_before_advance")));
        gate.AdvanceSequence();
        syncContext.Drain();

        RunOnBackgroundThread(() => gate.Dispatch(static () => true, () => applied.Add("queued_before_cancel")));
        gate.Cancel();
        syncContext.Drain();
        gate.Dispatch(static () => true, () => applied.Add("after_cancel"));

        Assert.That(applied, Is.EqualTo(ExpectedOrderedDispatchValues));
    }

    /// <summary>验证带 <c>beforeCancel</c> 拦截的 <see cref="UiModalStackCoordinator" /> 取消流保留栈条目直至异步关闭完成。</summary>
    [Test]
    public void UiModalStackCoordinator_BeforeCancelDeferringClose_ShouldKeepEntryUntilRemoved()
    {
        using var coordinator = new UiModalStackCoordinator();
        var cancelInvocations = 0;
        var dismissInvocations = 0;
        var entry = new UiModalEntry(
            "settings",
            () => dismissInvocations++,
            DismissOnCancel: false,
            BeforeCancel: () =>
            {
                cancelInvocations++;
                return true;
            });

        Assert.That(coordinator.Push(entry), Is.True);
        Assert.That(coordinator.HandleCancel(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(cancelInvocations, Is.EqualTo(1));
            Assert.That(dismissInvocations, Is.EqualTo(0));
            Assert.That(coordinator.Count, Is.EqualTo(1));
            Assert.That(coordinator.TopModalId, Is.EqualTo("settings"));
        });

        Assert.That(coordinator.Remove(entry), Is.True);
        Assert.That(coordinator.Count, Is.EqualTo(0));
    }

    private static void RunOnBackgroundThread(Action action)
    {
        using var done = new ManualResetEventSlim(initialState: false);
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                done.Set();
            }
        })
        {
            IsBackground = true,
        };
        worker.Start();
        done.Wait();
        if (failure is not null)
        {
            throw failure;
        }
    }

    /// <summary>验证 <see cref="HudAvoidRectRegistry" /> 避开已注册 HUD 区域并夹取于逻辑视口内。</summary>
    [Test]
    public void HudAvoidRectRegistry_ShouldShiftFloatingRectAwayFromRegisteredHudBars()
    {
        var registry = new HudAvoidRectRegistry();
        var viewport = new Rect2(Vector2.Zero, new Vector2(1280f, 720f));
        var topHud = new Rect2(new Vector2(0f, 0f), new Vector2(1280f, 56f));
        registry.SetRect("TopHud", topHud);

        var overlappingCandidate = new Rect2(new Vector2(200f, 20f), new Vector2(240f, 120f));
        var resolved = registry.ResolveAvoidedRect(overlappingCandidate, viewport, margin: 8f);

        Assert.Multiple(() =>
        {
            Assert.That(resolved.Intersects(topHud), Is.False);
            Assert.That(resolved.Position.Y, Is.GreaterThanOrEqualTo(64f));
            Assert.That(resolved.End.X, Is.LessThanOrEqualTo(1272f));
            Assert.That(registry.Unregister("TopHud"), Is.True);
            Assert.That(registry.Count, Is.EqualTo(0));
        });
    }

    /// <summary>验证 <see cref="GodotFocusHelper.ComputeSequentialFocusLinks{TNode}" /> 的回环与非回环顺序链接。</summary>
    [Test]
    public void GodotFocusHelper_ComputeSequentialFocusLinks_ShouldMatchWrapPolicy()
    {
        var a = new object();
        var b = new object();
        var c = new object();

        var wrapped = GodotFocusHelper.ComputeSequentialFocusLinks([a, b, c], wrap: true);
        var linear = GodotFocusHelper.ComputeSequentialFocusLinks([a, b, c], wrap: false);
        var single = GodotFocusHelper.ComputeSequentialFocusLinks([a], wrap: true);

        Assert.Multiple(() =>
        {
            Assert.That(wrapped, Has.Count.EqualTo(3));
            Assert.That(wrapped[0].Previous, Is.SameAs(c));
            Assert.That(wrapped[2].Next, Is.SameAs(a));
            Assert.That(linear[0].Previous, Is.Null);
            Assert.That(linear[2].Next, Is.Null);
            Assert.That(single, Has.Count.EqualTo(1));
            Assert.That(single[0].Previous, Is.Null);
            Assert.That(single[0].Next, Is.Null);
        });
    }

    /// <summary>验证提升至 <c>GFramework.Godot.Acceptance</c> 的边框、模态紧致度与表单宽度三项审计探针核心规则。</summary>
    [Test]
    public void PromotedAcceptanceAudits_ShouldFlagViolationsAndPassHealthyLayouts()
    {
        var borderIssues = UiBorderAuditProbe.EvaluateBorderBox(
            "/Root/Btn",
            new Rect2(new Vector2(10f, 10f), new Vector2(20f, 20f)),
            new UiBoxMargins(1f, 1f, 1f, 1f),
            new UiBoxMargins(12f, 4f, 12f, 4f),
            patchMargins: new UiBoxMargins(12f, 12f, 12f, 12f),
            focusDrawsCenter: true);

        var viewport = new Rect2(Vector2.Zero, new Vector2(1280f, 720f));
        var overflowModal = ModalTightnessAudit.Evaluate(
            "/Root/Modal",
            new Rect2(new Vector2(-10f, 40f), new Vector2(600f, 500f)),
            [new Rect2(new Vector2(20f, 60f), new Vector2(540f, 420f))],
            viewport);
        var healthyModal = ModalTightnessAudit.Evaluate(
            "/Root/Modal",
            new Rect2(new Vector2(270f, 60f), new Vector2(740f, 600f)),
            [new Rect2(new Vector2(290f, 80f), new Vector2(700f, 540f))],
            viewport);
        var fullBlankAllowedModal = ModalTightnessAudit.Evaluate(
            "/Root/Modal",
            new Rect2(new Vector2(270f, 60f), new Vector2(740f, 600f)),
            [],
            viewport,
            maxBlankRatio: 1f);

        var runawayForm = FormWidthAudit.EvaluateRow("/Root/Row", rowWidth: 500f, labelWidth: 60f, editorWidth: 460f);
        var healthyForm = FormWidthAudit.EvaluateRow("/Root/Row", rowWidth: 500f, labelWidth: 200f, editorWidth: 220f);

        Assert.Multiple(() =>
        {
            Assert.That(borderIssues.Any(static i => string.Equals(i.Category, "border_content_collapse", StringComparison.Ordinal)), Is.True);
            Assert.That(borderIssues.Any(static i => string.Equals(i.Category, "nine_slice_patch_collapse", StringComparison.Ordinal)), Is.True);
            Assert.That(borderIssues.Any(static i => string.Equals(i.Category, "focus_ring_filled_center", StringComparison.Ordinal)), Is.True);
            Assert.That(overflowModal.Any(static i => string.Equals(i.Category, "modal_viewport_overflow", StringComparison.Ordinal)), Is.True);
            Assert.That(healthyModal, Is.Empty);
            Assert.That(fullBlankAllowedModal, Is.Empty);
            Assert.That(runawayForm.Any(static i => string.Equals(i.Category, "form_editor_width_runaway", StringComparison.Ordinal)), Is.True);
            Assert.That(runawayForm.Any(static i => string.Equals(i.Category, "form_row_horizontal_overflow", StringComparison.Ordinal)), Is.True);
            Assert.That(healthyForm, Is.Empty);
        });
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct TestUiState(int Gold, int Noise);

    private sealed class FakeReadonlyStore<TState>(TState initial) : IReadonlyStore<TState>
    {
        private readonly List<Action<TState>> _listeners = [];

        public TState State { get; private set; } = initial;

        public void Push(TState next)
        {
            State = next;
            var snapshot = _listeners.ToArray();
            for (var i = 0; i < snapshot.Length; i++)
            {
                snapshot[i](next);
            }
        }

        public IDisposable Subscribe(Action<TState> listener)
        {
            _listeners.Add(listener);
            return new CallbackDisposable(() => _ = _listeners.Remove(listener));
        }

        public IDisposable SubscribeWithInitValue(Action<TState> listener)
        {
            var handle = Subscribe(listener);
            listener(State);
            return handle;
        }

        public void UnSubscribe(Action<TState> listener) => _ = _listeners.Remove(listener);
    }

    private sealed class CallbackDisposable(Action onDispose) : IDisposable
    {
        public void Dispose() => onDispose();
    }

    private sealed class QueuedSyncContext : SynchronizationContext
    {
        private readonly Queue<(SendOrPostCallback Callback, object? State)> _queue = new();

        public override void Post(SendOrPostCallback d, object? state)
        {
            lock (_queue)
            {
                _queue.Enqueue((d, state));
            }
        }

        public void Drain()
        {
            while (true)
            {
                (SendOrPostCallback Callback, object? State) next;
                lock (_queue)
                {
                    if (_queue.Count == 0)
                    {
                        return;
                    }

                    next = _queue.Dequeue();
                }

                next.Callback(next.State);
            }
        }
    }
}
