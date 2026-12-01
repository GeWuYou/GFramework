// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GodotIntegration.GettingStarted;

/// <summary>Native scene root that reports destruction even when it never enters the tree.</summary>
public partial class QuickStartSceneProbe : Control
{
    /// <summary>Gets the number of pre-delete notifications observed by the native smoke test.</summary>
    internal static int Freed
    {
        get;
        private set;
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
            Freed++;
    }
}
