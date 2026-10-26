using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace NerdLaunch.Windows.Interop;

/// <summary>
/// The parts of the shell item API used for icons and the installed apps list.
/// Each interface declares methods only up to the last one used, in vtable order.
/// </summary>
public static unsafe partial class ShellItems
{
    public const uint SIGDN_NORMALDISPLAY = 0x00000000;
    public const uint SIGDN_PARENTRELATIVEPARSING = 0x80018001;

    // IShellItemImageFactory.GetImage flags
    public const int SIIGBF_RESIZETOFIT = 0x00;
    public const int SIIGBF_ICONONLY = 0x04;

    public static readonly Guid IID_IShellItem = new("43826D1E-E718-42EE-BC55-A1E261C37BFE");
    public static readonly Guid IID_IShellItemImageFactory = new("BCC18B79-BA16-442F-80C4-8A59C30C463B");
    public static readonly Guid IID_IEnumShellItems = new("70629033-E363-4A28-A567-0DB78006E6D7");
    public static readonly Guid BHID_EnumItems = new("94F60519-2850-4924-AA5A-D15E84868039");

    [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int SHCreateItemFromParsingName(string pszPath, nint pbc, Guid* riid, nint* ppv);

    [StructLayout(LayoutKind.Sequential)]
    public struct SIZE
    {
        public int cx;
        public int cy;
    }
}

[GeneratedComInterface]
[Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
public unsafe partial interface IShellItem
{
    void BindToHandler(nint pbc, Guid* bhid, Guid* riid, nint* ppv);

    void GetParent(nint* ppsi);

    void GetDisplayName(uint sigdnName, nint* ppszName);
}

[GeneratedComInterface]
[Guid("70629033-E363-4A28-A567-0DB78006E6D7")]
public unsafe partial interface IEnumShellItems
{
    /// <summary>Returns 0 (S_OK) while there are items, 1 (S_FALSE) at the end.</summary>
    [PreserveSig]
    int Next(uint celt, nint* rgelt, uint* pceltFetched);
}

[GeneratedComInterface]
[Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B")]
public unsafe partial interface IShellItemImageFactory
{
    void GetImage(ShellItems.SIZE size, int flags, nint* phbm);
}

public static unsafe partial class Gdi32
{
    public const uint DIB_RGB_COLORS = 0;

    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAP
    {
        public int bmType;
        public int bmWidth;
        public int bmHeight;
        public int bmWidthBytes;
        public ushort bmPlanes;
        public ushort bmBitsPixel;
        public nint bmBits;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFOHEADER
    {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
    }

    [LibraryImport("gdi32.dll")]
    public static partial int GetObjectW(nint h, int c, void* pv);

    [LibraryImport("gdi32.dll")]
    public static partial int GetDIBits(nint hdc, nint hbm, uint start, uint cLines, void* lpvBits, BITMAPINFOHEADER* lpbmi, uint usage);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool DeleteObject(nint ho);

    [LibraryImport("user32.dll")]
    public static partial nint GetDC(nint hWnd);

    [LibraryImport("user32.dll")]
    public static partial int ReleaseDC(nint hWnd, nint hDC);
}
