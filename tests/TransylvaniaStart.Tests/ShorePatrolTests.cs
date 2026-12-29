using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using TransylvaniaStart.Changes;
using static TransylvaniaStart.Changes.ShorePatrolForms;

namespace TransylvaniaStart.Tests;

public class ShorePatrolTests
{
    [Fact]
    public void The_ids_of_the_patrols_are_stable()
    {
        Assert.Equal(0x902u, HoundBase.ID);
        Assert.Equal(0x903u, FollowPackage.ID);
        Assert.Equal([0x900u, 0x910u, 0x911u, 0x912u, 0x913u, 0x914u, 0x915u, 0x916u], Ids(Squads[0]));
        Assert.Equal([0x901u, 0x920u, 0x921u, 0x922u, 0x923u, 0x924u, 0x925u, 0x926u], Ids(Squads[1]));

        static uint[] Ids(ShorePatrolSquad s) =>
            [s.VampireBase.ID, s.Vampire.ID, s.FirstHound.ID, s.SecondHound.ID, .. s.Markers.Select(m => m.ID)];
    }

    [Fact]
    public void The_two_squads_follow_separate_closed_routes()
    {
        var patch = Build();
        var placed = patch.Worldspaces[Forms.Tamriel].TopCell!.Persistent.ToDictionary(r => r.FormKey);
        Assert.Equal(14, placed.Count);
        Assert.Equal(2, Squads.Count);
        foreach (var squad in Squads)
        {
            var leader = Assert.IsType<PlacedNpc>(placed[squad.Vampire]);
            Assert.Equal(squad.VampireBase, leader.Base.FormKey);
            Assert.Equal(squad.Markers[0], Assert.Single(leader.LinkedReferences).Reference.FormKey);
            foreach (var key in new[] { squad.FirstHound, squad.SecondHound })
            {
                var hound = Assert.IsType<PlacedNpc>(placed[key]);
                Assert.Equal(HoundBase, hound.Base.FormKey);
                Assert.Equal(leader.FormKey, Assert.Single(hound.LinkedReferences).Reference.FormKey);
            }

            Assert.Equal(4, squad.Markers.Count);
            for (var i = 0; i < squad.Markers.Count; i++)
            {
                var marker = Assert.IsType<PlacedObject>(placed[squad.Markers[i]]);
                Assert.Equal(PatrolIdleMarker, marker.Base.FormKey);
                var topic = Assert.IsType<TopicReference>(Assert.Single(marker.Patrol!.Topics));
                Assert.True(topic.Reference.IsNull);
                Assert.Equal(squad.Markers[(i + 1) % squad.Markers.Count], Assert.Single(marker.LinkedReferences).Reference.FormKey);
            }
        }
    }

    [Fact]
    public void Only_leaders_have_a_tome_and_their_faces_still_come_from_the_templates()
    {
        var patch = Build();
        Assert.Equal(3, patch.Npcs.Count);
        Assert.Empty(patch.Npcs[HoundBase].Items ?? []);
        foreach (var squad in Squads)
        {
            var vampire = patch.Npcs[squad.VampireBase];
            Assert.Equal(squad.VampireTemplate, vampire.Template.FormKey);
            Assert.True(vampire.Configuration.TemplateFlags.HasFlag(NpcConfiguration.TemplateFlag.Traits));
            Assert.False(vampire.Configuration.TemplateFlags.HasFlag(NpcConfiguration.TemplateFlag.Inventory));
            Assert.False(vampire.Configuration.TemplateFlags.HasFlag(NpcConfiguration.TemplateFlag.AIPackages));
            Assert.Equal(PatrolPackage, Assert.Single(vampire.Packages).FormKey);
            Assert.Equal(1, Assert.Single(vampire.Items!, i => i.Item.Item.FormKey == NewForms.PassageTome).Item.Count);
        }
    }

    [Fact]
    public void Hounds_follow_their_living_leader_then_fall_back_to_their_home_area()
    {
        var patch = Build();
        var hound = patch.Npcs[HoundBase];
        Assert.False(hound.Configuration.TemplateFlags.HasFlag(NpcConfiguration.TemplateFlag.AIPackages));
        Assert.Equal([FollowPackage, SandboxPackage], hound.Packages.Select(p => p.FormKey));
        var follow = patch.Packages[FollowPackage];
        var target = Assert.IsType<PackageDataTarget>(follow.Data[0]);
        Assert.True(Assert.IsType<PackageTargetLinkedReference>(target.Target).Keyword.IsNull);
        var condition = Assert.IsType<ConditionFloat>(Assert.Single(follow.Conditions));
        Assert.Equal(Condition.RunOnType.LinkedReference, Assert.IsType<GetDeadConditionData>(condition.Data).RunOnType);
        Assert.Equal(CompareOperator.EqualTo, condition.CompareOperator);
        Assert.Equal(0, condition.ComparisonValue);
    }

    [Theory]
    [InlineData(NavmeshTriangle.Flag.Water)]
    [InlineData(NavmeshTriangle.Flag.Deleted)]
    public void A_water_or_deleted_triangle_cannot_support_a_patrol(NavmeshTriangle.Flag flag) =>
        Assert.Throws<PatcherException>(() => Build(flag));

    private static SkyrimMod Build(NavmeshTriangle.Flag flag = 0)
    {
        var s = new Synthetic();
        const SkyrimRelease release = SkyrimRelease.SkyrimSE;
        var cell = new Cell(Forms.S(0xD74), release);
        cell.NavigationMeshes.Add(new NavigationMesh(ShoreMesh, release)
        {
            Data = new NavigationMeshData
            {
                Vertices = [new(-62000, 85000, -13850), new(-52000, 85000, -13850), new(-62000, 95000, -13850)],
                Triangles = [new NavmeshTriangle { Vertices = new(0, 1, 2), Flags = flag }],
            },
        });
        s.Original.Worldspaces.Add(new Worldspace(Forms.Tamriel, release) { TopCell = cell });
        foreach (var key in Squads.Select(q => q.VampireTemplate).Append(HoundTemplate))
        {
            var npc = new Npc(key, release);
            npc.Configuration.TemplateFlags = NpcConfiguration.TemplateFlag.AIPackages | NpcConfiguration.TemplateFlag.Inventory;
            s.Original.Npcs.Add(npc);
        }

        var follow = new Package(FollowSource, release);
        follow.Data[0] = new PackageDataTarget { Target = new PackageTargetSpecificReference { Reference = Forms.S(0x14).ToLink<IPlacedGetter>() } };
        s.Original.Packages.Add(follow);
        new ShorePatrolChange().Apply(new PatchContext(s.Cache, s.Original, s.Patch));
        return s.Patch;
    }
}
