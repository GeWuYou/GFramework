// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Testing.Storage;

/// <summary>
///     Describes a pending operation on <see cref="InMemoryStorage" /> passed to fault-injection hooks.
/// </summary>
/// <param name="Operation">The storage operation being invoked.</param>
/// <param name="Key">The storage key or directory path associated with the operation, or an empty string when not applicable.</param>
/// <param name="IsAsync"><see langword="true" /> for asynchronous API calls; <see langword="false" /> for synchronous API calls.</param>
public readonly record struct StorageFaultContext(StorageOperation Operation, string Key, bool IsAsync);
