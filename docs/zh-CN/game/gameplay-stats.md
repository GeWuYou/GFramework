---
title: "游戏属性求值"
description: "在游戏代码中组合有明确顺序的数值修饰。"
---

# 游戏属性求值

安装可选包 **GeWuYou.GFramework.Gameplay.Stats**。包面向 .NET 8 及以上应用，使用普通 CLR 值，适合无头战斗模拟和原生引擎宿主。

~~~csharp
using GFramework.Gameplay.Stats;

var attack = StatEvaluator.Evaluate(10f,
[
    StatOperation.Add(4f),
    StatOperation.Multiply(1.5f)
]);

// 可选：面向属性检视器与提示面板记录每步求值明细
var trace = StatEvaluator.EvaluateWithTrace(
    10f,
    [StatOperation.Add(4f), StatOperation.Multiply(1.5f)],
    ["武器", "光环"]);
~~~

计算按输入顺序逐项进行，结果为 21。可使用 `StatOperation.Add`、`Multiply`、`Min`、`Max` 静态工厂简化构建；需要展示数值来源明细时调用 `StatEvaluator.EvaluateWithTrace`，不会影响热路径 `Evaluate` 的零堆分配契约。Minimum 可用作上限，Maximum 可用作下限。若多件装备或药剂同类取最强，先对该组求最大值或最小值，再把组结果加入主计算。空序列返回基础值。调用方负责定义有效目标、到期时间及重复施加的含义。

[回合制装备与药剂](../../../Samples/TurnBasedStats/README.md) 提供可编译示例。药剂 schema 和 YAML 分别位于样例的 schemas 与 config/potion 目录，沿用[生成的配置表](config-system.md)。从已有项目接入时，先把当前计算顺序和边界写成回归用例，再映射为有序修饰。
