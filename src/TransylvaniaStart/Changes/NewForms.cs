using Mutagen.Bethesda.Plugins;
using TransylvaniaStart.Patching;

namespace TransylvaniaStart.Changes;

/// <summary>
/// FormKeys of the records this plugin adds. Fixed by hand: saves refer to them, so a published value never changes
/// and is never reused.
/// </summary>
internal static class NewForms
{
    private static FormKey N(uint id) => new(PatchBuilder.PatchKey, id);

    public static readonly FormKey SetupQuest = N(0x800);
    public static readonly FormKey PassageEffect = N(0x801);
    public static readonly FormKey PassageSpell = N(0x802);
    public static readonly FormKey PassageTome = N(0x803);
    public static readonly FormKey PassageRecipe = N(0x804);
    public static readonly FormKey CombatMessage = N(0x805);
    public static readonly FormKey ReturnStone = N(0x806);
    public static readonly FormKey TomeListener = N(0x807);
    public static readonly FormKey LeverEnabled = N(0x808);
    public static readonly FormKey MenuQuest = N(0x809);
    public static readonly FormKey CastleLever = N(0x80A);
    public static readonly FormKey ToSolitudeMessage = N(0x80B);
    public static readonly FormKey ToTransylvaniaMessage = N(0x80C);
    public static readonly FormKey LeverOffMessage = N(0x80D);

    public static readonly FormKey ReturnMarker = N(0x810);
    public static readonly FormKey LeoStartMarker = N(0x811);
    public static readonly FormKey TerraceTrapdoor = N(0x812);
    public static readonly FormKey TerraceStairs = N(0x813);
    public static readonly FormKey GuardHome1 = N(0x814);
    public static readonly FormKey GuardHome2 = N(0x815);
    public static readonly FormKey Guard1 = N(0x816);
    public static readonly FormKey Guard2 = N(0x817);
    public static readonly FormKey ShoreMarker = N(0x818);
    public static readonly FormKey ReturnStoneRef = N(0x819);
    public static readonly FormKey ReturnStoneLight = N(0x81A);
    public static readonly FormKey EnemyExileMarker = N(0x81B);
    public static readonly FormKey CastleLeverRef = N(0x81C);
    public static readonly FormKey OffMarker = N(0x81D);
    public static readonly FormKey SolitudeFrontMarker = N(0x81E);

    /// <summary>First ID of the Transylvania copies of the encounters (<see cref="EncounterTable"/>), in table order.</summary>
    public const uint FirstEncounter = 0x820;

    public static FormKey Encounter(int index) => N(FirstEncounter + (uint)index);

    /// <summary>First ID of the interior doors to the Solitude castle (<see cref="DoorTable.Shared"/>), in table order.</summary>
    public const uint FirstSolitudeDoor = 0x840;

    public static FormKey SolitudeDoor(int index) => N(FirstSolitudeDoor + (uint)index);
}
