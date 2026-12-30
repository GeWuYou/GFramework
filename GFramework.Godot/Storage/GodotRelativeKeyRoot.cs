// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Storage;

/// <summary>
///     定义 <see cref="GodotFileStorage" /> 解析不带 <c>user://</c>、<c>res://</c> 或盘符/根前缀的相对存储键时的根目录策略。
/// </summary>
public enum GodotRelativeKeyRoot
{
    /// <summary>
    ///     沿用 5.x 历史行为，将裸相对键按进程当前工作目录（<see cref="System.IO.Path.GetFullPath(string)" />）解析。
    ///     写入操作默认发出一次性告警提示改用 <c>user://</c> 或 <see cref="UserData" />。
    /// </summary>
    ProcessWorkingDirectory = 0,

    /// <summary>
    ///     自动将裸相对键归属到 Godot <c>user://</c> 用户数据目录下（例如 <c>"save.json"</c> 解析为 <c>"user://save.json"</c>），
    ///     防止非隔离运行误写进程工作目录。
    /// </summary>
    UserData = 1,

    /// <summary>
    ///     拒绝任何缺少 <c>user://</c>、<c>res://</c> 或根路径前缀的裸相对键并抛出 <see cref="ArgumentException" />，
    ///     适合严格校验持久化键规范的宿主环境。
    /// </summary>
    Reject = 2,
}
