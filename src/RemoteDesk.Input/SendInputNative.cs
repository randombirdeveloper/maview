using System.Runtime.InteropServices;

namespace RemoteDesk.Input;

internal static class SendInputNative
{
    public const uint InputMouse = 0;
    public const uint InputKeyboard = 1;
    public const uint MouseEventF_Move = 0x0001;
    public const uint MouseEventF_LeftDown = 0x0002;
    public const uint MouseEventF_LeftUp = 0x0004;
    public const uint MouseEventF_RightDown = 0x0008;
    public const uint MouseEventF_RightUp = 0x0010;
    public const uint MouseEventF_MiddleDown = 0x0020;
    public const uint MouseEventF_MiddleUp = 0x0040;
    public const uint MouseEventF_Wheel = 0x0800;
    public const uint MouseEventF_VirtualDesk = 0x4000;
    public const uint MouseEventF_Absolute = 0x8000;
    public const uint KeyEventF_ExtendedKey = 0x0001;
    public const uint KeyEventF_KeyUp = 0x0002;
    public const uint KeyEventF_Unicode = 0x0004;
    public const uint KeyEventF_ScanCode = 0x0008;

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeInput
    {
        public uint Type;
        public NativeInputUnion Union;
    }

    [StructLayout(LayoutKind.Explicit)]
    internal struct NativeInputUnion
    {
        [FieldOffset(0)]
        public NativeMouseInput Mouse;

        [FieldOffset(0)]
        public NativeKeybdInput Keyboard;

        [FieldOffset(0)]
        public NativeHardwareInput Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeMouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint DwFlags;
        public uint Time;
        public UIntPtr DwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeKeybdInput
    {
        public ushort WVk;
        public ushort WScan;
        public uint DwFlags;
        public uint Time;
        public UIntPtr DwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeHardwareInput
    {
        public uint UMsg;
        public ushort WParamL;
        public ushort WParamH;
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    internal static extern uint SendInput(uint nInputs, [In] NativeInput[] pInputs, int cbSize);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetCursorPos(int x, int y);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    internal static extern int GetSystemMetrics(int nIndex);

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool LockWorkStation();

    public static bool MoveCursor(int x, int y) =>
        OperatingSystem.IsWindows() && SetCursorPos(x, y);

    public static uint SendMouse(uint flags, uint data = 0)
    {
        if (!OperatingSystem.IsWindows())
        {
            return 0;
        }

        var inputs = new NativeInput[1];
        inputs[0].Type = InputMouse;
        inputs[0].Union.Mouse = new NativeMouseInput { DwFlags = flags, MouseData = data };
        return SendInput(1, inputs, Marshal.SizeOf<NativeInput>());
    }

    public static uint SendKeyboard(ushort vk, ushort scan, uint flags)
    {
        if (!OperatingSystem.IsWindows())
        {
            return 0;
        }

        var inputs = new NativeInput[1];
        inputs[0].Type = InputKeyboard;
        inputs[0].Union.Keyboard = new NativeKeybdInput { WVk = vk, WScan = scan, DwFlags = flags };
        return SendInput(1, inputs, Marshal.SizeOf<NativeInput>());
    }
}
