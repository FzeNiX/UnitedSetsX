using UnitedSets.Mvvm.Services;
using WindowHoster;
using WinWrapper.Input;

namespace UnitedSets.PostProcessing;

public static class PostProcessingRegisteredWindow
{
    public static RegisteredWindow? Register(WindowEx window, bool shouldBeHidden = false)
    {
        var r = RegisteredWindow.Register(window, shouldBeHidden);
        if (r is null) return null;
        // Alt while adding a window removes its borders, unless Alt is the key used to group windows
        var borderless = Keyboard.IsAltDown &&
            UnitedSetsApp.Current.Settings.DragToGroupMode.Value is not DragToGroupModes.HoldAlt;
        var fn = Utils.GetOwnerProcessModuleFilename(window);
        if (fn is not null && UnitedSetsApp.Current.Configuration.MainConfiguration.
            DefaultWindowStylesData.TryGetValue(fn, out var saved))
        {
            if ((saved.Borderless ?? false) || borderless)
                r.Properties.BorderlessWindow = true;
            if (saved.CropEnabled ?? false)
                r.Properties.ActivateCrop = true;
            if (saved.CropRect is { } cr)
                r.Properties.CropRegion = cr;
        }
        else
        {
            r.Properties.BorderlessWindow = borderless;
        }
        return r;
    }
}
