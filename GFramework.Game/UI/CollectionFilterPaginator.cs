// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.ObjectModel;

namespace GFramework.Game.UI;

/// <summary>
///     纯 C# 集合过滤与分页状态机：
///     管理原始数据集合、可选过滤谓词、页大小、总页数计算与页码越界自动夹取，
///     在筛选条件变更、数据刷新或每页条数调整后始终保持页码与当前页切片处于合法一致状态。
/// </summary>
/// <typeparam name="T">集合元素类型。</typeparam>
public sealed class CollectionFilterPaginator<T>
{
    private readonly List<T> _source = [];
    private readonly List<T> _filtered = [];
    private readonly List<T> _currentPageSlice = [];
    private readonly ReadOnlyCollection<T> _filteredView;
    private readonly ReadOnlyCollection<T> _currentPageView;
    private Func<T, bool>? _predicate;
    private int _pageSize;
    private int _currentPage;

    /// <summary>初始化集合过滤与分页状态机。</summary>
    /// <param name="pageSize">每页展示条数（必须大于等于 <c>1</c>，默认 <c>20</c>）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pageSize" /> 小于 <c>1</c> 时抛出。</exception>
    public CollectionFilterPaginator(int pageSize = 20)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        _pageSize = pageSize;
        _filteredView = new ReadOnlyCollection<T>(_filtered);
        _currentPageView = new ReadOnlyCollection<T>(_currentPageSlice);
    }

    /// <summary>当数据源、过滤条件、每页条数或当前页码发生变化并完成状态重算时触发。</summary>
    public event EventHandler? Changed;

    /// <summary>获取每页展示的最大条数。</summary>
    public int PageSize => _pageSize;

    /// <summary>获取当前页的 0 基索引（过滤结果为空时恒为 <c>0</c>）。</summary>
    public int CurrentPage => _currentPage;

    /// <summary>获取适合 UI 显示的 1 基页码（过滤结果为空时返回 <c>0</c>）。</summary>
    public int CurrentPageNumber => TotalPages == 0 ? 0 : _currentPage + 1;

    /// <summary>获取原始未过滤数据源的条目总数。</summary>
    public int TotalItems => _source.Count;

    /// <summary>获取应用当前过滤谓词后的条目总数。</summary>
    public int FilteredCount => _filtered.Count;

    /// <summary>获取根据 <see cref="FilteredCount" /> 与 <see cref="PageSize" /> 计算得到的总页数。</summary>
    public int TotalPages => CollectionFilterPaginator.CalculateTotalPages(_filtered.Count, _pageSize);

    /// <summary>获取当前页是否存在上一页。</summary>
    public bool HasPreviousPage => _currentPage > 0;

    /// <summary>获取当前页是否存在下一页。</summary>
    public bool HasNextPage => _currentPage + 1 < TotalPages;

    /// <summary>获取过滤结果是否为空。</summary>
    public bool IsEmpty => _filtered.Count == 0;

    /// <summary>获取过滤后的完整只读视图（实时反映后续状态变更）。</summary>
    public IReadOnlyList<T> FilteredItems => _filteredView;

    /// <summary>获取当前页条目的只读切片视图（实时反映后续翻页与过滤变更）。</summary>
    public IReadOnlyList<T> CurrentPageItems => _currentPageView;

    /// <summary>替换底层数据源、重新应用当前过滤谓词并夹取当前页码。</summary>
    /// <param name="items">新的原始数据源。</param>
    /// <exception cref="ArgumentNullException"><paramref name="items" /> 为 <see langword="null" /> 时抛出。</exception>
    public void SetSource(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _source.Clear();
        _source.AddRange(items);
        RebuildFilteredAndSlice(resetToFirstPage: false);
    }

    /// <summary>设置或替换过滤谓词并重新计算过滤结果与当前页切片。</summary>
    /// <param name="predicate">可选过滤谓词；传入 <see langword="null" /> 表示不过滤。</param>
    /// <param name="resetToFirstPage">是否在更换过滤条件后复位至首页（默认 <see langword="true" />）。</param>
    public void SetFilter(Func<T, bool>? predicate, bool resetToFirstPage = true)
    {
        _predicate = predicate;
        RebuildFilteredAndSlice(resetToFirstPage);
    }

    /// <summary>清除当前过滤谓词并恢复展示全部数据。</summary>
    /// <param name="resetToFirstPage">是否复位至首页（默认 <see langword="true" />）。</param>
    public void ClearFilter(bool resetToFirstPage = true) => SetFilter(predicate: null, resetToFirstPage);

    /// <summary>调整每页展示条数并自动夹取当前页码。</summary>
    /// <param name="pageSize">新的每页条数（必须大于等于 <c>1</c>）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="pageSize" /> 小于 <c>1</c> 时抛出。</exception>
    public void SetPageSize(int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        if (_pageSize == pageSize)
        {
            return;
        }

        _pageSize = pageSize;
        _currentPage = CollectionFilterPaginator.ClampPageIndex(_currentPage, TotalPages);
        RebuildCurrentPageSlice();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>重新对当前数据源执行过滤谓词与分页夹取（适用于原地修改元素属性后主动刷新）。</summary>
    public void Refresh() => RebuildFilteredAndSlice(resetToFirstPage: false);

    /// <summary>跳转到指定 0 基页码（自动夹取至合法页码范围）。</summary>
    /// <param name="pageIndex">目标 0 基页码。</param>
    /// <returns>若当前页码发生实际变化则返回 <see langword="true" />。</returns>
    public bool GoToPage(int pageIndex)
    {
        var clamped = CollectionFilterPaginator.ClampPageIndex(pageIndex, TotalPages);
        if (clamped == _currentPage)
        {
            return false;
        }

        _currentPage = clamped;
        RebuildCurrentPageSlice();
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>前进到下一页。</summary>
    /// <returns>成功翻页返回 <see langword="true" />。</returns>
    public bool NextPage() => GoToPage(_currentPage + 1);

    /// <summary>返回上一页。</summary>
    /// <returns>成功翻页返回 <see langword="true" />。</returns>
    public bool PreviousPage() => GoToPage(_currentPage - 1);

    /// <summary>跳转到第一页。</summary>
    /// <returns>页码发生变化返回 <see langword="true" />。</returns>
    public bool FirstPage() => GoToPage(0);

    /// <summary>跳转到最后一页。</summary>
    /// <returns>页码发生变化返回 <see langword="true" />。</returns>
    public bool LastPage() => GoToPage(Math.Max(0, TotalPages - 1));

    /// <summary>返回当前页条目的只读视图。</summary>
    /// <returns>当前页切片。</returns>
    public IReadOnlyList<T> GetCurrentPageSlice() => _currentPageView;

    /// <summary>将当前页条目复制到调用方提供的目标列表，便于零额外分配的 UI 同步循环。</summary>
    /// <param name="destination">目标列表（调用前会被清空）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="destination" /> 为 <see langword="null" /> 时抛出。</exception>
    public void CopyCurrentPageTo(IList<T> destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        destination.Clear();
        for (var i = 0; i < _currentPageSlice.Count; i++)
        {
            destination.Add(_currentPageSlice[i]);
        }
    }

    private void RebuildFilteredAndSlice(bool resetToFirstPage)
    {
        _filtered.Clear();
        if (_predicate is null)
        {
            _filtered.AddRange(_source);
        }
        else
        {
            for (var i = 0; i < _source.Count; i++)
            {
                var item = _source[i];
                if (_predicate(item))
                {
                    _filtered.Add(item);
                }
            }
        }

        _currentPage = resetToFirstPage ? 0 : CollectionFilterPaginator.ClampPageIndex(_currentPage, TotalPages);
        RebuildCurrentPageSlice();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void RebuildCurrentPageSlice()
    {
        _currentPageSlice.Clear();
        if (_filtered.Count == 0)
        {
            return;
        }

        var start = _currentPage * _pageSize;
        var end = Math.Min(_filtered.Count, start + _pageSize);
        for (var i = start; i < end; i++)
        {
            _currentPageSlice.Add(_filtered[i]);
        }
    }
}

/// <summary>
///     <see cref="CollectionFilterPaginator{T}" /> 的非泛型分页数学辅助入口。
/// </summary>
public static class CollectionFilterPaginator
{
    /// <summary>计算给定条目总数与每页条数对应的总页数。</summary>
    /// <param name="itemCount">条目总数。</param>
    /// <param name="pageSize">每页条数（必须大于等于 <c>1</c>）。</param>
    /// <returns>总页数；当 <paramref name="itemCount" /> 小于等于 <c>0</c> 时返回 <c>0</c>。</returns>
    public static int CalculateTotalPages(int itemCount, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        if (itemCount <= 0)
        {
            return 0;
        }

        return ((itemCount - 1) / pageSize) + 1;
    }

    /// <summary>将目标 0 基页码夹取至合法区间 <c>[0, Max(0, totalPages - 1)]</c>。</summary>
    /// <param name="pageIndex">期望跳转的 0 基页码。</param>
    /// <param name="totalPages">当前总页数。</param>
    /// <returns>合法的 0 基页码。</returns>
    public static int ClampPageIndex(int pageIndex, int totalPages)
    {
        if (totalPages <= 1)
        {
            return 0;
        }

        return Math.Clamp(pageIndex, 0, totalPages - 1);
    }
}
