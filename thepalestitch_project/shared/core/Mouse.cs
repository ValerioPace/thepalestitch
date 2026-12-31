using Godot;

namespace ThePaleStitch.Core;

/// <summary>
/// Changes the mouse mode where there is a mouse to change. Without a display
/// (headless runs of the scenario bench, servers) the call is skipped instead
/// of filling the log with "not supported" errors.
/// </summary>
public static class Mouse
{
    /// <summary>The mode last asked for, also where there is no mouse (scenarios).</summary>
    public static Input.MouseModeEnum Wanted { get; private set; } = Input.MouseModeEnum.Visible;

    /// <summary>
    /// In play there is no pointer (M2.23), and it cannot leave the window: a click
    /// is a blow of the staff, never a click on the desktop. The menus and the pause show it.
    /// </summary>
    public static void Hide() => SetMode(Input.MouseModeEnum.Captured);

    public static void SetMode(Input.MouseModeEnum mode)
    {
        Wanted = mode;
        if (DisplayServer.GetName() == "headless") return;
        Input.MouseMode = mode;
    }
}
