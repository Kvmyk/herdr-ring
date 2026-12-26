namespace HerdrRing.Core;

/// <summary>Where the Herdr app keeps its program and its files.</summary>
public static class HerdrPaths
{
    public static string AppExe => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "herdr-app", "herdr-app.exe");

    public static string Home => Environment.GetEnvironmentVariable("HERDR_APP_HOME") is { Length: > 0 } home
        ? home
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "herdr-app");

    public static string Mods => Path.Combine(Home, "mods");

    public static string Icons => Path.Combine(Home, "icons");

    public static string InstalledJson => Path.Combine(Home, "installed.json");
}
