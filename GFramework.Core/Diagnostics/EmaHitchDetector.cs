// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Diagnostics;

/// <summary>
///     纯托管零稳态分配指数移动平均（EMA）自适应帧卡顿检测器：
///     结合相对基线倍数、绝对上下限阈值、启动预热帧与多原因抑制/恢复后 2 帧宽限窗口，
///     既能识别 60 FPS 环境下的突发卡顿，又能避免在低帧率设备或切窗恢复首帧产生误报。
/// </summary>
public sealed class EmaHitchDetector
{
    private readonly double _alpha;
    private readonly double _absoluteThresholdMs;
    private readonly double _relativeMultiplier;
    private readonly double _severeThresholdMs;
    private readonly double _emaUpdateClampMs;
    private readonly int _warmupFrames;
    private readonly int _postResumeSuppressionFrames;
    private readonly HashSet<string> _suppressions = new(StringComparer.Ordinal);
    private double _emaMs;
    private int _observedFrames;
    private int _graceFramesRemaining;
    private long _totalHitches;
    private long _severeHitches;
    private bool _hasBaseline;

    /// <summary>使用可选配置初始化 EMA 自适应卡顿检测器。</summary>
    /// <param name="options">可选检测参数；为空时使用默认配置。</param>
    public EmaHitchDetector(EmaHitchDetectorOptions? options = null)
    {
        var opt = options ?? new EmaHitchDetectorOptions();
        _alpha = double.IsFinite(opt.EmaAlpha) ? Math.Clamp(opt.EmaAlpha, 0.005, 1.0) : 0.10;
        _absoluteThresholdMs = double.IsFinite(opt.AbsoluteThresholdMs) ? Math.Max(4.0, opt.AbsoluteThresholdMs) : 33.3;
        _relativeMultiplier = double.IsFinite(opt.RelativeMultiplier) ? Math.Max(1.0, opt.RelativeMultiplier) : 2.0;
        _severeThresholdMs = double.IsFinite(opt.SevereThresholdMs)
            ? Math.Max(_absoluteThresholdMs, opt.SevereThresholdMs)
            : Math.Max(_absoluteThresholdMs, 50.0);
        _emaUpdateClampMs = double.IsFinite(opt.EmaUpdateClampMs) ? Math.Max(8.0, opt.EmaUpdateClampMs) : 50.0;
        _warmupFrames = Math.Clamp(opt.WarmupFrames, 0, 600);
        _postResumeSuppressionFrames = Math.Clamp(opt.PostResumeSuppressionFrames, 0, 60);
    }

    /// <summary>获取当前帧耗时指数移动平均基线（毫秒）。</summary>
    public double EmaFrameMs => _emaMs;

    /// <summary>获取当前是否已进入至少一个激活的外部抑制原因（如失焦、暂停或切场）。</summary>
    public bool IsSuppressed => _suppressions.Count > 0;

    /// <summary>获取当前剩余的恢复宽限抑制帧数。</summary>
    public int GraceFramesRemaining => _graceFramesRemaining;

    /// <summary>获取累计观测到的有效样本帧数。</summary>
    public int ObservedFrames => _observedFrames;

    /// <summary>获取累计检测到的卡顿总次数。</summary>
    public long TotalHitchCount => _totalHitches;

    /// <summary>获取累计检测到的严重卡顿次数。</summary>
    public long SevereHitchCount => _severeHitches;

    /// <summary>压入一个卡顿检测抑制原因（如 <c>"focus_loss"</c> 或 <c>"pause"</c>）。</summary>
    /// <param name="reason">抑制来源标识。</param>
    public void Suppress(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return;
        }

        _suppressions.Add(reason);
    }

    /// <summary>
    ///     移除指定抑制原因；当所有抑制原因全部解除时自动挂载恢复宽限抑制帧（默认 2 帧）以屏蔽首帧时钟跳变。
    /// </summary>
    /// <param name="reason">抑制来源标识。</param>
    public void Resume(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return;
        }

        if (_suppressions.Remove(reason) && _suppressions.Count == 0)
        {
            TriggerGraceFrames(_postResumeSuppressionFrames);
        }
    }

    /// <summary>手动触发一段连续恢复宽限抑制帧（与现有剩余帧数取较大值）。</summary>
    /// <param name="frames">要抑制的帧数。</param>
    public void TriggerGraceFrames(int frames)
    {
        if (frames > 0)
        {
            _graceFramesRemaining = Math.Max(_graceFramesRemaining, frames);
        }
    }

    /// <summary>
    ///     评估单帧耗时是否构成自适应卡顿尖刺并更新 EMA 基线（稳态零托管堆分配）。
    /// </summary>
    /// <param name="frameMs">当前帧耗时（毫秒）。</param>
    /// <param name="evaluation">输出本次评估的结构化详情。</param>
    /// <returns>判定为卡顿时返回 <see langword="true" />。</returns>
    public bool EvaluateFrame(double frameMs, out EmaHitchEvaluation evaluation)
    {
        if (!double.IsFinite(frameMs) || frameMs < 0.0)
        {
            evaluation = new EmaHitchEvaluation(
                IsHitch: false,
                IsSevere: false,
                WasSuppressed: true,
                FrameMs: 0.0,
                EmaBaselineMs: _emaMs,
                EffectiveThresholdMs: _absoluteThresholdMs,
                RatioToEma: 0.0);
            return false;
        }

        if (_suppressions.Count > 0)
        {
            evaluation = CreateSuppressedEvaluation(frameMs);
            return false;
        }

        if (_graceFramesRemaining > 0)
        {
            _graceFramesRemaining--;
            evaluation = CreateSuppressedEvaluation(frameMs);
            return false;
        }

        var baselineBefore = _hasBaseline ? _emaMs : frameMs;
        var effectiveThreshold = Math.Max(_absoluteThresholdMs, baselineBefore * _relativeMultiplier);
        var ratio = baselineBefore > 0.001 ? frameMs / baselineBefore : 1.0;

        var inWarmup = _observedFrames < _warmupFrames;
        var isSevere = !inWarmup && frameMs >= _severeThresholdMs;
        var isHitch = !inWarmup && (isSevere || frameMs >= effectiveThreshold);

        if (isHitch)
        {
            _totalHitches++;
            if (isSevere)
            {
                _severeHitches++;
            }
        }

        UpdateBaseline(frameMs);
        _observedFrames++;

        evaluation = new EmaHitchEvaluation(
            isHitch,
            isSevere,
            inWarmup,
            frameMs,
            baselineBefore,
            effectiveThreshold,
            ratio);
        return isHitch;
    }

    /// <summary>重置 EMA 基线、观测计数、宽限帧与累计卡顿计数（保留当前激活的外部抑制原因）。</summary>
    public void Reset()
    {
        _emaMs = 0.0;
        _hasBaseline = false;
        _observedFrames = 0;
        _graceFramesRemaining = 0;
        _totalHitches = 0L;
        _severeHitches = 0L;
    }

    private EmaHitchEvaluation CreateSuppressedEvaluation(double frameMs)
    {
        var baseline = _hasBaseline ? _emaMs : frameMs;
        var threshold = Math.Max(_absoluteThresholdMs, baseline * _relativeMultiplier);
        var ratio = baseline > 0.001 ? frameMs / baseline : 0.0;
        return new EmaHitchEvaluation(
            IsHitch: false,
            IsSevere: false,
            WasSuppressed: true,
            frameMs,
            baseline,
            threshold,
            ratio);
    }

    private void UpdateBaseline(double frameMs)
    {
        var clampedSample = Math.Min(frameMs, _emaUpdateClampMs);
        if (!_hasBaseline)
        {
            _emaMs = clampedSample;
            _hasBaseline = true;
            return;
        }

        _emaMs = ((1.0 - _alpha) * _emaMs) + (_alpha * clampedSample);
    }
}
