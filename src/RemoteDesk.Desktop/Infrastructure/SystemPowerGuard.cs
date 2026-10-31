using System.Runtime.InteropServices;

namespace RemoteDesk.Desktop.Infrastructure;

internal static class SystemPowerGuard
{
    private const uint EsContinuous = 0x80000000;
    private const uint EsSystemRequired = 0x00000001;
    private const uint EsDisplayRequired = 0x00000002;

    public static bool ApplyExecutionState(bool preventSleep)
    {
        if (!OperatingSystem.IsWindows())
        {
            return preventSleep;
        }

        var flags = preventSleep
            ? EsContinuous | EsSystemRequired | EsDisplayRequired
            : EsContinuous;
        return SetThreadExecutionState(flags) != 0 && preventSleep;
    }

    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint SetThreadExecutionState(uint esFlags);
}
