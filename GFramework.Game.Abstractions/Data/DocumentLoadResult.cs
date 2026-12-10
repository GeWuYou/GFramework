// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Data;

/// <summary>
///     表示单文件版本化文档的完整加载结果，包含状态、业务对象、文件指纹与错误信息。
/// </summary>
/// <typeparam name="T">文档业务模型类型。</typeparam>
/// <param name="Status">加载状态。</param>
/// <param name="Value">成功加载时的业务对象；其他状态下为默认值。</param>
/// <param name="Fingerprint">成功读取文件字节时的 SHA-256 指纹，可用于乐观锁确认覆写。</param>
/// <param name="Message">可选的诊断或提示信息。</param>
/// <param name="Error">可选的原始异常。</param>
public sealed record DocumentLoadResult<T>(
    DocumentLoadStatus Status,
    T? Value,
    string? Fingerprint = null,
    string? Message = null,
    Exception? Error = null)
{
    /// <summary>
    ///     获取一个值，指示文档是否加载且解析成功。
    /// </summary>
    public bool IsValid => Status == DocumentLoadStatus.Valid;

    /// <summary>
    ///     获取一个值，指示当前状态是否允许直接写入而无需用户确认覆盖受损或旧版文件。
    /// </summary>
    public bool CanWriteWithoutConfirmation => Status is DocumentLoadStatus.Missing or DocumentLoadStatus.Valid;

    /// <summary>
    ///     获取一个值，指示当前文件是否已被保留并需要用户确认后才能重建覆盖。
    /// </summary>
    public bool RequiresRecoveryConfirmation =>
        Status is DocumentLoadStatus.IncompatibleVersion or DocumentLoadStatus.Corrupt;
}
