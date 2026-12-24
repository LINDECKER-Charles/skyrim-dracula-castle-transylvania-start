using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;

namespace TransylvaniaStart.Patching;

/// <summary>The masters a patch needs: DraculasCastle.esp always, plus every plugin its records originate from or link to.</summary>
internal static class MasterSet
{
    public static HashSet<ModKey> Required(IEnumerable<IMajorRecordGetter> records, ModKey patch, ModKey original) =>
        records
            .SelectMany(r => r.EnumerateFormLinks().Select(l => l.FormKey.ModKey).Append(r.FormKey.ModKey))
            .Where(k => k != patch && !k.IsNull)
            .Append(original)
            .ToHashSet();
}
