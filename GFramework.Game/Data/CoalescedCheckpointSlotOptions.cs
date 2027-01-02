// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Data;

/// <summary>
///     配置 <see cref="CoalescedCheckpointSlot{T}" /> 的防抖节流、底层版本化存储选项、
///     侧车快照保护、写前门控谓词与保存回调。
/// </summary>
/// <typeparam name="T">检查点文档业务模型类型。</typeparam>
public sealed class CoalescedCheckpointSlotOptions<T>
    where T : class
{
    /// <summary>
    ///     获取或设置自动存档防抖与节流参数；为 <see langword="null" /> 时使用默认 <see cref="AutoSaveDebounceOptions" />。
    /// </summary>
    public AutoSaveDebounceOptions? DebounceOptions
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的底层 <see cref="VersionedDocumentStore{T}" /> 选项
    ///     （支持配置 <see cref="SaveMigrationGraph" />、兼容读取版本快路径与后台序列化卸载）。
    /// </summary>
    public VersionedDocumentStoreOptions<T>? StoreOptions
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置是否在常规覆写前将上一份已知内容尽力保留至 <c>.bak</c> 侧车（默认 <see langword="true" />）。
    /// </summary>
    public bool PreserveBackupSnapshot { get; set; } = true;

    /// <summary>
    ///     获取或设置是否在加载遇到损坏或不兼容字节时尽力保留原始字节至 <c>.corrupt</c> 侧车（默认 <see langword="true" />）。
    /// </summary>
    public bool PreserveCorruptSnapshot { get; set; } = true;

    /// <summary>
    ///     获取或设置是否在后台写入与清理时默认允许覆盖损坏或不兼容旧档（默认 <see langword="false" />）。
    /// </summary>
    public bool ConfirmRecoveryOnWrite
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的写前门控谓词；返回 <see langword="false" /> 时阻止保存并保持脏态以便后续重试。
    /// </summary>
    public Func<T, bool>? CanWritePredicate
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的损坏/不兼容恢复决策回调。
    /// </summary>
    public Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? RecoveryResolver
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的每次合并保存结果回调。
    /// </summary>
    public Action<DocumentSaveResult>? OnSaveCompleted
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的后台写入异常回调。
    /// </summary>
    public Action<Exception>? OnSaveError
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选日志记录器，用于记录底层存储与侧车警告。
    /// </summary>
    public ILogger? Logger
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的自定义删除覆盖委托。
    /// </summary>
    public Func<string, CancellationToken, Task>? DeleteOverride
    {
        get;
        set;
    }
}
