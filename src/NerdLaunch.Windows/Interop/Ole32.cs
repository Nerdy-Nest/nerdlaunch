using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace NerdLaunch.Windows.Interop;

public static unsafe partial class Ole32
{
    public const uint COINIT_APARTMENTTHREADED = 0x2;
    public const uint COINIT_DISABLE_OLE1DDE = 0x4;

    public const uint CLSCTX_INPROC_SERVER = 0x1;

    public static readonly Guid CLSID_ShellLink = new("00021401-0000-0000-C000-000000000046");

    [LibraryImport("ole32.dll")]
    public static partial int CoInitializeEx(nint pvReserved, uint dwCoInit);

    [LibraryImport("ole32.dll")]
    public static partial int CoCreateInstance(Guid* rclsid, nint pUnkOuter, uint dwClsContext, Guid* riid, nint* ppv);

    [LibraryImport("ole32.dll")]
    public static partial void CoTaskMemFree(void* pv);
}

/// <summary>
/// The start of IShellLinkW: only GetPath is used, and it is the first method.
/// </summary>
[GeneratedComInterface]
[Guid("000214F9-0000-0000-C000-000000000046")]
public unsafe partial interface IShellLinkW
{
    void GetPath(char* pszFile, int cch, nint pfd, uint fFlags);
}

/// <summary>
/// IPersistFile up to Load, which is all that is used.
/// </summary>
[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
[Guid("0000010B-0000-0000-C000-000000000046")]
public partial interface IPersistFile
{
    void GetClassID(out Guid pClassID);

    [PreserveSig]
    int IsDirty();

    void Load(string pszFileName, uint dwMode);
}
