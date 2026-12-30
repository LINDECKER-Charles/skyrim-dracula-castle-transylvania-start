using Mutagen.Bethesda.Plugins;

namespace TransylvaniaStart.Changes;

/// <summary>
/// The state the original reaches when its lever is pulled, from the start of the game: Solitude castle off,
/// interior doors to Transylvania. That lever is off for good, <see cref="CastleLeverChange"/> replaces it.
/// </summary>
internal sealed class InitialStateChange : IChange
{
    public const string OffMarkerEditorId = "DCT_OffMarker";

    private static readonly FormKey[] Off = [Forms.CastleTransportMarker, Forms.InsideDoorSolitude, Forms.TowerDoorSolitude, Forms.CountDoorSolitude];
    private static readonly FormKey[] On = [Forms.InsideDoorTransylvania, Forms.TowerDoorTransylvania, Forms.CountDoorTransylvania];

    public string Id => "initial-state";

    public string Title => "château en Transylvanie dès le début, levier d'origine retiré";

    public IReadOnlyList<ExpectedChange> Expected { get; } =
    [
        .. Off.Concat(On).Select(k => new ExpectedChange(k, Overrides.InitialStateFields)),
        new(Forms.RealTransportLever, "EnableParent"),
    ];

    public void Apply(PatchContext context)
    {
        var offMarker = PlacedReferences.Marker(NewForms.OffMarker, OffMarkerEditorId, default, 0);
        Overrides.SetInitiallyDisabled(offMarker, true);
        PlacedReferences.AddPersistentToCell(context, Forms.HoldingCell, offMarker);

        foreach (var key in Off)
        {
            Overrides.SetInitiallyDisabled(Overrides.Placed(context, key), true);
        }

        foreach (var key in On)
        {
            Overrides.SetInitiallyDisabled(Overrides.Placed(context, key), false);
        }

        Overrides.SwitchOff(context, Forms.RealTransportLever);
    }
}
