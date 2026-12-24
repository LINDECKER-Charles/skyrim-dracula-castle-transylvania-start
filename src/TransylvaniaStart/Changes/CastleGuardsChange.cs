using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;

namespace TransylvaniaStart.Changes;

/// <summary>
/// Places the two guards that serve the player after the Count's death at the Transylvania entrance; the original has
/// them at Solitude only. The script on their base names the Solitude references and markers: the copies carry their own
/// values, which win over those of the base.
/// </summary>
internal sealed class CastleGuardsChange : IChange
{
    private const string HomeScript = "HO20_PetHomeScript";

    private sealed record Guard(FormKey Source, FormKey Copy, FormKey Home, string Suffix, P3Float Position, float Heading);

    private static readonly Guard[] Guards =
    [
        new(Forms.FriendlyGiant1, NewForms.Guard1, NewForms.GuardHome1, "01", EncounterTable.EntranceLeft, 2.32f),
        new(Forms.FriendlyGiant2, NewForms.Guard2, NewForms.GuardHome2, "02", EncounterTable.EntranceRight, 3.14f),
    ];

    public string Id => "castle-guards";

    public string Title => "gardes alliés à l'entrée du château de Transylvanie";

    public IReadOnlyList<ExpectedChange> Expected => [];

    public void Apply(PatchContext context)
    {
        foreach (var guard in Guards)
        {
            PlacedReferences.AddPersistent(context, PlacedReferences.Marker(guard.Home, $"DCT_GuardHome{guard.Suffix}", guard.Position, guard.Heading));

            var copy = PlacedReferences.Copy<PlacedNpc>(context, guard.Source, guard.Copy, guard.Position);
            copy.EditorID = $"DCT_CastleGuard{guard.Suffix}";
            copy.VirtualMachineAdapter = Scripts.Attach(HomeScriptOf(context, copy, guard));
            PlacedReferences.AddPersistent(context, copy);
        }
    }

    private ScriptEntry HomeScriptOf(PatchContext context, PlacedNpc copy, Guard guard)
    {
        var script = context.LinkCache.Resolve<INpcGetter>(copy.Base.FormKey).VirtualMachineAdapter?.Scripts.FirstOrDefault(s => s.Name == HomeScript);
        Overrides.Require(script is not null, Id, $"{copy.Base.FormKey} porte {HomeScript}");
        var entry = script!.DeepCopy();
        entry.Flags = ScriptEntry.Flag.Local;
        Set(entry, "HalloPet", guard.Copy);
        Set(entry, "PetHomeMarker", guard.Home);
        return entry;
    }

    private void Set(ScriptEntry entry, string name, FormKey value)
    {
        var property = entry.Properties.OfType<ScriptObjectProperty>().FirstOrDefault(p => p.Name == name);
        Overrides.Require(property is not null, Id, $"{HomeScript} a une propriété {name}");
        property!.Object = value.ToLink<ISkyrimMajorRecordGetter>();
    }
}
