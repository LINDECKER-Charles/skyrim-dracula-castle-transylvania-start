using Mutagen.Bethesda.Plugins;
using Noggog;
using TransylvaniaStart.Patching;

namespace TransylvaniaStart.Changes;

/// <summary>One persistent squad. IDs within each block are part of the save contract.</summary>
internal sealed record ShorePatrolSquad(
    string Name,
    FormKey VampireTemplate,
    FormKey VampireBase,
    FormKey Vampire,
    FormKey FirstHound,
    FormKey SecondHound,
    IReadOnlyList<FormKey> Markers,
    P2Int LeaderStart,
    P2Int FirstHoundStart,
    P2Int SecondHoundStart,
    float Heading,
    IReadOnlyList<P2Int> Route);

internal static class ShorePatrolForms
{
    private static FormKey N(uint id) => new(PatchBuilder.PatchKey, id);

    public static readonly FormKey HoundBase = N(0x902);
    public static readonly FormKey FollowPackage = N(0x903);
    public static readonly FormKey HoundTemplate = new(new ModKey("Dawnguard", ModType.Master), 0x00C5EF);
    public static readonly FormKey PatrolPackage = Forms.S(0x01A733); // DefaultPatrolLinkedRefNoConvo
    public static readonly FormKey FollowSource = Forms.S(0x04B037); // DefaultFollowPlayer
    public static readonly FormKey SandboxPackage = Forms.S(0x09361E); // DefaultSandboxEditorLocation256
    public static readonly FormKey PatrolIdleMarker = Forms.S(0x0140BD);
    public static readonly FormKey ShoreMesh = Forms.D(0x258718);

    // Both loops stay on the same dry mesh, south and east of the return point and clear of the camp.
    public static IReadOnlyList<ShorePatrolSquad> Squads { get; } =
    [
        new("West", Forms.S(0x033424), N(0x900), N(0x910), N(0x911), N(0x912),
            [N(0x913), N(0x914), N(0x915), N(0x916)],
            new(-59900, 86650), new(-60060, 86740), new(-60060, 86560), MathF.PI / 2,
            [new(-59300, 86600), new(-59400, 86980), new(-59950, 86940), new(-60200, 86520)]),
        new("East", Forms.S(0x03315A), N(0x901), N(0x920), N(0x921), N(0x922),
            [N(0x923), N(0x924), N(0x925), N(0x926)],
            new(-57800, 87400), new(-57700, 87560), new(-57890, 87560), MathF.PI,
            [new(-57700, 86950), new(-58340, 87080), new(-58050, 87410), new(-57630, 87660)]),
    ];
}
