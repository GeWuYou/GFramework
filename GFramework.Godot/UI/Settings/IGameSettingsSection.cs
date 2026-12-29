// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     定义可注册到 <see cref="GodotSettingsShell" /> 的单个设置分组页签契约。
/// </summary>
/// <remarks>
///     每个设置分组自主管理其草稿编辑态、脏状态通知、视图构建及事务性应用/回滚/恢复默认逻辑，
///     从而使外壳容器（<see cref="GodotSettingsShell" />）无需耦合任何具体设置模型。
/// </remarks>
public interface IGameSettingsSection
{
    /// <summary>获取在当前设置外壳中唯一且稳定的分组标识。</summary>
    string SectionId
    {
        get;
    }

    /// <summary>获取展示在页签栏中的分组标题（建议已通过本地化服务解析）。</summary>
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
