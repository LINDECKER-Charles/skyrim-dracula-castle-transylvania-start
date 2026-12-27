using Mutagen.Bethesda.Plugins;
using Noggog;

namespace TransylvaniaStart.Changes;

/// <summary>An actor or trigger outside the Solitude castle that the Transylvania castle lacks.</summary>
/// <param name="Source">The Solitude reference, copied then switched off.</param>
/// <param name="Anchor">Door of the same section: the sections of the two castles are not offset by the same vector.</param>
/// <param name="Position">Explicit position, where the surroundings differ too much to follow the anchor.</param>
/// <param name="IsTrigger">A quest trigger instead of an enemy.</param>
internal sealed record Encounter(FormKey Source, CastleDoor Anchor, P3Float? Position = null, bool IsTrigger = false);

/// <summary>
/// Order fixes the FormKeys of the copies (<see cref="NewForms.Encounter"/>): append only.
/// </summary>
internal static class EncounterTable
{
    // Foot of the entrance stairs, on both sides of the path.
    public static readonly P3Float EntranceLeft = new(1010, -2100, -27032);
    public static readonly P3Float EntranceRight = new(1930, -2300, -27351);

    public static IReadOnlyList<Encounter> All { get; } =
    [
        // Entrance
        At(0x262A71, DoorTable.Front, EntranceLeft),
        At(0x262A72, DoorTable.Front, EntranceRight),

        // First bridge
        At(0x2D257A, DoorTable.TowerTwoBottom),
        At(0x2B85AD, DoorTable.TowerTwoBottom),
        At(0x2D2579, DoorTable.TowerTwoBottom),
        At(0x05C633, DoorTable.TowerTwoBottom),

        // Second bridge
        At(0x2B85AF, DoorTable.TowerFourBottom),
        At(0x2D2578, DoorTable.TowerFourBottom),
        At(0x05C634, DoorTable.TowerFourBottom),
        At(0x2D2577, DoorTable.TowerTwoTop),

        // Third bridge
        At(0x2B85B2, DoorTable.TowerFourTop),
        At(0x2D257C, DoorTable.TowerFourTop),
        At(0x2D257B, DoorTable.TowerFourTop),
        At(0x2D2575, DoorTable.TowerOneBottom),
        At(0x2D2576, DoorTable.TowerOneBottom),

        // Sixth bridge
        At(0x2B85B1, DoorTable.TowerThreeBottom),
        At(0x2D257E, DoorTable.TowerThreeBottom),

        // The Count's terrace
        At(0x2B85B3, DoorTable.CountsQuarters),
        At(0x2B85B4, DoorTable.CountsQuarters),

        // Triggers: Leo's quest start, first bridge reached, removal of the hall witches
        Trigger(0x37F060, DoorTable.Front),
        Trigger(0x3CAF8F, DoorTable.Hall),
        Trigger(0x20217E, DoorTable.CountsQuarters),
    ];

    private static Encounter At(uint source, CastleDoor anchor, P3Float? position = null) => new(Forms.D(source), anchor, position);

    private static Encounter Trigger(uint source, CastleDoor anchor) => new(Forms.D(source), anchor, IsTrigger: true);
}
