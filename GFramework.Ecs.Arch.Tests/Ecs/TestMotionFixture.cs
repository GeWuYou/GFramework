// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using Arch.Core;

namespace GFramework.Ecs.Arch.Tests.Ecs;

/// <summary>
///     Test-only motion components and inline-query movement system replacing the removed built-in demo types.
/// </summary>
internal static class TestMotionFixture
{
    /// <summary>
    ///     Two-dimensional position component used exclusively by Arch ECS tests.
    /// </summary>
    /// <param name="x">Initial X coordinate.</param>
    /// <param name="y">Initial Y coordinate.</param>
    [StructLayout(LayoutKind.Auto)]
    internal struct Position(float x, float y)
    {
        /// <summary>
        ///     Gets or sets the X coordinate.
        /// </summary>
        public float X
        {
            get; set;
        } = x;

        /// <summary>
        ///     Gets or sets the Y coordinate.
        /// </summary>
        public float Y
        {
            get; set;
        } = y;
    }

    /// <summary>
    ///     Two-dimensional velocity component used exclusively by Arch ECS tests.
    /// </summary>
    /// <param name="x">Velocity along the X axis.</param>
    /// <param name="y">Velocity along the Y axis.</param>
    [StructLayout(LayoutKind.Auto)]
    internal struct Velocity(float x, float y)
    {
        /// <summary>
        ///     Gets or sets the X velocity component.
        /// </summary>
        public float X
        {
            get; set;
        } = x;

        /// <summary>
        ///     Gets or sets the Y velocity component.
        /// </summary>
        public float Y
        {
            get; set;
        } = y;
    }

    /// <summary>
    ///     Test-only movement system integrating <see cref="Position" /> by <see cref="Velocity" /> via an allocation-free
    ///     inline query.
    /// </summary>
    /// <param name="world">The world owned by the test composition root.</param>
    internal sealed class MovementSystem(World world) : ArchSystemAdapter<float>(world)
    {
        private QueryDescription _query;

        /// <inheritdoc />
        protected override void OnArchInitialize()
        {
            _query = new QueryDescription().WithAll<Position, Velocity>();
        }

        /// <inheritdoc />
        protected override void OnUpdate(in float deltaTime)
        {
            var step = new MoveForEach(deltaTime);
            World.InlineQuery<MoveForEach, Position, Velocity>(in _query, ref step);
        }

        /// <summary>
        ///     Value-type visitor integrating entity positions without closure allocations.
        /// </summary>
        /// <param name="deltaTime">Frame step duration.</param>
        [StructLayout(LayoutKind.Auto)]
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
}
