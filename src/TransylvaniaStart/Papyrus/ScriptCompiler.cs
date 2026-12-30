using System.ComponentModel;
using System.Diagnostics;
using TransylvaniaStart.Setup;

namespace TransylvaniaStart.Papyrus;

/// <summary>
/// Compiles <c>src/Papyrus/*.psc</c> into the dist mod folder with the Creation Kit compiler found in the game folder.
/// Imports, in order: our sources, our stubs of other mods, the original mod's <c>scripts/source</c>, the vanilla sources
/// (staged by <c>stage</c>).
/// Nothing is compiled when there is no source.
/// </summary>
internal static class ScriptCompiler
{
    private static readonly TimeSpan CompileTimeout = TimeSpan.FromMinutes(2);

    public static IReadOnlyList<string> SourceFiles(Workspace workspace) =>
        Directory.Exists(workspace.PapyrusSourceDirectory)
            ? [.. Directory.EnumerateFiles(workspace.PapyrusSourceDirectory, "*.psc").Order(StringComparer.OrdinalIgnoreCase)]
            : [];

    /// <summary>
    /// Files of the built <c>Scripts/</c> folder that belong to none of our sources, relative to it and <c>/</c>-separated.
    /// Shipped, a script of the game or of another mod would replace the real one: a stub of SkyUI would break every menu.
    /// </summary>
    public static IReadOnlyList<string> Foreign(Workspace workspace)
    {
        if (!Directory.Exists(workspace.ScriptsDirectory))
        {
            return [];
        }

        var ours = SourceFiles(workspace).Select(Path.GetFileNameWithoutExtension).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return
        [
            .. Directory.EnumerateFiles(workspace.ScriptsDirectory, "*", SearchOption.AllDirectories)
                .Where(f => !ours.Contains(Path.GetFileNameWithoutExtension(f)))
                .Select(f => Path.GetRelativePath(workspace.ScriptsDirectory, f).Replace(Path.DirectorySeparatorChar, '/'))
                .Order(StringComparer.Ordinal),
        ];
    }

    /// <summary>Rebuilds <c>dist/.../Scripts/</c> (pex and Source/*.psc) from the sources.</summary>
    /// <returns>The compiled script file names.</returns>
    public static IReadOnlyList<string> Build(Workspace workspace, ResolvedEnvironment environment)
    {
        var sources = SourceFiles(workspace);
        var fs = workspace.Fs;
        fs.RecreateDirectory(workspace.ScriptsDirectory);
        if (sources.Count == 0)
        {
            return [];
        }

        var compiler = environment.PapyrusCompilerPath
            ?? throw new PatcherException("PapyrusCompiler.exe introuvable (dossier « Papyrus Compiler » du jeu : Creation Kit non installé).");
        var flags = Path.Combine(workspace.VanillaSourcesDirectory, WorkspaceStager.FlagsFileName);
        if (!File.Exists(flags))
        {
            throw new PatcherException($"{flags} absent : lancer d'abord la commande stage.");
        }

        var imports = new List<string> { workspace.PapyrusSourceDirectory, workspace.PapyrusStubsDirectory };
        if (Directory.Exists(environment.Dracula.ScriptSourcesDirectory))
        {
            imports.Add(environment.Dracula.ScriptSourcesDirectory);
        }

        imports.Add(workspace.VanillaSourcesDirectory);

        var startInfo = new ProcessStartInfo(compiler)
        {
            WorkingDirectory = workspace.PapyrusWorkDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in new[]
        {
            workspace.PapyrusSourceDirectory,
            "-all",
            "-q",
            "-op",
            $"-f={WorkspaceStager.FlagsFileName}",
            $"-i={string.Join(';', imports)}",
            $"-o={fs.Check(workspace.ScriptsDirectory)}",
        })
        {
            startInfo.ArgumentList.Add(argument);
        }

        fs.CreateDirectory(workspace.PapyrusWorkDirectory);
        var (exitCode, log) = Run(startInfo);
        var missing = sources.Where(s => !File.Exists(PexPath(workspace, s))).Select(Path.GetFileName).ToList();
        if (exitCode != 0 || missing.Count > 0)
        {
            throw PatcherException.WithDetails(
                $"Compilation Papyrus en échec (code {exitCode}{(missing.Count > 0 ? $", .pex manquants : {string.Join(", ", missing)}" : string.Empty)}) :",
                log.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }

        fs.CreateDirectory(workspace.ScriptSourcesDirectory);
        foreach (var source in sources)
        {
            var pex = PexPath(workspace, source);
            fs.WriteAllBytes(pex, PexHeader.Anonymize(File.ReadAllBytes(pex)));
            fs.CopyIfChanged(source, Path.Combine(workspace.ScriptSourcesDirectory, Path.GetFileName(source)));
        }

        return [.. sources.Select(s => Path.GetFileName(PexPath(workspace, s)))];
    }

    public static string PexPath(Workspace workspace, string pscPath) =>
        Path.Combine(workspace.ScriptsDirectory, Path.GetFileNameWithoutExtension(pscPath) + ".pex");

    private static (int ExitCode, string Log) Run(ProcessStartInfo startInfo)
    {
        try
        {
            using var process = Process.Start(startInfo) ?? throw new PatcherException($"{startInfo.FileName} n'a pas démarré.");
            var standardOutput = process.StandardOutput.ReadToEndAsync();
            var standardError = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(CompileTimeout))
            {
                process.Kill(entireProcessTree: true);
                throw new PatcherException($"Compilation Papyrus interrompue après {CompileTimeout.TotalSeconds:0} s.");
            }

            return (process.ExitCode, standardOutput.GetAwaiter().GetResult() + standardError.GetAwaiter().GetResult());
        }
        catch (Win32Exception ex)
        {
            throw new PatcherException($"{startInfo.FileName} impossible à lancer : {ex.Message}", ex);
        }
    }
}
