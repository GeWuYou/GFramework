// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Tests.Extensions;

/// <summary>
///     测试 ArrayExtensions 扩展方法的关键行为与边界语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public class ArrayExtensionsTests
{
    /// <summary>
    ///     验证 TryGet 在坐标有效时返回 true，并输出目标位置的元素值。
    /// </summary>
    [Test]
    public void TryGet_Should_Return_True_And_Assign_Value_When_Coordinates_Are_In_Bounds()
    {
        // Arrange
        var array = new[,]
        {
            { 1, 2 },
            { 3, 4 },
        };

        // Act
        var result = array.TryGet(1, 0, out var value);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(value, Is.EqualTo(3));
        });
    }

    /// <summary>
    ///     验证 TryGet 在值类型越界时返回 false，并将输出值重置为该类型的默认值。
    /// </summary>
    [Test]
    public void TryGet_Should_Return_False_And_Default_Value_When_Value_Type_Is_Out_Of_Bounds()
    {
        // Arrange
        var array = new[,]
        {
            { 1, 2 },
            { 3, 4 },
        };

        // Act
        var result = array.TryGet(2, 0, out int value);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(value, Is.EqualTo(default(int)));
        });
    }

    /// <summary>
    ///     验证 TryGet 在引用类型越界时返回 false，并将输出值设置为 null。
    /// </summary>
    [Test]
    public void TryGet_Should_Return_False_And_Null_When_Reference_Type_Is_Out_Of_Bounds()
    {
        // Arrange
        var array = new string[,]
        {
            { "A", "B" },
            { "C", "D" },
        };

        // Act
        var result = array.TryGet(-1, 0, out string? value);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(result, Is.False);
            Assert.That(value, Is.Null);
        });
    }

    /// <summary>
    ///     验证 Enumerate 会按第一维优先、第二维递增的顺序返回所有坐标和值。
    /// </summary>
    [Test]
    public void Enumerate_Should_Return_All_Coordinates_And_Values_In_Deterministic_Order()
    {
        // Arrange
        var array = new[,]
        {
            { 10, 20, 30 },
            { 40, 50, 60 },
        };

        // Act
        var result = array.Enumerate().ToArray();

        // Assert
        Assert.That(
            result,
            Is.EqualTo(
                new (int x, int y, int value)[]
                {
                    (0, 0, 10),
                    (0, 1, 20),
                    (0, 2, 30),
                    (1, 0, 40),
                    (1, 1, 50),
                    (1, 2, 60),
                }));
    }

    /// <summary>验证 Width、Height 与 IsInBounds 正确反映二维数组尺寸与边界。</summary>
    [Test]
    public void Dimensions_And_IsInBounds_Should_Reflect_Array_Bounds()
    {
        var array = new int[3, 2];

        Assert.Multiple(() =>
        {
            Assert.That(array.Width(), Is.EqualTo(3));
            Assert.That(array.Height(), Is.EqualTo(2));
            Assert.That(array.IsInBounds(0, 0), Is.True);
            Assert.That(array.IsInBounds(2, 1), Is.True);
            Assert.That(array.IsInBounds(-1, 0), Is.False);
            Assert.That(array.IsInBounds(0, -1), Is.False);
            Assert.That(array.IsInBounds(3, 0), Is.False);
            Assert.That(array.IsInBounds(0, 2), Is.False);
        });
    }

    /// <summary>验证 GetOrDefault 与 GetOr 在界内返回元素值、越界返回默认值或回退值。</summary>
    [Test]
    public void GetOrDefault_And_GetOr_Should_Return_Element_Or_Fallback()
    {
        var array = new[,]
        {
            { 10, 20 },
            { 30, 40 },
        };

        Assert.Multiple(() =>
        {
            Assert.That(array.GetOrDefault(1, 1), Is.EqualTo(40));
            Assert.That(array.GetOrDefault(5, 0), Is.EqualTo(0));
            Assert.That(array.GetOr(0, 1, -1), Is.EqualTo(20));
            Assert.That(array.GetOr(-1, 0, -1), Is.EqualTo(-1));
        });
    }

    /// <summary>验证 GetNeighbors4 在中心与角落坐标均只返回界内四向邻居。</summary>
    [Test]
    public void GetNeighbors4_Should_Return_InBounds_Cardinal_Neighbors()
    {
        var array = new int[3, 3];

        var center = array.GetNeighbors4(1, 1).ToArray();
        var corner = array.GetNeighbors4(0, 0).ToArray();

        Assert.That(center, Is.EqualTo([(1, 0), (1, 2), (0, 1), (2, 1)]));
        Assert.That(corner, Is.EqualTo([(0, 1), (1, 0)]));
    }

    /// <summary>验证 GetNeighbors8 在中心与角落坐标均返回界内八向邻居且不包含自身。</summary>
    [Test]
    public void GetNeighbors8_Should_Return_InBounds_Surrounding_Neighbors()
    {
        var array = new int[3, 3];

        var center = array.GetNeighbors8(1, 1).ToArray();
        var corner = array.GetNeighbors8(0, 0).ToArray();

        Assert.That(center, Has.Length.EqualTo(8));
        Assert.That(center, Does.Not.Contain((1, 1)));
        Assert.That(corner, Is.EqualTo([(0, 1), (1, 0), (1, 1)]));
    }
}
