using System.Diagnostics;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Skyrim;
using TransylvaniaStart.Deployment;
using TransylvaniaStart.Changes;
using TransylvaniaStart.Mo2;
using TransylvaniaStart.Packaging;
using TransylvaniaStart.Papyrus;
using TransylvaniaStart.Patching;
using TransylvaniaStart.Setup;
using TransylvaniaStart.Verification;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;

namespace TransylvaniaStart.Cli;

internal sealed record CliArguments(string? Mo2Ini, string? Profile);

/// <summary>One method per CLI verb; <see cref="Run"/> turns expected failures into a message and exit code 1.</summary>
internal sealed class Commands(Workspace workspace, CliArguments arguments)
{
    public static int Run(CliArguments arguments, Func<Commands, int> verb)
    {
        try
        {
            return verb(new Commands(Workspace.Locate(), arguments));
        }
        catch (PatcherException ex)
        {
            Log.Error(ex.Message);
            return 1;
        }
    }

    public int Env()
    {
        var env = Resolve();
        Log.Step("Environnement");
        Log.Info($"MO2            : {env.Instance.IniPath}");
        Log.Info($"Instance       : base {env.Instance.BaseDirectory}, mods {env.Instance.ModsDirectory}");
        Log.Info($"Profil         : {env.Profile.Name}");
        Log.Info($"Jeu            : {env.Game.GamePath} (SkyrimSE.exe {env.Game.ExeVersion})");
        Log.Info($"Dracula mod    : {env.Dracula.Name} (version {env.Dracula.Version ?? "?"}) -> {env.Dracula.Directory}");
        Report(env.Dracula.IsEnabled, $"mod « {env.Dracula.Name} » activé dans modlist.txt");
        Report(env.PluginActive, $"{Workspace.OriginalPluginName} actif dans plugins.txt");
        Report(Directory.Exists(env.Dracula.ScriptSourcesDirectory), "sources Papyrus du mod (scripts/source)");
        Report(env.PapyrusCompilerPath is not null, $"PapyrusCompiler.exe : {env.PapyrusCompilerPath ?? "absent"}");
        Report(env.ScriptsZipPath is not null, $"Scripts.zip : {env.ScriptsZipPath ?? "absent"}");
        ReportLoadOrder(env);
        return 0;
    }

    public int Stage()
    {
        var env = Resolve();
        Log.Step("Staging dans work/");
        Log.Ok(StagingMessage(WorkspaceStager.StagePlugin(workspace, env), Relative(workspace.OriginalPluginPath)));
        Log.Ok(StagingMessage(WorkspaceStager.StageVanillaSources(workspace, env), Relative(workspace.VanillaSourcesDirectory)));
        return 0;
    }

    public int Build()
    {
        var env = Resolve();
        WorkspaceStager.StagePlugin(workspace, env);
        if (ScriptCompiler.SourceFiles(workspace).Count > 0)
        {
            WorkspaceStager.StageVanillaSources(workspace, env);
        }

        var header = HeaderVersion.Value;
        using var masters = LoadedMasters.Open(workspace, env);
        var patch = PatchBuilder.Build(masters, ChangeCatalog.All, header);

        Log.Step("Écriture du plugin");
        PatchBuilder.Write(patch, workspace.Fs, workspace.PatchPath, workspace.BuildDirectory);
        Log.Ok($"{Relative(workspace.PatchPath)} (ESL, en-tête {header:0.00}, {ChangeCatalog.All.Count} changement(s))");

        Log.Step("Scripts Papyrus");
        var compiled = ScriptCompiler.Build(workspace, env);
        Log.Ok(compiled.Count == 0 ? "aucun script dans src/Papyrus" : $"{compiled.Count} script(s) compilé(s) : {string.Join(", ", compiled)}");

        return VerifyBuilt(env, masters);
    }

    public int Verify()
    {
        var env = Resolve();
        if (!File.Exists(workspace.PatchPath))
        {
            throw new PatcherException($"{Relative(workspace.PatchPath)} absent : lancer d'abord la commande build.");
        }

        using var masters = LoadedMasters.Open(workspace, env);
        return VerifyBuilt(env, masters);
    }

    public int Deploy()
    {
        var env = Resolve();
        if (VerifyBuilt(env, null) != 0)
        {
            throw new PatcherException("Vérification en échec : dépôt annulé, rien n'est écrit.");
        }

        Log.Step("Dépôt dans MO2");
        var result = Mo2Deployer.Deploy(workspace, env.Instance.ModsDirectory, env.Dracula.Directory);
        Log.Ok(result.Outcome switch
        {
            DeploymentOutcome.Created => $"Dossier de mod créé : {result.ModDirectory} ({string.Join(", ", result.WrittenFiles)})",
            DeploymentOutcome.Updated => $"{result.ModDirectory} : {string.Join(", ", result.WrittenFiles)} remplacé(s)",
            DeploymentOutcome.Unchanged => $"{result.ModDirectory} déjà à jour : rien n'est écrit",
            _ => throw new UnreachableException(),
        });
        Log.Info($"À faire dans MO2 (le patcher n'écrit ni modlist.txt ni plugins.txt) : activer « {Workspace.ModName} » et charger {Workspace.PatchFileName} après {Workspace.OriginalPluginName}.");
        return 0;
    }

    /// <summary>Prints the version and nothing else: CI captures the output.</summary>
    public static int Version()
    {
        Console.WriteLine(PatchVersion.Current);
        return 0;
    }

    /// <summary>Archives the committed dist/ folder. Needs no MO2 and no game.</summary>
    public int Package()
    {
        Log.Step("Archive de release");
        var (archive, sha256) = ReleasePackager.Package(workspace, PatchVersion.Current);
        Log.Ok($"{Relative(archive)} (SHA-256 {sha256.ToLowerInvariant()})");
        Log.Ok($"{Relative(Path.Combine(workspace.ArtifactsDirectory, ReleasePackager.ChecksumsFileName))}");
        return 0;
    }

    private int VerifyBuilt(ResolvedEnvironment env, LoadedMasters? opened)
    {
        Log.Step("Vérification");
        using var owned = opened is null ? LoadedMasters.Open(workspace, env) : null;
        var masters = opened ?? owned!;
        using var patch = SkyrimMod.CreateFromBinaryOverlay(new ModPath(workspace.PatchPath), SkyrimRelease.SkyrimSE);
        var report = PatchVerifier.VerifyPlugin(patch, masters.ModKeys, masters.LinkCache, masters.Original.ModKey, HeaderVersion.Value, [.. ChangeCatalog.All.SelectMany(f => f.Expected)]);
        var castle = CastleVerifier.Verify([.. masters.Mods, patch]);
        var problems = report.Problems.Concat(castle.Problems).Concat(ScriptVerifier.Verify(workspace)).ToList();
        foreach (var problem in problems)
        {
            Log.Error(problem);
        }

        if (problems.Count > 0)
        {
            return 1;
        }

        Log.Ok($"{report.RecordCount} record(s) : {report.OverrideCount} override(s), {report.NewRecordCount} nouveau(x) ; masters, ESL, en-tête, ITM, champs déclarés, scripts : conformes");
        Log.Ok($"château : {castle.Doors} portes actives appariées, {castle.Landings} arrivées et {castle.Actors} acteurs sur un sol praticable");
        Log.Ok($"levier du hall : {castle.SolitudeDoors} portes actives appariées une fois le château revenu à Solitude, sans ses ennemis");
        Log.Ok("Solitude : château retiré avant et après la mort du Comte, deux patrouilles reliées, un tome par vampire");
        ReportLoadOrder(env);
        return 0;
    }

    /// <summary>Informational only: the profile is the user's to arrange, before and after deploy.</summary>
    private static void ReportLoadOrder(ResolvedEnvironment env)
    {
        Log.Step($"Ordre de chargement (profil {env.Profile.Name}, lecture seule)");
        foreach (var finding in LoadOrderCheck.Check(env.Profile, env.Dracula.Name, Workspace.ModName, Workspace.OriginalPluginName, Workspace.PatchFileName))
        {
            Report(finding.Ok, finding.Message);
        }
    }

    private ResolvedEnvironment Resolve() => EnvironmentResolver.Resolve(arguments.Mo2Ini, arguments.Profile);

    private string Relative(string path) => Path.GetRelativePath(workspace.RepoRoot, path);

    private static string StagingMessage(bool changed, string what) => changed ? $"{what} mis à jour" : $"{what} déjà à jour";

    private static void Report(bool ok, string message)
    {
        if (ok)
        {
            Log.Ok(message);
        }
        else
        {
            Log.Warn(message);
        }
    }
}
