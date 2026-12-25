using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace GameAssets;

/// <summary>
/// One place of the castle as the engine assembles it over the load order of DraculasCastle.esp: every enabled reference
/// with its mesh, placement and light, the actors' bodies, and outdoors the landscape. Writes scenes/NAME.json, and the
/// meshes and textures it names under data/, from the original mod's folder first, then from the vanilla archives.
/// No other mod of the user's load order is read.
/// </summary>
internal static partial class Scene
{
    // Engine markers and helpers: never visible in game.
    [GeneratedRegex(@"(^|/)(marker|effects/fxcameraattach)|marker[^/]*\.nif$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Helper();

    [GeneratedRegex(@"[\x20-\x7e]{3,}?\.dds", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TexturePath();

    /// <param name="enabled">Markers the scene treats as enabled, whatever their own flag: the point of the story shown.</param>
    /// <param name="props">JSON list of what is laid out for the picture: form ("03AD5B:Skyrim.esm": an item, or the reference
    /// of an actor, to stand where the scripts take it), position, rotation, and the group an item fades with, if any.</param>
    public static int Export(string data, string plugin, string patch, string modFolder, string output, string place, (int X, int Y, int Radius)? area,
        string? props, IReadOnlyList<string> enabled)
    {
        using var order = LoadOrder.Open(data, plugin, patch);
        var forced = enabled.Select(id => new FormKey(order.Mods[^2].ModKey, Convert.ToUInt32(id, 16))).ToHashSet();
        var cells = area is { } a ? WorldCells(order, place, a) : InteriorCells(order, place);
        var refs = cells.SelectMany(Records.Placed).Select(p => p.Placed)
            .GroupBy(p => p.FormKey).Select(g => g.Last())
            .Where(p => !p.IsDeleted && InArea(p, area) && IsEnabled(order, p, forced))
            .OrderBy(p => p.FormKey.ToString(), StringComparer.Ordinal).ToList();

        var laid = Props(order, props);
        var objects = refs.OfType<IPlacedObjectGetter>().Select(o => Object(order, o)).OfType<ObjectOut>()
            .Concat(laid.Where(p => p.Form is not IPlacedNpcGetter).Select((p, i) => Item(order, p.Prop, p.Form, i))).ToList();
        var actors = refs.OfType<IPlacedNpcGetter>().Select(n => Actor(order, n))
            .Concat(laid.Select(p => p.Form is IPlacedNpcGetter n ? Moved(order, p.Prop, n) : null))
            .OfType<ActorBody>().ToList();
        var land = area is null ? [] : cells.Select(c => Land(order, c)).OfType<LandOut>()
            .GroupBy(l => (l.X, l.Y)).Select(g => g.Last()).ToList();
        var first = cells[^1];
        Json.Write(Path.Combine(output, "scenes"), $"{place}.json", new
        {
            place,
            name = first.Name?.String,
            ambient = area is null ? Ambient(order, first) : null,
            objects,
            actors,
            land,
            water = area is null ? null : Water(order, place),
        });

        var files = new AssetFiles(data, modFolder, Path.Combine(output, "data"));
        var meshes = objects.Select(o => o.Model).Concat(actors.SelectMany(b => b.Models)).OfType<string>().Distinct().ToList();
        var textures = objects.SelectMany(o => o.Textures ?? []).SelectMany(t => t.Maps)
            .Concat(actors.SelectMany(b => b.Skins).SelectMany(t => t.Maps))
            .Concat(land.SelectMany(l => l.Layers).SelectMany(l => l.Maps)).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var missing = new List<string>();
        foreach (var mesh in meshes)
        {
            if (files.Copy(mesh) is not { } bytes)
            {
                missing.Add(mesh);
                continue;
            }
            textures.UnionWith(TexturePath().Matches(Encoding.Latin1.GetString(bytes)).Select(m => TextureFile(m.Value)).OfType<string>());
        }
        missing.AddRange(actors.Select(a => a.Pose).OfType<PoseOut>().SelectMany(p => new[] { p.Skeleton, p.Idle }).Distinct()
            .Where(f => files.Copy(f) is null));
        missing.AddRange(textures.Order(StringComparer.Ordinal).Where(t => files.Copy(t) is null));
        Console.WriteLine($"{place}: {objects.Count} objects ({objects.Count(o => o.Light is not null)} lights), {actors.Count} actors, "
            + $"{land.Count} landscapes, {meshes.Count} meshes, {textures.Count} textures, {missing.Count} missing -> {output}");
        missing.ForEach(m => Console.WriteLine($"  missing {m}"));
        return 0;
    }

    private static List<ICellGetter> InteriorCells(LoadOrder order, string editorId)
    {
        var key = order.Mods.SelectMany(Records.Cells).FirstOrDefault(c => c.EditorID == editorId)?.FormKey
            ?? throw new UsageException($"no interior cell {editorId}");
        return order.Mods.SelectMany(Records.Cells).Where(c => c.FormKey == key).ToList();
    }

    private static List<ICellGetter> WorldCells(LoadOrder order, string editorId, (int X, int Y, int Radius) area)
    {
        var key = order.Mods.SelectMany(m => m.Worldspaces).FirstOrDefault(w => w.EditorID == editorId)?.FormKey
            ?? throw new UsageException($"no worldspace {editorId}");
        var worlds = order.Mods.SelectMany(m => m.Worldspaces).Where(w => w.FormKey == key).ToList();
        var cells = worlds.Select(w => w.TopCell).OfType<ICellGetter>()
            .Concat(worlds.SelectMany(w => w.SubCells).SelectMany(b => b.Items).SelectMany(s => s.Items)
                .Where(c => c.Grid is { } g && Math.Abs(g.Point.X - area.X) <= area.Radius && Math.Abs(g.Point.Y - area.Y) <= area.Radius))
            .ToList();
        return cells.Count > 0 ? cells : throw new UsageException($"no cell of {editorId} around {area.X},{area.Y}");
    }

    private static float? Water(LoadOrder order, string editorId) =>
        order.Mods.SelectMany(m => m.Worldspaces).Last(w => w.EditorID == editorId).LandDefaults?.DefaultWaterHeight;

    // The persistent references of a worldspace all sit in its top cell: only their position tells where they are.
    private static bool InArea(IPlacedGetter placed, (int X, int Y, int Radius)? area) =>
        area is not { } a || (Placement(placed) is { } p
            && Math.Abs(Math.Floor(p.Position.X / World.CellUnits) - a.X) <= a.Radius
            && Math.Abs(Math.Floor(p.Position.Y / World.CellUnits) - a.Y) <= a.Radius);

    private static IPlacementGetter? Placement(IPlacedGetter placed) => placed switch
    {
        IPlacedObjectGetter o => o.Placement,
        IPlacedNpcGetter n => n.Placement,
        _ => null,
    };

    private static bool IsEnabled(LoadOrder order, IPlacedGetter placed, HashSet<FormKey> forced, int depth = 0)
    {
        if (forced.Contains(placed.FormKey))
        {
            return true;
        }
        var parent = placed switch
        {
            IPlacedObjectGetter o => o.EnableParent,
            IPlacedNpcGetter n => n.EnableParent,
            _ => null,
        };
        if (parent is null || depth > 8 || !order.Cache.TryResolve<IPlacedGetter>(parent.Reference.FormKey, out var target))
        {
            return (placed.MajorRecordFlagsRaw & Records.InitiallyDisabled) == 0;
        }
        return IsEnabled(order, target, forced, depth + 1)
            != parent.Flags.HasFlag(Mutagen.Bethesda.Skyrim.EnableParent.Flag.SetEnableStateToOppositeOfParent);
    }

    private static ObjectOut? Object(LoadOrder order, IPlacedObjectGetter placed)
    {
        if (placed.Placement is not { } at || !order.Cache.TryResolve<ISkyrimMajorRecordGetter>(placed.Base.FormKey, out var form))
        {
            return null;
        }
        var light = form is ILightGetter l ? Light(l, placed) : null;
        var model = (form as IModeledGetter)?.Model;
        var file = MeshFile(model?.File.GivenPath);
        if (file is not null && Helper().IsMatch(file))
        {
            file = null;
        }
        if (light is null && file is null)
        {
            return null;
        }
        return new ObjectOut(placed.FormKey.ToString(), form.EditorID, Records.TypeName(form), file,
            Records.Vector(at.Position), Angles(at), Records.Round(placed.Scale ?? 1f), Swaps(order, model), light);
    }

    private static List<(Prop Prop, ISkyrimMajorRecordGetter Form)> Props(LoadOrder order, string? file)
    {
        var props = file is null ? [] : JsonSerializer.Deserialize<List<Prop>>(File.ReadAllText(file), Json.Options) ?? [];
        return props.Select(prop => (prop, Resolve<ISkyrimMajorRecordGetter>(order, FormKey.Factory(prop.Form))
            ?? throw new UsageException($"no form {prop.Form}"))).ToList();
    }

    private static ObjectOut Item(LoadOrder order, Prop prop, ISkyrimMajorRecordGetter form, int index)
    {
        var model = (form as IModeledGetter)?.Model;
        return new ObjectOut($"prop{index} {prop.Form}", form.EditorID, Records.TypeName(form), MeshFile(model?.File.GivenPath),
            prop.Position, prop.Rotation, 1, Swaps(order, model), null, prop.Veil);
    }

    /// <summary>An actor laid out for the picture: the looks of a placed actor, elsewhere.</summary>
    private static ActorBody? Moved(LoadOrder order, Prop prop, IPlacedNpcGetter actor) =>
        Actor(order, actor) is { } body ? body with { Position = prop.Position, Rotation = prop.Rotation } : null;

    private static List<TextureSwap>? Swaps(LoadOrder order, IModelGetter? model) =>
        model?.AlternateTextures is { Count: > 0 } swaps
            ? swaps.Select(s => new TextureSwap(s.Name, Maps(order, s.NewTexture.FormKey))).ToList()
            : null;

    private static List<string?> Maps(LoadOrder order, FormKey textureSet) =>
        order.Cache.TryResolve<ITextureSetGetter>(textureSet, out var set)
            ? [TextureFile(set.Diffuse?.GivenPath), TextureFile(set.NormalOrGloss?.GivenPath), TextureFile(set.GlowOrDetailMap?.GivenPath)]
            : [];

    private static LightOut Light(ILightGetter light, IPlacedObjectGetter placed) => new(
        placed.Radius is { } r and > 0 ? Records.Round(r) + light.Radius : light.Radius,
        Records.Round(light.FadeValue), [light.Color.R, light.Color.G, light.Color.B],
        light.Flags.HasFlag(Mutagen.Bethesda.Skyrim.Light.Flag.ShadowSpotlight), light.Flags.ToString());

    // Behaviour graph of a race -> its Havok skeleton and the idle the actor is posed in, in the graph's folder.
    private static readonly Dictionary<string, (string Skeleton, string Idle)> Idles = new(StringComparer.Ordinal)
    {
        ["meshes/actors/canine/dogproject.hkx"] = ("character assets dog/skeleton.hkx", "animations/mt_idle.hkx"),
        ["meshes/actors/giant/giantproject.hkx"] = ("character assets/skeleton.hkx", "animations/idle.hkx"),
        ["meshes/actors/dlc01/vampirebrute/vampirebruteproject.hkx"] = ("character assets/skeleton.hkx", "animations/idle.hkx"),
        ["meshes/actors/character/defaultmale.hkx"] = ("character assets/skeleton.hkx", "animations/mt_idle_a_base.hkx"),
        ["meshes/actors/frostbitespider/frostbitespiderproject.hkx"] = ("character assets/skeleton.hkx", "animations/mainidle.hkx"),
    };

    /// <summary>What the actor wears on its race's body: its skin (own, else the race's) where no armour covers it, its
    /// default outfit, and its generated head.</summary>
    private static ActorBody? Actor(LoadOrder order, IPlacedNpcGetter placed)
    {
        if (placed.Placement is not { } at || Traits(order, placed.Base.FormKey) is not { } npc || !order.Cache.TryResolve<IRaceGetter>(npc.Race.FormKey, out var race))
        {
            return null;
        }
        var skin = npc.WornArmor.IsNull ? race.Skin.FormKey : npc.WornArmor.FormKey;
        var outfit = order.Cache.TryResolve<IOutfitGetter>(npc.DefaultOutfit.FormKey, out var set)
            ? (set.Items ?? []).Select(i => Resolve<IArmorGetter>(order, i.FormKey)).OfType<IArmorGetter>().ToList() : [];
        var covered = outfit.Aggregate((BipedObjectFlag)0, (slots, armor) => slots | (armor.BodyTemplate?.FirstPersonFlags ?? 0));
        var bare = (Resolve<IArmorGetter>(order, skin) is { } body ? Addons(order, body, race) : [])
            .Where(a => ((a.BodyTemplate?.FirstPersonFlags ?? 0) & covered) == 0);
        var models = new List<string>();
        var skins = new List<TextureSwap>();
        foreach (var addon in bare.Concat(outfit.SelectMany(armor => Addons(order, armor, race))))
        {
            if (MeshFile(addon.WorldModel?.Male?.File.GivenPath) is { } file)
            {
                models.Add(file);
                skins.AddRange(Swaps(order, addon.WorldModel?.Male) ?? []);
            }
        }
        if (race.Flags.HasFlag(Race.Flag.FaceGenHead))
        {
            models.Add($"meshes/actors/character/facegendata/facegeom/{npc.FormKey.ModKey.FileName.String.ToLowerInvariant()}/{npc.FormKey.ID:x8}.nif");
        }
        var graph = MeshFile(race.BehaviorGraph.Male?.File.GivenPath);
        var pose = graph is not null && Idles.TryGetValue(graph, out var idle)
            ? new PoseOut($"{Path.GetDirectoryName(graph)!.Replace('\\', '/')}/{idle.Skeleton}", $"{Path.GetDirectoryName(graph)!.Replace('\\', '/')}/{idle.Idle}")
            : null;
        return new ActorBody(placed.FormKey.ToString(), npc.EditorID, npc.Name?.String, race.EditorID, graph, pose, models, skins,
            Records.Vector(at.Position), Angles(at), Records.Round((placed.Scale ?? 1f) * npc.Height * race.Height.Male));
    }

    /// <summary>The NPC an actor base takes its looks from: itself, or its template, a levelled list giving its first entry.</summary>
    private static INpcGetter? Traits(LoadOrder order, FormKey key, int depth = 0)
    {
        if (depth > 8)
        {
            return null;
        }
        if (Resolve<ILeveledNpcGetter>(order, key) is { } list)
        {
            return list.Entries is [{ Data: { } first }, ..] ? Traits(order, first.Reference.FormKey, depth + 1) : null;
        }
        var npc = Resolve<INpcGetter>(order, key);
        return npc?.Configuration.TemplateFlags.HasFlag(NpcConfiguration.TemplateFlag.Traits) == true && !npc.Template.IsNull
            ? Traits(order, npc.Template.FormKey, depth + 1)
            : npc;
    }

    private static T? Resolve<T>(LoadOrder order, FormKey key) where T : class, ISkyrimMajorRecordGetter =>
        order.Cache.TryResolve<T>(key, out var record) ? record : null;

    private static IEnumerable<IArmorAddonGetter> Addons(LoadOrder order, IArmorGetter armor, IRaceGetter race) =>
        armor.Armature.Select(link => Resolve<IArmorAddonGetter>(order, link.FormKey)).OfType<IArmorAddonGetter>()
            .Where(a => a.Race.FormKey == race.FormKey || a.AdditionalRaces.Any(r => r.FormKey == race.FormKey));

    private static AmbientOut Ambient(LoadOrder order, ICellGetter cell)
    {
        var own = cell.Lighting;
        order.Cache.TryResolve<ILightingTemplateGetter>(cell.LightingTemplate.FormKey, out var template);
        var ambient = template is not null && own?.Inherits.HasFlag(CellLighting.Inherit.AmbientColor) != false
            ? template.AmbientColor : own?.AmbientColor ?? System.Drawing.Color.Gray;
        return new AmbientOut([ambient.R, ambient.G, ambient.B]);
    }

    // ------------------------------------------------------------------ landscape
    private static LandOut? Land(LoadOrder order, ICellGetter cell)
    {
        if (cell.Grid is not { } grid || cell.Landscape is not { VertexHeightMap: { } heights } land)
        {
            return null;
        }
        var map = World.Decode(heights);
        var rows = Enumerable.Range(0, 33).Select(y => Enumerable.Range(0, 33).Select(x => map[x, y]).ToArray()).ToArray();
        var layers = land.Layers.Select(l => new LayerOut(
            l.Header?.Quadrant.ToString() ?? "", l.Header?.LayerNumber ?? 0,
            order.Cache.TryResolve<ILandscapeTextureGetter>(l.Header?.Texture.FormKey ?? FormKey.Null, out var texture)
                ? Maps(order, texture.TextureSet.FormKey) : [],
            (l as IAlphaLayerGetter)?.AlphaLayerData is { } alpha ? Alpha(alpha) : null)).ToList();
        return new LandOut(grid.Point.X, grid.Point.Y, rows, layers);
    }

    // VTXT: opacity of the painted vertices of the quadrant's 17x17 grid; the others are transparent.
    private static float[] Alpha(IEnumerable<IAlphaLayerDataGetter> data)
    {
        var grid = new float[17 * 17];
        foreach (var vertex in data.Where(v => v.Position < 17 * 17))
        {
            grid[vertex.Position] = vertex.Opacity;
        }
        return grid;
    }

    private static double[] Angles(IPlacementGetter at) =>
        [Math.Round(at.Rotation.X, 5), Math.Round(at.Rotation.Y, 5), Math.Round(at.Rotation.Z, 5)];

    private static string? MeshFile(string? path) => Under("meshes/", path);

    private static string? TextureFile(string? path) => Under("textures/", path);

    private static string? Under(string root, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }
        var clean = path.Trim().Replace('\\', '/').ToLowerInvariant();
        var at = clean.LastIndexOf(root, StringComparison.Ordinal);
        return at >= 0 ? clean[at..] : root + clean.TrimStart('/');
    }

    private sealed record ObjectOut(string FormKey, string? EditorId, string Type, string? Model, double[] Position, double[] Rotation,
        double Scale, List<TextureSwap>? Textures, LightOut? Light, string? Veil = null);

    private sealed record Prop(string Form, double[] Position, double[] Rotation, string? Veil = null);

    private sealed record TextureSwap(string Shape, List<string?> Maps);

    private sealed record LightOut(double Radius, double Fade, int[] Color, bool Spot, string Flags);

    private sealed record PoseOut(string Skeleton, string Idle);

    private sealed record ActorBody(string FormKey, string? EditorId, string? Name, string? Race, string? Behaviour, PoseOut? Pose, List<string> Models,
        List<TextureSwap> Skins, double[] Position, double[] Rotation, double Scale);

    private sealed record AmbientOut(int[] Color);

    private sealed record LandOut(int X, int Y, float[][] Heights, List<LayerOut> Layers);

    private sealed record LayerOut(string Quadrant, int Number, List<string?> Maps, float[]? Opacity);
}

/// <summary>Meshes and textures by data path: the original mod's loose file, else the vanilla archives' one.</summary>
internal sealed class AssetFiles(string data, string modFolder, string output)
{
    private readonly Lazy<Dictionary<string, Func<byte[]>>> _archives = new(() => Archives.Files(data));

    /// <returns>The file's content, or null when neither source has it.</returns>
    public byte[]? Copy(string path)
    {
        var target = Path.GetFullPath(Path.Combine(output, path));
        if (!target.StartsWith(Path.GetFullPath(output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"asset path escapes the output folder: {path}");
        }
        if (File.Exists(target))
        {
            return File.ReadAllBytes(target);
        }
        var loose = Path.Combine(modFolder, path);
        var bytes = File.Exists(loose) ? File.ReadAllBytes(loose) : _archives.Value.GetValueOrDefault(path)?.Invoke();
        if (bytes is not null)
        {
            Output.Write(target, bytes);
        }
        return bytes;
    }
}
