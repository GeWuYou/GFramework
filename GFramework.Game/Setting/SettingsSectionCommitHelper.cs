// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Setting;

namespace GFramework.Game.Setting;

/// <summary>
///     为基于 <see cref="ISettingsModel" /> 的无头设置分组控制器提供串行化事务提交辅助：
///     按 <c>(model, typeof(TSettings))</c> 维度串行化提交与回滚，写入前捕获运行态快照，
///     若运行时应用或落盘保存失败/取消则立即回滚模型数据（并尽量恢复运行时状态），
///     确保并发控制器提交不会相互覆盖或使失败回滚擦除更新的已提交状态。
/// </summary>
internal static class SettingsSectionCommitHelper
{
    private static readonly ConditionalWeakTable<ISettingsModel, ConcurrentDictionary<Type, SemaphoreSlim>> CommitGates = [];

    /// <summary>
    ///     在 <c>(model, typeof(TSettings))</c> 串行门控保护下，将草稿快照事务性地写入模型、应用至运行时并按需触发保存；
    ///     任一步骤异常或取消时立即还原模型快照并重新抛出异常。
    /// </summary>
    /// <typeparam name="TSettings">支持克隆的设置数据类型。</typeparam>
    /// <param name="model">目标设置模型。</param>
    /// <param name="snapshot">待提交的设置草稿快照。</param>
    /// <param name="applyRuntimeAsync">可选运行时应用回调。</param>
    /// <param name="saveOnCommit">是否通过 <see cref="ISettingsModel.RequestSaveAsync" /> 持久化。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示提交完成的异步任务。</returns>
    public static async Task CommitToModelAsync<TSettings>(
        ISettingsModel model,
        TSettings snapshot,
        Func<TSettings, CancellationToken, Task>? applyRuntimeAsync,
        bool saveOnCommit,
        CancellationToken cancellationToken)
        where TSettings : class, ISettingsData, ICloneable, new()
    {
        var gates = CommitGates.GetOrCreateValue(model);
        var gate = gates.GetOrAdd(typeof(TSettings), static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken).ConfigureAwait(true);
        try
        {
            var target = model.GetData<TSettings>();
            var previous = (TSettings)target.Clone();
            var runtimeApplied = false;
            target.LoadFrom(snapshot);

            try
            {
                if (applyRuntimeAsync is not null)
                {
                    await applyRuntimeAsync(target, cancellationToken).ConfigureAwait(true);
                    runtimeApplied = true;
                }

                if (saveOnCommit)
                {
                    await model.RequestSaveAsync(cancellationToken).ConfigureAwait(true);
                }
            }
            catch
            {
                target.LoadFrom(previous);
                if (runtimeApplied && applyRuntimeAsync is not null)
                {
                    await TryRevertRuntimeAsync(applyRuntimeAsync, target).ConfigureAwait(true);
                }

                throw;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private static async Task TryRevertRuntimeAsync<TSettings>(
        Func<TSettings, CancellationToken, Task> applyRuntimeAsync,
        TSettings previous)
    {
        try
        {
            await applyRuntimeAsync(previous, CancellationToken.None).ConfigureAwait(true);
        }
        catch
        {
            // 最佳努力恢复运行时状态，避免覆盖触发回滚的原始提交异常。
        }
    }
}
