namespace TransylvaniaStart.Mo2;

/// <summary>Result of one load-order rule: whether it holds, and the message shown either way.</summary>
internal sealed record OrderFinding(bool Ok, string Message);

/// <summary>
/// Read-only checks of the MO2 profile for the patch: the mod folder must win the file conflicts with the
/// original mod, and its plugin must load after its master.
/// Nothing is written: the patcher never edits modlist.txt or plugins.txt.
/// </summary>
internal static class LoadOrderCheck
{
    public static IReadOnlyList<OrderFinding> Check(Mo2Profile profile, string originalMod, string startMod, string originalPlugin, string startPlugin) =>
        [CheckMods(profile.Mods, originalMod, startMod), CheckPlugins(profile.Plugins, originalPlugin, startPlugin)];

    /// <summary>modlist.txt lists the highest priority first: this mod must come before the original mod.</summary>
    public static OrderFinding CheckMods(IReadOnlyList<ModListEntry> mods, string originalMod, string startMod)
    {
        var start = IndexOf(mods, m => m.Name, startMod);
        var original = IndexOf(mods, m => m.Name, originalMod);
        if (start < 0)
        {
            return new(false, $"mod « {startMod} » absent du profil : installer puis activer le dossier déposé par deploy");
        }

        if (mods[start].Kind != ModListEntryKind.Enabled)
        {
            return new(false, $"mod « {startMod} » présent mais désactivé");
        }

        return original >= 0 && start > original
            ? new(false, $"mod « {startMod} » sous « {originalMod} » en priorité : le placer APRÈS lui dans le volet gauche de MO2")
            : new(true, $"mod « {startMod} » activé, prioritaire sur « {originalMod} »");
    }

    public static OrderFinding CheckPlugins(IReadOnlyList<PluginListEntry> plugins, string originalPlugin, string startPlugin)
    {
        var start = IndexOf(plugins, p => p.FileName, startPlugin);
        var original = IndexOf(plugins, p => p.FileName, originalPlugin);
        if (start < 0 || !plugins[start].IsActive)
        {
            return new(false, $"{startPlugin} absent ou inactif dans plugins.txt");
        }

        return original >= 0 && start < original
            ? new(false, $"{startPlugin} chargé avant {originalPlugin} : le placer après lui")
            : new(true, $"{startPlugin} actif, chargé après {originalPlugin}");
    }

    private static int IndexOf<T>(IReadOnlyList<T> items, Func<T, string> name, string wanted)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (string.Equals(name(items[i]), wanted, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }
}
