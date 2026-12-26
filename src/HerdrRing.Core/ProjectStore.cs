using System.Text.Json;

namespace HerdrRing.Core;

/// <summary>Keeps the last known projects on disk, for when Herdr is off.</summary>
public sealed class ProjectStore(string file)
{
    private string? _saved;

    public IReadOnlyList<Project> Load()
    {
        try
        {
            return Project.Closed((JsonSerializer.Deserialize<List<Saved?>>(File.ReadAllText(file)) ?? [])
                .Where(p => p is { Name: not null, Folder: not null } && Directory.Exists(p.Folder))
                .Select(p => new Project(null, p!.Name!, p.Folder!)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    public void Save(IReadOnlyList<Project> projects)
    {
        var text = JsonSerializer.Serialize(projects.Select(p => new Saved(p.Name, p.Folder)));
        if (text == _saved)
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        File.WriteAllText(file + ".tmp", text);
        File.Move(file + ".tmp", file, overwrite: true);
        _saved = text;
    }

    private sealed record Saved(string? Name, string? Folder);
}
