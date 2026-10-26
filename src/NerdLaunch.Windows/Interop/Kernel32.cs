using System.Runtime.InteropServices;

namespace NerdLaunch.Windows.Interop;

public static partial class Kernel32
{
    [LibraryImport("kernel32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    public static partial nint GetModuleHandleW(string? lpModuleName);
}
