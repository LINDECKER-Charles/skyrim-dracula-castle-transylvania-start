using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache.Internals.Implementations;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using TransylvaniaStart.Changes;
using TransylvaniaStart.Geometry;

namespace TransylvaniaStart.Verification;

internal sealed record CastleReport(IReadOnlyList<string> Problems, int Doors, int Landings, int Actors);

/// <summary>
/// Checks the castle as a whole over the final load order, before and after the Count's death: every active door leads
/// to a door that leads back, no way leads to the empty Solitude site, every arrival point and added actor stands on
/// walkable ground, only the new patrols roam the old castle site, and the way out ends on dry land.
/// </summary>
internal sealed class CastleVerifier
{
    /// <summary>One landing point of the original geometry is 18 units past the edge of its bridge navmesh.</summary>
    private const float MaxLandingGap = 32;
    private const float MaxActorGap = 1;
    private const float MaxHeight = 32;

    /// <summary>Room left between the return stone and the paths of the actors, and how far from the arrival it can be.</summary>
    private const float MinStoneGap = 48;
    private const float MaxStoneDistance = 400;

    private readonly ImmutableLoadOrderLinkCache<ISkyrimMod, ISkyrimModGetter> _loadOrder;
    private readonly NavmeshSurface _ground;
    private readonly IReadOnlyDictionary<FormKey, FormKey> _worlds;
    private readonly List<IPlacedGetter> _castleReferences;
    private readonly ModKey _patch;
    private readonly List<string> _problems = [];

    private CastleVerifier(IReadOnlyList<ISkyrimModGetter> mods)
    {
        _loadOrder = mods.ToImmutableLinkCache<ISkyrimMod, ISkyrimModGetter>();
        _patch = mods[^1].ModKey;
        var original = mods[^2];
        _ground = NavmeshSurface.Of(original.Worldspaces.First(w => w.FormKey == Forms.Transylvania));
        _worlds = Worlds([original, mods[^1]]);
        _castleReferences = [.. new[] { original, mods[^1] }
            .SelectMany(m => m.EnumerateMajorRecords<IPlacedGetter>())
            .Select(p => p.FormKey)
            .Distinct()
            .Select(k => _loadOrder.Resolve<IPlacedGetter>(k))];
    }

    /// <param name="mods">Masters of DraculasCastle.esp, DraculasCastle.esp, then this plugin.</param>
    public static CastleReport Verify(IReadOnlyList<ISkyrimModGetter> mods) => new CastleVerifier(mods).Run();

    private CastleReport Run()
    {
        var countAlive = new WorldState(_loadOrder, new HashSet<FormKey>());
        var countDead = new WorldState(_loadOrder, new HashSet<FormKey> { Forms.CountDeathMarker, Forms.FriendlyGuardMarker, Forms.TerraceStairs });

        var doors = CheckDoors(countAlive, "Comte vivant");
        CheckDoors(countDead, "Comte mort");
        CheckSolitude(countAlive, "Comte vivant");
        CheckSolitude(countDead, "Comte mort");
        var actors = CheckActors(countAlive);
        CheckWayOut();
        return new CastleReport([.. _problems.Distinct()], doors.Doors, doors.Landings, actors);
    }

    private (int Doors, int Landings) CheckDoors(WorldState state, string moment)
    {
        var (doors, landings) = (0, 0);
        foreach (var door in _castleReferences.OfType<IPlacedObjectGetter>().Where(d => d.TeleportDestination is not null && state.IsEnabled(d)))
        {
            if (IsClosedByScript(door.FormKey))
            {
                continue;
            }

            doors++;
            var teleport = door.TeleportDestination!;
            var target = _loadOrder.Resolve<IPlacedObjectGetter>(teleport.Door.FormKey);
            // Between two interiors, a disabled door is a secret passage that the player has not opened yet.
            var isOutside = !WorldOf(door.FormKey).IsNull || !WorldOf(target.FormKey).IsNull;
            if (isOutside && !state.IsEnabled(target))
            {
                _problems.Add($"{moment} : la porte {door.FormKey} mène à {target.FormKey}, désactivée.");
            }

            if (target.TeleportDestination?.Door.FormKey != door.FormKey)
            {
                _problems.Add($"{moment} : la porte {door.FormKey} mène à {target.FormKey}, qui ne ramène pas à elle.");
            }

            if (WorldOf(target.FormKey) == Forms.Tamriel)
            {
                _problems.Add($"{moment} : la porte {door.FormKey} mène au site vide de Solitude.");
            }
            else if (WorldOf(target.FormKey) == Forms.Transylvania)
            {
                landings++;
                CheckGround(teleport.Position, MaxLandingGap, $"arrivée de la porte {door.FormKey}");
            }
        }

        return (doors, landings);
    }

    /// <summary>The two secret trapdoors that their own script keeps disabled while the castle is in Transylvania.</summary>
    private static bool IsClosedByScript(FormKey door) => door == Forms.D(0x299D73) || door == Forms.D(0x31E571);

    private void CheckSolitude(WorldState state, string moment)
    {
        foreach (var placed in _castleReferences.Where(p => WorldOf(p.FormKey) == Forms.Tamriel))
        {
            if (placed.FormKey.ModKey == Forms.Transylvania.ModKey
                && SolitudeSite.Contains(placed.Placement().Position)
                && !SolitudeLeftovers.Kept.ContainsKey(placed.FormKey)
                && state.IsEnabled(placed))
            {
                _problems.Add($"{moment} : {placed.FormKey} reste actif près de Solitude.");
            }
        }
    }

    private int CheckActors(WorldState state)
    {
        var actors = _castleReferences.OfType<IPlacedNpcGetter>().Where(a => a.FormKey.ModKey == _patch).ToList();
        var patrols = ShorePatrolForms.Squads.SelectMany(s => new[] { s.Vampire, s.FirstHound, s.SecondHound }).ToHashSet();
        foreach (var actor in actors.Where(a => !patrols.Contains(a.FormKey)))
        {
            if (WorldOf(actor.FormKey) != Forms.Transylvania)
            {
                _problems.Add($"acteur du château hors de Transylvanie : {actor.FormKey}.");
            }

            CheckGround(actor.Placement().Position, MaxActorGap, $"acteur {actor.FormKey}");
        }

        CheckPatrols(state);
        CheckGround(_loadOrder.Resolve<IPlacedObjectGetter>(NewForms.LeoStartMarker).Placement().Position, MaxActorGap, "marqueur de Leo");
        return actors.Count + 1;
    }

    private void CheckPatrols(WorldState state)
    {
        var surface = ShorePatrolChange.DryShore(_loadOrder.Resolve<INavigationMeshGetter>(ShorePatrolForms.ShoreMesh));
        var shore = PositionOf(NewForms.ShoreMarker);
        foreach (var squad in ShorePatrolForms.Squads)
        {
            CheckActor(squad.Vampire, squad.VampireBase, squad.Markers[0], 1);
            CheckActor(squad.FirstHound, ShorePatrolForms.HoundBase, squad.Vampire, 0);
            CheckActor(squad.SecondHound, ShorePatrolForms.HoundBase, squad.Vampire, 0);
            for (var i = 0; i < squad.Markers.Count; i++)
            {
                var key = squad.Markers[i];
                var next = squad.Markers[(i + 1) % squad.Markers.Count];
                if (!_loadOrder.TryResolve<IPlacedObjectGetter>(key, out var marker)
                    || marker.Base.FormKey != ShorePatrolForms.PatrolIdleMarker
                    || marker.LinkedReferences is not [var link] || link.Reference.FormKey != next || !OnShore(marker))
                {
                    _problems.Add($"patrouille : étape absente, mal reliée ou hors du rivage ({key}).");
                }
            }
        }

        bool OnShore(IPlacedGetter reference)
        {
            var position = reference.Placement().Position;
            return WorldOf(reference.FormKey) == Forms.Tamriel && state.IsEnabled(reference)
                && SolitudeSite.Contains(position) && Vectors.HorizontalDistance(position, shore) >= 1024
                && surface.Closest(position, MaxHeight) is { } ground && Vectors.HorizontalDistance(position, ground) <= MaxActorGap;
        }

        void CheckActor(FormKey key, FormKey expectedBase, FormKey target, int tomes)
        {
            if (!_loadOrder.TryResolve<IPlacedNpcGetter>(key, out var actor) || !OnShore(actor)
                || actor.Base.FormKey != expectedBase || actor.LinkedReferences is not [var link] || link.Reference.FormKey != target
                || !_loadOrder.TryResolve<INpcGetter>(expectedBase, out var npc)
                || (npc.Items?.Where(i => i.Item.Item.FormKey == NewForms.PassageTome).Sum(i => i.Item.Count) ?? 0) != tomes
                || (tomes == 1 && npc.Configuration.TemplateFlags.HasFlag(NpcConfiguration.TemplateFlag.Inventory)))
            {
                _problems.Add($"patrouille : acteur, sol, lien ou inventaire incorrect ({key}, {tomes} tome attendu).");
            }
        }
    }

    private void CheckWayOut()
    {
        var tamriel = _loadOrder.Resolve<IWorldspaceGetter>(Forms.Tamriel);
        var shore = PositionOf(NewForms.ShoreMarker);
        if (WorldOf(NewForms.ShoreMarker) != Forms.Tamriel || shore.Z <= (tamriel.LandDefaults?.DefaultWaterHeight ?? float.MaxValue))
        {
            _problems.Add($"rive de Solitude : le repère n'est pas sur la terre ferme de Bordeciel ({shore}).");
        }

        var stone = PositionOf(NewForms.ReturnStoneRef);
        if (Vectors.HorizontalDistance(stone, PositionOf(Forms.TransylvaniaFrontMarker)) > MaxStoneDistance)
        {
            _problems.Add($"pierre de retour : trop loin du point d'arrivée ({stone}).");
        }

        var path = _ground.Closest(stone, MaxHeight);
        if (path is null || Vectors.HorizontalDistance(path.Value, stone) < MinStoneGap)
        {
            _problems.Add($"pierre de retour : sur le passage des personnages, ou loin de tout sol ({stone}).");
        }
    }

    private P3Float PositionOf(FormKey placed) => _loadOrder.Resolve<IPlacedObjectGetter>(placed).Placement().Position;

    private void CheckGround(P3Float position, float maxGap, string what)
    {
        var ground = _ground.Closest(position, MaxHeight);
        if (ground is null || Vectors.HorizontalDistance(ground.Value, position) > maxGap)
        {
            _problems.Add($"{what} : hors d'un sol praticable ({position}).");
        }
    }

    /// <summary>Worldspace of a reference, or the null key for an interior.</summary>
    private FormKey WorldOf(FormKey placed) => _worlds.GetValueOrDefault(placed, FormKey.Null);

    private static Dictionary<FormKey, FormKey> Worlds(IEnumerable<ISkyrimModGetter> mods)
    {
        var worlds = new Dictionary<FormKey, FormKey>();
        foreach (var world in mods.SelectMany(m => m.Worldspaces))
        {
            var cells = world.SubCells.SelectMany(b => b.Items).SelectMany(s => s.Items);
            foreach (var placed in cells.Append(world.TopCell).OfType<ICellGetter>().SelectMany(c => c.Persistent.Concat(c.Temporary)))
            {
                worlds[placed.FormKey] = world.FormKey;
            }
        }

        return worlds;
    }
}
