using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>What a change can read and write.</summary>
/// <param name="LinkCache">Read-only view of the masters of DraculasCastle.esp plus DraculasCastle.esp itself (winner last).</param>
/// <param name="Original">DraculasCastle.esp.</param>
/// <param name="Patch">The patch being built: override records here (<c>GetOrAddAsOverride</c>) or add new ones.</param>
internal sealed record PatchContext(
    ILinkCache<ISkyrimMod, ISkyrimModGetter> LinkCache,
    ISkyrimModGetter Original,
    SkyrimMod Patch);
