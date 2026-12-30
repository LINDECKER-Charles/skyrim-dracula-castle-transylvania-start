using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>
/// A quest that starts with the game, on new and existing saves alike, with the player as its only alias: a script there
/// receives the events of the player, which a quest script does not.
/// </summary>
internal static class PlayerQuest
{
    public static Quest Create(FormKey key, string editorId, ScriptEntry playerScript, params ScriptEntry[] questScripts)
    {
        var quest = new Quest(key, SkyrimRelease.SkyrimSE)
        {
            EditorID = editorId,
            Flags = Quest.Flag.StartGameEnabled,
            NextAliasID = 1,
        };
        quest.Aliases.Add(new QuestAlias
        {
            Name = "Player",
            Type = QuestAlias.TypeEnum.Reference,
            // Explicit, so that FNAM is written as the Creation Kit does for every alias (EngineShape).
            Flags = default(QuestAlias.Flag),
            ForcedReference = Forms.PlayerRef.ToNullableLink<IPlacedGetter>(),
        });
        quest.VirtualMachineAdapter = new QuestAdapter
        {
            Scripts = [.. questScripts],
            Aliases =
            [
                new QuestFragmentAlias
                {
                    Property = new ScriptObjectProperty { Object = quest.ToLink(), Alias = 0, Name = string.Empty },
                    Scripts = [playerScript],
                },
            ],
        };
        return quest;
    }
}
