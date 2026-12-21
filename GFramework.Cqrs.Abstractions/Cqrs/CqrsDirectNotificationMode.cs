// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.ComponentModel;

namespace GFramework.Cqrs.Abstractions.Cqrs;

/// <summary>
///     Identifies the built-in notification dispatch strategy that a generated mediator may inline directly
///     without allocating a publish context or invoking an <c>INotificationPublisher</c> abstraction.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public enum CqrsDirectNotificationMode
{
    /// <summary>
    ///     No inline strategy is available; callers must delegate to the runtime <see cref="ICqrsRuntime.PublishAsync{TNotification}" /> path.
    /// </summary>
    None = 0,

    /// <summary>
    ///     Invoke handlers sequentially in registration order and stop on the first failure.
    /// </summary>
    Sequential = 1,

    /// <summary>
    ///     Start every handler and complete only after all handlers finish, aggregating multiple failures into an <see cref="System.AggregateException" />.
    /// </summary>
    TaskWhenAll = 2,
}
