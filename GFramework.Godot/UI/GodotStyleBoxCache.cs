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
    /// </summary>
    /// <typeparam name="TStyle">样式对象类型。</typeparam>
    internal sealed class BoundedQuantizedCache<TStyle>
    {
        private readonly Dictionary<QuantizedStyleKey, TStyle> _entries;
        private readonly Queue<QuantizedStyleKey> _order;
        private readonly Func<GodotStyleBoxSpec, TStyle> _factory;

        public BoundedQuantizedCache(int capacity, Func<GodotStyleBoxSpec, TStyle> factory)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
            Capacity = capacity;
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _entries = new Dictionary<QuantizedStyleKey, TStyle>(Math.Min(capacity, 64));
            _order = new Queue<QuantizedStyleKey>(Math.Min(capacity, 64));
        }

        public int Capacity
        {
            get;
        }

        public int Count => _entries.Count;

        public long Hits
        {
            get;
            private set;
        }

        public long Misses
        {
            get;
            private set;
        }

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

        public void Clear()
        {
            _entries.Clear();
            _order.Clear();
            Hits = 0;
            Misses = 0;
        }
    }

    /// <summary>量化后的样式盒缓存键（8-bit RGBA 与 0.5px 浮点量化）。</summary>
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
            var r = (uint)Math.Clamp((int)MathF.Round((float.IsFinite(c.R) ? c.R : 0f) * 255f), 0, 255);
            var g = (uint)Math.Clamp((int)MathF.Round((float.IsFinite(c.G) ? c.G : 0f) * 255f), 0, 255);
            var b = (uint)Math.Clamp((int)MathF.Round((float.IsFinite(c.B) ? c.B : 0f) * 255f), 0, 255);
            var a = (uint)Math.Clamp((int)MathF.Round((float.IsFinite(c.A) ? c.A : 0f) * 255f), 0, 255);
            return (r << 24) | (g << 16) | (b << 8) | a;
        }

        private static int QuantizeHalfPx(float value) =>
            float.IsFinite(value) ? (int)MathF.Round(value * 2f, MidpointRounding.AwayFromZero) : 0;
    }
}
