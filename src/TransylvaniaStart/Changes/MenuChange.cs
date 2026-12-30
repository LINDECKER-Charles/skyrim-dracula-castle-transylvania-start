using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>
/// Page of the add-on in the menu of SkyUI. On its own quest: without SkyUI its scripts do not load, and nothing else
/// depends on them.
/// </summary>
internal sealed class MenuChange : IChange
{
    public const string MenuScript = "DCT_Menu";

    /// <summary>Script of SkyUI: it registers the menu again when a save is loaded.</summary>
    public const string SkyUiPlayerScript = "SKI_PlayerLoadGameAlias";

    public string Id => "menu";

    public string Title => "page d'options dans le menu de SkyUI (facultatif)";

    public IReadOnlyList<ExpectedChange> Expected => [];

    public void Apply(PatchContext context) =>
        context.Patch.Quests.Add(PlayerQuest.Create(
            NewForms.MenuQuest,
            "DCT_MenuQuest",
            Scripts.Entry(SkyUiPlayerScript),
            Scripts.Entry(MenuScript, ("LeverEnabled", NewForms.LeverEnabled))));
}
