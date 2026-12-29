// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Content;
using GFramework.Game.Content;
using NUnit.Framework;

namespace GFramework.Game.Tests.Content;

/// <summary>
///     验证 <see cref="ContentPackDiscovery" /> / <see cref="ContentPackResolver" /> 的权益谓词过滤与
///     <see cref="PeerContentPackLedger" /> 的联机内容包一致性核验。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class ContentPackEntitlementAndLedgerTests
{
    private string _tempDir = null!;

    /// <summary>创建隔离临时目录以存放测试内容包清单。</summary>
    [SetUp]
    public void SetUp()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "gframework-content-entitlement-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    /// <summary>清理临时测试目录。</summary>
    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    /// <summary>验证 ContentPackDiscovery 通过 EntitlementPredicate 过滤未授权扩展包，且 ContentPackResolver 拒绝未授权启用包。</summary>
    [Test]
    public async Task EntitlementPredicate_Should_FilterDiscoveryAndRejectUnauthorizedResolution()
    {
        WritePack(_tempDir, "base", "1.0.0");
        WritePack(_tempDir, "expansion_a", "1.0.0");

        // 验证无参和显式 null 构造调用均无重载二义性（保持与 v4.0.0 源码兼容）。
        var defaultWithNull = new ContentPackDiscovery(options: null);
        Assert.That(defaultWithNull, Is.Not.Null);

        var discovery = ContentPackDiscovery.WithEntitlementFilter(packId => string.Equals(packId, "base", StringComparison.Ordinal));
        var discovered = await discovery.DiscoverAsync([_tempDir]);
        Assert.That(discovered, Has.Count.EqualTo(1));
        Assert.That(discovered[0].Manifest.Id, Is.EqualTo("base"));

        var fullDiscovery = new ContentPackDiscovery();
        var allPacks = await fullDiscovery.DiscoverAsync([_tempDir]);
        Assert.That(allPacks, Has.Count.EqualTo(2));

        var host = new ContentHostCompatibility
        {
            GameId = "sample-game",
            GameVersion = "1.0.0",
            ContentApiVersion = "1.0.0",
            BasePackId = "base",
        };
        var profile = new ContentPackProfile
        {
            EnabledPackages = ["base", "expansion_a"],
            LoadOrder = ["base", "expansion_a"],
        };

        var ex = Assert.Throws<ContentLoadException>(() =>
            ContentPackResolver.Resolve(allPacks, profile, host, packId => string.Equals(packId, "base", StringComparison.Ordinal)));
        Assert.That(ex!.Diagnostic.Code, Is.EqualTo("MissingEntitlement"));
        Assert.That(ex.Diagnostic.PackId, Is.EqualTo("expansion_a"));

        var resolved = ContentPackResolver.Resolve(allPacks, profile, host, static _ => true);
        Assert.That(resolved.Packages, Has.Count.EqualTo(2));
    }

    /// <summary>验证 PeerContentPackLedger 正确评估缺失、多余、版本与指纹不匹配及共享交集。</summary>
    [Test]
    public async Task PeerContentPackLedger_Should_DetectMismatchesAndComputeSharedPacks()
    {
        WritePack(_tempDir, "base", "1.0.0");
        WritePack(_tempDir, "expansion_a", "1.2.0");

        var allPacks = await new ContentPackDiscovery().DiscoverAsync([_tempDir]);
        var host = new ContentHostCompatibility
        {
            GameId = "sample-game",
            GameVersion = "1.0.0",
            ContentApiVersion = "1.0.0",
            BasePackId = "base",
        };
        var plan = ContentPackResolver.Resolve(
            allPacks,
            new ContentPackProfile { EnabledPackages = ["base", "expansion_a"], LoadOrder = ["base", "expansion_a"] },
            host);

        var hostEntries = PeerContentPackLedger.FromLoadPlan(plan);
        var ledger = new PeerContentPackLedger();
        ledger.RecordPeer("peer-ok", hostEntries);
        ledger.RecordPeer("peer-drift", [
            new PeerContentPackEntry("base", "1.0.0", "wrong-hash"),
            new PeerContentPackEntry("extra_mod", "0.1.0", "abc"),
        ]);

        var okReport = ledger.EvaluatePeerCompatibility("peer-ok", plan);
        var driftReport = ledger.EvaluatePeerCompatibility("peer-drift", plan);

        Assert.Multiple(() =>
        {
            Assert.That(ledger.PeerCount, Is.EqualTo(2));
            Assert.That(okReport.IsCompatible, Is.True);
            Assert.That(driftReport.IsCompatible, Is.False);
            Assert.That(driftReport.MissingPackIds, Is.EqualTo(["expansion_a"]));
            Assert.That(driftReport.UnexpectedPackIds, Is.EqualTo(["extra_mod"]));
            Assert.That(driftReport.FingerprintMismatches, Is.EqualTo(["base"]));
            Assert.That(ledger.ComputeSharedPackIds(), Is.EqualTo(["base"]));
        });

        var allReports = ledger.EvaluateAllPeers(plan);
        Assert.That(allReports, Has.Count.EqualTo(2));
        Assert.That(ledger.RemovePeer("peer-drift"), Is.True);
        Assert.That(ledger.PeerCount, Is.EqualTo(1));
    }

    /// <summary>验证 PeerContentPackLedger 保留声明加载顺序并检出顺序漂移，同时拒绝未计算指纹的房主包在严格模式下误报兼容。</summary>
    [Test]
    public async Task PeerContentPackLedger_Should_RejectLoadOrderDriftAndDeferredHostFingerprints()
    {
        WritePack(_tempDir, "base", "1.0.0");
        WritePack(_tempDir, "mod_a", "1.0.0");
        WritePack(_tempDir, "mod_b", "1.0.0");

        var allPacks = await new ContentPackDiscovery().DiscoverAsync([_tempDir]);
        var host = new ContentHostCompatibility
        {
            GameId = "sample-game",
            GameVersion = "1.0.0",
            ContentApiVersion = "1.0.0",
            BasePackId = "base",
        };
        var plan = ContentPackResolver.Resolve(
            allPacks,
            new ContentPackProfile { EnabledPackages = ["base", "mod_a", "mod_b"], LoadOrder = ["base", "mod_a", "mod_b"] },
            host);

        var hostEntries = PeerContentPackLedger.FromLoadPlan(plan);
        var swappedEntries = new[] { hostEntries[0], hostEntries[2], hostEntries[1] };

        var ledger = new PeerContentPackLedger();
        ledger.RecordPeer("peer-swapped", swappedEntries);

        Assert.That(ledger.TryGetPeerPacks("peer-swapped", out var stored), Is.True);
        Assert.That(stored.Select(static e => e.PackId).ToArray(), Is.EqualTo(["base", "mod_b", "mod_a"]));

        var swappedReport = ledger.EvaluatePeerCompatibility("peer-swapped", plan);
        Assert.Multiple(() =>
        {
            Assert.That(swappedReport.IsCompatible, Is.False);
            Assert.That(swappedReport.OrderMismatches, Is.EqualTo(["mod_a", "mod_b"]));
        });

        // 模拟房主发现阶段仅对 base 计算指纹（mod_a 为延迟指纹）时，严格指纹模式必须拒绝兼容判定。
        var deferredPacks = await new ContentPackDiscovery(new ContentPackDiscoveryOptions
        {
            EnabledPackIds = ["base"],
        }).DiscoverAsync([_tempDir]);
        var deferredPlan = ContentPackResolver.Resolve(
            deferredPacks,
            new ContentPackProfile { EnabledPackages = ["base", "mod_a"], LoadOrder = ["base", "mod_a"] },
            host);

        ledger.RecordPeer("peer-deferred", PeerContentPackLedger.FromLoadPlan(deferredPlan));
        var strictReport = ledger.EvaluatePeerCompatibility("peer-deferred", deferredPlan, requireExactFingerprint: true);
        var relaxedReport = ledger.EvaluatePeerCompatibility("peer-deferred", deferredPlan, requireExactFingerprint: false);

        Assert.Multiple(() =>
        {
            Assert.That(strictReport.IsCompatible, Is.False);
            Assert.That(strictReport.FingerprintMismatches, Is.EqualTo(["mod_a"]));
            Assert.That(relaxedReport.IsCompatible, Is.True);
        });
    }

    private static void WritePack(string root, string id, string version)
    {
        var dir = Path.Combine(root, id);
        Directory.CreateDirectory(dir);
        var manifest = new
        {
            formatVersion = 2,
            id,
            name = id,
            version,
            gameId = "sample-game",
            gameVersions = new
            {
                minimumInclusive = "1.0.0",
                maximumExclusive = "2.0.0",
            },
            contentApiVersions = new
            {
                minimumInclusive = "1.0.0",
                maximumExclusive = "2.0.0",
            },
            dependencies = Array.Empty<object>(),
            incompatiblePackages = Array.Empty<string>(),
            contentFiles = new[] { "data.yaml" },
            resourcePacks = Array.Empty<string>(),
        };
        File.WriteAllText(Path.Combine(dir, "content-pack.json"), JsonSerializer.Serialize(manifest));
        File.WriteAllText(Path.Combine(dir, "data.yaml"), "key: value\n");
    }
}
