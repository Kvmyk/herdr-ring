# Checks on a real device

Automatic tests cover the logic. These need a Logitech device, Options+ and the Herdr app. Repeat them before a release and write down the result.

The log is `%LOCALAPPDATA%\Logi\LogiPluginService\Logs\plugin_logs\HerdrRing.log`.

| # | Do | Expected | Last result |
|---|---|---|---|
| 1 | Open the ring in Herdr | The ring is there without any setup. Dark discs fill the buttons, no square corners or light band | 2026-12-27: works, the user confirmed (MX Master 4) |
| 2 | Click an agent, a project and a mod in their folders | Herdr shows each of them | 2026-12-27: an agent and a mod opened in 0.5 to 0.9 s (log); a project not checked |
| 3 | Click New terminal, Changes, Command palette, and Claude Code in New agent | A terminal tab, the changes view, the palette, an agent tab | 2026-12-27: New terminal, Changes and Claude Code worked in 0.5 to 0.6 s (log); Command palette not checked |
| 4 | Add Herdr and a mod to the ordinary ring, click them from another app | Both are offered in Options+ and work | not checked |
| 5 | Quit Herdr, click the mod in the ordinary ring | "Starting Herdr…", then Herdr with the mod open | not checked |
| 6 | Add Mod in a project, choose both, quit Herdr, click | Herdr opens that project with the mod | not checked |
| 7 | A button placed with version 0.1.0 | Still works as Waiting for you | not checked |
| 8 | Let two agents wait | The number is 2, a click opens the one waiting longer | not checked |
| 9 | Let one agent stop and wait | One vibration | not checked |
| 10 | Quit Herdr while an agent waits, start it again | No vibration, the state returns | not checked |
| 11 | Install a mod while the plugin runs | It appears in Mods within a few seconds and in the Options+ list | not checked |
| 12 | Remove a mod that is on a ring | Its button turns grey and says so | not checked |
| 13 | Install from `HerdrRing.lplug4` without the development link, repeat 1, 4 and 5 | The same results | not checked |
| 14 | Uninstall as the README says | The ring and the plugin are gone | not checked |
