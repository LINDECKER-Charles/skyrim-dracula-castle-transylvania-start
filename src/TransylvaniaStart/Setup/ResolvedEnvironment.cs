using TransylvaniaStart.Game;
using TransylvaniaStart.Mo2;

namespace TransylvaniaStart.Setup;

/// <summary>The MO2 mod folder holding Dracula's Castle.</summary>
internal sealed record DraculaMod(string Name, string Directory, string? Version, bool IsEnabled)
{
    public string PluginPath => Path.Combine(Directory, Workspace.OriginalPluginName);

    /// <summary>Papyrus sources shipped by the mod, an import of our own scripts.</summary>
    public string ScriptSourcesDirectory => Path.Combine(Directory, "scripts", "source");
}

/// <summary>Everything <c>env</c> detects: MO2 instance, profile, game build, original mod and Papyrus toolchain.</summary>
internal sealed record ResolvedEnvironment(
    Mo2Instance Instance,
    Mo2Profile Profile,
    GameInstallation Game,
    DraculaMod Dracula,
    bool PluginActive,
    string? PapyrusCompilerPath,
    string? ScriptsZipPath);
