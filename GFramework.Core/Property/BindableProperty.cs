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
#if NET9_0_OR_GREATER
    // net9.0 及以上目标使用专用 Lock，以满足分析器对专用同步原语的建议。
    private readonly System.Threading.Lock _lock = new();
#else
    // net8.0 目标仍回退到 object 锁，以保持多目标编译兼容性。
    private readonly object _lock = new();
#endif

    /// <summary>
    ///     属性值变化事件回调委托，当属性值发生变化时被调用
    /// </summary>
    private Action<T>? _mOnValueChanged;

    /// <summary>
    ///     存储属性实际值的受保护字段
    /// </summary>
    protected T MValue = defaultValue;

    /// <summary>
    ///     默认比较委托实例，统一基于 <see cref="EqualityComparer{T}.Default" />，使直接调用公开比较器与属性写入快路径保持完全一致的相等语义。
    /// </summary>
    private static readonly Func<T, T, bool> DefaultComparer = static (a, b) => EqualityComparer<T>.Default.Equals(a, b);

    /// <summary>
    ///     获取或设置属性值比较器，默认使用 <see cref="EqualityComparer{T}.Default" /> 进行相等性比较
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0018",
        Justification = "The public comparison policy is intentionally stored per closed property value type; moving it changes both API and state isolation.")]
    public static Func<T, T, bool> Comparer { get; set; } = DefaultComparer;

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
                var comparer = Comparer;
                if (ReferenceEquals(comparer, DefaultComparer))
                {
                    if (EqualityComparer<T>.Default.Equals(value, MValue))
                        return;
                }
                else
                {
                    // 使用 default(T) 替代 null 比较，避免 SonarQube 警告
                    if (EqualityComparer<T>.Default.Equals(value, default!) &&
                        EqualityComparer<T>.Default.Equals(MValue, default!))
                        return;

                    // 若新值与旧值相等则不执行后续操作
                    if (!EqualityComparer<T>.Default.Equals(value, default!) && comparer(value, MValue))
                        return;
                }

                SetValue(value);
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
    ///     注册属性值变化事件回调，并立即调用回调函数传递当前值
    /// </summary>
    /// <param name="action">属性值变化时的回调函数</param>
    /// <returns>可用于取消注册的接口</returns>
    public IDisposable RegisterWithInitValue(Action<T> action)
    {
        T currentValue;
        lock (_lock)
        {
            currentValue = MValue;
        }

        action(currentValue);
        return Register(action);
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
    ///     设置自定义比较器
    /// </summary>
    /// <param name="comparer">用于比较两个值是否相等的函数</param>
    /// <returns>当前可绑定属性实例</returns>
    public BindableProperty<T> WithComparer(Func<T, T, bool> comparer)
    {
        Comparer = comparer;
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
}
