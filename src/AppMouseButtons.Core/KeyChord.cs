namespace AppMouseButtons.Core;

[Flags]
public enum ChordModifiers
{
    None = 0,
    Control = 1,
    Alt = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>One key press, sent with SendInput.</summary>
public readonly record struct KeyStroke(int VirtualKey, bool Up, bool Extended);

/// <summary>A shortcut to send, such as Ctrl+Shift+T or just F5. Key is a Windows virtual-key code.</summary>
public readonly record struct KeyChord(ChordModifiers Modifiers, int Key)
{
    public const int VK_CONTROL = 0x11, VK_MENU = 0x12, VK_SHIFT = 0x10, VK_LWIN = 0x5B;

    private static readonly (string Name, int Vk)[] Names = BuildNames();

    private static (string, int)[] BuildNames()
    {
        var t = new List<(string, int)>();
        for (var c = 'A'; c <= 'Z'; c++) t.Add((c.ToString(), c));
        for (var d = 0; d <= 9; d++) t.Add((d.ToString(), 0x30 + d));
        for (var f = 1; f <= 24; f++) t.Add(("F" + f, 0x6F + f));
        for (var n = 0; n <= 9; n++) t.Add(("Num" + n, 0x60 + n));
        t.AddRange(new (string, int)[]
        {
            ("Space", 0x20), ("Enter", 0x0D), ("Tab", 0x09), ("Esc", 0x1B), ("Backspace", 0x08),
            ("Insert", 0x2D), ("Delete", 0x2E), ("Home", 0x24), ("End", 0x23), ("PageUp", 0x21), ("PageDown", 0x22),
            ("Left", 0x25), ("Up", 0x26), ("Right", 0x27), ("Down", 0x28),
            ("Pause", 0x13), ("PrintScreen", 0x2C), ("ScrollLock", 0x91), ("Menu", 0x5D),
            ("Minus", 0xBD), ("Equals", 0xBB), ("Comma", 0xBC), ("Period", 0xBE), ("Slash", 0xBF),
            ("Backslash", 0xDC), ("Semicolon", 0xBA), ("Quote", 0xDE), ("Backquote", 0xC0),
            ("LeftBracket", 0xDB), ("RightBracket", 0xDD),
            ("NumMultiply", 0x6A), ("NumPlus", 0x6B), ("NumMinus", 0x6D), ("NumDecimal", 0x6E), ("NumDivide", 0x6F),
            ("BrowserBack", 0xA6), ("BrowserForward", 0xA7), ("BrowserRefresh", 0xA8), ("BrowserHome", 0xAC),
            ("VolumeMute", 0xAD), ("VolumeDown", 0xAE), ("VolumeUp", 0xAF),
            ("MediaNext", 0xB0), ("MediaPrevious", 0xB1), ("MediaStop", 0xB2), ("MediaPlayPause", 0xB3),
        });
        return t.ToArray();
    }

    // Other names people type for the same keys. Formatting always uses the names above.
    private static readonly Dictionary<string, int> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Escape"] = 0x1B, ["Return"] = 0x0D, ["Del"] = 0x2E, ["Ins"] = 0x2D, ["PgUp"] = 0x21, ["PgDn"] = 0x22,
        ["Plus"] = 0xBB, ["+"] = 0xBB, ["="] = 0xBB, ["-"] = 0xBD, [","] = 0xBC, ["."] = 0xBE, ["/"] = 0xBF, ["\\"] = 0xDC,
        [";"] = 0xBA, ["'"] = 0xDE, ["`"] = 0xC0, ["["] = 0xDB, ["]"] = 0xDD,
        ["PrtSc"] = 0x2C, ["Apps"] = 0x5D, ["PlayPause"] = 0xB3, ["Mute"] = 0xAD,
    };

    /// <summary>Keys that need the "extended" flag in SendInput, or apps read them as the number-pad keys.</summary>
    public static bool IsExtended(int vk) =>
        vk is >= 0x21 and <= 0x28   // PageUp, PageDown, End, Home, arrows
        or 0x2D or 0x2E             // Insert, Delete
        or 0x2C                      // PrintScreen
        or 0x5B or 0x5C or 0x5D     // Win keys and Menu
        or 0x6F                      // Num divide
        or 0x90                      // NumLock
        or >= 0xA6 and <= 0xB7;     // browser, volume and media keys

    public static bool TryKeyFromName(string name, out int vk)
    {
        foreach (var (n, v) in Names)
            if (string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) { vk = v; return true; }
        return Aliases.TryGetValue(name, out vk);
    }

    public static string KeyName(int vk)
    {
        foreach (var (n, v) in Names) if (v == vk) return n;
        return "0x" + vk.ToString("X2");
    }

    /// <summary>Parses "Ctrl+Shift+T", "F5", "Alt+Left", "VolumeUp". Modifiers are optional,
    /// but a modifier alone ("Ctrl") is not a shortcut. "0x7B" is accepted for any other key.</summary>
    public static bool TryParse(string? text, out KeyChord chord, out string error)
    {
        chord = default;
        error = "";
        if (string.IsNullOrWhiteSpace(text)) { error = "The shortcut is empty."; return false; }
        // Split on '+', but keep a trailing '+' (as in "Ctrl++") as the key itself.
        var raw = text.Trim();
        var parts = new List<string>();
        var start = 0;
        for (var i = 0; i < raw.Length; i++)
        {
            if (raw[i] != '+' || i == start) continue;
            parts.Add(raw[start..i].Trim());
            start = i + 1;
        }
        parts.Add(raw[start..].Trim());

        var mods = ChordModifiers.None;
        int? key = null;
        foreach (var p in parts)
        {
            if (p.Length == 0) { error = $"'{text}' has an empty part."; return false; }
            switch (p.ToLowerInvariant())
            {
                case "ctrl": case "control": mods |= ChordModifiers.Control; continue;
                case "alt": mods |= ChordModifiers.Alt; continue;
                case "shift": mods |= ChordModifiers.Shift; continue;
                case "win": case "windows": case "meta": case "super": mods |= ChordModifiers.Win; continue;
            }
            if (key is not null) { error = $"Only one key can follow the modifiers ('{p}' is extra)."; return false; }
            if (TryKeyFromName(p, out var vk)) { key = vk; continue; }
            if (p.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(p[2..], System.Globalization.NumberStyles.HexNumber, null, out var hex)
                && hex is > 0 and < 0xFF)
            {
                key = hex;
                continue;
            }
            error = $"'{p}' is not a key name this app knows.";
            return false;
        }
        if (key is null) { error = "Add a key after the modifiers, for example Ctrl+W."; return false; }
        chord = new KeyChord(mods, key.Value);
        return true;
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(ChordModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(ChordModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(ChordModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(ChordModifiers.Win)) parts.Add("Win");
        parts.Add(KeyName(Key));
        return string.Join("+", parts);
    }

    /// <summary>The key presses that type this shortcut: modifiers down, key down, key up, modifiers up in reverse order.</summary>
    public IReadOnlyList<KeyStroke> ToStrokes()
    {
        var mods = new List<int>();
        if (Modifiers.HasFlag(ChordModifiers.Control)) mods.Add(VK_CONTROL);
        if (Modifiers.HasFlag(ChordModifiers.Alt)) mods.Add(VK_MENU);
        if (Modifiers.HasFlag(ChordModifiers.Shift)) mods.Add(VK_SHIFT);
        if (Modifiers.HasFlag(ChordModifiers.Win)) mods.Add(VK_LWIN);
        var list = new List<KeyStroke>();
        foreach (var m in mods) list.Add(new KeyStroke(m, false, IsExtended(m)));
        list.Add(new KeyStroke(Key, false, IsExtended(Key)));
        list.Add(new KeyStroke(Key, true, IsExtended(Key)));
        for (var i = mods.Count - 1; i >= 0; i--) list.Add(new KeyStroke(mods[i], true, IsExtended(mods[i])));
        return list;
    }
}
