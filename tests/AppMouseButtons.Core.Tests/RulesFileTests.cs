using AppMouseButtons.Core;
using Xunit;

public class RulesFileTests
{
    [Fact]
    public void Broken_json_fails_safe_with_every_button_working_as_usual()
    {
        var r = RulesFile.Parse("{ \"Rules\": [ { \"App\": \"chrome\", ");
        Assert.True(r.Failed);
        Assert.Contains("not valid JSON", r.Error);
        var set = new RuleSet(r.Config);
        Assert.Null(set.Find("chrome", MouseButton.Back));
    }

    [Fact]
    public void A_file_from_a_newer_version_is_not_guessed_at()
    {
        var r = RulesFile.Parse("{ \"Version\": 7, \"Rules\": [ { \"App\": \"*\", \"Button\": \"Back\", \"Action\": \"Nothing\" } ] }");
        Assert.True(r.Failed);
        Assert.Contains("newer version", r.Error);
        Assert.False(new RuleSet(r.Config).Touches(MouseButton.Back));
    }

    [Fact]
    public void Hand_edited_values_are_tidied_on_load()
    {
        var json = """
        {
          // comments and trailing commas are fine
          "rules": [
            { "app": "C:\\Tools\\Photoshop.exe", "button": "mouse4", "action": " Ctrl+Z " },
          ],
        }
        """;
        var r = RulesFile.Parse(json);
        Assert.False(r.Failed, r.Error);
        var rule = Assert.Single(r.Config.Rules);
        Assert.Equal("photoshop", rule.App);
        Assert.Equal("Back", rule.Button);
        Assert.Equal("Ctrl+Z", rule.Action);
        Assert.Equal(RulesConfig.CurrentVersion, r.Config.Version);
    }

    [Fact]
    public void A_file_without_a_version_is_read_as_the_current_one()
    {
        var r = RulesFile.Parse("{ \"Rules\": [] }");
        Assert.False(r.Failed);
        Assert.Equal(RulesConfig.CurrentVersion, r.Config.Version);
    }

    [Fact]
    public void Lines_that_cannot_be_understood_are_kept_for_the_user_to_fix()
    {
        var r = RulesFile.Parse("{ \"Rules\": [ { \"App\": \"chrome\", \"Button\": \"Thumb9\", \"Action\": \"Ctrl+W\" } ] }");
        Assert.False(r.Failed);
        Assert.Equal("Thumb9", Assert.Single(r.Config.Rules).Button);
        Assert.Single(new RuleSet(r.Config).Problems);
    }

    [Fact]
    public void Save_then_load_round_trips()
    {
        var dir = Path.Combine(Path.GetTempPath(), "amb-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(dir, "rules.json");
            var c = new RulesConfig();
            c.Rules.AddRange(RulesConfig.Examples());
            RulesFile.Save(path, c);
            var back = RulesFile.Load(path);
            Assert.False(back.Failed);
            Assert.Equal(RulesFile.Serialize(c), RulesFile.Serialize(back.Config));
            Assert.False(File.Exists(path + ".tmp"));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void A_missing_file_is_created_empty_so_nothing_changes_until_you_add_a_rule()
    {
        var dir = Path.Combine(Path.GetTempPath(), "amb-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            var path = Path.Combine(dir, "rules.json");
            var r = RulesFile.Load(path);
            Assert.True(r.CreatedExample);
            Assert.Empty(r.Config.Rules);
            Assert.True(File.Exists(path));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void Saving_over_a_broken_file_keeps_a_copy_of_it()
    {
        var dir = Path.Combine(Path.GetTempPath(), "amb-test-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "rules.json");
            File.WriteAllText(path, "{ broken");
            Assert.True(RulesFile.Load(path).Failed);
            RulesFile.Save(path, new RulesConfig(), keepBrokenCopy: true);
            Assert.Equal("{ broken", File.ReadAllText(path + ".bad"));
            Assert.False(RulesFile.Load(path).Failed);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void The_examples_are_valid_rules()
    {
        var c = new RulesConfig();
        c.Rules.AddRange(RulesConfig.Examples());
        var set = new RuleSet(c);
        Assert.Empty(set.Problems);
        Assert.Equal("Ctrl+W", set.Find("chrome", MouseButton.Back)?.ToString());
    }

    [Theory]
    [InlineData("\"C:\\Apps\\app-mouse-buttons.exe\"", true)]
    [InlineData("C:\\Apps\\app-mouse-buttons.exe --quiet", true)]
    [InlineData("\"c:\\apps\\APP-MOUSE-BUTTONS.exe\"", true)]
    [InlineData("\"C:\\Other\\app-mouse-buttons.exe\"", false)]
    [InlineData("", false)]
    public void Startup_entry_recognises_this_exe(string command, bool expected) =>
        Assert.Equal(expected, StartupEntry.PointsAt(command, @"C:\Apps\app-mouse-buttons.exe"));
}
