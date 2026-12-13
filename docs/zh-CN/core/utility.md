---
title: "通用工具"
description: "选择独立的数值、资源和函数式辅助能力。"
---

# 通用工具 {#overview}

把无状态计算写成普通函数。将时钟、存储和加载器作为构造参数传入需要访问资源的服务。

| 用途 | 入口 |
| --- | --- |
| 数量与紧凑格式 | `NumericDisplayFormatter` 与[数值扩展](../core/extensions.md) |
| 确定性固定步长模拟时钟 | `FixedTimestepClock`（`GFramework.Core.Time`） |
| 文本表与动态格式 | [本地化](../core/localization.md) |
| 表达缺席或失败 | [Option 与 Result](../core/functional.md) |
| 复用对象或资源 | [对象池](../core/pool.md) · [资源租约](../core/resource.md) |

## 固定步推进和积压恢复

纯规则项目可直接安装 `GeWuYou.GFramework.Gameplay.Timing`。已引用 Core 的项目继续使用原命名空间，部署时包含同版本 Timing 依赖。

```csharp
using GFramework.Core.Time;

var clock = new FixedTimestepClock(new FixedTimestepOptions
{
    StepSeconds = 0.05,
    MaxStepsPerAdvance = 8,
    MaxDeltaSeconds = 0.25,
    Overflow = FixedTimestepOverflow.ClampBeforeAdvance
});
int steps = clock.Advance(0.15); // 3
var state = clock.CaptureState();
clock.RestoreState(state);
```

输入先限幅，再乘倍率。`DropOverflow` 在追帧达到上限且还剩完整步时丢弃余量，`KeepOneStep` 最多保留一步，`ClampBeforeAdvance` 在循环前限制总余额。
`AdvanceWhile` 回调返回 false 时已执行的步计入总数，剩余时间留在时钟内。暂停期间不新增时间。启用 `DrainOnZeroDelta` 后零时长输入也可消费积压。
`Reset` 只接受不足一步的余量，恢复暂停中的多步积压应使用 `RestoreState` 并保持相同步长。回放升级时先比较边界帧的步数及事件顺序。

## 内嵌规则、事件和网格

`GeWuYou.GFramework.Gameplay.Common` 提供 `EmbeddedRules.ReadBytes` 和 `ReadJson<T>`（传入资源所属程序集和完整逻辑名，需要指纹时对原始字节计算哈希，业务校验可通过 validate 回调执行）、`EventBuffer.Drain`（在会话锁内抽取独立有序事件批次），以及纯托管确定性随机辅助：

- `DeterministicSeed`：使用 SplitMix64 混合整数、无符号整数与 UTF-8 字符串生成跨平台确定性种子。
- `DeterministicRandom`：轻量级 XorShift64* 确定性随机数生成器，支持 `CaptureState()` / `RestoreState(DeterministicRandomState)` 用于存档与回放断点恢复。
- `ShuffleBag<T>`：基于 Fisher-Yates 洗牌的不重复抽签袋，整轮抽完自动重洗且避免相邻两轮首尾连续重复。

`GeWuYou.GFramework.Gameplay.Grid` 的 `GridPoint` 支持曼哈顿距离、切比雪夫距离和欧氏距离平方，`WriteNeighbors` 依次写入右、左、下、上四个坐标。地图边界、障碍物和存档结构由调用方定义。
