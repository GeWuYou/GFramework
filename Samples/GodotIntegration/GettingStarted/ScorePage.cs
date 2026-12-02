// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Events;
using GFramework.Godot.UI;
using Godot;

namespace GodotIntegration.GettingStarted;

/// <summary>Owns the score subscription only for the lifetime of this view.</summary>
public partial class ScorePage : Label, IGodotUiLifecycle
{
    private Event<int>? _scoreChanged;
    private int _initialScore;
    private IDisposable? _subscription;

    /// <summary>Stores dependencies while the route root is still detached.</summary>
    /// <param name="scoreChanged">Event owned by the host.</param>
    /// <param name="initialScore">Initial score supplied by the route.</param>
    public void Configure(Event<int> scoreChanged, int initialScore)
    {
        _scoreChanged = scoreChanged;
        _initialScore = initialScore;
    }

    /// <inheritdoc />
    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ShowScore(_initialScore);
        _subscription ??= (_scoreChanged ?? throw new InvalidOperationException("Missing route binding."))
            .Register(ShowScore);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task CloseAsync(CancellationToken cancellationToken = default)
    {
        ReleaseSubscription();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override void _ExitTree() => ReleaseSubscription();

    private void ReleaseSubscription()
    {
        var subscription = _subscription;
        _subscription = null;
        subscription?.Dispose();
    }

    private void ShowScore(int score)
    {
        Text = string.Create(CultureInfo.InvariantCulture, $"Score: {score}");
    }
}
