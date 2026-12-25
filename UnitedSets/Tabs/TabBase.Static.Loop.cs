using System.Diagnostics;
using System.Threading;

namespace UnitedSets.Tabs;

partial class TabBase
{

	static void StaticUpdateStatusThreadLoop()
    {
        while (true)
        {
            Thread.Sleep(500);
            try
            {
                if (UnitedSetsApp.Current.SetWindows.ToArray().Any(w => w.Win32Window.IsVisible))
                {
                    foreach (var tab in AllTabs.ToArray())
                    {
                        try
                        {
                            if (tab.IsDisposed)
                                AllTabs.Remove(tab);
                            else
                                tab.UpdateStatusLoop();
                        }
                        catch (Exception ex)
                        {
                            // one misbehaving window must not stop the updates of the others
                            Debug.WriteLine($"[United Sets Update Status Loop] {ex}");
                        }
                    }
                    OnUpdateStatusLoopComplete?.Invoke();
                }
                // also when no set is open: the list on disk must not keep windows that were released
                Helpers.CrashRecovery.Save(UnitedSetsApp.Current.AllHostedTabs);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[United Sets Update Status Loop] {ex}");
            }
        }
    }

}
