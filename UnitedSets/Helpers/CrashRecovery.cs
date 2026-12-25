using System.IO;
using System.Runtime.InteropServices;
using UnitedSets.Configurations;
using UnitedSets.Tabs;
using WindowHoster;

namespace UnitedSets.Helpers;

/// <summary>
/// Windows in unselected tabs are hidden. If United Sets crashes or is killed, they would stay hidden forever
/// (the user would "lose" them), and none would have a taskbar button. This keeps a list of hosted windows on disk to
/// give them back: right after United Sets ended (see <see cref="RecoveryWatcher"/>), or on the next start.
/// It also tries to release every window when a crash happens.
/// </summary>
static class CrashRecovery
{
    static string FilePath => Path.Combine(USConfig.AppDataPath, "hosted-windows.txt");
    static string lastWritten = "";

    /// <summary>
    /// Saves the list of currently hosted windows (called periodically).
    /// </summary>
    public static void Save(IEnumerable<TabBase> tabs)
    {
        try
        {
            var lines = tabs
                .Where(t => !t.IsDisposed)
                .SelectMany(t => t.Windows)
                .Where(w => w.IsValid)
                .Select(w => $"{(long)w.Handle},{w.OwnerProcess.Id},{RegisteredWindow.GetOriginalExStyle(w.Handle)}")
                .Distinct()
                .Order();
            var text = string.Join(Environment.NewLine, lines);
            if (text == lastWritten) return;
            Directory.CreateDirectory(USConfig.AppDataPath);
            File.WriteAllText(FilePath, text);
            lastWritten = text;
            if (text.Length > 0)
                RecoveryWatcher.EnsureStarted();
        }
        catch (Exception ex)
        {
            CrashLog.Write("Saving hosted windows", ex);
        }
    }

    /// <summary>
    /// Gives back the windows that were hosted when United Sets exited unexpectedly: shows them if they are hidden,
    /// and restores their taskbar button.
    /// </summary>
    public static void RecoverOrphanedWindows()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            foreach (var line in File.ReadAllLines(FilePath))
            {
                var parts = line.Split(',');
                // (lists written by older versions don't have the styles)
                if (parts.Length < 2 || !long.TryParse(parts[0], out var hwndValue) || !uint.TryParse(parts[1], out var pid))
                    continue;
                var hwnd = (nint)hwndValue;
                if (!IsWindow(hwnd)) continue;
                // window handles can be reused: make sure it's still the same process
                GetWindowThreadProcessId(hwnd, out var currentPid);
                if (currentPid != pid) continue;
                GiveBack(hwnd, parts.Length > 2 && uint.TryParse(parts[2], out var exStyle) ? exStyle : null);
            }
            File.Delete(FilePath);
        }
        catch (Exception ex)
        {
            CrashLog.Write("Recovering hosted windows", ex);
        }
    }

    static void GiveBack(nint hwnd, uint? originalExStyle)
    {
        if (originalExStyle is { } original)
        {
            // whether the window has a taskbar button (changed while it was hosted)
            const long mask = WS_EX_APPWINDOW | WS_EX_TOOLWINDOW;
            var current = (long)GetWindowLongPtr(hwnd, GWL_EXSTYLE);
            var restored = (current & ~mask) | (original & mask);
            if (restored != current)
                SetWindowLongPtr(hwnd, GWL_EXSTYLE, (nint)restored);
        }
        if (!IsWindowVisible(hwnd))
            ShowWindow(hwnd, SW_SHOW);
        TaskbarButton.Restore(hwnd);
    }

    /// <summary>
    /// Best effort: shows and releases every hosted window (used when crashing).
    /// </summary>
    public static void ReleaseAllWindowsNow()
    {
        try
        {
            foreach (var tab in UnitedSetsApp.Current.AllHostedTabs)
                foreach (var w in tab.Windows)
                {
                    try
                    {
                        var window = w;
                        if (!window.IsValid) continue;
                        var originalExStyle = RegisteredWindow.GetOriginalExStyle(window.Handle);
                        window.Owner = default;
                        GiveBack(window.Handle, originalExStyle);
                    }
                    catch { }
                }
        }
        catch { }
    }

    const int SW_SHOW = 5, GWL_EXSTYLE = -20;
    const long WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000;
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern nint GetWindowLongPtr(nint hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern nint SetWindowLongPtr(nint hwnd, int index, nint value);
    [DllImport("user32.dll")] static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(nint hwnd, int cmd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
}
