using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using TransylvaniaStart.Geometry;

namespace TransylvaniaStart.Changes;

/// <summary>
/// Wires the 13 outside doors that the original leaves dead or uses as a shortcut in Transylvania, both ways. Landing
/// points come from the Solitude pair: same place inside, same place relative to the door outside.
/// </summary>
internal sealed class TowerDoorsChange : IChange
{
    public string Id => "tower-doors";

    public string Title => "ascension complète du château en Transylvanie (13 portes)";

    public IReadOnlyList<ExpectedChange> Expected { get; } =
        [.. DoorTable.ToWire.SelectMany(d => new[] { d.Transylvania, d.Interior }).Select(k => new ExpectedChange(k, "TeleportDestination"))];

    public void Apply(PatchContext context)
    {
        foreach (var door in DoorTable.ToWire)
        {
            Wire(context, door);
        }
    }

    private void Wire(PatchContext context, CastleDoor door)
    {
        var solitude = PlacedReferences.Object(context, door.Solitude);
        var transylvania = PlacedReferences.Object(context, door.Transylvania);
        var inward = solitude.TeleportDestination;
        Overrides.Require(inward is not null, Id, $"{door.Solitude} a une destination");
        Overrides.Require(
            solitude.Base.FormKey == transylvania.Base.FormKey && solitude.Placement().Rotation == transylvania.Placement().Rotation,
            Id,
            $"{door.Transylvania} est la même porte que {door.Solitude}");
        var outward = PlacedReferences.Object(context, inward!.Door.FormKey).TeleportDestination;
        Overrides.Require(outward?.Door.FormKey == door.Solitude, Id, $"{inward.Door.FormKey} et {door.Solitude} se répondent");

        Overrides.PlacedObject(context, door.Transylvania).TeleportDestination = new TeleportDestination
        {
            Door = door.Interior.ToLink<IPlacedObjectGetter>(),
            Position = inward.Position,
            Rotation = inward.Rotation,
        };
        Overrides.PlacedObject(context, door.Interior).TeleportDestination = new TeleportDestination
        {
            Door = door.Transylvania.ToLink<IPlacedObjectGetter>(),
            Position = Vectors.Carry(outward!.Position, solitude.Placement().Position, transylvania.Placement().Position),
            Rotation = outward.Rotation,
        };
    }
}
