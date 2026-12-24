using TransylvaniaStart.Mo2;
using TransylvaniaStart.Setup;

namespace TransylvaniaStart.Tests;

public class Mo2Tests
{
    [Fact]
    public void QtIni_decodes_bytearray_quotes_and_escapes()
    {
        var ini = QtIni.Parse(
        [
            "[General]",
            @"gamePath=@ByteArray(F:\\SteamLibrary\\Skyrim Special Edition)",
            "gameName=Skyrim Special Edition",
            "category=\"24,\"",
            "; comment",
            "[Settings]",
            "base_directory=F:/Modding/Global",
            "mod_directory=%BASE_DIR%/mods",
        ]);

        Assert.Equal(@"F:\SteamLibrary\Skyrim Special Edition", ini.Get("General", "gamePath"));
        Assert.Equal("Skyrim Special Edition", ini.Get("general", "GAMENAME"));
        Assert.Equal("24,", ini.Get("General", "category"));
        Assert.Equal("%BASE_DIR%/mods", ini.Get("Settings", "mod_directory"));
        Assert.Null(ini.Get("Settings", "missing"));
    }

    [Fact]
    public void Instance_resolves_base_dir_token()
    {
        using var temp = new TempDirectory();
        var ini = temp.File(
            "[General]\r\ngameName=Skyrim Special Edition\r\ngamePath=@ByteArray(C:\\\\Game)\r\nselected_profile=@ByteArray(Default)\r\n"
            + "[Settings]\r\nbase_directory=D:/Pack\r\nmod_directory=%BASE_DIR%/mods\r\n",
            "ModOrganizer.ini");

        var instance = Mo2Instance.Load(ini);

        Assert.Equal(Path.GetFullPath(@"D:\Pack\mods"), instance.ModsDirectory);
        Assert.Equal(Path.GetFullPath(@"D:\Pack\profiles"), instance.ProfilesDirectory);
        Assert.Equal("Default", instance.SelectedProfile);
        Assert.Equal(Path.GetFullPath(@"C:\Game"), instance.GamePath);
    }

    [Fact]
    public void ModList_and_plugin_list_parsing()
    {
        var mods = Mo2Profile.ParseModList(["# header", "+Dracula's Castle", "-Disabled", "+Section_separator"]);
        Assert.Equal(ModListEntryKind.Enabled, mods[0].Kind);
        Assert.Equal(ModListEntryKind.Disabled, mods[1].Kind);
        Assert.Equal(ModListEntryKind.Separator, mods[2].Kind);

        var plugins = Mo2Profile.ParsePluginList(["# x", "*DraculasCastle.esp", "Other.esp"]);
        Assert.True(plugins[0].IsActive);
        Assert.False(plugins[1].IsActive);
    }

    [Fact]
    public void Locator_finds_mod_by_nexus_id_or_by_plugin_and_ranks_enabled_first()
    {
        using var temp = new TempDirectory();
        var mods = temp.Dir("mods");
        temp.File("[General]\r\nmodid=53976\r\nversion=2.0.0.0b\r\n", "mods", "ByMeta", "meta.ini");
        temp.File(string.Empty, "mods", "ByPlugin", Workspace.OriginalPluginName);
        temp.File("[General]\r\nmodid=1\r\n", "mods", "Unrelated", "meta.ini");

        var found = DraculaModLocator.Find(mods, Mo2Profile.ParseModList(["+ByPlugin", "-ByMeta"]));

        Assert.Equal(["ByPlugin", "ByMeta"], found.Select(m => m.Name));
        Assert.True(found[0].IsEnabled);
        Assert.False(found[1].IsEnabled);
        Assert.Equal("2.0.0.0b", found[1].Version);
        Assert.True(DraculaModLocator.HasDraculaMod(mods));
    }
}

public class LoadOrderCheckTests
{
    private static readonly IReadOnlyList<PluginListEntry> GoodPlugins =
        [new("DraculasCastle.esp", true), new("DraculasCastleTransylvaniaStart.esp", true)];

    [Theory]
    [InlineData(new[] { "+Dracula's Castle - Transylvania Start", "+Dracula's Castle" }, true)]
    [InlineData(new[] { "+Dracula's Castle", "+Dracula's Castle - Transylvania Start" }, false)]
    [InlineData(new[] { "-Dracula's Castle - Transylvania Start", "+Dracula's Castle" }, false)]
    [InlineData(new[] { "+Dracula's Castle" }, false)]
    public void Fix_mod_must_be_enabled_and_win_the_conflict(string[] modList, bool ok)
    {
        var mods = Mo2Profile.ParseModList(modList);

        Assert.Equal(ok, LoadOrderCheck.CheckMods(mods, "Dracula's Castle", "Dracula's Castle - Transylvania Start").Ok);
    }

    [Fact]
    public void Fix_plugin_must_be_active_and_load_after_its_master()
    {
        Assert.True(LoadOrderCheck.CheckPlugins(GoodPlugins, "DraculasCastle.esp", "DraculasCastleTransylvaniaStart.esp").Ok);
        Assert.False(LoadOrderCheck.CheckPlugins([.. GoodPlugins.Reverse()], "DraculasCastle.esp", "DraculasCastleTransylvaniaStart.esp").Ok);
        Assert.False(LoadOrderCheck.CheckPlugins([GoodPlugins[0], GoodPlugins[1] with { IsActive = false }], "DraculasCastle.esp", "DraculasCastleTransylvaniaStart.esp").Ok);
    }
}
