using System.Diagnostics;
using System.IO;
using System.Threading;

namespace UnitedSets.Helpers;

/// <summary>
/// Gives the tabbed windows back when United Sets is killed (e.g. "End task"), when none of its own code can run:
/// a second, idle process waits for it to end, then shows the hidden windows and restores their taskbar buttons
/// (see <see cref="CrashRecovery.RecoverOrphanedWindows"/>). When United Sets exits normally there is nothing left
/// to recover, and it just ends too.
/// </summary>
/// <remarks>
/// It has its own file name (a copy of the app launcher, see UnitedSets.csproj) and is not a child process of United
/// Sets, otherwise ending United Sets with its process tree, or by name, would end it as well.
/// </remarks>
static class RecoveryWatcher
{
    const string ExeName = "UnitedSets.Recovery.exe";
    /// <summary>Starts the watcher and exits, so the watcher is not a child process of United Sets</summary>
    const string LaunchArgument = "--launch-recovery-watcher";
    const string WatchArgument = "--recovery-watcher";
    static int started;

    /// <summary>
    /// Starts the watcher, once (called when the first window is hosted)
    /// </summary>
    public static void EnsureStarted()
    {
        if (Interlocked.Exchange(ref started, 1) != 0) return;
        try
        {
            Start(LaunchArgument, Environment.ProcessId.ToString());
        }
        catch (Exception ex)
        {
            // the windows are still recovered on the next start
            CrashLog.Write("Starting the recovery process", ex);
        }
    }

    static void Start(string argument, string processId)
    {
        var exe = Path.Combine(AppContext.BaseDirectory, ExeName);
        if (!File.Exists(exe)) exe = Environment.ProcessPath!;
        using var process = Process.Start(new ProcessStartInfo(exe)
        {
            ArgumentList = { argument, processId },
            UseShellExecute = false,
            WorkingDirectory = AppContext.BaseDirectory
        });
    }

    /// <summary>
    /// Runs the watcher if that is what this process was started for
    /// </summary>
    /// <returns><c>false</c> to start the app normally</returns>
    public static bool TryRun(string[] args)
    {
        if (args is not [LaunchArgument or WatchArgument, var processId]) return false;
        try
        {
            if (args[0] is LaunchArgument)
            {
                Start(WatchArgument, processId);
                return true;
            }
            try
            {
                using var app = Process.GetProcessById(int.Parse(processId));
                app.WaitForExit();
            }
            catch (ArgumentException)
            {
                // already ended
            }
            CrashRecovery.RecoverOrphanedWindows();
        }
        catch (Exception ex)
        {
            CrashLog.Write("Recovery process", ex);
        }
        return true;
    }
}
