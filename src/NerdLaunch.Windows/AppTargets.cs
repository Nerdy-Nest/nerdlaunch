using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using NerdLaunch.Windows.Interop;
using static NerdLaunch.Windows.Interop.Ole32;

namespace NerdLaunch.Windows;

/// <summary>
/// Works out which program an App target runs, so "switch to it" can look for
/// its window.
/// </summary>
public static unsafe class AppTargets
{
    private const string AppsFolderPrefix = @"shell:AppsFolder\";

    private static readonly StrategyBasedComWrappers s_comWrappers = new();

    /// <summary>
    /// The full path of the .exe a target runs, or null if it can't be known
    /// (a Store app, or a shortcut to something that isn't a program).
    /// Handles an .exe path, an .lnk shortcut, and Start menu entries such as
    /// "shell:AppsFolder\{6D809377-...}\Notepad++\notepad++.exe" that name a
    /// program inside a known folder.
    /// </summary>
    public static string? ResolveExecutable(string target)
    {
        ArgumentNullException.ThrowIfNull(target);

        var path = target.Trim();
        if (path.StartsWith(AppsFolderPrefix, StringComparison.OrdinalIgnoreCase))
        {
            path = ExpandKnownFolder(path[AppsFolderPrefix.Length..]);
            if (path is null)
            {
                return null;
            }
        }

        if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            path = ReadShortcutTarget(path);
        }

        return path is not null && path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? path : null;
    }

    /// <summary>
    /// "{GUID}\rest" with the GUID of a known folder becomes "C:\that\folder\rest".
    /// Returns null for anything else (a Store app ID).
    /// </summary>
    private static string? ExpandKnownFolder(string id)
    {
        var close = id.IndexOf('}', StringComparison.Ordinal);
        if (!id.StartsWith('{') || close < 0 || !Guid.TryParse(id[..(close + 1)], out var folderId))
        {
            return null;
        }

        char* folderPath = null;
        try
        {
            if (Shell32.SHGetKnownFolderPath(&folderId, 0, 0, &folderPath) != 0)
            {
                return null;
            }

            return new string(folderPath) + id[(close + 1)..];
        }
        finally
        {
            CoTaskMemFree(folderPath);
        }
    }

    /// <summary>
    /// The path an .lnk shortcut points to, or null if it can't be read.
    /// </summary>
    private static string? ReadShortcutTarget(string shortcutPath)
    {
        var clsid = CLSID_ShellLink;
        var iid = typeof(IShellLinkW).GUID;
        nint instance;
        if (CoCreateInstance(&clsid, 0, CLSCTX_INPROC_SERVER, &iid, &instance) != 0)
        {
            return null;
        }

        var link = (IShellLinkW)s_comWrappers.GetOrCreateObjectForComInstance(instance, CreateObjectFlags.UniqueInstance);
        Marshal.Release(instance);
        try
        {
            ((IPersistFile)link).Load(shortcutPath, 0 /* STGM_READ */);

            var buffer = stackalloc char[1024];
            link.GetPath(buffer, 1024, 0, 0);
            var target = new string(buffer);
            return target.Length > 0 ? target : null;
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            ((ComObject)(object)link).FinalRelease();
        }
    }
}
