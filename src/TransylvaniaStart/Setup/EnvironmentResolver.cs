using TransylvaniaStart.Game;
using TransylvaniaStart.Mo2;

namespace TransylvaniaStart.Setup;

/// <summary>Locates the MO2 instance managing Skyrim SE with Dracula's Castle, then reads (never writes) its state.</summary>
internal static class EnvironmentResolver
{
    private const string SkyrimSpecialEdition = "Skyrim Special Edition";

    public static ResolvedEnvironment Resolve(string? mo2IniOverride, string? profileOverride)
    {
        var instance = SelectInstance(mo2IniOverride);
        var profile = Mo2Profile.Load(Path.Combine(instance.ProfilesDirectory, profileOverride ?? instance.SelectedProfile));
        var game = GameInstallation.Load(instance.GamePath);

        var found = DraculaModLocator.Find(instance.ModsDirectory, profile.Mods);
        var dracula = found.Count > 0 ? found[0]
            : throw new PatcherException($"Mod Dracula's Castle (Nexus {Workspace.DraculaNexusModId}) introuvable dans {instance.ModsDirectory}.");

        var compiler = Path.Combine(game.GamePath, "Papyrus Compiler", "PapyrusCompiler.exe");
        var scriptsZip = Path.Combine(game.DataPath, "Scripts.zip");
        return new ResolvedEnvironment(
            instance,
            profile,
            game,
            dracula,
            profile.IsPluginActive(Workspace.OriginalPluginName),
            File.Exists(compiler) ? compiler : null,
            File.Exists(scriptsZip) ? scriptsZip : null);
    }

    private static Mo2Instance SelectInstance(string? iniOverride)
    {
        if (iniOverride is not null)
        {
            return Mo2Instance.Load(iniOverride);
        }

        var inis = Mo2Instance.FindGlobalInstanceInis(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
        var candidates = inis
            .Select(Mo2Instance.Load)
            .Where(i => i.GameName.StartsWith(SkyrimSpecialEdition, StringComparison.OrdinalIgnoreCase))
            .Where(i => DraculaModLocator.HasDraculaMod(i.ModsDirectory))
            .OrderByDescending(i => File.GetLastWriteTimeUtc(i.IniPath))
            .ToList();

        if (candidates.Count == 0)
        {
            throw new PatcherException(
                "Aucune instance MO2 globale gérant Skyrim SE avec Dracula's Castle installé. Instances examinées : "
                + (inis.Count == 0 ? "aucune" : string.Join(", ", inis))
                + ". Passer --mo2-ini <chemin de ModOrganizer.ini> pour une instance portable.");
        }

        if (candidates.Count > 1)
        {
            Log.Warn($"{candidates.Count} instances éligibles ; sélection de la plus récemment utilisée : {candidates[0].IniPath}");
        }

        return candidates[0];
    }
}
