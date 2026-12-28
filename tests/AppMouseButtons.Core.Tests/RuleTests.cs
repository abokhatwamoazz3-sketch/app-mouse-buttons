using AppMouseButtons.Core;
using Xunit;

public class RuleTests
{
    private static RuleSet Rules(params (string App, string Button, string Action)[] rules)
    {
        var c = new RulesConfig();
        foreach (var (a, b, x) in rules) c.Rules.Add(new RuleEntry { App = a, Button = b, Action = x });
        return new RuleSet(c);
    }

    [Theory]
    [InlineData(@"C:\Program Files\Google\Chrome\Application\chrome.exe", "chrome")]
    [InlineData("Photoshop.EXE", "photoshop")]
    [InlineData("  \"Code.exe\" ", "code")]
    [InlineData("*", "*")]
    [InlineData("", "")]
    public void App_names_are_reduced_to_the_program_name(string input, string expected) =>
        Assert.Equal(expected, AppName.Normalize(input));

    [Fact]
    public void Matches_the_app_ignoring_case_and_exe()
    {
        var r = Rules(("Photoshop.exe", "Back", "Ctrl+Z"));
        Assert.Equal("Ctrl+Z", r.Find("PHOTOSHOP", MouseButton.Back)?.ToString());
        Assert.Null(r.Find("photoshop", MouseButton.Forward));
        Assert.Null(r.Find("chrome", MouseButton.Back));
    }

    [Fact]
    public void An_app_rule_beats_the_every_app_rule()
    {
        var r = Rules(("*", "Back", "Alt+Left"), ("chrome", "Back", "Ctrl+W"));
        Assert.Equal("Ctrl+W", r.Find("chrome", MouseButton.Back)?.ToString());
        Assert.Equal("Alt+Left", r.Find("notepad", MouseButton.Back)?.ToString());
    }

    [Fact]
    public void Normal_lets_one_app_opt_out_of_the_every_app_rule()
    {
        var r = Rules(("*", "Middle", "Nothing"), ("firefox", "Middle", "Normal"));
        Assert.Null(r.Find("firefox", MouseButton.Middle));
        Assert.Equal(ActionKind.Nothing, r.Find("notepad", MouseButton.Middle)?.Kind);
    }

    [Fact]
    public void A_switched_off_file_changes_nothing()
    {
        var c = new RulesConfig { Enabled = false };
        c.Rules.Add(new RuleEntry { App = "*", Button = "Back", Action = "Nothing" });
        var r = new RuleSet(c);
        Assert.Null(r.Find("notepad", MouseButton.Back));
        Assert.False(r.Touches(MouseButton.Back));
    }

    [Fact]
    public void Bad_lines_are_skipped_and_reported_while_good_lines_still_work()
    {
        var r = Rules(("chrome", "Thumb9", "Ctrl+W"), ("chrome", "Back", "Ctrl+Banana"), ("", "Back", "Ctrl+W"), ("code", "X2", "Ctrl+Tab"));
        Assert.Equal(1, r.Count);
        Assert.Equal(3, r.Problems.Count);
        Assert.Contains("Thumb9", r.Problems[0]);
        Assert.Contains("Banana", r.Problems[1]);
        Assert.Contains("no app name", r.Problems[2]);
        Assert.Equal("Ctrl+Tab", r.Find("code", MouseButton.Forward)?.ToString());
    }

    [Fact]
    public void A_repeated_rule_is_reported_and_the_later_one_wins()
    {
        var r = Rules(("chrome", "Back", "Ctrl+W"), ("Chrome.exe", "x1", "Ctrl+T"));
        Assert.Single(r.Problems);
        Assert.Equal("Ctrl+T", r.Find("chrome", MouseButton.Back)?.ToString());
    }

    [Theory]
    [InlineData("Mouse4", MouseButton.Back)]
    [InlineData("XButton2", MouseButton.Forward)]
    [InlineData("wheel click", MouseButton.Middle)]
    public void Button_names_people_use_are_understood(string text, MouseButton expected)
    {
        Assert.True(ButtonInfo.TryParse(text, out var b));
        Assert.Equal(expected, b);
    }

    [Theory]
    [InlineData(0x020B, 0x00010000u, MouseButton.Back, true)]
    [InlineData(0x020C, 0x00020000u, MouseButton.Forward, false)]
    [InlineData(0x0207, 0u, MouseButton.Middle, true)]
    [InlineData(0x0208, 0u, MouseButton.Middle, false)]
    public void Reads_low_level_hook_messages(int msg, uint data, MouseButton button, bool down)
    {
        Assert.True(ButtonInfo.TryRead(msg, data, out var b, out var d));
        Assert.Equal(button, b);
        Assert.Equal(down, d);
    }

    [Theory]
    [InlineData(0x0201)] // left down
    [InlineData(0x0204)] // right down
    [InlineData(0x020A)] // wheel
    [InlineData(0x0200)] // move
    public void Ignores_left_right_wheel_and_moves(int msg) =>
        Assert.False(ButtonInfo.TryRead(msg, 0, out _, out _));

    [Fact]
    public void Ignores_an_unknown_side_button_number() =>
        Assert.False(ButtonInfo.TryRead(0x020B, 0x00030000u, out _, out _));
}
