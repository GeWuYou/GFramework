// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using GFramework.Gameplay.Common.Commands;
using GFramework.Gameplay.Timing;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 v5.4.0 玩法核心能力增强：
///     <see cref="TimedEffectTracker{TKey}" /> 的 <c>MinStacksAfterDecay</c> 衰减下限、
///     <see cref="TimedEffectTracker{TKey, TMetadata}" /> 强类型内联元数据与无损快照往返，
///     以及 <see cref="SlashCommandRegistry" /> 异步命令注册/执行、<see cref="SlashCommandDefinition.CanExecute" /> 门控与标签元数据。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GameplayV54EnhancementsTests
{
    /// <summary>
    ///     验证 <see cref="TimedEffectTracker{TKey}" /> 配置 <c>minStacksAfterDecay = 1</c> 后，
    ///     周期衰减会在 1 层停止扣减并保持激活直至持续时间自然到期，且快照往返无损保留下限。
    /// </summary>
    [Test]
    public void TimedEffectTracker_MinStacksAfterDecay_ShouldClampFloorAndRoundTripSnapshot()
    {
        var tracker = new TimedEffectTracker<string>(StringComparer.Ordinal);
        tracker.Apply(
            "poison",
            durationSeconds: 5.0,
            policy: TimedEffectStackPolicy.DecayStacksOnTick,
            stacks: 3,
            maxStacks: 5,
            intervalSeconds: 1.0,
            minStacksAfterDecay: 1);

        var observedStacks = new List<int>();
        var expired = new List<string>();

        _ = tracker.Tick(1.0, (_, s) => observedStacks.Add(s), expired.Add);
        _ = tracker.Tick(1.0, (_, s) => observedStacks.Add(s), expired.Add);
        _ = tracker.Tick(1.0, (_, s) => observedStacks.Add(s), expired.Add);
        _ = tracker.Tick(1.0, (_, s) => observedStacks.Add(s), expired.Add);

        Assert.Multiple(() =>
        {
            Assert.That(observedStacks, Is.EqualTo([3, 2, 1, 1]));
            Assert.That(tracker.HasEffect("poison"), Is.True);
            Assert.That(tracker.GetStacks("poison"), Is.EqualTo(1));
            Assert.That(tracker.GetMinStacksAfterDecay("poison"), Is.EqualTo(1));
            Assert.That(expired, Is.Empty);
        });

        // 快照往返保留 MinStacksAfterDecay。
        var snapshot = tracker.CaptureState();
        var restored = new TimedEffectTracker<string>(StringComparer.Ordinal);
        restored.RestoreState(snapshot);

        Assert.Multiple(() =>
        {
            Assert.That(restored.GetMinStacksAfterDecay("poison"), Is.EqualTo(1));
            Assert.That(restored.GetStacks("poison"), Is.EqualTo(1));
        });

        // 剩余 1 秒归零时自然过期移除。
        var expiredCount = restored.Tick(1.0, (_, s) => observedStacks.Add(s), expired.Add);
        Assert.Multiple(() =>
        {
            Assert.That(expiredCount, Is.EqualTo(1));
            Assert.That(restored.HasEffect("poison"), Is.False);
            Assert.That(expired, Is.EqualTo(["poison"]));
        });
    }

    /// <summary>
    ///     验证 <see cref="TimedEffectTracker{TKey, TMetadata}" /> 携带强类型来源元数据、支持刷新期保留/更新元数据、
    ///     最低衰减层数下限、周期与过期回调透传元数据及快照无损恢复。
    /// </summary>
    [Test]
    public void TimedEffectTrackerWithMetadata_ShouldTrackMetadataDecayFloorAndRoundTrip()
    {
        var tracker = new TimedEffectTracker<int, StatusMetadata>();
        var casterA = new StatusMetadata(SourceEntityId: 101, Potency: 2.5f);
        var casterB = new StatusMetadata(SourceEntityId: 202, Potency: 4.0f);

        tracker.Apply(7, 4.0, casterA, TimedEffectStackPolicy.DecayStacksOnTick, stacks: 2, maxStacks: 4, intervalSeconds: 1.0, minStacksAfterDecay: 1);

        // 刷新并叠加层数但不覆盖既有来源元数据。
        tracker.Apply(7, 4.0, casterB, TimedEffectStackPolicy.DecayStacksOnTick, stacks: 1, maxStacks: 4, intervalSeconds: 1.0, minStacksAfterDecay: 1, updateMetadataOnRefresh: false);

        Assert.Multiple(() =>
        {
            Assert.That(tracker.GetStacks(7), Is.EqualTo(3));
            Assert.That(tracker.TryGetMetadata(7, out var currentMeta), Is.True);
            Assert.That(currentMeta, Is.EqualTo(casterA));
        });

        // 就地更新元数据后，周期回调与过期回调均收到最新元数据。
        Assert.That(tracker.TrySetMetadata(7, casterB), Is.True);

        var tickEvents = new List<(int Key, int Stacks, StatusMetadata Meta)>();
        var expiredEvents = new List<(int Key, StatusMetadata Meta)>();

        for (var i = 0; i < 3; i++)
        {
            _ = tracker.Tick(1.0, (k, s, m) => tickEvents.Add((k, s, m)), (k, m) => expiredEvents.Add((k, m)));
        }

        Assert.Multiple(() =>
        {
            Assert.That(tickEvents, Has.Count.EqualTo(3));
            Assert.That(tickEvents.Select(static e => e.Stacks), Is.EqualTo([3, 2, 1]));
            Assert.That(tickEvents.TrueForAll(e => e.Meta == casterB), Is.True);
            Assert.That(tracker.GetStacks(7), Is.EqualTo(1));
            Assert.That(expiredEvents, Is.Empty);
        });

        var restored = new TimedEffectTracker<int, StatusMetadata>();
        restored.RestoreState(tracker.CaptureState());

        _ = restored.Tick(1.0, (k, s, m) => tickEvents.Add((k, s, m)), (k, m) => expiredEvents.Add((k, m)));
        Assert.Multiple(() =>
        {
            Assert.That(restored.ActiveCount, Is.Zero);
            Assert.That(expiredEvents, Has.Count.EqualTo(1));
            Assert.That(expiredEvents[0], Is.EqualTo((7, casterB)));
        });
    }

    /// <summary>
    ///     验证 <see cref="SlashCommandRegistry" /> 的 <see cref="SlashCommandRegistry.RegisterAsync" />、
    ///     <see cref="SlashCommandRegistry.ExecuteAsync" />、<see cref="SlashCommandDefinition.CanExecute" /> 门控谓词与标签查询。
    /// </summary>
    [Test]
    public async Task SlashCommandRegistry_AsyncGuardAndTags_ShouldEnforceContracts()
    {
        var allowAdmin = false;
        var registry = CreateAsyncGuardTestRegistry(() => allowAdmin);

        // 同步 Execute 拒绝异步命令与未通过门控的命令。
        var blockedAsync = await registry.ExecuteAsync("/flush cache").ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(blockedAsync.Succeeded, Is.False);
            Assert.That(blockedAsync.Message, Is.EqualTo("Admin mode is required."));
        });

        allowAdmin = true;
        AssertSyncExecuteRejectsAsyncCommand(registry);

        // ExecuteAsync 同时兼容异步命令（含别名）与同步命令。
        var asyncOk = await registry.ExecuteAsync("/fl saves").ConfigureAwait(false);
        var syncViaAsync = await registry.ExecuteAsync("/ping").ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(asyncOk.Succeeded, Is.True);
            Assert.That(asyncOk.Message, Is.EqualTo("flushed:saves"));
            Assert.That(syncViaAsync.Succeeded, Is.True);
            Assert.That(syncViaAsync.Message, Is.EqualTo("pong"));
        });

        // 取消令牌提前中止。
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync().ConfigureAwait(false);
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            registry.ExecuteAsync("/flush saves", cts.Token)).ConfigureAwait(false);

        // 标签查询大小写不敏感。
        var diagCommands = registry.GetDefinitionsByTag("diagnostics");
        var adminCommands = registry.GetDefinitionsByTag("ADMIN");
        Assert.Multiple(() =>
        {
            Assert.That(diagCommands.Select(static d => d.Name), Is.EqualTo(ExpectedDiagCommands));
            Assert.That(adminCommands.Select(static d => d.Name), Is.EqualTo(ExpectedAdminCommands));
            Assert.That(adminCommands[0].IsAsync, Is.True);
            Assert.That(adminCommands[0].HasTag("admin"), Is.True);
        });
    }

    /// <summary>
    ///     验证周期衰减下限仅阻止向下继续扣减，绝不会将低于下限的初始层数或手动扣减后的层数反向抬高。
    /// </summary>
    [Test]
    public void TimedEffectTrackers_DecayBelowMinFloor_ShouldNeverRaiseStackCount()
    {
        var plain = new TimedEffectTracker<string>(StringComparer.Ordinal);
        plain.Apply(
            "bleed",
            durationSeconds: 5.0,
            policy: TimedEffectStackPolicy.DecayStacksOnTick,
            stacks: 1,
            maxStacks: 5,
            intervalSeconds: 1.0,
            minStacksAfterDecay: 3);

        _ = plain.Tick(1.0);
        Assert.That(plain.GetStacks("bleed"), Is.EqualTo(1));

        plain.Apply("bleed", 5.0, TimedEffectStackPolicy.AddStackAndRefresh, stacks: 3, maxStacks: 5, intervalSeconds: 1.0, minStacksAfterDecay: 3);
        Assert.That(plain.TryAdjustStacks("bleed", -2, out var adjustedPlain), Is.True);
        Assert.That(adjustedPlain, Is.EqualTo(2));
        _ = plain.Tick(1.0);
        Assert.That(plain.GetStacks("bleed"), Is.EqualTo(2));

        var metaTracker = new TimedEffectTracker<int, StatusMetadata>();
        var meta = new StatusMetadata(SourceEntityId: 42, Potency: 1.5f);
        metaTracker.Apply(9, 5.0, meta, TimedEffectStackPolicy.DecayStacksOnTick, stacks: 1, maxStacks: 5, intervalSeconds: 1.0, minStacksAfterDecay: 3);
        _ = metaTracker.Tick(1.0);
        Assert.That(metaTracker.GetStacks(9), Is.EqualTo(1));

        Assert.That(metaTracker.TryAdjustStacks(9, 3, out _), Is.True);
        Assert.That(metaTracker.TryAdjustStacks(9, -2, out var adjustedMeta), Is.True);
        Assert.That(adjustedMeta, Is.EqualTo(2));
        _ = metaTracker.Tick(1.0);
        Assert.That(metaTracker.GetStacks(9), Is.EqualTo(2));
    }

    private static readonly string[] ExpectedDiagCommands = ["ping", "flush"];
    private static readonly string[] ExpectedAdminCommands = ["flush"];

    private static void AssertSyncExecuteRejectsAsyncCommand(SlashCommandRegistry registry)
    {
        var syncOnAsync = registry.Execute("/flush cache");
        Assert.Multiple(() =>
        {
            Assert.That(syncOnAsync.Succeeded, Is.False);
            Assert.That(syncOnAsync.Message, Does.Contain("ExecuteAsync"));
        });
    }

    private static SlashCommandRegistry CreateAsyncGuardTestRegistry(Func<bool> canRunAdmin)
    {
        var registry = new SlashCommandRegistry();
        registry.Register(new SlashCommandDefinition(
            "ping",
            "/ping",
            "Sync diagnostic ping.",
            static _ => SlashCommandResult.Ok("pong"))
        {
            Tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Diagnostics", "readonly" },
        });

        registry.RegisterAsync(
            name: "flush",
            usage: "/flush <target>",
            description: "Asynchronously flush a runtime subsystem.",
            asyncHandler: static async (args, ct) =>
            {
                await Task.Yield();
                ct.ThrowIfCancellationRequested();
                return SlashCommandResult.Ok($"flushed:{args[0]}");
            },
            aliases: ["fl"],
            minArguments: 1,
            maxArguments: 1,
            canExecute: canRunAdmin,
            guardFailureMessage: "Admin mode is required.",
            tags: ["Admin", "Diagnostics"]);

        return registry;
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct StatusMetadata(int SourceEntityId, float Potency);
}
