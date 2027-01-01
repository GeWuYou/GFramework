// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Tests.UI;

/// <summary>
///     验证 v5.5.0 安全 UI 原语、零分配脏值槽位、可重绑订阅作用域、局内模态栈协调器与九宫格合规校验的纯托管行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotUiKitV55Tests
{
    private static readonly string[] ExpectedConfirmOnly = ["confirm"];
    private static readonly string[] ExpectedConfirmThenInventory = ["confirm", "inventory"];
    /// <summary>验证 <see cref="UiDirtyGroup" /> 与 <see cref="UiDirtySlot{T}" /> 在值不变时跳过刷新，组失效后统一触发重绘。</summary>
    [Test]
    public void UiDirtySlot_ShouldSuppressUnchangedUpdates_AndInvalidateViaGroup()
    {
        var group = new UiDirtyGroup();
        var clockSlot = group.CreateSlot<(int Day, int Hour)>();
        var foodSlot = group.CreateSlot<int>();

        Assert.Multiple(() =>
        {
            Assert.That(clockSlot.HasValue, Is.False);
            Assert.That(clockSlot.Update((1, 8)), Is.True);
            Assert.That(clockSlot.HasValue, Is.True);
            Assert.That(clockSlot.Value, Is.EqualTo((1, 8)));
            Assert.That(clockSlot.Update((1, 8)), Is.False);
            Assert.That(clockSlot.Update((1, 9)), Is.True);

            Assert.That(foodSlot.Update(42), Is.True);
            Assert.That(foodSlot.Update(42), Is.False);
        });

        group.InvalidateAll();

        Assert.Multiple(() =>
        {
            Assert.That(clockSlot.HasValue, Is.False);
            Assert.That(foodSlot.HasValue, Is.False);
            Assert.That(clockSlot.Update((1, 9)), Is.True);
            Assert.That(foodSlot.Update(42), Is.True);
            Assert.That(clockSlot.Update((1, 9)), Is.False);
        });
    }

    /// <summary>验证 <see cref="UiSubscriptionScope" /> 支持一次性释放与保留视图的分离/重绑周期。</summary>
    [Test]
    public void UiSubscriptionScope_ShouldDetachAndRebindCleanly()
    {
        var subscribeCount = 0;
        var unsubscribeCount = 0;
        var oneShotDisposed = 0;

        using var scope = new UiSubscriptionScope();
        scope.AddAction(() => oneShotDisposed++);
        scope.AddRebindable(() =>
        {
            subscribeCount++;
            return new TestDisposable(() => unsubscribeCount++);
        });

        Assert.Multiple(() =>
        {
            Assert.That(subscribeCount, Is.EqualTo(1));
            Assert.That(unsubscribeCount, Is.EqualTo(0));
            Assert.That(scope.IsActive, Is.True);
        });

        scope.DetachActive();
        Assert.Multiple(() =>
        {
            Assert.That(unsubscribeCount, Is.EqualTo(1));
            Assert.That(oneShotDisposed, Is.EqualTo(1));
            Assert.That(scope.IsActive, Is.False);
        });

        scope.Rebind();
        Assert.Multiple(() =>
        {
            Assert.That(subscribeCount, Is.EqualTo(2));
            Assert.That(unsubscribeCount, Is.EqualTo(1));
            Assert.That(scope.IsActive, Is.True);
        });

        scope.Dispose();
        Assert.That(unsubscribeCount, Is.EqualTo(2));
    }

    /// <summary>验证 <see cref="UiModalStackCoordinator" /> 正确维护 LIFO 栈、前置取消拦截、单活模式与暂停分组释放。</summary>
    [Test]
    public void UiModalStackCoordinator_ShouldHonorStackOrderCancelHookAndPauseTokens()
    {
        var pauseManager = new PauseStackManager();
        using var coordinator = new UiModalStackCoordinator(pauseManager, allowStacking: true);
        var dismissed = new List<string>();
        var interceptOnce = true;

        var pushedFirst = coordinator.Push(new UiModalEntry(
            "inventory",
            () => dismissed.Add("inventory"),
            DismissOnCancel: true,
            PauseGroup: PauseGroup.Gameplay));
        var duplicate = coordinator.Push(new UiModalEntry("inventory", () => dismissed.Add("dup")));
        var pushedSecond = coordinator.Push(new UiModalEntry(
            "confirm",
            () => dismissed.Add("confirm"),
            DismissOnCancel: true,
            BeforeCancel: () =>
            {
                if (!interceptOnce)
                {
                    return false;
                }

                interceptOnce = false;
                return true;
            }));

        Assert.Multiple(() =>
        {
            Assert.That(pushedFirst, Is.True);
            Assert.That(duplicate, Is.False);
            Assert.That(pushedSecond, Is.True);
            Assert.That(coordinator.Count, Is.EqualTo(2));
            Assert.That(coordinator.TopModalId, Is.EqualTo("confirm"));
            Assert.That(pauseManager.IsPaused(PauseGroup.Gameplay), Is.True);
        });

        Assert.That(coordinator.HandleCancel(), Is.True);
        Assert.That(coordinator.TopModalId, Is.EqualTo("confirm"));
        Assert.That(dismissed, Is.Empty);

        Assert.That(coordinator.HandleCancel(), Is.True);
        Assert.That(coordinator.TopModalId, Is.EqualTo("inventory"));
        Assert.That(dismissed, Is.EqualTo(ExpectedConfirmOnly));

        Assert.That(coordinator.HandleCancel(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(coordinator.HasActiveModal, Is.False);
            Assert.That(dismissed, Is.EqualTo(ExpectedConfirmThenInventory));
            Assert.That(pauseManager.IsPaused(PauseGroup.Gameplay), Is.False);
            Assert.That(coordinator.HandleCancel(), Is.False);
        });
    }

    /// <summary>验证安全滚动宽度、下拉弹窗高度夹取、锚点尺寸消毒、表单角色规则与九宫格按钮校验纯托管函数。</summary>
    [Test]
    public void SafePrimitivesPureMath_ShouldEnforceBoundsAndChromeInvariants()
    {
        var validNineSlice = NineSliceButtonChrome.Validate(
            new Vector2(64f, 48f),
            NineSliceMargins.Symmetric(12f, 10f),
            NineSliceMargins.Symmetric(14f, 8f),
            isRecessedSurface: false,
            focusDrawCenter: false);
        var recessedButton = NineSliceButtonChrome.Validate(
            new Vector2(64f, 48f),
            NineSliceMargins.Uniform(12f),
            NineSliceMargins.Uniform(10f),
            isRecessedSurface: true);
        var filledFocus = NineSliceButtonChrome.Validate(
            new Vector2(64f, 48f),
            NineSliceMargins.Uniform(12f),
            NineSliceMargins.Uniform(10f),
            focusDrawCenter: true);
        var invalidMargins = NineSliceButtonChrome.Validate(
            new Vector2(24f, 24f),
            NineSliceMargins.Uniform(12f),
            NineSliceMargins.Uniform(8f));

        Assert.Multiple(() =>
        {
            Assert.That(GodotControlAnchors.SanitizeSize(new Vector2(-10f, float.NaN)), Is.EqualTo(Vector2.Zero));
            Assert.That(GodotControlAnchors.SanitizeSize(new Vector2(120f, 44f)), Is.EqualTo(new Vector2(120f, 44f)));
            Assert.That(SafeOptionButton.ComputeMaxPopupHeight(720f), Is.EqualTo(324));
            Assert.That(SafeOptionButton.ComputeMaxPopupHeight(1080f), Is.EqualTo(380));
            Assert.That(UiSafeScroll.ComputeInnerContentWidth(400f, 14f, 4, 12), Is.EqualTo(370f));
            Assert.That(UiFormField.ShouldRestrictHorizontalExpand(FormFieldRole.BoundedControl), Is.True);
            Assert.That(UiFormField.ShouldRestrictHorizontalExpand(FormFieldRole.FluidControl), Is.False);
            Assert.That(validNineSlice.IsValid, Is.True);
            Assert.That(validNineSlice.MinControlSize, Is.EqualTo(new Vector2(24f, 20f)));
            Assert.That(recessedButton.IsValid, Is.False);
            Assert.That(filledFocus.IsValid, Is.False);
            Assert.That(invalidMargins.IsValid, Is.False);
        });
    }

    /// <summary>验证单条订阅清理抛异常时其余订阅仍会被完整释放，不会因中途异常造成后续事件句柄泄漏。</summary>
    [Test]
    public void UiSubscriptionScope_ShouldCleanupRemainingHandlesWhenOneThrows()
    {
        var secondDisposed = 0;
        var scope = new UiSubscriptionScope();
        scope.AddAction(() => secondDisposed++);
        scope.AddAction(() => throw new InvalidOperationException("boom"));

        Assert.Throws<InvalidOperationException>(() => scope.Dispose());
        Assert.That(secondDisposed, Is.EqualTo(1));
    }

    /// <summary>验证 <c>BeforeCancel</c> 钩子在返回 <see langword="false" /> 前新压入模态时，不会误删新栈顶或误释原暂停令牌。</summary>
    [Test]
    public void UiModalStackCoordinator_ShouldNotRemoveWrongModalWhenBeforeCancelPushesNewModal()
    {
        var pauseManager = new PauseStackManager();
        using var coordinator = new UiModalStackCoordinator(pauseManager, allowStacking: true);
        var dismissed = new List<string>();

        coordinator.Push(new UiModalEntry(
            "settings",
            () => dismissed.Add("settings"),
            DismissOnCancel: true,
            BeforeCancel: () =>
            {
                coordinator.Push(new UiModalEntry(
                    "unsaved_confirm",
                    () => dismissed.Add("unsaved_confirm"),
                    PauseGroup: PauseGroup.Gameplay));
                return false;
            },
            PauseGroup: PauseGroup.Gameplay));

        Assert.That(coordinator.HandleCancel(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(coordinator.TopModalId, Is.EqualTo("unsaved_confirm"));
            Assert.That(coordinator.Count, Is.EqualTo(2));
            Assert.That(dismissed, Is.Empty);
            Assert.That(pauseManager.IsPaused(PauseGroup.Gameplay), Is.True);
        });
    }

    /// <summary>验证按引用移除模态条目不会误删同名新条目，且订阅作用域在工厂异常或重入释放时自动回滚。</summary>
    [Test]
    public void RemoveByEntryAndRebindRollback_ShouldPreserveOwnershipAndConsistency()
    {
        var pauseManager = new PauseStackManager();
        using var coordinator = new UiModalStackCoordinator(pauseManager, allowStacking: true);
        var entryA = new UiModalEntry("dialog", static () => { }, PauseGroup: PauseGroup.Gameplay);
        var entryB = new UiModalEntry("dialog", static () => { }, PauseGroup: PauseGroup.Gameplay);

        Assert.That(coordinator.Push(entryA), Is.True);
        Assert.That(coordinator.Remove(entryB), Is.False);
        Assert.That(coordinator.Remove(entryA), Is.True);
        Assert.That(coordinator.Push(entryB), Is.True);
        Assert.That(coordinator.Remove(entryA), Is.False);
        Assert.That(coordinator.IsOpen("dialog"), Is.True);

        var disposedOnRollback = 0;
        var shouldFail = false;
        using var scope = new UiSubscriptionScope();
        Assert.Throws<InvalidOperationException>(() =>
            scope.AddRebindable(static () => throw new InvalidOperationException("init failed")));
        Assert.That(scope.RebindableCount, Is.EqualTo(0));

        scope.AddRebindable(() => new TestDisposable(() => disposedOnRollback++));
        scope.AddRebindable(() => shouldFail
            ? throw new InvalidOperationException("rebind failed")
            : new TestDisposable(static () => { }));
        scope.DetachActive();
        shouldFail = true;
        Assert.Throws<InvalidOperationException>(() => scope.Rebind());
        Assert.Multiple(() =>
        {
            Assert.That(scope.IsActive, Is.False);
            Assert.That(disposedOnRollback, Is.EqualTo(2));
        });

        shouldFail = false;
        scope.Rebind();
        Assert.That(scope.IsActive, Is.True);
    }

    /// <summary>验证首次订阅回调在同步派发初值时触发 <see cref="UiSubscriptionScope.DetachActive" /> 后仍保留工厂并在重绑时恢复。</summary>
    [Test]
    public void UiSubscriptionScope_ShouldPreserveFactoryWhenInitialCallbackDetachesScope()
    {
        var reentrantCalls = 0;
        var reentrantDisposes = 0;
        using var retainedScope = new UiSubscriptionScope();
        retainedScope.AddRebindable(() =>
        {
            reentrantCalls++;
            if (reentrantCalls == 1)
            {
                retainedScope.DetachActive();
            }

            return new TestDisposable(() => reentrantDisposes++);
        });

        Assert.Multiple(() =>
        {
            Assert.That(retainedScope.IsActive, Is.False);
            Assert.That(retainedScope.RebindableCount, Is.EqualTo(1));
            Assert.That(reentrantDisposes, Is.EqualTo(1));
        });

        retainedScope.Rebind();
        Assert.Multiple(() =>
        {
            Assert.That(retainedScope.IsActive, Is.True);
            Assert.That(reentrantCalls, Is.EqualTo(2));
            Assert.That(reentrantDisposes, Is.EqualTo(1));
        });
    }

    private sealed class TestDisposable(Action onDispose) : IDisposable
    {
        public void Dispose() => onDispose();
    }
}
