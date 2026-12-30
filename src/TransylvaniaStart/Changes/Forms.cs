using Mutagen.Bethesda.Plugins;

namespace TransylvaniaStart.Changes;

/// <summary>FormKeys of existing records, named after their EditorID when they have one.</summary>
internal static class Forms
{
    private static readonly ModKey Dracula = new("DraculasCastle", ModType.Plugin);
    private static readonly ModKey Skyrim = new("Skyrim", ModType.Master);

    public static FormKey D(uint id) => new(Dracula, id);

    public static FormKey S(uint id) => new(Skyrim, id);

    // Skyrim.esm
    public static readonly FormKey Tamriel = S(0x00003C);
    public static readonly FormKey PlayerRef = S(0x000014);
    public static readonly FormKey XMarkerHeading = S(0x000034);
    public static readonly FormKey VoiceEquipSlot = S(0x025BEE);
    public static readonly FormKey ForgeKeyword = S(0x088105);
    public static readonly FormKey VendorItemBook = S(0x0937A2);
    public static readonly FormKey VendorItemSpellTome = S(0x0937A5);
    public static readonly FormKey BurnedBook = S(0x0E3CB7);
    public static readonly FormKey DaedraHeart = S(0x03AD5B);
    public static readonly FormKey EbonyIngot = S(0x05AD9D);
    public static readonly FormKey PortalSound = S(0x04E793);
    public static readonly FormKey TeleportOutEffect = S(0x102731);
    public static readonly FormKey TeleportInEffect = S(0x102730);
    public static readonly FormKey TeleportIdle = S(0x07DDAB);
    public static readonly FormKey BlueLight = S(0x0137D9);
    public static readonly FormKey CastleMoveSound = S(0x10F722);

    /// <summary>XMarkerHeading by the entrance of the Winking Skeever.</summary>
    public static readonly FormKey WinkingSkeeverMarker = S(0x10C073);

    // DraculasCastle.esp: worldspace, location, state markers
    public static readonly FormKey Transylvania = D(0x4B1A2E);
    public static readonly FormKey CastleLocation = D(0x229E13);

    /// <summary>Enable parent of the Solitude castle: enabled = Solitude, disabled = Transylvania.</summary>
    public static readonly FormKey CastleTransportMarker = D(0x4FE88B);
    public static readonly FormKey CountDeathMarker = D(0x299D46);
    public static readonly FormKey FriendlyGuardMarker = D(0x58856D);

    // Interior doors that exist twice, one per castle position
    public static readonly FormKey InsideDoorSolitude = D(0x23959F);
    public static readonly FormKey InsideDoorTransylvania = D(0x4FE88C);
    public static readonly FormKey TowerDoorSolitude = D(0x239164);
    public static readonly FormKey TowerDoorTransylvania = D(0x57923B);
    public static readonly FormKey CountDoorSolitude = D(0x28581B);
    public static readonly FormKey CountDoorTransylvania = D(0x574138);

    // The lever that moves the castle, and the one that does nothing, in its place until the Count is dead
    public static readonly FormKey TransportLeverBase = D(0x4FE88D);
    public static readonly FormKey RealTransportLever = D(0x4FE88E);
    public static readonly FormKey FakeTransportLever = D(0x57923C);

    /// <summary>Front door of the Solitude castle.</summary>
    public static readonly FormKey FrontDoorSolitude = D(0x0CDDA8);

    /// <summary>The chain that opens it the first time. <see cref="SolitudeDoorbell"/> then takes its place.</summary>
    public static readonly FormKey FirstChainSolitude = D(0x187595);

    // Arrival points
    /// <summary>HO20_CastleEntranceMarker: where the teleport spell leads while the castle is at Solitude.</summary>
    public static readonly FormKey SolitudeCastleMarker = D(0x1E3A49);
    public static readonly FormKey TransylvaniaFrontMarker = D(0x4B1C17);

    /// <summary>Effect of the teleport spell given after the Count's death.</summary>
    public static readonly FormKey TeleportEffect = D(0x1DE944);

    /// <summary>aaaSpookHolding: the author's holding cell, without door.</summary>
    public static readonly FormKey HoldingCell = D(0x1F2D90);

    // Shortcut from the Count's terrace down to the entrance hall
    public static readonly FormKey HallTrapdoor = D(0x28621D);
    public static readonly FormKey TerraceTrapdoor = D(0x28621C);
    public static readonly FormKey TerraceStairs = D(0x294BF7);
    public static readonly FormKey SolitudeDoorbell = D(0x0A89CE);

    // Leo Belmont ("Katsenberg")
    public static readonly FormKey LeoRef = D(0x29A72F);
    public static readonly FormKey LeoQuest = D(0x118555);
    public static readonly FormKey LeoStartPackage = D(0x2E19F9);
    public static readonly FormKey LeoRefusePackage = D(0x2E1A06);

    // Castle guards, friendly once the Count is dead
    public static readonly FormKey FriendlyGiant1 = D(0x299D48);
    public static readonly FormKey FriendlyGiant2 = D(0x299D47);
    public static readonly FormKey FriendlyGiantHome1 = D(0x20C429);
    public static readonly FormKey FriendlyGiantHome2 = D(0x2FB1D6);
}
