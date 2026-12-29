// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Content;

/// <summary>
///     描述远端对等端声明的单个内容包条目（包 ID、版本号与文件指纹），供联机握手期一致性核验。
/// </summary>
/// <param name="PackId">规范化内容包标识。</param>
/// <param name="Version">内容包语义版本号。</param>
/// <param name="Fingerprint">内容包文件快照指纹（可为空串表示未提供）。</param>
public sealed record PeerContentPackEntry(
    string PackId,
    string Version,
    string Fingerprint = "");
