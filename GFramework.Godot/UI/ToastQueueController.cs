// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     纯托管轻提示队列控制器：支持最大同时展示上限、溢出等待队列（<see cref="MaxQueuedItems" />）、
///     走廊像素高度预算（<see cref="MaxCorridorHeightPx" />）、退出动画占位槽（<see cref="ExitHoldDurationSeconds" />）、
///     按可选去重键刷新合并与撤回、按优先级淘汰、单条过期暂停与稳态零分配时间步进，
///     可供 <see cref="GodotToastStack" /> 或无头单元测试独立使用。
/// </summary>
public sealed class ToastQueueController
{
    [StructLayout(LayoutKind.Auto)]
    private struct ToastSlot
    {
        public long Id;
        public string Text;
        public ToastSeverity Severity;
        public double DurationSeconds;
        public double RemainingSeconds;
        public string? DeduplicationKey;
        public int RepeatCount;
        public ToastPriority Priority;
        public bool IsExpirationPaused;
        public ToastMessage? CachedMessage;

        public ToastMessage GetOrCreateMessage() =>
            CachedMessage ??= new ToastMessage(
                Id,
                Text,
                Severity,
                DurationSeconds,
                RemainingSeconds,
                DeduplicationKey,
                RepeatCount)
            {
                Priority = Priority,
                IsExpirationPaused = IsExpirationPaused,
            };
    }

    private readonly List<ToastSlot> _active = [];
    private readonly List<ToastSlot> _queued = [];
    private readonly List<ToastSlot> _exiting = [];
    private readonly List<ToastMessage> _activeCache = [];
    private readonly List<ToastMessage> _queuedCache = [];
    private readonly List<ToastMessage> _exitingCache = [];
    private readonly Dictionary<long, float> _reportedHeights = [];
    private bool _activeCacheDirty;
    private bool _queuedCacheDirty;
    private bool _exitingCacheDirty;
    private int _maxVisible;
    private readonly double _defaultDurationSeconds;
    private int _maxQueuedItems;
    private float _maxCorridorHeightPx;
    private float _defaultEstimatedItemHeightPx = 56f;
    private float _itemSpacingPx = 8f;
    private double _exitHoldDurationSeconds;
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

    /// <summary>当活跃列表、等待队列或退出占位列表发生状态变更时触发。</summary>
    public event EventHandler? Changed;

    /// <summary>获取当前活跃轻提示条数（零堆分配）。</summary>
    public int ActiveCount => _active.Count;

    /// <summary>获取当前溢出等待队列条数（零堆分配）。</summary>
    public int QueuedCount => _queued.Count;

    /// <summary>获取当前处于退出动画占位期内的条数（零堆分配）。</summary>
    public int ExitingCount => _exiting.Count;

    /// <summary>获取当前活跃轻提示列表只读视图（按入队顺序排列，按需懒刷新快照缓存）。</summary>
    public IReadOnlyList<ToastMessage> ActiveMessages
    {
        get
        {
            if (_activeCacheDirty)
            {
                RebuildMessageCache(_active, _activeCache, ref _activeCacheDirty);
            }

            return _activeCache;
        }
    }

    /// <summary>获取当前溢出等待队列只读视图（待空闲槽位释放后自动晋升，按需懒刷新快照缓存）。</summary>
    public IReadOnlyList<ToastMessage> QueuedMessages
    {
        get
        {
            if (_queuedCacheDirty)
            {
                RebuildMessageCache(_queued, _queuedCache, ref _queuedCacheDirty);
            }

            return _queuedCache;
        }
    }

    /// <summary>获取当前处于退出动画占位期内的消息只读视图（其 <see cref="ToastMessage.RemainingSeconds" /> 表示剩余占位秒数，按需懒刷新快照缓存）。</summary>
    public IReadOnlyList<ToastMessage> ExitingMessages
    {
        get
        {
            if (_exitingCacheDirty)
            {
                RebuildMessageCache(_exiting, _exitingCache, ref _exitingCacheDirty);
            }

            return _exitingCache;
        }
    }

    /// <summary>获取当前占用的可见槽位总数（活跃条数 + 退出动画占位条数）。</summary>
    public int OccupiedSlotCount => _active.Count + _exiting.Count;

    /// <summary>
    ///     获取或设置同屏最多同时显示的轻提示条数（至少为 <c>1</c>）；
    ///     运行期动态缩小时会自动按最低优先级最早条目裁剪或回退至等待队列，扩容时立即从等待队列晋升，无需销毁重建控制器。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">设置值小于 <c>1</c> 时抛出。</exception>
    public int MaxVisible
    {
        get => _maxVisible;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            if (_maxVisible == value)
            {
                return;
            }

            _maxVisible = value;
            var changed = ReconcileActiveToMaxVisible();
            changed |= PromoteQueuedMessages();
            if (changed)
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    ///     获取或设置溢出等待队列最大容量（默认 <c>0</c>，即沿用满载直接按优先级淘汰旧条目的行为；
    ///     大于 <c>0</c> 时超出可见上限或走廊高度预算的新提示将进入等待队列，待空位释放后自动晋升）。
    /// </summary>
    public int MaxQueuedItems
    {
        get => _maxQueuedItems;
        set
        {
            _maxQueuedItems = Math.Max(0, value);
            TrimWaitingQueueToCapacity();
        }
    }

    /// <summary>
    ///     获取或设置提示栈走廊的最大像素高度预算（默认 <c>0f</c> 表示不按像素高度限制）；
    ///     始终允许至少 1 条活跃提示，避免单条提示超高时死锁。
    /// </summary>
    public float MaxCorridorHeightPx
    {
        get => _maxCorridorHeightPx;
        set => _maxCorridorHeightPx = float.IsFinite(value) && value > 0f ? value : 0f;
    }

    /// <summary>获取或设置尚未测量实际高度时的默认单条卡片估算高度（像素，默认 <c>56f</c>）。</summary>
    public float DefaultEstimatedItemHeightPx
    {
        get => _defaultEstimatedItemHeightPx;
        set => _defaultEstimatedItemHeightPx = float.IsFinite(value) && value > 0f ? value : 56f;
    }

    /// <summary>获取或设置相邻提示卡片之间的间距（像素，默认 <c>8f</c>），参与走廊高度预算计算。</summary>
    public float ItemSpacingPx
    {
        get => _itemSpacingPx;
        set => _itemSpacingPx = float.IsFinite(value) && value >= 0f ? value : 8f;
    }

    /// <summary>
    ///     获取或设置提示过期或关闭后保留退出动画占位槽的时长（秒，默认 <c>0.0</c> 即立即移除）；
    ///     大于 <c>0.0</c> 时退出中的卡片继续占用可见槽位直至占位期结束或调用 <see cref="CompleteExitHold" />。
    /// </summary>
    public double ExitHoldDurationSeconds
    {
        get => _exitHoldDurationSeconds;
        set => _exitHoldDurationSeconds = double.IsFinite(value) && value > 0.0 ? value : 0.0;
    }

    /// <summary>
    ///     上报指定消息卡片的实际测量像素高度，用于走廊高度预算精确判定。
    /// </summary>
    /// <param name="id">目标消息 ID。</param>
    /// <param name="heightPx">实测卡片高度（像素）。</param>
    public void ReportItemHeight(long id, float heightPx)
    {
        if (!float.IsFinite(heightPx) || heightPx <= 0f)
        {
            return;
        }

        _reportedHeights[id] = heightPx;
    }

    /// <summary>计算当前所有占用槽位卡片（活跃 + 退出占位）的累计走廊像素高度（含卡片间距）。</summary>
    /// <returns>累计像素高度。</returns>
    public float ComputeOccupiedCorridorHeightPx()
    {
        var count = _active.Count + _exiting.Count;
        if (count == 0)
        {
            return 0f;
        }

        var total = 0f;
        var activeSpan = CollectionsMarshal.AsSpan(_active);
        for (var i = 0; i < activeSpan.Length; i++)
        {
            total += ResolveHeightPx(activeSpan[i].Id);
        }

        var exitingSpan = CollectionsMarshal.AsSpan(_exiting);
        for (var i = 0; i < exitingSpan.Length; i++)
        {
            total += ResolveHeightPx(exitingSpan[i].Id);
        }

        total += Math.Max(0, count - 1) * _itemSpacingPx;
        return total;
    }

    /// <summary>为旧版本二进制调用方保留的四参数入队重载，默认使用 <see cref="ToastPriority.Normal" />。</summary>
    /// <param name="text">展示文本（空白将被忽略并返回 <see langword="null" />）。</param>
    /// <param name="severity">语义级别。</param>
    /// <param name="durationSeconds">可选自定义展示时长（秒）；为空时采用默认时长。</param>
    /// <param name="deduplicationKey">可选去重键。</param>
    /// <returns>新增或刷新后的 <see cref="ToastMessage" />；文本为空白或被更高优先级队列满载丢弃时返回 <see langword="null" />。</returns>
    public ToastMessage? Enqueue(
        string text,
        ToastSeverity severity,
        double? durationSeconds,
        string? deduplicationKey) =>
        Enqueue(text, severity, durationSeconds, deduplicationKey, ToastPriority.Normal);

    /// <summary>
    ///     向队列推送一条轻提示；若提供 <paramref name="deduplicationKey" /> 且已存在相同键（活跃或等待队列中），则刷新文案、取较高优先级与倒计时并递增重复计数；
    ///     当开启 <see cref="MaxQueuedItems" /> 且可见槽位或走廊高度预算已满时，新提示进入等待队列待空闲后晋升；
    ///     未开启等待队列时按优先级淘汰最早的最低优先级活跃条目（若所有活跃消息均严格高于新消息优先级，则忽略新消息并返回 <see langword="null" />）。
    /// </summary>
    /// <param name="text">展示文本（空白将被忽略并返回 <see langword="null" />）。</param>
    /// <param name="severity">语义级别。</param>
    /// <param name="durationSeconds">可选自定义展示时长（秒）；为空时采用默认时长。</param>
    /// <param name="deduplicationKey">可选去重键。</param>
    /// <param name="priority">消息优先级（默认 <see cref="ToastPriority.Normal" />）。</param>
    /// <returns>新增或刷新后的 <see cref="ToastMessage" />；文本为空白或被满载高优先级队列丢弃时返回 <see langword="null" />。</returns>
    public ToastMessage? Enqueue(
        string text,
        ToastSeverity severity = ToastSeverity.Info,
        double? durationSeconds = null,
        string? deduplicationKey = null,
        ToastPriority priority = ToastPriority.Normal)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var duration = durationSeconds is { } custom && double.IsFinite(custom) && custom > 0.0
            ? custom
            : _defaultDurationSeconds;
        var safeDedupKey = string.IsNullOrWhiteSpace(deduplicationKey) ? null : deduplicationKey;

        if (safeDedupKey is not null &&
            TryDeduplicateActiveOrQueued(safeDedupKey, text, severity, duration, priority, out var merged))
        {
            Changed?.Invoke(this, EventArgs.Empty);
            return merged;
        }

        var slot = new ToastSlot
        {
            Id = ++_nextId,
            Text = text,
            Severity = severity,
            DurationSeconds = duration,
            RemainingSeconds = duration,
            DeduplicationKey = safeDedupKey,
            RepeatCount = 1,
            Priority = priority,
            IsExpirationPaused = false,
        };

        return TryAdmitOrQueueSlot(ref slot);
    }

    private bool TryDeduplicateActiveOrQueued(
        string deduplicationKey,
        string text,
        ToastSeverity severity,
        double duration,
        ToastPriority priority,
        out ToastMessage merged)
    {
        if (TryDeduplicateInList(_active, deduplicationKey, text, severity, duration, priority, out merged))
        {
            _activeCacheDirty = true;
            return true;
        }

        if (TryDeduplicateInList(_queued, deduplicationKey, text, severity, duration, priority, out merged))
        {
            _queuedCacheDirty = true;
            return true;
        }

        return false;
    }

    private ToastMessage? TryAdmitOrQueueSlot(ref ToastSlot slot)
    {
        if (CanAdmitIntoActive(_defaultEstimatedItemHeightPx))
        {
            var message = slot.GetOrCreateMessage();
            _active.Add(slot);
            _activeCacheDirty = true;
            Changed?.Invoke(this, EventArgs.Empty);
            return message;
        }

        if (_maxQueuedItems > 0)
        {
            var message = slot.GetOrCreateMessage();
            if (!TryEnqueueWaiting(slot))
            {
                return null;
            }

            Changed?.Invoke(this, EventArgs.Empty);
            return message;
        }

        while (!CanAdmitIntoActive(_defaultEstimatedItemHeightPx))
        {
            var victimIndex = FindEvictionVictimIndex(_active, slot.Priority);
            if (victimIndex < 0)
            {
                return null;
            }

            var victimId = _active[victimIndex].Id;
            _active.RemoveAt(victimIndex);
            _activeCacheDirty = true;
            _reportedHeights.Remove(victimId);
        }

        var admitted = slot.GetOrCreateMessage();
        _active.Add(slot);
        _activeCacheDirty = true;
        Changed?.Invoke(this, EventArgs.Empty);
        return admitted;
    }

    /// <summary>暂停或恢复指定轻提示的自动过期倒计时（例如玩家将鼠标悬停在卡片上阅读时）。</summary>
    /// <param name="id">目标消息 ID。</param>
    /// <param name="paused">为 <see langword="true" /> 时暂停倒计时，为 <see langword="false" /> 时恢复。</param>
    /// <returns>找到对应活跃消息返回 <see langword="true" />；未找到返回 <see langword="false" />。</returns>
    public bool PauseExpiration(long id, bool paused)
    {
        var span = CollectionsMarshal.AsSpan(_active);
        for (var i = 0; i < span.Length; i++)
        {
            ref var slot = ref span[i];
            if (slot.Id == id)
            {
                if (slot.IsExpirationPaused != paused)
                {
                    slot.IsExpirationPaused = paused;
                    slot.CachedMessage = null;
                    _activeCacheDirty = true;
                    Changed?.Invoke(this, EventArgs.Empty);
                }

                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     按帧时间推进所有未暂停的活跃提示倒计时与退出动画占位槽倒计时，
    ///     将过期条目移入退出占位槽或彻底移除，并在空出槽位后自动晋升等待队列中的下一批提示。
    ///     在无条目过期或晋升的稳态帧中严格保持零托管堆分配。
    /// </summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>本帧是否有条目状态发生移除、进入退出占位或晋升。</returns>
    public bool Update(double deltaSeconds)
    {
        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0 || (_active.Count == 0 && _exiting.Count == 0))
        {
            return false;
        }

        var changed = AdvanceExitingSlots(deltaSeconds);
        changed |= AdvanceActiveTimers(deltaSeconds);
        changed |= PromoteQueuedMessages();

        if (changed)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }

        return changed;
    }

    /// <summary>提前结束指定退出占位槽的退出动画并释放槽位（同时尝试晋升等待队列）。</summary>
    /// <param name="id">退出中的消息 ID。</param>
    /// <returns>找到并释放该占位槽返回 <see langword="true" />。</returns>
    public bool CompleteExitHold(long id)
    {
        var span = CollectionsMarshal.AsSpan(_exiting);
        for (var i = 0; i < span.Length; i++)
        {
            if (span[i].Id == id)
            {
                _exiting.RemoveAt(i);
                _exitingCacheDirty = true;
                _reportedHeights.Remove(id);
                _ = PromoteQueuedMessages();
                Changed?.Invoke(this, EventArgs.Empty);
                return true;
            }
        }

        return false;
    }

    /// <summary>按消息 ID 主动关闭指定轻提示（可匹配活跃、等待队列或退出占位中的条目）。</summary>
    /// <param name="id">目标消息 ID。</param>
    /// <returns>找到并关闭返回 <see langword="true" />。</returns>
    public bool Dismiss(long id)
    {
        var activeSpan = CollectionsMarshal.AsSpan(_active);
        for (var i = 0; i < activeSpan.Length; i++)
        {
            if (activeSpan[i].Id == id)
            {
                var item = activeSpan[i];
                _active.RemoveAt(i);
                _activeCacheDirty = true;
                MoveToExitingOrFinalize(item);
                _ = PromoteQueuedMessages();
                Changed?.Invoke(this, EventArgs.Empty);
                return true;
            }
        }

        var queuedSpan = CollectionsMarshal.AsSpan(_queued);
        for (var i = 0; i < queuedSpan.Length; i++)
        {
            if (queuedSpan[i].Id == id)
            {
                _queued.RemoveAt(i);
                _queuedCacheDirty = true;
                _reportedHeights.Remove(id);
                Changed?.Invoke(this, EventArgs.Empty);
                return true;
            }
        }

        return CompleteExitHold(id);
    }

    /// <summary>按去重键主动关闭指定轻提示（依次匹配活跃列表、等待队列或退出占位槽中的条目）。</summary>
    /// <param name="deduplicationKey">目标去重键。</param>
    /// <returns>找到并关闭对应条目返回 <see langword="true" />；键为空白或未命中返回 <see langword="false" />。</returns>
    public bool DismissByDedupeKey(string deduplicationKey)
    {
        if (string.IsNullOrWhiteSpace(deduplicationKey))
        {
            return false;
        }

        var activeSpan = CollectionsMarshal.AsSpan(_active);
        for (var i = 0; i < activeSpan.Length; i++)
        {
            if (string.Equals(activeSpan[i].DeduplicationKey, deduplicationKey, StringComparison.Ordinal))
            {
                var item = activeSpan[i];
                _active.RemoveAt(i);
                _activeCacheDirty = true;
                MoveToExitingOrFinalize(item);
                _ = PromoteQueuedMessages();
                Changed?.Invoke(this, EventArgs.Empty);
                return true;
            }
        }

        var queuedSpan = CollectionsMarshal.AsSpan(_queued);
        for (var i = 0; i < queuedSpan.Length; i++)
        {
            if (string.Equals(queuedSpan[i].DeduplicationKey, deduplicationKey, StringComparison.Ordinal))
            {
                var id = queuedSpan[i].Id;
                _queued.RemoveAt(i);
                _queuedCacheDirty = true;
                _reportedHeights.Remove(id);
                Changed?.Invoke(this, EventArgs.Empty);
                return true;
            }
        }

        var exitingSpan = CollectionsMarshal.AsSpan(_exiting);
        for (var i = 0; i < exitingSpan.Length; i++)
        {
            if (string.Equals(exitingSpan[i].DeduplicationKey, deduplicationKey, StringComparison.Ordinal))
            {
                return CompleteExitHold(exitingSpan[i].Id);
            }
        }

        return false;
    }

    /// <summary>清空全部活跃、等待队列与退出占位轻提示。</summary>
    public void Clear()
    {
        if (_active.Count == 0 && _queued.Count == 0 && _exiting.Count == 0)
        {
            return;
        }

        _active.Clear();
        _queued.Clear();
        _exiting.Clear();
        _activeCache.Clear();
        _queuedCache.Clear();
        _exitingCache.Clear();
        _activeCacheDirty = false;
        _queuedCacheDirty = false;
        _exitingCacheDirty = false;
        _reportedHeights.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>零堆分配读取指定索引退出占位槽的标识与归一化剩余进度（<c>0..1</c>）。</summary>
    /// <param name="index">退出占位列表中的槽位索引。</param>
    /// <param name="id">输出对应消息 ID。</param>
    /// <param name="normalizedRemaining">输出归一化剩余退出动画进度（<c>0..1</c>）。</param>
    /// <returns>索引有效返回 <see langword="true" />；越界返回 <see langword="false" />。</returns>
    internal bool TryGetExitingProgress(int index, out long id, out float normalizedRemaining)
    {
        if ((uint)index >= (uint)_exiting.Count)
        {
            id = 0;
            normalizedRemaining = 0f;
            return false;
        }

        ref readonly var slot = ref CollectionsMarshal.AsSpan(_exiting)[index];
        id = slot.Id;
        normalizedRemaining = slot.DurationSeconds > 0.0
            ? (float)Math.Clamp(slot.RemainingSeconds / slot.DurationSeconds, 0.0, 1.0)
            : 0f;
        return true;
    }

    /// <summary>
    ///     判定两条同 ID 轻提示快照的可见呈现内容（文本、级别与重复计数）是否发生变化；
    ///     仅切换 <see cref="ToastMessage.IsExpirationPaused" /> 或倒计时剩余秒数时返回 <see langword="false" />。
    /// </summary>
    /// <param name="previous">先前的消息快照。</param>
    /// <param name="current">当前的消息快照。</param>
    /// <returns>需要刷新卡片文案或语义样式时返回 <see langword="true" />。</returns>
    internal static bool HasVisualContentChanged(ToastMessage previous, ToastMessage current) =>
        previous.Severity != current.Severity ||
        previous.RepeatCount != current.RepeatCount ||
        !string.Equals(previous.Text, current.Text, StringComparison.Ordinal);

    private bool AdvanceExitingSlots(double deltaSeconds)
    {
        var changed = false;
        var span = CollectionsMarshal.AsSpan(_exiting);
        for (var i = span.Length - 1; i >= 0; i--)
        {
            ref var slot = ref span[i];
            var remaining = slot.RemainingSeconds - deltaSeconds;
            if (remaining <= 0.0)
            {
                var id = slot.Id;
                _exiting.RemoveAt(i);
                _exitingCacheDirty = true;
                _reportedHeights.Remove(id);
                span = CollectionsMarshal.AsSpan(_exiting);
                changed = true;
            }
            else
            {
                slot.RemainingSeconds = remaining;
                slot.CachedMessage = null;
                _exitingCacheDirty = true;
            }
        }

        return changed;
    }

    private bool AdvanceActiveTimers(double deltaSeconds)
    {
        var changed = false;
        var span = CollectionsMarshal.AsSpan(_active);
        for (var i = span.Length - 1; i >= 0; i--)
        {
            ref var slot = ref span[i];
            if (slot.IsExpirationPaused)
            {
                continue;
            }

            var remaining = slot.RemainingSeconds - deltaSeconds;
            if (remaining <= 0.0)
            {
                var expired = slot;
                _active.RemoveAt(i);
                _activeCacheDirty = true;
                MoveToExitingOrFinalize(expired);
                span = CollectionsMarshal.AsSpan(_active);
                changed = true;
            }
            else
            {
                slot.RemainingSeconds = remaining;
                slot.CachedMessage = null;
                _activeCacheDirty = true;
            }
        }

        return changed;
    }

    private void MoveToExitingOrFinalize(ToastSlot slot)
    {
        if (_exitHoldDurationSeconds > 0.0)
        {
            slot.DurationSeconds = _exitHoldDurationSeconds;
            slot.RemainingSeconds = _exitHoldDurationSeconds;
            slot.IsExpirationPaused = false;
            slot.CachedMessage = null;
            _exiting.Add(slot);
            _exitingCacheDirty = true;
            return;
        }

        _reportedHeights.Remove(slot.Id);
    }

    private bool PromoteQueuedMessages()
    {
        var promotedAny = false;
        while (_queued.Count > 0 && CanAdmitIntoActive(_defaultEstimatedItemHeightPx))
        {
            var nextIndex = FindHighestPriorityQueueIndex();
            var next = _queued[nextIndex];
            _queued.RemoveAt(nextIndex);
            _queuedCacheDirty = true;
            _active.Add(next);
            _activeCacheDirty = true;
            promotedAny = true;
        }

        return promotedAny;
    }

    private bool CanAdmitIntoActive(float incomingHeightPx)
    {
        if (OccupiedSlotCount >= _maxVisible)
        {
            return false;
        }

        if (_maxCorridorHeightPx <= 0f || OccupiedSlotCount == 0)
        {
            return true;
        }

        var projected = ComputeOccupiedCorridorHeightPx() + _itemSpacingPx + incomingHeightPx;
        return projected <= _maxCorridorHeightPx;
    }

    private bool TryEnqueueWaiting(ToastSlot slot)
    {
        if (_maxQueuedItems <= 0)
        {
            return false;
        }

        while (_queued.Count >= _maxQueuedItems)
        {
            var victimIndex = FindEvictionVictimIndex(_queued, slot.Priority);
            if (victimIndex < 0)
            {
                return false;
            }

            _queued.RemoveAt(victimIndex);
            _queuedCacheDirty = true;
        }

        _queued.Add(slot);
        _queuedCacheDirty = true;
        return true;
    }

    private bool ReconcileActiveToMaxVisible()
    {
        var changed = false;
        while (_active.Count > 0 && OccupiedSlotCount > _maxVisible)
        {
            var victimIndex = FindEvictionVictimIndex(_active, ToastPriority.Critical);
            if (victimIndex < 0)
            {
                victimIndex = 0;
            }

            var evicted = _active[victimIndex];
            _active.RemoveAt(victimIndex);
            _activeCacheDirty = true;
            if (_maxQueuedItems > 0 && TryEnqueueWaiting(evicted))
            {
                changed = true;
                continue;
            }

            _reportedHeights.Remove(evicted.Id);
            changed = true;
        }

        return changed;
    }

    private void TrimWaitingQueueToCapacity()
    {
        while (_queued.Count > _maxQueuedItems)
        {
            var victimIndex = FindEvictionVictimIndex(_queued, ToastPriority.Critical);
            if (victimIndex < 0)
            {
                _queued.RemoveAt(0);
            }
            else
            {
                _queued.RemoveAt(victimIndex);
            }

            _queuedCacheDirty = true;
        }
    }

    private int FindHighestPriorityQueueIndex()
    {
        var span = CollectionsMarshal.AsSpan(_queued);
        var bestIndex = 0;
        var bestPriority = span[0].Priority;
        for (var i = 1; i < span.Length; i++)
        {
            if (span[i].Priority > bestPriority)
            {
                bestPriority = span[i].Priority;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private float ResolveHeightPx(long id) =>
        _reportedHeights.TryGetValue(id, out var height) ? height : _defaultEstimatedItemHeightPx;

    private static void RebuildMessageCache(
        List<ToastSlot> slots,
        List<ToastMessage> cache,
        ref bool dirty)
    {
        cache.Clear();
        var span = CollectionsMarshal.AsSpan(slots);
        for (var i = 0; i < span.Length; i++)
        {
            cache.Add(span[i].GetOrCreateMessage());
        }

        dirty = false;
    }

    private static bool TryDeduplicateInList(
        List<ToastSlot> list,
        string deduplicationKey,
        string text,
        ToastSeverity severity,
        double duration,
        ToastPriority priority,
        out ToastMessage updated)
    {
        var span = CollectionsMarshal.AsSpan(list);
        for (var i = 0; i < span.Length; i++)
        {
            ref var slot = ref span[i];
            if (string.Equals(slot.DeduplicationKey, deduplicationKey, StringComparison.Ordinal))
            {
                slot.Text = text;
                slot.Severity = severity;
                slot.DurationSeconds = duration;
                slot.RemainingSeconds = duration;
                slot.RepeatCount++;
                if (priority > slot.Priority)
                {
                    slot.Priority = priority;
                }

                slot.CachedMessage = null;
                updated = slot.GetOrCreateMessage();
                return true;
            }
        }

        updated = default!;
        return false;
    }

    private static int FindEvictionVictimIndex(List<ToastSlot> list, ToastPriority incomingPriority)
    {
        var span = CollectionsMarshal.AsSpan(list);
        var victimIndex = -1;
        var lowestPriority = ToastPriority.Critical;
        for (var i = 0; i < span.Length; i++)
        {
            var candidatePriority = span[i].Priority;
            if (candidatePriority > incomingPriority)
            {
                continue;
            }

            if (victimIndex < 0 || candidatePriority < lowestPriority)
            {
                victimIndex = i;
                lowestPriority = candidatePriority;
            }
        }

        return victimIndex;
    }
}
