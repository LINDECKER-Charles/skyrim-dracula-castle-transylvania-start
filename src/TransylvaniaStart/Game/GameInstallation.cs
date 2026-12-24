using System.Diagnostics;

namespace TransylvaniaStart.Game;

/// <summary>Skyrim Special Edition installation.</summary>
internal sealed record GameInstallation(string GamePath, Version ExeVersion)
{
    public const string ExeName = "SkyrimSE.exe";

    public string DataPath => Path.Combine(GamePath, "Data");

    public static GameInstallation Load(string gamePath)
    {
        var exe = Path.Combine(gamePath, ExeName);
        if (!File.Exists(exe))
        {
            throw new PatcherException($"{ExeName} introuvable dans {gamePath}.");
        }

        var info = FileVersionInfo.GetVersionInfo(exe);
        return new GameInstallation(
            gamePath,
            new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart));
    }
}
