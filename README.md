# app-mouse-buttons

**Give your mouse's side buttons and wheel click a different job in each app.**

Your mouse has Back and Forward buttons on the side. In a browser they go back and forward, and in most other apps they do nothing at all. app-mouse-buttons is a small tray app that lets you say, per app: in Photoshop, Back is Undo and Forward is Redo; in Chrome, Back closes the tab; in a game, the middle button does nothing. Everywhere you didn't set a rule, the buttons work exactly as before.

It answers a request that has been open since 2020 with over 100 votes: [PowerToys #1475](https://github.com/microsoft/PowerToys/issues/1475).

## Download

Get `app-mouse-buttons-windows.zip` from the [latest release](https://github.com/abokhatwamoazz3-sketch/app-mouse-buttons/releases/latest), unzip it anywhere, and double-click `Start.bat`. Nothing to install: .NET is built into the .exe.

## How to use it

1. Start it. A mouse icon appears in the tray (next to the clock). It starts with no rules, so nothing changes yet.
2. Double-click the icon to open the rules.
3. Pick the app from the list of open apps, or type its program name (`photoshop`, `chrome`, `code`). Pick `* (every app)` to set a rule for all apps.
4. Pick the button: Middle, Back or Forward.
5. Choose what it does: click in the shortcut box and press the keys (for example `Ctrl+Z`), or choose **Do nothing**.
6. Press **Add / update rule**, then **Save**. The rule works at once.

**Add examples** fills in three rules to show how it works: Back = `Ctrl+Z` and Forward = `Ctrl+Shift+Z` in Photoshop, and Back = `Ctrl+W` in Chrome.

## How it decides

When you press the middle or a side button, app-mouse-buttons looks at the app whose window is **in front** (the one your keys go to), then:

1. If you set a rule for that app and that button, it uses it.
2. Otherwise, if you set a `*` rule for that button, it uses that.
3. Otherwise the click goes through untouched.

A rule can **send a shortcut**, **do nothing** (the app never sees the click), or **work as usual**. "Work as usual" is for exceptions: say `*` Middle = Do nothing, but Firefox Middle = work as usual.

The left and right buttons, the wheel and mouse movement are never changed.

## Safe by design

- **A broken rules file never blocks your mouse.** If `rules.json` can't be read, every button works as usual and a tray message says what's wrong. Fix the file and choose **Reload rules file**, or open the editor to start over (the old file is kept as `rules.json.bad`).
- **Lines it doesn't understand are skipped, not guessed.** The tray tells you how many, and the editor lists them.
- **A press and its release are always treated together.** If the press was hidden, so is the release, so no app sees half a click, even if you pause in between.
- **Clicks made by other programs are left alone.** Only your own clicks are remapped.
- **Apps running as administrator.** Windows doesn't let a normal app type into an app running as administrator. In such an app, a shortcut rule lets the click through instead of eating it and sending keys that can't arrive. ("Do nothing" rules still work there.) Run app-mouse-buttons as administrator if you want shortcut rules in those apps too.
- **Nothing is recorded or sent anywhere.** The app makes no network connections and keeps no log.

## Rules file

The editor writes `%APPDATA%\app-mouse-buttons\rules.json`. You can also edit it by hand (**Open rules file** in the tray menu), then choose **Reload rules file**:

```json
{
  "Version": 1,
  "Enabled": true,
  "Rules": [
    { "App": "photoshop", "Button": "Back", "Action": "Ctrl+Z" },
    { "App": "photoshop", "Button": "Forward", "Action": "Ctrl+Shift+Z" },
    { "App": "chrome", "Button": "Back", "Action": "Ctrl+W" },
    { "App": "*", "Button": "Middle", "Action": "Nothing" },
    { "App": "firefox", "Button": "Middle", "Action": "Normal" }
  ]
}
```

- **App**: the program name as Task Manager > Details shows it, with or without `.exe`, any case. A full path is cut down to the name. `*` means every app.
- **Button**: `Middle`, `Back` or `Forward`. `X1`/`Mouse4` and `X2`/`Mouse5` also work.
- **Action**: a shortcut like `Ctrl+Shift+T`, `Alt+Left`, `F5`, `VolumeUp`, `MediaPlayPause`; or `Nothing`; or `Normal`.
- **Enabled**: `false` keeps the app running with every button working as usual.

Comments and trailing commas are allowed in the file.

## Limits

- **It hasn't been tried on real Windows yet.** The rules, the file handling and the click logic are tested automatically (66 tests), and the app builds for Windows on every change, but the first version has not been run by a person on a real PC. Please report what you find.
- **Mouse software that remaps buttons itself** (Logitech Options, Razer Synapse and similar) may change the buttons before Windows sees them. If a rule seems to do nothing, check that the mouse software leaves that button as Back, Forward or Middle.
- **Games that read the mouse directly** (raw input) may still see the original click.
- **Keys you hold while clicking** are added to the shortcut: holding Shift while pressing a Ctrl+Z button sends Ctrl+Shift+Z.
- **The rule follows the window in front**, not the one under the cursor. Click into a window first if they differ.

## Build from source

You need Windows 10 or 11 and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/abokhatwamoazz3-sketch/app-mouse-buttons
cd app-mouse-buttons
dotnet run --project src/AppMouseButtons.App
```

Every push also builds the app on GitHub Actions; download it from the run's artifacts.

```bash
dotnet test     # rules, shortcuts, the click filter and the rules file; runs on Windows, macOS and Linux
dotnet build    # the whole app; also builds on Linux thanks to EnableWindowsTargeting
```

See [CONTRIBUTING.md](CONTRIBUTING.md) and the [good first issues](docs/GOOD_FIRST_ISSUES.md).

## Removing it

1. Untick **Start with Windows** in the tray menu. This deletes the one value the app adds, `app-mouse-buttons` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
2. Choose **Exit**. The hook goes with it and every button is back to normal.
3. Delete the program folder and `%APPDATA%\app-mouse-buttons`.

## License

MIT
