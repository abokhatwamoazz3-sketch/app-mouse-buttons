# Changelog

## 0.1.0 (first release)

- Remaps the middle button and the two side buttons (Back and Forward) per app: send a shortcut, do nothing, or work as usual.
- One "every app" rule per button, with per-app exceptions.
- Rules editor in the tray: pick a running app or type its name, pick the button, press the shortcut to record it.
- Rules stored in `%APPDATA%\app-mouse-buttons\rules.json`, readable and editable by hand.
- A broken rules file never blocks a click: every button works as usual and the tray says why.
- Clicks made by other programs, and clicks in apps it can't type into (apps running as administrator), are left alone.
- Pause from the tray. Start with Windows.
