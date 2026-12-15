// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common;

/// <summary>
///     带迟滞防抖（Hysteresis）的帧预算质量治理器：根据帧耗时的平滑趋势在 <c>[0, MaxDegradationTier]</c> 之间自动升降级，
///     防止单帧抖动导致画质/特效档位频繁震荡。
/// </summary>
public sealed class FrameBudgetGovernor
{
    private readonly FrameBudgetOptions _options;
    private double _smoothedFrameMs;
    private bool _hasSample;
    private int _badStreak;
    private int _goodStreak;

    /// <summary>
    ///     使用指定选项初始化帧预算治理器。
    /// </summary>
    /// <param name="options">可选配置对象；为空时使用默认阈值。</param>
    /// <exception cref="ArgumentOutOfRangeException">阈值或窗口参数无效时抛出。</exception>
    public FrameBudgetGovernor(FrameBudgetOptions? options = null)
    {
        _options = options ?? new FrameBudgetOptions();
        Validate(_options);
    }

    /// <summary>获取当前生效的降级档位（0 为满画质，值越大降级程度越高）。</summary>
    public int CurrentTier
    {
        get;
        private set;
    }

    /// <summary>获取最近计算得到的平滑帧耗时（毫秒）。</summary>
    public double SmoothedFrameMs => _smoothedFrameMs;

    /// <summary>获取当前已配置的最高降级档位。</summary>
    public int MaxDegradationTier => _options.MaxDegradationTier;

    /// <summary>
    ///     上报单帧持续时间（毫秒）并评估是否需要调整降级档位。
    /// </summary>
    /// <param name="frameDeltaMs">当前帧耗时（毫秒）；非有限值或负值会被忽略。</param>
    /// <returns>本次上报导致 <see cref="CurrentTier" /> 变化时返回 <see langword="true" />。</returns>
    public bool RecordFrameMs(double frameDeltaMs)
    {
        if (!double.IsFinite(frameDeltaMs) || frameDeltaMs < 0.0)
        {
            return false;
        }

        _smoothedFrameMs = _hasSample
            ? (_smoothedFrameMs * (1.0 - _options.SmoothingAlpha)) + (frameDeltaMs * _options.SmoothingAlpha)
            : frameDeltaMs;
        _hasSample = true;

        if (_smoothedFrameMs >= _options.DegradeThresholdMs)
        {
            _goodStreak = 0;
            if (CurrentTier < _options.MaxDegradationTier)
            {
                _badStreak++;
                if (_badStreak >= _options.DegradeConsecutiveFrames)
                {
                    CurrentTier++;
                    _badStreak = 0;
                    return true;
                }
            }
        }
        else if (_smoothedFrameMs <= _options.RecoverThresholdMs)
        {
            _badStreak = 0;
            if (CurrentTier > 0)
            {
                _goodStreak++;
                if (_goodStreak >= _options.RecoverConsecutiveFrames)
                {
                    CurrentTier--;
                    _goodStreak = 0;
                    return true;
                }
            }
        }
        else
        {
            _badStreak = 0;
            _goodStreak = 0;
        }

        return false;
    }

    /// <summary>上报单帧持续时间（秒）并评估降级档位。</summary>
    /// <param name="frameDeltaSeconds">当前帧耗时（秒）。</param>
    /// <returns>档位发生变化返回 <see langword="true" />。</returns>
    public bool RecordFrameSeconds(double frameDeltaSeconds) => RecordFrameMs(frameDeltaSeconds * 1000.0);

    /// <summary>重置平滑帧耗时、连续计数与当前降级档位至满画质（0）。</summary>
    public void Reset()
    {
        CurrentTier = 0;
        _smoothedFrameMs = 0.0;
        _hasSample = false;
        _badStreak = 0;
        _goodStreak = 0;
    }

    private static void Validate(FrameBudgetOptions options)
    {
        if (!double.IsFinite(options.DegradeThresholdMs) || options.DegradeThresholdMs <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "DegradeThresholdMs must be positive.");
        }

        if (!double.IsFinite(options.RecoverThresholdMs) || options.RecoverThresholdMs <= 0.0 ||
            options.RecoverThresholdMs >= options.DegradeThresholdMs)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                "RecoverThresholdMs must be positive and strictly less than DegradeThresholdMs.");
        }

        if (!double.IsFinite(options.SmoothingAlpha) || options.SmoothingAlpha <= 0.0 || options.SmoothingAlpha > 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "SmoothingAlpha must be in (0, 1].");
        }

        if (options.DegradeConsecutiveFrames < 1 || options.RecoverConsecutiveFrames < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Consecutive frame thresholds must be >= 1.");
        }

        if (options.MaxDegradationTier < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "MaxDegradationTier must be >= 1.");
        }
    }
}
