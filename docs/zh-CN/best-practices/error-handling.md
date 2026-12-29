---
title: "处理失败与取消"
description: "区分可预期 Result 失败与意外异常、贯穿传递 CancellationToken 并确保保存与资源操作的原子性。"
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Game"
host: "any-dotnet-or-godot"
key_apis:
  - "Result"
  - "Result<T>"
  - "Option<T>"
  - "CancellationToken"
  - "VersionedDocumentStore<T>"
difficulty: "intermediate"
---

# 处理失败与取消 {#overview}

可靠的游戏会在每个用例边界明确区分失败类型，向玩家提供可恢复的操作提示，避免出现对话框卡死、写了一半的损坏存档或未捕获异常冲垮主循环。

## 失败分类模型 {#taxonomy}

| 失败类别 | 推荐表达方式 | 日志与 UI 处理策略 |
| --- | --- | --- |
| **可预期业务拒绝**（金币不足、关卡未解锁、表单输入非法） | `Result` / `Result<T>` 或具名领域结果记录 | 必要时记为 `Debug`/`Information`；向玩家展示本地化且可操作的提示。 |
| **协作式取消**（关闭对话框、切换场景、应用退出） | 与调用方 `CancellationToken` 匹配的 `OperationCanceledException` | **不要**当作错误上报；清理临时状态并安静退出。 |
| **可恢复的 I/O 或远端失败**（磁盘满、存档损坏、网络超时） | 结构化结果（`DocumentLoadResult<T>`、`Result<T>` 或 `PeerDisconnectReason`） | 以 `Warning`/`Error` 记录完整诊断上下文，并向玩家提供重试、回退备份槽或离线继续选项。 |
| **程序缺陷 / 不变量破坏**（`ArgumentNullException`、非法状态） | 直接抛出异常（在开发与测试期尽早暴露） | 在宿主边界连同操作标识记为 `Error`/`Critical`；切勿静默吞掉。 |

## 使用 `Result<T>` 表达可预期业务结果 {#result-pattern}

通过 `GFramework.Core.Functional.Result<T>` 组合可能失败的领域逻辑，避免用异常驱动常规分支控制：

```csharp
using GFramework.Core.Functional;

public sealed class CraftItemUseCase(IInventoryModel inventory, IRecipeCatalog recipes)
{
    public Result<CraftedItem> TryCraft(string recipeId)
    {
        return recipes.Find(recipeId)
            .ToResult($"Recipe '{recipeId}' does not exist.")
            .Bind(recipe => inventory.HasMaterials(recipe)
                ? Result<Recipe>.Success(recipe)
                : Result<Recipe>.Failure("Insufficient crafting materials."))
            .Map(recipe =>
            {
                inventory.Consume(recipe.Ingredients);
                return inventory.AddItem(recipe.OutputItemId);
            });
    }
}
```

### 反例：吞掉所有异常并把取消误判为失败 {#avoid-swallowing}

```csharp
// DON'T：吞掉 OperationCanceledException 并掩盖真实故障原因
try
{
    await SaveSlotAsync(slot, ct);
}
catch (Exception)
{
    return false;
}
```

### 正例：放行协作式取消并记录结构化错误 {#prefer-cancellation}

```csharp
// DO：原样抛出协作式取消；携带上下文记录意外故障
try
{
    await SaveSlotAsync(slot, ct);
    return Result.Success();
}
catch (OperationCanceledException) when (ct.IsCancellationRequested)
{
    throw;
}
catch (Exception ex)
{
    logger.LogError(ex, "Failed to save slot {SlotId}", slot.Id);
    return Result.Failure(ex);
}
```

## 在异步链路中贯穿 `CancellationToken` {#cancellation}

- 将 `CancellationToken` 传透到每个异步 CQRS 处理器（`IRequestHandler<TRequest, TResponse>`）、存读档操作、配置重载与网络请求中。
- 使用 `CancellationTokenSource.CreateLinkedTokenSource` 将页面/场景级取消令牌与宿主关机令牌关联，确保场景卸载时立即中止在途资源或网络加载。
- 在 Godot 节点与 UI 生命周期类中，凡是恢复后需要访问 Godot API 的 `await` 均不得使用 `ConfigureAwait(false)`（由 `GF_Life_003` 自动检查）。

## 先准备、后提交的原子化原则 {#atomic-commit}

在保存玩家进度、迁移存档版本或热重载配置时：

1. **先校验与暂存**：先完成序列化、版本迁移与校验，再触碰运行中状态或正式存档文件。
2. **成功后再原子切换**：只有准备阶段全部成功才替换当前数据；失败时保持原有有效存档和快照完整可用。
3. **用 `using` 托管资源租约**：通过 `using var lease = await resources.AcquireAsync<T>(key, ct);` 获取资源，保证异常或取消路径自动递减引用计数（由 `GF_Life_001` 强制检查）。

::: warning 切勿留下未保护的 `async void`
在 Godot C# 信号回调中不得不使用 `async void` 时，务必用顶层 `try / catch` 包裹全部方法体，单独处理 `OperationCanceledException` 并通过 `ILogger` 记录所有意外异常，防止未捕获异常中断宿主或破坏界面状态。
:::

## 相关文档 {#related}

- [Option 与 Result](../core/functional.md)
- [数据与版本化存档](../game/data.md)
- [资源租约管理](../core/resource.md)
- [组合可失败的计算](../tutorials/functional-programming.md)
