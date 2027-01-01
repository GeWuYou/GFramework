// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     统一的 UI 订阅生命周期作用域：自动回收托管事件、属性绑定与视口尺寸回调，
///     既支持一次性节点的 <see cref="Attach(Node)" />（退树即释放），也支持保留型弹窗的
///     <see cref="BindToTreeLifecycle(Node)" />（退树自动解绑、重新入树自动恢复可重绑订阅，根除漏反订阅与保留视图失效缺陷）。
/// </summary>
public sealed class UiSubscriptionScope : IDisposable
{
    private readonly List<IDisposable> _handles = [];
    private readonly List<Func<IDisposable>> _rebindableFactories = [];
    private readonly List<IDisposable> _rebindableHandles = [];
    private Action? _detachNodeHooks;
    private int _activationGeneration;
    private bool _active = true;
    private bool _disposed;

    /// <summary>获取当前已注册的普通一次性句柄数量。</summary>
    public int HandleCount => _handles.Count;

    /// <summary>获取当前已注册的可重绑订阅工厂数量。</summary>
    public int RebindableCount => _rebindableFactories.Count;

    /// <summary>获取当前作用域是否处于已激活绑定状态。</summary>
    public bool IsActive => _active && !_disposed;

    /// <summary>注册一个随作用域释放或退树自动销毁的 <see cref="IDisposable" /> 句柄。</summary>
    /// <param name="handle">待托管句柄。</param>
    /// <returns>当前作用域以便链式调用。</returns>
    public UiSubscriptionScope Add(IDisposable handle)
    {
        ArgumentNullException.ThrowIfNull(handle);
        if (_disposed)
        {
            handle.Dispose();
            return this;
        }

        _handles.Add(handle);
        return this;
    }

    /// <summary>注册一个释放时执行的反订阅委托。</summary>
    /// <param name="unsubscribe">反订阅动作。</param>
    /// <returns>当前作用域以便链式调用。</returns>
    public UiSubscriptionScope AddAction(Action unsubscribe)
    {
        ArgumentNullException.ThrowIfNull(unsubscribe);
        return Add(new ActionDisposable(unsubscribe));
    }

    /// <summary>
    ///     注册一个支持退树解绑、重新入树自动重绑的订阅工厂（推荐用于保留型弹窗中的语言切换、字号缩放与视口监听）。
    /// </summary>
    /// <param name="subscribeFactory">建立订阅并返回反订阅句柄的工厂委托。</param>
    /// <returns>当前作用域以便链式调用。</returns>
    public UiSubscriptionScope AddRebindable(Func<IDisposable> subscribeFactory)
    {
        ArgumentNullException.ThrowIfNull(subscribeFactory);
        if (_disposed)
        {
            return this;
        }

        if (!_active)
        {
            _rebindableFactories.Add(subscribeFactory);
            return this;
        }

        var generation = _activationGeneration;
        var handle = subscribeFactory();
        if (_disposed)
        {
            handle.Dispose();
            return this;
        }

        _rebindableFactories.Add(subscribeFactory);
        if (!_active || _activationGeneration != generation)
        {
            handle.Dispose();
            return this;
        }

        _rebindableHandles.Add(handle);
        return this;
    }

    /// <summary>
    ///     注册一对成对的订阅与反订阅委托，在退树时自动执行 <paramref name="unsubscribe" />、
    ///     再次入树时自动执行 <paramref name="subscribe" />，免去调用方手写临时 <see cref="IDisposable" /> 包装类。
    /// </summary>
    /// <param name="subscribe">建立订阅的委托。</param>
    /// <param name="unsubscribe">撤销订阅的委托。</param>
    /// <returns>当前作用域以便链式调用。</returns>
    public UiSubscriptionScope AddRebindableAction(Action subscribe, Action unsubscribe)
    {
        ArgumentNullException.ThrowIfNull(subscribe);
        ArgumentNullException.ThrowIfNull(unsubscribe);
        return AddRebindable(() =>
        {
            subscribe();
            return new ActionDisposable(unsubscribe);
        });
    }

    /// <summary>临时解绑所有活跃的可重绑订阅（保留工厂清单以便稍后调用 <see cref="Rebind" /> 恢复）。</summary>
    public void DetachActive()
    {
        if (!_active)
        {
            return;
        }

        _active = false;
        _activationGeneration++;
        List<Exception>? errors = null;
        DisposeList(_rebindableHandles, ref errors);
        DisposeList(_handles, ref errors);
        ThrowIfAny(errors);
    }

    /// <summary>重新激活所有通过 <see cref="AddRebindable" /> 注册的订阅（若已激活则忽略）。</summary>
    public void Rebind()
    {
        if (_disposed || _active)
        {
            return;
        }

        var generation = ++_activationGeneration;
        _active = true;
        try
        {
            for (var i = 0; i < _rebindableFactories.Count; i++)
            {
                var handle = _rebindableFactories[i]();
                if (_disposed || !_active || _activationGeneration != generation)
                {
                    handle.Dispose();
                    return;
                }

                _rebindableHandles.Add(handle);
            }
        }
        catch
        {
            _active = false;
            _activationGeneration++;
            List<Exception>? cleanupErrors = null;
            DisposeList(_rebindableHandles, ref cleanupErrors);
            throw;
        }
    }

    /// <summary>将作用域一次性绑定到节点退树事件（<c>TreeExiting</c> 触发时永久释放所有订阅）。</summary>
    /// <param name="node">宿主节点。</param>
    /// <returns>当前作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Hooks live Godot Node TreeExiting signal.")]
    public UiSubscriptionScope Attach(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (_disposed)
        {
            return this;
        }

        ClearNodeHooks();
        void OnExiting() => Dispose();
        node.TreeExiting += OnExiting;
        _detachNodeHooks = () =>
        {
            if (GodotObject.IsInstanceValid(node))
            {
                node.TreeExiting -= OnExiting;
            }
        };
        return this;
    }

    /// <summary>
    ///     将作用域绑定到保留型节点的完整进/退树生命周期：<c>TreeExiting</c> 时自动解绑、
    ///     再次 <c>TreeEntered</c> 时自动恢复所有可重绑订阅。
    /// </summary>
    /// <param name="node">宿主节点。</param>
    /// <returns>当前作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Hooks live Godot Node TreeEntered/TreeExiting signals.")]
    public UiSubscriptionScope BindToTreeLifecycle(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (_disposed)
        {
            return this;
        }

        ClearNodeHooks();
        void OnEntered() => Rebind();
        void OnExiting() => DetachActive();
        node.TreeEntered += OnEntered;
        node.TreeExiting += OnExiting;
        _detachNodeHooks = () =>
        {
            if (GodotObject.IsInstanceValid(node))
            {
                node.TreeEntered -= OnEntered;
                node.TreeExiting -= OnExiting;
            }
        };

        if (!node.IsInsideTree() && _active)
        {
            DetachActive();
        }

        return this;
    }

    /// <summary>以可重绑方式监听控件与所属视口的尺寸变更事件，退树自动解绑。</summary>
    /// <param name="control">目标控件。</param>
    /// <param name="onResized">尺寸变化回调。</param>
    /// <returns>当前作用域。</returns>
    [ExcludeFromCodeCoverage(Justification = "Hooks live Godot Control.Resized and Viewport.SizeChanged signals.")]
    public UiSubscriptionScope OnViewportResized(Control control, Action onResized)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(onResized);
        return AddRebindable(() =>
        {
            control.Resized += onResized;
            var viewport = control.GetViewport();
            if (viewport is not null && GodotObject.IsInstanceValid(viewport))
            {
                viewport.SizeChanged += onResized;
            }

            return new ActionDisposable(() =>
            {
                if (GodotObject.IsInstanceValid(control))
                {
                    control.Resized -= onResized;
                }

                if (viewport is not null && GodotObject.IsInstanceValid(viewport))
                {
                    viewport.SizeChanged -= onResized;
                }
            });
        });
    }

    /// <summary>永久释放当前作用域托管的所有句柄、可重绑工厂与节点钩子。</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _active = false;
        _activationGeneration++;
        List<Exception>? errors = null;
        try
        {
            ClearNodeHooks();
        }
        catch (Exception ex)
        {
            errors ??= [];
            errors.Add(ex);
        }

        DisposeList(_rebindableHandles, ref errors);
        DisposeList(_handles, ref errors);
        _rebindableFactories.Clear();
        ThrowIfAny(errors);
    }

    private void ClearNodeHooks()
    {
        var detach = _detachNodeHooks;
        _detachNodeHooks = null;
        detach?.Invoke();
    }

    private static void DisposeList(List<IDisposable> list, ref List<Exception>? errors)
    {
        for (var i = list.Count - 1; i >= 0; i--)
        {
            try
            {
                list[i].Dispose();
            }
            catch (Exception ex)
            {
                errors ??= [];
                errors.Add(ex);
            }
        }

        list.Clear();
    }

    private static void ThrowIfAny(List<Exception>? errors)
    {
        if (errors is null || errors.Count == 0)
        {
            return;
        }

        if (errors.Count == 1)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(errors[0]).Throw();
        }

        throw new AggregateException("One or more UI subscriptions failed during cleanup.", errors);
    }
}
