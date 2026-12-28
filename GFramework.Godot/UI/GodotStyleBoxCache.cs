// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     有界量化 <see cref="StyleBoxFlat" /> 缓存（默认上限 <see cref="DefaultCapacity" /> = 512 条）：
///     将颜色按 8-bit RGBA、内边距与阴影偏移按 0.5px 量化后复用样式盒实例，消除高频 UI 刷新中的重复对象分配，
///     超出上限时按 FIFO 顺序淘汰最早条目并支持 <see cref="Clear" /> 显式清空。
/// </summary>
/// <remarks>
///     <b>线程安全约定</b>：本缓存供 Godot 主线程串行访问；多线程场景需由调用方外部同步。
/// </remarks>
public sealed class GodotStyleBoxCache
{
    /// <summary>默认缓存上限条目数（512）。</summary>
    public const int DefaultCapacity = 512;

    private readonly BoundedQuantizedCache<StyleBoxFlat> _cache;

    /// <summary>初始化有界量化样式盒缓存。</summary>
    /// <param name="capacity">最大缓存条目上限（默认 <see cref="DefaultCapacity" /> = 512）。</param>
    [ExcludeFromCodeCoverage(Justification = "Default factory allocates live Godot StyleBoxFlat native objects.")]
    public GodotStyleBoxCache(int capacity = DefaultCapacity)
        : this(capacity, static spec => GodotStyleBoxFactory.CreateFlat(spec))
    {
    }

    internal GodotStyleBoxCache(int capacity, Func<GodotStyleBoxSpec, StyleBoxFlat> factory)
    {
        _cache = new BoundedQuantizedCache<StyleBoxFlat>(capacity, factory);
    }

    /// <summary>获取缓存最大容量上限。</summary>
    public int Capacity => _cache.Capacity;

    /// <summary>获取当前已缓存的样式盒数量。</summary>
    public int Count => _cache.Count;

    /// <summary>获取累计命中次数。</summary>
    public long Hits => _cache.Hits;

    /// <summary>获取累计未命中（新建）次数。</summary>
    public long Misses => _cache.Misses;

    /// <summary>按样式规格获取或创建量化缓存的 <see cref="StyleBoxFlat" />。</summary>
    /// <param name="spec">样式盒规格（包含逐边描边、阴影与安全内边距下限）。</param>
    /// <returns>复用或新建的 <see cref="StyleBoxFlat" /> 实例。</returns>
    public StyleBoxFlat GetOrCreate(in GodotStyleBoxSpec spec) => _cache.GetOrCreate(spec);

    /// <summary>清空全部缓存条目并重置统计计数。</summary>
    public void Clear() => _cache.Clear();

    /// <summary>
    ///     纯托管的泛型有界量化缓存内核，供 <see cref="GodotStyleBoxCache" /> 与无原生 Godot 环境的单元测试复用。
    ///     超出容量上限时按 FIFO 顺序淘汰最早写入的键；本类型非线程安全，调用方须在同一线程或外部锁保护下串行访问。
    /// </summary>
    /// <typeparam name="TStyle">样式对象类型。</typeparam>
    internal sealed class BoundedQuantizedCache<TStyle>
    {
        private readonly Dictionary<QuantizedStyleKey, TStyle> _entries;
        private readonly Queue<QuantizedStyleKey> _order;
        private readonly Func<GodotStyleBoxSpec, TStyle> _factory;

        /// <summary>初始化有界量化缓存实例。</summary>
        /// <param name="capacity">缓存最大条目上限，必须大于等于 1。</param>
        /// <param name="factory">未命中时根据规范化规格创建样式对象的工厂委托。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity" /> 小于 1 时抛出。</exception>
        /// <exception cref="ArgumentNullException"><paramref name="factory" /> 为 <see langword="null" /> 时抛出。</exception>
        public BoundedQuantizedCache(int capacity, Func<GodotStyleBoxSpec, TStyle> factory)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
            Capacity = capacity;
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _entries = new Dictionary<QuantizedStyleKey, TStyle>(Math.Min(capacity, 64));
            _order = new Queue<QuantizedStyleKey>(Math.Min(capacity, 64));
        }

        /// <summary>获取缓存允许容纳的最大条目数。</summary>
        public int Capacity
        {
            get;
        }

        /// <summary>获取当前缓存中的活跃条目数量。</summary>
        public int Count => _entries.Count;

        /// <summary>获取自初始化或上次 <see cref="Clear" /> 以来累计命中次数。</summary>
        public long Hits
        {
            get;
            private set;
        }

        /// <summary>获取自初始化或上次 <see cref="Clear" /> 以来累计未命中并新建的次数。</summary>
        public long Misses
        {
            get;
            private set;
        }

        /// <summary>按量化规格查找缓存项；未命中时调用工厂创建、必要时按 FIFO 淘汰最早条目并写入缓存。</summary>
        /// <param name="spec">输入样式规格（将在查找前自动规范化并应用内边距安全下限）。</param>
        /// <returns>复用或新建的样式实例。</returns>
        public TStyle GetOrCreate(in GodotStyleBoxSpec spec)
        {
            var normalized = spec.Normalize();
            var key = QuantizedStyleKey.FromSpec(normalized);
            if (_entries.TryGetValue(key, out var existing))
            {
                Hits++;
                return existing;
            }

            Misses++;
            if (_entries.Count >= Capacity)
            {
                while (_order.Count > 0 && _entries.Count >= Capacity)
                {
                    var oldest = _order.Dequeue();
                    _entries.Remove(oldest);
                }
            }

            var created = _factory(normalized);
            _entries[key] = created;
            _order.Enqueue(key);
            return created;
        }

        /// <summary>清空全部缓存条目与淘汰队列，并重置命中与未命中计数器。</summary>
        public void Clear()
        {
            _entries.Clear();
            _order.Clear();
            Hits = 0;
            Misses = 0;
        }
    }

    /// <summary>量化后的样式盒缓存键（8-bit RGBA 与 0.5px 浮点量化）。</summary>
    /// <param name="BgRgba">量化后的背景色 RGBA 打包值。</param>
    /// <param name="BorderRgba">量化后的边框色 RGBA 打包值。</param>
    /// <param name="BorderLeft">左边框宽度（像素）。</param>
    /// <param name="BorderTop">上边框宽度（像素）。</param>
    /// <param name="BorderRight">右边框宽度（像素）。</param>
    /// <param name="BorderBottom">下边框宽度（像素）。</param>
    /// <param name="CornerRadius">圆角半径（像素）。</param>
    /// <param name="PadLeftHalfPx">按 0.5px 量化后的左内边距。</param>
    /// <param name="PadTopHalfPx">按 0.5px 量化后的上内边距。</param>
    /// <param name="PadRightHalfPx">按 0.5px 量化后的右内边距。</param>
    /// <param name="PadBottomHalfPx">按 0.5px 量化后的下内边距。</param>
    /// <param name="ShadowRgba">量化后的阴影色 RGBA 打包值。</param>
    /// <param name="ShadowSize">阴影模糊半径（像素）。</param>
    /// <param name="ShadowOffsetXHalfPx">按 0.5px 量化后的阴影 X 偏移。</param>
    /// <param name="ShadowOffsetYHalfPx">按 0.5px 量化后的阴影 Y 偏移。</param>
    [StructLayout(LayoutKind.Auto)]
    internal readonly record struct QuantizedStyleKey(
        uint BgRgba,
        uint BorderRgba,
        int BorderLeft,
        int BorderTop,
        int BorderRight,
        int BorderBottom,
        int CornerRadius,
        int PadLeftHalfPx,
        int PadTopHalfPx,
        int PadRightHalfPx,
        int PadBottomHalfPx,
        uint ShadowRgba,
        int ShadowSize,
        int ShadowOffsetXHalfPx,
        int ShadowOffsetYHalfPx)
    {
        /// <summary>从规范化后的 <see cref="GodotStyleBoxSpec" /> 构造量化缓存键。</summary>
        /// <param name="spec">规范化样式盒规格。</param>
        /// <returns>对应的量化缓存键。</returns>
        public static QuantizedStyleKey FromSpec(in GodotStyleBoxSpec spec) => new(
            PackColor(spec.Background),
            PackColor(spec.Border),
            spec.BorderLeft,
            spec.BorderTop,
            spec.BorderRight,
            spec.BorderBottom,
            spec.CornerRadius,
            QuantizeHalfPx(spec.PadLeft),
            QuantizeHalfPx(spec.PadTop),
            QuantizeHalfPx(spec.PadRight),
            QuantizeHalfPx(spec.PadBottom),
            PackColor(spec.ShadowColor),
            spec.ShadowSize,
            QuantizeHalfPx(spec.ShadowOffset.X),
            QuantizeHalfPx(spec.ShadowOffset.Y));

        private static uint PackColor(Color c)
        {
            var r = (uint)Math.Clamp((int)MathF.Round((float.IsFinite(c.R) ? c.R : 0f) * 255f, MidpointRounding.AwayFromZero), 0, 255);
            var g = (uint)Math.Clamp((int)MathF.Round((float.IsFinite(c.G) ? c.G : 0f) * 255f, MidpointRounding.AwayFromZero), 0, 255);
            var b = (uint)Math.Clamp((int)MathF.Round((float.IsFinite(c.B) ? c.B : 0f) * 255f, MidpointRounding.AwayFromZero), 0, 255);
            var a = (uint)Math.Clamp((int)MathF.Round((float.IsFinite(c.A) ? c.A : 0f) * 255f, MidpointRounding.AwayFromZero), 0, 255);
            return (r << 24) | (g << 16) | (b << 8) | a;
        }

        private static int QuantizeHalfPx(float value) =>
            float.IsFinite(value) ? (int)MathF.Round(value * 2f, MidpointRounding.AwayFromZero) : 0;
    }
}
