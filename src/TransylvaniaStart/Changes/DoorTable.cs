using Mutagen.Bethesda.Plugins;

namespace TransylvaniaStart.Changes;

/// <summary>An outside door of the castle: at Solitude, its counterpart in Transylvania, and the interior door behind it.</summary>
/// <param name="Solitude">Door of the Solitude castle.</param>
/// <param name="Transylvania">Same door of the Transylvania castle.</param>
/// <param name="Interior">Interior door leading to it once the castle is in Transylvania.</param>
internal sealed record CastleDoor(FormKey Solitude, FormKey Transylvania, FormKey Interior);

/// <summary>
/// The 15 outside doors. The original leaves 12 of the Transylvania ones without destination and uses
/// <see cref="TowerThreeTop"/> as a shortcut from the entrance hall. Pairs share the same rotation, which identifies them.
/// </summary>
internal static class DoorTable
{
    // Wired by the original
    public static readonly CastleDoor Front = Door(0x0CDDA8, 0x4B1BE2, 0x4FE88C);
    public static readonly CastleDoor CountsQuarters = Door(0x1D3792, 0x4B1C04, 0x574138);

    // First bridge: entrance hall - tower 2
    public static readonly CastleDoor Hall = Door(0x1BA1E0, 0x4B1BEC, 0x57923B);
    public static readonly CastleDoor TowerTwoBottom = Door(0x1BA1E4, 0x4B1BEF, 0x1ECFAC);

    // Second bridge: tower 2 - tower 4
    public static readonly CastleDoor TowerTwoTop = Door(0x1BA1ED, 0x4B1BE9, 0x1ECFAB);
    public static readonly CastleDoor TowerFourBottom = Door(0x1BA1E8, 0x4B1BE7, 0x1ECFB2);

    // Third bridge: tower 4 - tower 1
    public static readonly CastleDoor TowerFourTop = Door(0x1BA1E2, 0x4B1BE5, 0x1ECFB5);
    public static readonly CastleDoor TowerOneBottom = Door(0x1BA1E6, 0x4B1BF0, 0x1D8ACE);

    // Fourth bridge: tower 1 - first portal tower
    public static readonly CastleDoor TowerOneTop = Door(0x267AAD, 0x4B1BEA, 0x1D8AD4);
    public static readonly CastleDoor PortalTowerOne = Door(0x267AAE, 0x4B1BE8, 0x26CBFD);

    // Fifth bridge, through the portal: second portal tower - tower 5
    public static readonly CastleDoor PortalTowerTwo = Door(0x271D42, 0x4B1BE6, 0x26CC04);
    public static readonly CastleDoor TowerFiveTop = Door(0x271D43, 0x4B1BED, 0x271D55);

    // Sixth bridge: tower 5 - tower 3
    public static readonly CastleDoor TowerFiveBottom = Door(0x1BA1DE, 0x4B1BEE, 0x271D5B);
    public static readonly CastleDoor TowerThreeBottom = Door(0x1BA1DD, 0x4B1BF1, 0x2B8537);

    // The Count's terrace
    public static readonly CastleDoor TowerThreeTop = Door(0x1BA1EA, 0x4B1BEB, 0x2B8545);

    /// <summary>Doors to wire: every one but the two the original wires.</summary>
    public static IReadOnlyList<CastleDoor> ToWire { get; } =
    [
        Hall, TowerTwoBottom, TowerTwoTop, TowerFourBottom, TowerFourTop, TowerOneBottom, TowerOneTop,
        PortalTowerOne, PortalTowerTwo, TowerFiveTop, TowerFiveBottom, TowerThreeBottom, TowerThreeTop,
    ];

    public static IReadOnlyList<CastleDoor> All { get; } = [Front, CountsQuarters, .. ToWire];

    /// <summary>
    /// Doors of the Solitude castle whose interior door leads to Transylvania in this plugin: each needs an interior door
    /// of its own. The three others have one in the original. Order fixes the FormKeys (<see cref="NewForms.SolitudeDoor"/>):
    /// append only.
    /// </summary>
    public static IReadOnlyList<(FormKey Solitude, FormKey Interior)> Shared { get; } =
        [.. ToWire.Where(d => d != Hall).Select(d => (d.Solitude, d.Interior)), (Forms.TerraceTrapdoor, Forms.HallTrapdoor)];

    private static CastleDoor Door(uint solitude, uint transylvania, uint interior) =>
        new(Forms.D(solitude), Forms.D(transylvania), Forms.D(interior));
}
