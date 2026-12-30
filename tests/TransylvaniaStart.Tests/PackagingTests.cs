using System.IO.Compression;
using TransylvaniaStart.Packaging;

namespace TransylvaniaStart.Tests;

public class PackagingTests
{
    private static Workspace Repo(TempDirectory temp, bool esp = true, bool pex = true)
    {
        var repo = temp.Dir("repo");
        var dist = Path.Combine("repo", "dist", Workspace.ModName);
        if (esp)
        {
            temp.File("esp", dist, Workspace.PatchFileName);
        }

        if (pex)
        {
            temp.File("pex-b", dist, "Scripts", "B.pex");
            temp.File("pex-a", dist, "Scripts", "A.pex");
        }

        temp.File("banner", "repo", "docs", "images", "banner.jpg");
        temp.File("psc", dist, "Scripts", "Source", "A.psc");
        temp.File("src", "repo", "src", "Papyrus", "A.psc");
        temp.File("src", "repo", "src", "Papyrus", "B.psc");
        return new Workspace(repo);
    }

    [Fact]
    public void Version_is_a_semver_triplet()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+$", PatchVersion.Current);
    }

    [Fact]
    public void Package_puts_the_mod_folder_content_at_the_archive_root_sorted_with_fixed_timestamps()
    {
        using var temp = new TempDirectory();
        var workspace = Repo(temp);

        var (archive, sha256) = ReleasePackager.Package(workspace, "9.9.9");

        Assert.Equal(Path.Combine(workspace.ArtifactsDirectory, "DraculasCastleTransylvaniaStart-9.9.9.zip"), archive);
        using var zip = ZipFile.OpenRead(archive);
        Assert.Equal(
            [
                Workspace.PatchFileName, "Scripts/A.pex", "Scripts/B.pex", "Scripts/Source/A.psc",
                FomodInstaller.InfoPath, FomodInstaller.ModuleConfigPath, FomodInstaller.BannerPath,
            ],
            zip.Entries.Select(e => e.FullName));
        Assert.All(zip.Entries, e => Assert.Equal(ReleasePackager.EntryTimestamp.DateTime, e.LastWriteTime.DateTime));
        Assert.Equal(sha256, FileHash.Sha256(archive));
    }

    [Fact]
    public void Package_writes_sha256sum_compatible_checksums_and_is_reproducible()
    {
        using var temp = new TempDirectory();
        var workspace = Repo(temp);

        var first = ReleasePackager.Package(workspace, "1.2.3");
        var second = ReleasePackager.Package(workspace, "1.2.3");

        Assert.Equal(first.Sha256, second.Sha256);
        var sums = File.ReadAllText(Path.Combine(workspace.ArtifactsDirectory, ReleasePackager.ChecksumsFileName));
        Assert.Equal($"{first.Sha256.ToLowerInvariant()}  DraculasCastleTransylvaniaStart-1.2.3.zip\n", sums);
        Assert.Empty(Directory.GetFiles(workspace.ArtifactsDirectory, "*.tmp"));
    }

    [Fact]
    public void Package_refuses_a_script_of_another_mod()
    {
        using var temp = new TempDirectory();
        var workspace = Repo(temp);
        temp.File("stub", "repo", "dist", Workspace.ModName, "Scripts", "SKI_ConfigBase.pex");

        var ex = Assert.Throws<PatcherException>(() => ReleasePackager.Package(workspace, "1.0.0"));

        Assert.Contains("Scripts/SKI_ConfigBase.pex", ex.Message);
    }

    [Fact]
    public void Package_fails_when_the_plugin_is_missing()
    {
        using var temp = new TempDirectory();
        var workspace = Repo(temp, esp: false);

        var ex = Assert.Throws<PatcherException>(() => ReleasePackager.Package(workspace, "1.0.0"));

        Assert.Contains(Workspace.PatchFileName, ex.Message);
        Assert.False(Directory.Exists(workspace.ArtifactsDirectory));
    }

    [Fact]
    public void Package_fails_when_a_script_source_has_no_compiled_script()
    {
        using var temp = new TempDirectory();
        var workspace = Repo(temp, pex: false);

        var ex = Assert.Throws<PatcherException>(() => ReleasePackager.Package(workspace, "1.0.0"));

        Assert.Contains("Scripts/A.pex", ex.Message);
        Assert.Contains("Scripts/B.pex", ex.Message);
    }

    [Fact]
    public void Package_fails_without_the_banner_of_the_installer()
    {
        using var temp = new TempDirectory();
        var workspace = Repo(temp);
        File.Delete(workspace.BannerPath);

        var ex = Assert.Throws<PatcherException>(() => ReleasePackager.Package(workspace, "1.0.0"));

        Assert.Contains("docs/images/banner.jpg", ex.Message);
        Assert.False(Directory.Exists(workspace.ArtifactsDirectory));
    }

    [Fact]
    public void Package_fails_when_dist_is_absent()
    {
        using var temp = new TempDirectory();

        Assert.Throws<PatcherException>(() => ReleasePackager.Package(new Workspace(temp.Dir("repo")), "1.0.0"));
    }
}
