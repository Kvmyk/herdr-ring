# Herdr Ring Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn the one-button prototype into a full Actions Ring for the Herdr app, with a ring of its own, launching from any app, and generic support for mods.

**Architecture:** `HerdrRing.Core` holds everything that is not Logitech: reading Herdr, one shared state, the actions, and the button drawings as SVG text. `HerdrRingPlugin` only maps buttons to Core and turns SVG into bitmaps. A small tool builds the ring layout file (`.lp5`) that ships in the package.

**Tech Stack:** .NET 10, C#, LogiPluginApi 6.x, xunit, SkiaSharp + Svg.Skia (layout tool only), LogiPluginTool 6.5, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-27-herdr-ring-design.md` (Polish)

**Reference:** `docs/superpowers/reference/`: `art.cs.txt` (approved drawings, exact values), `look.png` (what they must look like), `layout-lp5.json` (working `.lp5` contents), `herdr-logo-path.txt`.

## Global Constraints

- Logi Plugin Service 6.4 or newer, .NET 10, only `PluginApi` in the plugin; no undocumented APIs.
- License MIT. No "Logi" in the name. Package description at most 120 characters.
- No mod is named in code, layout or package. The word "foreman" does not occur under `src/` or `tools/`.
- Windows only for now. OS-specific code stays in `HerdrWindow`, `HerdrPaths` and `HerdrClient`.
- Live buttons are returned as bitmaps, never as vector images: the service shrinks vectors to 32 of 48 px.
- Limits: Herdr start 30 s, any other command 5 s. A failure shows for 3 s.
- Polling: agents every 1 s, projects and mods every 3 s.
- UI text: English, Polish when the system UI language is Polish.
- Keep the plugin name `HerdrRing` and the class name `NextBlockedAgentCommand`: buttons users already placed are bound to them.
- Numbers inside SVG are formatted with the invariant culture.
- Work on a branch, not on `main`. Push only when the user asks.

## Review Focus

1. The Herdr window is closed but its agents still run (`hc` keeps them alive): a waiting agent still shows, and a click starts Herdr and opens that agent. (Task 5, Task 6)
2. The list changes between drawing a slot and clicking it: the click opens what the button showed. (Task 8)
3. A recent project whose folder no longer exists: it is not listed. (Task 3)
4. `installed.json` is missing or broken: no mods are listed, instead of all shipped ones appearing as the user's. (Task 3)
5. The saved project file is broken or empty: the plugin starts with no projects and rewrites it. (Task 4)

## File Structure

| File | Responsibility |
|---|---|
| `src/HerdrRing.Core/HerdrPaths.cs` | Where Herdr keeps its program, mods and icons |
| `src/HerdrRing.Core/HerdrCli.cs` | Runs `herdr-app` and reads its answers (`IHerdrCli`) |
| `src/HerdrRing.Core/Project.cs` | Project record, parsing `ls`, names and initials |
| `src/HerdrRing.Core/ModCatalog.cs` | Mods the user installed |
| `src/HerdrRing.Core/ProjectStore.cs` | Last known projects on disk |
| `src/HerdrRing.Core/HerdrState.cs` | Polling and the current snapshot (replaces `HerdrMonitor.cs`) |
| `src/HerdrRing.Core/HerdrActions.cs` | Everything a click can do (replaces `HerdrApp.cs`) |
| `src/HerdrRing.Core/RingArt.cs`, `LogoReader.cs` | Button drawings as SVG |
| `src/HerdrRing.Core/Texts.cs` | English and Polish text |
| `src/HerdrRingPlugin/Commands/*.cs` | One file per button kind |
| `tools/HerdrRing.Layout/` | Builds `package/profiles/DefaultProfile72.lp5` |
| `.github/workflows/ci.yml`, `release.yml` | Tests, package, release |

---

### Task 1: Check the test plugin on the real ring

Needs the user and the mouse. The results decide details of Tasks 8 to 10, so they come first.

**Files:**
- Modify: `WYNIKI.md` (new section "Kółko: próby na urządzeniu")

- [ ] **Step 1:** Ask the user to click **Restart Logi Plugin Service** in Options+ and approve **Herdr Pilot (test)**. Confirm `PILOT loaded` with a new time in `%LOCALAPPDATA%\Logi\LogiPluginService\Logs\plugin_logs\HerdrPilot.log`.
- [ ] **Step 2:** Go through the checks with the user, one at a time, reading the log after each:

| # | Check | Pass | If it fails |
|---|---|---|---|
| 1 | Look at the ring in Herdr | Dark discs fill the whole button, no light band, no square corners | Corners show: give `RingArt.Disc` a circle instead of a full square, then recheck. Light band: stop and tell the user |
| 2 | Click an agent, a project and a mod in their folders | Log has `clicked` and `done` | Fix before Task 8 |
| 3 | Click New terminal, Changes, Claude Code in New agent | A new shell tab, the changes view, an agent tab | `--argv` cannot start `claude`: use `["cmd","/c","claude"]` in Task 6 |
| 4 | Add Herdr and a mod to the ordinary ring | Both are offered and work from another app | Stop: linking the plugin to an app and the ordinary ring exclude each other, the user must choose |
| 5 | Quit Herdr, click the mod in the ordinary ring | Log has `cold start ready` and then `done` | Record the error, adjust the waiting in Task 6 |

- [ ] **Step 3:** Write the five results into `WYNIKI.md`, including the measured cold start time.
- [ ] **Step 4:** Commit: `git add WYNIKI.md docs && git commit -m "Record ring checks and add the design"`

---

### Task 2: Run and read herdr-app

**Files:**
- Create: `src/HerdrRing.Core/HerdrPaths.cs`, `src/HerdrRing.Core/HerdrCli.cs`
- Test: `tests/HerdrRing.Tests/HerdrCliTests.cs`

**Interfaces:**
- Produces:
  - `static class HerdrPaths { string AppExe; string Home; string Mods; string Icons; string InstalledJson; }` (`Home` is `HERDR_APP_HOME`, else `~/.config/herdr-app`; `AppExe` as in today's `HerdrApp.ExePath`)
  - `sealed record CliResult(int Code, string Text)`
  - `interface IHerdrCli { bool IsInstalled { get; } bool IsRunning { get; } void Launch(); Task<CliResult> RunAsync(params string[] args); }`
  - `sealed class HerdrCli(string? exe = null, TimeSpan? timeout = null) : IHerdrCli`
  - `static class HerdrStatus { static (string? Space, IReadOnlyList<string> Overlays) Parse(string json); }`

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public async Task Returns_code_and_output()
{
    var r = await new HerdrCli("cmd.exe").RunAsync("/c", "echo hello& exit 3");
    Assert.Equal((3, "hello"), (r.Code, r.Text.Trim()));
}

[Fact] public async Task Slow_command_is_killed_and_reported()
{
    var r = await new HerdrCli("ping.exe", TimeSpan.FromMilliseconds(300)).RunAsync("-n", "10", "127.0.0.1");
    Assert.Equal(-1, r.Code);
    Assert.Contains("did not answer", r.Text);
}

[Fact] public async Task Missing_program_is_reported()
{
    var cli = new HerdrCli(@"C:\none\herdr-app.exe");
    Assert.False(cli.IsInstalled);
    Assert.Equal(-1, (await cli.RunAsync("ls")).Code);
}

[Fact] public void Reads_space_and_overlays()
{
    var s = HerdrStatus.Parse("""{"space":"sp1","overlays":[{"mod":"notes"},"palette"]}""");
    Assert.Equal("sp1", s.Space);
    Assert.Equal(2, s.Overlays.Count);
    Assert.Contains("notes", s.Overlays[0]);
}
```

- [ ] **Step 2:** Run `dotnet test tests/HerdrRing.Tests --filter HerdrCliTests`. Expected: build fails, `HerdrCli` not found.
- [ ] **Step 3:** Implement. Overlay entries are kept as raw JSON text because their shape is not documented; callers look for the quoted mod name. `IsRunning` means a `herdr-app` process with a main window exists. Read UTF-8 output.
- [ ] **Step 4:** Run the same command. Expected: 4 passed.
- [ ] **Step 5:** Commit `"Run herdr-app commands with a time limit"`.

---

### Task 3: Projects and mods

**Files:**
- Create: `src/HerdrRing.Core/Project.cs`, `src/HerdrRing.Core/ModCatalog.cs`
- Test: `tests/HerdrRing.Tests/ProjectTests.cs`, `tests/HerdrRing.Tests/ModCatalogTests.cs`

**Interfaces:**
- Produces:
  - `sealed record Project(string? Id, string Name, string Folder, bool Active = false)` with `bool IsOpen => Id is not null`, `string ShortName`, `string Initials`
  - `static IReadOnlyList<Project> Project.ParseList(string lsJson, Func<string, bool>? folderExists = null)`
  - `static string Initials.Of(string name)` (two upper-case characters: first letters of the first two words split on space `-` `_` `.`, else the first two letters)
  - `sealed record Mod(string Name, string Title, string? LogoPath)`
  - `static IReadOnlyList<Mod> ModCatalog.Read(string modsFolder, string installedJson)`

- [ ] **Step 1: Write the failing tests** (temp folders, no real Herdr data)

```csharp
// ParseList: input has spaces a (inactive), b (active), r (machine "server"), and recent: b's folder again with a trailing slash, c, gone
Assert.Equal(["b", "a", "c"], projects.Select(p => p.Name));       // active first, open before recent, no duplicates, no remote
Assert.Equal([true, true, false], projects.Select(p => p.IsOpen));
Assert.DoesNotContain(projects, p => p.Name == "gone");            // folderExists returned false

Assert.Equal("kubak", new Project(null, @"C:\Users\kubak", @"C:\Users\kubak").ShortName);
Assert.Equal("HM", Initials.Of("herdr-mx"));
Assert.Equal("BL", Initials.Of("blog"));
Assert.Equal("X", Initials.Of("x"));

// ModCatalog: mods/ has "zeta" (mod.json title "Zeta Tool", logo.svg + icon.svg), "alpha" (alpha.svg, broken mod.json), "files" (shipped)
Assert.Equal(["alpha", "zeta"], mods.Select(m => m.Name));
Assert.Equal(["alpha", "Zeta Tool"], mods.Select(m => m.Title));
Assert.EndsWith("logo.svg", mods[1].LogoPath);
Assert.EndsWith("alpha.svg", mods[0].LogoPath);
Assert.Empty(ModCatalog.Read(modsFolder, missingFile));            // also for a file containing "{"
Assert.Empty(ModCatalog.Read(missingFolder, installedJson));
```

- [ ] **Step 2:** Run with `--filter "ProjectTests|ModCatalogTests"`. Expected: build fails.
- [ ] **Step 3:** Implement. Compare folders without trailing slashes and ignoring case. Skip mod folders whose name has characters other than letters, digits, `-`, `_`, `.`: the name goes to a command line.
- [ ] **Step 4:** Run again. Expected: all pass.
- [ ] **Step 5:** Commit `"Read projects and installed mods"`.

---

### Task 4: Remember projects while Herdr is off

**Files:**
- Create: `src/HerdrRing.Core/ProjectStore.cs`
- Test: `tests/HerdrRing.Tests/ProjectStoreTests.cs`

**Interfaces:**
- Consumes: `Project`
- Produces: `sealed class ProjectStore(string file) { IReadOnlyList<Project> Load(); void Save(IReadOnlyList<Project> projects); }`

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void Keeps_order_and_marks_everything_closed()   // ids are only valid while Herdr runs
{
    store.Save([new("sp1", "b", @"C:\b", true), new(null, "c", @"C:\c")]);
    Assert.Equal([new Project(null, "b", @"C:\b"), new Project(null, "c", @"C:\c")], new ProjectStore(file).Load());
}

[Theory] [InlineData("")] [InlineData("{")] [InlineData("null")]
public void Broken_file_means_no_projects(string content) { File.WriteAllText(file, content); Assert.Empty(store.Load()); }

[Fact] public void Missing_folder_is_created() { new ProjectStore(Path.Combine(dir, "new", "p.json")).Save([]); Assert.True(File.Exists(Path.Combine(dir, "new", "p.json"))); }
```

- [ ] **Step 2:** Run with `--filter ProjectStoreTests`. Expected: build fails.
- [ ] **Step 3:** Implement as JSON. Write to `<file>.tmp`, then move over the old file. Skip writing when nothing changed.
- [ ] **Step 4:** Run again. Expected: 5 passed.
- [ ] **Step 5:** Commit `"Remember projects between runs"`.

---

### Task 5: One shared state

**Files:**
- Create: `src/HerdrRing.Core/HerdrState.cs`
- Modify: `src/HerdrRing.Core/RingView.cs`, `src/HerdrRing.Console/Program.cs`, `src/HerdrRingPlugin/HerdrRingPlugin.cs`, `src/HerdrRingPlugin/NextBlockedAgentCommand.cs`
- Delete: `src/HerdrRing.Core/HerdrMonitor.cs`
- Test: `tests/HerdrRing.Tests/HerdrStateTests.cs`, `tests/HerdrRing.Tests/RingViewTests.cs`

**Interfaces:**
- Consumes: `IHerdrCli`, `Project.ParseList`, `ModCatalog.Read`, `ProjectStore`, `BlockedDetector`
- Produces:
  - `sealed record Snapshot(bool Running, IReadOnlyList<AgentInfo> Agents, IReadOnlyList<Project> Projects, IReadOnlyList<Mod> Mods)` with `RingView View` and `Project? LastProject` (first in the list)
  - `sealed class HerdrState(Func<CancellationToken, Task<IReadOnlyList<AgentInfo>>> readAgents, IHerdrCli cli, Func<IReadOnlyList<Mod>> readMods, ProjectStore store) : IDisposable`
  - members: `Snapshot Now`, `event Action? Changed`, `event Action? AgentBlocked`, `void Start()`, `Task PollAsync(CancellationToken cancel = default)`, `Task RefreshAppAsync()`
  - `static RingView RingView.From(IReadOnlyList<AgentInfo> agents, bool running)`

- [ ] **Step 1: Write the failing tests** (a `FakeCli : IHerdrCli` with settable `IsRunning`, recorded calls and scripted answers goes into `tests/HerdrRing.Tests/FakeCli.cs`; Task 6 reuses it)

```csharp
// RingView
Assert.Equal(RingState.Offline, RingView.From([], running: false).State);
Assert.Equal(RingState.Waiting, RingView.From([Agent("t1", AgentStatus.Blocked)], running: false).State); // agents outlive the window
Assert.Equal(RingState.Offline, RingView.From([Agent("t1", AgentStatus.Working)], running: false).State);

// Order: blocked/error by longest wait, then working, done, idle/unknown
Assert.Equal(["t3", "t2", "t4", "t5", "t1"], state.Now.Agents.Select(a => a.Terminal));

// Not running: `ls` is never called, projects come from the store
Assert.Empty(cli.Calls);
Assert.Equal("b", state.Now.LastProject?.Name);

// Same data twice raises Changed once. A failing readAgents gives no agents and no AgentBlocked when they come back.
Assert.Equal(1, changes);
Assert.Equal(0, blocked);

// Projects and mods are read on polls 1, 4, 7
Assert.Equal(3, cli.Calls.Count(c => c[0] == "ls"));   // after 7 polls
```

- [ ] **Step 2:** Run with `--filter "HerdrStateTests|RingViewTests"`. Expected: build fails.
- [ ] **Step 3:** Implement. `PollAsync` is one round; `Start` loops it every second. Lists in `Snapshot` need value comparison for `Changed` (compare with `SequenceEqual`). A failed `ls` keeps the previous projects. An exception in one round is swallowed after being passed to an `Action<Exception>? OnError` property, so the loop never dies.
- [ ] **Step 4:** Point the console, the plugin and `NextBlockedAgentCommand` at `HerdrState`. Run `dotnet test` and `dotnet build`. Expected: all pass, 0 errors.
- [ ] **Step 5:** Commit `"Keep agents, projects and mods in one state"`.

---

### Task 6: What a click does

**Files:**
- Create: `src/HerdrRing.Core/HerdrActions.cs`
- Modify: `src/HerdrRing.Core/HerdrWindow.cs` (use `HerdrPaths.AppExe`), `src/HerdrRing.Console/Program.cs`, `src/HerdrRingPlugin/NextBlockedAgentCommand.cs`
- Delete: `src/HerdrRing.Core/HerdrApp.cs`
- Test: `tests/HerdrRing.Tests/HerdrActionsTests.cs`

**Interfaces:**
- Consumes: `IHerdrCli`, `HerdrStatus`, `HerdrState`, `Project`, `FakeCli`
- Produces:
  - `enum ActionPhase { Idle, Starting, Running, Failed }`
  - `sealed class HerdrActions(IHerdrCli cli, HerdrState state, Func<Task> raiseWindow, string modsFolder, TimeSpan? step = null)`; `step` is the wait between checks, 150 ms by default
  - `Task ShowAsync()`, `OpenAgentAsync(string terminal)`, `OpenProjectAsync(Project p)`, `OpenModAsync(string mod, string? folder = null)`, `NewAgentAsync(string command)`, `NewTerminalAsync()`, `OpenPaletteAsync()`
  - `void Run(string key, Func<Task> action)`; `(ActionPhase Phase, string? Error) PhaseOf(string key)`; `event Action? Changed`
  - `sealed class HerdrActionException(string code, string detail) : Exception`, codes `notInstalled`, `startTimeout`, `modMissing`, `projectMissing`, `commandFailed`

Commands sent, exactly:

| Method | `herdr-app` arguments |
|---|---|
| OpenAgent | `do agent.focus --terminal <t>` |
| OpenProject, open | `do space.select --id <id>` |
| OpenProject, closed | `do space.new --name <ShortName> --folder <Folder>` |
| OpenMod | `status`, then `do mod.open --name <mod>` unless an overlay contains `"<mod>"` in quotes |
| NewAgent | `do tab.new --name <command> --argv ["<command>"]` |
| NewTerminal | `do tab.new` |
| OpenPalette | `status`, then `do app.palette` unless an overlay contains `palette` |

- [ ] **Step 1: Write the failing tests**

```csharp
Running_herdr_is_raised_not_launched          // raise called once, cli.Launches == 0
Off_herdr_is_launched_and_waited_for          // `ls` fails twice, then succeeds: Launches == 1, no exception
Agent_from_a_closed_window_opens_after_launch // last call is do agent.focus --terminal t7
Mod_in_a_folder_selects_the_project_first     // order: space.select, status until "space" is the new id, status, mod.open
Mod_without_folder_stays_in_the_last_project  // app was off: opens state.Now.LastProject first; app running: no space command
Open_mod_is_left_open                         // overlays contain "notes": no mod.open
Mod_name_must_match_whole                     // overlay "notes-extra" does not count as "notes"
Removed_mod_fails_with_modMissing             // no mod.open sent
Unknown_folder_fails_with_projectMissing
Second_click_while_busy_is_ignored            // Run twice with a pending task: action ran once
Failure_shows_then_clears                     // PhaseOf(key) is Failed with the code, Idle after 3 s (inject TimeProvider)
Start_gives_up_after_30_seconds               // startTimeout, with the injected TimeProvider
```

Each comment is the assertion; write one `[Fact]` per name.

- [ ] **Step 2:** Run with `--filter HerdrActionsTests`. Expected: build fails.
- [ ] **Step 3:** Implement. Add `TimeProvider? time = null` as the last constructor parameter. A mod is missing when `modsFolder` has no folder with its name. "Herdr is ready" means `ls` returned code 0. After a launch or a new space, call `state.RefreshAppAsync()`. A new space is ready when `ls` shows an active space with that folder, limit 5 s. Only one action runs at a time across all keys.
- [ ] **Step 4:** Run the full test suite. Expected: all pass.
- [ ] **Step 5:** Commit `"Start Herdr and open agents, projects and mods"`.

---

### Task 7: Button drawings and text

**Files:**
- Create: `src/HerdrRing.Core/RingArt.cs`, `src/HerdrRing.Core/LogoReader.cs`, `src/HerdrRing.Core/Texts.cs`, `src/HerdrRing.Core/herdr-logo-path.txt` (embedded resource, copy of the reference file)
- Modify: `src/HerdrRing.Core/HerdrRing.Core.csproj`, `THIRD-PARTY-NOTICES.md`
- Test: `tests/HerdrRing.Tests/RingArtTests.cs`, `tests/HerdrRing.Tests/LogoReaderTests.cs`, `tests/HerdrRing.Tests/TextsTests.cs`

**Interfaces:**
- Consumes: `Project`, `Mod`, `AgentStatus`, `RingView`, `ActionPhase`, `HerdrPaths.Icons`
- Produces, all returning a complete SVG document with viewBox `0 0 100 100`:
  - `static class RingArt`: constants `Agents, Projects, NewAgent, Mods, Terminal, Changes, Palette, Calm, Empty, Failed, Starting, Off`; methods `Waiting(int count)`, `Herdr(RingView view)`, `Agent(string app, AgentStatus status)`, `NewAgentOf(string app)`, `Tile(Project p)`, `Mod(Mod mod)`, `ModIn(Mod mod, Project p)`, `Missing(string name)`
  - `static string? LogoReader.Read(string path)` (an SVG fragment scaled to 100x100, or null)
  - `static class Texts { static string Get(string key, params object[] args); static CultureInfo Culture; static string Status(AgentStatus s); static string AppName(string app); }`

Drawings are those in `reference/art.cs.txt`, same values. New ones:
- `Failed`: ink disc, red rim, red `!` in the centre (line 50,28 to 50,56 and dot at 50,71, stroke 9).
- `ModIn`: the mod's disc scaled to 70 % and moved up by 10, with the project's initials on a 42x28 plate, radius 9, at x 29, y 60, in the project colour.
- `Missing`: grey tile with initials at 50 % opacity.

- [ ] **Step 1: Write the failing tests**

```csharp
// every drawing, under pl-PL: valid XML and no decimal commas in numeric attributes
foreach (var svg in AllDrawings()) { XElement.Parse(svg); Assert.DoesNotMatch(@"(width|height|x|y|r|cx|cy|scale\(|translate\()=?""?-?\d+,\d", svg); }

Assert.NotEqual(RingArt.Agent("codex", AgentStatus.Working), RingArt.Agent("codex", AgentStatus.Done));
Assert.Contains("&lt;", RingArt.Tile(new Project(null, "<x", @"C:\x")));        // names are escaped
Assert.Equal(colour("C:\\A"), colour("c:\\a"));                                  // colour depends on the folder, ignoring case

// LogoReader
Assert.DoesNotContain("#fff", Read(whiteTileThenBlueMark));                      // Codex: background dropped
Assert.Contains("#fff", Read(twoWhitePaths));                                    // Pi: nothing dropped
Assert.Contains("#f4f1e9", Read(currentColorMark));
Assert.Null(Read(brokenFile)); Assert.Null(Read(missingFile));
Assert.Null(Read(fileWithScriptOrExternalHref));                                 // mods are third-party files

// Texts
Assert.Equal("Claude Code · herdr-mx · czeka", pl); Assert.Equal("Claude Code · herdr-mx · waiting", en);
Assert.Equal("Claude Code · herdr-mx · waiting", de);                             // other languages get English
```

- [ ] **Step 2:** Run with `--filter "RingArtTests|LogoReaderTests|TextsTests"`. Expected: build fails.
- [ ] **Step 3:** Implement. Logo size factors: `opencode` 1.2, `pi` 1.4, `codex` 1.4, others 1.08. Agent logo name: the app name, then its part before the first `-`, then `agent`; app names with characters other than letters, digits and `-` go straight to `agent`. Refuse logos over 200 KB. Cache logos by path and write time.

Text keys and values:

| Key | English | Polish |
|---|---|---|
| status.blocked / error / working / done / idle | waiting / error / working / done / idle | czeka / błąd / pracuje / gotowe / wolny |
| waiting.some / waiting.none | Waiting for you: {0} / Nobody is waiting | Czekają na Ciebie: {0} / Nikt nie czeka |
| slot.empty | Empty | Puste |
| mods.none | No mods | Brak modów |
| mod.in | {0} · {1} | {0} · {1} |
| error.notInstalled | Install Herdr first | Zainstaluj Herdr |
| error.startTimeout | Herdr did not start | Herdr się nie uruchomił |
| error.modMissing | No mod {0} | Brak modu {0} |
| error.projectMissing | No project {0} | Brak projektu {0} |
| error.commandFailed | Herdr refused: {0} | Herdr odmówił: {0} |
| herdr.starting | Starting Herdr… | Uruchamiam Herdr… |

- [ ] **Step 4:** Run the full suite. Expected: all pass.
- [ ] **Step 5:** Add the Herdr logo (Apache-2.0, https://github.com/herdrdev/herdr) to `THIRD-PARTY-NOTICES.md`. Commit `"Draw the ring buttons"`.

---

### Task 8: The buttons

**Files:**
- Create in `src/HerdrRingPlugin/Commands/`: `HerdrCommandBase.cs`, `HerdrCommand.cs`, `SlotCommands.cs` (`AgentSlot`, `ProjectSlot`, `ModSlot`, `NewAgentSlot`), `SimpleCommands.cs` (`TerminalCommand`, `ChangesCommand`, `PaletteCommand`), `ModCommand.cs`
- Create: `src/HerdrRing.Core/SlotMemory.cs`
- Move and modify: `NextBlockedAgentCommand.cs` into `Commands/` (class name unchanged, display name "Waiting for you")
- Modify: `src/HerdrRingPlugin/HerdrRingPlugin.cs`, `src/HerdrRingPlugin/package/metadata/LoupedeckPackage.yaml`
- Test: `tests/HerdrRing.Tests/SlotMemoryTests.cs`

**Interfaces:**
- Consumes: `HerdrState`, `HerdrActions`, `RingArt`, `Texts`
- Produces:
  - action names used by Task 9: `$HerdrRing___Loupedeck.HerdrRingPlugin.<Class>`, with `___<1..8>` for `AgentSlot`, `ProjectSlot`, `ModSlot` and `___<1..4>` for `NewAgentSlot`. All classes stay in namespace `Loupedeck.HerdrRingPlugin`.
  - `sealed class SlotMemory<T> { void Drawn(int slot, T? item); T? Clicked(int slot); }`

- [ ] **Step 1: Write the failing test**

```csharp
[Fact] public void Click_uses_what_was_drawn()
{
    var m = new SlotMemory<string>();
    m.Drawn(0, "t1"); m.Drawn(1, "t2");
    Assert.Equal("t1", m.Clicked(0));
    m.Drawn(0, "t2");
    Assert.Equal("t2", m.Clicked(0));
    Assert.Null(m.Clicked(5));
}
```

- [ ] **Step 2:** Run it (`--filter SlotMemoryTests`, build fails), implement `SlotMemory` thread-safe, run again. Expected: 1 passed.
- [ ] **Step 3:** Write `HerdrCommandBase : PluginDynamicCommand`: subscribes to `State.Changed` and `Actions.Changed` in `OnLoad`, unsubscribes in `OnUnload`, and has `BitmapImage Draw(string svg, PluginImageSize size)` that returns `BitmapImageExtensions.VectorToBitmap(BitmapImage.FromSvg(svg), size)`. While `PhaseOf(key)` is `Starting` or `Failed` it draws `RingArt.Starting` or `RingArt.Failed` and shows the matching text as the display name.
- [ ] **Step 4:** Write the commands. Group name `Herdr`; slots use group `Herdr lists`.
  - `HerdrCommand`: with `View.Target` opens that agent, otherwise `ShowAsync`. Not installed: `RingArt.Off` with `error.notInstalled`.
  - `NextBlockedAgentCommand`: with nobody waiting, a click does nothing.
  - `ModCommand`: one parameter per installed mod, group `Mods`; refresh with `RemoveAllParameters`, `AddParameter`, `ParametersChanged` when the list changes. A pinned mod that is gone draws `RingArt.Missing` with `error.modMissing`.
  - `ModSlot` 1 with no mods: `RingArt.Empty` with `mods.none`.
  - `NewAgentSlot`: `claude`, `codex`, `opencode`, `pi`, in this order.
  - `ChangesCommand`: `OpenModAsync("changes")`. It ships with Herdr, so it is not in `Snapshot.Mods`; `OpenModAsync` checks the folder instead.
- [ ] **Step 5:** Link the plugin to the app: `HasNoApplication => false`, `GetProcessName() => "herdr-app"`, `GetApplicationStatus() => ClientApplicationStatus.Installed`. In the yaml: display name `Herdr Ring`, version `0.2.0`, description `See which Herdr agents wait for you, switch projects and open mods from the Actions Ring.`, capability `HasApplication` next to `HasHapticMapping`, and

```yaml
applicationPatterns:
    processNamePattern: ^herdr-app$
```

- [ ] **Step 6:** Run `dotnet test && dotnet build src/HerdrRingPlugin`. Expected: all pass, 0 errors. Run `grep -ri foreman src tools`. Expected: no output.
- [ ] **Step 7:** Commit `"Add the Herdr ring buttons"`.

---

### Task 9: The ring that ships ready-made

**Files:**
- Create: `tools/HerdrRing.Layout/HerdrRing.Layout.csproj`, `tools/HerdrRing.Layout/ProfileLayout.cs`, `tools/HerdrRing.Layout/Program.cs`, `src/HerdrRingPlugin/package/profiles/DefaultProfile72.lp5` (generated)
- Modify: `HerdrRing.slnx`, `tests/HerdrRing.Tests/HerdrRing.Tests.csproj`
- Test: `tests/HerdrRing.Tests/ProfileLayoutTests.cs`

**Interfaces:**
- Consumes: action names from Task 8, `RingArt`
- Produces: `static void ProfileLayout.Write(string path)`; `dotnet run --project tools/HerdrRing.Layout -- <path>`

Contents follow `reference/layout-lp5.json` with `HerdrPilot` replaced by `HerdrRing`. Fixed ids, so the output does not change between runs. Main page, control 0 to 7: `NextBlockedAgentCommand`, folder Agents, folder Projects, folder New agent, folder Mods, `TerminalCommand`, `ChangesCommand`, `PaletteCommand`. Folder names are English, because the file cannot carry two languages. The Mods folder has 8 slots.

- [ ] **Step 1: Write the failing tests**

```csharp
Main_page_has_eight_buttons_in_order       // the list above, folders resolved to their display names
Folders_have_8_8_4_8_slots                 // Agents, Projects, New agent, Mods
Every_action_exists_in_the_plugin          // class part of each $HerdrRing action is a class declared under src/HerdrRingPlugin/Commands
Every_folder_has_a_240px_png_icon          // PNG header and size, background 0xff000000
Writing_twice_gives_the_same_bytes
Shipped_file_is_up_to_date                 // package/profiles/DefaultProfile72.lp5 equals a fresh one, entry by entry, PNGs excluded
```

- [ ] **Step 2:** Run with `--filter ProfileLayoutTests`. Expected: build fails.
- [ ] **Step 3:** Implement with `ZipArchive` (fixed entry times) and `Svg.Skia` for the PNG icons. Generate the file into the package.
- [ ] **Step 4:** Run again. Expected: 6 passed.
- [ ] **Step 5:** With the user: delete `HerdrPilotPlugin.link`, move the `@_herdrpilot` folders out of `%LOCALAPPDATA%\Logi\LogiPluginService\Applications\Loupedeck7*`, run `dotnet build src/HerdrRingPlugin -p:LinkPlugin=true`, restart the service, approve **Herdr Ring**. Expected: the ring appears in Herdr by itself and matches `reference/look.png`; the user's old button in the ordinary ring still works.
- [ ] **Step 6:** Commit `"Ship a ready-made Herdr ring"`.

---

### Task 10: One click to a mod in a chosen project

**Files:**
- Create: `src/HerdrRingPlugin/Commands/ModInProjectCommand.cs`

**Interfaces:**
- Consumes: `HerdrActions.OpenModAsync(mod, folder)`, `RingArt.ModIn`, `Texts`
- Produces: nothing for later tasks

- [ ] **Step 1:** Write `ModInProjectCommand : ActionEditorCommand`, display name "Mod in a project", group `Herdr`. Two `ActionEditorListbox` controls, `mod` and `project`, filled in `ListboxItemsRequested`: mods by title, projects by short name with the folder as the item value. The first project item is "Last used project" with value `last`. Image and display name come from the two values; a missing mod draws `RingArt.Missing`.
- [ ] **Step 2:** Build and approve. With the user: add it to the ordinary ring, choose a mod and a project, quit Herdr, click. Expected: Herdr starts, shows that project and opens the mod.
- [ ] **Step 3:** If the two lists do not appear for the ring in Options+, replace the class with a `PluginDynamicCommand` that has one parameter per pair, value `<mod>|<folder>`, name `<mod> · <project>`, group `Mods in projects`, and repeat Step 2.
- [ ] **Step 4:** Commit `"Open a mod in a chosen project with one click"`.

---

### Task 11: Package, checks and instructions

**Files:**
- Create: `.github/workflows/ci.yml`, `.github/workflows/release.yml`, `LICENSE` (MIT), `docs/manual-checks.md`
- Modify: `README.md` (English, short Polish section), `WYNIKI.md`, `src/HerdrRingPlugin/HerdrRingPlugin.csproj` (version `0.2.0`)

- [ ] **Step 1:** Write `docs/manual-checks.md`: the five checks of Task 1 plus: two agents waiting at once, Herdr quit and started again (no vibration), a mod installed while the plugin runs, a pinned mod removed, one vibration per block, uninstall by the README. Go through them with the user and record date and result.
- [ ] **Step 2:** Package locally:

```powershell
dotnet tool install --tool-path .tools logiplugintool --version 6.5.0.3944
dotnet build src/HerdrRingPlugin -c Release
.tools/logiplugintool pack src/HerdrRingPlugin/bin/Release HerdrRing.lplug4
.tools/logiplugintool verify HerdrRing.lplug4
```

Expected: `verify` reports a valid package. Add `.tools/` and `*.lplug4` to `.gitignore`.

- [ ] **Step 3:** `ci.yml`: on push and pull request, `windows-latest`, .NET 10, `dotnet test`, then the packaging above, artifact `HerdrRing.lplug4`. `release.yml`: on tag `v*`, the same, then `gh release create` with the file. Permissions: `contents: read` for CI, `contents: write` for release.
- [ ] **Step 4:** Rewrite `README.md`: what it does with `look.png`, requirements, install from `.lplug4`, the ring, adding Herdr and mods to the ordinary ring, how a mod gets its icon (`logo.svg`), what to do when a button shows an error, build, uninstall. A mod may appear only as an example of "any mod".
- [ ] **Step 5:** Install the `.lplug4` with the dev link removed and repeat checks 1, 4 and 5. Expected: pass.
- [ ] **Step 6:** Commit `"Package the plugin and document it"`. Ask the user before pushing or tagging.
