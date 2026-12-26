// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace GFramework.Core.Events;

/// <summary>A standalone synchronous event retaining instance targets weakly.</summary>
/// <typeparam name="T">Notification type.</typeparam>
/// <param name="statistics">Optional statistics for this local event.</param>
/// <remarks>
///     <para>
///         A live target continues receiving notifications even if its temporary delegate is collected.
///         Holding a token does not keep an instance target alive. Static callbacks remain until explicitly detached.
///     </para>
///     <para>
///         When <see cref="RuntimeFeature.IsDynamicCodeSupported" /> is <see langword="true" />, instance registrations
///         build and cache an open invoker (<c>Action&lt;object, T&gt;</c>) once during <see cref="Register" />, and
///         <see cref="Trigger" /> reuses pooled or stack-local snapshot storage so steady-state publication allocates
///         zero bytes per listener. When dynamic code is unavailable (such as NativeAOT) or an open invoker cannot be
///         created for the target method, <see cref="Trigger" /> falls back to binding
///         <c>MethodInfo.CreateDelegate&lt;Action&lt;T&gt;&gt;(target)</c> directly without dynamic generic instantiation.
///     </para>
/// </remarks>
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
        InvocationSnapshot singleSnapshot = default;
        InvocationSnapshot[]? pooledSnapshot = null;
        var liveCount = 0;

        try
        {
            lock (_gate)
            {
                var count = _registrations.Count;
                if (count == 1)
                {
                    if (_registrations[0].TryCaptureInvocation(out singleSnapshot))
                    {
                        liveCount = 1;
                    }
                    else
                    {
                        _registrations.Clear();
                    }
                }
                else if (count > 1)
                {
                    liveCount = CapturePooledSnapshotsLocked(count, out pooledSnapshot);
                }

                UpdateStatistics();
            }

            statistics?.RecordPublish(typeof(T).Name);
            if (pooledSnapshot is null)
            {
                if (liveCount == 1)
                {
                    InvokeSnapshot(singleSnapshot, value);
                }

                return;
            }

            for (var i = 0; i < liveCount; i++)
            {
                InvokeSnapshot(pooledSnapshot[i], value);
            }
        }
        finally
        {
            if (pooledSnapshot is not null)
            {
                Array.Clear(pooledSnapshot, 0, liveCount);
                ArrayPool<InvocationSnapshot>.Shared.Return(pooledSnapshot, clearArray: false);
            }
        }
    }

    /// <summary>
    ///     Rents a pooled snapshot buffer and captures all live registrations while compacting collected entries.
    ///     Must be called while holding <see cref="_gate" />.
    /// </summary>
    private int CapturePooledSnapshotsLocked(int count, out InvocationSnapshot[] pooledSnapshot)
    {
        // Rent from the shared pool to keep multi-listener steady-state Trigger allocation-free;
        // written slots are cleared in Trigger's finally block so collected targets are never rooted in the pool.
        pooledSnapshot = ArrayPool<InvocationSnapshot>.Shared.Rent(count);
        var writeIndex = 0;
        var liveCount = 0;
        for (var i = 0; i < count; i++)
        {
            var entry = _registrations[i];
            if (entry.TryCaptureInvocation(out var invocation))
            {
                _registrations[writeIndex++] = entry;
                pooledSnapshot[liveCount++] = invocation;
            }
        }

        if (writeIndex < count)
        {
            _registrations.RemoveRange(writeIndex, count - writeIndex);
        }

        return liveCount;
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

    /// <summary>Executes one captured listener snapshot and updates delivery statistics.</summary>
    private void InvokeSnapshot(InvocationSnapshot snapshot, T value)
    {
        try
        {
            snapshot.Invoke(value);
            statistics?.RecordHandle();
        }
        catch
        {
            statistics?.RecordFailure();
            throw;
        }
    }

    private readonly struct InvocationSnapshot
    {
        private readonly Action<object, T>? _openInvoker;
        private readonly object? _target;
        private readonly Action<T>? _directHandler;

        /// <summary>Creates a snapshot for a static or directly bound delegate.</summary>
        /// <param name="directHandler">Bound callback delegate.</param>
        public InvocationSnapshot(Action<T> directHandler)
        {
            _directHandler = directHandler;
        }

        /// <summary>Creates a zero-allocation snapshot pairing a cached open invoker with a live target.</summary>
        /// <param name="openInvoker">Cached open instance invoker.</param>
        /// <param name="target">Temporarily rooted live listener instance.</param>
        public InvocationSnapshot(Action<object, T> openInvoker, object target)
        {
            _openInvoker = openInvoker;
            _target = target;
        }

        /// <summary>Invokes the captured live listener synchronously.</summary>
        /// <param name="value">Notification value.</param>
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
        /// <param name="handler">Single-target callback delegate to observe.</param>
        public Registration(Action<T> handler)
        {
            _method = handler.Method;
            if (handler.Target is { } target)
            {
                _target = new WeakReference<object>(target);

                // Build and cache the open instance invoker once at registration time when dynamic code is available
                // so steady-state Trigger avoids per-listener delegate allocation without pinning collectible assemblies
                // in a static dictionary. Under NativeAOT, skip dynamic generic instantiation and bind on demand.
                if (RuntimeFeature.IsDynamicCodeSupported)
                {
                    _openInvoker = TryBuildOpenInvoker(_method);
                }
            }
            else
            {
                _staticHandler = handler;
            }
        }

        /// <summary>Whether the target still exists or the callback is static.</summary>
        public bool IsAlive => _staticHandler is not null || _target!.TryGetTarget(out _);

        /// <summary>Temporarily root a live instance during the current publication.</summary>
        /// <param name="snapshot">Invocation snapshot ready for synchronous dispatch when <see langword="true" /> is returned.</param>
        /// <returns><see langword="true" /> when the target is alive or static; otherwise <see langword="false" />.</returns>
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

            // NativeAOT / fallback path: bind the live target directly without dynamic generic instantiation.
            snapshot = new InvocationSnapshot(_method.CreateDelegate<Action<T>>(target));
            return true;
        }

        /// <summary>Compare method and target identity for explicit callback removal.</summary>
        /// <param name="handler">Callback delegate to compare against this registration.</param>
        /// <returns><see langword="true" /> when both method and target match.</returns>
        public bool Matches(Action<T> handler) => _method == handler.Method &&
            (handler.Target is null ? _staticHandler is not null :
                _target is not null && _target.TryGetTarget(out var target) && ReferenceEquals(target, handler.Target));

        /// <summary>
        ///     Builds a cached open instance invoker for a reference-type instance callback when dynamic code is supported.
        /// </summary>
        [UnconditionalSuppressMessage(
            "AOT",
            "IL3050:RequiresDynamicCode",
            Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported; NativeAOT falls back to MethodInfo.CreateDelegate<Action<T>>(target) without dynamic generic instantiation.")]
        [UnconditionalSuppressMessage(
            "Trimming",
            "IL2060:MakeGenericMethod",
            Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported; CreateOpenInvokerCore<TTarget> has no trimming annotations and the target type and method are already rooted by the live Action<T> delegate passed to Register.")]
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
            catch (Exception exception) when (exception is ArgumentException
                                                  or InvalidOperationException
                                                  or NotSupportedException
                                                  or MemberAccessException
                                                  or TargetInvocationException)
            {
                return null;
            }
        }

        /// <summary>Creates a strongly typed open delegate wrapper for a reference-type listener target.</summary>
        private static Action<object, T> CreateOpenInvokerCore<TTarget>(MethodInfo method)
            where TTarget : class
        {
            var openDelegate = method.CreateDelegate<Action<TTarget, T>>();
            return (target, value) => openDelegate((TTarget)target, value);
        }
    }
}
