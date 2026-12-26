// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     纯托管轻提示队列控制器：支持最大同时展示上限、按可选去重键刷新合并、FIFO 淘汰与确定性时间步进，
///     可供 <see cref="GodotToastStack" /> 或无头单元测试独立使用。
/// </summary>
public sealed class ToastQueueController
{
    private readonly List<ToastMessage> _active = [];
    private readonly int _maxVisible;
    private readonly double _defaultDurationSeconds;
    private long _nextId;

    /// <summary>初始化轻提示队列控制器。</summary>
    /// <param name="maxVisible">同屏最多同时显示的轻提示条数（默认 <c>4</c>）。</param>
    /// <param name="defaultDurationSeconds">未显式指定时长时的默认展示秒数（默认 <c>3.0</c> 秒）。</param>
    /// <exception cref="ArgumentOutOfRangeException">容量或默认时长非法时抛出。</exception>
    public ToastQueueController(int maxVisible = 4, double defaultDurationSeconds = 3.0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxVisible, 1);
        if (!double.IsFinite(defaultDurationSeconds) || defaultDurationSeconds <= 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(defaultDurationSeconds),
                defaultDurationSeconds,
                "Default duration must be a finite positive value.");
        }

        _maxVisible = maxVisible;
        _defaultDurationSeconds = defaultDurationSeconds;
    }

    /// <summary>当活跃消息列表发生新增、刷新、过期、关闭或清空时触发。</summary>
    public event EventHandler? Changed;

    /// <summary>获取当前活跃轻提示列表只读视图（按入队顺序排列）。</summary>
    public IReadOnlyList<ToastMessage> ActiveMessages => _active;

    /// <summary>向队列推送一条轻提示；若提供 <paramref name="deduplicationKey" /> 且已存在相同键，则刷新文案与倒计时并递增重复计数。</summary>
    /// <param name="text">展示文本（空白将被忽略并返回 <see langword="null" />）。</param>
    /// <param name="severity">语义级别。</param>
    /// <param name="durationSeconds">可选自定义展示时长（秒）；为空时采用默认时长。</param>
    /// <param name="deduplicationKey">可选去重键。</param>
    /// <returns>新增或刷新后的 <see cref="ToastMessage" />；文本为空白时返回 <see langword="null" />。</returns>
    public ToastMessage? Enqueue(
        string text,
        ToastSeverity severity = ToastSeverity.Info,
        double? durationSeconds = null,
        string? deduplicationKey = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var duration = durationSeconds is { } custom && double.IsFinite(custom) && custom > 0.0
            ? custom
            : _defaultDurationSeconds;

        if (!string.IsNullOrWhiteSpace(deduplicationKey))
        {
            for (var i = 0; i < _active.Count; i++)
            {
                if (string.Equals(_active[i].DeduplicationKey, deduplicationKey, StringComparison.Ordinal))
                {
                    var updated = _active[i] with
                    {
                        Text = text,
                        Severity = severity,
                        DurationSeconds = duration,
                        RemainingSeconds = duration,
                        RepeatCount = _active[i].RepeatCount + 1,
                    };
                    _active[i] = updated;
                    Changed?.Invoke(this, EventArgs.Empty);
                    return updated;
                }
            }
        }

        while (_active.Count >= _maxVisible)
        {
            _active.RemoveAt(0);
        }

        var message = new ToastMessage(
            ++_nextId,
            text,
            severity,
            duration,
            duration,
            string.IsNullOrWhiteSpace(deduplicationKey) ? null : deduplicationKey,
            RepeatCount: 1);
        _active.Add(message);
        Changed?.Invoke(this, EventArgs.Empty);
        return message;
    }

    /// <summary>按帧时间推进所有活跃提示倒计时并移除已过期条目。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>本帧是否有条目过期移除。</returns>
    public bool Update(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0 || _active.Count == 0)
        {
            return false;
        }

        var removedAny = false;
        for (var i = _active.Count - 1; i >= 0; i--)
        {
            var remaining = _active[i].RemainingSeconds - deltaSeconds;
            if (remaining <= 0.0)
            {
                _active.RemoveAt(i);
                removedAny = true;
            }
            else
            {
                _active[i] = _active[i] with
                {
                    RemainingSeconds = remaining,
                };
            }
        }

        if (removedAny)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return removedAny;
    }

    /// <summary>按消息 ID 主动关闭指定轻提示。</summary>
    /// <param name="id">目标消息 ID。</param>
    /// <returns>找到并移除返回 <see langword="true" />。</returns>
    public bool Dismiss(long id)
    {
        for (var i = 0; i < _active.Count; i++)
        {
            if (_active[i].Id == id)
            {
                _active.RemoveAt(i);
                Changed?.Invoke(this, EventArgs.Empty);
                return true;
            }
        }

        return false;
    }

    /// <summary>清空全部活跃轻提示。</summary>
    public void Clear()
    {
        if (_active.Count == 0)
        {
            return;
        }

        _active.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
