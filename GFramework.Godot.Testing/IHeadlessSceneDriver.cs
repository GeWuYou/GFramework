// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace GFramework.Godot.Testing;

/// <summary>
///     抽象无头场景步进驱动器，使 <see cref="HeadlessSceneHarness" /> 既可驱动真实 Godot <see cref="SceneTree" />，
///     也能在无原生宿主进程的纯内存单元测试中以确定性帧步进执行。
/// </summary>
public interface IHeadlessSceneDriver
{
    /// <summary>获取自驱动器创建以来已推进的逻辑处理帧数。</summary>
    long ProcessFrameCount
    {
        get;
    }

    /// <summary>获取自驱动器创建以来已推进的物理帧数。</summary>
    long PhysicsFrameCount
    {
        get;
    }

    /// <summary>获取驱动器累计推进的模拟时间（秒）。</summary>
    double ElapsedSeconds
    {
        get;
    }

    /// <summary>推进一帧逻辑处理（<c>ProcessFrame</c>）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示本帧推进完成的异步任务。</returns>
    Task StepProcessFrameAsync(CancellationToken cancellationToken = default);

    /// <summary>推进一帧物理处理（<c>PhysicsFrame</c>）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示本物理帧推进完成的异步任务。</returns>
    Task StepPhysicsFrameAsync(CancellationToken cancellationToken = default);

    /// <summary>将测试节点挂载到当前场景根下；若运行在无原生树模式下返回 <see langword="false" />。</summary>
    /// <param name="node">待挂载节点。</param>
    /// <returns>成功挂载返回 <see langword="true" />。</returns>
    bool TryMountNode(Node node);

    /// <summary>按节点名称或路径在已挂载场景根下查找节点；无原生树或未找到时返回 <see langword="null" />。</summary>
    /// <param name="nodePath">节点相对路径或名称。</param>
    /// <returns>查找到的节点或 <see langword="null" />。</returns>
    Node? FindNode(string nodePath);
}
