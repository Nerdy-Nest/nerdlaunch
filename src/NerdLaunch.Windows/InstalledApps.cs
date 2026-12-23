using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using NerdLaunch.Windows.Interop;
using static NerdLaunch.Windows.Interop.Ole32;
using static NerdLaunch.Windows.Interop.ShellItems;

namespace NerdLaunch.Windows;

/// <summary>
/// An app from the Start menu. <see cref="Target"/> is what an App binding
/// stores: "shell:AppsFolder\&lt;id&gt;", which works for Store and desktop apps alike.
/// </summary>
public sealed record InstalledApp(string Name, string Target);

/// <summary>
/// Lists the apps in the Start menu's "All apps" (the shell's AppsFolder).
/// </summary>
public static unsafe class InstalledApps
{
    public const string AppsFolder = "shell:AppsFolder";

    private static readonly StrategyBasedComWrappers s_comWrappers = new();

    /// <summary>
    /// Every app, sorted by name. Takes a moment; call it off the UI thread.
    /// </summary>
    public static IReadOnlyList<InstalledApp> List()
    {
        var apps = new List<InstalledApp>();

        var folder = CreateItem(AppsFolder);
        if (folder is null)
        {
            return apps;
        }

        try
        {
            var bhid = BHID_EnumItems;
            var iid = IID_IEnumShellItems;
            nint enumInstance;
            folder.BindToHandler(0, &bhid, &iid, &enumInstance);
            var items = (IEnumShellItems)s_comWrappers.GetOrCreateObjectForComInstance(enumInstance, CreateObjectFlags.UniqueInstance);
            Marshal.Release(enumInstance);

            try
            {
                nint itemInstance;
                uint fetched;
                while (items.Next(1, &itemInstance, &fetched) == 0 && fetched == 1)
                {
                    var item = (IShellItem)s_comWrappers.GetOrCreateObjectForComInstance(itemInstance, CreateObjectFlags.UniqueInstance);
                    Marshal.Release(itemInstance);
                    try
                    {
                        var name = GetDisplayName(item, SIGDN_NORMALDISPLAY);
                        var id = GetDisplayName(item, SIGDN_PARENTRELATIVEPARSING);

                        // Skip web links pinned to the Start menu; they aren't apps.
                        if (name.Length > 0 && id.Length > 0 && !id.Contains("://", StringComparison.Ordinal))
                        {
                            apps.Add(new InstalledApp(name, $@"{AppsFolder}\{id}"));
                        }
                    }
                    finally
                    {
                        ((ComObject)(object)item).FinalRelease();
                    }
                }
            }
            finally
            {
                ((ComObject)(object)items).FinalRelease();
            }
        }
        catch (COMException)
        {
            // Return whatever was listed before the error.
        }
        finally
        {
            ((ComObject)(object)folder).FinalRelease();
        }

        apps.Sort((a, b) => StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name));
        return apps;
    }

    /// <summary>
    /// The Start menu name of one app ("Calculator" for
    /// "shell:AppsFolder\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App"),
    /// or null if Windows doesn't know it (it was uninstalled).
    /// </summary>
    public static string? GetName(string target)
    {
        ArgumentNullException.ThrowIfNull(target);

        var item = CreateItem(target.Trim());
        if (item is null)
        {
            return null;
        }

        try
        {
            var name = GetDisplayName(item, SIGDN_NORMALDISPLAY);
            return name.Length > 0 ? name : null;
        }
        finally
        {
            ((ComObject)(object)item).FinalRelease();
        }
    }

    private static IShellItem? CreateItem(string parsingName)
    {
        var iid = IID_IShellItem;
        nint instance;
        if (SHCreateItemFromParsingName(parsingName, 0, &iid, &instance) != 0)
        {
            return null;
        }

        var item = (IShellItem)s_comWrappers.GetOrCreateObjectForComInstance(instance, CreateObjectFlags.UniqueInstance);
        Marshal.Release(instance);
        return item;
    }

    private static string GetDisplayName(IShellItem item, uint kind)
    {
        nint text = 0;
        try
        {
            item.GetDisplayName(kind, &text);
            return Marshal.PtrToStringUni(text) ?? "";
        }
        catch (COMException)
        {
            return "";
        }
        finally
        {
            CoTaskMemFree((void*)text);
        }
    }
}
