// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Camera;
using Godot;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Camera;

/// <summary>
///     验证 <see cref="GodotTopDownCamera2D" /> 与 <see cref="GodotTopDownCameraOptions" /> 新增的平滑指数缩放、
///     帧时间夹取、失焦/松键粘滞拖拽清理及文本聚焦/GUI 悬停/外部闸门平移抑制纯托管逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotTopDownCameraV2Tests
{
    /// <summary>验证 ClampDeltaSeconds 限制长卡顿帧增量并安全处理非正或非有限值。</summary>
    [Test]
    public void ClampDeltaSeconds_Should_BoundHitchDeltasAndRejectInvalidInputs()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotTopDownCamera2D.ClampDeltaSeconds(0.016, 0.05f), Is.EqualTo(0.016f).Within(1e-5f));
            Assert.That(GodotTopDownCamera2D.ClampDeltaSeconds(1.25, 0.05f), Is.EqualTo(0.05f).Within(1e-5f));
            Assert.That(GodotTopDownCamera2D.ClampDeltaSeconds(-0.1, 0.05f), Is.Zero);
            Assert.That(GodotTopDownCamera2D.ClampDeltaSeconds(double.NaN, 0.05f), Is.Zero);
            Assert.That(GodotTopDownCamera2D.ClampDeltaSeconds(double.PositiveInfinity, 0.05f), Is.Zero);
            Assert.That(GodotTopDownCamera2D.ClampDeltaSeconds(0.25, 0f), Is.EqualTo(0.25f).Within(1e-5f));
        });
    }

    /// <summary>验证 StepExponentialZoom 满足帧率无关指数逼近、吸附收敛与即时缩放退化。</summary>
    [Test]
    public void StepExponentialZoom_Should_BeFrameRateIndependentAndSnapToTarget()
    {
        var singleStep = GodotTopDownCamera2D.StepExponentialZoom(1.0f, 2.0f, speed: 10f, deltaSeconds: 0.10f, snapThreshold: 0f);
        var stepped = 1.0f;
        for (var i = 0; i < 10; i++)
        {
            stepped = GodotTopDownCamera2D.StepExponentialZoom(stepped, 2.0f, speed: 10f, deltaSeconds: 0.01f, snapThreshold: 0f);
        }

        var snapped = GodotTopDownCamera2D.StepExponentialZoom(1.9997f, 2.0f, speed: 10f, deltaSeconds: 0.016f, snapThreshold: 0.0005f);
        var instant = GodotTopDownCamera2D.StepExponentialZoom(1.0f, 1.8f, speed: 0f, deltaSeconds: 0.016f);
        var zeroDt = GodotTopDownCamera2D.StepExponentialZoom(1.0f, 1.8f, speed: 14f, deltaSeconds: 0f);

        Assert.Multiple(() =>
        {
            Assert.That(singleStep, Is.EqualTo(stepped).Within(1e-4f));
            Assert.That(singleStep, Is.GreaterThan(1.0f).And.LessThan(2.0f));
            Assert.That(snapped, Is.EqualTo(2.0f));
            Assert.That(instant, Is.EqualTo(1.8f));
            Assert.That(zeroDt, Is.EqualTo(1.0f));
        });
    }

    /// <summary>验证 ResolveStickyDragState 在窗口失焦或物理鼠标按键已抬起时清除粘滞拖拽。</summary>
    [Test]
    public void ResolveStickyDragState_Should_ClearOnFocusLossOrReleasedButtons()
    {
        var focusLost = GodotTopDownCamera2D.ResolveStickyDragState(
            middleDragging: true,
            rightPending: true,
            rightDragging: true,
            isMiddlePressed: true,
            isRightPressed: true,
            hasWindowFocus: false);
        var buttonsReleased = GodotTopDownCamera2D.ResolveStickyDragState(
            middleDragging: true,
            rightPending: true,
            rightDragging: true,
            isMiddlePressed: false,
            isRightPressed: false,
            hasWindowFocus: true);
        var activeRightDrag = GodotTopDownCamera2D.ResolveStickyDragState(
            middleDragging: true,
            rightPending: true,
            rightDragging: true,
            isMiddlePressed: false,
            isRightPressed: true,
            hasWindowFocus: true);

        Assert.Multiple(() =>
        {
            Assert.That(focusLost, Is.EqualTo((false, false, false)));
            Assert.That(buttonsReleased, Is.EqualTo((false, false, false)));
            Assert.That(activeRightDrag, Is.EqualTo((false, true, true)));
        });
    }

    /// <summary>验证键盘平移与边缘滚动抑制规则覆盖文本聚焦、GUI 悬停、外部抑制闸门与默认选项。</summary>
    [Test]
    public void PanSuppressionRules_Should_HonorTextFocusGuiHoverAndExternalGate()
    {
        var defaults = new GodotTopDownCameraOptions();

        Assert.Multiple(() =>
        {
            Assert.That(defaults.SmoothZoomEnabled, Is.True);
            Assert.That(defaults.SmoothZoomSpeed, Is.GreaterThan(0f));
            Assert.That(defaults.MaxDeltaSeconds, Is.EqualTo(0.05f));
            Assert.That(defaults.SuppressPanWhenTextInputFocused, Is.True);
            Assert.That(defaults.SuppressEdgePanOverGui, Is.True);
            Assert.That((object?)defaults.PanSuppressPredicate, Is.Null);

            Assert.That(GodotTopDownCamera2D.ShouldSuppressKeyboardPan(isInputBlocked: false, isTextInputFocused: true, suppressWhenTextFocused: true, externalGateSuppressed: false), Is.True);
            Assert.That(GodotTopDownCamera2D.ShouldSuppressKeyboardPan(isInputBlocked: false, isTextInputFocused: true, suppressWhenTextFocused: false, externalGateSuppressed: false), Is.False);
            Assert.That(GodotTopDownCamera2D.ShouldSuppressKeyboardPan(isInputBlocked: false, isTextInputFocused: false, suppressWhenTextFocused: true, externalGateSuppressed: true), Is.True);
            Assert.That(GodotTopDownCamera2D.ShouldSuppressKeyboardPan(isInputBlocked: false, isTextInputFocused: false, suppressWhenTextFocused: true, externalGateSuppressed: false), Is.False);

            Assert.That(GodotTopDownCamera2D.ShouldSuppressEdgePan(isInputBlocked: false, edgePanEnabled: true, edgePanSuppressed: false, isHoveringBlockingGui: true, suppressOverGui: true, externalGateSuppressed: false), Is.True);
            Assert.That(GodotTopDownCamera2D.ShouldSuppressEdgePan(isInputBlocked: false, edgePanEnabled: true, edgePanSuppressed: false, isHoveringBlockingGui: true, suppressOverGui: false, externalGateSuppressed: false), Is.False);
            Assert.That(GodotTopDownCamera2D.ShouldSuppressEdgePan(isInputBlocked: false, edgePanEnabled: true, edgePanSuppressed: false, isHoveringBlockingGui: false, suppressOverGui: true, externalGateSuppressed: true), Is.True);
            Assert.That(GodotTopDownCamera2D.ShouldSuppressEdgePan(isInputBlocked: false, edgePanEnabled: true, edgePanSuppressed: false, isHoveringBlockingGui: false, suppressOverGui: true, externalGateSuppressed: false), Is.False);
        });
    }

    /// <summary>
    ///     验证当相机输入被阻塞或外部抑制闸门（如模态弹窗）激活时，排队中的平滑滚轮缩放立即冻结并将目标缩放吸附回当前值，
    ///     避免弹窗后镜头继续变化或关闭弹窗后继续补缩放。
    /// </summary>
    [Test]
    public void ResolveSmoothZoomFrame_Should_FreezeAndSnapQueuedZoomWhenBlockedOrExternallySuppressed()
    {
        var blocked = GodotTopDownCamera2D.ResolveSmoothZoomFrame(
            currentZoom: 1.25f,
            targetZoom: 2.0f,
            useCursorAnchor: true,
            isInputBlocked: true,
            externalGateSuppressed: false,
            minZoom: 0.5f,
            maxZoom: 3.0f,
            smoothZoomSpeed: 12f,
            deltaSeconds: 0.016f);

        var externallySuppressed = GodotTopDownCamera2D.ResolveSmoothZoomFrame(
            currentZoom: 1.25f,
            targetZoom: 2.0f,
            useCursorAnchor: true,
            isInputBlocked: false,
            externalGateSuppressed: true,
            minZoom: 0.5f,
            maxZoom: 3.0f,
            smoothZoomSpeed: 12f,
            deltaSeconds: 0.016f);

        var (nextZoom, nextTargetZoom, keepCursorAnchor) = GodotTopDownCamera2D.ResolveSmoothZoomFrame(
            currentZoom: 1.25f,
            targetZoom: 2.0f,
            useCursorAnchor: true,
            isInputBlocked: false,
            externalGateSuppressed: false,
            minZoom: 0.5f,
            maxZoom: 3.0f,
            smoothZoomSpeed: 12f,
            deltaSeconds: 0.016f);

        Assert.Multiple(() =>
        {
            Assert.That(GodotTopDownCamera2D.ShouldSuppressSmoothZoom(isInputBlocked: true, externalGateSuppressed: false), Is.True);
            Assert.That(GodotTopDownCamera2D.ShouldSuppressSmoothZoom(isInputBlocked: false, externalGateSuppressed: true), Is.True);
            Assert.That(GodotTopDownCamera2D.ShouldSuppressSmoothZoom(isInputBlocked: false, externalGateSuppressed: false), Is.False);

            Assert.That(blocked, Is.EqualTo((1.25f, 1.25f, false)));
            Assert.That(externallySuppressed, Is.EqualTo((1.25f, 1.25f, false)));
            Assert.That(nextZoom, Is.GreaterThan(1.25f).And.LessThan(2.0f));
            Assert.That(nextTargetZoom, Is.EqualTo(2.0f));
            Assert.That(keepCursorAnchor, Is.True);
        });
    }

    /// <summary>
    ///     验证脚本运镜/缩放补间（<c>SmoothMoveAndZoom</c>）运行期间，即使输入阻塞或外部抑制闸门激活，
    ///     也保留脚本目标缩放而不以中间帧缩放覆盖，避免解除阻塞后镜头回弹。
    /// </summary>
    [Test]
    public void ResolveSmoothZoomFrame_Should_PreserveScriptedTargetZoomWhileSmoothPanTweenIsActive()
    {
        var blockedDuringTween = GodotTopDownCamera2D.ResolveSmoothZoomFrame(
            currentZoom: 1.25f,
            targetZoom: 2.0f,
            useCursorAnchor: true,
            isInputBlocked: true,
            externalGateSuppressed: false,
            minZoom: 0.5f,
            maxZoom: 3.0f,
            smoothZoomSpeed: 12f,
            deltaSeconds: 0.016f,
            hasActiveSmoothPanTween: true);

        var externallySuppressedDuringTween = GodotTopDownCamera2D.ResolveSmoothZoomFrame(
            currentZoom: 1.4f,
            targetZoom: 2.0f,
            useCursorAnchor: false,
            isInputBlocked: false,
            externalGateSuppressed: true,
            minZoom: 0.5f,
            maxZoom: 3.0f,
            smoothZoomSpeed: 12f,
            deltaSeconds: 0.016f,
            hasActiveSmoothPanTween: true);

        Assert.Multiple(() =>
        {
            Assert.That(blockedDuringTween, Is.EqualTo((1.25f, 2.0f, false)));
            Assert.That(externallySuppressedDuringTween, Is.EqualTo((1.4f, 2.0f, false)));
        });
    }

    /// <summary>
    ///     验证已发起拖拽的鼠标移动在 <c>_Input</c> 阶段持续路由（跨越 HUD 控件不卡顿），
    ///     空闲态或被输入阻塞/外部抑制时则不拦截。
    /// </summary>
    [Test]
    public void ShouldHandleActiveDragMotionInInput_Should_RouteOnlyActiveUnblockedDrags()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                GodotTopDownCamera2D.ShouldHandleActiveDragMotionInInput(
                    isInputBlocked: false,
                    externalSuppressed: false,
                    middleDragging: false,
                    rightPending: false,
                    rightDragging: false),
                Is.False);
            Assert.That(
                GodotTopDownCamera2D.ShouldHandleActiveDragMotionInInput(
                    isInputBlocked: false,
                    externalSuppressed: false,
                    middleDragging: true,
                    rightPending: false,
                    rightDragging: false),
                Is.True);
            Assert.That(
                GodotTopDownCamera2D.ShouldHandleActiveDragMotionInInput(
                    isInputBlocked: false,
                    externalSuppressed: false,
                    middleDragging: false,
                    rightPending: true,
                    rightDragging: false),
                Is.True);
            Assert.That(
                GodotTopDownCamera2D.ShouldHandleActiveDragMotionInInput(
                    isInputBlocked: false,
                    externalSuppressed: false,
                    middleDragging: false,
                    rightPending: false,
                    rightDragging: true),
                Is.True);
            Assert.That(
                GodotTopDownCamera2D.ShouldHandleActiveDragMotionInInput(
                    isInputBlocked: true,
                    externalSuppressed: false,
                    middleDragging: true,
                    rightPending: false,
                    rightDragging: false),
                Is.False);
            Assert.That(
                GodotTopDownCamera2D.ShouldHandleActiveDragMotionInInput(
                    isInputBlocked: false,
                    externalSuppressed: true,
                    middleDragging: true,
                    rightPending: false,
                    rightDragging: false),
                Is.False);
        });
    }

    /// <summary>
    ///     验证右键越过拖拽阈值的首帧保留完整屏幕位移增量而不丢帧，后续帧按增量平滑推进且中键拖拽立即生效。
    /// </summary>
    [Test]
    public void ResolveDragMotionStep_Should_PreserveThresholdCrossingDeltaAndAdvanceIncrementalPan()
    {
        var downPos = new Vector2(200f, 150f);

        var (belowRightDragging, belowDelta, belowLast, belowDidPan) = GodotTopDownCamera2D.ResolveDragMotionStep(
            middleDragging: false,
            rightPending: true,
            rightDragging: false,
            rightDownScreen: downPos,
            lastMouseScreen: downPos,
            currentMouseScreen: new Vector2(203f, 150f),
            rightDragThresholdPx: 6f);

        var (crossedRightDragging, crossedDelta, crossedLast, crossedDidPan) = GodotTopDownCamera2D.ResolveDragMotionStep(
            middleDragging: false,
            rightPending: true,
            rightDragging: false,
            rightDownScreen: downPos,
            lastMouseScreen: belowLast,
            currentMouseScreen: new Vector2(210f, 146f),
            rightDragThresholdPx: 6f);

        var (_, nextDelta, _, nextDidPan) = GodotTopDownCamera2D.ResolveDragMotionStep(
            middleDragging: false,
            rightPending: true,
            rightDragging: crossedRightDragging,
            rightDownScreen: downPos,
            lastMouseScreen: crossedLast,
            currentMouseScreen: new Vector2(225f, 140f),
            rightDragThresholdPx: 6f);

        var (_, middleDelta, _, middleDidPan) = GodotTopDownCamera2D.ResolveDragMotionStep(
            middleDragging: true,
            rightPending: false,
            rightDragging: false,
            rightDownScreen: Vector2.Zero,
            lastMouseScreen: new Vector2(100f, 100f),
            currentMouseScreen: new Vector2(118f, 92f),
            rightDragThresholdPx: 6f);

        Assert.Multiple(() =>
        {
            Assert.That(belowRightDragging, Is.False);
            Assert.That(belowDidPan, Is.False);
            Assert.That(belowDelta, Is.EqualTo(Vector2.Zero));
            Assert.That(belowLast, Is.EqualTo(downPos));

            Assert.That(crossedRightDragging, Is.True);
            Assert.That(crossedDidPan, Is.True);
            Assert.That(crossedDelta, Is.EqualTo(new Vector2(10f, -4f)));
            Assert.That(crossedLast, Is.EqualTo(new Vector2(210f, 146f)));

            Assert.That(nextDidPan, Is.True);
            Assert.That(nextDelta, Is.EqualTo(new Vector2(15f, -6f)));
            Assert.That(middleDidPan, Is.True);
            Assert.That(middleDelta, Is.EqualTo(new Vector2(18f, -8f)));
        });
    }

    /// <summary>
    ///     验证键盘平移失步自愈：仅对已确认由键盘触发且仅含可核对键盘绑定的动作执行物理/逻辑/标签键自愈，
    ///     完整保留虚拟按钮或脚本触发的合成动作以及非纯键盘绑定，并在窗口失焦时安全拒绝。
    /// </summary>
    [Test]
    public void PanActionReconciliation_Should_SelfHealKeyboardLatchWhilePreservingSyntheticInputs()
    {
        Assert.Multiple(() =>
        {
            Assert.That(
                GodotTopDownCamera2D.ResolvePanActionPressed(
                    actionPressed: true,
                    hasWindowFocus: true,
                    wasTriggeredByKeyboard: true,
                    hasKeyBindingsOnly: true,
                    hasHeldBoundKey: true),
                Is.True);
            Assert.That(
                GodotTopDownCamera2D.ResolvePanActionPressed(
                    actionPressed: true,
                    hasWindowFocus: true,
                    wasTriggeredByKeyboard: true,
                    hasKeyBindingsOnly: true,
                    hasHeldBoundKey: false),
                Is.False);
            Assert.That(
                GodotTopDownCamera2D.ResolvePanActionPressed(
                    actionPressed: true,
                    hasWindowFocus: true,
                    wasTriggeredByKeyboard: false,
                    hasKeyBindingsOnly: true,
                    hasHeldBoundKey: false),
                Is.True);
            Assert.That(
                GodotTopDownCamera2D.ResolvePanActionPressed(
                    actionPressed: true,
                    hasWindowFocus: false,
                    wasTriggeredByKeyboard: false,
                    hasKeyBindingsOnly: true,
                    hasHeldBoundKey: true),
                Is.False);
            Assert.That(
                GodotTopDownCamera2D.ResolvePanActionPressed(
                    actionPressed: true,
                    hasWindowFocus: true,
                    wasTriggeredByKeyboard: true,
                    hasKeyBindingsOnly: false,
                    hasHeldBoundKey: false),
                Is.True);
            Assert.That(
                GodotTopDownCamera2D.ResolvePanActionPressed(
                    actionPressed: false,
                    hasWindowFocus: true,
                    wasTriggeredByKeyboard: true,
                    hasKeyBindingsOnly: true,
                    hasHeldBoundKey: true),
                Is.False);
        });
    }

    /// <summary>
    ///     验证右键拖拽事件身份消费判定、右键待触发抑制边缘滚动、非限窗窗口矩形包含校验及滚轮 GUI 父链阻断过滤规则。
    /// </summary>
    [Test]
    public void DragReleaseWindowBoundsAndWheelGuiChain_Should_EnforceGuards()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotTopDownCamera2D.ShouldConsumeRightDragRelease(wasRightDragging: false, matchesConsumedReleaseEvent: true), Is.True);
            Assert.That(GodotTopDownCamera2D.ShouldConsumeRightDragRelease(wasRightDragging: false, matchesConsumedReleaseEvent: false), Is.False);
            Assert.That(GodotTopDownCamera2D.ShouldConsumeRightDragRelease(wasRightDragging: true, matchesConsumedReleaseEvent: false), Is.True);

            Assert.That(GodotTopDownCamera2D.IsActiveDragSuppressingEdgePan(middleDragging: false, rightPending: true, rightDragging: false), Is.True);
            Assert.That(GodotTopDownCamera2D.IsActiveDragSuppressingEdgePan(middleDragging: false, rightPending: false, rightDragging: false), Is.False);

            Assert.That(GodotTopDownCamera2D.IsScreenPointInsideWindowRect(new Vector2I(100, 100), new Vector2I(0, 0), new Vector2I(1920, 1080)), Is.True);
            Assert.That(GodotTopDownCamera2D.IsScreenPointInsideWindowRect(new Vector2I(1920, 500), new Vector2I(0, 0), new Vector2I(1920, 1080)), Is.False);
            Assert.That(GodotTopDownCamera2D.IsScreenPointInsideWindowRect(new Vector2I(-1, 500), new Vector2I(0, 0), new Vector2I(1920, 1080)), Is.False);
            Assert.That(GodotTopDownCamera2D.IsScreenPointInsideWindowRect(new Vector2I(100, 100), new Vector2I(0, 0), new Vector2I(0, 1080)), Is.False);

            Assert.That(GodotTopDownCamera2D.ShouldBlockWheelForHoveredGuiChain([Control.MouseFilterEnum.Stop]), Is.True);
            Assert.That(GodotTopDownCamera2D.ShouldBlockWheelForHoveredGuiChain([Control.MouseFilterEnum.Pass, Control.MouseFilterEnum.Stop]), Is.True);
            Assert.That(GodotTopDownCamera2D.ShouldBlockWheelForHoveredGuiChain([Control.MouseFilterEnum.Pass, Control.MouseFilterEnum.Ignore, Control.MouseFilterEnum.Stop]), Is.True);
            Assert.That(GodotTopDownCamera2D.ShouldBlockWheelForHoveredGuiChain([Control.MouseFilterEnum.Pass, Control.MouseFilterEnum.Pass, Control.MouseFilterEnum.Ignore]), Is.False);
            Assert.That(GodotTopDownCamera2D.ShouldBlockWheelForHoveredGuiChain([]), Is.False);
        });
    }
}
