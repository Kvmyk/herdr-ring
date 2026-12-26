using System.Globalization;

namespace HerdrRing.Core;

/// <summary>What the user reads. English, or Polish when the system speaks Polish.</summary>
public static class Texts
{
    private static readonly Dictionary<string, (string English, string Polish)> All = new()
    {
        ["status.blocked"] = ("waiting", "czeka"),
        ["status.error"] = ("error", "błąd"),
        ["status.working"] = ("working", "pracuje"),
        ["status.done"] = ("done", "gotowe"),
        ["status.idle"] = ("idle", "wolny"),
        ["waiting.some"] = ("Waiting for you: {0}", "Czekają na Ciebie: {0}"),
        ["waiting.none"] = ("Nobody is waiting", "Nikt nie czeka"),
        ["slot.empty"] = ("Empty", "Puste"),
        ["button.terminal"] = ("New terminal", "Nowy terminal"),
        ["button.changes"] = ("Changes", "Zmiany"),
        ["button.palette"] = ("Command palette", "Paleta komend"),
        ["mods.none"] = ("No mods", "Brak modów"),
        ["mod.in"] = ("{0} · {1}", "{0} · {1}"),
        ["mod.choose"] = ("Choose a mod", "Wybierz mod"),
        ["project.last"] = ("Last used project", "Ostatnio używany projekt"),
        ["error.notInstalled"] = ("Install Herdr first", "Zainstaluj Herdr"),
        ["error.startTimeout"] = ("Herdr did not start", "Herdr się nie uruchomił"),
        ["error.modMissing"] = ("No mod {0}", "Brak modu {0}"),
        ["error.projectMissing"] = ("No project {0}", "Brak projektu {0}"),
        ["error.commandFailed"] = ("Herdr refused: {0}", "Herdr odmówił: {0}"),
        ["herdr.starting"] = ("Starting Herdr…", "Uruchamiam Herdr…"),
    };

    /// <summary>Null follows the system.</summary>
    public static CultureInfo? Culture { get; set; }

    public static string Get(string key, params object[] args)
    {
        var (english, polish) = All[key];
        var text = (Culture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName == "pl" ? polish : english;
        return string.Format(CultureInfo.InvariantCulture, text, args);
    }

    public static string Status(AgentStatus status) => Get(status switch
    {
        AgentStatus.Blocked => "status.blocked",
        AgentStatus.Error => "status.error",
        AgentStatus.Working => "status.working",
        AgentStatus.Done => "status.done",
        _ => "status.idle",
    });

    public static string AppName(string app) => app switch
    {
        "claude-code" or "claude" => "Claude Code",
        "codex" => "Codex",
        "opencode" => "OpenCode",
        "pi" => "Pi",
        _ => app,
    };

    public static string Agent(AgentInfo a) =>
        string.Join(" · ", new[] { AppName(a.App), a.Where, Status(a.Status) }.Where(part => part.Length > 0));
}
