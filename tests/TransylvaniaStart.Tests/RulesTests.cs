using TransylvaniaStart.Patching;

namespace TransylvaniaStart.Tests;

public class RulesTests
{
    [Fact]
    public void Header_version_is_the_classic_one_every_runtime_reads() =>
        Assert.Equal(1.70f, HeaderVersion.Value);

    [Theory]
    [InlineData(0x7FFu, false)]
    [InlineData(0x800u, true)]
    [InlineData(0xFFFu, true)]
    [InlineData(0x1000u, false)]
    public void Esl_range(uint id, bool expected) => Assert.Equal(expected, EslRange.Contains(id));

    [Fact]
    public void SafeFs_refuses_paths_outside_the_repo_and_prefix_lookalikes()
    {
        using var temp = new TempDirectory();
        var repo = temp.Dir("repo");
        var fs = new SafeFs(repo);

        Assert.True(fs.IsAllowed(Path.Combine(repo, "dist", "a.esp")));
        Assert.False(fs.IsAllowed(Path.Combine(temp.Path, "repo-evil", "a.esp")));
        Assert.False(fs.IsAllowed(Path.Combine(repo, "..", "other", "a.esp")));
        Assert.Throws<PatcherException>(() => fs.WriteAllText(Path.Combine(temp.Path, "outside.txt"), "x"));
        Assert.False(File.Exists(Path.Combine(temp.Path, "outside.txt")));

        var mods = temp.Dir("mods", "New Mod");
        Assert.True(fs.With(mods).IsAllowed(Path.Combine(mods, "a.esp")));
        Assert.False(fs.With(mods).IsAllowed(Path.Combine(temp.Path, "mods", "Dracula's Castle", "a.esp")));
    }
}
