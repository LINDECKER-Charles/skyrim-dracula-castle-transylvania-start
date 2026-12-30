using TransylvaniaStart.Papyrus;
using TransylvaniaStart.Verification;

namespace TransylvaniaStart.Tests;

public class ScriptVerifierTests
{
    private const string Source = "Scriptname A\r\nint Property X Auto\r\n";

    private static Workspace Repo(TempDirectory temp, string? compiledSource = Source, bool pex = true)
    {
        var repo = temp.Dir("repo");
        var scripts = Path.Combine("repo", "dist", Workspace.ModName, "Scripts");
        if (pex)
        {
            temp.File("pex", scripts, "A.pex");
        }

        if (compiledSource is not null)
        {
            temp.File(compiledSource, scripts, "Source", "A.psc");
        }

        temp.File(Source, "repo", "src", "Papyrus", "A.psc");
        return new Workspace(repo);
    }

    [Fact]
    public void A_checkout_that_dates_the_pex_before_its_source_is_not_stale()
    {
        using var temp = new TempDirectory();
        var workspace = Repo(temp);
        File.SetLastWriteTimeUtc(Path.Combine(workspace.ScriptsDirectory, "A.pex"), DateTime.UtcNow.AddDays(-1));

        Assert.Empty(ScriptVerifier.Verify(workspace));
    }

    [Fact]
    public void Line_endings_alone_do_not_make_a_script_stale()
    {
        using var temp = new TempDirectory();

        Assert.Empty(ScriptVerifier.Verify(Repo(temp, Source.Replace("\r\n", "\n"))));
    }

    [Fact]
    public void A_source_edited_since_the_build_is_reported_whatever_the_dates()
    {
        using var temp = new TempDirectory();
        var workspace = Repo(temp, "Scriptname A\r\n");
        File.SetLastWriteTimeUtc(Path.Combine(workspace.ScriptsDirectory, "A.pex"), DateTime.UtcNow.AddDays(1));

        Assert.Contains("A.psc modifié", Assert.Single(ScriptVerifier.Verify(workspace)));
    }

    [Fact]
    public void Missing_pex_and_missing_source_copy_are_both_reported()
    {
        using var temp = new TempDirectory();

        Assert.Equal(2, ScriptVerifier.Verify(Repo(temp, compiledSource: null, pex: false)).Count);
    }

    /// <summary>A stub in the mod folder would replace the script of SkyUI and break every menu of the player.</summary>
    [Theory]
    [InlineData("SKI_ConfigBase.pex")]
    [InlineData("Source/SKI_ConfigBase.psc")]
    public void A_stub_is_no_source_of_ours_and_is_refused_in_the_mod_folder(string shipped)
    {
        using var temp = new TempDirectory();
        var workspace = Repo(temp);
        temp.File("stub", "repo", "src", "Papyrus", "Stubs", "SKI_ConfigBase.psc");
        Assert.Equal(["A.psc"], ScriptCompiler.SourceFiles(workspace).Select(Path.GetFileName));
        Assert.Empty(ScriptVerifier.Verify(workspace));

        temp.File("stub", "repo", "dist", Workspace.ModName, "Scripts", shipped);

        Assert.Contains("SKI_ConfigBase", Assert.Single(ScriptVerifier.Verify(workspace)));
    }
}
