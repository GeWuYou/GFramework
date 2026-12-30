// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace GFramework.Godot.UI;

/// <summary>
///     有界量化样式盒缓存（默认上限 <see cref="DefaultCapacity" /> = 512 条）：
///     支持 <see cref="StyleBoxFlat" />、<see cref="StyleBoxTexture" /> 与 <see cref="StyleBoxEmpty" /> 的量化复用，
///     将颜色按 8-bit RGBA、边距与阴影偏移按 0.5px 量化后复用样式盒实例，消除高频 UI 刷新中的重复对象分配，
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
    private readonly BoundedKeyedCache<QuantizedTextureKey, GodotStyleBoxTextureSpec, StyleBoxTexture> _textureCache;
    private readonly BoundedKeyedCache<QuantizedEmptyKey, GodotStyleBoxEmptySpec, StyleBoxEmpty> _emptyCache;

    /// <summary>初始化有界量化样式盒缓存。</summary>
    /// <param name="capacity">每类样式盒的最大缓存条目上限（默认 <see cref="DefaultCapacity" /> = 512）。</param>
    [ExcludeFromCodeCoverage(Justification = "Default factories allocate live Godot StyleBox native objects.")]
    public GodotStyleBoxCache(int capacity = DefaultCapacity)
        : this(
            capacity,
            static spec => GodotStyleBoxFactory.CreateFlat(spec),
            static spec => GodotStyleBoxFactory.CreateTexture(spec),
            static spec => GodotStyleBoxFactory.CreateEmpty(spec))
    {
    }

    /// <summary>使用自定义扁平样式盒工厂初始化有界量化样式盒缓存（供单元测试注入替身工厂）。</summary>
    /// <param name="capacity">每类样式盒的最大缓存条目上限。</param>
    /// <param name="factory">未命中时创建 <see cref="StyleBoxFlat" /> 的工厂委托。</param>
    internal GodotStyleBoxCache(int capacity, Func<GodotStyleBoxSpec, StyleBoxFlat> factory)
        : this(
            capacity,
            factory,
            static spec => GodotStyleBoxFactory.CreateTexture(spec),
            static spec => GodotStyleBoxFactory.CreateEmpty(spec))
    {
    }

    /// <summary>使用自定义扁平、九宫格纹理与空白样式盒工厂初始化有界量化样式盒缓存（供单元测试注入替身工厂）。</summary>
    /// <param name="capacity">每类样式盒的最大缓存条目上限。</param>
    /// <param name="flatFactory">未命中时创建 <see cref="StyleBoxFlat" /> 的工厂委托。</param>
    /// <param name="textureFactory">未命中时创建 <see cref="StyleBoxTexture" /> 的工厂委托。</param>
    /// <param name="emptyFactory">未命中时创建 <see cref="StyleBoxEmpty" /> 的工厂委托。</param>
    internal GodotStyleBoxCache(
        int capacity,
        Func<GodotStyleBoxSpec, StyleBoxFlat> flatFactory,
        Func<GodotStyleBoxTextureSpec, StyleBoxTexture> textureFactory,
        Func<GodotStyleBoxEmptySpec, StyleBoxEmpty> emptyFactory)
    {
        _cache = new BoundedQuantizedCache<StyleBoxFlat>(capacity, flatFactory);
        _textureCache = new BoundedKeyedCache<QuantizedTextureKey, GodotStyleBoxTextureSpec, StyleBoxTexture>(
            capacity,
            static spec => spec.Normalize(),
            static normalized => QuantizedTextureKey.FromSpec(normalized),
            textureFactory);
        _emptyCache = new BoundedKeyedCache<QuantizedEmptyKey, GodotStyleBoxEmptySpec, StyleBoxEmpty>(
            capacity,
            static spec => spec.Normalize(),
            static normalized => QuantizedEmptyKey.FromSpec(normalized),
            emptyFactory);
    }

    /// <summary>获取每类样式盒的缓存最大容量上限。</summary>
    public int Capacity => _cache.Capacity;

    /// <summary>获取当前已缓存的全部样式盒总数（含 Flat / Texture / Empty）。</summary>
    public int Count => _cache.Count + _textureCache.Count + _emptyCache.Count;

    /// <summary>获取累计命中次数。</summary>
    public long Hits => _cache.Hits + _textureCache.Hits + _emptyCache.Hits;

    /// <summary>获取累计未命中（新建）次数。</summary>
    public long Misses => _cache.Misses + _textureCache.Misses + _emptyCache.Misses;

    /// <summary>按样式规格获取或创建量化缓存的 <see cref="StyleBoxFlat" />。</summary>
    /// <param name="spec">扁平样式盒规格（包含逐边描边、圆角细分、中心绘制、外扩边距、阴影与安全内边距下限）。</param>
    /// <returns>复用或新建的 <see cref="StyleBoxFlat" /> 实例。</returns>
    public StyleBoxFlat GetOrCreate(in GodotStyleBoxSpec spec) => _cache.GetOrCreate(spec);

    /// <summary>按九宫格纹理样式规格获取或创建量化缓存的 <see cref="StyleBoxTexture" />。</summary>
    /// <param name="spec">纹理样式盒规格。</param>
    /// <returns>复用或新建的 <see cref="StyleBoxTexture" /> 实例。</returns>
    public StyleBoxTexture GetOrCreate(in GodotStyleBoxTextureSpec spec) => _textureCache.GetOrCreate(spec);

    /// <summary>按空白样式规格获取或创建量化缓存的 <see cref="StyleBoxEmpty" />。</summary>
    /// <param name="spec">空白样式盒规格。</param>
    /// <returns>复用或新建的 <see cref="StyleBoxEmpty" /> 实例。</returns>
    public StyleBoxEmpty GetOrCreate(in GodotStyleBoxEmptySpec spec) => _emptyCache.GetOrCreate(spec);

    /// <summary>清空全部缓存条目并重置统计计数。</summary>
    public void Clear()
    {
        _cache.Clear();
        _textureCache.Clear();
        _emptyCache.Clear();
    }

    /// <summary>
    ///     通用纯托管有界 FIFO 键值缓存内核，供 Flat / Texture / Empty 样式盒缓存与单元测试复用。
    ///     本类型非线程安全，调用方须在同一线程或外部锁保护下串行访问。
    /// </summary>
    /// <typeparam name="TKey">量化缓存键类型。</typeparam>
    /// <typeparam name="TSpec">输入样式规格类型。</typeparam>
    /// <typeparam name="TStyle">样式对象类型。</typeparam>
    internal sealed class BoundedKeyedCache<TKey, TSpec, TStyle>
        where TKey : notnull
    {
        private readonly Dictionary<TKey, TStyle> _entries;
        private readonly Queue<TKey> _order;
        private readonly Func<TSpec, TSpec> _normalizer;
        private readonly Func<TSpec, TKey> _keySelector;
        private readonly Func<TSpec, TStyle> _factory;

        /// <summary>初始化有界键值缓存实例。</summary>
        /// <param name="capacity">缓存最大条目上限，必须大于等于 1。</param>
        /// <param name="normalizer">规范化规格委托。</param>
        /// <param name="keySelector">从规范化规格构造缓存键的委托。</param>
        /// <param name="factory">未命中时创建样式对象的工厂委托。</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity" /> 小于 1 时抛出。</exception>
        public BoundedKeyedCache(
            int capacity,
            Func<TSpec, TSpec> normalizer,
            Func<TSpec, TKey> keySelector,
            Func<TSpec, TStyle> factory)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
            Capacity = capacity;
            _normalizer = normalizer ?? throw new ArgumentNullException(nameof(normalizer));
            _keySelector = keySelector ?? throw new ArgumentNullException(nameof(keySelector));
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _entries = new Dictionary<TKey, TStyle>(Math.Min(capacity, 64));
            _order = new Queue<TKey>(Math.Min(capacity, 64));
        }

        /// <summary>获取缓存允许容纳的最大条目数。</summary>
        public int Capacity
        {
            get;
        }

        /// <summary>获取当前缓存中的活跃条目数量。</summary>
        public int Count => _entries.Count;

        /// <summary>获取累计命中次数。</summary>
        public long Hits
        {
            get;
            private set;
        }

        /// <summary>获取累计未命中并新建的次数。</summary>
        public long Misses
        {
            get;
            private set;
        }

        /// <summary>按量化规格查找缓存项；未命中时调用工厂创建并按 FIFO 维护容量上限。</summary>
        /// <param name="spec">输入样式规格。</param>
        /// <returns>复用或新建的样式实例。</returns>
        public TStyle GetOrCreate(in TSpec spec)
        {
            var normalized = _normalizer(spec);
            var key = _keySelector(normalized);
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

        /// <summary>清空全部缓存条目与统计计数。</summary>
        public void Clear()
        {
            _entries.Clear();
            _order.Clear();
            Hits = 0;
            Misses = 0;
        }
    }

    /// <summary>
    ///     纯托管的扁平样式盒有界量化缓存内核，供 <see cref="GodotStyleBoxCache" /> 与无原生 Godot 环境的单元测试复用。
    ///     超出容量上限时按 FIFO 顺序淘汰最早写入的键；本类型非线程安全，调用方须在同一线程或外部锁保护下串行访问。
    /// </summary>
    /// <typeparam name="TStyle">样式对象类型。</typeparam>
    /// <remarks>初始化有界量化缓存实例。</remarks>
    /// <param name="capacity">缓存最大条目上限，必须大于等于 1。</param>
    /// <param name="factory">未命中时根据规范化规格创建样式对象的工厂委托。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="capacity" /> 小于 1 时抛出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="factory" /> 为 <see langword="null" /> 时抛出。</exception>
    internal sealed class BoundedQuantizedCache<TStyle>(int capacity, Func<GodotStyleBoxSpec, TStyle> factory)
    {
        private readonly BoundedKeyedCache<QuantizedStyleKey, GodotStyleBoxSpec, TStyle> _inner = new(
                capacity,
                static spec => spec.Normalize(),
                static normalized => QuantizedStyleKey.FromSpec(normalized),
                factory);

        /// <summary>获取缓存允许容纳的最大条目数。</summary>
        public int Capacity => _inner.Capacity;

        /// <summary>获取当前缓存中的活跃条目数量。</summary>
        public int Count => _inner.Count;

        /// <summary>获取自初始化或上次 <see cref="Clear" /> 以来累计命中次数。</summary>
        public long Hits => _inner.Hits;

        /// <summary>获取自初始化或上次 <see cref="Clear" /> 以来累计未命中并新建的次数。</summary>
        public long Misses => _inner.Misses;

        /// <summary>按量化规格查找缓存项；未命中时调用工厂创建、必要时按 FIFO 淘汰最早条目并写入缓存。</summary>
        /// <param name="spec">输入样式规格（将在查找前自动规范化并应用内边距安全下限）。</param>
        /// <returns>复用或新建的样式实例。</returns>
        public TStyle GetOrCreate(in GodotStyleBoxSpec spec) => _inner.GetOrCreate(spec);

        /// <summary>清空全部缓存条目与淘汰队列，并重置命中与未命中计数器。</summary>
        public void Clear() => _inner.Clear();
    }

    /// <summary>量化后的扁平样式盒缓存键（8-bit RGBA 与 0.5px 浮点量化）。</summary>
    /// <param name="BgRgba">量化后的背景色 RGBA 打包值。</param>
    /// <param name="BorderRgba">量化后的边框色 RGBA 打包值。</param>
    /// <param name="BorderLeft">左边框宽度（像素）。</param>
    /// <param name="BorderTop">上边框宽度（像素）。</param>
    /// <param name="BorderRight">右边框宽度（像素）。</param>
    /// <param name="BorderBottom">下边框宽度（像素）。</param>
    /// <param name="CornerRadius">圆角半径（像素）。</param>
    /// <param name="CornerDetail">圆角细分段数。</param>
    /// <param name="DrawCenter">是否绘制背景填充中心区域。</param>
    /// <param name="PadLeftHalfPx">按 0.5px 量化后的左内边距。</param>
    /// <param name="PadTopHalfPx">按 0.5px 量化后的上内边距。</param>
    /// <param name="PadRightHalfPx">按 0.5px 量化后的右内边距。</param>
    /// <param name="PadBottomHalfPx">按 0.5px 量化后的下内边距。</param>
    /// <param name="ExpandLeftHalfPx">按 0.5px 量化后的左外扩边距。</param>
    /// <param name="ExpandTopHalfPx">按 0.5px 量化后的上外扩边距。</param>
    /// <param name="ExpandRightHalfPx">按 0.5px 量化后的右外扩边距。</param>
    /// <param name="ExpandBottomHalfPx">按 0.5px 量化后的下外扩边距。</param>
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
        int CornerDetail,
        bool DrawCenter,
        int PadLeftHalfPx,
        int PadTopHalfPx,
        int PadRightHalfPx,
        int PadBottomHalfPx,
        int ExpandLeftHalfPx,
        int ExpandTopHalfPx,
        int ExpandRightHalfPx,
        int ExpandBottomHalfPx,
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
            spec.CornerDetail,
            spec.DrawCenter,
            QuantizeHalfPx(spec.PadLeft),
            QuantizeHalfPx(spec.PadTop),
            QuantizeHalfPx(spec.PadRight),
            QuantizeHalfPx(spec.PadBottom),
            QuantizeHalfPx(spec.ExpandMarginLeft),
            QuantizeHalfPx(spec.ExpandMarginTop),
            QuantizeHalfPx(spec.ExpandMarginRight),
            QuantizeHalfPx(spec.ExpandMarginBottom),
            PackColor(spec.ShadowColor),
            spec.ShadowSize,
            QuantizeHalfPx(spec.ShadowOffset.X),
            QuantizeHalfPx(spec.ShadowOffset.Y));
    }

    /// <summary>量化后的九宫格纹理样式盒缓存键。</summary>
    /// <param name="Texture">源纹理对象引用。</param>
    /// <param name="TextureMarginLeftHalfPx">按 0.5px 量化后的左切片边距。</param>
    /// <param name="TextureMarginTopHalfPx">按 0.5px 量化后的上切片边距。</param>
    /// <param name="TextureMarginRightHalfPx">按 0.5px 量化后的右切片边距。</param>
    /// <param name="TextureMarginBottomHalfPx">按 0.5px 量化后的下切片边距。</param>
    /// <param name="RegionXHalfPx">按 0.5px 量化后的区域 X。</param>
    /// <param name="RegionYHalfPx">按 0.5px 量化后的区域 Y。</param>
    /// <param name="RegionWHalfPx">按 0.5px 量化后的区域宽。</param>
    /// <param name="RegionHHalfPx">按 0.5px 量化后的区域高。</param>
    /// <param name="AxisStretchHorizontal">水平拉伸模式。</param>
    /// <param name="AxisStretchVertical">垂直拉伸模式。</param>
    /// <param name="ModulateRgba">量化后的颜色调制值。</param>
    /// <param name="DrawCenter">是否绘制中心区域。</param>
    /// <param name="PadLeftHalfPx">按 0.5px 量化后的左内容内边距。</param>
    /// <param name="PadTopHalfPx">按 0.5px 量化后的上内容内边距。</param>
    /// <param name="PadRightHalfPx">按 0.5px 量化后的右内容内边距。</param>
    /// <param name="PadBottomHalfPx">按 0.5px 量化后的下内容内边距。</param>
    /// <param name="ExpandLeftHalfPx">按 0.5px 量化后的左外扩边距。</param>
    /// <param name="ExpandTopHalfPx">按 0.5px 量化后的上外扩边距。</param>
    /// <param name="ExpandRightHalfPx">按 0.5px 量化后的右外扩边距。</param>
    /// <param name="ExpandBottomHalfPx">按 0.5px 量化后的下外扩边距。</param>
    [StructLayout(LayoutKind.Auto)]
    internal readonly record struct QuantizedTextureKey(
        Texture2D? Texture,
        int TextureMarginLeftHalfPx,
        int TextureMarginTopHalfPx,
        int TextureMarginRightHalfPx,
        int TextureMarginBottomHalfPx,
        int RegionXHalfPx,
        int RegionYHalfPx,
        int RegionWHalfPx,
        int RegionHHalfPx,
        StyleBoxTexture.AxisStretchMode AxisStretchHorizontal,
        StyleBoxTexture.AxisStretchMode AxisStretchVertical,
        uint ModulateRgba,
        bool DrawCenter,
        int PadLeftHalfPx,
        int PadTopHalfPx,
        int PadRightHalfPx,
        int PadBottomHalfPx,
        int ExpandLeftHalfPx,
        int ExpandTopHalfPx,
        int ExpandRightHalfPx,
        int ExpandBottomHalfPx)
    {
        /// <summary>从规范化后的 <see cref="GodotStyleBoxTextureSpec" /> 构造量化缓存键。</summary>
        /// <param name="spec">规范化纹理样式盒规格。</param>
        /// <returns>对应的量化缓存键。</returns>
        public static QuantizedTextureKey FromSpec(in GodotStyleBoxTextureSpec spec) => new(
            spec.Texture,
            QuantizeHalfPx(spec.TextureMarginLeft),
            QuantizeHalfPx(spec.TextureMarginTop),
            QuantizeHalfPx(spec.TextureMarginRight),
            QuantizeHalfPx(spec.TextureMarginBottom),
            QuantizeHalfPx(spec.RegionRect.Position.X),
            QuantizeHalfPx(spec.RegionRect.Position.Y),
            QuantizeHalfPx(spec.RegionRect.Size.X),
            QuantizeHalfPx(spec.RegionRect.Size.Y),
            spec.AxisStretchHorizontal,
            spec.AxisStretchVertical,
            PackColor(spec.ModulateColor),
            spec.DrawCenter,
            QuantizeHalfPx(spec.PadLeft),
            QuantizeHalfPx(spec.PadTop),
            QuantizeHalfPx(spec.PadRight),
            QuantizeHalfPx(spec.PadBottom),
            QuantizeHalfPx(spec.ExpandMarginLeft),
            QuantizeHalfPx(spec.ExpandMarginTop),
            QuantizeHalfPx(spec.ExpandMarginRight),
            QuantizeHalfPx(spec.ExpandMarginBottom));
    }

    /// <summary>量化后的空白样式盒缓存键。</summary>
    /// <param name="PadLeftHalfPx">按 0.5px 量化后的左内边距。</param>
    /// <param name="PadTopHalfPx">按 0.5px 量化后的上内边距。</param>
    /// <param name="PadRightHalfPx">按 0.5px 量化后的右内边距。</param>
    /// <param name="PadBottomHalfPx">按 0.5px 量化后的下内边距。</param>
    [StructLayout(LayoutKind.Auto)]
    internal readonly record struct QuantizedEmptyKey(
        int PadLeftHalfPx,
        int PadTopHalfPx,
        int PadRightHalfPx,
        int PadBottomHalfPx)
    {
        /// <summary>从规范化后的 <see cref="GodotStyleBoxEmptySpec" /> 构造量化缓存键。</summary>
        /// <param name="spec">规范化空白样式盒规格。</param>
        /// <returns>对应的量化缓存键。</returns>
        public static QuantizedEmptyKey FromSpec(in GodotStyleBoxEmptySpec spec) => new(
            QuantizeHalfPx(spec.PadLeft),
            QuantizeHalfPx(spec.PadTop),
            QuantizeHalfPx(spec.PadRight),
            QuantizeHalfPx(spec.PadBottom));
    }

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
