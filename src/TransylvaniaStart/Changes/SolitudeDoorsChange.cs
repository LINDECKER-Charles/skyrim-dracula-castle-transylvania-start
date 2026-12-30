using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>
/// Doors of the towers once the lever has sent the castle back to Solitude. A door has a single destination, and
/// <see cref="TowerDoorsChange"/> gives the interior ones to Transylvania: a second door in the same place leads to
/// Solitude, and takes over while the castle is there. The original does the same for its three other doors.
/// </summary>
internal sealed class SolitudeDoorsChange : IChange
{
    public string Id => "solitude-doors";

    public string Title => "portes intérieures vers Solitude quand le château y retourne";

    public IReadOnlyList<ExpectedChange> Expected { get; } =
    [
        .. DoorTable.Shared.Select(d => new ExpectedChange(d.Interior, "EnableParent")),
        .. DoorTable.Shared.Select(d => new ExpectedChange(d.Solitude, "TeleportDestination")),
    ];

    public void Apply(PatchContext context)
    {
        foreach (var (door, index) in DoorTable.Shared.Select((d, i) => (d, i)))
        {
            Add(context, door.Solitude, door.Interior, NewForms.SolitudeDoor(index));
        }

        AddFrontMarker(context);
    }

    private void Add(PatchContext context, FormKey solitude, FormKey interior, FormKey key)
    {
        // The masters still hold the original destination: this copy is the door of the original.
        var original = PlacedReferences.Object(context, interior);
        Overrides.Require(original.EnableParent is null, Id, $"{interior} n'a pas de parent d'activation");
        Overrides.Require(original.TeleportDestination?.Door.FormKey == solitude, Id, $"{interior} mène à {solitude}");

        var copy = PlacedReferences.Copy<PlacedObject>(context, interior, key, original.Placement().Position);
        copy.EnableParent = Overrides.Parent(Forms.CastleTransportMarker);
        copy.NavigationDoorLink = null;
        PlacedReferences.AddPersistentToCell(context, PlacedReferences.CellOf(context, interior), copy);

        Overrides.PlacedObject(context, interior).EnableParent = Overrides.Parent(Forms.CastleTransportMarker, opposite: true);
        Overrides.PlacedObject(context, solitude).TeleportDestination!.Door = key.ToLink<IPlacedObjectGetter>();
    }

    /// <summary>Where the front door of the Solitude castle leaves the player.</summary>
    private void AddFrontMarker(PatchContext context)
    {
        var front = PlacedReferences.Object(context, Forms.InsideDoorSolitude).TeleportDestination;
        Overrides.Require(front?.Door.FormKey == Forms.FrontDoorSolitude, Id, $"{Forms.InsideDoorSolitude} mène à {Forms.FrontDoorSolitude}");
        PlacedReferences.AddPersistent(
            context,
            Forms.Tamriel,
            PlacedReferences.Marker(NewForms.SolitudeFrontMarker, "DCT_SolitudeFrontMarker", front!.Position, front.Rotation.Z));
    }
}
