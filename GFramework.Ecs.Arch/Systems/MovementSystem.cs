// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Arch.Core;
using GFramework.Ecs.Arch.Components;

namespace GFramework.Ecs.Arch.Systems;

/// <summary>
/// 移动系统 - 继承 ArchSystemAdapter
/// 负责更新具有位置和速度组件的实体的位置
/// </summary>
/// <remarks>Receives the world that this system updates.</remarks>
/// <param name="world">The composition-root owned world.</param>
public sealed class MovementSystem(global::Arch.Core.World world) : ArchSystemAdapter<float>(world)
{
    private QueryDescription _query;

    /// <summary>
    /// Arch 系统初始化
    /// </summary>
    protected override void OnArchInitialize()
    {
        // 创建查询：查找所有同时拥有Position和Velocity组件的实体
        _query = new QueryDescription()
            .WithAll<Position, Velocity>();
    }

    /// <summary>
    /// 系统更新方法，每帧调用一次
    /// </summary>
    /// <param name="deltaTime">帧间隔时间</param>
    protected override void OnUpdate(in float deltaTime)
    {
        // 使用值类型 IForEach 零闭包分配批量推进实体位置。
        var step = new MoveForEach(deltaTime);
        World.InlineQuery<MoveForEach, Position, Velocity>(in _query, ref step);
    }

    /// <summary>
    ///     无闭包分配的位置积分值类型访客。
    /// </summary>
    private readonly struct MoveForEach(float deltaTime) : IForEach<Position, Velocity>
    {
        /// <inheritdoc />
        public void Update(ref Position pos, ref Velocity vel)
        {
            pos.X += vel.X * deltaTime;
            pos.Y += vel.Y * deltaTime;
        }
    }
}
