using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using NerdLaunch.Core.Config;
using NerdLaunch.Windows;

namespace NerdLaunch.Settings.Services;

/// <summary>
/// The icons Explorer shows for targets, as images for the list.
/// Requested at 64 pixels so they stay sharp up to 200% scaling.
/// </summary>
internal static class IconCache
{
    public const int PixelSize = 64;

    private static readonly Dictionary<string, ImageSource?> s_cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The icon for an action's target, or null to show a glyph instead
    /// (websites, and targets that can't be found).
    /// </summary>
    public static ImageSource? For(LaunchAction action)
    {
        if (action.Type == ActionType.Url || string.IsNullOrWhiteSpace(action.Target))
        {
            return null;
        }

        var target = action.Type == ActionType.Command ? FindProgram(action.Target.Trim()) : action.Target.Trim();
        if (!s_cache.TryGetValue(target, out var image))
        {
            image = ToImage(ShellIcons.Get(target, PixelSize));
            s_cache[target] = image;
        }

        return image;
    }

    /// <summary>
    /// Must be called on the UI thread.
    /// </summary>
    public static ImageSource? ToImage(IconPixels? pixels)
    {
        if (pixels is null)
        {
            return null;
        }

        var bitmap = new WriteableBitmap(pixels.Width, pixels.Height);
        using (var stream = bitmap.PixelBuffer.AsStream())
        {
            stream.Write(pixels.Bgra);
        }

        bitmap.Invalidate();
        return bitmap;
    }

    /// <summary>
    /// "powershell.exe" becomes its full path, found the way Windows would (the PATH folders).
    /// </summary>
    private static string FindProgram(string program)
    {
        if (Path.IsPathRooted(program))
        {
            return program;
        }

        var name = Path.HasExtension(program) ? program : program + ".exe";
        var folders = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries);
        return folders.Select(folder => Path.Combine(folder, name)).FirstOrDefault(File.Exists) ?? program;
    }
}
