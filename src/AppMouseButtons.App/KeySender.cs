using System.Runtime.InteropServices;
using AppMouseButtons.Core;

namespace AppMouseButtons.App;

/// <summary>Types a shortcut with SendInput, as one batch so nothing can slip in between the keys.</summary>
internal static class KeySender
{
    public static bool Send(KeyChord chord)
    {
        var strokes = chord.ToStrokes();
        var inputs = new Native.INPUT[strokes.Count];
        for (var i = 0; i < strokes.Count; i++)
        {
            var s = strokes[i];
            var flags = (s.Up ? Native.KEYEVENTF_KEYUP : 0) | (s.Extended ? Native.KEYEVENTF_EXTENDEDKEY : 0);
            inputs[i].type = Native.INPUT_KEYBOARD;
            inputs[i].u.ki = new Native.KEYBDINPUT
            {
                wVk = (ushort)s.VirtualKey,
                wScan = (ushort)Native.MapVirtualKey((uint)s.VirtualKey, 0),
                dwFlags = flags,
            };
        }
        return Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.INPUT>()) == inputs.Length;
    }
}
