---
name: theming
description: Color scheme and theme system for RemoteDesk. Use when working on colors, theme modes (light, dark, gray, dark gray), primary palettes (red, green, blue, yellow, orange), design tokens, styling, or button and accent colors.
---

# Theming

The application is color-scheme driven. Nothing is single-colored. A theme is the combination of two independent choices:

- Background scheme: how the surfaces and text look.
- Primary palette: the accent color used for buttons, selection, focus, links, and highlights.

Default theme: Dark Gray background scheme with Red primary palette.

## 1. Choices

### Background schemes

| Scheme | Description |
|---|---|
| Light | Bright surfaces, dark text |
| Dark | Full dark, near black surfaces |
| Gray | Mid-tone gray surfaces |
| Dark Gray (default) | Charcoal surfaces, softer than full dark |

### Primary palettes

Red (default), Green, Blue, Yellow, Orange. The palette set is extensible. New palettes are new classes or data files, not edits to existing ones.

Any background scheme can be combined with any palette. Four schemes times five palettes gives twenty valid themes. All twenty must pass contrast tests.

## 2. Design tokens

Views never use raw colors. They reference tokens by name. Tokens are grouped by owner.

Background scheme owns:

| Token | Use |
|---|---|
| `Background` | Window background |
| `Surface` | Cards, panels |
| `SurfaceElevated` | Dialogs, menus |
| `Border` | Dividers, outlines |
| `TextPrimary` | Main text |
| `TextSecondary` | Supporting text |
| `TextDisabled` | Disabled text |

Primary palette owns:

| Token | Use |
|---|---|
| `Primary` | Buttons, active controls |
| `PrimaryHover` | Hover state |
| `PrimaryPressed` | Pressed state |
| `PrimarySubtle` | Selected row tint |
| `OnPrimary` | Text and icons on primary |

Semantic tokens that do not change with the palette: `Success`, `Warning`, `Danger`, `Info`. The active session indicator uses its own token `SessionActiveIndicator`, so it stays recognizable in every theme.

## 3. Architecture

```
RemoteDesk.Theming/
  Abstractions/IThemeService.cs
  Abstractions/IBackgroundScheme.cs
  Abstractions/IPrimaryPalette.cs
  Abstractions/IThemeStore.cs
  Schemes/BackgroundSchemeBase.cs
  Schemes/LightScheme.cs
  Schemes/DarkScheme.cs
  Schemes/GrayScheme.cs
  Schemes/DarkGrayScheme.cs
  Palettes/PrimaryPaletteBase.cs
  Palettes/RedPalette.cs
  Palettes/GreenPalette.cs
  Palettes/BluePalette.cs
  Palettes/YellowPalette.cs
  Palettes/OrangePalette.cs
  Composition/ThemeComposer.cs
  Composition/ThemeDefinition.cs
  Composition/ContrastValidator.cs
  Tokens/ThemeToken.cs
  Tokens/ThemeTokenResourceWriter.cs
  Runtime/ThemeService.cs
  Runtime/ThemeChangedEvent.cs
  Persistence/JsonThemeStore.cs
```

| Class | Responsibility |
|---|---|
| `BackgroundSchemeBase` | Shared token resolution for schemes |
| `PrimaryPaletteBase` | Derives Hover, Pressed, Subtle from the base color |
| `ThemeComposer` | Combines one scheme and one palette into a `ThemeDefinition` |
| `ContrastValidator` | Rejects combinations under WCAG AA (4.5 text, 3.0 large text and icons) |
| `ThemeTokenResourceWriter` | Writes tokens into the Avalonia resource dictionary |
| `ThemeService` | Active theme, switching, change notification |
| `JsonThemeStore` | Persists the user's two choices |

Scheme sketch:
```csharp
namespace RemoteDesk.Theming.Schemes;

internal sealed class DarkGrayScheme : BackgroundSchemeBase
{
    public override SchemeId Id => SchemeId.DarkGray;

    protected override ColorSet Colors => new(
        Background: ThemeColor.FromHex("#1E1F22"),
        Surface: ThemeColor.FromHex("#2A2B2F"),
        SurfaceElevated: ThemeColor.FromHex("#34363B"),
        Border: ThemeColor.FromHex("#44464C"),
        TextPrimary: ThemeColor.FromHex("#ECEDEF"),
        TextSecondary: ThemeColor.FromHex("#A9ACB3"),
        TextDisabled: ThemeColor.FromHex("#6B6E75"));
}
```
Hex literals are allowed only inside `Schemes/` and `Palettes/`. An architecture test scans every other location.

## 4. Usage in views

```xml
<Border Background="{DynamicResource Surface}" BorderBrush="{DynamicResource Border}">
  <Button Classes="primary" Content="{loc:Translate Key=sessions.connect}" />
</Border>
```

Styles are defined once in shared style files keyed by tokens (`Classes="primary"`, `Classes="secondary"`, `Classes="danger"`). Individual views never set colors directly.

`DynamicResource` is required so a theme switch updates the whole UI instantly without restart.

## 5. Theme switching

Settings screen offers two independent pickers:
1. Background: Light, Dark, Gray, Dark Gray.
2. Primary color: Red, Green, Blue, Yellow, Orange.

Flow: user picks, `ThemeService.Apply(scheme, palette)`, `ThemeComposer` builds definition, validator checks contrast, resource writer updates tokens, store persists, `ThemeChangedEvent` is raised once.

All labels in the pickers come from i18n (`theming.scheme.dark_gray`, `theming.palette.red`).

## 6. Extensions and themes

Extensions use the same tokens through `IThemeService` from `Extensions.Abstractions`. They never define their own colors. A new palette can be delivered as an extension that registers an `IPrimaryPalette`, and it disappears when the extension unloads.

## 7. Memory notes

- Brushes are created once per theme apply and reused. Old brushes are released when replaced.
- Theme change handlers use weak subscriptions.
- Only the active scheme and palette objects are resident. Others are created on demand through factories.

## 8. Tests

See `skills/testing/SKILL.md`. Required: token completeness for every scheme and palette, contrast for all twenty combinations, default theme is Dark Gray with Red, single change notification per switch, persistence round trip.

## 9. Review checklist

- [ ] No color literal outside `Schemes/` and `Palettes/`.
- [ ] Views use `DynamicResource` with token names.
- [ ] New palette or scheme added as a new class.
- [ ] Contrast test passes for every combination.
- [ ] Picker labels come from i18n.
