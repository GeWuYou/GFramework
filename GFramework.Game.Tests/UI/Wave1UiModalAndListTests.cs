// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Tests.UI;

/// <summary>
///     验证 Wave 1 分片 2A 新增的纯 C# 列表 diff 规划器、集合过滤分页状态机与停靠卡片 HUD 避让布局求解器。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1UiModalAndListTests
{
    private static readonly string[] KeysAbc = ["a", "b", "c"];
    private static readonly string[] KeysXabc = ["x", "a", "b", "c"];
    private static readonly string[] KeysAc = ["a", "c"];
    private static readonly string[] KeysCab = ["c", "a", "b"];
    private static readonly string[] KeysDbaE = ["d", "b", "a", "e"];

    /// <summary>验证 <see cref="UiListDiffPlanner{TKey}" /> 在空与非空之间迁移及完全相同时生成精确计划。</summary>
    [Test]
    public void UiListDiffPlanner_EmptyAndIdenticalTransitions_ShouldProduceExpectedCounts()
    {
        var planner = new UiListDiffPlanner<string>(StringComparer.Ordinal);

        var initial = planner.Plan([], KeysAbc);
        Assert.Multiple(() =>
        {
            Assert.That(initial.HasChanges, Is.True);
            Assert.That(initial.OrderChanged, Is.False);
            Assert.That(initial.Added, Has.Count.EqualTo(3));
            Assert.That(initial.Reused, Is.Empty);
            Assert.That(initial.Removed, Is.Empty);
            Assert.That(initial.Reordered, Is.Empty);
            Assert.That(initial.TargetOrder, Is.EqualTo(KeysAbc));
        });

        var unchanged = planner.Plan(KeysAbc, KeysAbc);
        Assert.Multiple(() =>
        {
            Assert.That(unchanged.HasChanges, Is.False);
            Assert.That(unchanged.OrderChanged, Is.False);
            Assert.That(unchanged.Added, Is.Empty);
            Assert.That(unchanged.Removed, Is.Empty);
            Assert.That(unchanged.Reused, Has.Count.EqualTo(3));
            Assert.That(unchanged.Reordered, Is.Empty);
        });

        var cleared = planner.Plan(KeysAbc, []);
        Assert.Multiple(() =>
        {
            Assert.That(cleared.HasChanges, Is.True);
            Assert.That(cleared.Removed, Has.Count.EqualTo(3));
            Assert.That(cleared.Added, Is.Empty);
            Assert.That(cleared.Reused, Is.Empty);
            Assert.That(cleared.TargetOrder, Is.Empty);
        });
    }

    /// <summary>验证头部插入与中间删除不会将保持相对有序的既有项误判为重排。</summary>
    [Test]
    public void UiListDiffPlanner_InsertAndDeleteWithoutReorder_ShouldReportZeroReorders()
    {
        var prepended = UiListDiffPlanner.Plan(KeysAbc, KeysXabc, StringComparer.Ordinal);
        Assert.Multiple(() =>
        {
            Assert.That(prepended.HasChanges, Is.True);
            Assert.That(prepended.OrderChanged, Is.False);
            Assert.That(prepended.Added, Is.EqualTo([new UiListAddEntry<string>("x", 0)]));
            Assert.That(prepended.Reused, Has.Count.EqualTo(3));
            Assert.That(prepended.Reused[0], Is.EqualTo(new UiListReuseEntry<string>("a", 0, 1)));
            Assert.That(prepended.Reordered, Is.Empty);
        });

        var middleRemoved = UiListDiffPlanner.Plan(KeysAbc, KeysAc, StringComparer.Ordinal);
        Assert.Multiple(() =>
        {
            Assert.That(middleRemoved.HasChanges, Is.True);
            Assert.That(middleRemoved.OrderChanged, Is.False);
            Assert.That(middleRemoved.Removed, Is.EqualTo([new UiListRemoveEntry<string>("b", 1)]));
            Assert.That(middleRemoved.Reused, Has.Count.EqualTo(2));
            Assert.That(middleRemoved.Reordered, Is.Empty);
        });
    }

    /// <summary>验证旋转、反转与混合增删重排基于 LIS 产出最小化重排移动集合。</summary>
    [Test]
    public void UiListDiffPlanner_RotationAndCombinedMutations_ShouldComputeMinimalReorders()
    {
        var rotated = UiListDiffPlanner.Plan(KeysAbc, KeysCab, StringComparer.Ordinal);
        Assert.Multiple(() =>
        {
            Assert.That(rotated.OrderChanged, Is.True);
            Assert.That(rotated.Added, Is.Empty);
            Assert.That(rotated.Removed, Is.Empty);
            Assert.That(rotated.Reordered, Is.EqualTo([new UiListMoveEntry<string>("c", 2, 0)]));
        });

        var combined = UiListDiffPlanner.Plan(KeysAbc, KeysDbaE, StringComparer.Ordinal);
        Assert.Multiple(() =>
        {
            Assert.That(combined.HasChanges, Is.True);
            Assert.That(combined.OrderChanged, Is.True);
            Assert.That(combined.Removed, Is.EqualTo([new UiListRemoveEntry<string>("c", 2)]));
            Assert.That(combined.Added.Select(static e => e.Key), Is.EqualTo(["d", "e"]));
            Assert.That(combined.Reused.Select(static e => e.Key), Is.EqualTo(["b", "a"]));
            Assert.That(combined.Reordered, Has.Count.EqualTo(1));
            Assert.That(combined.TargetOrder, Is.EqualTo(KeysDbaE));
        });
    }

    /// <summary>验证自定义比较器与重复键防呆校验。</summary>
    [Test]
    public void UiListDiffPlanner_CustomComparerAndDuplicateKeys_ShouldMatchAndGuard()
    {
        var planner = new UiListDiffPlanner<string>(StringComparer.OrdinalIgnoreCase);
        var plan = planner.Plan(["Alpha", "Beta"], ["alpha", "GAMMA"]);
        Assert.Multiple(() =>
        {
            Assert.That(plan.Reused, Has.Count.EqualTo(1));
            Assert.That(plan.Removed.Select(static r => r.Key), Is.EqualTo(["Beta"]));
            Assert.That(plan.Added.Select(static a => a.Key), Is.EqualTo(["GAMMA"]));
        });

        Assert.That(
            () => planner.Plan(["dup", "DUP"], ["dup"]),
            Throws.ArgumentException);
        Assert.That(
            () => planner.Plan(["a"], ["x", "X"]),
            Throws.ArgumentException);
    }

    /// <summary>验证 <see cref="CollectionFilterPaginator{T}" /> 的空态默认值与跨页导航切片。</summary>
    [Test]
    public void CollectionFilterPaginator_EmptyAndPagingNavigation_ShouldSliceAccurately()
    {
        var paginator = new CollectionFilterPaginator<int>(pageSize: 4);

        Assert.Multiple(() =>
        {
            Assert.That(paginator.IsEmpty, Is.True);
            Assert.That(paginator.TotalItems, Is.Zero);
            Assert.That(paginator.TotalPages, Is.Zero);
            Assert.That(paginator.CurrentPage, Is.Zero);
            Assert.That(paginator.CurrentPageNumber, Is.Zero);
            Assert.That(paginator.HasPreviousPage, Is.False);
            Assert.That(paginator.HasNextPage, Is.False);
            Assert.That(paginator.CurrentPageItems, Is.Empty);
        });

        paginator.SetSource(Enumerable.Range(1, 10));
        Assert.Multiple(() =>
        {
            Assert.That(paginator.TotalItems, Is.EqualTo(10));
            Assert.That(paginator.FilteredCount, Is.EqualTo(10));
            Assert.That(paginator.TotalPages, Is.EqualTo(3));
            Assert.That(paginator.CurrentPage, Is.Zero);
            Assert.That(paginator.CurrentPageNumber, Is.EqualTo(1));
            Assert.That(paginator.HasPreviousPage, Is.False);
            Assert.That(paginator.HasNextPage, Is.True);
            Assert.That(paginator.CurrentPageItems, Is.EqualTo([1, 2, 3, 4]));
        });

        Assert.That(paginator.LastPage(), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(paginator.CurrentPage, Is.EqualTo(2));
            Assert.That(paginator.CurrentPageNumber, Is.EqualTo(3));
            Assert.That(paginator.HasPreviousPage, Is.True);
            Assert.That(paginator.HasNextPage, Is.False);
            Assert.That(paginator.CurrentPageItems, Is.EqualTo([9, 10]));
        });
    }

    /// <summary>验证 <see cref="CollectionFilterPaginator{T}" /> 在过滤收窄、清空结果与调整页容量时自动夹取当前页码。</summary>
    [Test]
    public void CollectionFilterPaginator_FilterNarrowingAndPageSizeChange_ShouldClampCurrentPage()
    {
        var paginator = new CollectionFilterPaginator<int>(pageSize: 4);
        var changedCount = 0;
        paginator.Changed += (_, _) => changedCount++;

        paginator.SetSource(Enumerable.Range(1, 10));
        _ = paginator.LastPage();

        paginator.SetFilter(static x => x % 2 == 0, resetToFirstPage: false);
        Assert.Multiple(() =>
        {
            Assert.That(paginator.FilteredCount, Is.EqualTo(5));
            Assert.That(paginator.TotalPages, Is.EqualTo(2));
            Assert.That(paginator.CurrentPage, Is.EqualTo(1));
            Assert.That(paginator.CurrentPageItems, Is.EqualTo([10]));
        });

        paginator.SetPageSize(10);
        Assert.Multiple(() =>
        {
            Assert.That(paginator.TotalPages, Is.EqualTo(1));
            Assert.That(paginator.CurrentPage, Is.Zero);
            Assert.That(paginator.CurrentPageItems, Is.EqualTo([2, 4, 6, 8, 10]));
        });

        paginator.SetFilter(static x => x > 100, resetToFirstPage: false);
        Assert.Multiple(() =>
        {
            Assert.That(paginator.IsEmpty, Is.True);
            Assert.That(paginator.TotalPages, Is.Zero);
            Assert.That(paginator.CurrentPage, Is.Zero);
            Assert.That(paginator.CurrentPageNumber, Is.Zero);
            Assert.That(paginator.GoToPage(5), Is.False);
        });

        paginator.ClearFilter();
        var buffer = new List<int> { 99 };
        paginator.CopyCurrentPageTo(buffer);
        int[] expectedAll = [.. Enumerable.Range(1, 10)];
        Assert.Multiple(() =>
        {
            Assert.That(buffer, Is.EqualTo(expectedAll));
            Assert.That(changedCount, Is.GreaterThanOrEqualTo(5));
        });
    }

    /// <summary>验证 <see cref="CollectionFilterPaginator{T}" /> 的参数边界校验与原地刷新。</summary>
    [Test]
    public void CollectionFilterPaginator_InvalidPageSizeAndRefresh_ShouldGuardAndReevaluate()
    {
        Assert.That(() => new CollectionFilterPaginator<int>(pageSize: 0), Throws.TypeOf<ArgumentOutOfRangeException>());

        var items = new[] { new MutableEntry(1, enabled: true), new MutableEntry(2, enabled: false), new MutableEntry(3, enabled: true) };
        var paginator = new CollectionFilterPaginator<MutableEntry>(pageSize: 2);
        paginator.SetSource(items);
        paginator.SetFilter(static item => item.Enabled);
        Assert.That(paginator.CurrentPageItems.Select(static x => x.Id), Is.EqualTo([1, 3]));

        items[1].Enabled = true;
        paginator.Refresh();
        Assert.Multiple(() =>
        {
            Assert.That(paginator.FilteredCount, Is.EqualTo(3));
            Assert.That(paginator.TotalPages, Is.EqualTo(2));
            Assert.That(paginator.NextPage(), Is.True);
            Assert.That(paginator.CurrentPageItems.Select(static x => x.Id), Is.EqualTo([3]));
            Assert.That(paginator.PreviousPage(), Is.True);
            Assert.That(paginator.FirstPage(), Is.False);
            Assert.That(() => paginator.SetPageSize(0), Throws.TypeOf<ArgumentOutOfRangeException>());
        });
    }

    /// <summary>验证 <see cref="DockedCardLayoutSolver" /> 在各停靠锚位下遵守安全区留白并可按需夹取尺寸。</summary>
    [Test]
    public void DockedCardLayoutSolver_EdgeAnchorsAndSafeInsets_ShouldPlaceWithinSafeBounds()
    {
        var viewport = new UiLayoutRect(0f, 0f, 1280f, 720f);
        var insets = new UiLayoutInsets(Left: 16f, Top: 20f, Right: 24f, Bottom: 30f);

        var bottomRight = DockedCardLayoutSolver.Solve(new DockedCardLayoutRequest(new UiLayoutSize(300f, 180f), viewport)
        {
            Anchor = DockedCardAnchor.BottomRight,
            SafeInsets = insets,
        });
        Assert.Multiple(() =>
        {
            Assert.That(bottomRight.WasShifted, Is.False);
            Assert.That(bottomRight.OverlapArea, Is.Zero);
            Assert.That(bottomRight.Rect.X, Is.EqualTo(1280f - 24f - 300f).Within(0.01f));
            Assert.That(bottomRight.Rect.Y, Is.EqualTo(720f - 30f - 180f).Within(0.01f));
        });

        var topLeft = DockedCardLayoutSolver.Solve(new DockedCardLayoutRequest(new UiLayoutSize(260f, 140f), viewport)
        {
            Anchor = DockedCardAnchor.TopLeft,
            SafeInsets = insets,
        });
        Assert.Multiple(() =>
        {
            Assert.That(topLeft.Rect.X, Is.EqualTo(16f).Within(0.01f));
            Assert.That(topLeft.Rect.Y, Is.EqualTo(20f).Within(0.01f));
        });

        var clamped = DockedCardLayoutSolver.Solve(new DockedCardLayoutRequest(new UiLayoutSize(2000f, 1000f), viewport)
        {
            Anchor = DockedCardAnchor.TopCenter,
            SafeInsets = insets,
            ClampSizeToViewport = true,
        });
        Assert.Multiple(() =>
        {
            Assert.That(clamped.Rect.Width, Is.EqualTo(1280f - 16f - 24f).Within(0.01f));
            Assert.That(clamped.Rect.Height, Is.EqualTo(720f - 20f - 30f).Within(0.01f));
        });
    }

    /// <summary>验证 <see cref="DockedCardLayoutSolver" /> 避开右下角小地图与锚点目标周边障碍并保持在安全区内。</summary>
    [Test]
    public void DockedCardLayoutSolver_WithObstaclesAndTargetAnchor_ShouldAvoidHudRects()
    {
        var viewport = new UiLayoutRect(0f, 0f, 1280f, 720f);
        var minimap = new UiLayoutRect(1020f, 500f, 248f, 208f);

        var avoided = DockedCardLayoutSolver.Solve(new DockedCardLayoutRequest(new UiLayoutSize(280f, 180f), viewport)
        {
            Anchor = DockedCardAnchor.BottomRight,
            SafeInsets = UiLayoutInsets.Uniform(12f),
            ObstacleGap = 8f,
            AvoidRects = [minimap],
        });

        Assert.Multiple(() =>
        {
            Assert.That(avoided.WasShifted, Is.True);
            Assert.That(avoided.OverlapArea, Is.EqualTo(0f).Within(0.5f));
            Assert.That(avoided.Rect.Intersects(minimap), Is.False);
            Assert.That(avoided.Rect.X, Is.GreaterThanOrEqualTo(12f));
            Assert.That(avoided.Rect.Y, Is.GreaterThanOrEqualTo(12f));
            Assert.That(avoided.Rect.Right, Is.LessThanOrEqualTo(1268f));
            Assert.That(avoided.Rect.Bottom, Is.LessThanOrEqualTo(708f));
        });

        var target = new UiLayoutRect(1050f, 300f, 80f, 60f);
        var rightHud = new UiLayoutRect(1140f, 0f, 140f, 720f);
        var nearTarget = DockedCardLayoutSolver.Solve(new DockedCardLayoutRequest(new UiLayoutSize(220f, 140f), viewport)
        {
            Anchor = DockedCardAnchor.AnchorTarget,
            TargetRect = target,
            SafeInsets = UiLayoutInsets.Uniform(12f),
            ObstacleGap = 10f,
            AvoidRects = [rightHud],
        });

        Assert.Multiple(() =>
        {
            Assert.That(nearTarget.OverlapArea, Is.EqualTo(0f).Within(0.5f));
            Assert.That(nearTarget.Rect.Intersects(rightHud), Is.False);
            Assert.That(nearTarget.Rect.Intersects(target), Is.False);
            Assert.That(nearTarget.Rect.Right, Is.LessThanOrEqualTo(target.X + 0.5f));
        });
    }

    /// <summary>验证 <see cref="DockedCardLayoutSolver" /> 强制遵守 <see cref="DockedCardLayoutRequest.ObstacleGap" /> 间隙，同时 <see cref="DockedCardLayoutResult.OverlapArea" /> 仍报告未膨胀的真实重叠面积。</summary>
    [Test]
    public void DockedCardLayoutSolver_ObstacleGapEnforcement_ShouldShiftForClearanceAndReportActualOverlap()
    {
        var viewport = new UiLayoutRect(0f, 0f, 1000f, 1000f);
        // 卡片默认右下停靠 (890, 890, 100, 100)，障碍物位于 (786, 890, 100, 100)：真实间距 4px（零真实重叠但小于 ObstacleGap=8px）。
        var closeObstacle = new UiLayoutRect(786f, 890f, 100f, 100f);

        var result = DockedCardLayoutSolver.Solve(new DockedCardLayoutRequest(new UiLayoutSize(100f, 100f), viewport)
        {
            Anchor = DockedCardAnchor.BottomRight,
            SafeInsets = UiLayoutInsets.Uniform(10f),
            ObstacleGap = 8f,
            AvoidRects = [closeObstacle],
        });

        var clearsHorizontalOrVerticalGap =
            result.Rect.X >= closeObstacle.Right + 7.5f ||
            result.Rect.Right <= closeObstacle.X - 7.5f ||
            result.Rect.Bottom <= closeObstacle.Y - 7.5f ||
            result.Rect.Y >= closeObstacle.Bottom + 7.5f;

        Assert.Multiple(() =>
        {
            Assert.That(result.WasShifted, Is.True);
            Assert.That(result.OverlapArea, Is.Zero);
            Assert.That(clearsHorizontalOrVerticalGap, Is.True);
        });
    }

    /// <summary>验证 <see cref="DockedCardLayoutSolver" /> 在 <see cref="DockedCardAnchor.AnchorTarget" /> 二次避让搜索中不会把卡片推回遮挡目标矩形。</summary>
    [Test]
    public void DockedCardLayoutSolver_AnchorTargetAvoidance_ShouldPreserveTargetRectConstraint()
    {
        var viewport = new UiLayoutRect(0f, 0f, 600f, 600f);
        var target = new UiLayoutRect(250f, 250f, 100f, 100f);
        // 紧贴目标四边放置两条局部 HUD 遮挡常规左右候选，但上方与斜向留出安全空位。
        var rightBlock = new UiLayoutRect(350f, 240f, 240f, 120f);
        var leftBlock = new UiLayoutRect(10f, 240f, 240f, 120f);
        var bottomBlock = new UiLayoutRect(200f, 355f, 200f, 235f);

        var result = DockedCardLayoutSolver.Solve(new DockedCardLayoutRequest(new UiLayoutSize(120f, 100f), viewport)
        {
            Anchor = DockedCardAnchor.AnchorTarget,
            TargetRect = target,
            SafeInsets = UiLayoutInsets.Uniform(10f),
            ObstacleGap = 8f,
            AvoidRects = [rightBlock, leftBlock, bottomBlock],
        });

        Assert.Multiple(() =>
        {
            Assert.That(result.OverlapArea, Is.EqualTo(0f).Within(0.5f));
            Assert.That(result.Rect.Intersects(target), Is.False);
            Assert.That(result.Rect.Intersects(rightBlock), Is.False);
            Assert.That(result.Rect.Intersects(leftBlock), Is.False);
            Assert.That(result.Rect.Intersects(bottomBlock), Is.False);
        });
    }

    /// <summary>验证 <see cref="DockedCardLayoutSolver" /> 在四边全围常驻 HUD 场景下通过 X+Y 组合位移求得零重叠精确落点 <c>(792, 792)</c>。</summary>
    [Test]
    public void DockedCardLayoutSolver_FourEdgeHud_ShouldUseCombinedXYShiftToZeroOverlap()
    {
        var viewport = new UiLayoutRect(0f, 0f, 1000f, 1000f);
        UiLayoutRect[] fourEdgeHud =
        [
            new(0f, 0f, 1000f, 100f),
            new(0f, 900f, 1000f, 100f),
            new(0f, 0f, 100f, 1000f),
            new(900f, 0f, 100f, 1000f),
        ];

        var result = DockedCardLayoutSolver.Solve(new DockedCardLayoutRequest(new UiLayoutSize(100f, 100f), viewport)
        {
            Anchor = DockedCardAnchor.BottomRight,
            SafeInsets = UiLayoutInsets.Uniform(0f),
            ObstacleGap = 8f,
            AvoidRects = fourEdgeHud,
        });

        Assert.Multiple(() =>
        {
            Assert.That(result.WasShifted, Is.True);
            Assert.That(result.OverlapArea, Is.Zero);
            Assert.That(result.Rect.X, Is.EqualTo(792f).Within(0.01f));
            Assert.That(result.Rect.Y, Is.EqualTo(792f).Within(0.01f));
        });
    }

    private sealed class MutableEntry(int id, bool enabled)
    {
        public int Id { get; } = id;

        public bool Enabled { get; set; } = enabled;
    }
}
