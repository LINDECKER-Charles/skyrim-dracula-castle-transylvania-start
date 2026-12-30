namespace TransylvaniaStart.Verification;

internal static class ScriptVerifier
{
    /// <summary>
    /// Every source in <c>src/Papyrus</c> has a .pex in the mod folder, compiled from its current content. The build
    /// copies a source next to its .pex only once compiled, so a differing copy means a stale .pex. File dates prove
    /// nothing: a git checkout rewrites them in any order. No other script is in the folder.
    /// </summary>
    public static IReadOnlyList<string> Verify(Workspace workspace)
    {
        var problems = new List<string>();
        foreach (var psc in Papyrus.ScriptCompiler.SourceFiles(workspace))
        {
            var name = Path.GetFileName(psc);
            var pex = Papyrus.ScriptCompiler.PexPath(workspace, psc);
            if (!File.Exists(pex))
            {
                problems.Add($"{name} : {Path.GetFileName(pex)} absent de dist.");
            }

            var compiledSource = Path.Combine(workspace.ScriptSourcesDirectory, name);
            if (!File.Exists(compiledSource))
            {
                problems.Add($"{name} absent de Scripts/Source dans dist.");
            }
            else if (!SameText(psc, compiledSource))
            {
                problems.Add($"{name} modifié depuis la compilation de {Path.GetFileName(pex)} : recompiler (build).");
            }
        }

        problems.AddRange(Papyrus.ScriptCompiler.Foreign(workspace).Select(f => $"{f} : script étranger au plugin, à ne pas livrer."));
        return problems;
    }

    // Git may check out src/ and dist/ with different line endings (.gitattributes).
    private static bool SameText(string left, string right) =>
        File.ReadLines(left).SequenceEqual(File.ReadLines(right), StringComparer.Ordinal);
}
