using System.Diagnostics;
using AppMouseButtons.Core;

namespace AppMouseButtons.App;

/// <summary>The rules editor. Built in code, no designer files.</summary>
internal sealed class RulesForm : Form
{
    private readonly CheckBox _enabled = new() { Text = "Use these rules (untick to make every button work as usual)", AutoSize = true };
    private readonly ListView _list = new() { View = View.Details, FullRowSelect = true, HideSelection = false, Width = 560, Height = 200, MultiSelect = false };
    private readonly ComboBox _app = new() { DropDownStyle = ComboBoxStyle.DropDown, Width = 220 };
    private readonly ComboBox _button = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly RadioButton _sendRadio = new() { Text = "Send this shortcut:", AutoSize = true, Checked = true };
    private readonly RadioButton _nothingRadio = new() { Text = "Do nothing", AutoSize = true };
    private readonly RadioButton _normalRadio = new() { Text = "Work as usual (exception to an \"every app\" rule)", AutoSize = true };
    private readonly TextBox _shortcut = new() { Width = 160, ReadOnly = true, BackColor = SystemColors.Window };
    private readonly Label _message = new() { AutoSize = true, MaximumSize = new Size(560, 0) };

    public RulesConfig Result { get; private set; }

    public RulesForm(RulesConfig current, IReadOnlyList<string> problems, bool fileWasBroken)
    {
        Result = current;
        Text = "app-mouse-buttons: rules";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        AutoScaleMode = AutoScaleMode.Dpi;
        Padding = new Padding(12);
        KeyPreview = false;

        _enabled.Checked = current.Enabled;
        _list.Columns.Add("App", 160);
        _list.Columns.Add("Button", 170);
        _list.Columns.Add("Does", 210);
        foreach (var r in current.Rules) AddRow(r);

        _app.Items.Add("* (every app)");
        foreach (var name in RunningWindowApps()) _app.Items.Add(name);
        _app.Text = "";
        foreach (var b in ButtonInfo.All) _button.Items.Add(ButtonInfo.Describe(b));
        _button.SelectedIndex = 1;

        _shortcut.Text = "click here, then press keys";
        _shortcut.Enter += (_, _) => { if (!KeyChord.TryParse(_shortcut.Text, out _, out _)) _shortcut.Text = ""; };
        _shortcut.KeyDown += RecordShortcut;
        _shortcut.PreviewKeyDown += (_, e) => e.IsInputKey = true; // so Tab, arrows and Enter can be recorded too

        if (fileWasBroken)
            Say("rules.json couldn't be read, so this editor starts empty. Saving keeps the old file as rules.json.bad.", Color.Firebrick);
        else if (problems.Count > 0)
            Say("Skipped lines in rules.json (saving drops them):" + Environment.NewLine + string.Join(Environment.NewLine, problems), Color.Firebrick);
        else
            Say("The rule is checked against the app whose window is in front when you click.", SystemColors.GrayText);

        var add = new Button { Text = "Add / update rule", AutoSize = true };
        add.Click += (_, _) => AddOrUpdate();
        var remove = new Button { Text = "Remove selected", AutoSize = true };
        remove.Click += (_, _) => { foreach (ListViewItem i in _list.SelectedItems) _list.Items.Remove(i); };
        var examples = new Button { Text = "Add examples", AutoSize = true };
        examples.Click += (_, _) => { foreach (var r in RulesConfig.Examples()) Upsert(r); };
        _list.SelectedIndexChanged += (_, _) => LoadSelected();

        var shortcutRow = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0) };
        shortcutRow.Controls.Add(_sendRadio);
        shortcutRow.Controls.Add(_shortcut);

        var form = new TableLayoutPanel { ColumnCount = 2, AutoSize = true };
        void Row(string label, Control c)
        {
            form.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 12, 3) });
            form.Controls.Add(c);
        }
        Row("App (program name)", _app);
        Row("Button", _button);
        Row("When pressed", shortcutRow);
        Row("", _nothingRadio);
        Row("", _normalRadio);

        var editButtons = new FlowLayoutPanel { AutoSize = true };
        editButtons.Controls.AddRange(new Control[] { add, remove, examples });

        var ok = new Button { Text = "Save", DialogResult = DialogResult.None, AutoSize = true };
        ok.Click += (_, _) => { Result = Collect(); DialogResult = DialogResult.OK; Close(); };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        var bottom = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill };
        bottom.Controls.Add(cancel);
        bottom.Controls.Add(ok);
        CancelButton = cancel;

        var main = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill };
        main.Controls.Add(_enabled);
        main.Controls.Add(_list);
        main.Controls.Add(form);
        main.Controls.Add(editButtons);
        main.Controls.Add(_message);
        main.Controls.Add(bottom);
        Controls.Add(main);
    }

    private void Say(string text, Color color) { _message.Text = text; _message.ForeColor = color; }

    private void RecordShortcut(object? sender, KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;
        var key = (int)e.KeyCode;
        if (key is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5) return; // modifiers alone
        var mods = ChordModifiers.None;
        if (e.Control) mods |= ChordModifiers.Control;
        if (e.Alt) mods |= ChordModifiers.Alt;
        if (e.Shift) mods |= ChordModifiers.Shift;
        if ((Control.ModifierKeys & Keys.LWin) != 0 || (Control.ModifierKeys & Keys.RWin) != 0) mods |= ChordModifiers.Win;
        _shortcut.Text = new KeyChord(mods, key).ToString();
        _sendRadio.Checked = true;
    }

    private RuleEntry? FromInputs(out string error)
    {
        error = "";
        var appText = _app.Text.StartsWith('*') ? AppName.AnyApp : AppName.Normalize(_app.Text);
        if (appText.Length == 0) { error = "Type or pick an app first."; return null; }
        var button = ButtonInfo.All[Math.Max(0, _button.SelectedIndex)];
        string action;
        if (_nothingRadio.Checked) action = "Nothing";
        else if (_normalRadio.Checked) action = "Normal";
        else
        {
            if (!KeyChord.TryParse(_shortcut.Text, out var chord, out error)) { error = "Shortcut: " + error; return null; }
            action = chord.ToString();
        }
        return new RuleEntry { App = appText, Button = button.ToString(), Action = action };
    }

    private void AddOrUpdate()
    {
        var r = FromInputs(out var error);
        if (r is null) { Say(error, Color.Firebrick); return; }
        Upsert(r);
        Say($"In {(r.App == AppName.AnyApp ? "every app" : r.App)}, {r.Button} now {(RuleAction.TryParse(r.Action, out var a, out _) ? a.Describe() : r.Action)}. Press Save to use it.", SystemColors.ControlText);
    }

    private void Upsert(RuleEntry r)
    {
        foreach (ListViewItem item in _list.Items)
        {
            var old = (RuleEntry)item.Tag!;
            if (AppName.Normalize(old.App) == AppName.Normalize(r.App) && string.Equals(old.Button, r.Button, StringComparison.OrdinalIgnoreCase))
            {
                _list.Items.Remove(item);
                break;
            }
        }
        AddRow(r);
    }

    private void AddRow(RuleEntry r)
    {
        var buttonText = ButtonInfo.TryParse(r.Button, out var b) ? ButtonInfo.Describe(b) : r.Button + " (unknown)";
        var does = RuleAction.TryParse(r.Action, out var a, out _) ? a.Describe() : r.Action + " (not understood)";
        _list.Items.Add(new ListViewItem(new[] { r.App == AppName.AnyApp ? "* every app" : r.App, buttonText, does }) { Tag = r });
    }

    private void LoadSelected()
    {
        if (_list.SelectedItems.Count == 0) return;
        var r = (RuleEntry)_list.SelectedItems[0].Tag!;
        _app.Text = r.App == AppName.AnyApp ? "* (every app)" : r.App;
        if (ButtonInfo.TryParse(r.Button, out var b)) _button.SelectedIndex = (int)b;
        if (RuleAction.TryParse(r.Action, out var a, out _))
        {
            _nothingRadio.Checked = a.Kind == ActionKind.Nothing;
            _normalRadio.Checked = a.Kind == ActionKind.Normal;
            _sendRadio.Checked = a.Kind == ActionKind.Shortcut;
            if (a.Kind == ActionKind.Shortcut) _shortcut.Text = a.Chord.ToString();
        }
    }

    private RulesConfig Collect()
    {
        var c = new RulesConfig { Enabled = _enabled.Checked };
        foreach (ListViewItem item in _list.Items) c.Rules.Add((RuleEntry)item.Tag!);
        return c;
    }

    /// <summary>Program names of apps that have a window open, for the App drop-down.</summary>
    private static IEnumerable<string> RunningWindowApps()
    {
        var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in Process.GetProcesses())
        {
            try { if (p.MainWindowHandle != IntPtr.Zero) names.Add(AppName.Normalize(p.ProcessName)); }
            catch (Exception) { /* some system processes can't be read */ }
            finally { p.Dispose(); }
        }
        names.Remove("app-mouse-buttons");
        return names;
    }
}
