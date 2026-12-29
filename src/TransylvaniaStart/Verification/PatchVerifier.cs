using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Cache;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using TransylvaniaStart.Changes;
using TransylvaniaStart.Patching;

namespace TransylvaniaStart.Verification;

internal sealed record VerificationReport(IReadOnlyList<string> Problems, int RecordCount, int OverrideCount, int NewRecordCount)
{
    public bool Passed => Problems.Count == 0;
}

/// <summary>
/// Reads the built plugin back and checks it against its contract: masters, ESL flag, header version, origin and
/// FormID range of every record, the subrecords the game expects (<see cref="EngineShape"/>), no ITM override, and each
/// override changes exactly the fields its change declares
/// (container records carried by an override, CELL / WRLD / DIAL, must keep their own fields unchanged).
/// </summary>
internal static class PatchVerifier
{
    /// <param name="loadOrder">DraculasCastle.esp's masters then DraculasCastle.esp, in load order.</param>
    public static VerificationReport VerifyPlugin(
        ISkyrimModGetter patch,
        IReadOnlyList<ModKey> loadOrder,
        ILinkCache<ISkyrimMod, ISkyrimModGetter> masters,
        ModKey original,
        float expectedHeaderVersion,
        IReadOnlyList<ExpectedChange> expected)
    {
        var problems = new List<string>();

        if (patch.ModHeader.Flags.HasFlag(SkyrimModHeader.HeaderFlag.Small) is false)
        {
            problems.Add("drapeau ESL (Small) absent de l'en-tête.");
        }

        if (Math.Abs(patch.ModHeader.Stats.Version - expectedHeaderVersion) > 0.001f)
        {
            problems.Add($"version d'en-tête {patch.ModHeader.Stats.Version:0.00} au lieu de {expectedHeaderVersion:0.00}.");
        }

        var records = patch.EnumerateMajorRecords().ToList();
        var newRecords = records.Where(r => r.FormKey.ModKey == patch.ModKey).ToList();
        var overrides = records.Where(r => r.FormKey.ModKey != patch.ModKey).ToList();

        CheckMasters(patch, loadOrder, original, records, problems);
        problems.AddRange(EngineShape.Find(records).Select(f => $"{Describe(f.Record)} : {f.Problem}."));

        foreach (var record in newRecords.Where(r => !EslRange.Contains(r.FormKey.ID)))
        {
            problems.Add($"{Describe(record)} : nouvel objectID hors de la plage ESL 0x{EslRange.Min:X3}-0x{EslRange.Max:X3}.");
        }

        foreach (var record in overrides)
        {
            if (!loadOrder.Contains(record.FormKey.ModKey))
            {
                problems.Add($"{Describe(record)} : override d'un plugin qui n'est ni DraculasCastle.esp ni l'un de ses masters.");
            }
            else if (!masters.TryResolve(record.FormKey, record.Registration.GetterType, out _))
            {
                problems.Add($"{Describe(record)} : record introuvable dans les masters.");
            }
        }

        var leaves = overrides.Where(r => !RecordDiff.IsCarrier(r)).ToList();
        problems.AddRange(ItmDetector.Find(leaves, masters).Select(r => $"{Describe(r)} : override identique au master (ITM)."));
        CheckCarriers(overrides.Where(RecordDiff.IsCarrier), masters, problems);
        CheckDeclaredChanges(leaves, masters, expected, problems);
        return new VerificationReport(problems, records.Count, overrides.Count, newRecords.Count);
    }

    private static void CheckMasters(
        ISkyrimModGetter patch,
        IReadOnlyList<ModKey> loadOrder,
        ModKey original,
        List<IMajorRecordGetter> records,
        List<string> problems)
    {
        var declared = patch.ModHeader.MasterReferences.Select(m => m.Master).ToList();
        if (!declared.Contains(original))
        {
            problems.Add($"{original.FileName} absent des masters.");
        }

        var referenced = MasterSet.Required(records, patch.ModKey, original);

        problems.AddRange(declared.Except(referenced).Select(k => $"master {k.FileName} déclaré mais jamais référencé."));
        problems.AddRange(referenced.Except(declared).Select(k => $"master {k.FileName} référencé mais non déclaré."));
        problems.AddRange(declared.Where(k => !loadOrder.Contains(k)).Select(k => $"master {k.FileName} inconnu de DraculasCastle.esp."));

        var expectedOrder = loadOrder.Where(declared.Contains).ToList();
        if (!declared.Where(loadOrder.Contains).SequenceEqual(expectedOrder))
        {
            problems.Add("masters dans un ordre différent du load order.");
        }
    }

    private static void CheckCarriers(
        IEnumerable<IMajorRecordGetter> carriers,
        ILinkCache<ISkyrimMod, ISkyrimModGetter> masters,
        List<string> problems)
    {
        foreach (var carrier in carriers)
        {
            if (!masters.TryResolve(carrier.FormKey, carrier.Registration.GetterType, out var master))
            {
                continue;
            }

            var allowed = RecordDiff.CarrierFields(carrier)!;
            var foreign = RecordDiff.Changes(master, carrier).Select(c => c.Field).Where(f => !allowed.Contains(f)).ToList();
            if (foreign.Count > 0)
            {
                problems.Add($"{Describe(carrier)} : conteneur modifié hors de ses enfants ({string.Join(", ", foreign)}).");
            }
        }
    }

    private static void CheckDeclaredChanges(
        IReadOnlyList<IMajorRecordGetter> overrides,
        ILinkCache<ISkyrimMod, ISkyrimModGetter> masters,
        IReadOnlyList<ExpectedChange> expected,
        List<string> problems)
    {
        var allowed = expected
            .GroupBy(e => e.Record)
            .ToDictionary(g => g.Key, g => g.SelectMany(e => e.Fields).ToHashSet(StringComparer.Ordinal));

        foreach (var record in overrides)
        {
            if (!allowed.TryGetValue(record.FormKey, out var fields))
            {
                problems.Add($"{Describe(record)} : override qu'aucun changement ne déclare.");
                continue;
            }

            if (!masters.TryResolve(record.FormKey, record.Registration.GetterType, out var master))
            {
                continue;
            }

            var undeclared = RecordDiff.Changes(master, record).Select(c => c.Field).Where(f => !fields.Contains(f)).ToList();
            if (undeclared.Count > 0)
            {
                problems.Add($"{Describe(record)} : champs modifiés non déclarés ({string.Join(", ", undeclared)}).");
            }
        }

        var overridden = overrides.Select(r => r.FormKey).ToHashSet();
        problems.AddRange(allowed.Keys.Where(k => !overridden.Contains(k)).Select(k => $"{k} : override déclaré mais absent du plugin."));
    }

    private static string Describe(IMajorRecordGetter record) =>
        $"{record.Registration.Name} {record.FormKey}{(string.IsNullOrEmpty(record.EditorID) ? string.Empty : $" ({record.EditorID})")}";
}
