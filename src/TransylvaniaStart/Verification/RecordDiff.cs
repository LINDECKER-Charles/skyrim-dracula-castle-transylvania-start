using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using Noggog.StructuredStrings;

namespace TransylvaniaStart.Verification;

/// <summary>A top-level field of a record whose content differs between the master and the patch.</summary>
internal sealed record FieldChange(string Field, IReadOnlyList<string> Before, IReadOnlyList<string> After);

/// <summary>
/// Field-level diff of two versions of a record, on Mutagen's structured print: every line indented once is a
/// top-level field, the lines below it its content. Generic over record types, and readable in reports.
/// </summary>
internal static partial class RecordDiff
{
    private const string TopLevelIndent = "    ";

    /// <summary>
    /// Records that a placed reference or a dialogue response drags along as its container. Their own fields must
    /// stay identical; only the child lists differ (they hold just the overridden children).
    /// </summary>
    private static readonly Dictionary<Type, string[]> CarrierChildFields = new()
    {
        [typeof(ICellGetter)] = ["Persistent", "Temporary", "NavigationMeshes", "Landscape", "Timestamp", "UnknownGroupData", "PersistentTimestamp", "PersistentUnknownGroupData", "TemporaryTimestamp", "TemporaryUnknownGroupData"],
        [typeof(IWorldspaceGetter)] = ["TopCell", "SubCells", "SubCellsTimestamp", "SubCellsUnknown"],
        [typeof(IDialogTopicGetter)] = ["Responses", "Timestamp", "Unknown", "ResponseCount"],
    };

    public static bool IsCarrier(IMajorRecordGetter record) => CarrierFields(record) is not null;

    /// <summary>Child-list fields a carrier may differ in, or null when the record is not a carrier type.</summary>
    public static IReadOnlyCollection<string>? CarrierFields(IMajorRecordGetter record) =>
        CarrierChildFields.FirstOrDefault(c => c.Key.IsInstanceOfType(record)).Value;

    public static IReadOnlyList<FieldChange> Changes(IMajorRecordGetter master, IMajorRecordGetter patched)
    {
        var before = Fields(master);
        var after = Fields(patched);
        var changes = new List<FieldChange>();
        foreach (var field in before.Keys.Union(after.Keys))
        {
            var b = before.GetValueOrDefault(field) ?? [];
            var a = after.GetValueOrDefault(field) ?? [];
            if (!b.SequenceEqual(a))
            {
                changes.Add(new FieldChange(field, b, a));
            }
        }

        return changes;
    }

    /// <summary>
    /// The children of a container are compared one by one, not through it: printing them takes gigabytes for a worldspace.
    /// </summary>
    private static IMajorRecordGetter WithoutChildren(IMajorRecordGetter record) => record switch
    {
        ICellGetter cell => cell.DeepCopy(new Cell.TranslationMask(true) { Persistent = false, Temporary = false, NavigationMeshes = false, Landscape = false }),
        IWorldspaceGetter world => world.DeepCopy(new Worldspace.TranslationMask(true) { TopCell = false, SubCells = false }),
        IDialogTopicGetter topic => topic.DeepCopy(new DialogTopic.TranslationMask(true) { Responses = false }),
        _ => record,
    };

    private static Dictionary<string, IReadOnlyList<string>> Fields(IMajorRecordGetter record)
    {
        var builder = new StructuredStringBuilder();
        ((IPrintable)WithoutChildren(record)).Print(builder);
        var fields = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        string? current = null;
        var content = new List<string>();
        foreach (var line in NegativeZero().Replace(builder.GetString(), "0").Split(Environment.NewLine.ToCharArray(), StringSplitOptions.RemoveEmptyEntries))
        {
            // Lists print their brackets at the indentation of their field name: they belong to that field.
            var isTopLevel = line.StartsWith(TopLevelIndent, StringComparison.Ordinal)
                && line.Length > TopLevelIndent.Length
                && line[TopLevelIndent.Length] is not (' ' or '[' or ']');
            if (isTopLevel)
            {
                Flush();
                current = FieldName(line);
                content = [line.Trim()];
            }
            else if (current is not null && line.StartsWith(TopLevelIndent, StringComparison.Ordinal))
            {
                content.Add(line.Trim());
            }
        }

        Flush();
        return fields;

        void Flush()
        {
            if (current is not null)
            {
                fields[current] = content;
            }
        }
    }

    /// <summary>Mutagen writes -0 back as 0: same value.</summary>
    [GeneratedRegex(@"(?<![\w.])-0(?![\d.])")]
    private static partial Regex NegativeZero();

    private static string FieldName(string line)
    {
        var text = line.Trim();
        var arrow = text.IndexOf(" =>", StringComparison.Ordinal);
        var name = arrow >= 0 ? text[..arrow] : text;
        var paren = name.IndexOf(" (", StringComparison.Ordinal);
        return paren >= 0 ? name[..paren] : name;
    }
}
