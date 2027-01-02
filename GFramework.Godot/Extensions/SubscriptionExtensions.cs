// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Core.Events;
using Godot;

namespace GFramework.Godot.Extensions;

/// <summary>Explicitly attach a subscription lifetime to a Godot node's current tree membership.</summary>
public static class SubscriptionExtensions
{
    /// <summary>Dispose a token on tree exit, or detach early through the returned token.</summary>
    /// <param name="subscription">Owned subscription.</param>
    /// <param name="node">Node whose current tree membership bounds the subscription.</param>
    /// <returns>A token that detaches both the node hook and the owned subscription once.</returns>
    public static IDisposable DisposeWhenNodeExits(this IDisposable subscription, Node node)
    {
        ArgumentNullException.ThrowIfNull(subscription);
        ArgumentNullException.ThrowIfNull(node);
        return DisposeWhenNodeExitsCore(
            subscription,
            () => GodotObject.IsInstanceValid(node),
            handler => node.TreeExiting += handler,
            handler => node.TreeExiting -= handler);
    }

    /// <summary>
    ///     纯托管节点退树订阅解绑核心（便于单元测试覆盖已释放节点的安全解绑路径）。
    /// </summary>
    /// <param name="subscription">待托管的订阅句柄。</param>
    /// <param name="isNodeValid">判定底层节点原生实例是否仍有效的谓词。</param>
    /// <param name="subscribe">挂载退树回调的委托。</param>
    /// <param name="unsubscribe">移除退树回调的委托。</param>
    /// <returns>可幂等释放的组合订阅句柄。</returns>
    internal static IDisposable DisposeWhenNodeExitsCore(
        IDisposable subscription,
        Func<bool> isNodeValid,
        Action<Action> subscribe,
        Action<Action> unsubscribe)
    {
        ArgumentNullException.ThrowIfNull(subscription);
        ArgumentNullException.ThrowIfNull(isNodeValid);
        ArgumentNullException.ThrowIfNull(subscribe);
        ArgumentNullException.ThrowIfNull(unsubscribe);

        if (!isNodeValid())
        {
            subscription.Dispose();
            return new Subscription(static () => { });
        }

        Subscription? lifetime = null;
        void Detach() => lifetime!.Dispose();
        Action detach = Detach;
        lifetime = new Subscription(() =>
        {
            try
            {
                if (isNodeValid())
                {
                    unsubscribe(detach);
                }
            }
            finally
            {
                subscription.Dispose();
            }
        });
        subscribe(detach);
        return lifetime;
    }
}
