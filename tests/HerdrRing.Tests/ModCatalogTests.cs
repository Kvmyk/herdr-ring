using HerdrRing.Core;

namespace HerdrRing.Tests;

public sealed class ModCatalogTests : IDisposable
{
    private readonly TempFolder _temp = new();
    private readonly string _mods;
    private readonly string _installed;

    public ModCatalogTests()
    {
        _mods = Path.Combine(_temp.Root, "mods");
        _installed = _temp.Write("installed.json", """{"files":"1","layout:main":"1"}""");
        _temp.Write("mods/files/mod.json", "{}");
        _temp.Write("mods/zeta/mod.json", """{"title":"Zeta Tool"}""");
        _temp.Write("mods/zeta/logo.svg", "<svg/>");
        _temp.Write("mods/zeta/icon.svg", "<svg/>");
        _temp.Write("mods/alpha/mod.json", "{");
        _temp.Write("mods/alpha/alpha.svg", "<svg/>");
    }

    public void Dispose() => _temp.Dispose();

    [Fact]
    public void Lists_only_mods_the_user_added()
    {
        var mods = ModCatalog.Read(_mods, _installed);
        Assert.Equal(["alpha", "zeta"], mods.Select(m => m.Name));
        Assert.Equal(["alpha", "Zeta Tool"], mods.Select(m => m.Title));
        Assert.EndsWith("alpha.svg", mods[0].LogoPath);
        Assert.EndsWith("logo.svg", mods[1].LogoPath);
    }

    [Fact]
    public void Skips_names_that_are_unsafe_on_a_command_line()
    {
        _temp.Write("mods/a & b/mod.json", "{}");
        _temp.Write("mods/--name/mod.json", "{}");
        Assert.Equal(["alpha", "zeta"], ModCatalog.Read(_mods, _installed).Select(m => m.Name));
    }

    [Fact]
    public void Without_a_readable_list_of_shipped_mods_shows_none()
    {
        Assert.Empty(ModCatalog.Read(_mods, Path.Combine(_temp.Root, "none.json")));
        Assert.Empty(ModCatalog.Read(_mods, _temp.Write("broken.json", "{")));
        Assert.Empty(ModCatalog.Read(_mods, _temp.Write("list.json", "[]")));
    }

    [Fact]
    public void Missing_mods_folder_is_fine() => Assert.Empty(ModCatalog.Read(Path.Combine(_temp.Root, "none"), _installed));
}
