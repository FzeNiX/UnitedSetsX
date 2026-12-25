using UnitedSets.Helpers;
using WindowHoster;
using Rectangle = System.Drawing.Rectangle;

namespace UnitedSets.UI.AppWindows;

/// <summary>
/// Resizing a tabbed window by its border resizes the set.
/// </summary>
/// <remarks>
/// Tabbed windows use the full width of the set and are above it, so their (invisible) resize borders cover the ones of
/// the set on the left, right and bottom. The user grabs the border of the tabbed window when they want to resize the
/// set: the window was resized and put back, and the set could not be resized. The application keeps resizing its own
/// window, and the edges of the set that this window touches follow.
/// </remarks>
partial class MainWindow
{
    Rectangle resizeAlongStartRect;
    bool resizeAlongLeft, resizeAlongRight, resizeAlongBottom;

    /// <summary>See <see cref="RegisteredWindow.HostResizeRequested"/></summary>
    internal void ResizeAlong(HostedWindowResize resize)
    {
        if (IsClosed) return;
        try
        {
            var scale = Content?.XamlRoot?.RasterizationScale ?? 1;
            if (resize.IsFirst)
            {
                resizeAlongStartRect = GetWindowRectangle();
                var frame = GetFrameBounds(Win32Window.Handle) ?? resizeAlongStartRect;
                // only the edges next to an edge of the set (not the top, nor the inner edges of splitable tabs)
                var near = 16 * scale;
                var canResize = !IsZoomed(Win32Window.Handle);
                resizeAlongLeft = canResize && Math.Abs(resize.StartFrame.Left - frame.Left) <= near;
                resizeAlongRight = canResize && Math.Abs(resize.StartFrame.Right - frame.Right) <= near;
                resizeAlongBottom = canResize && Math.Abs(resize.StartFrame.Bottom - frame.Bottom) <= near;
            }
            var start = resizeAlongStartRect;
            int left = start.Left, right = start.Right, bottom = start.Bottom;
            if (resizeAlongLeft) left += resize.Bounds.Left - resize.StartBounds.Left;
            if (resizeAlongRight) right += resize.Bounds.Right - resize.StartBounds.Right;
            if (resizeAlongBottom) bottom += resize.Bounds.Bottom - resize.StartBounds.Bottom;
            // at the minimum size, the opposite edge must not move
            var minWidth = (int)Math.Ceiling(MinWidth * scale);
            if (right - left < minWidth)
            {
                if (left != start.Left) left = right - minWidth;
                else right = left + minWidth;
            }
            bottom = Math.Max(bottom, start.Top + (int)Math.Ceiling(MinHeight * scale));
            var target = Rectangle.FromLTRB(left, start.Top, right, bottom);
            if (target == GetWindowRectangle()) return;
            Windows.Win32.PInvoke.SetWindowPos(new(Win32Window.Handle), default,
                target.X, target.Y, target.Width, target.Height,
                Windows.Win32.UI.WindowsAndMessaging.SET_WINDOW_POS_FLAGS.SWP_NOZORDER |
                Windows.Win32.UI.WindowsAndMessaging.SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
        }
        catch (Exception ex)
        {
            CrashLog.Write("Resizing a set by a tabbed window", ex);
        }
    }
}
