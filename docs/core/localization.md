---
title: "Game Text Localization"
description: "Load per-language JSON text tables with fallback resolution, dynamic variable formatters, language-change subscriptions, and deferred structured messages."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["LocalizationManager", "ILocalizationService", "ITableLocalizationService", "LocaleChangedEventArgs", "LocalizationConfig", "ILocalizationString", "ILocalizationFormatter", "LocalizedMessage", "LocalizedMessageArg"]
difficulty: "beginner"
---

# Game Text Localization {#overview}

`LocalizationManager` loads flat JSON text tables organized by language subdirectories, resolves missing keys or entire missing tables against a configured fallback language, formats dynamic placeholders with pluggable formatters, and notifies views when the active language changes. For engine-neutral domain logic and multiplayer protocols, `GFramework.Core.Abstractions.Localization` also provides `LocalizedMessage` and `LocalizedMessageArg` for deferred translation at the presentation boundary.

## When to Use

- Use `LocalizationManager` (`ITableLocalizationService : ILocalizationService`) in applications and games that load JSON localization tables from a host-accessible directory and switch display languages at runtime.
- Use `LocalizedMessage` and `LocalizedMessageArg` inside pure C# rules, server logic, or combat logs that must emit translatable payloads without depending on a client's active language.

## Setup

Install `GeWuYou.GFramework.Core` (targets `net8.0`, `net9.0`, and `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Prepare Text Tables {#tables}

Point `LocalizationConfig.LocalizationPath` at a filesystem directory accessible to the host (in Godot, resolve `res://` or package paths in the host before initializing `LocalizationManager`). Organize one subdirectory per language code and one `.json` file per table—the filename without extension becomes the table name:

```text
localization/
├── eng/
│   ├── menu.json
│   └── hud.json
└── zhs/
    └── menu.json
```

Example `localization/eng/menu.json`:

```json
{
  "play": "Play",
  "settings": "Settings",
  "greeting": "Welcome, {player}!",
  "coins": "{count:compact:1} {count:plural:coin|coins}"
}
```

Initialize `LocalizationManager` during startup, configure `DefaultLanguage` and `FallbackLanguage`, and supply complete tables for the fallback language. When a target language omits a key—or even omits an entire `.json` table present in the fallback language—`LocalizationManager` automatically delegates missing lookups to the fallback table.

```csharp
using System;
using System.IO;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;

public static class LocalizationDemo
{
    public static void Run(string localizationDirectory)
    {
        var config = new LocalizationConfig
        {
            LocalizationPath = localizationDirectory,
            DefaultLanguage = "eng",
            FallbackLanguage = "eng",
        };

        var manager = new LocalizationManager(config);
        manager.Initialize();

        // Direct lookup (throws LocalizationTableNotFoundException / LocalizationKeyNotFoundException if missing).
        string playLabel = manager.GetText("menu", "play");

        // Safe lookup for optional keys.
        if (manager.TryGetText("menu", "subtitle", out var subtitle))
        {
            Console.WriteLine(subtitle);
        }

        // Dynamic formatting using built-in formatters ("if", "plural", "compact").
        string coinBanner = manager.GetString("menu", "coins")
            .WithVariable("count", 12500)
            .Format();

        Console.WriteLine($"{playLabel} — {coinBanner}");

        manager.Destroy();
    }
}
```

## Switch Languages {#switch}

Call `SetLocale(locale)` to load the target locale (if not already cached), update `CurrentLocale` and `CurrentCulture`, and raise the unified `LocaleChanged` event (`EventHandler<LocaleChangedEventArgs>`).

Built-in language code mappings include `"eng"` (`en-US`), `"zhs"` (`zh-CN`), `"zht"` (`zh-TW`), `"jpn"` (`ja-JP`), `"kor"` (`ko-KR`), `"fra"` (`fr-FR`), `"deu"` (`de-DE`), `"spa"` (`es-ES`), and `"rus"` (`ru-RU`); standard BCP-47 tags such as `"en-GB"` are passed directly to `CultureInfo`.

Keep the exact `EventHandler<LocaleChangedEventArgs>` delegate instance when subscribing so views can unsubscribe cleanly on teardown:

```csharp
void OnLocaleChanged(object? sender, LocaleChangedEventArgs args)
{
    Console.WriteLine($"Locale switched {args.PreviousLocale} -> {args.CurrentLocale}: {manager.GetText("menu", "play")}");
}

manager.LocaleChanged += OnLocaleChanged;
manager.SetLocale("zhs");
// Later, when the view closes:
manager.LocaleChanged -= OnLocaleChanged;
```

`LocalizationManager` registers three built-in `ILocalizationFormatter` implementations for `{variable:formatter:args}` placeholders:

- `if` (`ConditionalFormatter`) — conditional text selection.
- `plural` (`PluralFormatter`) — singular/plural selection.
- `compact` (`CompactNumberLocalizationFormatter`) — compact numeric formatting using `NumericDisplay`.

Register custom formatters with `RegisterFormatter(name, formatter)`.

## Deferred Structured Messages {#structured-messages}

Use `LocalizedMessage` and `LocalizedMessageArg` from `GFramework.Core.Abstractions.Localization` when pure domain logic, headless simulations, or multiplayer protocols must carry translatable messages without binding to a specific language or engine.

- `LocalizedMessage` is an immutable `record` holding a string `Key` and ordered `IReadOnlyList<LocalizedMessageArg> Arguments`.
- `LocalizedMessageArg` is a serializable `readonly record struct` carrying a primitive (`Text`, `Integer`, `Number`, `Boolean`) or a nested `LocalizedMessage`.
- `LocalizedMessage.Join(separatorKey, parts)` left-folds a sequence of messages with a two-argument separator template key.
- At the presentation boundary, project each argument via `arg.ToFormatValue(translate)` and format with the client's `CultureInfo`:

```csharp
using System;
using System.Globalization;
using GFramework.Core.Abstractions.Localization;

// Domain layer produces a language-neutral structured message:
LocalizedMessage itemName = LocalizedMessage.From("item.potion");
LocalizedMessage logEntry = LocalizedMessage.Of("combat.used_item", "Alice", itemName, 3L);

// Presentation boundary resolves the message in the active language:
string Translate(LocalizedMessage message)
{
    string template = message.Key switch
    {
        "item.potion" => "Health Potion",
        "combat.used_item" => "{0} used {1} (x{2})",
        _ => message.Key,
    };

    if (message.Arguments.Count == 0)
    {
        return template;
    }

    var args = new object?[message.Arguments.Count];
    for (var i = 0; i < message.Arguments.Count; i++)
    {
        args[i] = message.Arguments[i].ToFormatValue(Translate);
    }

    return string.Format(CultureInfo.CurrentCulture, template, args);
}

Console.WriteLine(Translate(logEntry)); // "Alice used Health Potion (x3)"
```

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `LocalizationManager(LocalizationConfig? config = null)` | `GFramework.Core.Localization` | Implements `ITableLocalizationService` (`ILocalizationService`) and `ILifecycle`; scans language directories and caches `ILocalizationTable` instances. | Not internally locked; initialize and switch languages on the UI/host thread. |
| `GetText(table, key)` / `TryGetText(table, key, out text)` | `GFramework.Core.Abstractions.Localization` | Reads raw localized text with automatic fallback resolution. | `GetText` throws `LocalizationTableNotFoundException` or `LocalizationKeyNotFoundException`; `TryGetText` returns `false` on `LocalizationException`. |
| `GetString(table, key)` | `GFramework.Core.Abstractions.Localization` | Returns a fluent `ILocalizationString` (`WithVariable`, `WithVariables`, `Format`, `GetRaw`, `Exists`). | Missing keys return `"[Table.Key]"` from `GetRaw()` / `Format()` instead of throwing. |
| `SetLocale(locale)` / `CurrentLocale` / `LocaleChanged` | `GFramework.Core.Abstractions.Localization` | Switches the active locale, updates `CurrentLocale` and `CurrentCulture`, and broadcasts `LocaleChangedEventArgs`. | Subscribers must unsubscribe (`-=`) with the same handler when views close; callback exceptions are isolated. |
| `LocalizedMessage` / `LocalizedMessageArg` | `GFramework.Core.Abstractions.Localization` | Immutable, engine-neutral structured messages and argument unions for deferred translation. | Thread-safe immutable value/record types with ordinal structural equality. |

## Pitfalls & Best Practices

::: warning Unsubscribe with the Same Event Handler
Store the `EventHandler<LocaleChangedEventArgs>` handler or method group and detach it via `manager.LocaleChanged -= handler` when a view closes so views are not retained in memory.
:::

::: warning Language Code Path Validation
`SetLocale` and table loading reject blank, rooted, or path-traversal locale codes (such as `"../secret"` or codes containing `/` or `\`) with `ArgumentException` to keep file access strictly inside `LocalizationConfig.LocalizationPath`.
:::

::: tip Resolve Engine Virtual Paths Before Initializing
`LocalizationConfig.LocalizationPath` defaults to `"res://localization"`, but Core's `LocalizationManager` reads via `System.IO.Directory` and `System.IO.File`. On engines with virtual filesystems, pass a host-resolved filesystem path or use an engine-aware loader adapter.
:::

## Related Topics

- [Application Configuration](./configuration.md) — Load startup settings cleanly at the composition root.
- [Host Environment](./environment.md) — Resolve filesystem roots cleanly per host.
- [Utilities](./utility.md) — Compact numeric formatting shared with the built-in `compact` formatter.
