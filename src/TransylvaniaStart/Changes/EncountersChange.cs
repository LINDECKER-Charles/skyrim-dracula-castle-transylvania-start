using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using TransylvaniaStart.Geometry;

namespace TransylvaniaStart.Changes;

/// <summary>
/// Copies the outside enemies and quest triggers to the Transylvania castle, then switches the Solitude ones off for good:
/// the castle only goes back there once the Count is dead, and they have no part to play then. Both carry
/// <c>DCT_CastleEnemy</c>: the game can turn an enemy back on against its enable parent when its cell resets.
/// </summary>
internal sealed class EncountersChange : IChange
{
    public const string EnemyScript = "DCT_CastleEnemy";
    public const string ExileMarkerEditorId = "DCT_EnemyExileMarker";

    /// <summary>Furthest an actor is moved to stand on the navmesh.</summary>
    private const float MaxShift = 64;
    private const float MaxHeight = 32;

    public string Id => "encounters";

    public string Title => "ennemis des ponts et déclencheurs de quête déplacés avec le château";

    public IReadOnlyList<ExpectedChange> Expected { get; } = 
    [
        .. EncounterTable.All.Where(e => e.IsTrigger).Select(e => new ExpectedChange(e.Source, "EnableParent")),
        .. EncounterTable.All.Where(e => !e.IsTrigger).Select(e => new ExpectedChange(e.Source, "EnableParent", "VirtualMachineAdapter")),
    ];

    public void Apply(PatchContext context)
    {
        PlacedReferences.AddPersistentToCell(context, Forms.HoldingCell, PlacedReferences.Marker(NewForms.EnemyExileMarker, ExileMarkerEditorId, default, 0));
        var surface = NavmeshSurface.Of(PlacedReferences.TransylvaniaWorld(context));
        foreach (var (encounter, index) in EncounterTable.All.Select((e, i) => (e, i)))
        {
            var source = context.LinkCache.Resolve<IPlacedGetter>(encounter.Source);
            var position = encounter.Position ?? PlacedReferences.ToTransylvania(context, source.Placement().Position, encounter.Anchor);
            Overrides.Require(source is IPlacedNpcGetter == !encounter.IsTrigger, Id, $"{encounter.Source} est bien un {(encounter.IsTrigger ? "déclencheur" : "ennemi")}");
            if (!encounter.IsTrigger)
            {
                position = Stand(surface, position, encounter);
            }

            var copy = PlacedReferences.Copy<IPlaced>(context, encounter.Source, NewForms.Encounter(index), position);
            PlacedReferences.AddTemporary(context, copy);
            Overrides.SwitchOff(context, encounter.Source);
            if (!encounter.IsTrigger)
            {
                Watch(copy, ("GoneWhenEnabled", Forms.CountDeathMarker));
                Watch(Overrides.Placed(context, encounter.Source), ("GoneWhenDisabled", Forms.CastleTransportMarker));
            }
        }
    }

    private static void Watch(IPlaced enemy, (string Property, FormKey Marker) gone)
    {
        var npc = (IPlacedNpc)enemy;
        npc.VirtualMachineAdapter ??= new VirtualMachineAdapter();
        npc.VirtualMachineAdapter.Scripts.Add(Scripts.Entry(EnemyScript, gone, ("Exile", NewForms.EnemyExileMarker)));
    }

    private P3Float Stand(NavmeshSurface surface, P3Float position, Encounter encounter)
    {
        var ground = surface.Closest(position, MaxHeight);
        Overrides.Require(
            ground is not null && Vectors.HorizontalDistance(ground.Value, position) <= MaxShift,
            Id,
            $"un sol praticable existe pour la copie de {encounter.Source}");
        return ground!.Value;
    }
}
