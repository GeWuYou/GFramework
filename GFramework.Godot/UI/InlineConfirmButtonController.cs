// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     纯托管内联二次确认按钮状态机：用于「恢复默认」「删除存档」等破坏性操作的原位二次点击确认，
///     首次点击进入武装倒计时窗口（默认 <c>4.0</c> 秒），窗口内再次点击返回 <see langword="true" /> 执行确认，
///     超时或切页/关窗时自动复位，免去额外的模态确认弹窗样板。
/// </summary>
/// <param name="confirmWindowSeconds">武装确认超时窗口（秒，默认 <c>4.0f</c>，非正或非有限值自动回退至 <c>4.0f</c>）。</param>
public sealed class InlineConfirmButtonController(float confirmWindowSeconds = 4.0f)
{
    private readonly float _confirmWindowSeconds = float.IsFinite(confirmWindowSeconds) && confirmWindowSeconds > 0f
        ? confirmWindowSeconds
        : 4.0f;
    private bool _isArmed;
    private float _remainingSeconds;

    /// <summary>获取配置的确认超时窗口时长（秒）。</summary>
    public float ConfirmWindowSeconds => _confirmWindowSeconds;

    /// <summary>获取当前是否正处于等待二次点击确认的武装态。</summary>
    public bool IsArmed => _isArmed;

    /// <summary>获取当前武装态剩余时间（秒）；未武装时为 <c>0</c>。</summary>
    public float RemainingSeconds => _remainingSeconds;

    /// <summary>当武装状态变化（进入武装态、确认复位或超时复位）时触发。</summary>
    public event EventHandler? StateChanged;

    /// <summary>
    ///     处理一次按钮点击：若当前未武装则进入武装倒计时并返回 <see langword="false" />；
    ///     若当前已武装则立即复位并返回 <see langword="true" /> 表示用户已二次确认。
    /// </summary>
    /// <returns>已完成二次确认返回 <see langword="true" />；首次点击进入武装态返回 <see langword="false" />。</returns>
    public bool ConfirmOrArm()
    {
        if (_isArmed)
        {
            Reset();
            return true;
        }

        Arm();
        return false;
    }

    /// <summary>主动进入或刷新武装倒计时窗口。</summary>
    public void Arm()
    {
        var wasArmed = _isArmed;
        _isArmed = true;
        _remainingSeconds = _confirmWindowSeconds;
        if (!wasArmed)
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>推进倒计时（通常在 <c>_Process(double delta)</c> 中调用）；超时后自动复位并触发 <see cref="StateChanged" />。</summary>
    /// <param name="deltaSeconds">帧增量时间（秒）。</param>
    /// <returns>若本次步进导致超时复位则返回 <see langword="true" />。</returns>
    public bool Step(float deltaSeconds)
    {
        if (!_isArmed || !float.IsFinite(deltaSeconds) || deltaSeconds <= 0f)
        {
            return false;
        }

        _remainingSeconds -= deltaSeconds;
        if (_remainingSeconds <= 0f)
        {
            Reset();
            return true;
        }

        return false;
    }

    /// <summary>立即退出武装态并清零倒计时。</summary>
    public void Reset()
    {
        if (!_isArmed && _remainingSeconds <= 0f)
        {
            return;
        }

        _isArmed = false;
        _remainingSeconds = 0f;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
