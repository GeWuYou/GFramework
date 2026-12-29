// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.UI;

namespace GFramework.Godot.Host;

/// <summary>
///     为依赖注入消费者提供对运行时自动装配 <see cref="GodotUiInputBridge" /> 的强类型访问，
///     消除通过硬编码节点名 <c>"GodotUiInputBridge"</c> 在场景树中检索桥接节点的需求。
/// </summary>
public interface IGodotUiInputBridgeAccessor
{
    /// <summary>
    ///     获取当前已挂载到宿主的 <see cref="GodotUiInputBridge" /> 实例；未启用自动装配、尚未初始化、无原生宿主或已停机时为 <see langword="null" />。
    /// </summary>
    GodotUiInputBridge? Current
    {
        get;
    }

    /// <summary>
    ///     获取一个值，指示当前是否已挂载有效的 <see cref="GodotUiInputBridge" /> 实例。
    /// </summary>
    bool IsAttached
    {
        get;
    }
}
