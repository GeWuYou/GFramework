// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Networking.Steam.Storage;

/// <summary>
///     描述 Steam Cloud（Remote Storage）中单个文件的元数据。
/// </summary>
/// <param name="Name">Steam Cloud 文件相对路径名称。</param>
/// <param name="SizeBytes">文件大小（字节）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SteamCloudFileInfo(string Name, int SizeBytes);
