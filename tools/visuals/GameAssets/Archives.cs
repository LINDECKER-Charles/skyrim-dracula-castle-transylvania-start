using System.Text.RegularExpressions;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Archives;

namespace GameAssets;

/// <summary>
/// Vanilla archives ("Skyrim - *.bsa", then the expansions, the game's order: a later archive wins a path). Paths are
/// matched case-insensitively, lowercase with forward slashes.
/// </summary>
internal static partial class Archives
{
    // Logos of the game and its publisher: never extracted, whatever the patterns say.
    [GeneratedRegex(@"(^|/)(startmenu|titles)\.swf$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Forbidden();

    private static readonly string[] Expansions = ["Dawnguard.bsa", "HearthFires.bsa", "Dragonborn.bsa"];

    /// <summary>Reader of every vanilla file, by path.</summary>
    public static Dictionary<string, Func<byte[]>> Files(string data) =>
        Vanilla(data).ToDictionary(f => f.Path, f => (Func<byte[]>)f.File.GetBytes, StringComparer.Ordinal);

    public static int List(string data, IReadOnlyList<string> patterns)
    {
        foreach (var f in Matching(data, patterns, requireEach: false))
        {
            Console.WriteLine($"{f.Archive}\t{f.Path}");
        }
        return 0;
    }

    public static int Extract(string data, string output, IReadOnlyList<string> patterns)
    {
        if (patterns.Count == 0)
        {
            throw new UsageException("extract needs at least one REGEX");
        }
        var root = Path.GetFullPath(output);
        var files = Matching(data, patterns, requireEach: true);
        foreach (var f in files)
        {
            var target = Path.GetFullPath(Path.Combine(root, f.Path));
            if (!target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"archive path escapes the output folder: {f.Path}");
            }
            Output.Write(target, f.File.GetBytes());
        }
        Console.WriteLine($"extracted {files.Count} files into {output}");
        return 0;
    }

    private static List<Entry> Matching(string data, IReadOnlyList<string> patterns, bool requireEach)
    {
        var regexes = patterns.Select(p => new Regex(p, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).ToList();
        var all = Vanilla(data).Where(f => !Forbidden().IsMatch(f.Path)).ToList();
        if (requireEach)
        {
            var unmatched = regexes.Where(r => !all.Exists(f => r.IsMatch(f.Path))).Select(r => r.ToString()).ToList();
            if (unmatched.Count > 0)
            {
                throw new UsageException($"no archive file matches: {string.Join(", ", unmatched)}");
            }
        }
        return all.Where(f => regexes.Count == 0 || regexes.Exists(r => r.IsMatch(f.Path))).ToList();
    }

    private static SortedDictionary<string, Entry>.ValueCollection Vanilla(string data)
    {
        var archives = Directory.GetFiles(data, "Skyrim - *.bsa").Order(StringComparer.OrdinalIgnoreCase).ToList();
        if (archives.Count == 0)
        {
            throw new UsageException($"no 'Skyrim - *.bsa' archive in {data}");
        }
        archives.AddRange(Expansions.Select(name => Path.Combine(data, name)).Where(File.Exists));
        var byPath = new SortedDictionary<string, Entry>(StringComparer.Ordinal);
        foreach (var archive in archives)
        {
            foreach (var file in Archive.CreateReader(GameRelease.SkyrimSE, archive).Files)
            {
                var path = file.Path.Replace('\\', '/').ToLowerInvariant();
                byPath[path] = new Entry(Path.GetFileName(archive), path, file);
            }
        }
        return byPath.Values;
    }

    private sealed record Entry(string Archive, string Path, IArchiveFile File);
}
