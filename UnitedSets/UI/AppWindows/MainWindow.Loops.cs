using Get.EasyCSharp;
using WinWrapper.Input;
using System.ComponentModel;
using Microsoft.UI.Dispatching;
using Windows.Foundation;

namespace UnitedSets.UI.AppWindows;

public sealed partial class MainWindow
{
    private partial void SetupUIThreadLoopTimer(out DispatcherQueueTimer timer);

    [Event(typeof(TypedEventHandler<DispatcherQueueTimer, object>))]
    private void OnUIThreadTimerLoop()
    {
        CacheValue();
        // changes properties of the window: it must run on this thread
        HasOwnerUpdate();
        UpdateTitle();
        // titles and icons of the taskbar thumbnails (every 2 seconds)
        if (++uiTicks % 4 == 0)
            taskbarTabs.UpdateTitlesAndIcons();
    }
    private void OnDifferentThreadLoop()
    {
        // (the taskbar icon is now handled by TaskbarTabs)
        // (this was async void: any exception, e.g. because the window was just closed, crashed the whole app)
        if (IsClosed) return;
        try
        {
            BringUWPWindowUp();
        }
        catch (Exception ex)
        {
            Helpers.CrashLog.Write("Status loop", ex);
        }
        RemoveDisposedTab();
        // Dragging windows into a set is handled by WindowDragToGroupService
    }

}
