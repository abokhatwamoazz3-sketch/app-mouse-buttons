namespace AppMouseButtons.Core;

/// <summary>The buttons this app can remap. Left and right are never touched.</summary>
public enum MouseButton
{
    Middle,
    /// <summary>The thumb button nearer your palm (Windows calls it XBUTTON1).</summary>
    Back,
    /// <summary>The thumb button further forward (XBUTTON2).</summary>
    Forward,
}

public static class ButtonInfo
{
    public const int WM_MBUTTONDOWN = 0x0207;
    public const int WM_MBUTTONUP = 0x0208;
    public const int WM_XBUTTONDOWN = 0x020B;
    public const int WM_XBUTTONUP = 0x020C;
    private const int XBUTTON1 = 1, XBUTTON2 = 2;

    public static readonly IReadOnlyList<MouseButton> All = new[] { MouseButton.Middle, MouseButton.Back, MouseButton.Forward };

    /// <summary>Reads a low-level mouse message. Returns false for anything that isn't a
    /// middle or side button going down or up (moves, wheel, left, right).</summary>
    public static bool TryRead(int message, uint mouseData, out MouseButton button, out bool isDown)
    {
        button = default;
        isDown = message is WM_MBUTTONDOWN or WM_XBUTTONDOWN;
        switch (message)
        {
            case WM_MBUTTONDOWN:
            case WM_MBUTTONUP:
                button = MouseButton.Middle;
                return true;
            case WM_XBUTTONDOWN:
            case WM_XBUTTONUP:
                var which = (int)(mouseData >> 16);
                if (which == XBUTTON1) { button = MouseButton.Back; return true; }
                if (which == XBUTTON2) { button = MouseButton.Forward; return true; }
                return false;
            default:
                return false;
        }
    }

    /// <summary>Accepts the names people use for these buttons: "Back", "X1", "Mouse4", "Middle", "Wheel"...</summary>
    public static bool TryParse(string? text, out MouseButton button)
    {
        button = default;
        switch ((text ?? "").Trim().Replace(" ", "").ToLowerInvariant())
        {
            case "middle": case "wheel": case "mouse3": case "button3": case "wheelclick":
                button = MouseButton.Middle; return true;
            case "back": case "x1": case "xbutton1": case "mouse4": case "button4": case "thumb1":
                button = MouseButton.Back; return true;
            case "forward": case "x2": case "xbutton2": case "mouse5": case "button5": case "thumb2":
                button = MouseButton.Forward; return true;
            default:
                return false;
        }
    }

    public static string Describe(MouseButton b) => b switch
    {
        MouseButton.Middle => "Middle (wheel click)",
        MouseButton.Back => "Back (side button 1)",
        MouseButton.Forward => "Forward (side button 2)",
        _ => b.ToString(),
    };
}
