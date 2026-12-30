using System.IO.Compression;
using System.Text;

namespace TransylvaniaStart.Packaging;

/// <summary>
/// Release archive of the committed <c>dist/</c> mod folder: the folder content at the archive root, then the installer
/// that thanks the player (see <see cref="FomodInstaller"/>). Needs neither MO2 nor the game, so it runs on CI. Entries
/// are sorted and carry a fixed timestamp, so the same files give the same archive with a given .NET runtime.
/// </summary>
internal static class ReleasePackager
{
    public const string ChecksumsFileName = "SHA256SUMS.txt";

    /// <summary>Timestamp of every entry. The game and the mod managers ignore it.</summary>
    public static readonly DateTimeOffset EntryTimestamp = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static string ArchiveFileName(string version) => $"DraculasCastleTransylvaniaStart-{version}.zip";

    /// <summary>
    /// Files of <c>dist/</c> as archive-relative, <c>/</c>-separated paths in ordinal order. Fails when the plugin or the
    /// compiled script of a <c>src/Papyrus/*.psc</c> source is missing, or when a script of another mod is there: dist/ is
    /// then stale or incomplete.
    /// </summary>
    public static IReadOnlyList<string> CommittedFiles(Workspace workspace)
    {
        var dist = workspace.DistDirectory;
        if (!Directory.Exists(dist))
        {
            throw new PatcherException($"{Relative(workspace, dist)} absent : lancer d'abord la commande build.");
        }

        var files = Directory.EnumerateFiles(dist, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(dist, f).Replace(Path.DirectorySeparatorChar, '/'))
            .Order(StringComparer.Ordinal)
            .ToList();

        var problems = new List<string>();
        if (!files.Contains(Workspace.PatchFileName, StringComparer.Ordinal))
        {
            problems.Add($"{Workspace.PatchFileName} : manquant");
        }

        var compiled = files.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(workspace.PapyrusSourceDirectory))
        {
            foreach (var source in Directory.EnumerateFiles(workspace.PapyrusSourceDirectory, "*.psc").Order(StringComparer.Ordinal))
            {
                var pex = $"Scripts/{Path.GetFileNameWithoutExtension(source)}.pex";
                if (!compiled.Contains(pex))
                {
                    problems.Add($"{pex} : manquant (source {Path.GetFileName(source)})");
                }
            }
        }

        problems.AddRange(Papyrus.ScriptCompiler.Foreign(workspace).Select(f => $"Scripts/{f} : script étranger au plugin"));
        if (problems.Count > 0)
        {
            throw PatcherException.WithDetails($"{Relative(workspace, dist)} ne peut pas être archivé :", problems);
        }

        return files;
    }

    /// <summary>
    /// Writes <c>artifacts/DraculasCastleTransylvaniaStart-&lt;version&gt;.zip</c> and <c>artifacts/SHA256SUMS.txt</c>, after reading the
    /// archive back and comparing every entry with its source file.
    /// </summary>
    /// <returns>The archive path and its upper-case SHA-256.</returns>
    public static (string ArchivePath, string Sha256) Package(Workspace workspace, string version)
    {
        var files = CommittedFiles(workspace);
        if (!File.Exists(workspace.BannerPath))
        {
            throw new PatcherException($"{Relative(workspace, workspace.BannerPath)} absent : bannière de l'installeur.");
        }

        var entries = files.Select(f => (RelativePath: f, Content: File.ReadAllBytes(Path.Combine(workspace.DistDirectory, f)))).ToList();
        entries.AddRange(FomodInstaller.Entries(version, files, File.ReadAllBytes(workspace.BannerPath)));
        var archive = Zip(entries);
        var problems = Check(archive, entries);
        if (problems.Count > 0)
        {
            throw PatcherException.WithDetails("L'archive ne restitue pas les fichiers du mod et de l'installeur :", problems);
        }

        var fileName = ArchiveFileName(version);
        var archivePath = Path.Combine(workspace.ArtifactsDirectory, fileName);
        var sha256 = FileHash.Sha256(archive);
        workspace.Fs.WriteAllBytes(archivePath, archive);
        workspace.Fs.WriteAllText(Path.Combine(workspace.ArtifactsDirectory, ChecksumsFileName), Checksums([(fileName, sha256)]));
        return (archivePath, sha256);
    }

    /// <summary>Lines in the format of <c>sha256sum</c>, so that <c>sha256sum -c</c> checks a download.</summary>
    public static string Checksums(IEnumerable<(string FileName, string Sha256)> archives) =>
        string.Concat(archives.Select(a => $"{a.Sha256.ToLowerInvariant()}  {a.FileName}\n"));

    private static byte[] Zip(IReadOnlyList<(string RelativePath, byte[] Content)> files)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (relativePath, content) in files)
            {
                var entry = zip.CreateEntry(relativePath, CompressionLevel.SmallestSize);
                entry.LastWriteTime = EntryTimestamp;
                using var stream = entry.Open();
                stream.Write(content);
            }
        }

        return buffer.ToArray();
    }

    private static List<string> Check(byte[] archive, IReadOnlyList<(string RelativePath, byte[] Content)> expected)
    {
        using var zip = new ZipArchive(new MemoryStream(archive), ZipArchiveMode.Read);
        var problems = new List<string>();
        var names = zip.Entries.Select(e => e.FullName).ToList();
        if (!names.SequenceEqual(expected.Select(f => f.RelativePath), StringComparer.Ordinal))
        {
            problems.Add($"entrées {string.Join(", ", names)} au lieu de {string.Join(", ", expected.Select(f => f.RelativePath))}");
        }

        foreach (var (entry, file) in zip.Entries.Zip(expected))
        {
            using var content = entry.Open();
            if (FileHash.Sha256(content) != FileHash.Sha256(file.Content))
            {
                problems.Add($"{entry.FullName} : contenu différent du fichier d'origine");
            }
        }

        return problems;
    }

    private static string Relative(Workspace workspace, string path) =>
        Path.GetRelativePath(workspace.RepoRoot, path).Replace(Path.DirectorySeparatorChar, '/');
}
