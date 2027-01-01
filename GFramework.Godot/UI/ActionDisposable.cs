// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     轻量一次性委托释放器。
/// </summary>
/// <param name="onDispose">首次释放时执行的回调。</param>
internal sealed class ActionDisposable(Action onDispose) : IDisposable
{
    private Action? _onDispose = onDispose;

    /// <inheritdoc />
    public void Dispose() => Interlocked.Exchange(ref _onDispose, value: null)?.Invoke();
}
