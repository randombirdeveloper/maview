using Avalonia.Input;

namespace RemoteDesk.Desktop.Infrastructure;

internal static class AvaloniaKeyMapper
{
    private const string ShiftedDigits = ")!@#$%^&*(";

    public static int ToVirtualKey(Key key)
    {
        if (key is >= Key.A and <= Key.Z)
        {
            return 0x41 + (key - Key.A);
        }

        if (key is >= Key.D0 and <= Key.D9)
        {
            return 0x30 + (key - Key.D0);
        }

        if (key is >= Key.NumPad0 and <= Key.NumPad9)
        {
            return 0x60 + (key - Key.NumPad0);
        }

        return key is >= Key.F1 and <= Key.F12
            ? 0x70 + (key - Key.F1)
            : MapNavigationOrControlKey(key);
    }

    public static bool IsCtrlShortcut(KeyModifiers modifiers) =>
        modifiers.HasFlag(KeyModifiers.Control) && !modifiers.HasFlag(KeyModifiers.Alt);

    public static bool ShouldDeferToTextInput(Key key, KeyModifiers modifiers, string? keySymbol = null)
    {
        if (IsCtrlShortcut(modifiers) ||
            (modifiers.HasFlag(KeyModifiers.Alt) && !modifiers.HasFlag(KeyModifiers.Control)) ||
            modifiers.HasFlag(KeyModifiers.Meta))
        {
            return false;
        }

        if (!string.IsNullOrEmpty(keySymbol) && keySymbol.Length == 1 &&
            keySymbol[0] >= 0x20 && keySymbol[0] != 0x7F)
        {
            return true;
        }

        return IsPrintableKey(key);
    }

    public static bool IsPrintableKey(Key key) =>
        key is (>= Key.A and <= Key.Z) or
        (>= Key.D0 and <= Key.D9) or
        (>= Key.NumPad0 and <= Key.NumPad9) or
        Key.Multiply or Key.Add or Key.Subtract or Key.Decimal or Key.Divide or
        Key.Space or
        Key.OemSemicolon or Key.OemPlus or Key.OemComma or Key.OemMinus or
        Key.OemPeriod or Key.OemQuestion or Key.OemTilde or Key.OemOpenBrackets or
        Key.OemPipe or Key.OemCloseBrackets or Key.OemQuotes or Key.Oem8 or Key.OemBackslash;

    public static int ResolveCharacterCode(Key key, KeyModifiers modifiers, string? keySymbol = null)
    {
        if (IsCtrlShortcut(modifiers) ||
            (modifiers.HasFlag(KeyModifiers.Alt) && !modifiers.HasFlag(KeyModifiers.Control)))
        {
            return 0;
        }

        if (!string.IsNullOrEmpty(keySymbol) && keySymbol.Length == 1 &&
            keySymbol[0] >= 0x20 && keySymbol[0] != 0x7F)
        {
            return keySymbol[0];
        }

        return MapFallbackCharacter(key, modifiers.HasFlag(KeyModifiers.Shift));
    }

    private static int MapFallbackCharacter(Key key, bool shifted)
    {
        if (key is >= Key.A and <= Key.Z)
        {
            return (shifted ? 'A' : 'a') + (key - Key.A);
        }

        if (key is >= Key.D0 and <= Key.D9)
        {
            return shifted ? ShiftedDigits[key - Key.D0] : '0' + (key - Key.D0);
        }

        if (key is >= Key.NumPad0 and <= Key.NumPad9)
        {
            return '0' + (key - Key.NumPad0);
        }

        return key == Key.Space ? ' ' : MapOemCharacter(key, shifted);
    }

    private static int MapOemCharacter(Key key, bool shifted) =>
        key switch
        {
            Key.OemSemicolon => shifted ? ':' : ';',
            Key.OemPlus => shifted ? '+' : '=',
            Key.OemComma => shifted ? '<' : ',',
            Key.OemMinus => shifted ? '_' : '-',
            Key.OemPeriod => shifted ? '>' : '.',
            Key.OemQuestion => shifted ? '?' : '/',
            Key.OemTilde => shifted ? '~' : '`',
            Key.OemOpenBrackets => shifted ? '{' : '[',
            Key.OemPipe => shifted ? '|' : '\\',
            Key.OemCloseBrackets => shifted ? '}' : ']',
            Key.OemQuotes => shifted ? '"' : '\'',
            _ => 0
        };

    private static int MapNavigationOrControlKey(Key key) =>
        key switch
        {
            Key.Back => 0x08,
            Key.Tab => 0x09,
            Key.Return => 0x0D,
            Key.Escape => 0x1B,
            Key.Space => 0x20,
            Key.PageUp => 0x21,
            Key.PageDown => 0x22,
            Key.End => 0x23,
            Key.Home => 0x24,
            _ => MapArrowOrEditKey(key)
        };

    private static int MapArrowOrEditKey(Key key) =>
        key switch
        {
            Key.Left => 0x25,
            Key.Up => 0x26,
            Key.Right => 0x27,
            Key.Down => 0x28,
            Key.Insert => 0x2D,
            Key.Delete => 0x2E,
            Key.Multiply => 0x6A,
            Key.Add => 0x6B,
            Key.Subtract => 0x6D,
            Key.Decimal => 0x6E,
            Key.Divide => 0x6F,
            _ => MapOemOrModifierKey(key)
        };

    private static int MapOemOrModifierKey(Key key) =>
        key switch
        {
            Key.OemSemicolon => 0xBA,
            Key.OemPlus => 0xBB,
            Key.OemComma => 0xBC,
            Key.OemMinus => 0xBD,
            Key.OemPeriod => 0xBE,
            Key.OemQuestion => 0xBF,
            Key.OemTilde => 0xC0,
            Key.OemOpenBrackets => 0xDB,
            Key.OemPipe => 0xDC,
            Key.OemCloseBrackets => 0xDD,
            Key.OemQuotes => 0xDE,
            Key.OemBackslash => 0xE2,
            Key.LeftShift or Key.RightShift => 0x10,
            Key.LeftCtrl or Key.RightCtrl => 0x11,
            Key.LeftAlt or Key.RightAlt => 0x12,
            Key.CapsLock => 0x14,
            _ => (int)key
        };
}
