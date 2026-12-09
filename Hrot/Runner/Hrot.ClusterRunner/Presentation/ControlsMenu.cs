using Fdp.Presentation.WindowManager;
using Hrot.Presentation.Windows;
using Hrot.UI.Common.Controls;

namespace Hrot.ClusterRunner.Presentation;

/// <summary>
/// ⭐⭐ CE-2514 (drone design §9.8 DT4-7) — <c>View ▸ Settings ▸ Controls…</c>: opens the <see cref="DroneControlsWindow"/> (the stick mode, both sticks live, the switch assignments, Calibrate, the keyboard map, the level-cap notice). The window
/// edits the operator's ONE <see cref="ControlSettings"/> (the file <c>controls.json</c>, shared with every keymap reader of the pad) and reads the pad through the Raylib provider.
/// </summary>
internal static class ControlsMenu
{
    public static void Register(WindowManager wm)
    {
        var input = new Fdp.Toolkit.Vis2D.Defaults.RaylibInputProvider();
        var window = new DroneControlsWindow(ControlPreferences.Shared, () => input);
        wm.RegisterWindow(window);
        MenuCommandAdapter.RegisterAction(wm.GlobalMenu, wm.ShellCommands, "settings.controls", GlobalMenuRegistry.SettingsMenuPath + "/Controls…", window.Show);
    }
}
