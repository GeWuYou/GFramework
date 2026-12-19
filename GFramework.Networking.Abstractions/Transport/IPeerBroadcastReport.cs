// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     可选的主机广播能力，向调用方报告每次广播中逐个对等体的传输提交结果。
/// </summary>
/// <typeparam name="TEnvelope">协议信封的类型。</typeparam>
public interface IPeerBroadcastReport<TEnvelope>
{
    /// <summary>
    ///     编码一次并向已连接对等体广播，同时填充实际尝试提交的目标结果。
    /// </summary>
    /// <param name="envelope">待发送的协议信封。</param>
    /// <param name="outcomes">
    ///     调用方持有的可复用集合，必须支持同步清除和添加。每次调用清除旧内容，
    ///     每个实际尝试提交的对等体至多添加一次，顺序未指定。嵌套调用必须使用独立的集合。
    /// </param>
    /// <param name="reliable">是否优先使用可靠有序传输。</param>
    /// <returns>与 <see cref="IPeerTransport{TEnvelope}.TrySend"/> 广播一致的汇总结果。</returns>
    /// <exception cref="System.ArgumentNullException">
    ///     <paramref name="envelope"/> 或 <paramref name="outcomes"/> 为空。
    /// </exception>
    /// <exception cref="System.ArgumentException"><paramref name="outcomes"/> 为只读集合。</exception>
    /// <remarks>
    ///     提交成功表示本地传输接受报文，不表示远端已经接收或确认。跳过的目标不出现在结果集合中。
    ///     未进入传输提交阶段时结果集合为空，例如传输未激活、没有目标或编码失败。
    ///     活动客户端调用此方法时返回 <c>not_host</c>，不发送报文。原有失败事件仍按传输约定触发。
    /// </remarks>
    PeerSendResult TryBroadcast(TEnvelope envelope, ICollection<PeerSendOutcome> outcomes, bool reliable = true);
}
