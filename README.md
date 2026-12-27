# Herdr Ring

**Run your coding agents from your mouse.** Herdr Ring is a Logitech plugin that gives the [Herdr](https://github.com/herdrdev/herdr) app its own Actions Ring on the MX Master 4 and other Logitech devices.

[![CI](https://github.com/Kvmyk/herdr-ring/actions/workflows/ci.yml/badge.svg)](https://github.com/Kvmyk/herdr-ring/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/Kvmyk/herdr-ring)](https://github.com/Kvmyk/herdr-ring/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4)

![Demo: the ring starts Herdr, jumps to an agent that waits, and opens a mod](docs/images/demo.gif)

*An animation made with the plugin's real buttons. Herdr's window is simplified.*

- **See who needs you.** The ring counts waiting agents, and the MX Master 4 vibrates when one stops.
- **Jump there with one click**, even when Herdr is hidden behind other windows.
- **Start Herdr from any app**, straight into the mod and project you choose.
- **Works with your mods.** Every Herdr mod you install gets its own button.
- **Shows your agents by their logos:** Claude Code, Codex, OpenCode, Pi and others Herdr knows.

[Install](#install) · [The ring](#the-herdr-ring) · [Mods](#mods) · [Troubleshooting](#when-something-goes-wrong) · [Po polsku](#po-polsku)

## What you need

- Windows 10 or 11
- A Logitech device that opens the Actions Ring, for example the MX Master 4
- Logi Options+ with Logi Plugin Service 6.4 or newer
- The Herdr app (`herdr-app`). The classic terminal `herdr` is not supported.

## Install

1. Download `HerdrRing.lplug4` from the [latest release](https://github.com/Kvmyk/herdr-ring/releases/latest) and open it.
2. Options+ asks you to approve **Herdr Ring**, because the plugin is not signed. If it does not ask, click **Restart Logi Plugin Service** in the Options+ settings.
3. Open Herdr and press the Actions Ring button. The ring is ready.

## The Herdr ring

It appears when the Herdr window is active.

![The buttons of the ring and the states of an agent](docs/images/ring.png)

| Button | What a click does |
|---|---|
| Waiting for you | Opens the agent that has waited longest. The number shows how many wait |
| Agents | Lists up to 8 agents, those waiting first. Opens the one you pick |
| Projects | Open projects are filled, recent ones are outlined. Opens the one you pick |
| New agent | Starts Claude Code, Codex, OpenCode or Pi in a new tab |
| Mods | Lists the mods you installed in Herdr. Opens the one you pick |
| New terminal | Opens a terminal tab |
| Changes | Shows the git changes of the project |
| Command palette | Opens the Herdr palette |

You can replace any button in Options+. The MX Master 4 also vibrates once when an agent stops and waits for you.

## Buttons for your ordinary ring

Drag these from the Herdr plugin in Options+ to the ring you use in other apps:

- **Herdr** starts Herdr or shows its window. If an agent waits, it opens that agent.
- **Mods** has one button for each mod you installed. It starts Herdr if needed and opens the mod in the project you used last.
- **Mod in a project** opens the mod you choose in the project you choose, for example your review mod in your shop project. It also starts Herdr if needed.

## Mods

A mod you install in Herdr appears here within a few seconds, with nothing to set up. Mods that come with Herdr are not listed.

Making a mod? The button uses `logo.svg` from the mod's folder, then `icon.svg`, then `<name>.svg`. Without one it shows the first letters of the name. Keep the file under 200 KB and do not link to other files, or it is ignored.

## When something goes wrong

| What you see | What to do |
|---|---|
| Red `!` for a few seconds | The click failed. The label says why |
| Grey ram with a dashed rim | Herdr is not running. Click to start it |
| Grey, faded letters | The mod on this button is gone. Install it again or remove the button |
| Text instead of pictures, or no buttons | Restart Logi Plugin Service in Options+ and approve the plugin again |

The log is in `%LOCALAPPDATA%\Logi\LogiPluginService\Logs\plugin_logs\HerdrRing.log`.

## Uninstall

Remove **Herdr Ring** in the plugin list in Options+, then restart Logi Plugin Service.

## Build it yourself

You need the .NET 10 SDK.

```powershell
dotnet test tests/HerdrRing.Tests
dotnet build src/HerdrRingPlugin -p:LinkPlugin=true   # builds and links this folder to Options+
./tools/package.ps1                                   # makes HerdrRing.lplug4
```

Options+ asks for approval again after every build. To remove the link, delete `%LOCALAPPDATA%\Logi\LogiPluginService\Plugins\HerdrRingPlugin.link`.

The ready-made ring comes from code. After changing it, run `dotnet run --project tools/HerdrRing.Layout`. Checks that need a real mouse are in [docs/manual-checks.md](docs/manual-checks.md).

To see agents without a Logitech device, run `dotnet run --project src/HerdrRing.Console`.

## Po polsku

Wtyczka daje aplikacji Herdr własne kółko Actions Ring. Pokazuje, którzy agenci czekają, przenosi do nich, zmienia projekty i otwiera mody. Napisy na przyciskach na żywo są po polsku, gdy system jest po polsku.

1. Pobierz `HerdrRing.lplug4` z [najnowszego wydania](https://github.com/Kvmyk/herdr-ring/releases/latest) i otwórz plik.
2. Zatwierdź **Herdr Ring** w Options+. Jeśli nie ma prośby, kliknij w ustawieniach **Restart Logi Plugin Service**.
3. Otwórz Herdr i naciśnij przycisk Actions Ring.

Żeby uruchamiać Herdr z innych aplikacji, przeciągnij w Options+ przycisk **Herdr** do zwykłego kółka. Przycisk **Mod in a project** jednym kliknięciem uruchamia Herdr i otwiera wybrany mod w wybranym projekcie.

## Contributing

Found a bug or have an idea? [Open an issue](https://github.com/Kvmyk/herdr-ring/issues). For a pull request, run `dotnet test tests/HerdrRing.Tests` first and say which device you tried it on.

## License

MIT, see [LICENSE](LICENSE). Parts by others are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). This project is not made by Logitech or Herdr.
