---
title: "业务规则（Rule）"
description: "以纯 C# 确定性代码表达领域不变量、无状态快照校验与可替换玩法策略，保持零引擎与零 I/O 依赖。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["RunRules", "SettingsRules", "Result", "Result<T>", "Option<T>"]
difficulty: "beginner"
---

# 业务规则（Rule） {#overview}

GFramework 不定义强制的 `IRule` 基接口或规则引擎容器。**业务规则（Rule）** 就是纯粹、确定性的 C# 逻辑，用于守护不变量、校验可移植数据或计算玩法结果，不接触文件系统、场景树、系统时钟或 DI 容器。

保持规则纯粹，意味着存档落盘前、读档恢复时以及纯单元测试里运行的都是完全同一份校验逻辑。

## 选择规则的承载形式 {#rule-patterns}

| 规则形态 | 放置位置 | 示例 | 适用场景 |
| --- | --- | --- | --- |
| **状态耦合的不变量** | 放在拥有状态的[领域模型](./model.md)方法中 | `GameSession.RequireStartAllowed(contentReady, restore)` | 规则直接依赖对象自身的状态迁移 |
| **无状态校验或公式** | 纯静态辅助类 | `RunRules.ValidateSnapshot(save)`、`SettingsRules.Validate(prefs)` | 存档、读档、界面草稿共享的校验或纯数值计算 |
| **可替换策略 / 难度模式** | 小型纯 C# 接口 + 构造注入 | `IScoringPolicy.CalculateScore(...)` | 多难度模式、模组或数值方案复用同一个应用服务 |

## 参考示例：`RunRules` {#example}

`Samples/DodgeTheCreeps.Advanced.Core/Gameplay/RunRules.cs` 在保存或恢复快照前，统一校验坐标有限性、计时器范围、朝向扇区、敌人数量上限（`RunSnapshot.MaxSavedEnemies`）以及带命名空间的竞技场标识（`package:name`）：

<<< ../../../Samples/DodgeTheCreeps.Advanced.Core/Gameplay/RunRules.cs

可以看到 `RunRules` 还把 `ValidateLegacyValues` 与完整的 `ValidateSnapshot` 拆分，使旧版稀疏存档无需伪造缺失字段也能完成校验。同一示例中的 `SettingsRules.Validate(DodgePreferences)` 也在写入文件或应用到 Godot 前校验音量范围（`0..1`）、非负最高分以及受支持的分辨率预设。

## 表达可替换策略 {#policy-example}

当规则需要随难度、玩法模式或模组配置切换时，定义输入明确的精简接口，在组合根中注册当前生效的实现：

```csharp
using System;
using Microsoft.Extensions.DependencyInjection;

public interface IScoringPolicy
{
    int AwardSurvivalPoints(int elapsedSeconds, int activeEnemies);
}

public sealed class StandardScoringPolicy : IScoringPolicy
{
    public int AwardSurvivalPoints(int elapsedSeconds, int activeEnemies)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(activeEnemies);
        return elapsedSeconds;
    }
}

public sealed class HardcoreScoringPolicy : IScoringPolicy
{
    public int AwardSurvivalPoints(int elapsedSeconds, int activeEnemies)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(activeEnemies);
        return elapsedSeconds + (activeEnemies * 2);
    }
}

// 在组合根选择具体策略：
services.AddSingleton<IScoringPolicy, HardcoreScoringPolicy>();
```

## 异常与 `Result<T>` 的边界 {#exceptions-vs-result}

- **抛出异常（`InvalidOperationException` / `ArgumentOutOfRangeException`）**：适用于编程错误、损坏的存档数据或前置不变量被破坏等需要中断当前流程的情况（如 `RunRules.ValidateSnapshot`）。
- **返回 `Result` / `Result<T>`**（见 [Option 与 Result](./functional.md)）：适用于面向玩家的预期拒绝（金币不足、技能冷却中、表单输入不合规），由调用方直接渲染提示而非捕获异常。

## 核心职责与契约 {#contracts}

| 职责 | 契约 | 说明 |
| --- | --- | --- |
| 确定性 | 相同输入永远产生相同输出 | 将时间戳、随机数状态或经过时长作为参数传入，禁止在规则内直接读取 `DateTime.Now` 或 `Random.Shared` |
| 零副作用 | 不写文件、不修改无关服务、不发布事件 | 规则通过后的副作用统一交由[应用服务](./system.md)编排 |
| 单一事实源 | 界面草稿、落盘提交与读档恢复共享同一校验入口 | 避免界面校验和持久化校验口径漂移 |

## 常见陷阱 {#pitfalls}

::: warning 不要在业务规则中直接读取环境时钟或全局随机数
在规则里直接调用 `DateTime.UtcNow` 或 `Random.Shared` 会破坏回放、断点续玩与单元测试的确定性。应通过参数显式传入时间或 RNG 状态。
:::

::: warning 不要把同一份校验分别手写在视图和存储适配器里
如果只靠 UI 滑块把音量限制在 `0..1`，而读档逻辑直接信任磁盘上的任意浮点数，手动修改过的存档就可能传入 `NaN` 或越界值。请把校验收敛在 `SettingsRules`、`RunRules` 这类纯规则类中。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"领域状态（Model）","description":"查看 GameSession 如何在模型内部直接维护状态耦合的不变量。","href":"/core/model","badge":"领域建模"},
  {"title":"应用服务（System）","description":"在提交存储或场景变更前由应用服务统一调用业务规则。","href":"/core/system","badge":"领域建模"},
  {"title":"Option 与 Result","description":"使用 Result 优雅表达可预期的业务校验拒绝。","href":"/core/functional","badge":"函数式"},
  {"title":"单元测试应用逻辑","description":"为纯 C# 规则与策略编写高速、确定性的单元测试。","href":"/tutorials/unit-testing","badge":"测试"}
]' />
