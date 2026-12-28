# Good first issues

Small, self-contained pieces of work. Each one can be done and tested on its own.

1. **Match on the window under the cursor.** Rules now follow the window in front. Add an option to use the window under the mouse instead (`WindowFromPoint`), with the choice in `RulesConfig` and a test for how it's read.
2. **Wheel tilt.** Many mice tilt the wheel left and right (`WM_MOUSEHWHEEL`). Add `TiltLeft` and `TiltRight` buttons to `MouseButton` and `ButtonInfo.TryRead`, with tests.
3. **Hold actions.** Let a rule hold a key down while the button is held (for push-to-talk), sending key down on press and key up on release. The state lives in `ButtonFilter`; test it there.
4. **Pause hotkey.** A global hotkey that pauses and resumes, parsed with `KeyChord`.
5. **Import and export.** Buttons in the editor to save and load a rules file elsewhere, for sharing a set of rules for one app.
6. **Rule sets per app family.** Let one rule name several apps (`"App": "chrome|msedge|brave"`), split in `RuleSet`, with tests.
7. **Translate the editor.** Move the strings into a resource file so they can be translated.
