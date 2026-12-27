---
title: "Game Text Localization"
description: "Load multi-language tables with LocalizationManager, pluggable ILocalizationTableSource implementations, BCP-47 fallback chains, CLDR pluralization, lock-free immutable snapshot hot-reloads, and deferred structured messages."
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["LocalizationManager", "ILocalizationService", "ITableLocalizationService", "ILocalizationTableSource", "FileLocalizationTableSource", "InMemoryLocalizationTableSource", "JsonLocalizationTableSource", "Bcp47LocaleFallbackChain", "IPluralRuleResolver", "CldrPluralRuleResolver", "LocalizationPluralCategory", "PluralFormatter", "LocaleChangedEventArgs", "LocalizationConfig", "ILocalizationString", "ILocalizationFormatter", "LocalizedMessage", "LocalizedMessageArg"]
difficulty: "beginner"
---

# Game Text Localization {#overview}

Hardcoding `"Low HP"` or `"Press E to Open"` inside UI scripts feels fast at the start of a project—until you ship multiple languages. Regional variants like `zh-Hans-CN` miss a handful of new strings and need to fall back cleanly to `zh-Hans` → `zh` → `en` instead of flashing `[MISSING]`; languages like Russian, Polish, or Arabic need far more than two `singular | plural` forms; and if a player switches languages in Settings—or you hot-reload text tables during development—concurrent UI reads must never observe half-loaded dictionaries or mixed-language frames.

`LocalizationManager` (`GFramework.Core.Localization`) solves all four problems in one place: pluggable **`ILocalizationTableSource`** providers, **`Bcp47LocaleFallbackChain`** resolution, Unicode **`CldrPluralRuleResolver`** and **`PluralFormatter`** pluralization, and **lock-free immutable snapshot swaps** on `SetLocale` and `Reload`. For pure domain rules or multiplayer servers, **`LocalizedMessage`** lets your simulation emit locale-neutral keys and arguments that each client formats in its own language at the presentation boundary.

## When to Use vs When Not to Use {#when-to-use}

- **Use `LocalizationManager` when:**
  - Your game supports runtime language switching, modular tables (`menu.json`, `hud.json`, `items.json`), rich variable formatters, or live hot-reload.
  - You want to inject zero-disk table sources (`InMemoryLocalizationTableSource` or `JsonLocalizationTableSource`) for unit tests, embedded resources, or mod overrides without juggling temp folders.
- **Use `LocalizedMessage` when:**
  - Pure C# combat resolution, headless simulations, or authoritative servers produce translatable combat logs (e.g., `"Alice used Health Potion (x3)"`) without coupling to any single client's locale.
- **Skip early abstraction when:**
  - You are building a single-language 48-hour game jam prototype—prove the gameplay first, then move UI copy into localization tables once multilingual support is on the table.

## Installation {#install}

Install `GeWuYou.GFramework.Core` (`net8.0`, `net9.0`, `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Prepare Text Tables {#tables}

By default, `LocalizationManager(config)` uses `FileLocalizationTableSource` to read `LocalizationConfig.LocalizationPath`: one subdirectory per locale, and one `.json` file per table (the filename without extension is the table name):

```text
localization/
├── en/
│   ├── menu.json
│   └── hud.json
├── zh-Hans/
│   └── menu.json
└── zh-Hans-CN/
    └── menu.json
```

Example `localization/en/menu.json`:

```json
{
  "play": "Play",
  "settings": "Settings",
  "greeting": "Welcome, {player}!",
  "coins": "{count:compact:1} {count:plural:coin|coins}"
}
```

After initialization, choose `GetText` (throws on missing table/key for strict UI checks), `TryGetText` (optional entries), or fluent `GetString` (supports variables and formatters, safely falling back to `"[Table.Key]"` without throwing):

```csharp
using System;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;

public static class LocalizationDemo
{
    public static void Run(string localizationDirectory)
    {
        var config = new LocalizationConfig
        {
            LocalizationPath = localizationDirectory,
            DefaultLanguage = "en",
            FallbackLanguage = "en",
        };

        var manager = new LocalizationManager(config);
        manager.Initialize();

        string playLabel = manager.GetText("menu", "play");

        if (manager.TryGetText("menu", "subtitle", out var subtitle))
        {
            Console.WriteLine(subtitle);
        }

        // Built-in "compact" and "plural" formatters
        string coinBanner = manager.GetString("menu", "coins")
            .WithVariable("count", 12500)
            .Format();

        Console.WriteLine($"{playLabel} — {coinBanner}");

        manager.Destroy();
    }
}
```

## Switch Languages and Formatters {#switch}

Calling `SetLocale(locale)` loads the target locale and its fallback chain on demand, updates `CurrentLocale` and `CurrentCulture`, and raises `LocaleChanged` (`EventHandler<LocaleChangedEventArgs>`) whenever the locale actually changes.

Common legacy shorthands are mapped out of the box—`"eng"` (`en-US`), `"zhs"` (`zh-CN`), `"zht"` (`zh-TW`), `"jpn"` (`ja-JP`), `"kor"` (`ko-KR`), `"fra"` (`fr-FR`), `"deu"` (`de-DE`), `"spa"` (`es-ES`), and `"rus"` (`ru-RU`)—while standard BCP-47 tags such as `"zh-Hans-CN"` or `"en-GB"` pass directly to `CultureInfo`.

Keep the exact handler reference when subscribing so views unsubscribe cleanly on teardown:

```csharp
using System;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;

static void SubscribeLocale(LocalizationManager manager)
{
    void OnLocaleChanged(object? sender, LocaleChangedEventArgs args)
    {
        Console.WriteLine(
            $"Locale switched {args.PreviousLocale} -> {args.CurrentLocale}: {manager.GetText("menu", "play")}");
    }

    manager.LocaleChanged += OnLocaleChanged;
    manager.SetLocale("zh-Hans-CN");
    // Unsubscribe when the view closes:
    manager.LocaleChanged -= OnLocaleChanged;
}
```

`LocalizationManager` registers three built-in `ILocalizationFormatter` implementations for `{variable:formatter:args}` placeholders:

- `if` (`ConditionalFormatter`): conditional text branching.
- `plural` (`PluralFormatter`): two-part singular/plural and full CLDR category selection.
- `compact` (`CompactNumberLocalizationFormatter`): compact numeric display powered by `NumericDisplay` (e.g., `12.5K`).

Register your own game-specific formatters (such as rarity tags or duration formatting) via `RegisterFormatter(name, formatter)`.

## Deferred Structured Messages {#structured-messages}

When pure C# rules, headless simulations, or multiplayer servers need to emit translatable text without committing to a specific client locale, use `LocalizedMessage` and `LocalizedMessageArg` from `GFramework.Core.Abstractions.Localization`:

- `LocalizedMessage` is an immutable `record` holding a `Key` and an ordered `IReadOnlyList<LocalizedMessageArg> Arguments`.
- `LocalizedMessageArg` is a serializable `readonly record struct` supporting plain `Text`, `Integer`, `Number`, `Boolean`, or nested `LocalizedMessage` values.
- `LocalizedMessage.Join(separatorKey, parts)` folds multiple messages using a two-argument separator template key.
- At the presentation boundary, either pass the message straight to `manager.Get(message)` or project arguments recursively with `arg.ToFormatValue(translate)` against the client's `CultureInfo`:

```csharp
using System;
using System.Globalization;
using GFramework.Core.Abstractions.Localization;

// Domain layer produces a locale-neutral structured message:
LocalizedMessage itemName = LocalizedMessage.From("item.potion");
LocalizedMessage logEntry = LocalizedMessage.Of("combat.used_item", "Alice", itemName, 3L);

// Presentation boundary translates and formats recursively for the client's locale:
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

## Custom Table Sources, BCP-47 Fallbacks, CLDR Pluralization & Lock-Free Snapshots {#v4-capabilities}

v4.0 upgrades localization into a pluggable, CLDR-compliant pipeline with lock-free concurrent reads:

```mermaid
flowchart LR
    Src["ILocalizationTableSource (File / InMemory / Json / Custom)"] --> Chain["Bcp47LocaleFallbackChain (zh-Hans-CN -> zh-Hans -> zh -> en)"]
    Chain --> Build["Build complete immutable LocalizationSnapshot under write lock"]
    Build -- "Atomic Volatile.Write swap" --> Snap["Active Snapshot (CurrentLocale + Tables)"]
    Snap -- "Lock-free Volatile.Read" --> Readers["UI / Combat Log / Background Tasks"]
```

### 1. Pluggable Table Sources (`ILocalizationTableSource`)

Beyond the default `FileLocalizationTableSource`, v4.0 ships two disk-free sources and accepts any custom `ILocalizationTableSource` (encrypted archives, remote patches, or Godot packed resources) via `LocalizationManager.FromSource(...)` or the constructor:

- **`InMemoryLocalizationTableSource`**: Thread-safe in-memory dictionary source with fluent `AddTable(...)` and `SetEntry(...)`—ideal for unit tests and runtime overrides.
- **`JsonLocalizationTableSource`**: Registers raw JSON strings via `AddTableJson(locale, tableName, json)` using the source-generated `LocalizationJsonContext`—**100% NativeAOT and trimming compatible**.

```csharp
using System;
using System.Collections.Generic;
using GFramework.Core.Localization;

// In-memory source: ideal for tests and runtime overrides
var memorySource = new InMemoryLocalizationTableSource()
    .AddTable("en", "ui", new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["title"] = "Adventure",
        ["ok"] = "OK",
    })
    .SetEntry("zh-Hans", "ui", "title", "冒险")
    .SetEntry("zh-Hans-CN", "ui", "ok", "确定");

var manager = LocalizationManager.FromSource(
    memorySource,
    new LocalizationConfig { DefaultLanguage = "en", FallbackLanguage = "en" });
manager.Initialize();
manager.SetLocale("zh-Hans-CN");

// "title" falls back through BCP-47 to zh-Hans; "ok" resolves from zh-Hans-CN
Console.WriteLine($"{manager.GetText("ui", "title")} / {manager.GetText("ui", "ok")}");

// Raw JSON string source (zero reflection, NativeAOT-safe)
var jsonSource = new JsonLocalizationTableSource()
    .AddTableJson("en", "hud", """{"hp":"HP {0}","gold":"{count:plural:zero=No gold|one=1 coin|other={count} coins}"}""");
```

### 2. BCP-47 Locale Fallback Chains (`Bcp47LocaleFallbackChain`)

When loading regional tags like `zh-Hans-CN` or `pt-BR`, `LocalizationManager` calls `Bcp47LocaleFallbackChain.Build(locale, config.FallbackLanguage)` to expand the parent chain automatically:

- `zh-Hans-CN` → `zh-Hans` → `zh` → `FallbackLanguage` (skipping standalone extension subtags like `-u-`, `-t-`, `-x-`, while also supporting underscore inputs like `zh_Hans_CN`).
- Each level links via `LocalizationTable.Fallback`, so both individual missing keys and entire missing regional tables fall back cleanly.

### 3. CLDR Plural Rules (`CldrPluralRuleResolver` and `PluralFormatter`)

`LocalizationManager` defaults to the stateless, zero-reflection `CldrPluralRuleResolver.Default` to resolve all six Unicode CLDR cardinal categories (`LocalizationPluralCategory`: `Zero`, `One`, `Two`, `Few`, `Many`, `Other`) for integers and decimals in `CurrentCulture`. Use it in any of three ways:

1. **Convention suffix keys**: `manager.GetPlural("bag.apples", count, count)` resolves `bag.apples.{category}` → `bag.apples.other` → `bag.apples`.
2. **Explicit category map**: `manager.GetPlural(categoryKeyMap, count, count)` accepts `IReadOnlyDictionary<LocalizationPluralCategory, string>` and falls back to `LocalizationPluralCategory.Other`.
3. **Inline template pluralization (`PluralFormatter`)**: Supports both legacy two-part syntax `{count:plural:coin|coins}` and CLDR category syntax `{count:plural:zero=none|one=1 item|few=a few items|many=many items|other=items}`.

### 4. Lock-Free Immutable Snapshot Swaps (`SetLocale` / `Reload`)

`LocalizationManager` packages the active locale, `CurrentCulture`, `AvailableLocales`, and linked tables into an immutable snapshot:

- **Serialized build-then-swap writes**: `Initialize()`, `SetLocale(...)`, and `Reload()` assemble the complete new snapshot under an internal write lock and publish it atomically via `Volatile.Write`.
- **Completely lock-free reads**: `Get*`, `TryGet*`, `CurrentLocale`, and `CurrentCulture` read the active snapshot via `Volatile.Read`—even during live `Reload()` hot-reloads, concurrent UI or background readers never see partially loaded or torn locale data.

## Key API and Contracts {#api-reference}

| API | Namespace | Responsibility | Threading & Ownership Contract |
| --- | --- | --- | --- |
| `LocalizationManager` | `GFramework.Core.Localization` | Implements `ITableLocalizationService`, `ILocalizationService`, and `ILifecycle` | Lock-free concurrent reads; `Initialize`, `SetLocale`, `Reload`, and `Destroy` serialize writes and swap snapshots atomically |
| `ILocalizationTableSource` / `File~` / `InMemory~` / `Json~` | `GFramework.Core.Abstractions.Localization` / `GFramework.Core.Localization` | Filesystem, in-memory, raw JSON string, and custom table sources | `JsonLocalizationTableSource` uses source-generated `LocalizationJsonContext` (AOT-safe) |
| `Bcp47LocaleFallbackChain` | `GFramework.Core.Localization` | Expands BCP-47 parent fallback chains and appends `FallbackLanguage` | Stateless and thread-safe |
| `IPluralRuleResolver` / `CldrPluralRuleResolver` / `LocalizationPluralCategory` | `GFramework.Core.Abstractions.Localization` / `GFramework.Core.Localization` | Resolves the 6 CLDR cardinal categories (`Zero`/`One`/`Two`/`Few`/`Many`/`Other`) | Stateless, thread-safe, zero reflection |
| `PluralFormatter` | `GFramework.Core.Localization.Formatters` | Template `{count:plural:...}` formatter supporting two-part and CLDR syntax | Thread-safe; registered by default as `"plural"` |
| `GetText` / `TryGetText` / `GetString` / `GetPlural` | `GFramework.Core.Abstractions.Localization` / `GFramework.Core.Localization` | Strict lookup, try-lookup, fluent variable formatting, and CLDR plural selection | `GetText` throws on missing table/key; `GetString` falls back to `"[Table.Key]"` |
| `SetLocale(locale)` / `Reload()` / `LocaleChanged` | `GFramework.Core.Abstractions.Localization` / `GFramework.Core.Localization` | Switches locale, hot-reloads tables, and raises `LocaleChangedEventArgs` | Subscriber exceptions are isolated; detach with `-=` using the same delegate reference |
| `LocalizedMessage` / `LocalizedMessageArg` | `GFramework.Core.Abstractions.Localization` | Engine-agnostic deferred structured message and typed argument union | Immutable record/struct types, thread-safe with structural equality |

## Common Pitfalls {#pitfalls}

::: warning Forgetting to detach `LocaleChanged` leaks entire UI views
`LocaleChanged` is a standard C# event. Store your `EventHandler<LocaleChangedEventArgs>` method or delegate reference and detach it via `manager.LocaleChanged -= handler` when closing a panel or inside Godot's `_ExitTree()`. Never subscribe an anonymous inline lambda you cannot remove.
:::

::: warning Don't pass virtual engine paths like `"res://localization"` straight to `FileLocalizationTableSource`
`LocalizationConfig.LocalizationPath` defaults to `"res://localization"`, yet Core's `FileLocalizationTableSource` reads via `System.IO.Directory` and `System.IO.File`. In exported Godot `.pck` builds, resolve a real host path first or feed packed files through `JsonLocalizationTableSource` / a custom `ILocalizationTableSource`.
:::

::: warning Path traversal validation rejects malformed locale codes
`SetLocale` and file-backed table loading reject blank strings, rooted paths, or locale codes containing `..`, `/`, or `\` with `ArgumentException` so tampered config files can never escape the localization directory.
:::

## Next Steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Core Utilities","description":"Explore NumericDisplayFormatter, which powers the built-in compact localization formatter.","href":"/core/utility.html","badge":"Utilities"},
  {"title":"Application Configuration","description":"Load and validate startup settings such as default locale in your composition root.","href":"/core/configuration.html","badge":"Config"},
  {"title":"Player Settings","description":"Persist the chosen player language in a unified settings store.","href":"/game/setting.html","badge":"Game Layer"},
  {"title":"Host Environment","description":"Resolve host-specific paths and runtime environments cleanly.","href":"/core/environment.html","badge":"Environment"}
]' />
