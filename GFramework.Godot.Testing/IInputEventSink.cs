// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Testing;

/// <summary>
///     抽象合成输入事件的消费端，用于将 <see cref="GodotInputSimulator" /> 与真实 Godot <c>Input</c> 单例解耦。
/// </summary>
public interface IInputEventSink
{
    /// <summary>派发一条合成输入事件记录。</summary>
    /// <param name="record">合成输入事件记录。</param>
    void Dispatch(SimulatedInputRecord record);
}
