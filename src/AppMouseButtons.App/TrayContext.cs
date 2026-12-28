using System.Diagnostics;
using AppMouseButtons.Core;

namespace AppMouseButtons.App;

/// <summary>The tray icon and its menu. Owns the hook and stops it on exit.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private readonly string _rulesPath = RulesFile.DefaultPath();
    private readonly string _exePath = Environment.ProcessPath ?? Application.ExecutablePath;
    private readonly ButtonFilter _filter = new();
    private readonly MouseHook _hook;
    private readonly NotifyIcon _tray = new();
    private readonly Icon _onIcon = TrayIcons.Make(Color.FromArgb(30, 100, 200));
    private readonly Icon _offIcon = TrayIcons.Make(Color.Gray);
    private readonly ToolStripMenuItem _pauseItem = new("Pause");
    private readonly ToolStripMenuItem _startupItem = new("Start with Windows");
    private RulesConfig _config = new();
    private bool _fileBroken;
    private bool _warnedSendFailed;

    public TrayContext()
    {
        _hook = new MouseHook(_filter);
        _hook.Sent += OnSent;

        _pauseItem.Click += (_, _) => { _filter.Paused = !_filter.Paused; Refresh(); };
        _startupItem.Click += (_, _) => ToggleStartup();
        var menu = new ContextMenuStrip();
        menu.Items.Add("Edit rules...", null, (_, _) => ShowEditor());
        menu.Items.Add(_pauseItem);
        menu.Items.Add("Reload rules file", null, (_, _) => LoadRules(announce: true));
        menu.Items.Add("Open rules file", null, (_, _) => OpenRulesFile());
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        menu.Opening += (_, _) => _startupItem.Checked = StartupRegistry.IsEnabled(_exePath);
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowEditor();

        try { _hook.Start(); }
        catch (Exception e)
        {
            MessageBox.Show("app-mouse-buttons could not start: " + e.Message, "app-mouse-buttons", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _hook.Dispose();
            throw;
        }
        _tray.Visible = true;
        LoadRules(announce: false);
    }

    private void LoadRules(bool announce)
    {
        var result = RulesFile.Load(_rulesPath);
        _fileBroken = result.Failed;
        _config = result.Config;
        var set = new RuleSet(_config);
        _filter.Rules = set;
        Refresh();
        if (result.Failed)
            Balloon(result.Error + " Every mouse button works as usual until it's fixed. Open Edit rules to start over, or fix the file and choose Reload.", ToolTipIcon.Warning);
        else if (set.Problems.Count > 0)
            Balloon($"{set.Problems.Count} rule(s) were skipped: {set.Problems[0]} Open Edit rules to see them.", ToolTipIcon.Warning);
        else if (result.CreatedExample)
            Balloon("No rules yet, so every button works as usual. Double-click the mouse icon to add one.", ToolTipIcon.Info);
        else if (announce)
            Balloon($"Loaded {set.Count} rule(s).", ToolTipIcon.Info);
    }

    private void ShowEditor()
    {
        using var form = new RulesForm(_fileBroken ? new RulesConfig() : _config, new RuleSet(_config).Problems, _fileBroken);
        if (form.ShowDialog() != DialogResult.OK) return;
        try
        {
            RulesFile.Save(_rulesPath, form.Result, keepBrokenCopy: _fileBroken);
        }
        catch (Exception e)
        {
            MessageBox.Show("Could not save the rules: " + e.Message, "app-mouse-buttons");
            return;
        }
        LoadRules(announce: false);
    }

    private void OpenRulesFile()
    {
        try { Process.Start(new ProcessStartInfo("notepad.exe", "\"" + _rulesPath + "\"") { UseShellExecute = false }); }
        catch (Exception e) { MessageBox.Show("Could not open the file: " + e.Message, "app-mouse-buttons"); }
    }

    private void ToggleStartup()
    {
        try
        {
            if (StartupRegistry.IsEnabled(_exePath)) StartupRegistry.Disable();
            else StartupRegistry.Enable(_exePath);
        }
        catch (Exception e) { MessageBox.Show("Could not change the startup setting: " + e.Message, "app-mouse-buttons"); }
    }

    private void OnSent(KeyChord chord, bool ok)
    {
        if (ok || _warnedSendFailed) return;
        _warnedSendFailed = true;
        Balloon($"Windows did not accept the shortcut {chord}. Another program may be blocking typed input.", ToolTipIcon.Warning);
    }

    private void Balloon(string text, ToolTipIcon icon) => _tray.ShowBalloonTip(6000, "app-mouse-buttons", text, icon);

    private void Refresh()
    {
        var active = !_filter.Paused && _filter.Rules.Enabled && !_fileBroken;
        _tray.Icon = active ? _onIcon : _offIcon;
        _pauseItem.Text = _filter.Paused ? "Resume" : "Pause";
        var state = _fileBroken ? "rules file has a problem" : _filter.Paused ? "paused" : !_filter.Rules.Enabled ? "off" : $"{_filter.Rules.Count} rule(s) on";
        var tip = "app-mouse-buttons: " + state;
        _tray.Text = tip.Length > 63 ? tip[..63] : tip; // tray tooltips stop at 63 characters
    }

    protected override void ExitThreadCore()
    {
        _hook.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _onIcon.Dispose();
        _offIcon.Dispose();
        base.ExitThreadCore();
    }
}
