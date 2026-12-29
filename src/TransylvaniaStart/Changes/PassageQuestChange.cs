using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>Expose the original dialogue stage as the first journal objective of Leo's own quest.</summary>
internal sealed class PassageQuestChange : IChange
{
    private const string Fragments = "DCT_MeetLeo";
    private const uint GuideAlias = 13;

    public string Id => "passage-quest";

    public string Title => "obtention du tome et rencontre avec Leo Belmont";

    public IReadOnlyList<ExpectedChange> Expected { get; } =
        [new(Forms.LeoQuest, "Stages", "Objectives", "Aliases", "NextAliasID", "VirtualMachineAdapter")];

    public void Apply(PatchContext context)
    {
        var story = context.Patch.Quests.GetOrAddAsOverride(context.LinkCache.Resolve<IQuestGetter>(Forms.LeoQuest));
        var adapter = story.VirtualMachineAdapter;
        Overrides.Require(story.Flags.HasFlag(Quest.Flag.StartGameEnabled)
            && story.NextAliasID == GuideAlias && story.Aliases.All(a => a.ID < GuideAlias)
            && story.Stages.SingleOrDefault(s => s.Index == 1)?.LogEntries.Count == 0
            && story.Objectives.All(o => o.Index > 1)
            && adapter is { Fragments.Count: 0, FileName: "" },
            Id, "étape 1 libre, alias et scripts de la quête de Leo conformes");

        // Alias 0 is filled and cleared by the follower controller. Keep it independent of the map target.
        story.Aliases.Add(new QuestAlias
        {
            ID = GuideAlias,
            Name = "DCT_LeoAtGate",
            Type = QuestAlias.TypeEnum.Reference,
            Flags = QuestAlias.Flag.Optional | QuestAlias.Flag.AllowDisabled | QuestAlias.Flag.AllowReserved | QuestAlias.Flag.AllowReuseInQuest,
            ForcedReference = Forms.LeoRef.ToNullableLink<IPlacedGetter>(),
        });
        story.NextAliasID = GuideAlias + 1;
        story.Objectives.Insert(0, new QuestObjective
        {
            Index = 1,
            Flags = default(QuestObjective.Flag),
            DisplayText = "Travel to Transylvania and meet Leo Belmont at the castle gates",
            Targets = [new QuestObjectiveTarget { AliasID = (int)GuideAlias, Flags = Quest.TargetFlag.CompassMarkerIgnoresLocks }],
        });
        // The original gate trigger can repeat stage 1 on an old save. Do not replace a later journal entry.
        var stageCheck = new GetStageConditionData();
        stageCheck.Quest.Link.SetTo(Forms.LeoQuest);
        story.Stages.Single(s => s.Index == 1).LogEntries.Add(new QuestLogEntry
        {
            Flags = default(QuestLogEntry.Flag),
            Conditions = [new ConditionFloat { Data = stageCheck, CompareOperator = CompareOperator.LessThan, ComparisonValue = 5 }],
            Entry = "A passage leads to Dracula's castle in Transylvania. I should look for Leo Belmont at the gates.",
        });
        Log(story, 5).Entry = "I met Leo Belmont at the gates of Dracula's castle in Transylvania. He wants help finding his friend. If I change my mind, I can find Leo at the Winking Skeever in Solitude.";
        Log(story, 50).Entry = "We've found the master of the castle and the one responsible for Ichigato's death. I think he's controlling the people downstairs. He must be stopped!";

        // Both replies end the introduction. Let the original dialogue choose the next objective and follower state.
        adapter!.Scripts.Add(Scripts.Entry(Fragments));
        adapter.FileName = Fragments;
        adapter.ExtraBindDataVersion = 2;
        foreach (ushort stage in new ushort[] { 5, 10 })
        {
            _ = Log(story, stage);
            adapter.Fragments.Add(new QuestScriptFragment
            {
                Stage = stage, StageIndex = 0, Unknown2 = 1, ScriptName = Fragments, FragmentName = $"Fragment_{stage}",
            });
        }

        context.Patch.Quests.Add(Listener());
    }

    private static QuestLogEntry Log(Quest story, ushort stage) =>
        story.Stages.Single(s => s.Index == stage).LogEntries.Single();

    // The setup quest has already stopped in existing saves. A separate player alias receives inventory events.
    private static Quest Listener()
    {
        var quest = new Quest(NewForms.TomeListener, SkyrimRelease.SkyrimSE)
        {
            EditorID = "DCT_TomeListener",
            Flags = Quest.Flag.StartGameEnabled | Quest.Flag.RunOnce,
            NextAliasID = 1,
        };
        quest.Aliases.Add(new QuestAlias
        {
            Name = "Player",
            Type = QuestAlias.TypeEnum.Reference,
            // Explicit, so that FNAM is written as the Creation Kit does for every alias (EngineShape).
            Flags = default(QuestAlias.Flag),
            ForcedReference = Forms.PlayerRef.ToNullableLink<IPlacedGetter>(),
        });
        quest.VirtualMachineAdapter = new QuestAdapter
        {
            Aliases =
            [
                new QuestFragmentAlias
                {
                    Property = new ScriptObjectProperty { Object = quest.ToLink(), Alias = 0, Name = string.Empty },
                    Scripts = [Scripts.Entry("DCT_TomeListener", ("Tome", NewForms.PassageTome),
                        ("Passage", NewForms.PassageSpell), ("Story", Forms.LeoQuest))],
                },
            ],
        };
        return quest;
    }
}
