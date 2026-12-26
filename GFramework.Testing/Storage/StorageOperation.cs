// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Testing.Storage;

/// <summary>
///     Identifies the storage operation being executed on <see cref="InMemoryStorage" /> for fault injection
///     and operation recording.
/// </summary>
public enum StorageOperation
{
    /// <summary>
    ///     Key existence check (<c>Exists</c> / <c>ExistsAsync</c>).
    /// </summary>
    Exists,

    /// <summary>
    ///     Typed value read (<c>Read</c> / <c>ReadAsync</c>).
    /// </summary>
    Read,

    /// <summary>
    ///     Typed value write (<c>Write</c> / <c>WriteAsync</c>).
    /// </summary>
    Write,

    /// <summary>
    ///     Key deletion (<c>Delete</c> / <c>DeleteAsync</c>).
    /// </summary>
    Delete,

    /// <summary>
    ///     Child directory enumeration (<c>ListDirectoriesAsync</c>).
    /// </summary>
    ListDirectories,

    /// <summary>
    ///     Child file enumeration (<c>ListFilesAsync</c>).
    /// </summary>
    ListFiles,

    /// <summary>
    ///     Directory existence check (<c>DirectoryExistsAsync</c>).
    /// </summary>
    DirectoryExists,

    /// <summary>
    ///     Directory creation (<c>CreateDirectoryAsync</c>).
    /// </summary>
    CreateDirectory,

    /// <summary>
    ///     Raw lossless snapshot read (<c>ReadSnapshotAsync</c>).
    /// </summary>
    ReadSnapshot,

    /// <summary>
    ///     Snapshot deserialization (<c>DeserializeSnapshot</c>).
    /// </summary>
    DeserializeSnapshot,

    /// <summary>
    ///     Raw lossless snapshot write (<c>WriteSnapshotAsync</c>).
    /// </summary>
    WriteSnapshot,

    /// <summary>
    ///     Atomic exclusive snapshot creation (<c>TryCreateSnapshotAsync</c>).
    /// </summary>
    TryCreateSnapshot,
}
