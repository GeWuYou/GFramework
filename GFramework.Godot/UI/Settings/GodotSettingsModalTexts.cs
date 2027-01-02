// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     为 <see cref="GodotSettingsModal" /> 提供标题、页脚按钮与未保存更改确认弹窗的动态文案解析委托。
/// </summary>
/// <param name="Title">弹窗主标题解析委托。</param>
/// <param name="ResetAll">恢复默认按钮常规态文案解析委托。</param>
/// <param name="ResetAllConfirm">恢复默认按钮二次确认武装态文案解析委托。</param>
/// <param name="Revert">撤销按钮文案解析委托。</param>
/// <param name="Apply">保存/应用按钮文案解析委托。</param>
/// <param name="Close">关闭按钮文案解析委托。</param>
/// <param name="UnsavedConfirmArgs">可选未保存更改三态确认弹窗参数解析委托；非空时优先于直接回滚弹出确认框。</param>
public sealed record GodotSettingsModalTexts(
    Func<string>? Title = null,
    Func<string>? ResetAll = null,
    Func<string>? ResetAllConfirm = null,
    Func<string>? Revert = null,
    Func<string>? Apply = null,
    Func<string>? Close = null,
    Func<ConfirmDialogArgs>? UnsavedConfirmArgs = null)
{
    /// <summary>获取或设置顶部快捷关闭按钮文案解析委托（为空时默认显示 <c>"×"</c>）。</summary>
    public Func<string>? HeaderClose
    {
        get;
        init;
    }

    /// <summary>获取或设置状态提示横幅默认空闲文案解析委托（在未通过 <see cref="GodotSettingsModal.SetStatusMessage" /> 覆写时使用）。</summary>
    public Func<string>? DefaultStatusMessage
    {
        get;
        init;
    }
}
