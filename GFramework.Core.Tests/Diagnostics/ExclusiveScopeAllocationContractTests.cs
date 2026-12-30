// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Diagnostics;
using NUnit.Framework;

namespace GFramework.Core.Tests.Diagnostics;

/// <summary>
///     验证 <see cref="ExclusiveScopeTracker" /> 在稳态嵌套作用域与 Top-K 提取热路径上的零托管堆分配性能契约。
/// </summary>
[TestFixture]
[Category("PerformanceContract")]
[NonParallelizable]
public sealed class ExclusiveScopeAllocationContractTests
{
    /// <summary>验证预热后 <see cref="ExclusiveScopeTracker" /> 在嵌套作用域与 Top-K 拷贝稳态热路径上严格分配 0 字节。</summary>
    [Test]
    public void ExclusiveScopeTracker_SteadyStateNestedScopes_Should_AllocateZeroBytes()
    {
        var tracker = new ExclusiveScopeTracker();
        var top = new ExclusiveScopeFrameSample[4];

        for (var i = 0; i < 8; i++)
        {
            tracker.BeginFrame();
            using (tracker.BeginScope("outer"))
            {
                using (tracker.BeginScope("inner"))
                {
                }
            }

            _ = tracker.CopyTopExclusiveScopes(top);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            tracker.BeginFrame();
            using (tracker.BeginScope("outer"))
            {
                using (tracker.BeginScope("inner"))
                {
                }
            }

            _ = tracker.CopyTopExclusiveScopes(top);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero, "ExclusiveScopeTracker steady-state loop must allocate 0 bytes.");
    }
}
