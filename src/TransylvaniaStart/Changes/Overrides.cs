using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>
/// Override helpers. Placed references go through record contexts, so their parent CELL / WRLD is carried and each
/// reference stays in its original persistent or temporary group.
/// </summary>
internal static class Overrides
{
    /// <summary>Fields <see cref="SetInitiallyDisabled"/> changes.</summary>
    public static readonly string[] InitialStateFields = ["MajorRecordFlagsRaw", "SkyrimMajorRecordFlags"];

    private const int InitiallyDisabledFlag = 0x800;

    public static IPlaced Placed(PatchContext context, FormKey key) =>
        context.LinkCache.ResolveContext<IPlaced, IPlacedGetter>(key).GetOrAddAsOverride(context.Patch);

    public static IPlacedObject PlacedObject(PatchContext context, FormKey key) => (IPlacedObject)Placed(context, key);

    public static void SetInitiallyDisabled(IPlaced placed, bool disabled) =>
        placed.MajorRecordFlagsRaw = disabled
            ? placed.MajorRecordFlagsRaw | InitiallyDisabledFlag
            : placed.MajorRecordFlagsRaw & ~InitiallyDisabledFlag;

    /// <summary>Ties a reference to the Solitude castle: it goes away and comes back with it.</summary>
    public static void FollowSolitudeCastle(PatchContext context, FormKey key) => SetParent(context, key, Forms.CastleTransportMarker);

    /// <summary>Ties a reference to a marker that nothing enables: off for good, even when a script enables it.</summary>
    public static void SwitchOff(PatchContext context, FormKey key) => SetParent(context, key, NewForms.OffMarker);

    private static void SetParent(PatchContext context, FormKey key, FormKey marker)
    {
        var parent = Parent(marker);
        switch (Placed(context, key))
        {
            case IPlacedNpc npc:
                npc.EnableParent = parent;
                break;
            case IPlacedObject obj:
                obj.EnableParent = parent;
                break;
            case var other:
                throw new PatcherException($"{key} : type de référence inattendu ({other.GetType().Name}).");
        }
    }

    public static EnableParent Parent(FormKey marker, bool opposite = false) => new()
    {
        Reference = marker.ToLink<IPlacedGetter>(),
        Flags = opposite ? EnableParent.Flag.SetEnableStateToOppositeOfParent : default,
    };

    /// <summary>Fails the build when the data no longer matches what the audit established (other mod version).</summary>
    public static void Require(bool condition, string change, string expectation)
    {
        if (!condition)
        {
            throw new PatcherException($"Changement {change} : {expectation}. DraculasCastle.esp n'est pas la version 2b auditée ?");
        }
    }
}
