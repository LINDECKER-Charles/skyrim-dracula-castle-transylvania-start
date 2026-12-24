using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Skyrim;
using Mutagen.Bethesda.Plugins.Masters;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;

namespace TransylvaniaStart.Tests;

/// <summary>An in-memory DraculasCastle.esp with one keyword, and a patch to override it.</summary>
internal sealed class Synthetic
{
    public static readonly ModKey OriginalKey = ModKey.FromNameAndExtension("DraculasCastle.esp");

    public Synthetic()
    {
        Original = new SkyrimMod(OriginalKey, SkyrimRelease.SkyrimSE);
        Keyword = Original.Keywords.AddNew("DCT_TestKeyword");
        Keyword.Color = System.Drawing.Color.Red;
        Patch = new SkyrimMod(PatchBuilder_Key, SkyrimRelease.SkyrimSE, 1.70f);
        Patch.ModHeader.Flags |= SkyrimModHeader.HeaderFlag.Small;
        Patch.ModHeader.MasterReferences.Add(new MasterReference { Master = OriginalKey });
    }

    public static ModKey PatchBuilder_Key => TransylvaniaStart.Patching.PatchBuilder.PatchKey;

    public SkyrimMod Original { get; }

    public Keyword Keyword { get; }

    public SkyrimMod Patch { get; }

    public ILinkCache<ISkyrimMod, ISkyrimModGetter> Cache =>
        new ISkyrimModGetter[] { Original }.ToImmutableLinkCache<ISkyrimMod, ISkyrimModGetter>();

    public static IReadOnlyList<ModKey> LoadOrder => [OriginalKey];
}
