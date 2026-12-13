---
title: "复用 Godot 节点"
description: "在 Godot 主线程通过 AbstractNodePoolSystem 与 IPoolableNode 借用、重置、预热并归还 PackedScene 节点。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["AbstractNodePoolSystem<TKey, TNode>", "IPoolableNode", "IPoolableObject", "IObjectPoolSystem<TKey, TObject>"]
difficulty: "intermediate"
---

# 复用 Godot 节点 {#overview}

高频创建并销毁 `PackedScene` 对象（如弹幕、粒子、伤害飘字或刷怪节点）容易在战斗帧中引发卡顿。`GFramework.Godot.Pool.AbstractNodePoolSystem<TKey, TNode>` 基于 Core 的引用身份追踪对象池 `AbstractObjectPoolSystem<TKey, TObject>`，让你在 Godot 主线程按键借用、重置并归还 `Node` 实例。

## 建立节点池 {#setup}

1. 在可池化 `Node` 脚本上实现 `IPoolableNode`（`OnAcquire`、`OnRelease`、`OnPoolDestroy` 与 `AsNode`）。
2. 继承 `AbstractNodePoolSystem<TKey, TNode>` 并实现 `LoadScene(TKey key)` 返回对应的 `PackedScene`；基类会在 `Create(key)` 中自动调用 `LoadScene(key).Instantiate<TNode>()`。

```csharp
using System.Collections.Generic;
using GFramework.Godot.Pool;
using Godot;

public partial class ProjectileNode : Area2D, IPoolableNode
{
    public Vector2 Velocity { get; set; }

    public Node AsNode() => this;

    public void OnAcquire()
    {
        Visible = true;
        SetProcess(true);
        SetPhysicsProcess(true);
    }

    public void OnRelease()
    {
        Velocity = Vector2.Zero;
        Visible = false;
        SetProcess(false);
        SetPhysicsProcess(false);
        GetParent()?.RemoveChild(this);
    }

    public void OnPoolDestroy()
    {
        if (GodotObject.IsInstanceValid(this) && !IsQueuedForDeletion())
        {
            QueueFree();
        }
    }
}

public sealed class ProjectilePool(IReadOnlyDictionary<string, PackedScene> scenes)
    : AbstractNodePoolSystem<string, ProjectileNode>
{
    protected override PackedScene LoadScene(string key) => scenes[key];
}
```

如果希望把实例化耗时前置到加载阶段，可在切入关卡前调用 `Prewarm(key, count)` 预热池容量。

## 管理借用 {#ownership}

- **主线程亲和性**：`Acquire(key)`、`Release(key, node)`、`Prewarm(...)`、`Clear()` 及所有节点回调必须在 Godot 主线程执行。
- **按原键精确归还一次**：`AbstractObjectPoolSystem` 按引用身份追踪借出记录。重复归还同一节点、归还未借出的节点或传错键都会抛出 `InvalidOperationException`。
- **归还时彻底复位**：在 `OnRelease()` 中清理速度、计时器、临时信号/事件订阅与碰撞状态，避免旧状态污染下一次借出。
- **安全停机顺序**：停止阶段先停掉生成逻辑，把所有活动节点归还给池，再调用 `Clear()` / `Destroy()`（`Clear` 只会对空闲池内节点触发 `OnPoolDestroy()`，不会自动销毁尚未归还的活动节点）。

::: tip 基于实测决定是否池化
对象池以常驻内存和状态复位复杂度换取更平稳的帧时间。在池化低频对象前，先在 Godot Profiler 中对比实际帧耗时、托管分配与常驻节点数。
:::

## 核心 API 与契约

| 类型 / 成员 | 命名空间 | 线程要求 | 职责 |
| --- | --- | --- | --- |
| `AbstractNodePoolSystem<TKey, TNode>` | `GFramework.Godot.Pool` | Godot 主线程 | 通过 `LoadScene(key)` 实例化 `PackedScene` 并按键管理节点池。 |
| `IPoolableNode` | `GFramework.Godot.Pool` | Godot 主线程 | 继承 `IPoolableObject`（`OnAcquire`、`OnRelease`、`OnPoolDestroy`）并补充 `AsNode()`。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "Core 对象池", "description": "了解 AbstractObjectPoolSystem 的预热、容量上限与统计计数。", "href": "/core/pool", "badge": "Core" },
  { "title": "在 Godot 中运行协程", "description": "结合对象池节点与受控取消的协程流程。", "href": "/godot/coroutine", "badge": "协程" },
  { "title": "制作 Godot 小游戏", "description": "查看 Dodge the Creeps 中的刷怪与清理流程。", "href": "/tutorials/godot-complete-project", "badge": "教程" }
]' />
