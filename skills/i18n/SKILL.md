---
name: i18n
description: Internationalization system for RemoteDesk with Turkish and English. Use when adding or changing any user-visible text, locale files, language switching, pluralization, date and number formatting, or when adding a new language.
---

# Internationalization (i18n)

Target: a global user base. Shipped languages now: `en` and `tr`. Adding a language must be a data change only: a new folder of locale files, no code edits.

## 1. Forbidden

- `isTurkish ? "merhaba" : "hello"` and every variant (`if (lang == "tr")`, `switch (culture)` with text).
- String literals shown to users in C# or XAML.
- Concatenating translated fragments to build sentences.
- Reading culture codes anywhere except the localization module.
- One giant locale file. Locale files are split per module and kept under 300 lines.

## 2. Locale file layout

```
locales/
  en/
    common.json
    sessions.json
    settings.json
    theming.json
    security.json
    errors.json
  tr/
    common.json
    sessions.json
    settings.json
    theming.json
    security.json
    errors.json
extensions/RemoteDesk.Extension.Chat/locales/
  en/chat.json
  tr/chat.json
```

Each file is a flat namespace of keys. Example `locales/en/sessions.json`:
```json
{
  "sessions.list.title": "Session history",
  "sessions.list.empty": "No sessions yet",
  "sessions.item.incoming": "Incoming from {peer}",
  "sessions.item.outgoing": "Outgoing to {peer}",
  "sessions.item.duration": "{minutes} min",
  "sessions.count": "{count, plural, =0 {No sessions} one {# session} other {# sessions}}"
}
```

Matching `locales/tr/sessions.json`:
```json
{
  "sessions.list.title": "Oturum geçmişi",
  "sessions.list.empty": "Henüz oturum yok",
  "sessions.item.incoming": "{peer} cihazından gelen",
  "sessions.item.outgoing": "{peer} cihazına giden",
  "sessions.item.duration": "{minutes} dk",
  "sessions.count": "{count, plural, =0 {Oturum yok} other {# oturum}}"
}
```

Key rules:
- Format: `module.area.name`, lowercase, dot separated.
- Keys describe meaning, not wording. `sessions.list.empty`, not `no_sessions_yet_text`.
- Placeholders are named (`{peer}`), identical in every language.
- Plurals and selects use ICU MessageFormat.
- Each extension ships its own locale folder. It is registered on load and removed on unload.

## 3. Architecture

```
RemoteDesk.Localization/
  Abstractions/ILocalizer.cs
  Abstractions/ILocaleCatalog.cs
  Abstractions/ILocaleSource.cs
  Abstractions/ILocaleResolver.cs
  Catalog/LocaleCatalog.cs
  Catalog/LocaleBundle.cs
  Sources/JsonFolderLocaleSource.cs
  Sources/EmbeddedLocaleSource.cs
  Resolution/FallbackChain.cs
  Resolution/SystemLocaleDetector.cs
  Formatting/MessageFormatter.cs
  Formatting/CultureFormatter.cs
  Keys/SessionKeys.cs
  Keys/SettingsKeys.cs
  Keys/ThemingKeys.cs
  Runtime/LocalizationService.cs
  Runtime/LocaleChangedEvent.cs
```

| Class | Responsibility |
|---|---|
| `ILocalizer` | `string this[LocaleKey key]` and `Format(key, args)` |
| `ILocaleSource` | Reads locale data for one language from one place |
| `LocaleCatalog` | Holds loaded bundles, supports add and remove per module |
| `FallbackChain` | `tr-TR` then `tr` then `en` |
| `MessageFormatter` | ICU placeholders, plural, select |
| `CultureFormatter` | Dates, numbers, durations, file sizes per culture |
| `LocalizationService` | Current locale, switching, change notification |
| `*Keys` classes | Typed constants so code never contains raw key strings |

Typed keys:
```csharp
namespace RemoteDesk.Localization.Keys;

public static class SessionKeys
{
    public static readonly LocaleKey ListTitle = new("sessions.list.title");
    public static readonly LocaleKey ListEmpty = new("sessions.list.empty");
    public static readonly LocaleKey IncomingTitle = new("sessions.item.incoming");
    public static readonly LocaleKey OutgoingTitle = new("sessions.item.outgoing");
}
```

A source generator can generate `*Keys` classes from the `en` JSON files so keys and files never drift.

## 4. Usage

View models receive `ILocalizer` through constructor injection:
```csharp
internal sealed class SessionListViewModel(ILocalizer localizer) : ViewModelBase
{
    public string Title => localizer[SessionKeys.ListTitle];
}
```

XAML uses a markup extension bound to keys:
```xml
<TextBlock Text="{loc:Translate Key=sessions.list.title}" />
```
The markup extension re-evaluates on `LocaleChangedEvent`, so switching language updates the UI live without restart. The subscription is weak so views do not leak.

## 5. Loading and memory

- Only the active language and the fallback language are in memory.
- Bundles load lazily per module the first time a key from that module is requested.
- Switching language unloads the previous bundle and loads the new one.
- Extension locale bundles are removed from the catalog when the extension unloads.
- Locale data is read with streaming JSON readers and stored in frozen dictionaries (`FrozenDictionary`).

## 6. Language selection

1. User choice saved in settings.
2. Else operating system UI culture.
3. Else `en`.

The settings screen lists languages by scanning available locale folders. Each language folder contains `meta.json` with its code, native name (for example `Türkçe`, `English`), and text direction. The language list is therefore data-driven.

## 7. Formatting

- Dates, times, numbers, durations, and sizes go through `CultureFormatter`. No manual `ToString("dd.MM.yyyy")`.
- Use `CultureInfo` from the active locale, never `CurrentCulture` implicit behavior in logic.
- Sorting of user-visible lists uses the active culture comparer (Turkish dotted and dotless i matters).
- Never compare culture-sensitive strings with `ToLower()`. Use `StringComparison.OrdinalIgnoreCase` for identifiers.
- Layout supports right-to-left through `meta.json` direction, even though no RTL language ships yet.

## 8. Adding a language

1. Copy `locales/en` to `locales/<code>`.
2. Translate values. Keep keys and placeholders.
3. Add `meta.json`.
4. Run localization tests. Parity tests must pass.
5. Update `MEMORY.md` Project State languages.
No code change is allowed in this process. If one is needed, the system has a defect.

## 9. Error and validation messages

Domain and application code throw exceptions that carry a `LocaleKey` and arguments, not text. The presentation layer localizes. Logs stay in English and never go through i18n.

## 10. Review checklist

- [ ] No literal user-facing text in code or XAML.
- [ ] Key exists in both `en` and `tr` with identical placeholders.
- [ ] Typed key class updated.
- [ ] Locale file under 300 lines, split by module.
- [ ] Plurals use ICU, no manual `count == 1` logic.
- [ ] Parity and source-scan tests pass.
