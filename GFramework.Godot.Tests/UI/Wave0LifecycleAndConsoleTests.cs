// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Acceptance;
using GFramework.Godot.Extensions;
using GFramework.Godot.UI;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 Wave 0 生命周期安全释放修复：节点退树订阅失效守卫、UI 控件按在树状态分流释放，以及调试控制台信号解绑计划执行。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave0LifecycleAndConsoleTests
{
    private static readonly string[] ExpectedUnboundSignals = ["copy", "clear", "suggestions", "input_submit"];

    /// <summary>
    ///     验证节点仍有效时手动释放组合句柄会精确退订一次并释放内部订阅一次，重复释放幂等。
    /// </summary>
    [Test]
    public void DisposeWhenNodeExitsCore_WhenNodeIsValid_Should_UnsubscribeAndDisposeOnce()
    {
        var inner = new TrackingDisposable();
        Action? subscribedHandler = null;
        Action? unsubscribedHandler = null;
        var subscribeCount = 0;
        var unsubscribeCount = 0;

        var lifetime = SubscriptionExtensions.DisposeWhenNodeExitsCore(
            inner,
            static () => true,
            handler =>
            {
                subscribeCount++;
                subscribedHandler = handler;
            },
            handler =>
            {
                unsubscribeCount++;
                unsubscribedHandler = handler;
            });

        lifetime.Dispose();
        lifetime.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(subscribeCount, Is.EqualTo(1));
            Assert.That(unsubscribeCount, Is.EqualTo(1));
            Assert.That((object?)unsubscribedHandler, Is.SameAs(subscribedHandler));
            Assert.That(inner.DisposeCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证节点触发退树回调时会自动退订并释放内部订阅，随后再显式释放句柄不会重复执行。
    /// </summary>
    [Test]
    public void DisposeWhenNodeExitsCore_WhenNodeExits_Should_DetachAndDisposeOnce()
    {
        var inner = new TrackingDisposable();
        Action? subscribedHandler = null;
        var unsubscribeCount = 0;

        var lifetime = SubscriptionExtensions.DisposeWhenNodeExitsCore(
            inner,
            static () => true,
            handler => subscribedHandler = handler,
            _ => unsubscribeCount++);

        subscribedHandler!.Invoke();
        lifetime.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(unsubscribeCount, Is.EqualTo(1));
            Assert.That(inner.DisposeCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证节点在句柄释放前已失效时，释放组合句柄会跳过退订回调（避免 <see cref="ObjectDisposedException" />）并仍安全释放内部订阅。
    /// </summary>
    [Test]
    public void DisposeWhenNodeExitsCore_WhenNodeBecomesInvalidBeforeDispose_Should_SkipUnsubscribeWithoutThrowing()
    {
        var inner = new TrackingDisposable();
        var isNodeValid = true;
        var unsubscribeCount = 0;

        var lifetime = SubscriptionExtensions.DisposeWhenNodeExitsCore(
            inner,
            () => isNodeValid,
            static _ => { },
            _ =>
            {
                unsubscribeCount++;
                throw new ObjectDisposedException("SimulatedDisposedNode");
            });

        isNodeValid = false;

        Assert.DoesNotThrow(() => lifetime.Dispose());
        Assert.Multiple(() =>
        {
            Assert.That(unsubscribeCount, Is.EqualTo(0));
            Assert.That(inner.DisposeCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证即使退订回调在极端竞态下抛出异常，内部订阅仍会在 <see langword="finally" /> 中安全释放而不会泄漏。
    /// </summary>
    [Test]
    public void DisposeWhenNodeExitsCore_WhenUnsubscribeThrows_Should_StillDisposeInnerSubscription()
    {
        var inner = new TrackingDisposable();
        var lifetime = SubscriptionExtensions.DisposeWhenNodeExitsCore(
            inner,
            static () => true,
            static _ => { },
            static _ => throw new InvalidOperationException("SimulatedUnsubscribeRace"));

        Assert.Throws<InvalidOperationException>(() => lifetime.Dispose());
        Assert.That(inner.DisposeCount, Is.EqualTo(1));
    }

    /// <summary>
    ///     验证传入已失效节点时立即释放内部订阅且不注册任何退树回调，后续释放返回句柄不会重复释放内部订阅。
    /// </summary>
    [Test]
    public void DisposeWhenNodeExitsCore_WhenNodeInitiallyInvalid_Should_DisposeImmediatelyWithoutSubscribing()
    {
        var inner = new TrackingDisposable();
        var subscribeCount = 0;
        var unsubscribeCount = 0;

        var lifetime = SubscriptionExtensions.DisposeWhenNodeExitsCore(
            inner,
            static () => false,
            _ => subscribeCount++,
            _ => unsubscribeCount++);

        Assert.Multiple(() =>
        {
            Assert.That(inner.DisposeCount, Is.EqualTo(1));
            Assert.That(subscribeCount, Is.EqualTo(0));
            Assert.That(unsubscribeCount, Is.EqualTo(0));
        });

        lifetime.Dispose();

        Assert.That(inner.DisposeCount, Is.EqualTo(1));
    }

    /// <summary>
    ///     验证 <see cref="SubscriptionExtensions.DisposeWhenNodeExitsCore" /> 对空参数立即抛出 <see cref="ArgumentNullException" />。
    /// </summary>
    [Test]
    public void DisposeWhenNodeExitsCore_WhenArgumentIsNull_Should_ThrowArgumentNullException()
    {
        var inner = new TrackingDisposable();
        static bool IsValid() => true;
        static void Subscribe(Action _)
        {
        }

        static void Unsubscribe(Action _)
        {
        }

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() =>
                SubscriptionExtensions.DisposeWhenNodeExitsCore(null!, IsValid, Subscribe, Unsubscribe));
            Assert.Throws<ArgumentNullException>(() =>
                SubscriptionExtensions.DisposeWhenNodeExitsCore(inner, null!, Subscribe, Unsubscribe));
            Assert.Throws<ArgumentNullException>(() =>
                SubscriptionExtensions.DisposeWhenNodeExitsCore(inner, IsValid, null!, Unsubscribe));
            Assert.Throws<ArgumentNullException>(() =>
                SubscriptionExtensions.DisposeWhenNodeExitsCore(inner, IsValid, Subscribe, null!));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotUiView.TryDisposeControl(bool, bool, bool, bool, Action, Action, Action, Action)" />
    ///     对托管控件按在树状态分流：在树调 <c>QueueFree</c>，离树孤儿立即调 <c>Free</c>，已失效或已排队跳过释放。
    /// </summary>
    [Test]
    public void TryDisposeControl_Owned_Should_BranchByTreeMembershipAndSkipInvalidOrQueued()
    {
        var restored = 0;
        var hidden = 0;
        var queueFreed = 0;
        var freedImmediately = 0;
        bool Invoke(bool isValid, bool isQueued, bool isInsideTree) =>
            GodotUiView.TryDisposeControl(
                ownsControl: true,
                isValid: isValid,
                isQueuedForDeletion: isQueued,
                isInsideTree: isInsideTree,
                () => restored++,
                () => hidden++,
                () => queueFreed++,
                () => freedImmediately++);

        var insideTree = Invoke(isValid: true, isQueued: false, isInsideTree: true);
        var detachedOrphan = Invoke(isValid: true, isQueued: false, isInsideTree: false);
        var invalidDetached = Invoke(isValid: false, isQueued: false, isInsideTree: false);
        var queuedInsideTree = Invoke(isValid: true, isQueued: true, isInsideTree: true);
        var queuedDetached = Invoke(isValid: true, isQueued: true, isInsideTree: false);

        Assert.Multiple(() =>
        {
            Assert.That(
                (insideTree, detachedOrphan, invalidDetached, queuedInsideTree, queuedDetached),
                Is.EqualTo((true, true, false, false, false)));
            Assert.That((restored, hidden, queueFreed, freedImmediately), Is.EqualTo((0, 0, 1, 1)));
        });
    }

    /// <summary>
    ///     验证调用方持有的控件无论是否在树，都只恢复原始输入属性并按需隐藏，绝不触发任何原生释放回调。
    /// </summary>
    [Test]
    public void TryDisposeControl_CallerOwned_Should_NeverInvokeQueueFreeOrImmediateFree()
    {
        var restored = 0;
        var hidden = 0;
        var queueFreed = 0;
        var freedImmediately = 0;

        var detachedLive = GodotUiView.TryDisposeControl(
            ownsControl: false,
            isValid: true,
            isQueuedForDeletion: false,
            isInsideTree: false,
            () => restored++,
            () => hidden++,
            () => queueFreed++,
            () => freedImmediately++);
        var detachedQueued = GodotUiView.TryDisposeControl(
            ownsControl: false,
            isValid: true,
            isQueuedForDeletion: true,
            isInsideTree: false,
            () => restored++,
            () => hidden++,
            () => queueFreed++,
            () => freedImmediately++);

        Assert.Multiple(() =>
        {
            Assert.That((detachedLive, detachedQueued), Is.EqualTo((false, false)));
            Assert.That((restored, hidden, queueFreed, freedImmediately), Is.EqualTo((2, 1, 0, 0)));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotUiView.TryDisposeUnusedControl(bool, bool, bool, Action, Action)" />
    ///     对未打开的预创建保留控件按在树状态分流释放，并跳过无效或已入队控件。
    /// </summary>
    [Test]
    public void TryDisposeUnusedControl_Should_BranchByTreeMembershipAndValidateArguments()
    {
        var queueFreed = 0;
        var freedImmediately = 0;

        var insideTree = GodotUiView.TryDisposeUnusedControl(
            isValid: true,
            isQueuedForDeletion: false,
            isInsideTree: true,
            () => queueFreed++,
            () => freedImmediately++);
        var detachedOrphan = GodotUiView.TryDisposeUnusedControl(
            isValid: true,
            isQueuedForDeletion: false,
            isInsideTree: false,
            () => queueFreed++,
            () => freedImmediately++);
        var invalid = GodotUiView.TryDisposeUnusedControl(
            isValid: false,
            isQueuedForDeletion: false,
            isInsideTree: false,
            () => queueFreed++,
            () => freedImmediately++);
        var queued = GodotUiView.TryDisposeUnusedControl(
            isValid: true,
            isQueuedForDeletion: true,
            isInsideTree: true,
            () => queueFreed++,
            () => freedImmediately++);

        Assert.Multiple(() =>
        {
            Assert.That((insideTree, detachedOrphan, invalid, queued), Is.EqualTo((true, true, false, false)));
            Assert.That((queueFreed, freedImmediately), Is.EqualTo((1, 1)));
            Assert.Throws<ArgumentNullException>(() =>
                GodotUiView.TryDisposeUnusedControl(isValid: true, isQueuedForDeletion: false, isInsideTree: true, null!, static () => { }));
            Assert.Throws<ArgumentNullException>(() =>
                GodotUiView.TryDisposeUnusedControl(isValid: true, isQueuedForDeletion: false, isInsideTree: false, static () => { }, null!));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotDebugConsoleOverlay.ExecuteSignalUnbindPlan" />
    ///     仅对有效条目按顺序执行解绑并返回精确计数，同时正确处理空计划与空参数。
    /// </summary>
    [Test]
    public void ExecuteSignalUnbindPlan_Should_UnbindOnlyValidEntriesAndReturnExactCount()
    {
        var executed = new List<string>();

        var unboundCount = GodotDebugConsoleOverlay.ExecuteSignalUnbindPlan(
            (IsValid: true, Unbind: () => executed.Add("copy")),
            (IsValid: false, Unbind: () => executed.Add("export")),
            (IsValid: true, Unbind: () => executed.Add("clear")),
            (IsValid: false, Unbind: () => executed.Add("close")),
            (IsValid: true, Unbind: () => executed.Add("suggestions")),
            (IsValid: true, Unbind: () => executed.Add("input_submit")),
            (IsValid: false, Unbind: () => executed.Add("input_change")));

        var emptyCount = GodotDebugConsoleOverlay.ExecuteSignalUnbindPlan();

        Assert.Multiple(() =>
        {
            Assert.That(unboundCount, Is.EqualTo(4));
            Assert.That(executed, Is.EqualTo(ExpectedUnboundSignals));
            Assert.That(emptyCount, Is.EqualTo(0));
            Assert.Throws<ArgumentNullException>(() => GodotDebugConsoleOverlay.ExecuteSignalUnbindPlan(null!));
        });
    }

    private sealed class TrackingDisposable : IDisposable
    {
        public int DisposeCount
        {
            get;
            private set;
        }

        public void Dispose()
        {
            DisposeCount++;
        }
    }
}
