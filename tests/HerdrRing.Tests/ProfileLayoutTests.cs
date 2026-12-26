using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using HerdrRing.Layout;

namespace HerdrRing.Tests;

public sealed class ProfileLayoutTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly string _file;

    public ProfileLayoutTests() => ProfileLayout.Write(_file = Path.Combine(_temp.Root, "out", "a.lp5"));

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Main_page_has_eight_buttons_in_order()
    {
        var profile = Profile(_file);
        var folders = profile.GetProperty("profileActions").EnumerateArray().ToDictionary(a => a.GetProperty("name").GetString()!, a => a.GetProperty("displayName").GetString()!);
        var buttons = Controls(profile.GetProperty("layout").GetProperty("layoutModes")[0].GetProperty("workspaces")[0].GetProperty("pressPages")[0])
            .Select(a => folders.TryGetValue(a, out var folder) ? folder : ClassOf(a));
        Assert.Equal(["NextBlockedAgentCommand", "Agents", "Projects", "New agent", "Mods", "TerminalCommand", "ChangesCommand", "PaletteCommand"], buttons);
    }

    [Fact]
    public void Folders_open_their_page_and_have_the_right_slots()
    {
        var profile = Profile(_file);
        var pages = profile.GetProperty("layout").GetProperty("folderPages").EnumerateArray().ToDictionary(p => p.GetProperty("name").GetString()!);
        var found = profile.GetProperty("profileActions").EnumerateArray().Select(folder =>
        {
            var page = pages[folder.GetProperty("actionParameters").GetProperty("parameters").GetProperty("folderName").GetString()!];
            Assert.Equal(folder.GetProperty("displayName").GetString(), page.GetProperty("displayName").GetString());
            var slots = Controls(page);
            Assert.Equal(Enumerable.Range(1, slots.Count).Select(i => $"{i}"), slots.Select(s => s.Split("___")[2]));
            return (page.GetProperty("displayName").GetString(), slots.Select(ClassOf).Distinct().Single(), slots.Count);
        });
        Assert.Equal([("Agents", "AgentSlot", 8), ("Projects", "ProjectSlot", 8), ("New agent", "NewAgentSlot", 4), ("Mods", "ModSlot", 8)], found);
    }

    [Fact]
    public void Every_action_exists_in_the_plugin()
    {
        var source = string.Concat(Directory.GetFiles(Path.Combine(Repo(), "src", "HerdrRingPlugin", "Commands"), "*.cs").Select(File.ReadAllText));
        var classes = Regex.Matches(Text(_file, "ProfileInfo.json"), @"\$HerdrRing___Loupedeck\.HerdrRingPlugin\.(\w+?)(?:___\d+)?""").Select(m => m.Groups[1].Value).Distinct().ToList();
        Assert.Equal(8, classes.Count);
        Assert.All(classes, c => Assert.Contains($"public class {c}", source));
    }

    [Fact]
    public void Every_folder_has_a_240_px_png_icon()
    {
        foreach (var folder in Profile(_file).GetProperty("profileActions").EnumerateArray())
        {
            var icon = JsonDocument.Parse(Text(_file, $"ActionIcons/{folder.GetProperty("name").GetString()}.ict")).RootElement;
            Assert.Equal(0xff000000, icon.GetProperty("backgroundColor").GetUInt32());
            var png = icon.GetProperty("items")[0].GetProperty("image").GetBytesFromBase64();
            Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], png[..4]);
            Assert.Equal((240, 240), (System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)), System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20))));
        }
    }

    [Fact]
    public void Writing_twice_gives_the_same_bytes()
    {
        var other = Path.Combine(_temp.Root, "b.lp5");
        ProfileLayout.Write(other);
        Assert.Equal(File.ReadAllBytes(_file), File.ReadAllBytes(other));
    }

    [Fact]
    public void Shipped_file_is_up_to_date() // run: dotnet run --project tools/HerdrRing.Layout
    {
        var shipped = Path.Combine(Repo(), "src", "HerdrRingPlugin", "package", "profiles", "DefaultProfile72.lp5");
        Assert.Equal(Entries(_file), Entries(shipped));
        foreach (var name in Entries(_file).Where(n => !n.EndsWith(".png")))
        {
            Assert.Equal(WithoutImages(Text(_file, name)), WithoutImages(Text(shipped, name)));
        }
    }

    private static string WithoutImages(string text) => Regex.Replace(text, @"""image"": ?""[^""]*""", "");

    private static List<string> Controls(JsonElement page) => page.GetProperty("controls").EnumerateArray().Select(c => c.GetProperty("pressAction").GetString()!).ToList();

    private static string ClassOf(string action) => action.Split("___")[1].Split('.')[^1];

    private static JsonElement Profile(string file) => JsonDocument.Parse(Text(file, "ProfileInfo.json")).RootElement;

    private static string Text(string file, string entry)
    {
        using var zip = ZipFile.OpenRead(file);
        using var reader = new StreamReader(zip.GetEntry(entry)!.Open());
        return reader.ReadToEnd();
    }

    private static List<string> Entries(string file)
    {
        using var zip = ZipFile.OpenRead(file);
        return zip.Entries.Select(e => e.FullName).ToList();
    }

    private static string Repo()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "HerdrRing.slnx")))
        {
            folder = Path.GetDirectoryName(folder)!;
        }

        return folder;
    }
}
