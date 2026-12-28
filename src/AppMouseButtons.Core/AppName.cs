namespace AppMouseButtons.Core;

/// <summary>Apps are matched by their program file name, without folder or ".exe", ignoring case.</summary>
public static class AppName
{
    /// <summary>The "every app" entry in the rules.</summary>
    public const string AnyApp = "*";

    /// <summary>"C:\Program Files\Google\Chrome\Application\chrome.exe", "Chrome.EXE" and "chrome" all become "chrome".</summary>
    public static string Normalize(string? name)
    {
        var n = (name ?? "").Trim().Trim('"');
        if (n == AnyApp) return AnyApp;
        var slash = Math.Max(n.LastIndexOf('\\'), n.LastIndexOf('/'));
        if (slash >= 0) n = n[(slash + 1)..];
        if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n[..^4];
        return n.Trim().ToLowerInvariant();
    }
}
