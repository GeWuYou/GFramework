// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Text;

/// <summary>
///     纯托管逐字打字机揭示状态机：按字符速率与中英文标点停顿推进可见字符计数，支持无障碍减少动态瞬间揭示与手动快进跳过。
/// </summary>
public sealed class TypewriterRevealState
{
    private string _plainText = string.Empty;
    private double _charBudget;
    private double _pauseRemaining;

    /// <summary>获取或设置每秒揭示字符速率（默认 <c>42.0</c> 字符/秒）。</summary>
    public double CharactersPerSecond { get; set; } = 42.0;

    /// <summary>获取或设置句末标点（如 <c>. ! ? 。 ！ ？</c>）额外停顿秒数（默认 <c>0.18</c> 秒）。</summary>
    public double SentencePauseSeconds { get; set; } = 0.18;

    /// <summary>获取或设置句中停顿标点（如 <c>, ; : ， ； ：</c>）额外停顿秒数（默认 <c>0.08</c> 秒）。</summary>
    public double ClausePauseSeconds { get; set; } = 0.08;

    /// <summary>获取当前纯文本总字符数。</summary>
    public int TotalCharacters => _plainText.Length;

    /// <summary>获取当前已揭示的可见字符数。</summary>
    public int VisibleCharacters
    {
        get;
        private set;
    }

    /// <summary>获取当前文本是否已全部揭示完毕。</summary>
    public bool IsCompleted => VisibleCharacters >= _plainText.Length;

    /// <summary>获取当前揭示进度（<c>[0, 1]</c>）。</summary>
    public float Progress => _plainText.Length == 0 ? 1f : Math.Clamp((float)VisibleCharacters / _plainText.Length, 0f, 1f);

    /// <summary>开启一段新文本的逐字揭示；若 <paramref name="instant" /> 为 <see langword="true" />（如减少动态开启）则立即全部显示。</summary>
    /// <param name="plainText">待揭示的纯文本内容（用于计算总字数与标点停顿）。</param>
    /// <param name="instant">是否立即全部揭示。</param>
    public void Start(string? plainText, bool instant = false)
    {
        _plainText = plainText ?? string.Empty;
        _charBudget = 0.0;
        _pauseRemaining = 0.0;
        VisibleCharacters = instant ? _plainText.Length : 0;
    }

    /// <summary>立即跳过剩余动画并展示全部字符。</summary>
    /// <returns>若本次调用导致可见字符数变化返回 <see langword="true" />。</returns>
    public bool Skip()
    {
        if (IsCompleted)
        {
            return false;
        }

        VisibleCharacters = _plainText.Length;
        _charBudget = 0.0;
        _pauseRemaining = 0.0;
        return true;
    }

    /// <summary>按帧时间推进逐字揭示状态。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>本帧新增揭示的字符数（0 表示无变化）。</returns>
    public int Advance(double deltaSeconds)
    {
        if (IsCompleted || !double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0)
        {
            return 0;
        }

        var remainingDelta = deltaSeconds;
        if (_pauseRemaining > 0.0)
        {
            var consumed = Math.Min(remainingDelta, _pauseRemaining);
            _pauseRemaining -= consumed;
            remainingDelta -= consumed;
            if (remainingDelta <= 0.0)
            {
                return 0;
            }
        }

        var cps = double.IsFinite(CharactersPerSecond) && CharactersPerSecond > 0.0 ? CharactersPerSecond : 42.0;
        _charBudget += remainingDelta * cps;
        var revealed = 0;
        while (_charBudget >= 1.0 && VisibleCharacters < _plainText.Length)
        {
            _charBudget -= 1.0;
            var ch = _plainText[VisibleCharacters];
            VisibleCharacters++;
            revealed++;
            var pause = GetPunctuationPause(ch);
            if (pause > 0.0 && VisibleCharacters < _plainText.Length)
            {
                _pauseRemaining = pause;
                _charBudget = 0.0;
                break;
            }
        }

        return revealed;
    }

    private double GetPunctuationPause(char ch) => ch switch
    {
        '.' or '!' or '?' or '。' or '！' or '？' or '…' => Math.Max(0.0, SentencePauseSeconds),
        ',' or ';' or ':' or '，' or '；' or '：' or '、' => Math.Max(0.0, ClausePauseSeconds),
        _ => 0.0,
    };
}
