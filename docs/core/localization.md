---
title: "Localize game text"
description: "Load JSON tables by language and refresh views on language change."
---

# Localize game text {#overview}

## Prepare text tables {#tables}

Point `LocalizationConfig.LocalizationPath` at a filesystem directory accessible to the host. Use a subdirectory per language and a JSON file per table. The file name gives the table its name. For example, `localization/eng/menu.json`:

```json
{ "play": "Play", "settings": "Settings" }
```

Initialize `LocalizationManager` on startup and call `GetText("menu", "play")` for a string. Configure the default and fallback languages and supply complete fallback tables. Use `TryGetText` for optional entries.

## Switch languages {#switch}

Call `SetLanguage` to switch languages. Keep the callback you register for language changes so the view can call `UnsubscribeFromLanguageChange` when it closes. Use `GetString` for dynamic text and register formatters as needed.

## Deferred structured messages {#structured-messages}

Use `LocalizedMessage` and `LocalizedMessageArg` from `GFramework.Core.Abstractions.Localization` when pure domain logic or multiplayer protocols must carry translatable messages without binding to a specific language or engine. Messages hold an immutable key and ordered primitive or nested message arguments, support `LocalizedMessage.Join` for template-based composition, and are resolved at the display boundary using `LocalizedMessageArg.ToFormatValue`.
