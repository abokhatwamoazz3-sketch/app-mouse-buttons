using AppMouseButtons.Core;
using Xunit;

public class KeyChordTests
{
    [Theory]
    [InlineData("Ctrl+W", "Ctrl+W")]
    [InlineData("ctrl + shift + z", "Ctrl+Shift+Z")]
    [InlineData("Shift+Ctrl+Z", "Ctrl+Shift+Z")]
    [InlineData("F5", "F5")]
    [InlineData("Alt+Left", "Alt+Left")]
    [InlineData("Escape", "Esc")]
    [InlineData("VolumeUp", "VolumeUp")]
    [InlineData("Win+Tab", "Win+Tab")]
    [InlineData("Ctrl++", "Ctrl+Equals")]
    [InlineData("Ctrl+-", "Ctrl+Minus")]
    [InlineData("Ctrl+0x7B", "Ctrl+F12")]
    public void Parses_and_formats_the_same_way_every_time(string input, string expected)
    {
        Assert.True(KeyChord.TryParse(input, out var chord, out var error), error);
        Assert.Equal(expected, chord.ToString());
        Assert.True(KeyChord.TryParse(chord.ToString(), out var again, out _));
        Assert.Equal(chord, again);
    }

    [Theory]
    [InlineData("", "empty")]
    [InlineData("Ctrl", "Add a key")]
    [InlineData("Ctrl+Shift", "Add a key")]
    [InlineData("Ctrl+W+Q", "extra")]
    [InlineData("Ctrl+Banana", "not a key name")]
    [InlineData("Ctrl+0xZZ", "not a key name")]
    public void Explains_what_is_wrong(string input, string fragment)
    {
        Assert.False(KeyChord.TryParse(input, out _, out var error));
        Assert.Contains(fragment, error);
    }

    [Fact]
    public void Strokes_press_modifiers_first_and_release_them_last_in_reverse()
    {
        Assert.True(KeyChord.TryParse("Ctrl+Shift+T", out var c, out _));
        var s = c.ToStrokes();
        Assert.Equal(new[]
        {
            new KeyStroke(0x11, false, false), new KeyStroke(0x10, false, false),
            new KeyStroke('T', false, false), new KeyStroke('T', true, false),
            new KeyStroke(0x10, true, false), new KeyStroke(0x11, true, false),
        }, s);
    }

    [Fact]
    public void Arrow_and_media_keys_are_sent_as_extended_keys()
    {
        Assert.True(KeyChord.TryParse("Alt+Left", out var c, out _));
        Assert.Contains(new KeyStroke(0x25, false, true), c.ToStrokes());
        Assert.True(KeyChord.IsExtended(0xB3)); // play/pause
        Assert.False(KeyChord.IsExtended('A'));
        Assert.False(KeyChord.IsExtended(0x60)); // Num0 is the number pad key, not extended
    }
}
