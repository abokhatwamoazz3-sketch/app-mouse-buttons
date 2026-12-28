using System.Diagnostics;

namespace AppMouseButtons.App;

/// <summary>Finds which program owns the window in front, quickly enough for a mouse hook.
/// Results are cached per process for a few seconds.</summary>
internal sealed class ForegroundApp
{
    private readonly record struct Entry(string? Name, bool CanSendKeys, long Until);
    private readonly Dictionary<uint, Entry> _cache = new();
    private readonly bool _iAmElevated = IsElevated(Native.GetCurrentProcess());

    public (string? Name, bool CanSendKeys) Current()
    {
        var hwnd = Native.GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return (null, false);
        Native.GetWindowThreadProcessId(hwnd, out var pid);
        if (pid == 0) return (null, false);
        var now = Environment.TickCount64;
        if (_cache.TryGetValue(pid, out var e) && e.Until > now) return (e.Name, e.CanSendKeys);
        string? name = null;
        try { using var p = Process.GetProcessById((int)pid); name = p.ProcessName; }
        catch (Exception) { /* the process ended or can't be read: leave the click alone */ }
        var canSend = _iAmElevated || !IsElevatedPid(pid);
        if (_cache.Count > 64) _cache.Clear();
        _cache[pid] = new Entry(name, canSend, now + 5000);
        return (name, canSend);
    }

    /// <summary>Windows blocks a normal app from typing into an app running as administrator.
    /// When the other app's token can't even be opened, that is treated as elevated too.</summary>
    private static bool IsElevatedPid(uint pid)
    {
        var h = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (h == IntPtr.Zero) return true;
        try { return IsElevated(h); }
        finally { Native.CloseHandle(h); }
    }

    private static bool IsElevated(IntPtr process)
    {
        if (!Native.OpenProcessToken(process, Native.TOKEN_QUERY, out var token)) return true;
        try { return Native.GetTokenInformation(token, Native.TokenElevation, out var elevated, sizeof(int), out _) && elevated != 0; }
        finally { Native.CloseHandle(token); }
    }
}
