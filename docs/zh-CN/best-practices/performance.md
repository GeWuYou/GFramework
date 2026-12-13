---
title: "测量游戏性能"
description: "分析帧预算、消除热路径堆分配、池化高频节点并使用 BenchmarkDotNet 验证性能改进。"
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Cqrs.SourceGenerators"
host: "any-dotnet-or-godot"
key_apis:
  - "IObjectPoolSystem<TKey, TValue>"
  - "IResourceManager"
  - "IArchRuntime"
  - "CqrsRegistration.CreateRegistry"
difficulty: "intermediate"
---

# 测量游戏性能 {#overview}

可靠的性能优化遵循闭环流程：构造可复现的负载场景、在目标硬件上记录基线、每次只改变一个变量，并在同一负载下重新对比帧时间、GC 分配量与加载耗时。

## 测量工作流 {#workflow}

1. **准备可复现场景**：固定随机种子、脚本化输入或压测场景，确保多次运行结果可比。
2. **采集三类基线指标**：
   - **Godot Profiler 与 Monitors**：帧时间（p50 / p95 / p99）、物理步耗时、活跃对象/节点数、显存与静态内存峰值。
   - **.NET GC 与分配剖析**：使用 `dotnet-counters`、`dotnet-trace` 或 Rider / Visual Studio 内存剖析定位 Gen0/Gen1/Gen2 停顿。
   - **微基准测试**：使用 BenchmarkDotNet（`[MemoryDiagnoser]`）量化纯 C# 规则、序列化、CQRS 分发与 ECS 循环开销。
3. **单因素验证**：不要把对象池、分配清理和线程模型改动混在一次未分步测量的修改里。

## 热路径零分配实践 {#hot-path}

每帧执行路径（`_Process`、`_PhysicsProcess`、ECS 步进系统与高频 EventBus 订阅者）应以**每帧零字节堆分配**为目标。

### 反例：每帧 LINQ、闭包与重复节点查找 {#avoid-hot-path}

```csharp
// DON'T：每帧分配枚举器/闭包并重复执行字符串 GetNode
public override void _Process(double delta)
{
    var label = GetNode<Label>("%ScoreLabel");
    var activeCount = _enemies.Where(e => e.IsAlive).Count();
    label.Text = $"Enemies: {activeCount}";
}
```

### 正例：缓存节点引用、脏标记与零分配循环 {#prefer-hot-path}

```csharp
// DO：通过 [GetNode] 缓存节点，直接索引遍历，仅在值变化时更新 UI 文本
private int _lastActiveCount = -1;

public override void _Process(double delta)
{
    var activeCount = 0;
    for (var i = 0; i < _enemies.Count; i++)
    {
        if (_enemies[i].IsAlive)
            activeCount++;
    }

    if (activeCount != _lastActiveCount)
    {
        _lastActiveCount = activeCount;
        _scoreLabel.Text = $"Enemies: {activeCount}";
    }
}
```

## GFramework 提供的性能杠杆 {#framework-levers}

| 常见瓶颈现象 | 对应的 GFramework 能力 | 作用机制 |
| --- | --- | --- |
| 弹幕 / 特效 / 列表项高频实例化引发帧尖刺 | [对象池](../core/pool.md)与[复用 Godot 节点](../godot/pool.md) | 复用已初始化实例，避免每帧触发 `PackedScene.Instantiate()` 与 GC。 |
| 启动反射扫描慢或 CQRS 分发开销高 | [CQRS 处理器注册表生成器](../source-generators/cqrs-handler-registry-generator.md) | 生成编译期注册表与强类型 `InvokeRequestHandler` 委托，热路径零反射。 |
| 重复字符串路径查找或退订遗漏导致内存泄漏 | [`[GetNode]`](../source-generators/get-node-generator.md) 与 [`[BindNodeSignal]`](../source-generators/bind-node-signal-generator.md) | 在 `_Ready()` 一次性解析节点引用，并在 `_ExitTree()` 确定性解绑。 |
| 多次场景切换后内存持续攀升 | [资源租约（`IResourceHandle<T>`）](../core/resource.md) | 引用计数归零时及时释放不再被任何场景或页面持有的缓存资源。 |
| 数千实体同时参与每帧模拟 | [Arch ECS 集成](../ecs/arch.md) | 基于连续内存 Archetype Chunk 遍历，减少虚调用与缓存未命中。 |

## 在本仓库运行 BenchmarkDotNet {#benchmarks}

GFramework 内置了 `GFramework.Benchmarks`、`GFramework.Cqrs.Benchmarks` 与 `GFramework.SourceGenerators.Benchmarks` 基准套件，用于防止核心基础设施性能回退：

```bash
# 以 Release 配置运行过滤后的基准并采集分配指标
dotnet run -c Release --project GFramework.Cqrs.Benchmarks -- --filter "*RequestBenchmarks*"
```

::: warning 务必在 `Release` 配置下执行基准测试
`Debug` 配置会关闭 JIT 内联与多项优化，测出的延迟与分配数据会严重失真。BenchmarkDotNet 默认强制要求 `Release` 模式，切勿绕过该约束来做性能决策。
:::

## 相关文档 {#related}

- [对象池](../core/pool.md)
- [复用 Godot 节点](../godot/pool.md)
- [资源租约管理](../core/resource.md)
- [验证移动端表现](./mobile-optimization.md)
