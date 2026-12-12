// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.Scene;
using Godot;

namespace GodotIntegration.GettingStarted;

/// <summary>Minimal native curtain whose tip is managed exclusively by the framework.</summary>
internal sealed partial class TransitionProbe : GodotSceneTransitionCurtain
{
    private readonly ColorRect _curtain = new();

    /// <summary>Gets the probe tip observed after each transition.</summary>
    internal Control Tip { get; } = new();

    /// <inheritdoc />
    protected override Control Curtain => _curtain;

    /// <inheritdoc />
    protected override Control TipLayer => Tip;

    /// <inheritdoc />
    protected override double HoldSeconds => 0;

    /// <inheritdoc />
    protected override bool PrepareTransition() => true;

    /// <inheritdoc />
    public override void _Ready()
    {
        AddChild(_curtain);
        AddChild(Tip);
        HideImmediately();
    }
}
