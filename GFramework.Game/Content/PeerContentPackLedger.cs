// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;

namespace GFramework.Game.Content;

/// <summary>
///     联机房主/对等端内容包账本：
///     跟踪各已连接对等端声明的已启用内容包集合，对比房主权威 <see cref="ContentLoadPlan" /> 输出结构化差异报告，
///     并可计算全员共同拥有的内容包交集，辅助联机大厅内容同步与入房校验。
/// </summary>
/// <remarks>
///     本类型使用内部互斥锁保障并发读写安全；各对等端登记条目严格保留其声明加载顺序以检测加载次序漂移，
///     差异诊断列表按 <see cref="StringComparer.Ordinal" /> 稳定排序。
/// </remarks>
public sealed class PeerContentPackLedger
{
#if NET9_0_OR_GREATER
    private readonly Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly Dictionary<string, IReadOnlyList<PeerContentPackEntry>> _peers = new(StringComparer.Ordinal);

    /// <summary>获取当前已登记的对等端数量。</summary>
    public int PeerCount
    {
        get
        {
            lock (_gate)
            {
                return _peers.Count;
            }
        }
    }

    /// <summary>从已解析的 <see cref="ContentLoadPlan" /> 构造可供联机握手广播的条目列表。</summary>
    /// <param name="plan">内容加载计划。</param>
    /// <returns>按加载顺序排列的内容包条目只读列表。</returns>
    public static IReadOnlyList<PeerContentPackEntry> FromLoadPlan(ContentLoadPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return [.. plan.Packages
            .Select(static pack => new PeerContentPackEntry(
                pack.Manifest.Id,
                pack.Manifest.Version,
                pack.IsFingerprintComputed ? pack.Fingerprint : string.Empty))];
    }

    /// <summary>登记或覆盖指定对等端声明的内容包清单。</summary>
    /// <param name="peerId">对等端唯一标识。</param>
    /// <param name="entries">该对等端声明的内容包条目集合。</param>
    public void RecordPeer(string peerId, IEnumerable<PeerContentPackEntry> entries)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(peerId);
        ArgumentNullException.ThrowIfNull(entries);

        var ordered = new List<PeerContentPackEntry>();
        var indexByPackId = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.PackId))
            {
                throw new ArgumentException("Peer content pack entries must have a non-empty PackId.", nameof(entries));
            }

            if (indexByPackId.TryGetValue(entry.PackId, out var existingIndex))
            {
                ordered[existingIndex] = entry;
            }
            else
            {
                indexByPackId[entry.PackId] = ordered.Count;
                ordered.Add(entry);
            }
        }

        var snapshot = ordered.ToArray();

        lock (_gate)
        {
            _peers[peerId] = snapshot;
        }
    }

    /// <summary>移除指定对等端的内容包记录（例如断线或退房时）。</summary>
    /// <param name="peerId">对等端标识。</param>
    /// <returns>存在并移除返回 <see langword="true" />。</returns>
    public bool RemovePeer(string peerId)
    {
        if (string.IsNullOrWhiteSpace(peerId))
        {
            return false;
        }

        lock (_gate)
        {
            return _peers.Remove(peerId);
        }
    }

    /// <summary>清空全部对等端记录。</summary>
    public void Clear()
    {
        lock (_gate)
        {
            _peers.Clear();
        }
    }

    /// <summary>尝试获取指定对等端已登记的内容包列表。</summary>
    /// <param name="peerId">对等端标识。</param>
    /// <param name="entries">输出只读条目列表。</param>
    /// <returns>存在记录返回 <see langword="true" />。</returns>
    public bool TryGetPeerPacks(string peerId, out IReadOnlyList<PeerContentPackEntry> entries)
    {
        if (string.IsNullOrWhiteSpace(peerId))
        {
            entries = [];
            return false;
        }

        lock (_gate)
        {
            if (_peers.TryGetValue(peerId, out var stored))
            {
                entries = stored;
                return true;
            }
        }

        entries = [];
        return false;
    }

    /// <summary>评估指定对等端与房主权威 <see cref="ContentLoadPlan" /> 的兼容性。</summary>
    /// <param name="peerId">目标对等端标识。</param>
    /// <param name="hostPlan">房主权威加载计划。</param>
    /// <param name="requireExactFingerprint">是否强制要求内容包 SHA-256 指纹完全一致（默认 <see langword="true" />）。</param>
    /// <returns>结构化兼容性诊断报告。</returns>
    public PeerContentCompatibilityReport EvaluatePeerCompatibility(
        string peerId,
        ContentLoadPlan hostPlan,
        bool requireExactFingerprint = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(peerId);
        ArgumentNullException.ThrowIfNull(hostPlan);

        IReadOnlyList<PeerContentPackEntry> peerEntries;
        lock (_gate)
        {
            peerEntries = _peers.TryGetValue(peerId, out var stored) ? stored : [];
        }

        return EvaluateAgainstPlan(peerId, peerEntries, hostPlan, requireExactFingerprint);
    }

    /// <summary>批量评估当前账本内全部对等端与房主加载计划的兼容性（按对等端 ID 升序排列）。</summary>
    /// <param name="hostPlan">房主权威加载计划。</param>
    /// <param name="requireExactFingerprint">是否要求指纹完全一致。</param>
    /// <returns>各对等端兼容性报告列表。</returns>
    public IReadOnlyList<PeerContentCompatibilityReport> EvaluateAllPeers(
        ContentLoadPlan hostPlan,
        bool requireExactFingerprint = true)
    {
        ArgumentNullException.ThrowIfNull(hostPlan);

        KeyValuePair<string, IReadOnlyList<PeerContentPackEntry>>[] snapshot;
        lock (_gate)
        {
            snapshot = [.. _peers.OrderBy(static pair => pair.Key, StringComparer.Ordinal)];
        }

        var reports = new PeerContentCompatibilityReport[snapshot.Length];
        for (var i = 0; i < snapshot.Length; i++)
        {
            reports[i] = EvaluateAgainstPlan(
                snapshot[i].Key,
                snapshot[i].Value,
                hostPlan,
                requireExactFingerprint);
        }

        return reports;
    }

    /// <summary>计算账本中全部已登记对等端共同声明的内容包 ID 交集（无对等端时返回空列表）。</summary>
    /// <returns>按字典序升序排列的共享内容包 ID 列表。</returns>
    public IReadOnlyList<string> ComputeSharedPackIds()
    {
        IReadOnlyList<PeerContentPackEntry>[] all;
        lock (_gate)
        {
            if (_peers.Count == 0)
            {
                return [];
            }

            all = [.. _peers.Values];
        }

        var shared = new HashSet<string>(all[0].Select(static entry => entry.PackId), StringComparer.Ordinal);
        for (var i = 1; i < all.Length && shared.Count > 0; i++)
        {
            shared.IntersectWith(all[i].Select(static entry => entry.PackId));
        }

        return [.. shared.Order(StringComparer.Ordinal)];
    }

    private static PeerContentCompatibilityReport EvaluateAgainstPlan(
        string peerId,
        IReadOnlyList<PeerContentPackEntry> peerEntries,
        ContentLoadPlan hostPlan,
        bool requireExactFingerprint)
    {
        var peerMap = peerEntries.ToDictionary(static entry => entry.PackId, StringComparer.Ordinal);
        var hostMap = hostPlan.Packages.ToDictionary(static pack => pack.Manifest.Id, StringComparer.Ordinal);

        var missing = new List<string>();
        var versionMismatches = new List<string>();
        var fingerprintMismatches = new List<string>();

        foreach (var (packId, hostPack) in hostMap.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
        {
            if (!peerMap.TryGetValue(packId, out var peerEntry))
            {
                missing.Add(packId);
                continue;
            }

            if (!string.Equals(peerEntry.Version, hostPack.Manifest.Version, StringComparison.Ordinal))
            {
                versionMismatches.Add(packId);
            }

            if (requireExactFingerprint && !IsFingerprintVerified(hostPack, peerEntry))
            {
                fingerprintMismatches.Add(packId);
            }
        }

        var unexpected = peerMap.Keys
            .Where(packId => !hostMap.ContainsKey(packId))
            .Order(StringComparer.Ordinal)
            .ToList();
        var orderMismatches = ComputeOrderMismatches(hostPlan, peerEntries, hostMap, peerMap);

        var isCompatible = missing.Count == 0 &&
                           unexpected.Count == 0 &&
                           versionMismatches.Count == 0 &&
                           fingerprintMismatches.Count == 0 &&
                           orderMismatches.Count == 0;

        return new PeerContentCompatibilityReport(
            PeerId: peerId,
            IsCompatible: isCompatible,
            MissingPackIds: missing,
            UnexpectedPackIds: unexpected,
            VersionMismatches: versionMismatches,
            FingerprintMismatches: fingerprintMismatches,
            OrderMismatches: orderMismatches);
    }

    private static bool IsFingerprintVerified(ContentPack hostPack, PeerContentPackEntry peerEntry)
    {
        return hostPack.IsFingerprintComputed &&
               !string.IsNullOrEmpty(hostPack.Fingerprint) &&
               !string.Equals(hostPack.Fingerprint, ContentPack.DeferredFingerprint, StringComparison.Ordinal) &&
               !string.IsNullOrEmpty(peerEntry.Fingerprint) &&
               string.Equals(peerEntry.Fingerprint, hostPack.Fingerprint, StringComparison.Ordinal);
    }

    private static List<string> ComputeOrderMismatches(
        ContentLoadPlan hostPlan,
        IReadOnlyList<PeerContentPackEntry> peerEntries,
        Dictionary<string, ContentPack> hostMap,
        Dictionary<string, PeerContentPackEntry> peerMap)
    {
        var hostSharedOrder = hostPlan.Packages
            .Select(static pack => pack.Manifest.Id)
            .Where(peerMap.ContainsKey)
            .ToArray();
        var peerSharedOrder = peerEntries
            .Select(static entry => entry.PackId)
            .Where(hostMap.ContainsKey)
            .ToArray();

        var orderMismatches = new List<string>();
        for (var i = 0; i < hostSharedOrder.Length && i < peerSharedOrder.Length; i++)
        {
            if (!string.Equals(hostSharedOrder[i], peerSharedOrder[i], StringComparison.Ordinal))
            {
                orderMismatches.Add(hostSharedOrder[i]);
            }
        }

        orderMismatches.Sort(StringComparer.Ordinal);
        return orderMismatches;
    }
}
