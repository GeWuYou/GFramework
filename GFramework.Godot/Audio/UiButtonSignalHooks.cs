// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     封装纯托管按钮事件订阅/退订与状态查询钩子集合，供 <see cref="UiButtonAudioBindingCore" /> 使用。
/// </summary>
internal sealed class UiButtonSignalHooks
{
    /// <summary>获取或设置订阅悬停事件的委托。</summary>
    public required Action<Action> SubscribeHover
    {
        get; init;
    }

    /// <summary>获取或设置退订悬停事件的委托。</summary>
    public required Action<Action> UnsubscribeHover
    {
        get; init;
    }

    /// <summary>获取或设置订阅焦点事件的委托。</summary>
    public required Action<Action> SubscribeFocus
    {
        get; init;
    }

    /// <summary>获取或设置退订焦点事件的委托。</summary>
    public required Action<Action> UnsubscribeFocus
    {
        get; init;
    }

    /// <summary>获取或设置订阅点击事件的委托。</summary>
    public required Action<Action> SubscribePressed
    {
        get; init;
    }

    /// <summary>获取或设置退订点击事件的委托。</summary>
    public required Action<Action> UnsubscribePressed
    {
        get; init;
    }

    /// <summary>获取或设置订阅退出场景树事件的委托。</summary>
    public required Action<Action> SubscribeTreeExiting
    {
        get; init;
    }

    /// <summary>获取或设置退订退出场景树事件的委托。</summary>
    public required Action<Action> UnsubscribeTreeExiting
    {
        get; init;
    }

    /// <summary>获取或设置查询按钮禁用状态的委托。</summary>
    public required Func<bool> IsDisabled
    {
        get; init;
    }

    /// <summary>获取或设置查询按钮是否存在外部自定义点击标记的委托。</summary>
    public required Func<bool> HasExternalCustomClick
    {
        get; init;
    }

    /// <summary>获取或设置查询按钮是否已标记待释放的委托。</summary>
    public required Func<bool> IsQueuedForDeletion
    {
        get; init;
    }

    /// <summary>获取或设置解绑完成后的清理回调。</summary>
    public required Action OnDetached
    {
        get; init;
    }
}
