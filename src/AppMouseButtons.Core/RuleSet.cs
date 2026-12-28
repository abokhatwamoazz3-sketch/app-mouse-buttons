namespace AppMouseButtons.Core;

/// <summary>A checked, ready-to-use set of rules. A rule for the app itself beats a "*" rule.</summary>
public sealed class RuleSet
{
    private readonly Dictionary<(string App, MouseButton Button), RuleAction> _rules = new();

    public bool Enabled { get; }
    public int Count => _rules.Count;
    /// <summary>Lines that were skipped, in plain words, so the user can fix them.</summary>
    public IReadOnlyList<string> Problems { get; }

    public static readonly RuleSet Empty = new(new RulesConfig { Enabled = false });

    public RuleSet(RulesConfig config)
    {
        Enabled = config.Enabled;
        var problems = new List<string>();
        var line = 0;
        foreach (var r in config.Rules ?? new List<RuleEntry>())
        {
            line++;
            if (r is null) { problems.Add($"Rule {line} is empty."); continue; }
            var app = AppName.Normalize(r.App);
            if (app.Length == 0) { problems.Add($"Rule {line} has no app name."); continue; }
            if (!ButtonInfo.TryParse(r.Button, out var button))
            {
                problems.Add($"Rule {line} ({app}): '{r.Button}' is not a button. Use Middle, Back or Forward.");
                continue;
            }
            if (!RuleAction.TryParse(r.Action, out var action, out var error))
            {
                problems.Add($"Rule {line} ({app}, {button}): {error}");
                continue;
            }
            if (_rules.ContainsKey((app, button)))
                problems.Add($"Rule {line} ({app}, {button}) repeats an earlier rule; the later one is used.");
            _rules[(app, button)] = action;
        }
        Problems = problems;
    }

    /// <summary>What the button should do in this app, or null when it should work as usual.</summary>
    public RuleAction? Find(string? app, MouseButton button)
    {
        if (!Enabled) return null;
        var key = AppName.Normalize(app);
        if (key.Length > 0 && key != AppName.AnyApp && _rules.TryGetValue((key, button), out var own))
            return own.Kind == ActionKind.Normal ? null : own;
        if (_rules.TryGetValue((AppName.AnyApp, button), out var any))
            return any.Kind == ActionKind.Normal ? null : any;
        return null;
    }

    /// <summary>True when at least one rule can change this button somewhere; lets the hook skip work early.</summary>
    public bool Touches(MouseButton button)
    {
        if (!Enabled) return false;
        foreach (var kv in _rules) if (kv.Key.Button == button && kv.Value.Kind != ActionKind.Normal) return true;
        return false;
    }
}
