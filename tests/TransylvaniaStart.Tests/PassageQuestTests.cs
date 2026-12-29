using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using TransylvaniaStart.Changes;

namespace TransylvaniaStart.Tests;

public class PassageQuestTests
{
    [Fact]
    public void The_listener_watches_the_player_for_the_passage_tome()
    {
        var fixture = Build();
        var quest = fixture.Patch.Quests[NewForms.TomeListener];
        Assert.True(quest.Flags.HasFlag(Quest.Flag.StartGameEnabled));
        var player = Assert.Single(quest.Aliases);
        Assert.Equal(Forms.PlayerRef, player.ForcedReference.FormKey);
        Assert.NotNull(player.Flags);
        var alias = Assert.Single(quest.VirtualMachineAdapter!.Aliases);
        Assert.Equal(quest.FormKey, alias.Property.Object.FormKey);
        Assert.Equal((int)player.ID, alias.Property.Alias);
        var listener = Assert.Single(alias.Scripts);
        Assert.Equal("DCT_TomeListener", listener.Name);
        var properties = listener.Properties.Cast<ScriptObjectProperty>().ToDictionary(p => p.Name, p => p.Object.FormKey);
        Assert.Equal(NewForms.PassageTome, properties["Tome"]);
        Assert.Equal(NewForms.PassageSpell, properties["Passage"]);
        Assert.Equal(Forms.LeoQuest, properties["Story"]);
    }

    [Fact]
    public void Both_replies_finish_the_same_objective_without_taking_over_the_follower_alias()
    {
        var fixture = Build();
        var story = fixture.Patch.Quests[Forms.LeoQuest];
        Assert.Equal(new ushort[] { 1, 5, 10 }, story.Objectives.Select(o => o.Index));
        var intro = Assert.Single(story.Stages.Single(s => s.Index == 1).LogEntries);
        var gate = Assert.IsType<ConditionFloat>(Assert.Single(intro.Conditions));
        Assert.Equal(Forms.LeoQuest, Assert.IsType<GetStageConditionData>(gate.Data).Quest.Link.FormKey);
        Assert.Equal(CompareOperator.LessThan, gate.CompareOperator);
        Assert.Equal(5, gate.ComparisonValue);
        var objective = story.Objectives[0];
        Assert.Contains("Transylvania", objective.DisplayText!.String, StringComparison.Ordinal);
        Assert.Contains("Leo Belmont", objective.DisplayText.String, StringComparison.Ordinal);
        var target = Assert.Single(objective.Targets!);
        Assert.NotEqual(0, target.AliasID);
        Assert.Equal(Forms.LeoRef, story.Aliases.Single(a => a.ID == target.AliasID).ForcedReference.FormKey);
        Assert.True(story.Aliases.Single(a => a.ID == 0).ForcedReference.IsNull);
        Assert.Equal("Original", story.VirtualMachineAdapter!.Scripts[0].Name);
        Assert.Equal("DCT_MeetLeo", story.VirtualMachineAdapter.FileName);
        var source = File.ReadAllText(Path.Combine(Workspace.Locate().PapyrusSourceDirectory, "DCT_MeetLeo.psc"));
        var fragments = story.VirtualMachineAdapter.Fragments;
        Assert.Equal([5, 10], fragments.Select(f => (int)f.Stage));
        Assert.All(fragments, f =>
        {
            Assert.Equal(0, f.StageIndex);
            Assert.Equal("DCT_MeetLeo", f.ScriptName);
            Assert.Contains($"Function {f.FragmentName}()", source, StringComparison.Ordinal);
        });
        Assert.Equal("Original log", story.Stages.Single(s => s.Index == 10).LogEntries.Single().Entry!.String);
        Assert.Empty(fixture.Original.Quests[Forms.LeoQuest].Stages[0].LogEntries);
    }

    [Fact]
    public void The_wait_package_covers_the_journey_but_not_refusal_or_recruitment()
    {
        var package = new Package(Forms.LeoStartPackage, SkyrimRelease.SkyrimSE);
        var stage = new GetStageConditionData();
        stage.Quest.Link.SetTo(Forms.LeoQuest);
        var condition = new ConditionFloat { Data = stage };
        package.Conditions.Add(condition);
        LeoChange.HoldUntilMet(package);
        Assert.Equal(CompareOperator.LessThanOrEqualTo, condition.CompareOperator);
        Assert.Equal(1, condition.ComparisonValue);
        Assert.Throws<PatcherException>(() => LeoChange.HoldUntilMet(package));
    }

    private static Synthetic Build()
    {
        var fixture = new Synthetic();
        var story = new Quest(Forms.LeoQuest, SkyrimRelease.SkyrimSE)
        {
            Flags = Quest.Flag.StartGameEnabled,
            NextAliasID = 13,
            Aliases = [new QuestAlias { Name = "Leo" }],
            VirtualMachineAdapter = new QuestAdapter { FileName = string.Empty, Scripts = [Scripts.Entry("Original")] },
            Objectives = [new QuestObjective { Index = 5 }, new QuestObjective { Index = 10 }],
            Stages = [new QuestStage { Index = 1 }],
        };
        foreach (ushort stage in new ushort[] { 5, 10, 50 })
        {
            story.Stages.Add(new QuestStage { Index = stage, LogEntries = [new QuestLogEntry { Entry = "Original log" }] });
        }

        fixture.Original.Quests.Add(story);
        new PassageQuestChange().Apply(new PatchContext(fixture.Cache, fixture.Original, fixture.Patch));
        return fixture;
    }
}
