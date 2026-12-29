// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using GFramework.Godot.Extensions;

namespace GFramework.Godot.Tests.Extensions;

/// <summary>
///     验证 v5.0 清理后的 <see cref="NodeExtensions" /> 公开 API 契约：确认遗留 <c>*X</c> 别名、直接打印辅助、
///     旧回调版 <c>WaitUntilReady(Action)</c> 与绕过暂停栈的 <c>Paused()</c> 均已移除，并保留现代安全辅助方法。
/// </summary>
[TestFixture]
[Category("Contract")]
public sealed class NodeExtensionsContractTests
{
    /// <summary>确认所有已弃用/移除的遗留扩展方法不再存在于 NodeExtensions 公开契约中。</summary>
    [Test]
    public void RemovedLegacyNodeExtensions_Should_NotExist()
    {
        var publicMethods = typeof(NodeExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Select(static method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        string[] removedNames =
        [
            "QueueFreeX",
            "FreeX",
            "WaitUntilReady",
            "Paused",
            "FindChildX",
            "AddChildXAsync",
            "GetParentX",
            "GetRootNodeX",
            "LogNodePath",
            "PrintTreeX",
        ];

        Assert.Multiple(() =>
        {
            foreach (var name in removedNames)
            {
                Assert.That(publicMethods, Does.Not.Contain(name), $"Legacy method '{name}' should be removed in v5.0.");
            }
        });
    }

    /// <summary>确认保留的现代安全与异步节点扩展方法均存在于 NodeExtensions 中。</summary>
    [Test]
    public void RetainedSafeNodeExtensions_Should_RemainAvailable()
    {
        var publicMethods = typeof(NodeExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Select(static method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        string[] retainedNames =
        [
            "WaitUntilReadyAsync",
            "IsValidNode",
            "IsInvalidNode",
            "SetInputAsHandled",
            "GetOrCreateNode",
            "ForEachChild",
            "DisableInput",
            "EnableInput",
            "SafeCallDeferred",
            "OfType",
        ];

        Assert.Multiple(() =>
        {
            foreach (var name in retainedNames)
            {
                Assert.That(publicMethods, Does.Contain(name), $"Modern helper '{name}' should remain available.");
            }
        });
    }

    /// <summary>验证取消等待就绪完成源时保留调用方的精确 CancellationToken。</summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task CancelWaitCompletion_Should_PreserveCallerCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await cts.CancelAsync().ConfigureAwait(false);

        NodeExtensions.CancelWaitCompletion(tcs, cts.Token);

        var exception = await Assert.ThrowsAsync<TaskCanceledException>(
            async () => await tcs.Task.ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(exception?.CancellationToken, Is.EqualTo(cts.Token));
    }
}
