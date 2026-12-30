using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using TransylvaniaStart.Changes;
using TransylvaniaStart.Verification;

namespace TransylvaniaStart.Tests;

public class CastleLeverTests
{
    private static readonly FormKey Hall = Forms.D(0x23914E);

    /// <summary>Saves store these IDs: a change here breaks them.</summary>
    [Fact]
    public void The_ids_of_the_lever_are_stable()
    {
        Assert.Equal(
            [0x808u, 0x809u, 0x80Au, 0x80Bu, 0x80Cu, 0x80Du, 0x81Cu, 0x81Du, 0x81Eu],
            new[]
            {
                NewForms.LeverEnabled, NewForms.MenuQuest, NewForms.CastleLever, NewForms.ToSolitudeMessage, NewForms.ToTransylvaniaMessage,
                NewForms.LeverOffMessage, NewForms.CastleLeverRef, NewForms.OffMarker, NewForms.SolitudeFrontMarker,
            }.Select(k => k.ID));
        Assert.Equal(13, DoorTable.Shared.Count);
        Assert.Equal(0x840u, NewForms.SolitudeDoor(0).ID);
        Assert.Equal((DoorTable.TowerTwoBottom.Solitude, DoorTable.TowerTwoBottom.Interior), DoorTable.Shared[0]);
        Assert.Equal((Forms.TerraceTrapdoor, Forms.HallTrapdoor), DoorTable.Shared[^1]);
    }

    /// <summary>Temporary: on a save where the Count is already dead, the game gives it the state of its parent with the cell.</summary>
    [Fact]
    public void The_lever_is_on_by_default_and_appears_when_the_Count_dies()
    {
        var patch = Apply(new CastleLeverChange());

        Assert.Equal((short)1, Assert.IsType<GlobalShort>(patch.Globals[NewForms.LeverEnabled]).Data);
        var lever = Assert.IsType<PlacedObject>(patch.EnumerateMajorRecords<ICell>().Single(c => c.FormKey == Hall).Temporary.Single(p => p.FormKey == NewForms.CastleLeverRef));
        Assert.Equal(0, lever.MajorRecordFlagsRaw);
        Assert.Equal(NewForms.CastleLever, lever.Base.FormKey);
        Assert.Equal(Forms.CountDeathMarker, lever.EnableParent!.Reference.FormKey);
        Assert.Equal(default, lever.EnableParent.Flags);
    }

    /// <summary>The script of the original ignores the setting, and would send the guards of Transylvania away.</summary>
    [Fact]
    public void The_lever_animates_without_the_script_of_the_original()
    {
        var lever = Apply(new CastleLeverChange()).Activators[NewForms.CastleLever];

        Assert.Equal(["NorLever01SCRIPT", CastleLeverChange.LeverScript], lever.VirtualMachineAdapter!.Scripts.Select(s => s.Name));
        Assert.True(lever.ActivationSound.IsNull);
        var properties = lever.VirtualMachineAdapter.Scripts[1].Properties.Cast<ScriptObjectProperty>().ToDictionary(p => p.Name, p => p.Object.FormKey);
        Assert.Equal(NewForms.LeverEnabled, properties["LeverEnabled"]);
        Assert.Equal(NewForms.SetupQuest, properties["SetupQuest"]);
        Assert.Equal(Forms.FrontDoorSolitude, properties["SolitudeFrontDoor"]);
    }

    /// <summary>The way back of the tome must not end under the castle, nor where it stood.</summary>
    [Fact]
    public void The_lever_knows_the_site_of_the_castle()
    {
        var script = File.ReadAllText(Path.Combine(Workspace.Locate().PapyrusSourceDirectory, CastleLeverChange.LeverScript + ".psc"));

        Assert.Contains(
            FormattableString.Invariant($"x >= {SolitudeSite.MinX:F1} && x <= {SolitudeSite.MaxX:F1} && y >= {SolitudeSite.MinY:F1} && y <= {SolitudeSite.MaxY:F1}"),
            script);
    }

    [Fact]
    public void Each_tower_door_has_a_twin_that_takes_over_at_Solitude()
    {
        var patch = Apply(new SolitudeDoorsChange());
        var inside = Persistent(patch, Hall);
        var outside = patch.Worldspaces[Forms.Tamriel].TopCell!.Persistent.ToDictionary(p => p.FormKey);

        foreach (var ((solitude, interior), index) in DoorTable.Shared.Select((d, i) => (d, i)))
        {
            var twin = Assert.IsType<PlacedObject>(inside[NewForms.SolitudeDoor(index)]);
            var door = Assert.IsType<PlacedObject>(inside[interior]);
            Assert.Equal(solitude, twin.TeleportDestination!.Door.FormKey);
            Assert.Equal(twin.FormKey, Assert.IsType<PlacedObject>(outside[solitude]).TeleportDestination!.Door.FormKey);
            Assert.Equal(Forms.CastleTransportMarker, twin.EnableParent!.Reference.FormKey);
            Assert.Equal(Forms.CastleTransportMarker, door.EnableParent!.Reference.FormKey);
            Assert.Equal(default, twin.EnableParent.Flags);
            Assert.Equal(EnableParent.Flag.SetEnableStateToOppositeOfParent, door.EnableParent.Flags);
        }

        Assert.Equal(new P3Float(1, 2, 3), Assert.IsType<PlacedObject>(outside[NewForms.SolitudeFrontMarker]).Placement!.Position);
    }

    [Fact]
    public void The_menu_stands_alone_so_that_SkyUI_stays_optional()
    {
        var quest = Apply(new MenuChange()).Quests[NewForms.MenuQuest];

        Assert.True(quest.Flags.HasFlag(Quest.Flag.StartGameEnabled));
        Assert.NotNull(Assert.Single(quest.Aliases).Flags);
        Assert.Equal(MenuChange.SkyUiPlayerScript, Assert.Single(Assert.Single(quest.VirtualMachineAdapter!.Aliases).Scripts).Name);
        Assert.Equal(MenuChange.MenuScript, Assert.Single(quest.VirtualMachineAdapter.Scripts).Name);
        var others = Directory.EnumerateFiles(Workspace.Locate().PapyrusSourceDirectory, "*.psc")
            .Where(f => Path.GetFileNameWithoutExtension(f) != MenuChange.MenuScript);
        Assert.All(others, f => Assert.DoesNotContain("SKI_", File.ReadAllText(f), StringComparison.OrdinalIgnoreCase));
        Assert.All(others, f => Assert.DoesNotContain(MenuChange.MenuScript, File.ReadAllText(f), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The castle comes back without its enemies: they are tied to a marker that nothing enables.</summary>
    [Fact]
    public void What_is_switched_off_for_good_does_not_follow_the_castle()
    {
        var fixture = Original();
        var context = new PatchContext(fixture.Cache, fixture.Original, fixture.Patch);

        Overrides.SwitchOff(context, Forms.RealTransportLever);
        Overrides.FollowSolitudeCastle(context, Forms.HallTrapdoor);

        var placed = fixture.Patch.EnumerateMajorRecords<IPlacedObjectGetter>().ToDictionary(p => p.FormKey, p => p.EnableParent!.Reference.FormKey);
        Assert.Equal(NewForms.OffMarker, placed[Forms.RealTransportLever]);
        Assert.Equal(Forms.CastleTransportMarker, placed[Forms.HallTrapdoor]);
    }

    private static Dictionary<FormKey, IPlaced> Persistent(SkyrimMod patch, FormKey cell) =>
        patch.EnumerateMajorRecords<ICell>().Single(c => c.FormKey == cell).Persistent.ToDictionary(p => p.FormKey);

    private static SkyrimMod Apply(IChange change)
    {
        var fixture = Original();
        change.Apply(new PatchContext(fixture.Cache, fixture.Original, fixture.Patch));
        return fixture.Patch;
    }

    /// <summary>The hall with every interior door and the lever, and the persistent cell of Tamriel with the outside doors.</summary>
    private static Synthetic Original()
    {
        var fixture = new Synthetic();
        var hall = new Cell(Hall, SkyrimRelease.SkyrimSE);
        var tamriel = new Worldspace(Forms.Tamriel, SkyrimRelease.SkyrimSE) { TopCell = new Cell(Forms.S(0x000D74), SkyrimRelease.SkyrimSE) };
        foreach (var (solitude, interior) in DoorTable.Shared)
        {
            hall.Persistent.Add(Door(interior, solitude));
            tamriel.TopCell.Persistent.Add(Door(solitude, interior));
        }

        hall.Persistent.Add(Door(Forms.InsideDoorSolitude, Forms.FrontDoorSolitude));
        hall.Temporary.Add(new PlacedObject(Forms.RealTransportLever, SkyrimRelease.SkyrimSE)
        {
            Base = Forms.TransportLeverBase.ToNullableLink<IPlaceableObjectGetter>(),
            Placement = new Placement(),
            EnableParent = Overrides.Parent(Forms.CountDeathMarker),
        });

        var lever = new Mutagen.Bethesda.Skyrim.Activator(Forms.TransportLeverBase, SkyrimRelease.SkyrimSE)
        {
            VirtualMachineAdapter = Scripts.Attach(Scripts.Entry("NorLever01SCRIPT")),
        };
        lever.ActivationSound.SetTo(Forms.S(0x10F721));
        lever.VirtualMachineAdapter.Scripts.Add(Scripts.Entry("HO20_CastleTransportScript"));

        fixture.Original.Activators.Add(lever);
        fixture.Original.Worldspaces.Add(tamriel);
        fixture.Original.Cells.Add(new CellBlock { SubBlocks = [new CellSubBlock { Cells = [hall] }] });
        return fixture;
    }

    private static PlacedObject Door(FormKey key, FormKey destination) => new(key, SkyrimRelease.SkyrimSE)
    {
        Placement = new Placement(),
        TeleportDestination = new TeleportDestination { Door = destination.ToLink<IPlacedObjectGetter>(), Position = new P3Float(1, 2, 3) },
    };
}
