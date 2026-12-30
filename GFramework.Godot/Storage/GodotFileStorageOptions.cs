// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Storage;

/// <summary>
///     配置 <see cref="GodotFileStorage" /> 的相对存储键根目录策略与诊断告警行为。
/// </summary>
public sealed record GodotFileStorageOptions
{
    /// <summary>
    ///     获取或设置裸相对存储键（不含 <c>user://</c>、<c>res://</c> 或根路径前缀）的解析根目录策略；
    ///     默认保持 <see cref="GodotRelativeKeyRoot.ProcessWorkingDirectory" /> 以维持 5.x SemVer 向后兼容。
    /// </summary>
    public GodotRelativeKeyRoot RelativeKeyRoot { get; init; } = GodotRelativeKeyRoot.ProcessWorkingDirectory;

    /// <summary>
    ///     获取或设置在 <see cref="RelativeKeyRoot" /> 为 <see cref="GodotRelativeKeyRoot.ProcessWorkingDirectory" />
    ///     且向裸相对键执行写入操作时，是否发出一次性告警提示迁移至 <c>user://</c> 或 <see cref="GodotFileStorage.ForUserData" />
    ///     （默认 <see langword="true" />）。
    /// </summary>
    public bool WarnOnProcessWorkingDirectoryWrite { get; init; } = true;

    /// <summary>
    ///     可选的内部告警输出委托，便于在无 Godot 原生运行时的托管单元测试中确定性断言告警行为。
    /// </summary>
    internal Action<string>? WarningSink
    {
        get;
        init;
    }
}
