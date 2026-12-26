// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.UI;

namespace GFramework.Godot.Text;

/// <summary>
///     将 <see cref="TypewriterRevealState" /> 绑定到 <see cref="RichTextLabel" /> 或 <see cref="Label" /> 的轻薄逐字揭示驱动器，
///     自动尊重 <see cref="GodotUiMotion.GlobalReducedMotion" /> 并在揭示完成时触发事件。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Mutates live Godot Label/RichTextLabel VisibleCharacters.")]
public sealed class GodotTypewriterReveal
{
    private readonly TypewriterRevealState _state = new();
    private RichTextLabel? _richLabel;
    private Label? _plainLabel;
    private bool _completionRaised = true;

    /// <summary>获取底层纯托管打字机状态机。</summary>
    public TypewriterRevealState State => _state;

    /// <summary>当文本全部揭示完成时触发（每次 <see cref="Play" /> 至多触发一次）。</summary>
    public event EventHandler? Completed;

    /// <summary>当新字符被揭示时触发（可用于触发打字音效）。</summary>
    public event EventHandler<TypewriterCharactersRevealedEventArgs>? CharactersRevealed;

    /// <summary>绑定目标 <see cref="RichTextLabel" /> 控件。</summary>
    /// <param name="label">目标富文本标签。</param>
    public void Bind(RichTextLabel label)
    {
        _richLabel = label ?? throw new ArgumentNullException(nameof(label));
        _plainLabel = null;
    }

    /// <summary>绑定目标 <see cref="Label" /> 控件。</summary>
    /// <param name="label">目标纯文本标签。</param>
    public void Bind(Label label)
    {
        _plainLabel = label ?? throw new ArgumentNullException(nameof(label));
        _richLabel = null;
    }

    /// <summary>向已绑定标签写入文本并开始逐字揭示（减少动态开启时瞬间完整展示）。</summary>
    /// <param name="text">完整展示文本（对于 <see cref="RichTextLabel" /> 可为 BBCode 文本）。</param>
    /// <param name="instantOverride">可选覆写是否立即揭示；为空时自动跟随 <see cref="GodotUiMotion.GlobalReducedMotion" />。</param>
    public void Play(string text, bool? instantOverride = null)
    {
        var instant = instantOverride ?? GodotUiMotion.GlobalReducedMotion;
        string parsedPlain;
        if (_richLabel is not null && GodotObject.IsInstanceValid(_richLabel))
        {
            _richLabel.Text = text ?? string.Empty;
            parsedPlain = _richLabel.GetParsedText();
        }
        else if (_plainLabel is not null && GodotObject.IsInstanceValid(_plainLabel))
        {
            _plainLabel.Text = text ?? string.Empty;
            parsedPlain = _plainLabel.Text;
        }
        else
        {
            parsedPlain = text ?? string.Empty;
        }

        _state.Start(parsedPlain, instant);
        _completionRaised = false;
        SyncVisibleCharacters();
        CheckRaiseCompleted();
    }

    /// <summary>在 <c>_Process</c> 中推进逐字揭示。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    public void Update(double deltaSeconds)
    {
        var revealed = _state.Advance(deltaSeconds);
        if (revealed > 0)
        {
            SyncVisibleCharacters();
            CharactersRevealed?.Invoke(this, new TypewriterCharactersRevealedEventArgs(revealed));
            CheckRaiseCompleted();
        }
    }

    /// <summary>立即跳过剩余打字机动画并显示完整文本。</summary>
    public void Skip()
    {
        if (_state.Skip())
        {
            SyncVisibleCharacters();
            CheckRaiseCompleted();
        }
    }

    private void SyncVisibleCharacters()
    {
        var count = _state.IsCompleted ? -1 : _state.VisibleCharacters;
        if (_richLabel is not null && GodotObject.IsInstanceValid(_richLabel))
        {
            _richLabel.VisibleCharacters = count;
        }
        else if (_plainLabel is not null && GodotObject.IsInstanceValid(_plainLabel))
        {
            _plainLabel.VisibleCharacters = count;
        }
    }

    private void CheckRaiseCompleted()
    {
        if (!_completionRaised && _state.IsCompleted)
        {
            _completionRaised = true;
            Completed?.Invoke(this, EventArgs.Empty);
        }
    }
}
