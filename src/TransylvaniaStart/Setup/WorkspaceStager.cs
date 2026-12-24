using System.IO.Compression;

namespace TransylvaniaStart.Setup;

/// <summary>
/// <c>stage</c>: copies what the build reads into <c>work/</c>, so that the original mod and the game folder are only
/// ever read: the original plugin, and the vanilla Papyrus sources extracted from <c>Data/Scripts.zip</c>.
/// </summary>
internal static class WorkspaceStager
{
    private const string ZipSourcePrefix = "Source/Scripts/";
    private const string ZipStampFileName = ".scripts-zip.sha256";
    public const string FlagsFileName = "TESV_Papyrus_Flags.flg";

    /// <returns><c>true</c> when the plugin copy was written (new or changed).</returns>
    public static bool StagePlugin(Workspace workspace, ResolvedEnvironment environment) =>
        workspace.Fs.CopyIfChanged(environment.Dracula.PluginPath, workspace.OriginalPluginPath);

    /// <summary>Extracts the flat <c>Source/Scripts/</c> folder of Scripts.zip once per archive content.</summary>
    /// <returns><c>true</c> when an extraction happened, <c>false</c> when the folder was already current.</returns>
    public static bool StageVanillaSources(Workspace workspace, ResolvedEnvironment environment)
    {
        var zip = environment.ScriptsZipPath
            ?? throw new PatcherException($"Data/Scripts.zip introuvable dans {environment.Game.DataPath} (Creation Kit non installé).");
        var directory = workspace.VanillaSourcesDirectory;
        var stamp = Path.Combine(directory, ZipStampFileName);
        var sha256 = FileHash.Sha256(zip);
        if (File.Exists(stamp) && File.ReadAllText(stamp) == sha256 && File.Exists(Path.Combine(directory, FlagsFileName)))
        {
            return false;
        }

        var fs = workspace.Fs;
        fs.RecreateDirectory(directory);
        using (var archive = ZipFile.OpenRead(zip))
        {
            foreach (var entry in archive.Entries)
            {
                if (!entry.FullName.StartsWith(ZipSourcePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Flat folder only: a name with a separator (subfolder, traversal) is not a script of this folder.
                var name = entry.FullName[ZipSourcePrefix.Length..];
                if (name.Length > 0 && name.IndexOfAny(['/', '\\']) < 0 && name == Path.GetFileName(name))
                {
                    using var content = new MemoryStream();
                    using (var entryStream = entry.Open())
                    {
                        entryStream.CopyTo(content);
                    }

                    fs.WriteAllBytes(Path.Combine(directory, name), content.ToArray());
                }
            }
        }

        if (!File.Exists(Path.Combine(directory, FlagsFileName)))
        {
            throw new PatcherException($"{FlagsFileName} absent de {zip}.");
        }

        fs.WriteAllText(stamp, sha256);
        return true;
    }
}
