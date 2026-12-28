using System.Text.Json;

namespace AppMouseButtons.Core;

/// <summary>What happened when the rules file was read.</summary>
public sealed record LoadResult(RulesConfig Config, string? Error, bool CreatedExample)
{
    /// <summary>True when the file couldn't be used at all. Every button then works as usual.</summary>
    public bool Failed => Error is not null;
}

/// <summary>Reads and writes rules.json. Reading never throws: a bad file means "change nothing".</summary>
public static class RulesFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static string DefaultPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "app-mouse-buttons", "rules.json");

    /// <summary>Parses the text of a rules file and tidies hand-edited values.</summary>
    public static LoadResult Parse(string text)
    {
        RulesConfig? config;
        try { config = JsonSerializer.Deserialize<RulesConfig>(text, Options); }
        catch (JsonException e)
        {
            var where = e.LineNumber is long l ? $" (line {l + 1})" : "";
            return new LoadResult(Disabled(), "rules.json is not valid JSON" + where + ".", false);
        }
        if (config is null) return new LoadResult(Disabled(), "rules.json is empty.", false);
        if (config.Version > RulesConfig.CurrentVersion)
            return new LoadResult(Disabled(),
                $"rules.json was written by a newer version of app-mouse-buttons (file version {config.Version}). Update the app to use it.", false);
        return new LoadResult(Upgrade(config), null, false);
    }

    /// <summary>Brings an older or hand-written file to the current shape: version number set,
    /// app names reduced to the program name, button names spelled the standard way.
    /// Lines that can't be understood are left as they are, so RuleSet can report them.</summary>
    public static RulesConfig Upgrade(RulesConfig config)
    {
        var rules = new List<RuleEntry>();
        foreach (var r in config.Rules ?? new List<RuleEntry>())
        {
            if (r is null) continue;
            var button = ButtonInfo.TryParse(r.Button, out var b) ? b.ToString() : r.Button;
            rules.Add(new RuleEntry { App = AppName.Normalize(r.App), Button = button, Action = (r.Action ?? "").Trim() });
        }
        return new RulesConfig { Version = RulesConfig.CurrentVersion, Enabled = config.Enabled, Rules = rules };
    }

    /// <summary>Loads from disk. A missing file is created with no rules, so nothing changes until you add one.</summary>
    public static LoadResult Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                var empty = new RulesConfig();
                Save(path, empty);
                return new LoadResult(empty, null, true);
            }
            return Parse(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new LoadResult(Disabled(), "rules.json could not be read: " + e.Message, false);
        }
    }

    public static string Serialize(RulesConfig config) => JsonSerializer.Serialize(Upgrade(config), Options);

    /// <summary>Writes through a temp file so a crash never leaves half a file.
    /// When the file on disk was unreadable, a copy is kept as rules.json.bad first.</summary>
    public static void Save(string path, RulesConfig config, bool keepBrokenCopy = false)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        if (keepBrokenCopy && File.Exists(path)) File.Copy(path, path + ".bad", overwrite: true);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, Serialize(config));
        File.Move(tmp, path, overwrite: true);
    }

    private static RulesConfig Disabled() => new() { Enabled = false };
}
