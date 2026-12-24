using Mutagen.Bethesda.Plugins;

namespace TransylvaniaStart.Changes;

/// <summary>
/// The state the original reaches when its lever is pulled, from the start of the game: Solitude castle off,
/// interior doors to Transylvania. The lever stays in place but no longer moves the castle back.
/// </summary>
internal sealed class InitialStateChange : IChange
{
    private static readonly FormKey[] Off = [Forms.CastleTransportMarker, Forms.InsideDoorSolitude, Forms.TowerDoorSolitude, Forms.CountDoorSolitude];
    private static readonly FormKey[] On = [Forms.InsideDoorTransylvania, Forms.TowerDoorTransylvania, Forms.CountDoorTransylvania];

    public string Id => "initial-state";

    public string Title => "château en Transylvanie dès le début, levier neutralisé";

    public IReadOnlyList<ExpectedChange> Expected { get; } =
    [
        .. Off.Concat(On).Select(k => new ExpectedChange(k, Overrides.InitialStateFields)),
        new(Forms.RealTransportLever, "EnableParent"),
        new(Forms.FakeTransportLever, "EnableParent"),
    ];

    public void Apply(PatchContext context)
    {
        foreach (var key in Off)
        {
            Overrides.SetInitiallyDisabled(Overrides.Placed(context, key), true);
        }

        foreach (var key in On)
        {
            Overrides.SetInitiallyDisabled(Overrides.Placed(context, key), false);
        }

        Overrides.SwitchOff(context, Forms.RealTransportLever);
        Overrides.PlacedObject(context, Forms.FakeTransportLever).EnableParent = null;
    }
}
