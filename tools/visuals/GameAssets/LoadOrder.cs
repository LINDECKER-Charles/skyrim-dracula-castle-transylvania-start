using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Masters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Strings;

namespace GameAssets;

/// <summary>
/// Plugins opened read-only in load order: the masters of the first plugin given (from its header, read from the game's
/// Data folder), then the plugins themselves. The link cache resolves to the last plugin defining a record.
/// </summary>
internal sealed class LoadOrder : IDisposable
{
    private static readonly BinaryReadParameters English =
        new() { StringsParam = new StringsReadParameters { TargetLanguage = Language.English } };

    private readonly List<ISkyrimModGetter> _mods;

    private LoadOrder(List<ISkyrimModGetter> mods)
    {
        _mods = mods;
        Cache = mods.ToImmutableLinkCache<ISkyrimMod, ISkyrimModGetter>();
    }

    public IReadOnlyList<ISkyrimModGetter> Mods => _mods;

    public ILinkCache<ISkyrimMod, ISkyrimModGetter> Cache { get; }

    public static ISkyrimModGetter Open(string path) =>
        SkyrimMod.CreateFromBinaryOverlay(new ModPath(path), SkyrimRelease.SkyrimSE, English);

    public static LoadOrder Open(string data, params string[] plugins)
    {
        var masters = MasterReferenceCollection.FromPath(new ModPath(plugins[0]), GameRelease.SkyrimSE, fileSystem: null)
            .Masters.Select(m => Path.Combine(data, m.Master.FileName.String));
        var mods = new List<ISkyrimModGetter>();
        try
        {
            foreach (var path in masters.Concat(plugins))
            {
                if (!File.Exists(path))
                {
                    throw new UsageException($"plugin not found: {path}");
                }
                mods.Add(Open(path));
            }
        }
        catch
        {
            foreach (var mod in mods.OfType<IDisposable>())
            {
                mod.Dispose();
            }
            throw;
        }
        return new LoadOrder(mods);
    }

    public FormRef? Ref(FormKey key) => Records.Ref(Cache, key);

    public FormRef? Ref(IFormLinkGetter link) => link.IsNull ? null : Ref(link.FormKey);

    public void Dispose()
    {
        foreach (var mod in _mods.OfType<IDisposable>())
        {
            mod.Dispose();
        }
    }
}

/// <summary>A record as the JSON files name it: FormKey ("2B85C3:DraculasCastle.esp"), EditorID, display name.</summary>
internal sealed record FormRef(string FormKey, string? EditorId, string? Name, string? Type);

internal static class Records
{
    // Engine forms with no record in Skyrim.esm (the player character and its reference).
    private static readonly Dictionary<FormKey, FormRef> Hardcoded = new()
    {
        [FormKey.Factory("000007:Skyrim.esm")] = new("000007:Skyrim.esm", "Player", "Prisoner", "Npc"),
        [FormKey.Factory("000014:Skyrim.esm")] = new("000014:Skyrim.esm", "PlayerRef", null, "PlacedNpc"),
    };

    public const int InitiallyDisabled = 0x800;
    public const int Persistent = 0x400;

    public static FormRef? Ref(ILinkCache cache, FormKey key)
    {
        if (key.IsNull)
        {
            return null;
        }
        if (cache.TryResolve<ISkyrimMajorRecordGetter>(key, out var record))
        {
            return new FormRef(key.ToString(), record.EditorID, (record as INamedGetter)?.Name, TypeName(record));
        }
        return Hardcoded.GetValueOrDefault(key) ?? new FormRef(key.ToString(), null, null, null);
    }

    /// <summary>Mutagen record class ("Npc", "Static", "PlacedObject"...).</summary>
    public static string TypeName(IMajorRecordGetter record)
    {
        var name = record.GetType().Name;
        return name.EndsWith("BinaryOverlay", StringComparison.Ordinal) ? name[..^"BinaryOverlay".Length] : name;
    }

    public static double[] Vector(Noggog.P3Float p) => [Round(p.X), Round(p.Y), Round(p.Z)];

    public static double Round(float v) => Math.Round(v, 3);

    public static IEnumerable<ICellGetter> Cells(ISkyrimModGetter mod) =>
        mod.Cells.Records.SelectMany(b => b.SubBlocks).SelectMany(s => s.Cells);

    public static IEnumerable<(IPlacedGetter Placed, bool InPersistentGroup)> Placed(ICellGetter cell) =>
        cell.Persistent.Select(p => (p, true)).Concat(cell.Temporary.Select(p => (p, false)));
}
