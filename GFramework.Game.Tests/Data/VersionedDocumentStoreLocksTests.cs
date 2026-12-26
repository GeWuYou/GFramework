// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Data;
using GFramework.Game.Storage;
using NUnit.Framework;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="VersionedDocumentStoreLocks" /> 对等价文档路径的规范化键归并行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class VersionedDocumentStoreLocksTests
{
    /// <summary>
    ///     验证斜杠方向与冗余重复分隔符不同的等价路径映射到同一个信号量闸门。
    /// </summary>
    [Test]
    public void GetGate_Should_CanonicalizeSlashesAndGodotVirtualPaths()
    {
        var storage = new InMemoryStorage();
        var gateA = VersionedDocumentStoreLocks.GetGate(storage, "user://saves//slot1.json");
        var gateB = VersionedDocumentStoreLocks.GetGate(storage, "user://saves\\slot1.json");
        var gateC = VersionedDocumentStoreLocks.GetGate(storage, "  user://saves/slot1.json  ");

        Assert.Multiple(() =>
        {
            Assert.That(gateA, Is.SameAs(gateB));
            Assert.That(gateA, Is.SameAs(gateC));
        });
    }
}
