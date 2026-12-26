using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using HerdrRing.Core;
using SkiaSharp;
using Svg.Skia;

namespace HerdrRing.Layout;

/// <summary>
/// Writes the ring that Herdr users get before they change anything. The format is the one Options+ exports;
/// there is no public description of it, so everything not needed here keeps the exported values.
/// </summary>
public static class ProfileLayout
{
    private const string Plugin = "HerdrRing";
    private const string Actions = "$HerdrRing___Loupedeck.HerdrRingPlugin.";
    private const string Layouts = "Loupedeck.Service.Devices.Loupedeck7Devices.ProfileLayout";
    private const string Device = "Loupedeck72"; // the Actions Ring
    private const int IconSize = 240;

    private static readonly string ProfileId = Id("profile");
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    private static readonly Folder[] Folders =
    [
        new("Agents", "AgentSlot", 8, RingArt.Agents),
        new("Projects", "ProjectSlot", 8, RingArt.Projects),
        new("New agent", "NewAgentSlot", 4, RingArt.NewAgent),
        new("Mods", "ModSlot", 8, RingArt.Mods),
    ];

    /// <summary>Clockwise from the top.</summary>
    private static readonly string[] MainPage =
    [
        Actions + "NextBlockedAgentCommand", .. Folders.Select(f => f.Action),
        Actions + "TerminalCommand", Actions + "ChangesCommand", Actions + "PaletteCommand",
    ];

    public static void Write(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var zip = ZipFile.Open(Recreate(path), ZipArchiveMode.Create);
        Add(zip, "ProfileInfo.json", Json(Profile()));
        Add(zip, "ApplicationInfo.json", Json(Application()));
        Add(zip, "ApplicationIcon.png", Png(RingArt.Herdr(new RingView(RingState.Clear))));
        Add(zip, "metadata/LoupedeckPackage.yaml", Encoding.UTF8.GetBytes($"type: Profile5\nname: {ProfileId}\ndisplayName: Herdr\nversion: 1.0.0\n"));
        Add(zip, "metadata/AdvancedInfo.json", Json(new JsonObject { ["additionalPluginNames"] = new JsonArray() }));
        foreach (var folder in Folders)
        {
            Add(zip, $"ActionIcons/{folder.Action}.ict", Json(Icon(folder.Svg)));
        }
    }

    private static string Recreate(string path)
    {
        File.Delete(path);
        return path;
    }

    private static JsonObject Profile() => new()
    {
        ["$type"] = "Loupedeck.Service.ApplicationProfile, LoupedeckService",
        ["name"] = ProfileId,
        ["profileFlags"] = "None",
        ["displayName"] = "Herdr",
        ["description"] = "",
        ["deviceType"] = Device,
        ["applicationName"] = "@_herdrring",
        ["nativePluginName"] = Plugin,
        ["hasNativePlugin"] = true,
        ["additionalNativePluginNames"] = new JsonArray(),
        ["lastModifiedTimeUtc"] = "2026-12-27T00:00:00Z",
        ["profileSettings"] = new JsonObject { ["$type"] = "Loupedeck.DictionaryNoCase`1[[System.String, System.Private.CoreLib]], PluginApi" },
        ["actionImages90"] = null,
        ["actionImages60"] = null,
        ["wheelImages"] = null,
        ["actionColors"] = null,
        ["layout"] = new JsonObject
        {
            ["$type"] = $"{Layouts}7, LoupedeckService",
            ["deviceType"] = Device,
            ["profileFlags"] = "None",
            ["layoutModes"] = new JsonArray(new JsonObject
            {
                ["$type"] = $"{Layouts}Mode7, LoupedeckService",
                ["deviceType"] = Device,
                ["modeName"] = "main",
                ["parentModeName"] = null,
                ["actions"] = null,
                ["dynamicButtonPages"] = null,
                ["dynamicEncoderPages"] = null,
                ["workspaces"] = new JsonArray(new JsonObject
                {
                    ["$type"] = $"{Layouts}Workspace7, LoupedeckService",
                    ["name"] = Id("workspace"),
                    ["displayName"] = "Workspace 1",
                    ["description"] = null,
                    ["pressPages"] = new JsonArray(Page(Id("main page"), "Page (1)", null, MainPage)),
                    ["rotatePages"] = new JsonArray(Page(Id("dial page"), "Dial Page", null, new string?[8])),
                }),
                ["homeWorkspaceName"] = Id("workspace"),
            }),
            ["folderPages"] = Array(Folders.Select(f => Page(f.PageId, f.Name, "", Enumerable.Range(1, f.Slots).Select(i => $"{Actions}{f.Slot}___{i}")))),
        },
        ["macroCommands"] = new JsonArray(),
        ["macroAdjustments"] = new JsonArray(),
        ["profileCommands"] = new JsonArray(),
        ["profileAdjustments"] = new JsonArray(),
        ["conversionHistory"] = "",
        ["packageName"] = Id("package"),
        ["packageVersion"] = "1.0.0",
        ["profileActions"] = Array(Folders.Select(OpenFolder)),
    };

    private static JsonObject Page(string id, string name, string? description, IEnumerable<string?> actions) => new()
    {
        ["$type"] = $"{Layouts}Page7, LoupedeckService",
        ["name"] = id,
        ["displayName"] = name,
        ["description"] = description,
        ["controls"] = Array(actions.Select((action, i) => new JsonObject
        {
            ["$type"] = $"{Layouts}Control7, LoupedeckService",
            ["controlId"] = i,
            ["pressAction"] = action,
            ["rotateAction"] = null,
        })),
    };

    private static JsonObject OpenFolder(Folder folder) => new()
    {
        ["$type"] = "Loupedeck.Service.ApplicationProfileCommand, LoupedeckService",
        ["isCommand"] = true,
        ["name"] = folder.Action,
        ["templateActionName"] = "$@Generic___@OpenFolder",
        ["actionParameters"] = new JsonObject
        {
            ["$type"] = "Loupedeck.ActionEditorActionParameters, PluginApi",
            ["parameters"] = new JsonObject { ["$type"] = "Loupedeck.StringDictionaryNoCase, PluginApi", ["folderName"] = folder.PageId },
            ["count"] = 1,
        },
        ["displayName"] = folder.Name,
        ["description"] = "",
        ["groupName"] = "Folders",
        ["superGroupName"] = "@navigation",
        ["isProfileAction"] = true,
        ["isMultiState"] = false,
        ["isResetCommand"] = false,
        ["adjustmentName"] = null,
        ["states"] = null,
    };

    private static JsonObject Application() => new()
    {
        ["$type"] = "Loupedeck.Service.SupportedApplicationInfo, LoupedeckService",
        ["name"] = "@_herdrring",
        ["displayName"] = "Herdr",
        ["description"] = null,
        ["deviceType"] = Device,
        ["nativePluginName"] = Plugin,
        ["hasNativePlugin"] = true,
        ["processOrBundleName"] = null,
        ["modes"] = new JsonArray(new JsonObject
        {
            ["$type"] = "Loupedeck.Service.ApplicationMode, LoupedeckService",
            ["name"] = "main",
            ["parentModeName"] = null,
            ["displayName"] = "Main",
        }),
        ["defaultProfileName"] = ProfileId,
        ["isEnabled"] = true,
    };

    /// <summary>A bitmap on purpose: the ring shrinks vector icons.</summary>
    private static JsonObject Icon(string svg) => new()
    {
        ["backgroundColor"] = 0xff000000,
        ["items"] = new JsonArray(new JsonObject
        {
            ["$type"] = "Loupedeck.Service.ActionIconImageItem, LoupedeckShared",
            ["image"] = Convert.ToBase64String(Png(svg)),
            ["imageFileName"] = "icon.png",
            ["imageColor"] = 0xffffffff,
            ["imageRotation"] = "None",
            ["isVisible"] = true,
            ["itemType"] = "Image",
            ["area"] = new JsonObject { ["x"] = 0, ["y"] = 0, ["width"] = 100, ["height"] = 100 },
        }),
    };

    public static byte[] Png(string svg, int size = IconSize)
    {
        using var drawing = SKSvg.CreateFromSvg(svg);
        using var bitmap = new SKBitmap(size, size);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        canvas.Scale(size / drawing.Picture!.CullRect.Width);
        canvas.DrawPicture(drawing.Picture);
        canvas.Flush();
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static JsonArray Array(IEnumerable<JsonObject> items) => new([.. items]);

    private static byte[] Json(JsonObject json) => Encoding.UTF8.GetBytes(json.ToJsonString(Indented).ReplaceLineEndings("\n"));

    private static void Add(ZipArchive zip, string name, byte[] content)
    {
        var entry = zip.CreateEntry(name);
        entry.LastWriteTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        using var stream = entry.Open();
        stream.Write(content);
    }

    /// <summary>Stable ids, so that the file only changes when the ring does.</summary>
    private static string Id(string name) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes("herdr-ring/" + name)));

    private sealed record Folder(string Name, string Slot, int Slots, string Svg)
    {
        public string PageId => Id("folder " + this.Slot);

        public string Action => "$@Generic___@ProfileAction___" + this.PageId;
    }
}
