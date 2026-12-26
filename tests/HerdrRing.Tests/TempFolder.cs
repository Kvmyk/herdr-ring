namespace HerdrRing.Tests;

/// <summary>A folder that disappears with the test.</summary>
public sealed class TempFolder : IDisposable
{
    public string Root { get; } = Directory.CreateTempSubdirectory("herdr-ring-").FullName;

    public string Write(string name, string content)
    {
        var file = Path.Combine(this.Root, name);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
        return file;
    }

    public void Dispose() => Directory.Delete(this.Root, recursive: true);
}
