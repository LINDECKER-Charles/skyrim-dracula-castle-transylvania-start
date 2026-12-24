using TransylvaniaStart;
using TransylvaniaStart.Setup;

namespace GameAssets;

/// <summary>
/// Where the inputs are. The game folder is --game, or else the one the patcher's <c>env</c> detects (the MO2 instance
/// managing Skyrim SE with Dracula's Castle: its <c>gamePath</c>). DraculasCastle.esp is --plugin, else the staged copy
/// <c>work/original/</c>, else the file in the MO2 mod folder. The patch is --patch, else <c>dist/</c>.
/// </summary>
internal sealed class Locations(Options options)
{
    private readonly Lazy<Workspace> _workspace = new(Workspace.Locate);
    private readonly Lazy<ResolvedEnvironment> _environment = new(Detect);

    public string Data => Path.Combine(options.Game ?? _environment.Value.Game.GamePath, "Data");

    public string OriginalPlugin => Existing(options.Plugin
        ?? (File.Exists(_workspace.Value.OriginalPluginPath) ? _workspace.Value.OriginalPluginPath : _environment.Value.Dracula.PluginPath));

    /// <summary>Folder of the original mod: its loose meshes and textures.</summary>
    public string ModFolder => Path.GetDirectoryName(_environment.Value.Dracula.PluginPath)!;

    public string Patch => Existing(options.Patch ?? _workspace.Value.PatchPath);

    private static ResolvedEnvironment Detect()
    {
        try
        {
            return EnvironmentResolver.Resolve(null, null);
        }
        catch (PatcherException e)
        {
            throw new UsageException($"the patcher's MO2 detection failed ({e.Message}): pass --game DIR (and --plugin FILE)");
        }
    }

    private static string Existing(string path) =>
        File.Exists(path) ? Path.GetFullPath(path) : throw new UsageException($"file not found: {path}");
}
