// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Content;

/// <summary>
///     描述单个远端对等端相对房主内容加载计划（<see cref="ContentLoadPlan" />）的兼容性诊断报告。
/// </summary>
/// <param name="PeerId">远端对等端标识。</param>
/// <param name="IsCompatible">是否与房主内容计划在集合、顺序、版本与指纹上完全兼容。</param>
/// <param name="MissingPackIds">对等端缺失的必需内容包 ID 列表。</param>
/// <param name="UnexpectedPackIds">对等端额外声明但房主未启用的内容包 ID 列表。</param>
/// <param name="VersionMismatches">版本号不匹配的内容包 ID 列表。</param>
/// <param name="FingerprintMismatches">指纹不一致或未完成指纹校验的内容包 ID 列表。</param>
/// <param name="OrderMismatches">相对房主加载顺序存在次序偏差的内容包 ID 列表。</param>
public sealed record PeerContentCompatibilityReport(
    string PeerId,
    bool IsCompatible,
    IReadOnlyList<string> MissingPackIds,
    IReadOnlyList<string> UnexpectedPackIds,
    IReadOnlyList<string> VersionMismatches,
    IReadOnlyList<string> FingerprintMismatches,
    IReadOnlyList<string> OrderMismatches);
