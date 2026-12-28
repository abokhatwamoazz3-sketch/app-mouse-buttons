namespace AppMouseButtons.Core;

public enum ActionKind
{
    /// <summary>Send a keyboard shortcut instead of the click.</summary>
    Shortcut,
    /// <summary>Swallow the click: the button does nothing in this app.</summary>
    Nothing,
    /// <summary>The button works as usual. Lets one app opt out of an "every app" rule.</summary>
    Normal,
}

/// <summary>What a button does. Written in the rules file as "Ctrl+W", "Nothing" or "Normal".</summary>
public readonly record struct RuleAction(ActionKind Kind, KeyChord Chord = default)
{
    public static readonly RuleAction DoNothing = new(ActionKind.Nothing);
    public static readonly RuleAction AsUsual = new(ActionKind.Normal);
    public static RuleAction Send(KeyChord chord) => new(ActionKind.Shortcut, chord);

    public static bool TryParse(string? text, out RuleAction action, out string error)
    {
        action = default;
        error = "";
        var t = (text ?? "").Trim();
        switch (t.ToLowerInvariant())
        {
            case "nothing": case "none": case "block": case "disable": case "disabled":
                action = DoNothing; return true;
            case "normal": case "default": case "asusual": case "passthrough":
                action = AsUsual; return true;
        }
        if (!KeyChord.TryParse(t, out var chord, out error)) return false;
        action = Send(chord);
        return true;
    }

    public override string ToString() => Kind switch
    {
        ActionKind.Nothing => "Nothing",
        ActionKind.Normal => "Normal",
        _ => Chord.ToString(),
    };

    public string Describe() => Kind switch
    {
        ActionKind.Nothing => "does nothing",
        ActionKind.Normal => "works as usual",
        _ => "sends " + Chord,
    };
}
