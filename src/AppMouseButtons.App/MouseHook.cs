using System.ComponentModel;
using System.Runtime.InteropServices;
using AppMouseButtons.Core;

namespace AppMouseButtons.App;

/// <summary>
/// The low-level mouse hook. It runs on the UI thread and must answer within a fraction of a
/// second, so it only decides; the shortcut is typed a moment later from the message loop.
/// Moves, the wheel and the left and right buttons are passed on without any work.
/// </summary>
internal sealed class MouseHook : IDisposable
{
    private readonly ButtonFilter _filter;
    private readonly ForegroundApp _foreground = new();
    private readonly Native.LowLevelProc _proc;
    private readonly SynchronizationContext _ui;
    private IntPtr _hook;

    public event Action<KeyChord, bool>? Sent;

    public MouseHook(ButtonFilter filter)
    {
        _filter = filter;
        _proc = OnMouse; // kept in a field so the garbage collector never frees it while Windows calls it
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
    }

    public void Start()
    {
        _hook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _proc, Native.GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not watch the mouse.");
    }

    private IntPtr OnMouse(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var m = Marshal.PtrToStructure<Native.MSLLHOOKSTRUCT>(lParam);
            if (ButtonInfo.TryRead(wParam.ToInt32(), m.mouseData, out var button, out var isDown))
            {
                var injected = (m.flags & Native.LLMHF_INJECTED) != 0;
                FilterResult result;
                try
                {
                    if (isDown)
                    {
                        // Skip the process lookup for buttons no rule touches.
                        var (app, canSend) = _filter.Rules.Touches(button) && !_filter.Paused && !injected
                            ? _foreground.Current() : (null, true);
                        result = _filter.OnDown(button, app, injected, canSend);
                    }
                    else result = _filter.OnUp(button, injected);
                }
                catch (Exception) { result = FilterResult.Pass; } // never let a bug eat a click

                if (result.Verdict == FilterVerdict.SwallowAndSend)
                {
                    var chord = result.Chord;
                    _ui.Post(_ => Sent?.Invoke(chord, KeySender.Send(chord)), null);
                }
                if (result.Verdict != FilterVerdict.Pass) return (IntPtr)1;
            }
        }
        return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero) { Native.UnhookWindowsHookEx(_hook); _hook = IntPtr.Zero; }
    }
}
