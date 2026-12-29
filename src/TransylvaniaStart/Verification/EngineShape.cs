using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Verification;

/// <summary>
/// Subrecords the Creation Kit always writes, even empty, and that Mutagen leaves out when the list or the flags are
/// unset. xEdit accepts both shapes; the game does not: a patrol without topic data (PDTO) froze the loading screen
/// before the main menu in 1.3.0. Every patrol and every quest alias of the vanilla masters carries them.
/// </summary>
internal static class EngineShape
{
    public static IEnumerable<(IMajorRecordGetter Record, string Problem)> Find(IEnumerable<IMajorRecordGetter> records)
    {
        foreach (var record in records)
        {
            var patrol = record switch
            {
                IPlacedObjectGetter placed => placed.Patrol,
                IPlacedNpcGetter placed => placed.Patrol,
                _ => null,
            };
            if (patrol is { Topics.Count: 0 })
            {
                yield return (record, "patrouille sans donnée de sujet (PDTO), le jeu bloque au chargement");
            }

            if (record is IQuestGetter quest)
            {
                foreach (var alias in quest.Aliases.Where(a => a.Flags is null))
                {
                    yield return (record, $"alias {alias.ID} ({alias.Name}) sans drapeaux (FNAM)");
                }
            }
        }
    }
}
