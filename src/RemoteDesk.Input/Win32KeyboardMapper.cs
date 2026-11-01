using System.Runtime.InteropServices;

namespace RemoteDesk.Input;

internal static class Win32KeyboardMapper
{
    public const uint EmSetSel = 0x00B1;
    public const uint WmCut = 0x0300;
    public const uint WmCopy = 0x0301;
    public const uint WmPaste = 0x0302;
    public const uint WmUndo = 0x0304;

    public static bool TryMapVirtualKeyToChar(int vkCode, out int charCode) =>
        TryMapVirtualKeyToChar(vkCode, shiftPressed: false, out charCode);

    public static bool TryMapVirtualKeyToChar(int vkCode, bool shiftPressed, out int charCode)
    {
        if (vkCode is >= 0x41 and <= 0x5A)
        {
            charCode = shiftPressed ? vkCode : vkCode + 32;
            return true;
        }

        if (vkCode is >= 0x60 and <= 0x69)
        {
            charCode = 0x30 + (vkCode - 0x60);
            return true;
        }

        if (vkCode is >= 0x30 and <= 0x39)
        {
            charCode = shiftPressed ? MapShiftedDigit(vkCode) : vkCode;
            return true;
        }

        if (vkCode is 0x08 or 0x20)
        {
            charCode = vkCode;
            return true;
        }

        charCode = shiftPressed ? MapShiftedPunctuation(vkCode) : MapUnshiftedPunctuation(vkCode);
        return charCode != 0;
    }

    public static int ResolveEventCharCode(InputEvent inputEvent, bool shiftPressed) =>
        inputEvent.CharacterCode > 0
            ? inputEvent.CharacterCode
            : (TryMapVirtualKeyToChar(inputEvent.KeyCode, shiftPressed, out var mapped) ? mapped : 0);

    public static IntPtr BuildKeyMessageLParam(int vkCode, bool isDown, bool suppressCharTranslation = false)
    {
        var scanCode = OperatingSystem.IsWindows() && vkCode > 0
            ? (int)(MapVirtualKeyW((uint)vkCode, 0) & 0xFF)
            : 0;
        var extFlag = vkCode is (>= 0x21 and <= 0x28) or 0x2D or 0x2E ? (1 << 24) : 0;
        var upFlags = !isDown
            ? unchecked((int)0xC0000000)
            : (suppressCharTranslation ? unchecked((int)0x80000000) : 0);
        return new IntPtr(1 | (scanCode << 16) | extFlag | upFlags);
    }

    public static bool TryResolveCtrlCommand(
        int vkCode,
        out (uint Msg, IntPtr WParam, IntPtr LParam) command)
    {
        command = vkCode switch
        {
            0x41 => (EmSetSel, IntPtr.Zero, new IntPtr(-1)),
            0x43 => (WmCopy, IntPtr.Zero, IntPtr.Zero),
            0x56 => (WmPaste, IntPtr.Zero, IntPtr.Zero),
            0x58 => (WmCut, IntPtr.Zero, IntPtr.Zero),
            0x5A => (WmUndo, IntPtr.Zero, IntPtr.Zero),
            _ => (0u, IntPtr.Zero, IntPtr.Zero)
        };
        return command.Msg != 0;
    }

    private static int MapShiftedDigit(int vkCode) =>
        vkCode switch
        {
            0x30 => ')',
            0x31 => '!',
            0x32 => '@',
            0x33 => '#',
            0x34 => '$',
            0x35 => '%',
            0x36 => '^',
            0x37 => '&',
            0x38 => '*',
            0x39 => '(',
            _ => vkCode
        };

    private static int MapUnshiftedPunctuation(int vkCode) =>
        vkCode switch
        {
            0x6A => '*',
            0x6B or 0xBB => '=',
            0x6D or 0xBD => '-',
            0x6E or 0xBE => '.',
            0x6F or 0xBF => '/',
            0xBA => ';',
            0xBC => ',',
            0xC0 => '`',
            _ => MapBracketOrQuotePunctuation(vkCode, shifted: false)
        };

    private static int MapShiftedPunctuation(int vkCode) =>
        vkCode switch
        {
            0x6A => '*',
            0x6B or 0xBB => '+',
            0x6D => '-',
            0xBD => '_',
            0x6E => '.',
            0xBE => '>',
            0x6F => '/',
            0xBF => '?',
            0xBA => ':',
            0xBC => '<',
            0xC0 => '~',
            _ => MapBracketOrQuotePunctuation(vkCode, shifted: true)
        };

    private static int MapBracketOrQuotePunctuation(int vkCode, bool shifted) =>
        vkCode switch
        {
            0xDB => shifted ? '{' : '[',
            0xDC => shifted ? '|' : '\\',
            0xDD => shifted ? '}' : ']',
            0xDE => shifted ? '"' : '\'',
            _ => 0
        };

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint MapVirtualKeyW(uint uCode, uint uMapType);
}
