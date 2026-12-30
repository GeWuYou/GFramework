// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace GFramework.Godot.Data;

/// <summary>
///     支持负缓存（缺失资源记忆）与派生变体缓存的 Godot 懒加载资产缓存器；
///     可在渲染热路径安全重复查询可选资产，并在宿主退出时通过 <see cref="Clear" /> 或 <see cref="Dispose" /> 统一释放引用。
/// </summary>
/// <remarks>
///     <para>
///         线程安全与并发约定：内部缓存字典的读写受互斥锁保护，但底层 <see cref="IGodotResourceLoaderBackend" /> 加载与
///         <see cref="TryGetOrAddVariant{TKey, TValue}" /> 的工厂委托在锁外执行，以便派生工厂安全重入 <see cref="TryGet{TResource}" />
///         而不发生死锁。因此，同一键发生并发缓存未命中时，加载器或工厂可能被重复调用，且最先回写锁内的实例将胜出（工厂应保持幂等且无外部副作用）。
///     </para>
///     <para>
///         生命周期与清理边界：每次调用 <see cref="Clear" /> 或 <see cref="Dispose" /> 都会撤销未完成的加载票据，
///         使清理之前发起的在途加载/工厂结果不会在 <see cref="Clear" /> 返回后重新回填缓存；使用默认 Godot
///         <see cref="ResourceLoader" /> 后端时仍应在 Godot 主线程执行查询，并在宿主停止消费方后再执行最终清理。
///     </para>
/// </remarks>
/// <param name="backend">可选资源加载后端；默认使用 <see cref="GodotResourceLoaderBackend.Instance" />。</param>
/// <param name="cacheMissing">是否缓存缺失资源的空结果以避免每帧重复探测磁盘，默认 <see langword="true" />。</param>
public sealed class GodotAssetCache(IGodotResourceLoaderBackend? backend = null, bool cacheMissing = true) : IDisposable
{
    private readonly IGodotResourceLoaderBackend _backend = backend ?? GodotResourceLoaderBackend.Instance;
    private readonly bool _cacheMissing = cacheMissing;
    private readonly Lock _sync = new();
    private readonly Dictionary<ResourceCacheKey, object?> _resources = [];
    private readonly Dictionary<VariantCacheKey, object?> _variants = [];
    private readonly Dictionary<AtlasCellCacheKey, object?> _atlasCells = [];
    // 仅未完成的加载持有票据，按键失效不会影响其它资源或长驻已失效的键。
    private readonly Dictionary<object, LoadTicket> _pending = [];
    private readonly Dictionary<AtlasCellCacheKey, LoadTicket> _pendingAtlasCells = [];
    private long _missingAssetCount;

    /// <summary>
    ///     获取自创建以来通过后端探测到的缺失资源累计次数（包含触发占位回退的缺失请求）。
    /// </summary>
    public long MissingAssetCount => Interlocked.Read(ref _missingAssetCount);

    /// <summary>
    ///     获取或设置可选缺失资产遥测回调（当后端未命中资源时在缓存锁外触发，参数为资源路径与请求类型）。
    /// </summary>
    public Action<string, Type>? OnMissingAsset
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选缺失资产占位资源工厂（当后端未命中资源时在缓存锁外触发；若返回兼容目标类型的实例则作为回退资源返回并按负缓存策略缓存）。
    /// </summary>
    public Func<string, Type, object?>? MissingAssetPlaceholderFactory
    {
        get;
        set;
    }

    private sealed class LoadTicket
    {
        /// <summary>仍持有当前代次票据的在途调用数，仅在缓存锁内读写。</summary>
        public int Readers
        {
            get; set;
        }
    }

    private LoadTicket BeginLoad(object key)
    {
        if (!_pending.TryGetValue(key, out var ticket))
        {
            ticket = new LoadTicket();
            _pending.Add(key, ticket);
        }

        ticket.Readers++;
        return ticket;
    }

    private bool FinishLoad(object key, LoadTicket ticket)
    {
        if (!_pending.TryGetValue(key, out var current) || current != ticket)
        {
            return false;
        }

        if (--ticket.Readers == 0)
        {
            _pending.Remove(key);
        }

        return true;
    }

    /// <summary>
    ///     获取当前资源缓存表中的条目数量（含负缓存条目）。
    /// </summary>
    public int CachedResourceCount
    {
        get
        {
            lock (_sync)
            {
                return _resources.Count;
            }
        }
    }

    /// <summary>
    ///     获取当前派生变体缓存表中的条目数量（含图集单元格切片与负缓存条目）。
    /// </summary>
    public int CachedVariantCount
    {
        get
        {
            lock (_sync)
            {
                return _variants.Count + _atlasCells.Count;
            }
        }
    }

    /// <summary>
    ///     尝试懒加载并缓存指定路径与类型的资源。
    /// </summary>
    /// <typeparam name="TResource">期望的资源类型。</typeparam>
    /// <param name="resourcePath">资源路径（例如 <c>res://assets/ui/panel.png</c>）。</param>
    /// <param name="resource">加载成功时输出资源实例；否则为 <see langword="null" />。</param>
    /// <returns>成功获取到资源时返回 <see langword="true" />。</returns>
    public bool TryGet<TResource>(string resourcePath, [NotNullWhen(true)] out TResource? resource)
        where TResource : class
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
        {
            resource = null;
            return false;
        }

        var key = new ResourceCacheKey(typeof(TResource), resourcePath);
        LoadTicket ticket;
        lock (_sync)
        {
            if (_resources.TryGetValue(key, out var cached))
            {
                resource = cached as TResource;
                return resource is not null;
            }

            ticket = BeginLoad(resourcePath);
        }

        var (loaded, backendMissing) = LoadResourceOutsideLock<TResource>(resourcePath, ticket);
        lock (_sync)
        {
            if (!FinishLoad(resourcePath, ticket))
            {
                resource = loaded;
                return loaded is not null;
            }

            if (_resources.TryGetValue(key, out var existing))
            {
                resource = existing as TResource;
                return resource is not null;
            }

            if ((loaded is not null && !backendMissing) || _cacheMissing)
            {
                _resources[key] = loaded;
            }
        }

        resource = loaded;
        return loaded is not null;
    }

    private (TResource? Loaded, bool BackendMissing) LoadResourceOutsideLock<TResource>(string resourcePath, LoadTicket ticket)
        where TResource : class
    {
        try
        {
            TResource? loaded = null;
            if (_backend.Exists(resourcePath))
            {
                loaded = _backend.Load(resourcePath, typeof(TResource)) as TResource;
            }

            if (loaded is null)
            {
                return (HandleMissingResource<TResource>(resourcePath), BackendMissing: true);
            }

            return (loaded, BackendMissing: false);
        }
        catch
        {
            lock (_sync)
            {
                FinishLoad(resourcePath, ticket);
            }

            throw;
        }
    }

    private TResource? HandleMissingResource<TResource>(string resourcePath)
        where TResource : class
    {
        Interlocked.Increment(ref _missingAssetCount);
        OnMissingAsset?.Invoke(resourcePath, typeof(TResource));
        var placeholder = MissingAssetPlaceholderFactory?.Invoke(resourcePath, typeof(TResource));
        return placeholder as TResource;
    }

    /// <summary>尝试懒加载并缓存 2D 贴图资源。</summary>
    /// <param name="resourcePath">贴图资源路径。</param>
    /// <param name="texture">成功时输出贴图实例。</param>
    /// <returns>加载成功时返回 <see langword="true" />。</returns>
    public bool TryGetTexture(string resourcePath, [NotNullWhen(true)] out Texture2D? texture) =>
        TryGet(resourcePath, out texture);

    /// <summary>尝试懒加载并缓存着色器资源。</summary>
    /// <param name="resourcePath">着色器资源路径。</param>
    /// <param name="shader">成功时输出着色器实例。</param>
    /// <returns>加载成功时返回 <see langword="true" />。</returns>
    public bool TryGetShader(string resourcePath, [NotNullWhen(true)] out Shader? shader) =>
        TryGet(resourcePath, out shader);

    /// <summary>尝试懒加载并缓存字体资源。</summary>
    /// <param name="resourcePath">字体资源路径。</param>
    /// <param name="font">成功时输出字体实例。</param>
    /// <returns>加载成功时返回 <see langword="true" />。</returns>
    public bool TryGetFont(string resourcePath, [NotNullWhen(true)] out Font? font) =>
        TryGet(resourcePath, out font);

    /// <summary>尝试懒加载并缓存音频流资源。</summary>
    /// <param name="resourcePath">音频资源路径。</param>
    /// <param name="stream">成功时输出音频流实例。</param>
    /// <returns>加载成功时返回 <see langword="true" />。</returns>
    public bool TryGetAudioStream(string resourcePath, [NotNullWhen(true)] out AudioStream? stream) =>
        TryGet(resourcePath, out stream);

    /// <summary>
    ///     计算规则网格图集单元格对应的像素矩形区域并可选校验底图边界（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="index">零基行优先单元格索引。</param>
    /// <param name="columns">图集每行列数（至少为 1）。</param>
    /// <param name="cellWidth">单个单元格像素宽度（至少为 1）。</param>
    /// <param name="cellHeight">单个单元格像素高度（至少为 1）。</param>
    /// <param name="region">计算成功时输出对应像素矩形。</param>
    /// <param name="textureWidth">可选底图总像素宽度；提供时校验单元格不越界。</param>
    /// <param name="textureHeight">可选底图总像素高度；提供时校验单元格不越界。</param>
    /// <returns>参数合法且未越界返回 <see langword="true" />。</returns>
    public static bool TryComputeAtlasCellRect(
        int index,
        int columns,
        int cellWidth,
        int cellHeight,
        out Rect2 region,
        int? textureWidth = null,
        int? textureHeight = null)
    {
        if (index < 0 || columns < 1 || cellWidth < 1 || cellHeight < 1)
        {
            region = default;
            return false;
        }

        var col = index % columns;
        var row = index / columns;
        var x = (long)col * cellWidth;
        var y = (long)row * cellHeight;
        if (x > int.MaxValue || y > int.MaxValue)
        {
            region = default;
            return false;
        }

        if ((textureWidth.HasValue && (textureWidth.Value <= 0 || x + cellWidth > textureWidth.Value)) ||
            (textureHeight.HasValue && (textureHeight.Value <= 0 || y + cellHeight > textureHeight.Value)))
        {
            region = default;
            return false;
        }

        region = new Rect2(x, y, cellWidth, cellHeight);
        return true;
    }

    /// <summary>
    ///     从规则网格图集资源中按单元格索引懒加载并缓存 <see cref="AtlasTexture" /> 切片（命中后零重复分配，随源资源路径一起失效）。
    /// </summary>
    /// <param name="resPath">图集底图资源路径。</param>
    /// <param name="index">零基行优先单元格索引。</param>
    /// <param name="columns">图集每行列数（至少为 1）。</param>
    /// <param name="cellWidth">单个单元格像素宽度（至少为 1）。</param>
    /// <param name="cellHeight">单个单元格像素高度（至少为 1）。</param>
    /// <param name="texture">成功时输出缓存的 <see cref="AtlasTexture" /> 实例。</param>
    /// <returns>图集存在、索引在底图范围内且切片构建成功时返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Constructs native Godot AtlasTexture backed by Texture2D.")]
    public bool TryGetAtlasCell(
        string resPath,
        int index,
        int columns,
        int cellWidth,
        int cellHeight,
        [NotNullWhen(true)] out AtlasTexture? texture)
    {
        return TryGetAtlasCellCore<Texture2D, AtlasTexture>(
            resPath,
            index,
            columns,
            cellWidth,
            cellHeight,
            static tex => (tex.GetWidth(), tex.GetHeight()),
            static (tex, region) => new AtlasTexture
            {
                Atlas = tex,
                Region = region,
            },
            out texture);
    }

    /// <summary>
    ///     纯托管可测试的图集单元格切片缓存核心：校验区域、复用底图缓存并按 <see cref="AtlasCellCacheKey" /> 缓存切片结果。
    /// </summary>
    /// <typeparam name="TAtlas">底图资源类型。</typeparam>
    /// <typeparam name="TCell">单元格切片结果类型。</typeparam>
    /// <param name="resPath">底图资源路径。</param>
    /// <param name="index">零基单元格索引。</param>
    /// <param name="columns">每行列数。</param>
    /// <param name="cellWidth">单元格宽度。</param>
    /// <param name="cellHeight">单元格高度。</param>
    /// <param name="dimensionsSelector">提取底图宽高的委托。</param>
    /// <param name="cellFactory">基于底图与像素矩形创建切片实例的工厂。</param>
    /// <param name="cell">成功时输出切片实例。</param>
    /// <returns>成功获取或创建切片时返回 <see langword="true" />。</returns>
    internal bool TryGetAtlasCellCore<TAtlas, TCell>(
        string resPath,
        int index,
        int columns,
        int cellWidth,
        int cellHeight,
        Func<TAtlas, (int Width, int Height)> dimensionsSelector,
        Func<TAtlas, Rect2, TCell> cellFactory,
        [NotNullWhen(true)] out TCell? cell)
        where TAtlas : class
        where TCell : class
    {
        if (string.IsNullOrWhiteSpace(resPath) ||
            !TryComputeAtlasCellRect(index, columns, cellWidth, cellHeight, out _))
        {
            cell = null;
            return false;
        }

        // 使用强类型值类型键直查专用字典，缓存命中时零闭包分配、零装箱。
        var key = new AtlasCellCacheKey(typeof(TCell), resPath, index, columns, cellWidth, cellHeight);
        LoadTicket ticket;
        lock (_sync)
        {
            if (_atlasCells.TryGetValue(key, out var cached))
            {
                cell = cached as TCell;
                return cell is not null;
            }

            ticket = BeginAtlasLoadLocked(key);
        }

        var created = CreateAtlasCellOutsideLock(key, dimensionsSelector, cellFactory, ticket);
        lock (_sync)
        {
            if (!FinishAtlasLoadLocked(key, ticket))
            {
                cell = created;
                return created is not null;
            }

            if (_atlasCells.TryGetValue(key, out var existing))
            {
                cell = existing as TCell;
                return cell is not null;
            }

            if (created is not null || _cacheMissing)
            {
                _atlasCells[key] = created;
            }
        }

        cell = created;
        return created is not null;
    }

    private TCell? CreateAtlasCellOutsideLock<TAtlas, TCell>(
        AtlasCellCacheKey key,
        Func<TAtlas, (int Width, int Height)> dimensionsSelector,
        Func<TAtlas, Rect2, TCell> cellFactory,
        LoadTicket ticket)
        where TAtlas : class
        where TCell : class
    {
        try
        {
            if (!TryGet<TAtlas>(key.Path, out var atlas))
            {
                return null;
            }

            var (width, height) = dimensionsSelector(atlas);
            if (!TryComputeAtlasCellRect(key.Index, key.Columns, key.CellWidth, key.CellHeight, out var region, width, height))
            {
                return null;
            }

            return cellFactory(atlas, region);
        }
        catch
        {
            lock (_sync)
            {
                FinishAtlasLoadLocked(key, ticket);
            }

            throw;
        }
    }

    private LoadTicket BeginAtlasLoadLocked(AtlasCellCacheKey key)
    {
        if (!_pendingAtlasCells.TryGetValue(key, out var ticket))
        {
            ticket = new LoadTicket();
            _pendingAtlasCells.Add(key, ticket);
        }

        ticket.Readers++;
        return ticket;
    }

    private bool FinishAtlasLoadLocked(AtlasCellCacheKey key, LoadTicket ticket)
    {
        if (!_pendingAtlasCells.TryGetValue(key, out var current) || current != ticket)
        {
            return false;
        }

        if (--ticket.Readers == 0)
        {
            _pendingAtlasCells.Remove(key);
        }

        return true;
    }

    /// <summary>
    ///     根据缓存的着色器资源创建一个新的 <see cref="ShaderMaterial" /> 实例。
    /// </summary>
    /// <param name="resourcePath">着色器资源路径。</param>
    /// <returns>着色器存在时返回新的材质实例；否则返回 <see langword="null" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Instantiates native Godot ShaderMaterial object.")]
    public ShaderMaterial? TryCreateShaderMaterial(string resourcePath)
    {
        return TryGetShader(resourcePath, out var shader) ? new ShaderMaterial { Shader = shader } : null;
    }

    /// <summary>
    ///     尝试获取或按需创建派生资产变体（例如染色贴图、解析后的图集元数据或解压后的只读图像）。
    ///     工厂委托在缓存锁外执行，可安全回调同一缓存实例上的 <see cref="TryGet{TResource}" />。
    /// </summary>
    /// <typeparam name="TKey">变体键类型（建议使用不可变值类型或 record struct）。</typeparam>
    /// <typeparam name="TValue">变体值类型。</typeparam>
    /// <param name="key">变体唯一键。</param>
    /// <param name="factory">未命中缓存时构建变体的工厂委托。</param>
    /// <param name="value">成功时输出变体实例；否则为 <see langword="null" />。</param>
    /// <returns>存在有效变体时返回 <see langword="true" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="key" /> 或 <paramref name="factory" /> 为 <see langword="null" /> 时抛出。</exception>
    public bool TryGetOrAddVariant<TKey, TValue>(
        TKey key,
        Func<TKey, TValue?> factory,
        [NotNullWhen(true)] out TValue? value)
        where TKey : notnull
        where TValue : class
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(factory);

        var cacheKey = new VariantCacheKey(typeof(TKey), typeof(TValue), key);
        LoadTicket ticket;
        lock (_sync)
        {
            if (_variants.TryGetValue(cacheKey, out var cached))
            {
                value = cached as TValue;
                return value is not null;
            }

            ticket = BeginLoad(cacheKey);
        }

        TValue? created;
        try
        {
            created = factory(key);
        }
        catch
        {
            lock (_sync)
            {
                FinishLoad(cacheKey, ticket);
            }

            throw;
        }

        lock (_sync)
        {
            if (!FinishLoad(cacheKey, ticket))
            {
                value = created;
                return created is not null;
            }

            if (_variants.TryGetValue(cacheKey, out var existing))
            {
                value = existing as TValue;
                return value is not null;
            }

            if (created is not null || _cacheMissing)
            {
                _variants[cacheKey] = created;
            }
        }

        value = created;
        return created is not null;
    }

    /// <summary>获取值类型元数据，按键和值类型隔离，默认值也是有效命中。</summary>
    /// <typeparam name="TKey">键类型。</typeparam>
    /// <typeparam name="TValue">值类型元数据。</typeparam>
    /// <param name="key">缓存键。</param>
    /// <param name="factory">锁外调用的幂等工厂。</param>
    /// <returns>缓存值或新创建的值。</returns>
    /// <exception cref="ArgumentNullException">键或工厂为空引用。</exception>
    /// <remarks>并发未命中可能多次执行工厂，失效后已有调用可收到结果，但不会将旧值写回。</remarks>
    public TValue GetOrAddMetadata<TKey, TValue>(TKey key, Func<TKey, TValue> factory)
        where TKey : notnull
        where TValue : struct
    {
        ArgumentNullException.ThrowIfNull(factory);
        TryGetOrAddVariant<TKey, Metadata<TValue>>(key, k => new Metadata<TValue>(factory(k)), out var box);
        return box!.Value;
    }

    /// <summary>使指定的值类型元数据及未完成的创建操作失效。</summary>
    /// <typeparam name="TKey">键类型。</typeparam>
    /// <typeparam name="TValue">值类型元数据。</typeparam>
    /// <param name="key">缓存键。</param>
    /// <returns>是否移除了既有条目。</returns>
    /// <exception cref="ArgumentNullException">键为空引用。</exception>
    public bool InvalidateMetadata<TKey, TValue>(TKey key)
        where TKey : notnull
        where TValue : struct => InvalidateVariant<TKey, Metadata<TValue>>(key);

    private sealed record Metadata<T>(T Value) where T : struct;

    /// <summary>
    ///     失效指定资源路径对应的全部已缓存资源条目（不限于单一资源类型）。
    /// </summary>
    /// <param name="resourcePath">要失效的资源路径。</param>
    /// <returns>移除了至少一条缓存记录时返回 <see langword="true" />。</returns>
    /// <remarks>同时撤销匹配的在途票据。旧调用仍可返回结果但不能回填。若仅存在在途调用，返回 false。</remarks>
    public bool Invalidate(string resourcePath)
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
        {
            return false;
        }

        lock (_sync)
        {
            _pending.Remove(resourcePath);
            List<ResourceCacheKey>? toRemove = null;
            foreach (var key in _resources.Keys)
            {
                if (string.Equals(key.Path, resourcePath, StringComparison.Ordinal))
                {
                    (toRemove ??= []).Add(key);
                }
            }

            var removedAny = false;
            if (toRemove is not null)
            {
                foreach (var key in toRemove)
                {
                    _resources.Remove(key);
                }

                removedAny = true;
            }

            // 同步失效依赖同一底图路径的图集单元格切片变体及其在途加载票据。
            if (InvalidateAtlasVariantsLocked(resourcePath))
            {
                removedAny = true;
            }

            return removedAny;
        }
    }

    private bool InvalidateAtlasVariantsLocked(string resourcePath)
    {
        var removed = false;
        List<AtlasCellCacheKey>? atlasCellsToRemove = null;
        foreach (var atlasKey in _atlasCells.Keys)
        {
            if (string.Equals(atlasKey.Path, resourcePath, StringComparison.Ordinal))
            {
                (atlasCellsToRemove ??= []).Add(atlasKey);
            }
        }

        if (atlasCellsToRemove is not null)
        {
            foreach (var atlasKey in atlasCellsToRemove)
            {
                _atlasCells.Remove(atlasKey);
                _pendingAtlasCells.Remove(atlasKey);
            }

            removed = true;
        }

        List<AtlasCellCacheKey>? pendingAtlasToRemove = null;
        foreach (var pendingKey in _pendingAtlasCells.Keys)
        {
            if (string.Equals(pendingKey.Path, resourcePath, StringComparison.Ordinal))
            {
                (pendingAtlasToRemove ??= []).Add(pendingKey);
            }
        }

        if (pendingAtlasToRemove is not null)
        {
            foreach (var pendingKey in pendingAtlasToRemove)
            {
                _pendingAtlasCells.Remove(pendingKey);
            }
        }

        return removed;
    }

    /// <summary>
    ///     失效指定变体键与值类型对应的缓存条目。
    /// </summary>
    /// <typeparam name="TKey">变体键类型。</typeparam>
    /// <typeparam name="TValue">变体值类型。</typeparam>
    /// <param name="key">变体键。</param>
    /// <returns>成功移除条目时返回 <see langword="true" />。</returns>
    /// <remarks>同时撤销匹配的在途票据。旧调用仍可返回结果但不能回填。若仅存在在途调用，返回 false。</remarks>
    public bool InvalidateVariant<TKey, TValue>(TKey key)
        where TKey : notnull
        where TValue : class
    {
        ArgumentNullException.ThrowIfNull(key);
        var cacheKey = new VariantCacheKey(typeof(TKey), typeof(TValue), key);
        lock (_sync)
        {
            _pending.Remove(cacheKey);
            return _variants.Remove(cacheKey);
        }
    }

    /// <summary>
    ///     清空全部资源与派生变体引用（不直接 Dispose 共享的 Godot ResourceLoader 实例，由引擎引用计数安全回收）。
    /// </summary>
    public void Clear()
    {
        lock (_sync)
        {
            _pending.Clear();
            _pendingAtlasCells.Clear();
            _resources.Clear();
            _variants.Clear();
            _atlasCells.Clear();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Clear();
    }

    private readonly record struct ResourceCacheKey(Type ResourceType, string Path);

    private readonly record struct VariantCacheKey(Type KeyType, Type ValueType, object Key);

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct AtlasCellCacheKey(Type CellType, string Path, int Index, int Columns, int CellWidth, int CellHeight);
}
