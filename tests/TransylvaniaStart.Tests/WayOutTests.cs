using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins;
using TransylvaniaStart.Changes;

namespace TransylvaniaStart.Tests;

public partial class WayOutTests
{
    private static string Source(string script) =>
        File.ReadAllText(Path.Combine(Workspace.Locate().PapyrusSourceDirectory, script + ".psc"));

    /// <summary>These records are found by FormID: a wrong one compiles, and leaves the player where they are.</summary>
    [Fact]
    public void The_travel_script_names_existing_records()
    {
        var forms = FormFromFile().Matches(Source("DCT_Travel"))
            .Select(m => (new FormKey(m.Groups[2].Value, Convert.ToUInt32(m.Groups[1].Value, 16)), m.Groups[3].Value));

        Assert.Equal(
            [
                (Forms.PortalSound, "Sound"),
                (Forms.TeleportOutEffect, "VisualEffect"),
                (Forms.TeleportInEffect, "VisualEffect"),
                (Forms.TeleportIdle, "Idle"),
                (Forms.Transylvania, "WorldSpace"),
                (Forms.CastleLocation, "Location"),
            ],
            forms);
    }

    /// <summary>A property that the script does not declare is dropped by the game without a word.</summary>
    [Theory]
    [InlineData("DCT_CastleEnemy", "Exile", "GoneWhenDisabled", "GoneWhenEnabled")]
    [InlineData("DCT_TeleportEffectScript", "CastleMarker", "ShoreMarker")]
    [InlineData("DCT_ReturnStoneScript", "ShoreMarker")]
    [InlineData("DCT_TomeListener", "Passage", "Story", "Tome")]
    [InlineData("DCT_PassageEffectScript", "CastleMarker", "CombatMessage", "FallbackMarker", "ReturnMarker")]
    public void The_scripts_declare_the_properties_that_the_plugin_fills(string script, params string[] properties) =>
        Assert.Equal(properties, Property().Matches(Source(script)).Select(m => m.Groups[1].Value).Order());

    /// <summary>Saves store these IDs: a change here breaks them.</summary>
    [Fact]
    public void The_ids_of_the_way_out_are_stable() =>
        Assert.Equal(
            [0x806u, 0x818u, 0x819u, 0x81Au, 0x81Bu],
            new[] { NewForms.ReturnStone, NewForms.ShoreMarker, NewForms.ReturnStoneRef, NewForms.ReturnStoneLight, NewForms.EnemyExileMarker }.Select(k => k.ID));

    [GeneratedRegex(@"GetFormFromFile\(0x([0-9A-F]{8}), ""([^""]+)""\) as (\w+)")]
    private static partial Regex FormFromFile();

    [GeneratedRegex(@"^\w+ Property (\w+) Auto", RegexOptions.Multiline)]
    private static partial Regex Property();
}
