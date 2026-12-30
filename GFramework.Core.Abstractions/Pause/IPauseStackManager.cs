// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0



namespace GFramework.Core.Abstractions.Pause;

/// <summary>
/// 暂停栈管理器接口，管理嵌套暂停状态
/// </summary>
public interface IPauseStackManager : IAsyncDisposable
{
    /// <summary>
    /// 推入暂停请求
    /// </summary>
    /// <param name="reason">暂停原因（用于调试）</param>
    /// <param name="group">暂停组</param>
    /// <returns>暂停令牌（用于后续恢复）</returns>
    PauseToken Push(string reason, PauseGroup group = PauseGroup.Global);

    /// <summary>
    /// 弹出暂停请求
    /// </summary>
    /// <param name="token">暂停令牌</param>
    /// <returns>是否成功弹出</returns>
    bool Pop(PauseToken token);

    /// <summary>
    /// 以幂等键方式获取指定暂停组的暂停请求；若同一键已处于活跃状态，则不重复叠加暂停深度。
    /// </summary>
    /// <param name="key">唯一的暂停键标识（不能为空或空白）。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>新建暂停条目返回 <see langword="true" />；若该键已持有活跃暂停则返回 <see langword="false" />。</returns>
    bool Acquire(string key, PauseGroup group = PauseGroup.Global) =>
        throw new NotSupportedException("Keyed pause operations are not supported by this IPauseStackManager implementation.");

    /// <summary>
    /// 按键释放通过 <see cref="Acquire" /> 获取的暂停请求；若该键当前未持有暂停则安全返回 <see langword="false" />。
    /// </summary>
    /// <param name="key">要释放的暂停键标识。</param>
    /// <returns>成功释放返回 <see langword="true" />；未找到对应活跃键返回 <see langword="false" />。</returns>
    bool Release(string key) =>
        throw new NotSupportedException("Keyed pause operations are not supported by this IPauseStackManager implementation.");

    /// <summary>
    /// 查询指定组是否暂停
    /// </summary>
    /// <param name="group">暂停组</param>
    /// <returns>是否暂停</returns>
    bool IsPaused(PauseGroup group = PauseGroup.Global);

    /// <summary>
    /// 获取指定组的暂停深度（栈中元素数量）
    /// </summary>
    /// <param name="group">暂停组</param>
    /// <returns>暂停深度</returns>
    int GetPauseDepth(PauseGroup group = PauseGroup.Global);

    /// <summary>
    /// 获取指定组的所有暂停原因
    /// </summary>
    /// <param name="group">暂停组</param>
    /// <returns>暂停原因列表</returns>
    IReadOnlyList<string> GetPauseReasons(PauseGroup group = PauseGroup.Global);

    /// <summary>
    /// 查询指定暂停组中是否存在给定暂停原因的活跃请求（标准实现为 O(1) 索引查询）。
    /// </summary>
    /// <param name="reason">要查询的暂停原因。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>存在匹配的活跃暂停原因返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool HasReason(string reason, PauseGroup group = PauseGroup.Global)
    {
        if (string.IsNullOrEmpty(reason))
        {
            return false;
        }

        var reasons = GetPauseReasons(group);
        for (var i = 0; i < reasons.Count; i++)
        {
            if (string.Equals(reasons[i], reason, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 查询任意暂停组中是否存在给定暂停原因的活跃请求（标准实现为 O(1) 索引查询）。
    /// </summary>
    /// <param name="reason">要查询的暂停原因。</param>
    /// <returns>任意暂停组存在匹配原因返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool HasReasonInAnyGroup(string reason)
    {
        if (string.IsNullOrEmpty(reason))
        {
            return false;
        }

        var groups = Enum.GetValues<PauseGroup>();
        for (var i = 0; i < groups.Length; i++)
        {
            if (HasReason(reason, groups[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 以引用计数方式推入指定暂停组的共享暂停原因；多个调用方推入同一原因时仅递增引用计数，
    /// 直到对应次数的 <see cref="PopShared" /> 将计数归零后才释放该暂停条目。
    /// </summary>
    /// <param name="reason">共享暂停原因标识（不能为空或空白）。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>本次递增后的最新引用计数值（从 <c>1</c> 起）。</returns>
    int PushShared(string reason, PauseGroup group = PauseGroup.Global) =>
        throw new NotSupportedException("Shared ref-counted pause operations are not supported by this IPauseStackManager implementation.");

    /// <summary>
    /// 递减指定暂停组共享暂停原因的引用计数；当计数归零时移除该暂停条目并在分组无其余暂停时恢复运行。
    /// </summary>
    /// <param name="reason">共享暂停原因标识。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>成功递减活跃引用返回 <see langword="true" />；未找到活跃共享原因返回 <see langword="false" />。</returns>
    bool PopShared(string reason, PauseGroup group = PauseGroup.Global) =>
        throw new NotSupportedException("Shared ref-counted pause operations are not supported by this IPauseStackManager implementation.");

    /// <summary>
    /// 获取指定暂停组中给定共享暂停原因当前的活跃引用计数（O(1) 查询）。
    /// </summary>
    /// <param name="reason">共享暂停原因标识。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>当前引用计数；未处于活跃状态时返回 <c>0</c>。</returns>
    int GetSharedReasonCount(string reason, PauseGroup group = PauseGroup.Global) =>
        throw new NotSupportedException("Shared ref-counted pause operations are not supported by this IPauseStackManager implementation.");

    /// <summary>
    /// 创建基于共享引用计数的暂停作用域（支持 <see langword="using" /> 语法），构造时调用 <see cref="PushShared" />，释放时调用 <see cref="PopShared" />。
    /// </summary>
    /// <param name="reason">共享暂停原因标识（不能为空或空白）。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>可幂等释放的作用域对象。</returns>
    IDisposable AcquireSharedScope(string reason, PauseGroup group = PauseGroup.Global) =>
        throw new NotSupportedException("Shared ref-counted pause operations are not supported by this IPauseStackManager implementation.");

    /// <summary>
    /// 创建暂停作用域（支持 using 语法）
    /// </summary>
    /// <param name="reason">暂停原因</param>
    /// <param name="group">暂停组</param>
    /// <returns>可释放的作用域对象</returns>
    IDisposable PauseScope(string reason, PauseGroup group = PauseGroup.Global);

    /// <summary>
    /// 清空指定组的所有暂停请求
    /// </summary>
    /// <param name="group">暂停组</param>
    void ClearGroup(PauseGroup group);

    /// <summary>
    /// 清空所有暂停请求
    /// </summary>
    void ClearAll();

    /// <summary>
    /// 注册暂停处理器
    /// </summary>
    /// <param name="handler">处理器实例</param>
    void RegisterHandler(IPauseHandler handler);

    /// <summary>
    /// 注销暂停处理器
    /// </summary>
    /// <param name="handler">处理器实例</param>
    void UnregisterHandler(IPauseHandler handler);

    /// <summary>
    /// 暂停状态变化事件。
    /// 事件遵循标准 .NET 事件模式，事件源为触发通知的暂停管理器实例，
    /// 事件数据由 <see cref="PauseStateChangedEventArgs"/> 提供。
    /// </summary>
    event EventHandler<PauseStateChangedEventArgs>? OnPauseStateChanged;
}
