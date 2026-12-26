// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Testing.Storage;

/// <summary>
///     Records one observed operation on <see cref="InMemoryStorage" />.
/// </summary>
/// <param name="Operation">The storage operation that was invoked.</param>
/// <param name="Key">The storage key or directory path associated with the operation, or an empty string when not applicable.</param>
/// <param name="IsAsync"><see langword="true" /> for asynchronous API calls; <see langword="false" /> for synchronous API calls.</param>
/// <param name="Faulted"><see langword="true" /> if an injected fault aborted the operation; otherwise <see langword="false" />.</param>
public readonly record struct StorageOperationRecord(StorageOperation Operation, string Key, bool IsAsync, bool Faulted);
