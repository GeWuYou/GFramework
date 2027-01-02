// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Setting;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     定义共享跨分组 <see cref="SettingsDraftController{TDraft}" /> 的强类型设置分组契约，
///     使音频、画面、键位、无障碍与语言等页签围绕同一事务草稿协同追踪脏状态、实时预览、原子提交、回滚与分组默认重置。
/// </summary>
/// <typeparam name="TDraft">跨分组共享的设置草稿快照类型。</typeparam>
public interface IGameSettingsSection<TDraft>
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

    /// <summary>获取用于页签排序的数值（可参考 <see cref="SettingsSectionOrders" />）。</summary>
    int Order
    {
        get;
    }

    /// <summary>使用统一行工厂与共享草稿控制器构建本分组的 Godot 控件树。</summary>
    /// <param name="rows">统一风格的设置行工厂（返回含标签与控件句柄的元组以支持本地化刷新）。</param>
    /// <param name="draft">跨分组共享的事务型草稿控制器。</param>
    /// <returns>挂载至外壳内容区域的根 <see cref="Control" />。</returns>
    Control BuildContent(SettingsRowFactory rows, SettingsDraftController<TDraft> draft);

    /// <summary>将最新草稿快照中的本分组字段同步刷新到已构建的控件展示。</summary>
    /// <param name="draft">当前草稿快照。</param>
    void SyncFromDraft(TDraft draft);

    /// <summary>在语言切换后刷新本分组内所有标签、选项与提示文案。</summary>
    void RefreshLocalizedTexts();

    /// <summary>
    ///     当用户触发取消输入且本分组处于激活态时由外壳优先询问。
    ///     若本分组消费了取消输入（例如中止正在监听的改键行）则返回 <see langword="true" />。
    /// </summary>
    /// <returns>已消费返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool HandleCancelInput();

    /// <summary>
    ///     返回仅将本分组负责的字段重置为 <paramref name="defaultDraft" />、同时保留其他分组草稿修改的新草稿快照。
    /// </summary>
    /// <param name="currentDraft">当前完整草稿快照。</param>
    /// <param name="defaultDraft">完整默认设置快照。</param>
    /// <returns>合并后的新草稿快照。</returns>
    TDraft ResetSectionToDefaults(TDraft currentDraft, TDraft defaultDraft);

    /// <summary>
    ///     清理本分组的瞬态交互状态（例如正在监听的改键行、未确认的二次点击武装态或临时状态提示）。
    ///     当设置弹窗切换离开本分组或关闭/取消弹窗时调用；默认空实现以保持既有分组二进制与源码兼容。
    /// </summary>
    void ResetTransientState()
    {
    }
}
