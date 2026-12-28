namespace AppMouseButtons.Core;

public enum FilterVerdict
{
    /// <summary>Let Windows deliver the click as usual.</summary>
    Pass,
    /// <summary>Hide the click from every app.</summary>
    Swallow,
    /// <summary>Hide the click and send the shortcut instead.</summary>
    SwallowAndSend,
}

public readonly record struct FilterResult(FilterVerdict Verdict, KeyChord Chord = default)
{
    public static readonly FilterResult Pass = new(FilterVerdict.Pass);
    public static readonly FilterResult Swallow = new(FilterVerdict.Swallow);
}

/// <summary>
/// Decides, for each button press and release, whether the mouse hook lets it through.
/// A release is hidden exactly when its press was hidden, so no app ever sees half a click.
/// </summary>
public sealed class ButtonFilter
{
    private readonly bool[] _swallowedDown = new bool[ButtonInfo.All.Count];

    public RuleSet Rules { get; set; } = RuleSet.Empty;
    public bool Paused { get; set; }

    /// <param name="app">Program name of the window in front, or null if it couldn't be found.</param>
    /// <param name="injected">True when a program, not your hand, made this click.</param>
    /// <param name="canSendKeys">False when the window in front belongs to an app Windows won't let
    /// us type into (one running as administrator). A shortcut rule then passes the click through
    /// instead of eating it and sending keys nowhere.</param>
    public FilterResult OnDown(MouseButton button, string? app, bool injected, bool canSendKeys)
    {
        var i = (int)button;
        _swallowedDown[i] = false;
        if (Paused || injected || app is null) return FilterResult.Pass;
        var action = Rules.Find(app, button);
        if (action is null) return FilterResult.Pass;
        if (action.Value.Kind == ActionKind.Shortcut && !canSendKeys) return FilterResult.Pass;
        _swallowedDown[i] = true;
        return action.Value.Kind == ActionKind.Shortcut
            ? new FilterResult(FilterVerdict.SwallowAndSend, action.Value.Chord)
            : FilterResult.Swallow;
    }

    /// <summary>Hides the release only if the press was hidden. Pausing in between still finishes the click cleanly.</summary>
    public FilterResult OnUp(MouseButton button, bool injected)
    {
        if (injected) return FilterResult.Pass;
        var i = (int)button;
        if (!_swallowedDown[i]) return FilterResult.Pass;
        _swallowedDown[i] = false;
        return FilterResult.Swallow;
    }
}
