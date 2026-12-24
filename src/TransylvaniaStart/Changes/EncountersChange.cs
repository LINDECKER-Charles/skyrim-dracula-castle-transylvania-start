using Mutagen.Bethesda.Skyrim;
using Noggog;
using TransylvaniaStart.Geometry;

namespace TransylvaniaStart.Changes;

/// <summary>Copies the outside enemies and quest triggers to the Transylvania castle, then switches the Solitude ones off.</summary>
internal sealed class EncountersChange : IChange
{
    /// <summary>Furthest an actor is moved to stand on the navmesh.</summary>
    private const float MaxShift = 64;
    private const float MaxHeight = 32;

    public string Id => "encounters";

    public string Title => "ennemis des ponts et déclencheurs de quête déplacés avec le château";

    public IReadOnlyList<ExpectedChange> Expected { get; } = [.. EncounterTable.All.Select(e => new ExpectedChange(e.Source, "EnableParent"))];

    public void Apply(PatchContext context)
    {
        var surface = NavmeshSurface.Of(PlacedReferences.TransylvaniaWorld(context));
        foreach (var (encounter, index) in EncounterTable.All.Select((e, i) => (e, i)))
        {
            var source = context.LinkCache.Resolve<IPlacedGetter>(encounter.Source);
            var position = encounter.Position ?? PlacedReferences.ToTransylvania(context, source.Placement().Position, encounter.Anchor);
            if (source is IPlacedNpcGetter)
            {
                position = Stand(surface, position, encounter);
            }

            PlacedReferences.AddTemporary(context, PlacedReferences.Copy<IPlaced>(context, encounter.Source, NewForms.Encounter(index), position));
            Overrides.SwitchOff(context, encounter.Source);
        }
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
