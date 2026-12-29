using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using TransylvaniaStart.Geometry;
using static TransylvaniaStart.Changes.ShorePatrolForms;

namespace TransylvaniaStart.Changes;

/// <summary>Two independent patrols on the former castle shore. Only their leaders carry the passage tome.</summary>
internal sealed class ShorePatrolChange : IChange
{
    public string Id => "shore-patrols";

    public string Title => "deux patrouilles de vampires et chiens de mort sur la rive de Solitude";

    public IReadOnlyList<ExpectedChange> Expected => [];

    public void Apply(PatchContext context)
    {
        var surface = DryShore(context.LinkCache.Resolve<INavigationMeshGetter>(ShoreMesh));
        context.Patch.Packages.Add(FollowLeader(context));
        var hound = ActorBase(context, HoundTemplate, HoundBase, "DCT_ShoreDeathHound");
        hound.Packages.Add(FollowPackage.ToLink<IPackageGetter>());
        hound.Packages.Add(SandboxPackage.ToLink<IPackageGetter>());
        context.Patch.Npcs.Add(hound);

        foreach (var squad in Squads)
        {
            var prefix = $"DCT_Shore{squad.Name}";
            var vampire = ActorBase(context, squad.VampireTemplate, squad.VampireBase, prefix + "Vampire");
            // Keep the vampire's own outfit, weapons and VampireFaction. The parent would also add PreyFaction.
            vampire.Configuration.TemplateFlags &= ~(NpcConfiguration.TemplateFlag.Inventory | NpcConfiguration.TemplateFlag.Factions);
            vampire.Items ??= [];
            vampire.Items.Add(new ContainerEntry { Item = new ContainerItem { Item = NewForms.PassageTome.ToLink<IItemGetter>(), Count = 1 } });
            vampire.Packages.Add(PatrolPackage.ToLink<IPackageGetter>());
            context.Patch.Npcs.Add(vampire);

            Place(squad.Vampire, "VampireRef", squad.VampireBase, squad.LeaderStart, squad.Markers[0]);
            Place(squad.FirstHound, "Hound01", HoundBase, squad.FirstHoundStart, squad.Vampire);
            Place(squad.SecondHound, "Hound02", HoundBase, squad.SecondHoundStart, squad.Vampire);
            for (var i = 0; i < squad.Markers.Count; i++)
            {
                var next = (i + 1) % squad.Markers.Count;
                var point = squad.Route[i];
                var destination = squad.Route[next];
                var heading = MathF.Atan2(destination.X - point.X, destination.Y - point.Y);
                var marker = PlacedReferences.Marker(squad.Markers[i], $"{prefix}Stop{i + 1}", Ground(surface, point), heading);
                marker.Base = PatrolIdleMarker.ToNullableLink<IPlaceableObjectGetter>();
                // The topic data closes the patrol block: the Creation Kit always writes one, empty if need be (EngineShape).
                marker.Patrol = new Patrol { IdleTime = 3, Topics = [new TopicReference()] };
                marker.LinkedReferences.Add(Link(squad.Markers[next]));
                PlacedReferences.AddPersistent(context, Forms.Tamriel, marker);
            }

            void Place(FormKey key, string suffix, FormKey actor, P2Int xy, FormKey target)
            {
                var position = Ground(surface, xy);
                PlacedReferences.AddPersistent(context, Forms.Tamriel, new PlacedNpc(key, SkyrimRelease.SkyrimSE)
                {
                    EditorID = prefix + suffix,
                    Base = actor.ToNullableLink<INpcGetter>(),
                    Placement = new Placement { Position = position, Rotation = new P3Float(0, 0, squad.Heading) },
                    LinkedReferences = [Link(target)],
                });
            }
        }
    }

    private static LinkedReferences Link(FormKey target) => new() { Reference = target.ToLink<IPlacedGetter>() };

    private static Npc ActorBase(PatchContext context, FormKey source, FormKey key, string name)
    {
        // Traits come from the original base, whose FormID owns the FaceGen assets.
        var npc = context.LinkCache.Resolve<INpcGetter>(source).Duplicate(key);
        npc.EditorID = name;
        npc.Template = source.ToNullableLink<INpcSpawnGetter>();
        npc.Configuration.TemplateFlags |= NpcConfiguration.TemplateFlag.Traits;
        npc.Configuration.TemplateFlags &= ~NpcConfiguration.TemplateFlag.AIPackages;
        npc.Packages.Clear();
        return npc;
    }

    private Package FollowLeader(PatchContext context)
    {
        var follow = context.LinkCache.Resolve<IPackageGetter>(FollowSource).Duplicate(FollowPackage);
        follow.EditorID = "DCT_ShoreFollowLeader";
        Overrides.Require(follow.Conditions.Count == 0 && follow.Data[0] is PackageDataTarget, Id, "la cible du suivi est disponible");
        ((PackageDataTarget)follow.Data[0]).Target = new PackageTargetLinkedReference();
        // When the leader dies the next package takes over, close to the hound's original position.
        follow.Conditions.Add(new ConditionFloat
        {
            Data = new GetDeadConditionData { RunOnType = Condition.RunOnType.LinkedReference },
            CompareOperator = CompareOperator.EqualTo,
            ComparisonValue = 0,
        });
        return follow;
    }

    internal static NavmeshSurface DryShore(INavigationMeshGetter mesh)
    {
        var data = mesh.Data ?? throw new PatcherException($"Navmesh {mesh.FormKey} de la rive sans données.");
        var v = data.Vertices;
        return new NavmeshSurface([.. data.Triangles
            .Where(t => (t.Flags & (NavmeshTriangle.Flag.Water | NavmeshTriangle.Flag.Deleted)) == 0)
            .Select(t => new NavTriangle(v[t.Vertices.X], v[t.Vertices.Y], v[t.Vertices.Z]))]);
    }

    private P3Float Ground(NavmeshSurface surface, P2Int xy)
    {
        var ground = surface.Closest(new P3Float(xy.X, xy.Y, -13850), 128);
        Overrides.Require(ground is { } p && p.X == xy.X && p.Y == xy.Y, Id, $"sol sec sous la patrouille en {xy}");
        return ground!.Value;
    }
}
