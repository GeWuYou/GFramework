// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.Property;
using GFramework.Core.Events;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.Property;

/// <summary>
///     可绑定属性类，用于实现数据绑定功能
///     线程安全：所有公共方法都是线程安全的
/// </summary>
/// <typeparam name="T">属性值的类型</typeparam>
/// <param name="defaultValue">属性的默认值</param>
/// <param name="observerLogger">Diagnostics for committed-value observers; failures are isolated and default to Trace.</param>
public class BindableProperty<T>(T defaultValue = default!, ILogger? observerLogger = null) : IBindableProperty<T>
{
    /// <summary>
    ///     用于保护委托链和值访问的同步原语
    /// </summary>
    private readonly System.Threading.Lock _lock = new();

    /// <summary>
    ///     属性值变化事件回调委托，当属性值发生变化时被调用
    /// </summary>
    private Action<T>? _mOnValueChanged;

    /// <summary>
    ///     在 <see cref="RegisterWithInitValue" /> 初始回调执行期间用于追踪并发写入的临时列表；稳态下保持为 <see langword="null" /> 以免额外分配。
    /// </summary>
    private List<PendingRegistration>? _pendingRegistrations;

    /// <summary>
    ///     实例级自定义比较器；未通过 <see cref="WithComparer" /> 配置时为 <see langword="null" />。
    /// </summary>
    private Func<T, T, bool>? _instanceComparer;

    /// <summary>
    ///     存储属性实际值的受保护字段
    /// </summary>
    protected T MValue = defaultValue;

    /// <summary>
    ///     获取或设置属性值，当值发生变化时会触发注册的回调事件
    /// </summary>
    public T Value
    {
        get => GetValue();
        set
        {
            Action<T>? callback = null;

            lock (_lock)
            {
                if (_instanceComparer is null)
                {
                    if (EqualityComparer<T>.Default.Equals(value, MValue))
                        return;
                }
                else
                {
                    if (value is null && MValue is null)
                        return;

                    if (_instanceComparer(value, MValue))
                        return;
                }

                SetValue(value);
                if (_pendingRegistrations is { Count: > 0 } pendingRegistrations)
                {
                    for (var i = 0; i < pendingRegistrations.Count; i++)
                    {
                        var pending = pendingRegistrations[i];
                        pending.LatestValue = value;
                        pending.HasLatest = true;
                    }
                }

                callback = _mOnValueChanged;
            }

            // 在锁外调用回调，避免死锁
            ObserverNotification.Notify(callback, value, observerLogger);
        }
    }

    /// <summary>
    ///     直接设置属性值而不触发事件
    /// </summary>
    /// <param name="newValue">新的属性值</param>
    public void SetValueWithoutEvent(T newValue)
    {
        lock (_lock)
        {
            MValue = newValue;
        }
    }

    /// <summary>
    ///     实现IEasyEvent接口的注册方法，将无参事件转换为有参事件处理
    /// </summary>
    /// <param name="onEvent">无参事件回调</param>
    /// <returns>可用于取消注册的接口</returns>
    IDisposable IEvent.Register(Action onEvent)
    {
        return Register(Action);

        void Action(T _)
        {
            onEvent();
        }
    }

    /// <summary>
    ///     注册属性值变化事件回调
    /// </summary>
    /// <param name="onValueChanged">属性值变化时的回调函数</param>
    /// <returns>可用于取消注册的接口</returns>
    public IDisposable Register(Action<T> onValueChanged)
    {
        lock (_lock)
        {
            _mOnValueChanged += onValueChanged;
        }

        return new BindablePropertyUnRegister<T>(this, onValueChanged);
    }

    /// <summary>
    ///     注册属性值变化事件回调，并立即调用回调函数传递当前值。
    ///     若初始回调执行期间发生并发写入，会在正式注册后补发最新值以防止更新丢失。
    /// </summary>
    /// <param name="action">属性值变化时的回调函数</param>
    /// <returns>可用于取消注册的接口</returns>
    public IDisposable RegisterWithInitValue(Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        var pending = new PendingRegistration();
        T currentValue;
        lock (_lock)
        {
            currentValue = MValue;
            (_pendingRegistrations ??= []).Add(pending);
        }

        try
        {
            action(currentValue);
        }
        catch
        {
            lock (_lock)
            {
                _pendingRegistrations?.Remove(pending);
            }

            throw;
        }

        // 保持 pending 挂接状态直到所有并发写入按序排空，随后在同一锁内原子切换为正式订阅，防止较早的重放值晚于新实时通知到达。
        while (true)
        {
            T nextValue;
            lock (_lock)
            {
                if (!pending.HasLatest)
                {
                    _pendingRegistrations?.Remove(pending);
                    _mOnValueChanged += action;
                    break;
                }

                nextValue = pending.LatestValue;
                pending.HasLatest = false;
            }

            try
            {
                action(nextValue);
            }
            catch
            {
                lock (_lock)
                {
                    _pendingRegistrations?.Remove(pending);
                }

                throw;
            }
        }

        return new BindablePropertyUnRegister<T>(this, action);
    }

    /// <summary>
    ///     取消注册属性值变化事件回调
    /// </summary>
    /// <param name="onValueChanged">要取消注册的回调函数</param>
    public void UnRegister(Action<T> onValueChanged)
    {
        lock (_lock)
        {
            _mOnValueChanged -= onValueChanged;
        }
    }

    /// <summary>
    ///     为当前属性实例设置自定义比较器，不影响其他 <see cref="BindableProperty{T}" /> 实例。
    /// </summary>
    /// <param name="comparer">用于比较两个值是否相等的函数</param>
    /// <returns>当前可绑定属性实例</returns>
    /// <exception cref="ArgumentNullException"><paramref name="comparer" /> 为 <see langword="null" />。</exception>
    public BindableProperty<T> WithComparer(Func<T, T, bool> comparer)
    {
        ArgumentNullException.ThrowIfNull(comparer);
        lock (_lock)
        {
            _instanceComparer = comparer;
        }

        return this;
    }

    /// <summary>
    ///     设置属性值的虚方法，可在子类中重写
    /// </summary>
    /// <param name="newValue">新的属性值</param>
    protected virtual void SetValue(T newValue)
    {
        MValue = newValue;
    }

    /// <summary>
    ///     获取属性值的虚方法，可在子类中重写
    /// </summary>
    /// <returns>当前属性值</returns>
    protected virtual T GetValue()
    {
        lock (_lock)
        {
            return MValue;
        }
    }

    /// <summary>
    ///     返回属性值的字符串表示形式
    /// </summary>
    /// <returns>属性值的字符串表示</returns>
    public override string ToString()
    {
        return Value?.ToString() ?? string.Empty;
    }

    /// <summary>
    ///     追踪 <see cref="RegisterWithInitValue" /> 初始回调执行期间并发写入的最新已提交值。
    /// </summary>
    private sealed class PendingRegistration
    {
        /// <summary>指示自上次读取以来是否捕获到新的已提交写入。</summary>
        internal bool HasLatest;

        /// <summary>最近一次并发写入提交的值，仅在 <see cref="HasLatest" /> 为 <see langword="true" /> 时有效。</summary>
        internal T LatestValue = default!;
    }
}
