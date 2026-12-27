// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;

namespace GodotIntegration.GettingStarted;

/// <summary>Ordinary Control scene configured by its owning route factory before mounting.</summary>
public partial class QuickStartPage : CenterContainer
{
    // #region dogfood-get-node
    [GetNode("Panel/Content/Title")]
    private Label _title = null!;

    [GetNode("Panel/Content/OpenConfirm")]
    private Button _openConfirm = null!;
    // #endregion dogfood-get-node

    private QuickStartItem _item = null!;
    private Action _confirm = null!;

    /// <summary>Receives the registered resource and the one action needed by this view.</summary>
    /// <param name="item">Borrowed display data.</param>
    /// <param name="confirm">Observed host action.</param>
    public void Configure(QuickStartItem item, Action confirm)
    {
        _item = item;
        _confirm = confirm;
    }

    // #region dogfood-bind-signal
    /// <inheritdoc />
    public override void _Ready()
    {
        __InjectGetNodes_Generated();
        __BindNodeSignals_Generated();
        _title.Text = _item.Title;
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        __UnbindNodeSignals_Generated();
    }

    [BindNodeSignal(nameof(_openConfirm), nameof(BaseButton.Pressed))]
    private void OnOpenConfirmPressed() => _confirm();
    // #endregion dogfood-bind-signal
}
