namespace AppMouseButtons.Core;

/// <summary>One line of the rules file: in this app, this button does this.</summary>
public sealed class RuleEntry
{
    /// <summary>Program name ("chrome", "Photoshop.exe") or "*" for every app.</summary>
    public string App { get; set; } = AppName.AnyApp;
    public string Button { get; set; } = "Back";
    /// <summary>"Ctrl+W", "Nothing" or "Normal".</summary>
    public string Action { get; set; } = "Normal";
}

/// <summary>What %APPDATA%\app-mouse-buttons\rules.json holds.</summary>
public sealed class RulesConfig
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    /// <summary>False keeps the app running with every button working as usual.</summary>
    public bool Enabled { get; set; } = true;
    public List<RuleEntry> Rules { get; set; } = new();

    /// <summary>Rules for the README and the editor's "Add examples" button: undo and redo on the
    /// side buttons in Photoshop, and the Back button closing the tab in Chrome.</summary>
    public static IReadOnlyList<RuleEntry> Examples() => new[]
    {
        new RuleEntry { App = "photoshop", Button = "Back", Action = "Ctrl+Z" },
        new RuleEntry { App = "photoshop", Button = "Forward", Action = "Ctrl+Shift+Z" },
        new RuleEntry { App = "chrome", Button = "Back", Action = "Ctrl+W" },
    };
}
