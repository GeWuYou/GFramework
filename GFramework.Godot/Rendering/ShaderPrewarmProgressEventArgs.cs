// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Rendering;

/// <summary>
///     着色器管线预热进度变更事件参数。
/// </summary>
/// <remarks>初始化着色器预热进度事件参数。</remarks>
/// <param name="completed">已完成预热的材质数量。</param>
/// <param name="total">本次预热队列的材质总数。</param>
public sealed class ShaderPrewarmProgressEventArgs(int completed, int total) : EventArgs
{

    /// <summary>获取已完成预热的材质数量。</summary>
    public int Completed
    {
        get;
    } = completed;

    /// <summary>获取本次预热队列的材质总数。</summary>
    public int Total
    {
        get;
    } = total;
}
