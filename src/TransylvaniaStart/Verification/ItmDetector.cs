using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Verification;

/// <summary>Finds overrides identical to the record they override (ITM): useless, and a source of conflicts.</summary>
internal static class ItmDetector
{
    /// <param name="overrides">Records of the patch that override a record of a master.</param>
    /// <param name="masters">Link cache over the masters (and DraculasCastle.esp), without the patch.</param>
    public static IReadOnlyList<IMajorRecordGetter> Find(
        IEnumerable<IMajorRecordGetter> overrides,
        ILinkCache<ISkyrimMod, ISkyrimModGetter> masters) =>
        [.. overrides.Where(record => IsIdentical(record, masters))];

    public static bool IsIdentical(IMajorRecordGetter record, ILinkCache<ISkyrimMod, ISkyrimModGetter> masters) =>
        masters.TryResolve(record.FormKey, record.Registration.GetterType, out var winner)
        && Equals(record, winner);
}
