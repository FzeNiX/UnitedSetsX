using Microsoft.UI.Dispatching;
using UnitedSets.Tabs;
using System.Runtime.CompilerServices;
using WinWrapper.Taskbar;
using WinWrapper;
using Win32Window = WinWrapper.Windowing.Window;
using UnitedSets.Cells.Data;

namespace UnitedSets.UI.AppWindows;

/// <summary>
/// An empty window that can be used on its own or navigated to within a Frame.
/// </summary>
public sealed partial class MainWindow
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void RemoveDisposedTab()
    {
        // the collections belong to the UI thread
        DispatcherQueue.TryEnqueue(() =>
        {
            if (IsClosed) return;
            try
            {
                var removed = false;
                foreach (var tab in Tabs.CacheEnumerable())
                    if (tab.IsDisposed)
                        removed |= Tabs.Remove(tab);
                if (removed)
                    // Same as TabBase.DoRemoveTab, which can't do it anymore once the tab has left the set: when
                    // this ran first, the empty set stayed open.
                    CloseIfEmptyAfterTabMovedOut();
                var hiddenTabs = UnitedSetsApp.Current.HiddenTabs;
                foreach (var group in hiddenTabs.CacheEnumerable())
                {
                    foreach (var tab in group.Tabs.CacheEnumerable())
                        if (tab.IsDisposed)
                            group.Tabs.Remove(tab);
                    if (group.Tabs.Count == 0)
                        hiddenTabs.Remove(group);
                }
            }
            catch (Exception ex)
            {
                Helpers.CrashLog.Write("Removing closed tabs", ex);
            }
        });
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void BringUWPWindowUp()
    {
        // prevent case of united sets in united sets update
        if (!Win32Window.IsVisible) return;
        var fg = Win32Window.ForegroundWindow;
        if (Win32Window.Root == fg.Root)
        {
            if (SelectedTabCache is { } tab)
            {
                if (tab is WindowHostTab wht)
                {
                    if (wht.RegisteredWindow.CompatablityMode.NoOwner)
                    {
                        // uwp window is probably behind
                        // don't activate the logic if we have any popups
                        DispatcherQueue.TryEnqueue(delegate
                        {
                            if (IsClosed || Content?.XamlRoot is null) return;
                            var popups = VisualTreeHelper.GetOpenPopupsForXamlRoot(Content.XamlRoot);
                            if (popups.Count is 0)
                                // attempt to activate it
                                wht.RegisteredWindow.Window.Activate(WinWrapper.Windowing.ActivationTechnique.SetWindowPosTopMost);
                        });
                    }
                }
                else if (tab is CellTab ct)
                {
                    foreach (var cell in ct.MainCell.AllSubCells)
                    {
                        if (cell is not WindowCell wc) continue;
                        if (wc.Window.CompatablityMode.NoOwner)
                        {
                            // uwp window is probably behind
                            // don't activate the logic if we have any popups
                            DispatcherQueue.TryEnqueue(delegate
                            {
                                if (IsClosed || Content?.XamlRoot is null) return;
                                var popups = VisualTreeHelper.GetOpenPopupsForXamlRoot(Content.XamlRoot);
                                if (popups.Count is 0)
                                    // attempt to activate it
                                    wc.Window.Window.Activate(WinWrapper.Windowing.ActivationTechnique.SetWindowPosTopMost);
                            });
                        }
                    }
                }
            }
        }
    }
}
static partial class Extension
{
    // Make the name explicit
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T[] CacheEnumerable<T>(this IEnumerable<T> values)
        => values.ToArray();
}
