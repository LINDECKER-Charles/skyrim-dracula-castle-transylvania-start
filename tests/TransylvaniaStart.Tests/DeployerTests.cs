using TransylvaniaStart.Deployment;

namespace TransylvaniaStart.Tests;

public class DeployerTests
{
    [Fact]
    public void Deploy_copies_dist_into_a_new_mod_folder_without_touching_the_original()
    {
        using var temp = new TempDirectory();
        var repo = temp.Dir("repo");
        var workspace = new Workspace(repo);
        temp.File("esp", "repo", "dist", Workspace.ModName, Workspace.PatchFileName);
        temp.File("pex", "repo", "dist", Workspace.ModName, "Scripts", "A.pex");
        var mods = temp.Dir("mods");
        var original = temp.Dir("mods", "Dracula's Castle");
        temp.File("orig", "mods", "Dracula's Castle", Workspace.OriginalPluginName);

        var first = Mo2Deployer.Deploy(workspace, mods, original);
        var second = Mo2Deployer.Deploy(workspace, mods, original);

        Assert.Equal(DeploymentOutcome.Created, first.Outcome);
        Assert.Equal(DeploymentOutcome.Unchanged, second.Outcome);
        Assert.True(File.Exists(Path.Combine(mods, Workspace.ModName, "Scripts", "A.pex")));
        Assert.Equal(["Dracula's Castle", Workspace.ModName], Directory.GetDirectories(mods).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.Single(Directory.GetFiles(original));
    }

    [Fact]
    public void Deploy_refuses_to_target_the_original_mod_folder()
    {
        using var temp = new TempDirectory();
        var workspace = new Workspace(temp.Dir("repo"));
        temp.File("esp", "repo", "dist", Workspace.ModName, Workspace.PatchFileName);
        var mods = temp.Dir("mods");

        Assert.Throws<PatcherException>(() => Mo2Deployer.Deploy(workspace, mods, Path.Combine(mods, Workspace.ModName)));
    }
}
