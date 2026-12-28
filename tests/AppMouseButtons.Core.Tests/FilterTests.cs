using AppMouseButtons.Core;
using Xunit;

public class FilterTests
{
    private static ButtonFilter Filter(params (string App, string Button, string Action)[] rules)
    {
        var c = new RulesConfig();
        foreach (var (a, b, x) in rules) c.Rules.Add(new RuleEntry { App = a, Button = b, Action = x });
        return new ButtonFilter { Rules = new RuleSet(c) };
    }

    [Fact]
    public void A_rule_hides_the_click_and_sends_the_shortcut()
    {
        var f = Filter(("photoshop", "Back", "Ctrl+Z"));
        var down = f.OnDown(MouseButton.Back, "photoshop", injected: false, canSendKeys: true);
        Assert.Equal(FilterVerdict.SwallowAndSend, down.Verdict);
        Assert.Equal("Ctrl+Z", down.Chord.ToString());
        Assert.Equal(FilterVerdict.Swallow, f.OnUp(MouseButton.Back, injected: false).Verdict);
    }

    [Fact]
    public void Other_apps_get_the_click_as_usual()
    {
        var f = Filter(("photoshop", "Back", "Ctrl+Z"));
        Assert.Equal(FilterVerdict.Pass, f.OnDown(MouseButton.Back, "chrome", false, true).Verdict);
        Assert.Equal(FilterVerdict.Pass, f.OnUp(MouseButton.Back, false).Verdict);
    }

    [Fact]
    public void Nothing_hides_the_click_without_sending_keys()
    {
        var f = Filter(("game", "Middle", "Nothing"));
        Assert.Equal(FilterVerdict.Swallow, f.OnDown(MouseButton.Middle, "game", false, true).Verdict);
        Assert.Equal(FilterVerdict.Swallow, f.OnUp(MouseButton.Middle, false).Verdict);
    }

    [Fact]
    public void Pausing_mid_click_still_hides_the_release_of_a_hidden_press()
    {
        var f = Filter(("*", "Forward", "Ctrl+Y"));
        f.OnDown(MouseButton.Forward, "notepad", false, true);
        f.Paused = true;
        Assert.Equal(FilterVerdict.Swallow, f.OnUp(MouseButton.Forward, false).Verdict);
        Assert.Equal(FilterVerdict.Pass, f.OnDown(MouseButton.Forward, "notepad", false, true).Verdict);
        Assert.Equal(FilterVerdict.Pass, f.OnUp(MouseButton.Forward, false).Verdict);
    }

    [Fact]
    public void Clicks_made_by_programs_are_never_touched()
    {
        var f = Filter(("*", "Back", "Nothing"));
        Assert.Equal(FilterVerdict.Pass, f.OnDown(MouseButton.Back, "notepad", injected: true, canSendKeys: true).Verdict);
        Assert.Equal(FilterVerdict.Pass, f.OnUp(MouseButton.Back, injected: true).Verdict);
    }

    [Fact]
    public void An_unknown_window_in_front_gets_the_click_as_usual()
    {
        var f = Filter(("*", "Back", "Nothing"));
        Assert.Equal(FilterVerdict.Pass, f.OnDown(MouseButton.Back, null, false, true).Verdict);
    }

    [Fact]
    public void A_shortcut_is_not_eaten_when_keys_cannot_reach_the_app()
    {
        var f = Filter(("regedit", "Back", "Alt+Left"), ("taskmgr", "Back", "Nothing"));
        Assert.Equal(FilterVerdict.Pass, f.OnDown(MouseButton.Back, "regedit", false, canSendKeys: false).Verdict);
        Assert.Equal(FilterVerdict.Pass, f.OnUp(MouseButton.Back, false).Verdict);
        // "Nothing" needs no keys, so it still works there.
        Assert.Equal(FilterVerdict.Swallow, f.OnDown(MouseButton.Back, "taskmgr", false, canSendKeys: false).Verdict);
    }

    [Fact]
    public void A_lost_release_does_not_leave_the_next_click_hidden()
    {
        var f = Filter(("photoshop", "Back", "Ctrl+Z"));
        f.OnDown(MouseButton.Back, "photoshop", false, true); // release never arrives
        Assert.Equal(FilterVerdict.Pass, f.OnDown(MouseButton.Back, "chrome", false, true).Verdict);
        Assert.Equal(FilterVerdict.Pass, f.OnUp(MouseButton.Back, false).Verdict);
    }

    [Fact]
    public void Each_button_keeps_its_own_state()
    {
        var f = Filter(("photoshop", "Back", "Ctrl+Z"));
        f.OnDown(MouseButton.Back, "photoshop", false, true);
        Assert.Equal(FilterVerdict.Pass, f.OnDown(MouseButton.Middle, "photoshop", false, true).Verdict);
        Assert.Equal(FilterVerdict.Pass, f.OnUp(MouseButton.Middle, false).Verdict);
        Assert.Equal(FilterVerdict.Swallow, f.OnUp(MouseButton.Back, false).Verdict);
    }

    [Fact]
    public void The_default_empty_rules_change_nothing()
    {
        var f = new ButtonFilter();
        foreach (var b in ButtonInfo.All)
        {
            Assert.Equal(FilterVerdict.Pass, f.OnDown(b, "notepad", false, true).Verdict);
            Assert.Equal(FilterVerdict.Pass, f.OnUp(b, false).Verdict);
        }
    }
}
