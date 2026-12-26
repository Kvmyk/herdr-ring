using System.Text.Json;

namespace HerdrRing.Core;

/// <summary>A folder Herdr works in. Id is set only while it is open in the Herdr window.</summary>
public sealed record Project(string? Id, string Name, string Folder, bool Active = false)
{
    public bool IsOpen => this.Id is not null;

    /// <summary>Herdr names some projects with their whole path.</summary>
    public string ShortName => this.Name.Split('\\', '/').LastOrDefault(part => part.Length > 0) ?? this.Name;

    public string Initials => Core.Initials.Of(this.ShortName);

    public static bool SameFolder(string a, string b) =>
        string.Equals(a.TrimEnd('\\', '/'), b.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

    /// <summary>Reads `herdr-app ls`: the active project, other open ones, then recent ones that still exist.</summary>
    public static IReadOnlyList<Project> ParseList(string lsJson, Func<string, bool>? folderExists = null)
    {
        folderExists ??= Directory.Exists;
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        using var doc = JsonDocument.Parse(lsJson);
        var open = Items(doc, "spaces")
            .Where(s => !s.TryGetProperty("machine", out var machine) || machine.ValueKind == JsonValueKind.Null)
            .Select(s => new Project(Text(s, "id"), Text(s, "name") ?? "", Text(s, "folder") is { Length: > 0 } folder ? folder : home, s.TryGetProperty("active", out var a) && a.ValueKind == JsonValueKind.True))
            .Where(p => p.IsOpen)
            .OrderByDescending(p => p.Active);
        var recent = Items(doc, "recent")
            .Select(s => new Project(null, Text(s, "name") ?? "", Text(s, "folder") ?? ""))
            .Where(p => p.Folder.Length > 0 && folderExists(p.Folder));

        var projects = new List<Project>();
        foreach (var p in open.Concat(recent))
        {
            // Herdr gives no folder to projects in the home folder; there can be several and each is its own.
            if ((p.IsOpen && SameFolder(p.Folder, home)) || !projects.Any(known => SameFolder(known.Folder, p.Folder)))
            {
                projects.Add(p);
            }
        }

        return projects;
    }

    /// <summary>The same projects as they are after Herdr quits: without ids, each folder once.</summary>
    public static List<Project> Closed(IEnumerable<Project> projects) => projects
        .Select(p => p with { Id = null, Active = false })
        .DistinctBy(p => p.Folder.TrimEnd('\\', '/'), StringComparer.OrdinalIgnoreCase)
        .ToList();

    private static IEnumerable<JsonElement> Items(JsonDocument doc, string name) =>
        doc.RootElement.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray() : [];

    private static string? Text(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}

public static class Initials
{
    public static string Of(string name)
    {
        var words = name.Split([' ', '-', '_', '.'], StringSplitOptions.RemoveEmptyEntries);
        var letters = words.Length > 1 ? $"{words[0][0]}{words[1][0]}" : words.Length == 1 ? words[0] : name;
        return letters.Length == 0 ? "?" : letters[..Math.Min(2, letters.Length)].ToUpperInvariant();
    }
}
