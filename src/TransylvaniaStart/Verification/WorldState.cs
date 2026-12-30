using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Skyrim;
using TransylvaniaStart.Changes;

namespace TransylvaniaStart.Verification;

/// <summary>
/// Which references are enabled at a point of the game: initial flags and enable parents of the load order, plus the
/// references that scripts have switched by then. A script has no effect on a reference with an enable parent, as in game.
/// </summary>
/// <param name="enabledByScripts">References a script called <c>Enable</c> on.</param>
/// <param name="disabledByScripts">References a script called <c>Disable</c> on.</param>
internal sealed class WorldState(
    ILinkCache<ISkyrimMod, ISkyrimModGetter> loadOrder,
    IReadOnlySet<FormKey> enabledByScripts,
    IReadOnlySet<FormKey>? disabledByScripts = null)
{
    private const int DeletedFlag = 0x20;
    private const int InitiallyDisabledFlag = 0x800;
    private const int MaxParents = 16;

    public bool IsEnabled(IPlacedGetter placed) => IsEnabled(placed, 0);

    private bool IsEnabled(IPlacedGetter placed, int depth)
    {
        if ((placed.MajorRecordFlagsRaw & DeletedFlag) != 0)
        {
            return false;
        }

        if (placed.EnableParent() is not { } link || depth >= MaxParents || !loadOrder.TryResolve<IPlacedGetter>(link.Reference.FormKey, out var parent))
        {
            return enabledByScripts.Contains(placed.FormKey)
                || (disabledByScripts?.Contains(placed.FormKey) != true && (placed.MajorRecordFlagsRaw & InitiallyDisabledFlag) == 0);
        }

        return IsEnabled(parent, depth + 1) != link.Flags.HasFlag(Mutagen.Bethesda.Skyrim.EnableParent.Flag.SetEnableStateToOppositeOfParent);
    }
}
