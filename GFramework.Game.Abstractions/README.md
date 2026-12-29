# GeWuYou.GFramework.Game.Abstractions

[简体中文](#简体中文) · [English](#english)

## 简体中文

为共享游戏逻辑类库提供引擎无关的存档、存储、设置、输入、音频提示、场景、UI 与模组宿主契约，面向 `netstandard2.1` 且依赖 `GeWuYou.GFramework.Core.Abstractions`。

- **存储与存档**：`DocumentLoadResult<T>`、`DocumentSaveResult`、`IGuardedDocumentSlot<T>`、`ISettingsDataRepository`（全异步 `IStorage` 与 `StorageSnapshot` 位于 `GeWuYou.GFramework.Core.Abstractions`）。
- **设置与输入**：`ISettingsModel`（`IAsyncDisposable`，含 `RequestSaveAsync` / `FlushAsync` / `StopAsync` / `DiscardPending`）、`ISettingsSystem`（含 `ApplyAllAsync` / `ResetAsync<T>`）、`IInputBindingStore`。
- **场景、UI 与音频**：`IUiHost`、`UiRoute`、`UiDialogRoute<TResult>`、`ISceneTransitionCoordinator`、`IAudioCuePlayer`、`IGameMod`。

共享库仅引用本包；应用宿主安装 `GeWuYou.GFramework.Game` 提供默认服务，Godot 宿主使用 `GeWuYou.GFramework.Godot`。

[Game 抽象契约参考](https://gewuyou.github.io/GFramework/zh-CN/abstractions/game-abstractions.html)

## English

Engine-independent `netstandard2.1` contracts for saves, storage, settings, input bindings, audio cues, scenes, UI, and mod hosts, built on `GeWuYou.GFramework.Core.Abstractions`.

- **Storage & saves**: `DocumentLoadResult<T>`, `DocumentSaveResult`, `IGuardedDocumentSlot<T>`, `ISettingsDataRepository` (async-only `IStorage` and `StorageSnapshot` live in `GeWuYou.GFramework.Core.Abstractions`).
- **Settings & input**: `ISettingsModel` (`IAsyncDisposable`, `RequestSaveAsync` / `FlushAsync` / `StopAsync` / `DiscardPending`), `ISettingsSystem` (`ApplyAllAsync` / `ResetAsync<T>`), `IInputBindingStore`.
- **Scenes, UI & audio**: `IUiHost`, `UiRoute`, `UiDialogRoute<TResult>`, `ISceneTransitionCoordinator`, `IAudioCuePlayer`, `IGameMod`.

Reference this package in shared libraries; install `GeWuYou.GFramework.Game` for default services and `GeWuYou.GFramework.Godot` for Godot adapters.

[Game Abstractions Reference](https://gewuyou.github.io/GFramework/abstractions/game-abstractions.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Game.Abstractions
```

## 最小示例 · Minimal Example

```csharp
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.UI;

public sealed class MenuNavigator(IUiService ui)
{
    public static readonly UiRoute MainMenu = new("main_menu");

    public Task<UiOperationResult> OpenMainMenuAsync(CancellationToken ct = default)
        => ui.PushAsync(MainMenu, ct);
}
```
