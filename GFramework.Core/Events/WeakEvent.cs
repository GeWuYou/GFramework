// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;

namespace GFramework.Core.Events;

/// <summary>A standalone synchronous event retaining instance targets weakly.</summary>
/// <typeparam name="T">Notification type.</typeparam>
/// <param name="statistics">Optional statistics for this local event.</param>
/// <remarks>A live target continues receiving notifications even if its temporary delegate is collected.
/// Holding a token does not keep an instance target alive. Static callbacks remain until explicitly detached.</remarks>
public sealed class WeakEvent<T>(EventStatistics? statistics = null)
{
#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _gate = new();
#else
    private readonly object _gate = new();
#endif
    private readonly List<Registration> _registrations = [];

    /// <summary>Optional local statistics, keyed by the notification type name.</summary>
    public EventStatistics? Statistics => statistics;

    /// <summary>Register a weak instance target or a strongly held static callback.</summary>
    /// <param name="handler">Callback, including optional multicast delegates.</param>
    /// <returns>An idempotent token which does not root instance targets.</returns>
    public IDisposable Register(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        var entries = handler.GetInvocationList().Cast<Action<T>>().Select(value => new Registration(value)).ToArray();
        lock (_gate)
        {
            _registrations.AddRange(entries);
            UpdateStatistics();
        }
        return new Subscription(() =>
        {
            lock (_gate)
            {
                foreach (var entry in entries)
                    _registrations.Remove(entry);
                UpdateStatistics();
            }
        });
    }

    /// <summary>Detach matching callbacks and prune expired instance targets.</summary>
    /// <param name="handler">Callback to detach.</param>
    public void UnRegister(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        var callbacks = handler.GetInvocationList().Cast<Action<T>>().ToArray();
        lock (_gate)
        {
            _registrations.RemoveAll(entry => callbacks.Any(entry.Matches) || !entry.IsAlive);
            UpdateStatistics();
        }
    }

    /// <summary>Publish to a live snapshot on the current thread; observer errors propagate.</summary>
    /// <param name="value">Notification value.</param>
    public void Trigger(T value)
    {
        InvocationSnapshot[] snapshot;
        var liveCount = 0;
        lock (_gate)
        {
            var count = _registrations.Count;
            snapshot = count > 0 ? new InvocationSnapshot[count] : [];
            var writeIndex = 0;
            for (var i = 0; i < count; i++)
            {
                var entry = _registrations[i];
                if (entry.TryCaptureInvocation(out var invocation))
                {
                    _registrations[writeIndex++] = entry;
                    snapshot[liveCount++] = invocation;
                }
            }

            if (writeIndex < count)
            {
                _registrations.RemoveRange(writeIndex, count - writeIndex);
            }

            UpdateStatistics();
        }

        statistics?.RecordPublish(typeof(T).Name);
        for (var i = 0; i < liveCount; i++)
        {
            try
            {
                snapshot[i].Invoke(value);
                statistics?.RecordHandle();
            }
            catch { statistics?.RecordFailure(); throw; }
        }
    }

    /// <summary>Remove registrations whose instance targets have been collected.</summary>
    public void Cleanup()
    {
        lock (_gate)
        {
            _registrations.RemoveAll(entry => !entry.IsAlive);
            UpdateStatistics();
        }
    }

    /// <summary>Update the local count while registry mutations remain serialized.</summary>
    private void UpdateStatistics() => statistics?.UpdateListenerCount(typeof(T).Name, _registrations.Count);

    private readonly struct InvocationSnapshot
    {
        private readonly Action<object, T>? _openInvoker;
        private readonly object? _target;
        private readonly Action<T>? _directHandler;

        public InvocationSnapshot(Action<T> directHandler)
        {
            _directHandler = directHandler;
        }

        public InvocationSnapshot(Action<object, T> openInvoker, object target)
        {
            _openInvoker = openInvoker;
            _target = target;
        }

        public void Invoke(T value)
        {
            if (_directHandler is not null)
            {
                _directHandler(value);
                return;
            }

            _openInvoker!(_target!, value);
        }
    }

    /// <summary>Store method identity separately from the weak target so a transient delegate is not the lifetime anchor.</summary>
    private sealed class Registration
    {
        private static readonly MethodInfo OpenInvokerBuilderDefinition =
            typeof(Registration).GetMethod(nameof(CreateOpenInvokerCore), BindingFlags.NonPublic | BindingFlags.Static)!;

        private readonly MethodInfo _method;
        private readonly WeakReference<object>? _target;
        private readonly Action<object, T>? _openInvoker;
        private readonly Action<T>? _staticHandler;

        /// <summary>Record callback metadata without rooting instance targets.</summary>
        public Registration(Action<T> handler)
        {
            _method = handler.Method;
            if (handler.Target is { } target)
            {
                _target = new WeakReference<object>(target);
                // 在注册阶段一次性构建开放实例调用器，消除每次 Trigger 热路径上的反射与委托分配，
                // 且将调用器随 Registration 生命周期回收，不通过静态字典钉死可回收程序集。
                _openInvoker = TryBuildOpenInvoker(_method);
            }
            else
            {
                _staticHandler = handler;
            }
        }

        /// <summary>Whether the target still exists or the callback is static.</summary>
        public bool IsAlive => _staticHandler is not null || _target!.TryGetTarget(out _);

        /// <summary>Temporarily root a live instance during the current publication.</summary>
        public bool TryCaptureInvocation(out InvocationSnapshot snapshot)
        {
            if (_staticHandler is not null)
            {
                snapshot = new InvocationSnapshot(_staticHandler);
                return true;
            }

            if (!_target!.TryGetTarget(out var target))
            {
                snapshot = default;
                return false;
            }

            if (_openInvoker is not null)
            {
                snapshot = new InvocationSnapshot(_openInvoker, target);
                return true;
            }

            snapshot = new InvocationSnapshot(_method.CreateDelegate<Action<T>>(target));
            return true;
        }

        /// <summary>Compare method and target identity for explicit callback removal.</summary>
        public bool Matches(Action<T> handler) => _method == handler.Method &&
            (handler.Target is null ? _staticHandler is not null :
                _target is not null && _target.TryGetTarget(out var target) && ReferenceEquals(target, handler.Target));

        private static Action<object, T>? TryBuildOpenInvoker(MethodInfo method)
        {
            var declaringType = method.DeclaringType;
            if (declaringType is null || declaringType.IsValueType || method.IsStatic)
            {
                return null;
            }

            try
            {
                return (Action<object, T>)OpenInvokerBuilderDefinition
                    .MakeGenericMethod(declaringType)
                    .Invoke(null, [method])!;
            }
            catch
            {
                return null;
            }
        }

        private static Action<object, T> CreateOpenInvokerCore<TTarget>(MethodInfo method)
            where TTarget : class
        {
            var openDelegate = method.CreateDelegate<Action<TTarget, T>>();
            return (target, value) => openDelegate((TTarget)target, value);
        }
    }
}
