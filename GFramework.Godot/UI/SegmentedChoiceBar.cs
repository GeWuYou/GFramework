// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     主题驱动的分段切换按钮栏（<see cref="HBoxContainer" />）：
///     使用 <c>ToggleMode = true</c> 的原生 <see cref="Button" /> 承载分类页签与模式切换，
///     支持逐项脏态角标标记（<c> •</c>）、紧凑/拉伸布局控制、单项提示与禁用、按标识选中、
///     重复点击去重与合并刷新的确定性横向焦点邻居链，避免原生 <see cref="TabBar" /> 的样式僵化。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates and wires live Godot Button and HBoxContainer controls.")]
public sealed partial class SegmentedChoiceBar : HBoxContainer
{
    private readonly List<ChoiceItem> _items = [];
    private readonly List<Button> _buttons = [];
    private int _activeIndex = -1;
    private bool _expandItems;
    private bool _focusChainDirty;
    private bool _focusChainFlushQueued;

    /// <summary>为旧版本二进制调用方保留的四参数构造重载（默认横向拉伸填充选项）。</summary>
    /// <param name="barVariation">可选外层 <see cref="HBoxContainer" /> 主题变体。</param>
    /// <param name="itemVariation">可选按钮主题变体（例如 <c>ThemeVariations.SegmentedButton</c>）。</param>
    /// <param name="minButtonSize">可选单个选项按钮最小逻辑尺寸。</param>
    /// <param name="alignment">子按钮主轴对齐方式。</param>
    public SegmentedChoiceBar(
        StringName? barVariation,
        StringName? itemVariation,
        Vector2? minButtonSize,
        AlignmentMode alignment)
        : this(barVariation, itemVariation, minButtonSize, alignment, expandItems: true)
    {
    }

    /// <summary>初始化主题驱动的分段切换按钮栏。</summary>
    /// <param name="barVariation">可选外层 <see cref="HBoxContainer" /> 主题变体。</param>
    /// <param name="itemVariation">可选按钮主题变体（例如 <c>ThemeVariations.SegmentedButton</c>）。</param>
    /// <param name="minButtonSize">可选单个选项按钮最小逻辑尺寸。</param>
    /// <param name="alignment">子按钮主轴对齐方式（默认居中）。</param>
    /// <param name="expandItems">是否横向拉伸填充选项按钮（为 <see langword="false" /> 时使用 <see cref="Control.SizeFlags.ShrinkCenter" /> 防止宽容器留白过大）。</param>
    public SegmentedChoiceBar(
        StringName? barVariation = null,
        StringName? itemVariation = null,
        Vector2? minButtonSize = null,
        AlignmentMode alignment = AlignmentMode.Center,
        bool expandItems = true)
    {
        Alignment = alignment;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (barVariation is not null && !barVariation.IsEmpty)
        {
            ThemeTypeVariation = barVariation;
        }

        ItemVariation = itemVariation;
        MinButtonSize = minButtonSize ?? new Vector2(104f, 36f);
        _expandItems = expandItems;
    }

    /// <summary>无参构造（供 Godot 节点实例化与序列化路径兼容）。</summary>
    public SegmentedChoiceBar()
        : this(barVariation: null, itemVariation: null, minButtonSize: null, alignment: AlignmentMode.Center, expandItems: true)
    {
    }

    /// <summary>获取或设置选项按钮使用的主题变体。</summary>
    public StringName? ItemVariation
    {
        get;
        set;
    }

    /// <summary>获取或设置单个选项按钮的最小逻辑尺寸。</summary>
    public Vector2 MinButtonSize
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置选项按钮是否横向拉伸填充；设为 <see langword="false" /> 时改为 <see cref="Control.SizeFlags.ShrinkCenter" />，
    ///     避免少量选项在宽容器中被过度拉长。
    /// </summary>
    public bool ExpandItems
    {
        get => _expandItems;
        set
        {
            if (_expandItems == value)
            {
                return;
            }

            _expandItems = value;
            var flags = ResolveItemHorizontalSizeFlags(value);
            for (var i = 0; i < _buttons.Count; i++)
            {
                var button = _buttons[i];
                if (GodotObject.IsInstanceValid(button))
                {
                    button.SizeFlagsHorizontal = flags;
                }
            }
        }
    }

    /// <summary>获取当前选中的索引；无选项时为 <c>-1</c>。</summary>
    public int ActiveIndex => _activeIndex;

    /// <summary>获取当前已添加的选项数量。</summary>
    public int ChoiceCount => _items.Count;

    /// <summary>获取按顺序排列的原生按钮只读缓存视图（用于焦点图连线与测试断言）。</summary>
    public IReadOnlyList<Button> Buttons => _buttons;

    /// <summary>当玩家点击某个非当前选中选项并切换选中索引时触发（可通过 <see cref="ActiveIndex" /> 读取最新索引）。</summary>
    public event EventHandler? ChoiceSelected;

    /// <inheritdoc />
    public override void _EnterTree()
    {
        base._EnterTree();
        if (_focusChainDirty)
        {
            FlushFocusChain();
        }
    }

    /// <summary>向分段栏追加一个选项按钮并标记延迟合并刷新横向焦点链。</summary>
    /// <param name="choiceId">稳定选项标识。</param>
    /// <param name="title">初始展示标题。</param>
    /// <param name="nodeName">可选节点名（用于自动化测试与可读性探针定位）。</param>
    /// <returns>创建的原生 <see cref="Button" />。</returns>
    public Button AddChoice(string choiceId, string title, string? nodeName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(choiceId);
        var index = _items.Count;
        var button = Ui.Button(
            variation: ItemVariation,
            text: title,
            minSize: MinButtonSize,
            toggleMode: true);
        button.Name = string.IsNullOrWhiteSpace(nodeName) ? $"Choice_{choiceId}" : nodeName;
        button.SizeFlagsHorizontal = ResolveItemHorizontalSizeFlags(_expandItems);
        button.Pressed += () => OnButtonPressed(index);

        AddChild(button);
        _items.Add(new ChoiceItem(choiceId, title ?? string.Empty, button));
        _buttons.Add(button);
        ScheduleFocusChainRefresh();
        return button;
    }

    /// <summary>清空全部已注册选项按钮并释放对应子节点。</summary>
    public void ClearChoices()
    {
        for (var i = 0; i < _items.Count; i++)
        {
            var button = _items[i].Button;
            if (GodotObject.IsInstanceValid(button))
            {
                RemoveChild(button);
                button.QueueFree();
            }
        }

        _items.Clear();
        _buttons.Clear();
        _activeIndex = -1;
        _focusChainDirty = false;
    }

    /// <summary>按索引同步选中态（不会额外触发 <see cref="ChoiceSelected" />）。</summary>
    /// <param name="index">目标选中索引。</param>
    public void SetSelectedIndex(int index)
    {
        if (_items.Count == 0)
        {
            _activeIndex = -1;
            return;
        }

        _activeIndex = Math.Clamp(index, 0, _items.Count - 1);
        for (var i = 0; i < _items.Count; i++)
        {
            var button = _items[i].Button;
            if (GodotObject.IsInstanceValid(button))
            {
                button.ButtonPressed = i == _activeIndex;
            }
        }
    }

    /// <summary>按稳定选项标识同步选中态（不会额外触发 <see cref="ChoiceSelected" />）。</summary>
    /// <param name="choiceId">目标选项标识。</param>
    /// <returns>找到对应选项并选中返回 <see langword="true" />；未命中或标识为空返回 <see langword="false" />。</returns>
    public bool SelectById(string choiceId)
    {
        if (string.IsNullOrWhiteSpace(choiceId))
        {
            return false;
        }

        for (var i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Id, choiceId, StringComparison.Ordinal))
            {
                SetSelectedIndex(i);
                return true;
            }
        }

        return false;
    }

    /// <summary>更新指定索引选项的本地化标题并保留当前脏态角标。</summary>
    /// <param name="index">选项索引。</param>
    /// <param name="title">最新标题。</param>
    public void SetChoiceTitle(int index, string title)
    {
        if (index < 0 || index >= _items.Count)
        {
            return;
        }

        var item = _items[index];
        item.BaseTitle = title ?? string.Empty;
        ApplyDisplayText(item);
    }

    /// <summary>更新指定索引选项按钮的悬停提示文本。</summary>
    /// <param name="index">选项索引。</param>
    /// <param name="tooltip">提示文本（为 <see langword="null" /> 时清空提示）。</param>
    public void SetChoiceTooltip(int index, string? tooltip)
    {
        if (index < 0 || index >= _items.Count)
        {
            return;
        }

        var button = _items[index].Button;
        if (GodotObject.IsInstanceValid(button))
        {
            button.TooltipText = tooltip ?? string.Empty;
        }
    }

    /// <summary>单独启用或禁用指定索引的选项按钮。</summary>
    /// <param name="index">选项索引。</param>
    /// <param name="disabled">是否禁用该选项。</param>
    public void SetChoiceDisabled(int index, bool disabled)
    {
        if (index < 0 || index >= _items.Count)
        {
            return;
        }

        var button = _items[index].Button;
        if (GodotObject.IsInstanceValid(button))
        {
            button.Disabled = disabled;
        }
    }

    /// <summary>按稳定选项标识切换该页签是否显示脏态提示点。</summary>
    /// <param name="choiceId">选项标识。</param>
    /// <param name="isDirty">是否存在未保存修改。</param>
    public void SetChoiceDirty(string choiceId, bool isDirty)
    {
        for (var i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Id, choiceId, StringComparison.Ordinal))
            {
                _items[i].IsDirty = isDirty;
                ApplyDisplayText(_items[i]);
                return;
            }
        }
    }

    /// <summary>统一启用或禁用栏内全部选项按钮（例如异步提交期间防止切换页签）。</summary>
    /// <param name="disabled">是否全部禁用。</param>
    public void SetAllDisabled(bool disabled)
    {
        for (var i = 0; i < _items.Count; i++)
        {
            var button = _items[i].Button;
            if (GodotObject.IsInstanceValid(button))
            {
                button.Disabled = disabled;
            }
        }
    }

    /// <summary>解析选项按钮水平尺寸标志（纯托管可测试辅助）。</summary>
    /// <param name="expandItems">是否横向拉伸填充。</param>
    /// <returns>对应的 <see cref="Control.SizeFlags" />。</returns>
    internal static SizeFlags ResolveItemHorizontalSizeFlags(bool expandItems) =>
        expandItems ? SizeFlags.ExpandFill : SizeFlags.ShrinkCenter;

    /// <summary>
    ///     判定点击指定索引是否应切换选中态并派发 <see cref="ChoiceSelected" />（纯托管可测试辅助）：
    ///     越界或重复点击当前已激活项时返回 <see langword="false" />。
    /// </summary>
    /// <param name="currentActiveIndex">当前已激活选项索引。</param>
    /// <param name="clickedIndex">本次点击的选项索引。</param>
    /// <param name="itemCount">当前选项总数。</param>
    /// <returns>需要切换选中态并触发事件时返回 <see langword="true" />。</returns>
    internal static bool ShouldEmitChoiceSelected(int currentActiveIndex, int clickedIndex, int itemCount) =>
        clickedIndex >= 0 && clickedIndex < itemCount && clickedIndex != currentActiveIndex;

    /// <summary>在标识列表中按精确序数匹配查找选项索引（纯托管可测试辅助）。</summary>
    /// <param name="choiceIds">按序排列的选项标识列表。</param>
    /// <param name="choiceId">目标选项标识。</param>
    /// <returns>命中返回对应索引；否则返回 <c>-1</c>。</returns>
    internal static int FindChoiceIndexById(IReadOnlyList<string> choiceIds, string? choiceId)
    {
        ArgumentNullException.ThrowIfNull(choiceIds);
        if (string.IsNullOrWhiteSpace(choiceId))
        {
            return -1;
        }

        for (var i = 0; i < choiceIds.Count; i++)
        {
            if (string.Equals(choiceIds[i], choiceId, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    private void OnButtonPressed(int index)
    {
        if (!ShouldEmitChoiceSelected(_activeIndex, index, _items.Count))
        {
            if (index >= 0 && index < _items.Count && GodotObject.IsInstanceValid(_items[index].Button))
            {
                _items[index].Button.ButtonPressed = true;
            }

            return;
        }

        SetSelectedIndex(index);
        ChoiceSelected?.Invoke(this, EventArgs.Empty);
    }

    private void ScheduleFocusChainRefresh()
    {
        _focusChainDirty = true;
        if (!IsInsideTree() || _focusChainFlushQueued)
        {
            return;
        }

        _focusChainFlushQueued = true;
        CallDeferred(MethodName.FlushFocusChain);
    }

    private void FlushFocusChain()
    {
        _focusChainFlushQueued = false;
        if (!_focusChainDirty || _buttons.Count == 0)
        {
            _focusChainDirty = false;
            return;
        }

        _focusChainDirty = false;
        GodotFocusHelper.EnableHorizontalFocusChain(_buttons, wrap: true);
    }

    private static void ApplyDisplayText(ChoiceItem item)
    {
        if (GodotObject.IsInstanceValid(item.Button))
        {
            item.Button.Text = item.IsDirty ? $"{item.BaseTitle} •" : item.BaseTitle;
        }
    }

    private sealed class ChoiceItem(string id, string baseTitle, Button button)
    {
        public string Id { get; } = id;
        public string BaseTitle { get; set; } = baseTitle;
        public bool IsDirty
        {
            get;
            set;
        }

        public Button Button { get; } = button;
    }
}
