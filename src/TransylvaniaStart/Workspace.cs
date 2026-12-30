namespace TransylvaniaStart;

/// <summary>Well-known paths of the repository: inputs and outputs of every pipeline step.</summary>
internal sealed record Workspace(string RepoRoot)
{
    public const string SolutionFileName = "TransylvaniaStart.slnx";
    public const string OriginalPluginName = "DraculasCastle.esp";
    public const string PatchFileName = "DraculasCastleTransylvaniaStart.esp";
    public const string ModName = "Dracula's Castle - Transylvania Start";
    public const string DraculaNexusModId = "53976";

    /// <summary>Git-ignored scratch area: copy of the original plugin, Papyrus imports.</summary>
    public string WorkDirectory => Path.Combine(RepoRoot, "work");

    public string OriginalDirectory => Path.Combine(WorkDirectory, "original");

    public string OriginalPluginPath => Path.Combine(OriginalDirectory, OriginalPluginName);

    public string BuildDirectory => Path.Combine(WorkDirectory, "build");

    public string PapyrusWorkDirectory => Path.Combine(WorkDirectory, "papyrus");

    public string VanillaSourcesDirectory => Path.Combine(PapyrusWorkDirectory, "vanilla");

    /// <summary>Sources of the scripts shipped with the patch.</summary>
    public string PapyrusSourceDirectory => Path.Combine(RepoRoot, "src", "Papyrus");

    /// <summary>Declarations of the scripts of other mods that ours extend. For the compiler only, never shipped.</summary>
    public string PapyrusStubsDirectory => Path.Combine(PapyrusSourceDirectory, "Stubs");

    /// <summary>Built mod folder, installable as is in MO2.</summary>
    public string DistDirectory => Path.Combine(RepoRoot, "dist", ModName);

    public string PatchPath => Path.Combine(DistDirectory, PatchFileName);

    public string ScriptsDirectory => Path.Combine(DistDirectory, "Scripts");

    public string ScriptSourcesDirectory => Path.Combine(ScriptsDirectory, "Source");

    /// <summary>Git-ignored output of <c>package</c>: release archive and checksums.</summary>
    public string ArtifactsDirectory => Path.Combine(RepoRoot, "artifacts");

    /// <summary>Banner of the repository, also shown by the installer of the archive.</summary>
    public string BannerPath => Path.Combine(RepoRoot, "docs", "images", "banner.jpg");

    public SafeFs Fs => new(RepoRoot);

    public static Workspace Locate()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                if (File.Exists(Path.Combine(dir.FullName, SolutionFileName)))
                {
                    return new Workspace(dir.FullName);
                }
            }
        }

        throw new PatcherException($"Racine du dépôt introuvable ({SolutionFileName}) depuis le dossier courant.");
    }
}
