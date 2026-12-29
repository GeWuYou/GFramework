// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     定义可注册到 <see cref="GodotSettingsShell" /> 的单个设置分组页签契约。
/// </summary>
/// <remarks>
///     支持两种接入方式：
///     1. 独立实现本接口自主管理草稿编辑态与事务；
///     2. 实现 <see cref="IGameSettingsSection{TDraft}" /> 并通过
///        <see cref="SettingsShellController.ConfigureDraft{TDraft}" /> /
///        <see cref="SettingsShellController.RegisterDraftSection{TDraft}" /> 共享跨分组
///        <see cref="GFramework.Game.Setting.SettingsDraftController{TDraft}" />。
/// </remarks>
public interface IGameSettingsSection
{
    /// <summary>获取在当前设置外壳中唯一且稳定的分组标识。</summary>
    string SectionId
    {
        get;
    }

    /// <summary>获取展示在页签栏中的分组标题（语言切换后应返回最新本地化文案）。</summary>
    string Title
    {
        get;
    }

    /// <summary>获取用于页签排序的数值（数值越小越靠前，可参考 <see cref="SettingsSectionOrders" />）。</summary>
    int Order
    {
        get;
    }

    /// <summary>获取当前分组是否存在尚未提交的编辑草稿差异。</summary>
    bool IsDirty
    {
        get;
    }

    /// <summary>当当前分组的 <see cref="IsDirty" /> 状态发生变化时触发。</summary>
    event EventHandler? DirtyStateChanged;

    /// <summary>使用外壳提供的统一行控件工厂构建当前分组的 Godot 控件树。</summary>
    /// <param name="rows">统一风格的设置行工厂。</param>
    /// <returns>挂载至外壳内容区域的根 <see cref="Control" />。</returns>
    Control BuildContent(SettingsRowFactory rows);

    /// <summary>从当前生效的设置源刷新控件与草稿状态（通常在弹窗重新打开或回滚后调用）。</summary>
    void RefreshFromSource();

    /// <summary>在运行期切换界面语言后刷新当前分组内所有已构建控件的本地化标签与文案。</summary>
    void RefreshLocalizedTexts();

    /// <summary>
    ///     当用户按下取消/返回输入（如 <c>ui_cancel</c> / Escape）且本分组处于激活态时由外壳优先询问。
    ///     若本分组正在捕获按键重绑等子状态，可取消该子状态并返回 <see langword="true" /> 以阻止外壳整体取消或关闭。
    /// </summary>
    /// <returns>已消费本次取消输入返回 <see langword="true" />；未消费交由外壳继续处理返回 <see langword="false" />。</returns>
    bool HandleCancelInput();

    /// <summary>将当前分组中已修改的草稿提交应用并持久化。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示提交完成的异步任务。</returns>
    Task ApplyAsync(CancellationToken cancellationToken = default);

    /// <summary>放弃当前分组未提交的草稿并回滚任何实时预览变更。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示回滚完成的异步任务。</returns>
    Task RevertAsync(CancellationToken cancellationToken = default);

    /// <summary>将当前分组的设置恢复为默认值并刷新展示。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示恢复默认完成的异步任务。</returns>
    Task ResetToDefaultsAsync(CancellationToken cancellationToken = default);
}
