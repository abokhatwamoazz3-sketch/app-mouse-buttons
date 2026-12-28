# Contributing to app-mouse-buttons

The goal: **the extra mouse buttons do what you asked in the apps you named, and exactly what they always did everywhere else.** The second half matters as much as the first. A remapper that eats a click in the wrong app gets uninstalled.

## How the code is laid out

```
src/AppMouseButtons.Core/   every decision, with no Windows calls; builds and tests anywhere
  MouseButton.cs            the three buttons, and reading them from hook messages
  KeyChord.cs               "Ctrl+Shift+Z" <-> virtual keys, and the key presses that type it
  RuleAction.cs             shortcut / nothing / normal
  RulesConfig.cs            what rules.json holds
  RulesFile.cs              loading (never throws), tidying hand-edited values, saving
  RuleSet.cs                checked rules; app rule beats the "*" rule
  ButtonFilter.cs           per click: let through, hide, or hide and send keys
  AppName.cs                "C:\...\Chrome.exe" -> "chrome"
  StartupEntry.cs           the "Start with Windows" command
src/AppMouseButtons.App/    the Windows part: hook, tray icon, editor
  MouseHook.cs              the low-level mouse hook
  ForegroundApp.cs          which program owns the window in front
  KeySender.cs              SendInput
  Native.cs                 every Win32 call in one file
tests/AppMouseButtons.Core.Tests/
```

If a change can live in Core, put it there and test it. The App project should stay a thin layer.

## Two rules for the hook

1. **It must answer fast.** Windows drops a low-level hook that takes too long. Do no file, network or UI work in `MouseHook.OnMouse`; post it to the message loop instead.
2. **When in doubt, pass the click through.** Any exception, unknown app or unreadable file means "change nothing".

## Running the tests

```bash
dotnet test
```

Use made-up or well-known program names in tests (`photoshop`, `contoso-editor`), never anyone's real data.

## Style

- Keep user-facing text plain: say what happened and what to do.
- No new NuGet packages in the app. The tests use xUnit only.
- No network access, telemetry or logging to disk.
