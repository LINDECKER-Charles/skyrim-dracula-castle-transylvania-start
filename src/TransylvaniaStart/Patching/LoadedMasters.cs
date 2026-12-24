using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Masters;
using Mutagen.Bethesda.Skyrim;
using TransylvaniaStart.Setup;

namespace TransylvaniaStart.Patching;

/// <summary>
/// DraculasCastle.esp (the staged copy) and its masters, opened read-only, in load order, with a link cache whose
/// winner is the last plugin. Masters are located the way MO2 serves them (overwrite, mods by priority, game Data).
/// </summary>
internal sealed class LoadedMasters : IDisposable
{
    private readonly List<ISkyrimModGetter> _mods;

    private LoadedMasters(List<ISkyrimModGetter> mods)
    {
        _mods = mods;
        Original = mods[^1];
        LinkCache = mods.ToImmutableLinkCache<ISkyrimMod, ISkyrimModGetter>();
    }

    /// <summary>Masters of DraculasCastle.esp in load order, then DraculasCastle.esp.</summary>
    public IReadOnlyList<ISkyrimModGetter> Mods => _mods;

    public ISkyrimModGetter Original { get; }

    public ILinkCache<ISkyrimMod, ISkyrimModGetter> LinkCache { get; }

    public IReadOnlyList<ModKey> ModKeys => _mods.Select(m => m.ModKey).ToList();

    public static LoadedMasters Open(Workspace workspace, ResolvedEnvironment environment)
    {
        if (!File.Exists(workspace.OriginalPluginPath))
        {
            throw new PatcherException($"{workspace.OriginalPluginPath} absent : lancer d'abord la commande stage.");
        }

        var masters = MasterReferenceCollection
            .FromPath(new ModPath(workspace.OriginalPluginPath), GameRelease.SkyrimSE, fileSystem: null)
            .Masters.Select(m => m.Master.FileName.String)
            .ToList();

        var mods = new List<ISkyrimModGetter>();
        try
        {
            foreach (var master in masters)
            {
                var providers = environment.Profile.FindProviders(environment.Instance, master);
                var provider = providers.Count > 0 ? providers[0]
                    : throw new PatcherException($"Master {master} de {Workspace.OriginalPluginName} introuvable dans MO2 ni dans Data.");
                mods.Add(SkyrimMod.CreateFromBinaryOverlay(new ModPath(provider.FullPath), SkyrimRelease.SkyrimSE));
            }

            mods.Add(SkyrimMod.CreateFromBinaryOverlay(new ModPath(workspace.OriginalPluginPath), SkyrimRelease.SkyrimSE));
        }
        catch
        {
            foreach (var mod in mods.OfType<IDisposable>())
            {
                mod.Dispose();
            }

            throw;
        }

        return new LoadedMasters(mods);
    }

    public void Dispose()
    {
        foreach (var mod in _mods.OfType<IDisposable>())
        {
            mod.Dispose();
        }
    }
}
