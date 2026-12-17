using Fdp.Presentation.WindowManager;
using Hrot.UI.Common;

namespace Hrot.ClusterRunner.Presentation;

/// <summary>
/// ⭐ <c>CE-6558</c> (docs/DESIGN_Orders_Params_Entity_Classes.md §14.7 D5) — <c>View ▸ Settings ▸ Developer mode</c>: one tick, saved in the user folder
/// (<see cref="DeveloperSettings.FileName"/>) and applied at once. 🔒 User, 2026-12-17: <i>"hide demos behind a developer-mode switch"</i>.
/// Beside <see cref="PerformanceMenu"/>, the same registration.
/// </summary>
internal static class DeveloperMenu
{
    public const string CommandId = "settings.developer-mode";
    public const string Label = "Developer mode (tests and demos in the task picker)";

    public static void Register(WindowManager wm)
        => MenuCommandAdapter.RegisterToggle(wm.GlobalMenu, wm.ShellCommands, CommandId, GlobalMenuRegistry.SettingsMenuPath + "/" + Label,
            () => DeveloperSettings.Current.DeveloperMode, v => DeveloperSettings.Change(DeveloperSettings.Current with { DeveloperMode = v }));
}
