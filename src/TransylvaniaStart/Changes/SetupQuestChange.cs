using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>
/// One-shot quest run when the plugin first loads: moves Leo, and brings the castle to Transylvania in a save where the
/// original scripts already recorded another state.
/// </summary>
internal sealed class SetupQuestChange : IChange
{
    public string Id => "setup-quest";

    public string Title => "mise en place au premier chargement";

    public IReadOnlyList<ExpectedChange> Expected => [];

    public void Apply(PatchContext context)
    {
        var adapter = new QuestAdapter();
        adapter.Scripts.Add(Scripts.Entry(
            "DCT_SetupQuestScript",
            ("CastleTransportMarker", Forms.CastleTransportMarker),
            ("SolitudeDoorbell", Forms.SolitudeDoorbell),
            ("InsideDoorSolitude", Forms.InsideDoorSolitude),
            ("InsideDoorTransylvania", Forms.InsideDoorTransylvania),
            ("TowerDoorSolitude", Forms.TowerDoorSolitude),
            ("TowerDoorTransylvania", Forms.TowerDoorTransylvania),
            ("CountDoorSolitude", Forms.CountDoorSolitude),
            ("CountDoorTransylvania", Forms.CountDoorTransylvania),
            ("Leo", Forms.LeoRef),
            ("LeoQuest", Forms.LeoQuest),
            ("LeoStartMarker", NewForms.LeoStartMarker)));

        context.Patch.Quests.Add(new Quest(NewForms.SetupQuest, SkyrimRelease.SkyrimSE)
        {
            EditorID = "DCT_SetupQuest",
            Name = "Dracula's Castle - Transylvania Start",
            Flags = Quest.Flag.StartGameEnabled,
            NextAliasID = 0,
            VirtualMachineAdapter = adapter,
        });
    }
}
