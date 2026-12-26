// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Data;

/// <summary>
///     表示后台线程资源加载请求的当前状态，与 Godot 原生 <see cref="ResourceLoader.ThreadLoadStatus" /> 一一对应。
/// </summary>
public enum GodotThreadedLoadStatus
{
    /// <summary>资源路径无效或尚未发起加载请求。</summary>
    InvalidResource = 0,

    /// <summary>资源仍在后台线程加载中。</summary>
    InProgress = 1,

    /// <summary>资源加载失败。</summary>
    Failed = 2,

    /// <summary>资源已完成加载，可读取实例。</summary>
    Loaded = 3,
}
