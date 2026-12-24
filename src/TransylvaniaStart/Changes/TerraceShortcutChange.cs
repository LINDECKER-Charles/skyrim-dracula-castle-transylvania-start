using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>
/// Moves the way down from the Count's terrace to the entrance hall, opened by the Count's death. It replaces the hall
/// shortcut of the original, removed by <see cref="TowerDoorsChange"/>.
/// </summary>
internal sealed class TerraceShortcutChange : IChange
{
    public string Id => "terrace-shortcut";

    public string Title => "escalier de la terrasse du Comte vers le hall";

    public IReadOnlyList<ExpectedChange> Expected { get; } = [new(Forms.HallTrapdoor, "TeleportDestination")];

    public void Apply(PatchContext context)
    {
        var trapdoor = Copy(context, Forms.TerraceTrapdoor, NewForms.TerraceTrapdoor);
        trapdoor.EditorID = "DCT_TerraceTrapdoor";
        trapdoor.EnableParent = null;
        trapdoor.NavigationDoorLink = null;
        PlacedReferences.AddPersistent(context, trapdoor);

        var stairs = Copy(context, Forms.TerraceStairs, NewForms.TerraceStairs);
        stairs.EditorID = "DCT_TerraceStairs";
        Overrides.SetInitiallyDisabled(stairs, false);
        stairs.EnableParent = new EnableParent { Reference = Forms.CountDeathMarker.ToLink<IPlacedGetter>() };
        Overrides.Require(stairs.LinkedReferences.Count == 1, Id, "l'escalier est lié à la seule trappe");
        stairs.LinkedReferences[0].Reference = NewForms.TerraceTrapdoor.ToLink<IPlacedGetter>();
        PlacedReferences.AddPersistent(context, stairs);

        var destination = Overrides.PlacedObject(context, Forms.HallTrapdoor).TeleportDestination!;
        destination.Door = NewForms.TerraceTrapdoor.ToLink<IPlacedObjectGetter>();
        destination.Position = PlacedReferences.ToTransylvania(context, destination.Position, DoorTable.TowerThreeTop);
    }

    private static PlacedObject Copy(PatchContext context, Mutagen.Bethesda.Plugins.FormKey source, Mutagen.Bethesda.Plugins.FormKey key) =>
        PlacedReferences.Copy<PlacedObject>(
            context,
            source,
            key,
            PlacedReferences.ToTransylvania(context, PlacedReferences.Object(context, source).Placement().Position, DoorTable.TowerThreeTop));
}
