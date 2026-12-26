using System.Text.Json;
using System.Text.RegularExpressions;

namespace HerdrRing.Core;

/// <summary>A Herdr mod the user added.</summary>
public sealed record Mod(string Name, string Title, string? LogoPath);

public static partial class ModCatalog
{
    /// <summary>Mods in the folder that did not ship with Herdr. None when the list of shipped mods cannot be read.</summary>
    public static IReadOnlyList<Mod> Read(string modsFolder, string installedJson)
    {
        try
        {
            using var shipped = JsonDocument.Parse(File.ReadAllText(installedJson));
            if (shipped.RootElement.ValueKind != JsonValueKind.Object)
            {
                return [];
            }

            return Directory.GetDirectories(modsFolder)
                .Select(folder => (Folder: folder, Name: Path.GetFileName(folder)))
                .Where(m => IsSafeName(m.Name) && !shipped.RootElement.TryGetProperty(m.Name, out _))
                .OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
                .Select(m => new Mod(m.Name, Title(m.Folder) ?? m.Name, Logo(m.Folder, m.Name)))
                .ToList();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    /// <summary>Mod names go to a command line, where a leading dash would read as an option.</summary>
    public static bool IsSafeName(string name) => SafeName().IsMatch(name);

    private static string? Title(string folder)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "mod.json")));
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("title", out var t)
                && t.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(t.GetString()) ? t.GetString() : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private static string? Logo(string folder, string name) =>
        new[] { "logo.svg", "icon.svg", name + ".svg" }.Select(file => Path.Combine(folder, file)).FirstOrDefault(File.Exists);

    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9_.\-]*$")]
    private static partial Regex SafeName();
}
