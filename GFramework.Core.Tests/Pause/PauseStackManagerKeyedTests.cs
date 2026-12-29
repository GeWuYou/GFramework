// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;

namespace GFramework.Core.Tests.Pause;

/// <summary>
///     验证 <see cref="PauseStackManager" /> 的幂等按键暂停契约（<see cref="IPauseStackManager.Acquire" /> 与
///     <see cref="IPauseStackManager.Release" />）及其与令牌 API、分组清理和销毁的协同行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class PauseStackManagerKeyedTests
{
    private PauseStackManager _manager = null!;

    /// <summary>初始化测试用暂停栈管理器。</summary>
    [SetUp]
    public void SetUp()
    {
        _manager = new PauseStackManager();
    }

    /// <summary>销毁测试用暂停栈管理器。</summary>
    [TearDown]
    public async Task TearDown()
    {
        await _manager.DestroyAsync().ConfigureAwait(false);
    }

    /// <summary>验证同一键重复 Acquire 保持幂等且不重复叠加暂停深度，Release 后可再次 Acquire。</summary>
    [Test]
    public void AcquireAndRelease_Should_BeIdempotentPerKey()
    {
        var notifications = new List<(PauseGroup Group, bool IsPaused)>();
        _manager.OnPauseStateChanged += (_, e) => notifications.Add((e.Group, e.IsPaused));

        var first = _manager.Acquire("modal_inventory", PauseGroup.Gameplay);
        var duplicate = _manager.Acquire("modal_inventory", PauseGroup.Gameplay);
        var released = _manager.Release("modal_inventory");
        var duplicateRelease = _manager.Release("modal_inventory");
        var reacquired = _manager.Acquire("modal_inventory", PauseGroup.Gameplay);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.True);
            Assert.That(duplicate, Is.False);
            Assert.That(released, Is.True);
            Assert.That(duplicateRelease, Is.False);
            Assert.That(reacquired, Is.True);
            Assert.That(_manager.IsPaused(PauseGroup.Gameplay), Is.True);
            Assert.That(_manager.GetPauseDepth(PauseGroup.Gameplay), Is.EqualTo(1));
            Assert.That(
                notifications,
                Is.EqualTo(((PauseGroup, bool)[])[(PauseGroup.Gameplay, true), (PauseGroup.Gameplay, false), (PauseGroup.Gameplay, true)]));
        });
    }

    /// <summary>验证按键暂停与令牌暂停在同一分组内安全共存，需全部释放后才恢复。</summary>
    [Test]
    public void Acquire_Should_CoexistWithTokenPushAndClearGroup()
    {
        var token = _manager.Push("cutscene", PauseGroup.Global);
        Assert.That(_manager.Acquire("pause_menu", PauseGroup.Global), Is.True);
        Assert.That(_manager.GetPauseDepth(PauseGroup.Global), Is.EqualTo(2));

        Assert.That(_manager.Release("pause_menu"), Is.True);
        Assert.That(_manager.IsPaused(PauseGroup.Global), Is.True);

        Assert.That(_manager.Pop(token), Is.True);
        Assert.That(_manager.IsPaused(PauseGroup.Global), Is.False);

        // ClearGroup 清理后，同一键可立即重新 Acquire 且不会残留失效索引。
        Assert.That(_manager.Acquire("pause_menu", PauseGroup.Global), Is.True);
        _manager.ClearGroup(PauseGroup.Global);
        Assert.Multiple(() =>
        {
            Assert.That(_manager.IsPaused(PauseGroup.Global), Is.False);
            Assert.That(_manager.Release("pause_menu"), Is.False);
            Assert.That(_manager.Acquire("pause_menu", PauseGroup.Global), Is.True);
        });
    }

    /// <summary>验证空或空白键在 Acquire 时抛异常、在 Release 时安全返回 false。</summary>
    [Test]
    public void AcquireAndRelease_WithBlankKey_Should_ValidateAndIgnoreSafely()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => _manager.Acquire(string.Empty));
            Assert.Throws<ArgumentException>(() => _manager.Acquire("   "));
            Assert.That(_manager.Release(string.Empty), Is.False);
            Assert.That(_manager.Release("   "), Is.False);
            Assert.That(_manager.Release("missing"), Is.False);
        });
    }
}
