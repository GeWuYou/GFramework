// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     纯托管悬浮检查卡延迟显示与移出宽限状态机：
///     在鼠标/焦点进入锚点后等待 <see cref="ShowDelaySeconds" /> 再显示卡片，
///     移出后保留 <see cref="HideGraceSeconds" /> 宽限期以允许平滑移动至卡片或相邻条目，避免闪烁。
/// </summary>
/// <param name="showDelaySeconds">悬停显示延迟（秒，默认 <see cref="GodotUiMotionTokens.HoverCardShowDelaySeconds" />）。</param>
/// <param name="hideGraceSeconds">移出隐藏宽限期（秒，默认 <see cref="GodotUiMotionTokens.HoverCardHideGraceSeconds" />）。</param>
public sealed class HoverCardDelayController(
    float showDelaySeconds = GodotUiMotionTokens.HoverCardShowDelaySeconds,
    float hideGraceSeconds = GodotUiMotionTokens.HoverCardHideGraceSeconds)
{
    private readonly float _showDelaySeconds = float.IsFinite(showDelaySeconds) && showDelaySeconds >= 0f
        ? showDelaySeconds
        : GodotUiMotionTokens.HoverCardShowDelaySeconds;
    private readonly float _hideGraceSeconds = float.IsFinite(hideGraceSeconds) && hideGraceSeconds >= 0f
        ? hideGraceSeconds
        : GodotUiMotionTokens.HoverCardHideGraceSeconds;
    private string? _pendingKey;
    private string? _activeKey;
    private float _showElapsed;
    private float _hideElapsed;
    private bool _isPointerInsideTrigger;
    private bool _isPointerInsideCard;

    /// <summary>获取配置的显示延迟时长（秒）。</summary>
    public float ShowDelaySeconds => _showDelaySeconds;

    /// <summary>获取配置的隐藏宽限时长（秒）。</summary>
    public float HideGraceSeconds => _hideGraceSeconds;

    /// <summary>获取当前是否已进入可见态。</summary>
    public bool IsVisible => _activeKey is not null;

    /// <summary>获取当前正在展示的卡片键；隐藏时为 <see langword="null" />。</summary>
    public string? ActiveKey => _activeKey;

    /// <summary>获取当前等待显示倒计时的候选卡片键。</summary>
    public string? PendingKey => _pendingKey;

    /// <summary>记录指针/焦点进入指定触发锚点。</summary>
    /// <param name="key">目标卡片标识键。</param>
    /// <returns>若可见态或活跃键立即发生变化则返回 <see langword="true" />。</returns>
    public bool OnTriggerEnter(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _isPointerInsideTrigger = true;
        _hideElapsed = 0f;

        if (_activeKey is not null)
        {
            var changed = !string.Equals(_activeKey, key, StringComparison.Ordinal);
            _activeKey = key;
            _pendingKey = null;
            return changed;
        }

        if (_showDelaySeconds <= 0f)
        {
            _activeKey = key;
            _pendingKey = null;
            return true;
        }

        _pendingKey = key;
        _showElapsed = 0f;
        return false;
    }

    /// <summary>记录指针/焦点离开指定触发锚点。</summary>
    /// <param name="key">离开的卡片标识键。</param>
    public void OnTriggerLeave(string key)
    {
        var matchedPending = string.Equals(_pendingKey, key, StringComparison.Ordinal);
        var matchedActive = string.Equals(_activeKey, key, StringComparison.Ordinal);
        if (matchedPending)
        {
            _pendingKey = null;
            _showElapsed = 0f;
        }

        if (matchedActive || (matchedPending && _activeKey is null))
        {
            _isPointerInsideTrigger = false;
            _hideElapsed = 0f;
        }
    }

    /// <summary>记录指针进入或离开卡片自身表面（卡片允许悬停交互时用于保持显示）。</summary>
    /// <param name="inside">指针是否位于卡片内部。</param>
    public void SetPointerInsideCard(bool inside)
    {
        _isPointerInsideCard = inside;
        if (inside)
        {
            _hideElapsed = 0f;
        }
    }

    /// <summary>推进状态机计时并返回本次步进是否触发显示或隐藏切换。</summary>
    /// <param name="deltaSeconds">帧增量时间（秒）。</param>
    /// <returns>可见态或活跃键发生变化返回 <see langword="true" />。</returns>
    public bool Step(float deltaSeconds)
    {
        if (!float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return false;
        }

        if (_activeKey is null && _pendingKey is not null && _isPointerInsideTrigger)
        {
            _showElapsed += deltaSeconds;
            if (_showElapsed >= _showDelaySeconds)
            {
                _activeKey = _pendingKey;
                _pendingKey = null;
                _showElapsed = 0f;
                return true;
            }

            return false;
        }

        if (_activeKey is not null && !_isPointerInsideTrigger && !_isPointerInsideCard)
        {
            _hideElapsed += deltaSeconds;
            if (_hideElapsed >= _hideGraceSeconds)
            {
                _activeKey = null;
                _hideElapsed = 0f;
                return true;
            }
        }

        return false;
    }

    /// <summary>立即隐藏卡片并清空全部待定状态。</summary>
    /// <returns>若先前处于可见态返回 <see langword="true" />。</returns>
    public bool HideImmediately()
    {
        var wasVisible = _activeKey is not null;
        _activeKey = null;
        _pendingKey = null;
        _showElapsed = 0f;
        _hideElapsed = 0f;
        _isPointerInsideTrigger = false;
        _isPointerInsideCard = false;
        return wasVisible;
    }
}
