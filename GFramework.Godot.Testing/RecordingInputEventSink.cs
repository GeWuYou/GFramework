// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Godot.Testing;

/// <summary>
///     纯内存输入事件记录接收端：记录 <see cref="GodotInputSimulator" /> 派发的全部合成输入事件，供单元测试精确断言。
/// </summary>
public sealed class RecordingInputEventSink : IInputEventSink
{
    private readonly List<SimulatedInputRecord> _records = [];

    /// <summary>获取按派发顺序记录的全部输入事件。</summary>
    public IReadOnlyList<SimulatedInputRecord> Records => _records;

    /// <inheritdoc />
    public void Dispatch(SimulatedInputRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        _records.Add(record);
    }

    /// <summary>清空已记录的全部输入事件。</summary>
    public void Clear() => _records.Clear();
}
