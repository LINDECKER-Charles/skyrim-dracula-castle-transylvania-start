using TransylvaniaStart.Mo2;

namespace TransylvaniaStart.Setup;

/// <summary>Finds the mod folder of Dracula's Castle among the folders of an MO2 mods directory.</summary>
internal static class DraculaModLocator
{
    /// <summary>
    /// Folders whose <c>meta.ini</c> carries the Nexus ID, or that contain the plugin. Enabled mods come first (highest
    /// priority first), the others by name.
    /// </summary>
    public static IReadOnlyList<DraculaMod> Find(string modsDirectory, IReadOnlyList<ModListEntry> modList)
    {
        if (!Directory.Exists(modsDirectory))
        {
            return [];
        }

        var enabled = modList.Where(m => m.Kind == ModListEntryKind.Enabled).Select(m => m.Name).ToList();
        return Directory.EnumerateDirectories(modsDirectory)
            .Select(dir => (Dir: dir, Name: Path.GetFileName(dir), Meta: ReadMeta(dir)))
            .Where(m => m.Meta.NexusModId == Workspace.DraculaNexusModId
                        || File.Exists(Path.Combine(m.Dir, Workspace.OriginalPluginName)))
            .Select(m => new DraculaMod(m.Name, m.Dir, m.Meta.Version, enabled.Contains(m.Name, StringComparer.OrdinalIgnoreCase)))
            .OrderByDescending(m => m.IsEnabled)
            .ThenBy(m => enabled.FindIndex(n => string.Equals(n, m.Name, StringComparison.OrdinalIgnoreCase)))
            .ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static bool HasDraculaMod(string modsDirectory) =>
        Directory.Exists(modsDirectory) && Find(modsDirectory, []).Count > 0;

    private static (string? NexusModId, string? Version) ReadMeta(string modDirectory)
    {
        var meta = Path.Combine(modDirectory, "meta.ini");
        if (!File.Exists(meta))
        {
            return (null, null);
        }

        var ini = QtIni.Load(meta);
        return (ini.Get("General", "modid"), ini.Get("General", "version"));
    }
}
