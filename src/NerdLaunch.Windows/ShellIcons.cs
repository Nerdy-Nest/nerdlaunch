using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using NerdLaunch.Windows.Interop;
using static NerdLaunch.Windows.Interop.Gdi32;
using static NerdLaunch.Windows.Interop.ShellItems;

namespace NerdLaunch.Windows;

/// <summary>
/// An icon as 32-bit premultiplied BGRA pixels, top row first.
/// </summary>
public sealed record IconPixels(int Width, int Height, byte[] Bgra);

/// <summary>
/// Gets the icon Explorer shows for a file, folder, program or Start menu app.
/// </summary>
public static unsafe class ShellIcons
{
    private static readonly StrategyBasedComWrappers s_comWrappers = new();

    /// <summary>
    /// The icon for <paramref name="parsingName"/> (a path, or
    /// "shell:AppsFolder\..."), <paramref name="size"/> pixels square.
    /// Returns null if there is no such item.
    /// </summary>
    public static IconPixels? Get(string parsingName, int size)
    {
        ArgumentNullException.ThrowIfNull(parsingName);

        var iid = IID_IShellItemImageFactory;
        nint instance;
        if (SHCreateItemFromParsingName(parsingName, 0, &iid, &instance) != 0)
        {
            return null;
        }

        var factory = (IShellItemImageFactory)s_comWrappers.GetOrCreateObjectForComInstance(instance, CreateObjectFlags.UniqueInstance);
        Marshal.Release(instance);

        nint bitmap = 0;
        try
        {
            factory.GetImage(new SIZE { cx = size, cy = size }, SIIGBF_RESIZETOFIT | SIIGBF_ICONONLY, &bitmap);
            return ReadPixels(bitmap);
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            if (bitmap != 0)
            {
                DeleteObject(bitmap);
            }

            ((ComObject)(object)factory).FinalRelease();
        }
    }

    private static IconPixels? ReadPixels(nint bitmap)
    {
        BITMAP info;
        if (GetObjectW(bitmap, sizeof(BITMAP), &info) == 0)
        {
            return null;
        }

        var header = new BITMAPINFOHEADER
        {
            biSize = (uint)sizeof(BITMAPINFOHEADER),
            biWidth = info.bmWidth,
            biHeight = -info.bmHeight, // negative: top row first
            biPlanes = 1,
            biBitCount = 32,
        };

        var pixels = new byte[info.bmWidth * info.bmHeight * 4];
        var screen = GetDC(0);
        try
        {
            fixed (byte* buffer = pixels)
            {
                if (GetDIBits(screen, bitmap, 0, (uint)info.bmHeight, buffer, &header, DIB_RGB_COLORS) == 0)
                {
                    return null;
                }
            }
        }
        finally
        {
            _ = ReleaseDC(0, screen);
        }

        return new IconPixels(info.bmWidth, info.bmHeight, pixels);
    }
}
