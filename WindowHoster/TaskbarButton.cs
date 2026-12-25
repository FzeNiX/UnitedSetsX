using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WindowHoster;

/// <summary>
/// The taskbar button of another application's window.
/// </summary>
public static class TaskbarButton
{
    /// <summary>
    /// Gives a window its own taskbar button back, if it is a window that should have one.
    /// </summary>
    /// <remarks>
    /// A tabbed window has no button of its own: it is removed (<c>ITaskbarList.DeleteTab</c>, and because the window
    /// is owned by the host). The taskbar does not add it again by itself when the window is released.
    /// Does nothing if the window already has a button.
    /// </remarks>
    public static void Restore(nint hwnd)
    {
        if (!ShouldHaveButton(hwnd)) return;
        try
        {
            var taskbar = (ITaskbarList)new CTaskbarList();
            try
            {
                taskbar.HrInit();
                taskbar.AddTab(hwnd);
            }
            finally
            {
                Marshal.ReleaseComObject(taskbar);
            }
        }
        catch (Exception ex)
        {
            // e.g. Explorer is restarting: it looks for the windows by itself then
            Debug.WriteLine($"[TaskbarButton] {ex}");
        }
    }

    /// <summary>
    /// The rules of the taskbar: visible windows that are not owned and not tool windows, or that ask for a button
    /// </summary>
    static bool ShouldHaveButton(nint hwnd)
    {
        if (!IsWindowVisible(hwnd)) return false;
        var exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
        if ((exStyle & WS_EX_APPWINDOW) != 0) return true;
        return (exStyle & (WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE)) == 0 && GetWindow(hwnd, GW_OWNER) == 0;
    }

    const int GWL_EXSTYLE = -20;
    const uint GW_OWNER = 4;
    const long WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000, WS_EX_NOACTIVATE = 0x8000000;

    [ComImport, Guid("56FDF344-FD6D-11d0-958A-006097C9A090"), ClassInterface(ClassInterfaceType.None)]
    class CTaskbarList { }
    [ComImport, Guid("56FDF342-FD6D-11d0-958A-006097C9A090"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ITaskbarList
    {
        void HrInit();
        void AddTab(nint hwnd);
        void DeleteTab(nint hwnd);
        void ActivateTab(nint hwnd);
        void SetActiveAlt(nint hwnd);
    }
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] static extern nint GetWindow(nint hwnd, uint command);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern nint GetWindowLongPtr(nint hwnd, int index);
}
