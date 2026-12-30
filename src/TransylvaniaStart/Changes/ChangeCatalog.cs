namespace TransylvaniaStart.Changes;

/// <summary>
/// Ordered list of the changes applied by <c>build</c>. To add a change: implement <see cref="IChange"/> in this folder and
/// append an instance below; later changes see the overrides made by earlier ones on <see cref="PatchContext.Patch"/>.
/// Several changes may override the same record: <c>verify</c> allows the union of their declared fields.
/// </summary>
internal static class ChangeCatalog
{
    public static IReadOnlyList<IChange> All { get; } =
    [
        new InitialStateChange(),
        new TowerDoorsChange(),
        new TerraceShortcutChange(),
        new EncountersChange(),
        new SolitudeCleanupChange(),
        new CastleGuardsChange(),
        new LeoChange(),
        new PassageSpellChange(),
        new WayOutChange(),
        new SetupQuestChange(),
        new PassageQuestChange(),
        new ShorePatrolChange(),
        new SolitudeDoorsChange(),
        new CastleLeverChange(),
        new MenuChange(),
    ];
}
