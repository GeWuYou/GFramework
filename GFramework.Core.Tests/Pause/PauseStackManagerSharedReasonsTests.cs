// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;

namespace GFramework.Core.Tests.Pause;

/// <summary>
///     验证 <see cref="PauseStackManager" /> 的 O(1) 原因存在性索引（<see cref="IPauseStackManager.HasReason" />、
///     <see cref="IPauseStackManager.HasReasonInAnyGroup" />）、引用计数共享暂停原因（<see cref="IPauseStackManager.PushShared" />、
///     <see cref="IPauseStackManager.PopShared" />、<see cref="IPauseStackManager.AcquireSharedScope" />）
///     以及 <see cref="IPauseStackManager" /> 默认接口实现的向后兼容性。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class PauseStackManagerSharedReasonsTests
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

    /// <summary>验证 <c>HasReason</c> 与 <c>HasReasonInAnyGroup</c> 在推入、重复原因、弹出、按键释放及清理操作后保持精确同步。</summary>
    [Test]
    public void HasReason_Should_TrackPushPopAcquireClearAtomically()
    {
        var token1 = _manager.Push("cutscene", PauseGroup.Gameplay);
        var token2 = _manager.Push("cutscene", PauseGroup.Gameplay);
        _ = _manager.Acquire("menu_overlay", PauseGroup.Global);

        Assert.Multiple(() =>
        {
            Assert.That(_manager.HasReason("menu_overlay"), Is.True);
            Assert.That(_manager.HasReason("cutscene", PauseGroup.Gameplay), Is.True);
            Assert.That(_manager.HasReason("cutscene", PauseGroup.Global), Is.False);
            Assert.That(_manager.HasReasonInAnyGroup("cutscene"), Is.True);
            Assert.That(_manager.HasReason("missing"), Is.False);
            Assert.That(_manager.HasReason(string.Empty), Is.False);
        });

        // 仅弹出两条相同原因中的一条，HasReason 必须仍返回 true。
        Assert.That(_manager.Pop(token1), Is.True);
        Assert.That(_manager.HasReason("cutscene", PauseGroup.Gameplay), Is.True);

        // 弹出最后一条后，HasReason 与 HasReasonInAnyGroup 同步变为 false。
        Assert.That(_manager.Pop(token2), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(_manager.HasReason("cutscene", PauseGroup.Gameplay), Is.False);
            Assert.That(_manager.HasReasonInAnyGroup("cutscene"), Is.False);
        });

        Assert.That(_manager.Release("menu_overlay"), Is.True);
        Assert.That(_manager.HasReason("menu_overlay"), Is.False);

        // ClearGroup 仅清理目标分组的索引，不影响其他分组。
        _ = _manager.Push("shared_label", PauseGroup.Gameplay);
        _ = _manager.Push("shared_label", PauseGroup.Audio);
        _manager.ClearGroup(PauseGroup.Gameplay);
        Assert.Multiple(() =>
        {
            Assert.That(_manager.HasReason("shared_label", PauseGroup.Gameplay), Is.False);
            Assert.That(_manager.HasReason("shared_label", PauseGroup.Audio), Is.True);
            Assert.That(_manager.HasReasonInAnyGroup("shared_label"), Is.True);
        });

        _manager.ClearAll();
        Assert.Multiple(() =>
        {
            Assert.That(_manager.HasReason("shared_label", PauseGroup.Audio), Is.False);
            Assert.That(_manager.HasReasonInAnyGroup("shared_label"), Is.False);
        });
    }

    /// <summary>验证共享暂停原因采用引用计数语义：多次推入仅占单个栈项且在最后一次配对释放归零时才恢复。</summary>
    [Test]
    public void PushSharedAndPopShared_Should_RefCountWithoutDuplicatingEntries()
    {
        var notifications = new List<(PauseGroup Group, bool IsPaused)>();
        _manager.OnPauseStateChanged += (_, e) => notifications.Add((e.Group, e.IsPaused));

        var count1 = _manager.PushShared("modal", PauseGroup.Gameplay);
        var count2 = _manager.PushShared("modal", PauseGroup.Gameplay);
        var count3 = _manager.PushShared("modal", PauseGroup.Gameplay);

        Assert.Multiple(() =>
        {
            Assert.That(count1, Is.EqualTo(1));
            Assert.That(count2, Is.EqualTo(2));
            Assert.That(count3, Is.EqualTo(3));
            Assert.That(_manager.GetSharedReasonCount("modal", PauseGroup.Gameplay), Is.EqualTo(3));
            Assert.That(_manager.GetPauseDepth(PauseGroup.Gameplay), Is.EqualTo(1));
            Assert.That(_manager.HasReason("modal", PauseGroup.Gameplay), Is.True);
            Assert.That(notifications, Is.EqualTo(((PauseGroup, bool)[])[(PauseGroup.Gameplay, true)]));
        });

        Assert.That(_manager.PopShared("modal", PauseGroup.Gameplay), Is.True);
        Assert.That(_manager.PopShared("modal", PauseGroup.Gameplay), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(_manager.IsPaused(PauseGroup.Gameplay), Is.True);
            Assert.That(_manager.GetSharedReasonCount("modal", PauseGroup.Gameplay), Is.EqualTo(1));
            Assert.That(_manager.HasReason("modal", PauseGroup.Gameplay), Is.True);
        });

        Assert.That(_manager.PopShared("modal", PauseGroup.Gameplay), Is.True);
        Assert.That(_manager.PopShared("modal", PauseGroup.Gameplay), Is.False);
        Assert.Multiple(() =>
        {
            Assert.That(_manager.IsPaused(PauseGroup.Gameplay), Is.False);
            Assert.That(_manager.GetSharedReasonCount("modal", PauseGroup.Gameplay), Is.Zero);
            Assert.That(_manager.HasReason("modal", PauseGroup.Gameplay), Is.False);
            Assert.That(
                notifications,
                Is.EqualTo(((PauseGroup, bool)[])[(PauseGroup.Gameplay, true), (PauseGroup.Gameplay, false)]));
        });
    }

    /// <summary>验证同一共享原因在不同分组独立计数，且与令牌 <c>Push/Pop</c> 及 <c>ClearGroup</c> 无缝共存。</summary>
    [Test]
    public void SharedReasons_Should_IsolateGroupsAndCoexistWithTokenPushAndClearGroup()
    {
        var token = _manager.Push("loading", PauseGroup.Gameplay);
        _ = _manager.PushShared("loading", PauseGroup.Gameplay);
        _ = _manager.PushShared("loading", PauseGroup.Audio);

        Assert.Multiple(() =>
        {
            Assert.That(_manager.GetPauseDepth(PauseGroup.Gameplay), Is.EqualTo(2));
            Assert.That(_manager.GetSharedReasonCount("loading", PauseGroup.Gameplay), Is.EqualTo(1));
            Assert.That(_manager.GetSharedReasonCount("loading", PauseGroup.Audio), Is.EqualTo(1));
        });

        // 释放 Gameplay 的共享引用后，令牌暂停依然保持 Gameplay 暂停且不影响 Audio。
        Assert.That(_manager.PopShared("loading", PauseGroup.Gameplay), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(_manager.IsPaused(PauseGroup.Gameplay), Is.True);
            Assert.That(_manager.HasReason("loading", PauseGroup.Gameplay), Is.True);
            Assert.That(_manager.GetSharedReasonCount("loading", PauseGroup.Audio), Is.EqualTo(1));
        });

        Assert.That(_manager.Pop(token), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(_manager.IsPaused(PauseGroup.Gameplay), Is.False);
            Assert.That(_manager.HasReason("loading", PauseGroup.Gameplay), Is.False);
            Assert.That(_manager.IsPaused(PauseGroup.Audio), Is.True);
        });

        // ClearGroup 清理 Audio 后，同一共享原因再次 PushShared 应重新从 1 开始计数。
        _manager.ClearGroup(PauseGroup.Audio);
        Assert.Multiple(() =>
        {
            Assert.That(_manager.GetSharedReasonCount("loading", PauseGroup.Audio), Is.Zero);
            Assert.That(_manager.PopShared("loading", PauseGroup.Audio), Is.False);
            Assert.That(_manager.PushShared("loading", PauseGroup.Audio), Is.EqualTo(1));
        });
    }

    /// <summary>验证 <see cref="IPauseStackManager.AcquireSharedScope" /> 支持嵌套作用域、幂等释放及销毁后安全退出。</summary>
    [Test]
    public async Task AcquireSharedScope_Should_ManageRefCountIdempotentlyAndSurviveManagerDestroy()
    {
        var scope1 = _manager.AcquireSharedScope("dialog", PauseGroup.Global);
        var scope2 = _manager.AcquireSharedScope("dialog", PauseGroup.Global);

        Assert.That(_manager.GetSharedReasonCount("dialog"), Is.EqualTo(2));

        // 重复释放 scope1 只能递减一次引用计数。
        scope1.Dispose();
        scope1.Dispose();
        Assert.Multiple(() =>
        {
            Assert.That(_manager.GetSharedReasonCount("dialog"), Is.EqualTo(1));
            Assert.That(_manager.IsPaused(), Is.True);
        });

        scope2.Dispose();
        Assert.That(_manager.IsPaused(), Is.False);

        // 管理器销毁后再释放作用域不应抛出 ObjectDisposedException。
        var dangling = _manager.AcquireSharedScope("after_destroy", PauseGroup.Gameplay);
        await _manager.DestroyAsync().ConfigureAwait(false);
        Assert.DoesNotThrow(() => dangling.Dispose());
    }

    /// <summary>验证在 <see cref="IPauseStackManager.ClearGroup" /> 后释放旧共享作用域不会误伤新建立的同名共享暂停。</summary>
    [Test]
    public void AcquireSharedScope_DisposingStaleScopeAfterClearGroup_Should_NotReleaseNewGenerationPause()
    {
        var scopeA = _manager.AcquireSharedScope("loading", PauseGroup.Gameplay);
        Assert.That(_manager.GetSharedReasonCount("loading", PauseGroup.Gameplay), Is.EqualTo(1));

        _manager.ClearGroup(PauseGroup.Gameplay);
        Assert.That(_manager.IsPaused(PauseGroup.Gameplay), Is.False);

        var scopeB = _manager.AcquireSharedScope("loading", PauseGroup.Gameplay);
        Assert.That(_manager.GetSharedReasonCount("loading", PauseGroup.Gameplay), Is.EqualTo(1));

        // 释放旧代次 scopeA 必须被忽略，不得关闭新代次 scopeB。
        scopeA.Dispose();
        Assert.Multiple(() =>
        {
            Assert.That(_manager.IsPaused(PauseGroup.Gameplay), Is.True);
            Assert.That(_manager.HasReason("loading", PauseGroup.Gameplay), Is.True);
            Assert.That(_manager.GetSharedReasonCount("loading", PauseGroup.Gameplay), Is.EqualTo(1));
        });

        scopeB.Dispose();
        Assert.Multiple(() =>
        {
            Assert.That(_manager.IsPaused(PauseGroup.Gameplay), Is.False);
            Assert.That(_manager.HasReason("loading", PauseGroup.Gameplay), Is.False);
        });
    }

    /// <summary>验证多线程并发推入与释放共享原因最终精确收敛至未暂停且无计数泄漏。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task PushSharedAndPopShared_UnderConcurrency_Should_ConvergeCleanly()
    {
        var tasks = Enumerable.Range(0, 32).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < 50; i++)
            {
                using var scope = _manager.AcquireSharedScope("concurrent_busy", PauseGroup.Gameplay);
                Assert.That(_manager.HasReason("concurrent_busy", PauseGroup.Gameplay), Is.True);
            }
        }));

        await Task.WhenAll(tasks).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(_manager.IsPaused(PauseGroup.Gameplay), Is.False);
            Assert.That(_manager.GetSharedReasonCount("concurrent_busy", PauseGroup.Gameplay), Is.Zero);
            Assert.That(_manager.HasReason("concurrent_busy", PauseGroup.Gameplay), Is.False);
        });
    }

    /// <summary>验证未覆写新方法的最小 <see cref="IPauseStackManager" /> 实现通过默认接口实现保持源级与二进制兼容。</summary>
    [Test]
    public void DefaultInterfaceImplementations_Should_PreserveBackwardCompatibilityForMinimalImplementers()
    {
        IPauseStackManager minimal = new MinimalPauseManagerStub(["alpha"]);

        Assert.Multiple(() =>
        {
            Assert.That(minimal.HasReason("alpha"), Is.True);
            Assert.That(minimal.HasReason("beta"), Is.False);
            Assert.That(minimal.HasReasonInAnyGroup("alpha"), Is.True);
            Assert.Throws<NotSupportedException>(() => minimal.PushShared("alpha"));
            Assert.Throws<NotSupportedException>(() => minimal.PopShared("alpha"));
            Assert.Throws<NotSupportedException>(() => minimal.GetSharedReasonCount("alpha"));
            Assert.Throws<NotSupportedException>(() => minimal.AcquireSharedScope("alpha"));
        });
    }

    /// <summary>仅实现历史必需成员的最小暂停栈测试替身，用于验证默认接口实现的向后兼容性。</summary>
    private sealed class MinimalPauseManagerStub(IReadOnlyList<string> globalReasons) : IPauseStackManager
    {
        /// <inheritdoc />
        public event EventHandler<PauseStateChangedEventArgs>? OnPauseStateChanged
        {
            add
            {
            }
            remove
            {
            }
        }

        /// <inheritdoc />
        public PauseToken Push(string reason, PauseGroup group = PauseGroup.Global) => new(Guid.NewGuid());

        /// <inheritdoc />
        public bool Pop(PauseToken token) => true;

        /// <inheritdoc />
        public bool IsPaused(PauseGroup group = PauseGroup.Global) =>
            group == PauseGroup.Global && globalReasons.Count > 0;

        /// <inheritdoc />
        public int GetPauseDepth(PauseGroup group = PauseGroup.Global) =>
            group == PauseGroup.Global ? globalReasons.Count : 0;

        /// <inheritdoc />
        public IReadOnlyList<string> GetPauseReasons(PauseGroup group = PauseGroup.Global) =>
            group == PauseGroup.Global ? globalReasons : [];

        /// <inheritdoc />
        public IDisposable PauseScope(string reason, PauseGroup group = PauseGroup.Global) =>
            new PauseScope(this, reason, group);

        /// <inheritdoc />
        public void ClearGroup(PauseGroup group)
        {
        }

        /// <inheritdoc />
        public void ClearAll()
        {
        }

        /// <inheritdoc />
        public void RegisterHandler(IPauseHandler handler)
        {
        }

        /// <inheritdoc />
        public void UnregisterHandler(IPauseHandler handler)
        {
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
