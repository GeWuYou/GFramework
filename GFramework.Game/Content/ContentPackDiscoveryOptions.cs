// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Content;

/// <summary>
///     控制内容包发现阶段的指纹计算策略，允许跳过禁用包哈希并对超大不透明资源归档采用有界采样指纹。
/// </summary>
public sealed class ContentPackDiscoveryOptions
{
    /// <summary>
    ///     默认对不透明 <c>.pck</c> 资源归档执行全量字节哈希的最大文件字节数（16 MiB）。
    /// </summary>
    public const long DefaultMaxFullHashResourcePackBytes = 16L * 1024 * 1024;

    private long _maxFullHashResourcePackBytes = DefaultMaxFullHashResourcePackBytes;

    /// <summary>
    ///     获取或设置需要在发现阶段计算指纹的已启用内容包 ID 集合；
    ///     为 <see langword="null" /> 时对所有发现到的内容包计算指纹。
    ///     指定该集合后，未包含在内的禁用包仍会验证清单结构，但跳过文件哈希并标记为延迟指纹（<see cref="ContentPack.DeferredFingerprint" />）。
    /// </summary>
    public IReadOnlyCollection<string>? EnabledPackIds
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置可选的内容包权益判定谓词（输入规范化内容包 ID，返回当前宿主/账号是否拥有加载权益）。
    ///     当谓词返回 <see langword="false" /> 时，发现阶段将跳过该内容包的文件哈希与结果收录。
    /// </summary>
    public Func<string, bool>? EntitlementPredicate
    {
        get;
        init;
    }

    /// <summary>
    ///     获取或设置不透明 <c>.pck</c> 资源归档在发现阶段执行全量字节哈希的大小上限（字节）。
    ///     超过该阈值的 <c>.pck</c> 文件改为计算确定性的头部/中部/尾部有界采样指纹，避免重复读取超大资源归档；
    ///     非 <c>.pck</c> 文件（如清单、YAML 配置与托管程序集 DLL）始终执行 100% 全量字节哈希。
    ///     设为 <see cref="long.MaxValue" /> 可强制全量哈希所有 <c>.pck</c> 文件。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">值小于 0 时抛出。</exception>
    public long MaxFullHashResourcePackBytes
    {
        get => _maxFullHashResourcePackBytes;
        init
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "MaxFullHashResourcePackBytes must be greater than or equal to zero.");
            }

            _maxFullHashResourcePackBytes = value;
        }
    }
}
