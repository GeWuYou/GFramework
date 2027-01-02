---
title: "独立玩法规则包总览"
description: "在纯 C# 领域工程、权威服务端或无头战斗模拟中独立引入 Common、Stats、Timing 与 Grid 玩法规则包，零引擎与容器依赖。"
packages: ["GeWuYou.GFramework.Gameplay.Common", "GeWuYou.GFramework.Gameplay.Stats", "GeWuYou.GFramework.Gameplay.Timing", "GeWuYou.GFramework.Gameplay.Grid"]
host: ".NET 10"
key_apis: ["GameplayTag", "GameplayTagSet", "GameplayTagQuery", "GameplayTagQueryBuilder", "DeterministicSeed", "DeterministicRandom", "WeightedDraftSampler", "ShuffleBag<T>", "EventBuffer", "EmbeddedRules", "FrameBudgetOptions", "BoundedExpressionEvaluator", "SlashCommandRegistry", "StatContainer", "StatEvaluator", "StatOperation", "StatModifierHandle", "StatContainerSnapshot", "FixedTimestepClock", "FixedTimestepOptions", "InputBuffer", "InputBuffer<TAction>", "CoyoteTime", "CooldownSet<TKey>", "TimedEffectTracker<TKey>", "TimedEffectSlot<TKey, TMetadata>", "TimedEffectStepper", "ActionClock<TActorId>", "GridPoint", "GridFootprint", "CircleSpanCache", "BoundedSpatialGrid<TItem>", "UniformSpatialHashGrid<TItem>", "SparseRowGrid<T>", "GridLineOfSight", "GridVisibilityMask", "FlatAStarWorkspace", "FlowFieldWorkspace"]
difficulty: "beginner"
---

# 独立玩法规则包总览 {#overview}

做玩法原型或核心战斗逻辑时，最让人头疼的往往不是算法有多难，而是这些基础构件总被死死绑在引擎节点里：动作游戏的输入缓冲与土狼时间写死在 `CharacterBody2D` 里，导致没法写纯 C# 单测；RPG 的属性叠乘和状态标签散落在十几个脚本里，加一个“免疫灼烧”就要改五个 `if`；战棋或弹幕游戏的空间哈希、视野迷雾和随机种子一换平台结果就漂移，回放完全对不上。

`GFramework.Gameplay.*` 四个独立规则包把这些高频玩法基建抽成了**零引擎、零 DI 容器、零序列化框架依赖**的纯 `.NET 10` 类库，且全面兼容 NativeAOT。你可以把它们直接放进核心领域库、权威联机服务端、单元测试工程，甚至在完全不用 `Architecture` 容器的项目里单独安装使用。

## 何时使用与何时不要用 {#when-to-use}

- **什么时候用**：
  - 你想把战斗数值、技能冷却、手感窗口、随机抽取、网格寻路或视野迷雾放进**纯 C# 领域层**，做到毫秒级单元测试和确定性回放；
  - 你需要一份既能在 Godot 客户端跑预测、又能在独立服务端跑权威模拟的共享规则代码。
- **什么时候不要用**：
  - 如果你的 2D 碰撞查询只有 5 个物体，或者直接交给 Godot 的物理引擎就够了，没必要再手动维护一套 `UniformSpatialHashGrid<TItem>`；
  - 不要把 `DeterministicRandom` 当成安全随机数来生成会话密钥或重连令牌（安全令牌请用[主机席位权威](../networking/authority.md)）。

## 四个独立包全景 {#package-overview}

| NuGet 包 | 公开命名空间 | 核心解决的游戏问题 |
| --- | --- | --- |
| `GeWuYou.GFramework.Gameplay.Common` | `GFramework.Gameplay.Common` | 层级玩法标签（`GameplayTag` / `GameplayTagSet` / `GameplayTagQuery`）、跨平台稳定随机种子与可快照 PRNG（`DeterministicSeed` / `DeterministicRandom` / `ShuffleBag<T>`）、事件排空、内嵌规则、帧预算、有界公式与斜杠命令 |
| `GeWuYou.GFramework.Gameplay.Stats` | `GFramework.Gameplay.Stats` | 有状态分桶属性容器（`StatContainer`）与零堆分配数值求值（`StatEvaluator`），支持按来源批量清理与明细追踪（深入用法见[游戏属性求值](./gameplay-stats.md)） |
| `GeWuYou.GFramework.Gameplay.Timing` | `GFramework.Gameplay.Timing` | 确定性固定步长时钟（`FixedTimestepClock`）、动作手感窗口（`InputBuffer` / `CoyoteTime`）、技能冷却（`CooldownSet<TKey>`）、定时状态效果（`TimedEffectTracker<TKey>`）与回合/ATB 行动条（`ActionClock<TActorId>`） |
| `GeWuYou.GFramework.Gameplay.Grid` | `GFramework.Gameplay.Grid` | 正交坐标与连续几何、零稳态分配空间哈希（`UniformSpatialHashGrid<TItem>`）、三态视野迷雾（`GridVisibilityMask`）、视线/FOV、多目标 A* 与增量流场 |

::: tip 命名空间与包名严格对齐
四个 `GeWuYou.GFramework.Gameplay.*` 独立包的公开命名空间均与包名一致（`GFramework.Gameplay.Common`、`GFramework.Gameplay.Stats`、`GFramework.Gameplay.Timing`、`GFramework.Gameplay.Grid`），且 `GFramework.Core` 不对任何玩法包存在反向依赖。
:::

## 通用玩法工具与层级标签（`GFramework.Gameplay.Common`） {#common}

### 层级玩法标签：`GameplayTag` / `GameplayTagSet` / `GameplayTagQuery` {#gameplay-tags}

当你的角色状态从“眩晕、中毒”膨胀到“控制类减益、元素类持续伤害、免疫所有减益”时，用一堆 `bool` 字段或扁平枚举很快就会失控。层级标签系统用点分路径（如 `Status.Debuff.Burn`）清晰表达从属关系：

- **`GameplayTag`**：不可变值类型，严格区分大小写（ASCII 字母、数字、`_`、`-`），提供零分配的 `IsValid(ReadOnlySpan<char>)` 与 `TryParse`。
- **`GameplayTagSet`**：带**引用计数**的标签容器，精确查找（`HasExactTag`）与层级祖先查找（`HasTag`）均为 `O(1)`。添加 `Status.Debuff.Burn` 后，`HasTag("Status.Debuff")` 自动为 `true`；两个来源分别施加灼烧再移除其一时，只要引用计数未归零，标签依然存在。
- **`GameplayTagQuery` / `GameplayTagQueryBuilder`**：把复杂的技能释放或驱散条件声明成可复用的不可变查询对象，支持 `RequireAll`、`RequireAny`、`BlockAny` 以及嵌套组合。

```csharp
using GFramework.Gameplay.Common;

var alive = GameplayTag.Parse("State.Alive");
var burn = GameplayTag.Parse("Status.Debuff.Burn");
var debuff = GameplayTag.Parse("Status.Debuff");
var immune = GameplayTag.Parse("Status.Immune");

var actorTags = new GameplayTagSet();
actorTags.Add(alive);
actorTags.Add(burn, count: 2); // 两层灼烧来源叠加

// 只有“存活 + 身上有任何 Debuff + 未处于免疫态”才允许被驱散
var canCleanse = GameplayTagQuery.CreateBuilder()
    .RequireAll(alive)
    .RequireAny(debuff)
    .BlockAny(immune)
    .Build();

bool eligible = canCleanse.Matches(actorTags); // true（Burn 匹配祖先标签 Status.Debuff）
```

### 确定性随机与无放回抽取：`DeterministicRandom` 与 `ShuffleBag<T>` {#deterministic-random}

.NET 的 `string.GetHashCode()` 每次重启进程都会随机化，不能拿来做关卡种子；`System.Random` 也不支持把内部状态直接序列化进局内断点存档。

- **`DeterministicSeed`**：基于 `FNV-1a` + `Murmur3`/`SplitMix64` 的稳定种子派生（`FromString`、`FromString64`、`Combine`、`Combine64`），跨重启、跨平台输出完全一致。
- **`DeterministicRandom`**：基于 SplitMix64 的轻量 PRNG，提供零分配 `NextUInt64`、无偏 `NextInt`、`NextSingle`、`NextDouble`、不改父状态的纯子流派生 `Fork(ulong salt)` / `Derive(string salt)`，以及贴合玩法的 `NextRange`、`NextChance`、`Pick`、`Shuffle`、`PickWeightedIndex` 与零分配回调投影 `PickWeightedIndex<TState>`，并可通过 `CaptureState()` / `RestoreState(...)` 无损存入断点存档。
- **`WeightedDraftSampler`**：确定性无放回加权抽样器（`DrawDistinct<T, TState>`），支持可选末槽保底谓词与候选枯竭安全截断；候选数不超过 128 时全栈分配（稳态 0B），大规模池自动回退至 `ArrayPool<int>.Shared`。
- **`DeterministicStateHasher`**：零堆分配的流式 FNV-1a 64 位值类型哈希器（`Add(int/long/ulong/float/double/bool/ReadOnlySpan<char>)`、`Value`），对 `-0.0` 与 `NaN` 浮点执行规范化并对字符串加长度前缀防拼接碰撞，适合回放与状态脱同步校验。
- **`ShuffleBag<T>`**：无放回抽取袋（特别适合随机 BGM、语音台词、Roguelike 遭遇池），支持 `avoidConsecutiveRepeat: true` 防止跨轮连续抽到同一项，同样支持完整状态快照恢复。

```csharp
using System.Collections.Generic;
using GFramework.Gameplay.Common;

// 按子系统确定性派生种子，避免战利品随机消耗影响地图生成
int worldSeed = DeterministicSeed.FromString("expedition-042");
int lootSeed = DeterministicSeed.Combine(worldSeed, "loot", 3);

var rng = new DeterministicRandom(lootSeed);
var savedState = rng.CaptureState();
int firstRoll = rng.NextInt(1, 101);

// 读档或回放时精准还原随机序列
rng.RestoreState(savedState);
int replayRoll = rng.NextInt(1, 101); // 与 firstRoll 完全一致

// 无放回抽取袋：整轮播完再洗牌，且不与上一轮最后一个重复
var voiceLines = new ShuffleBag<string>(
    ["charge_01", "charge_02", "charge_03"],
    seed: (ulong)lootSeed,
    avoidConsecutiveRepeat: true);
string line = voiceLines.Next();

// 在模拟步末一次性排空本帧产生的有序领域事件
var pendingEvents = new List<string> { "enemy_spawned", "wave_cleared" };
string[] drained = EventBuffer.Drain(pendingEvents);
```

### `Gameplay.Common` 中的其他轻量工具 {#common-extras}

- **`EmbeddedRules`**：通过 `ReadBytes` 与零反射 NativeAOT `ReadJson<T>(..., JsonTypeInfo<T>)` 读取程序集内嵌规则资源。
- **`FrameBudgetOptions` / `FrameBudgetGovernor`**：通过 `FrameBudgetOptions.ForRefreshRate(targetFps, ...)` 按 30/60/120/144 Hz 屏幕自动推导帧预算降级与恢复阈值。
- **`ZoomLodEvaluator` / `ZoomLodOptions` / `ZoomLodSnapshot`**：位于 `GFramework.Gameplay.Common.Display`，提供跨分辨率（720p/1080p/1440p/4K）归一化的四档滞回二维缩放 LOD 求值（`Close` / `Medium` / `Far` / `Strategic`），支持 `Auto` / `HighDetail` / `Performance` 偏好偏移、`FrameBudgetGovernor.CurrentTier > 0` 帧率压力联动与 `MaxStrategicHeightRatio`（可选封顶战略概览边界的高度归一化倍率，确保高分屏在相机最小缩放处仍能稳定切入 `Strategic`）；在 Godot 侧可搭配 `GodotUiLayoutMeasure.ResolveEffectiveViewportHeightPx(viewport)` 自动折算拉伸视口、独立 `SubViewport` 与无头哑渲染器高度。
- **`BoundedExpressionEvaluator`**：纯 C#、AOT 兼容且带语法深度与词元数上限的公式求值器，支持自定义数值函数（`BoundedExpressionFunctionResolver`）、字符串字面量参数函数（`BoundedExpressionStringFunctionResolver`）与静态语法预算校验 `TryValidate(expression, out error)`，防止畸形模组公式打爆栈或 CPU。
- **`SlashCommandRegistry`**：斜杠命令解析与自动补全注册表，支持隐藏命令（`IsHidden`）与参数补全（`ArgumentCompleter`）。

## 有状态属性容器与求值（`GFramework.Gameplay.Stats`） {#stats}

当角色同时穿着装备、挂着百分比增益光环、又吃到减速上限和锁定覆写时，手写公式极易把顺序算错，而且卸下装备时很难把多条关联修饰一次性清干净。

**`StatContainer`** 建立在零堆分配的 `StatEvaluator` 之上，把实体级属性管理收敛成一套干净 API：

- **默认分桶求值阶段**：无需手动编号，默认按 `Add (100)` → `PercentAdd (200)` → `Multiply (300)` → `Maximum / Floor (400)` → `Minimum / Ceiling (500)` → `Override (600)` 确定性排序，同桶按插入顺序稳定排列。推荐直接用 `StatOperation.Floor(value)` 表达下限、`StatOperation.Ceiling(value)` 表达上限，避免 `Min`/`Max` 语义反直觉误用。
- **按属性脏标记缓存**：只有改了基础值或增删修饰的属性才会重新求值。
- **句柄与来源双轨清理**：单条修饰可凭 `StatModifierHandle` 移除；整件装备或整个 Buff 可凭 `ClearSource(sourceId)` 跨多条属性一键清空。
- **明细追踪与不可变快照**：给 UI 面板展示伤害公式拆解时调用 `GetValue("Attack", out StatEvaluationTrace trace)`；存档或同步网络状态时调用 `CaptureSnapshot()`。

```csharp
using GFramework.Gameplay.Stats;

var stats = new StatContainer();
stats.SetBaseValue("Attack", 100f);

var swordHandle = stats.AddModifier(
    "Attack",
    StatOperation.Add(20f),
    new StatOperationSource("Iron Sword", SourceId: "gear.sword", Category: "Equipment"));

stats.AddModifier(
    "Attack",
    StatOperation.PercentAdd(0.25f),
    new StatOperationSource("Battle Shout", SourceId: "buff.shout", Category: "Buff"));

// (100 + 20) * (1 + 0.25) = 150，同时输出每一步明细供 UI Tooltip 展示
float finalAttack = stats.GetValue("Attack", out StatEvaluationTrace trace);
StatContainerSnapshot snapshot = stats.CaptureSnapshot();

// 卸下武器或驱散 Buff 时精确清理
stats.RemoveModifier(swordHandle);
stats.ClearSource("buff.shout");
```

完整公式规则与 `Samples/TurnBasedStats` 实战示例见[游戏属性求值](./gameplay-stats.md)。

## 确定性时间、手感窗口与状态计时（`GFramework.Gameplay.Timing`） {#timing}

### 输入缓冲与土狼时间：`InputBuffer` & `CoyoteTime` {#input-buffer-coyote}

动作与平台游戏“手感好不好”，十有八九取决于那 100 毫秒：玩家在落地前早按了 3 帧跳跃键（需要**输入缓冲**记住这次意图），或者刚走出平台边缘晚按了 2 帧（需要**土狼时间**宽容一小段离地窗口）。两项手感基建均提供纯 C# 计时器实现：

- **`InputBuffer` / `InputBuffer<TAction>`**：在可配置窗口期内记住动作请求，支持 `Buffer`、`TryConsume`、`HasBuffered`、`GetRemaining`、`Advance` 与 `Clear`。
- **`CoyoteTime`**：精确管理离地宽容窗口（`MarkGrounded`、`LeaveGround`、`Advance`、`TryConsume`、`Reset`）。在空中重复调用 `LeaveGround()` 不会重置倒计时；消费成功后会立刻锁死窗口直到下次重新 `MarkGrounded()`，彻底杜绝空中二段白嫖跳。

```csharp
using GFramework.Gameplay.Timing;

var inputBuffer = new InputBuffer(defaultDurationSeconds: 0.12);
var coyote = new CoyoteTime(duration: 0.10, initiallyGrounded: true);

// 角色刚踏出悬崖，40ms 后玩家才按下跳跃
coyote.LeaveGround();
coyote.Advance(0.04);
inputBuffer.Buffer("jump");

// 宽容窗口与输入缓冲重叠：干净触发一次跳跃并立即消耗双方窗口
if (coyote.CanTrigger && inputBuffer.TryConsume("jump") && coyote.TryConsume())
{
    // 施加起跳速度
}
```

### 固定步长、冷却、持续效果与行动时钟 {#clocks-and-trackers}

- **`FixedTimestepClock`**：把可变渲染帧间隔切片为固定逻辑步长（如 `1.0 / 60.0`），通过 `MaxStepsPerAdvance` 与 `FixedTimestepOverflow`（`DropOverflow`、`KeepOneStep`、`ClampBeforeAdvance`）防止卡顿后的死亡螺旋，支持确定性单步推进 `StepOnce()`，暴露 `[0, 1]` 的 `InterpolationAlpha`，并支持 `CaptureState()` / `RestoreState(...)`。
- **`CooldownSet<TKey>`**：确定性管理技能或交互冷却（`Start`、`StartOrExtend`、`Reduce`、`Tick` 与快照恢复），稳态 `Tick` 零堆分配。
- **`TimedEffectTracker<TKey>`** / **`TimedEffectTracker<TKey, TMetadata>`**：管理带层数上限、叠加策略（`RefreshDuration`、`ExtendDuration`、`AddStackAndRefresh`、`Replace`、`DecayStacksOnTick` 周期逐层衰减）、动态调层 `TryAdjustStacks`、周期 DoT/HoT 与过期回调、带重入版本守卫的零分配 `ForEachActive<TState>` / `CopyActiveTo(Span<...>)` 与无损快照恢复；面向 `N <= 8` 小规模实体状态列表时，可直接使用无字典值类型 **`TimedEffectSlot<TKey, TMetadata>`** 与 **`TimedEffectStepper`**，稳态 0B 分配且原生安全支持回调期间原地增删改。
- **`ActionClock<TActorId>`**：回合制 / ATB 能量条调度器，按单位速度累积能量至 `ActionThreshold`，内置确定性平局决胜与 `PeekTurnOrder` 行动顺序前瞻。

```csharp
using GFramework.Gameplay.Timing;

var clock = new FixedTimestepClock(new FixedTimestepOptions
{
    StepSeconds = 1.0 / 60.0,
    MaxStepsPerAdvance = 4,
    MaxDeltaSeconds = 0.25,
    Overflow = FixedTimestepOverflow.DropOverflow,
});

var cooldowns = new CooldownSet<string>();
var effects = new TimedEffectTracker<string>();
var turnClock = new ActionClock<string>(actionThreshold: 100.0);

cooldowns.Start("dash", 1.5);
effects.Apply(
    "poison",
    durationSeconds: 6.0,
    policy: TimedEffectStackPolicy.AddStackAndRefresh,
    stacks: 1,
    maxStacks: 5,
    intervalSeconds: 1.0);
turnClock.Register("hero", speed: 12.0);
turnClock.Register("boss", speed: 9.0);

int steps = clock.Advance(deltaSeconds: 0.05, dt =>
{
    cooldowns.Tick(dt);
    effects.Tick(dt);
});
```

## 空间索引、视野迷雾与寻路（`GFramework.Gameplay.Grid`） {#grid}

做战棋、塔防、生存建造或大群割草游戏时，每帧分配一堆列表和坐标对象会让 GC 卡成幻灯片。`GFramework.Gameplay.Grid` 面向热路径设计了一套零稳态分配的网格基建：

- **`GridPoint` / `GridFootprint` / `QuantizedGridCullWindow` / `CircleSpanCache`**：采用 `checked` 算术的正交坐标（`Zero`、`CardinalDirections`、`AllDirections`、`Center`、`+`/`-`、`EuclideanTo`、`NormalizeCardinal`/`NormalizeOctant` 与零分配 `WriteNeighbors`）、多格占地（`IsMultiTile`、`GetOrigin`、`ClosestEdgePoint`、`DistanceBetween`、连续几何重叠分离）、分块对齐带滞回余量的视口裁剪窗口 `QuantizedGridCullWindow`（平滑平移/缩放期间稳定缓存 `GridRect`，避免逐像素重建静态批次）与预计算圆盘行跨度。
- **`BoundedSpatialGrid<TItem>` 与 `UniformSpatialHashGrid<TItem>`**：固定 `[0..Width) × [0..Height)` 边界网格首选零哈希碰撞的 `BoundedSpatialGrid<TItem>`（值类型 `QueryCell` 枚举器 + 零闭包 `QueryRect<TState>`/`QueryRadius<TState>`）；无界连续世界使用 `UniformSpatialHashGrid<TItem>`，提供 `O(1)` 代际清空、单格确定性 FIFO 顺序及零闭包 `Action<TItem, TState>` / `Span<TItem>` 查询。
- **`GridVisibilityMask` + `GridLineOfSight`**：提供 Bresenham / Supercover 视线与八象限对称递归阴影投射视野（含精确浮点半径 `RevealFieldOfView(GridPoint, float, ...)` 与连续圆心 `RevealCircle(float cx, float cy, float radius)`）。`GridVisibilityMask` 用帧代际标记实现 `O(1)` 的 `BeginFrame()`——上一帧的 `Visible` 格无需全图扫描就会自动降级为 `Explored`；需要仅揭示已探索区域而不赋予实时视野（或检测首次探索）时，可直接调用零分配的 `TryMarkVisible`、`MarkExplored`、`RevealExploredRect` 与整数/浮点 `RevealExploredCircle`，同时支持 `CaptureState()` / `RestoreState(GridVisibilityMaskState)` 无损保存探索迷雾。
- **稀疏层与寻路**：`SparseRowGrid<T>` 按行惰性分配稀疏覆盖数据；`FlatAStarWorkspace.TryFindPathToAny` 支持单次搜索到多个候选目标中的最近点；`FlowFieldWorkspace` 暴露只读 `Distances` 切片视图，支持可选 8 向邻域传播与防穿角（默认保持 4 向兼容）、中心差分方向烘焙及加权增量流场松弛。

```csharp
using System.Collections.Generic;
using GFramework.Gameplay.Grid;

// 1) 零稳态分配的均匀空间哈希：每帧清空并按半径查找附近敌人
var spatial = new UniformSpatialHashGrid<int>(cellSize: 64f, bucketCount: 1024, initialCapacity: 256);
var hits = new List<int>(32);

spatial.Clear();
spatial.Insert(item: 101, x: 120f, y: 80f);
spatial.Insert(item: 102, x: 145f, y: 92f);

hits.Clear(); // QueryRadius 不会自动清空调用方列表，便于组合多次查询
int nearbyCount = spatial.QueryRadius(centerX: 130f, centerY: 85f, radius: 40f, results: hits);

// 2) 三态视野迷雾：O(1) 帧切换 + 可持久化快照
var fog = new GridVisibilityMask(width: 32, height: 32);
fog.BeginFrame();
fog.RevealCircle(new GridPoint(8, 8), radius: 5);

GridVisibilityMaskState fogSnapshot = fog.CaptureState();
var restoredFog = new GridVisibilityMask(width: 32, height: 32);
restoredFog.RestoreState(fogSnapshot);
```

## 常见踩坑 {#common-pitfalls}

::: warning 坑 1：拿 `DeterministicRandom` 生成安全密钥或联机重连令牌
`DeterministicRandom` 基于 SplitMix64，为确定性回放而生，**绝非加密安全随机数**。任何安全凭证、会话密钥或联机断线重连令牌都请交给 `RandomNumberGenerator` 或[主机席位权威](../networking/authority.md)。
:::

- **坑 2：忘记在调用 `UniformSpatialHashGrid.QueryRadius` / `QueryRect` 前清空 `results`**
  这两个查询方法刻意**不会**自动调用 `results.Clear()`，方便你把多次查询结果合并进同一个复用列表。每帧单次查询前请自己先 `hits.Clear()`，否则结果会无限叠加。
- **坑 3：跨多线程同时写入同一个玩法容器**
  为了保证热路径零锁零开销，`StatContainer`、`GameplayTagSet`、`FixedTimestepClock`、`CooldownSet<TKey>`、`UniformSpatialHashGrid<TItem>` 均**不带内部锁**，请在单一模拟线程或外层同步边界内驱动它们。
- **坑 4：直接比较 `GameplayTag.Value` 而不区分精确匹配与层级匹配**
  判断实体是否带有某一类状态时请用 `tags.HasTag(GameplayTag.Parse("Status.Debuff"))`（支持祖先匹配）；只有在你确实要判断“精确贴了某一个标签”时才用 `HasExactTag`。

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "游戏属性求值（Stats）", "description": "深入掌握 StatEvaluator、StatContainer 分桶排序、明细追踪与 TurnBasedStats 示例。", "href": "/game/gameplay-stats", "badge": "属性"},
  {"title": "主机席位权威与同步", "description": "了解如何把确定性玩法规则放进权威联机房间，并安全签发重连令牌。", "href": "/networking/authority", "badge": "联机"},
  {"title": "Game 业务与玩法总览", "description": "将独立规则包与配置表、存档、UI 及场景路由组合到一起。", "href": "/game/index", "badge": "Game"}
]' />
