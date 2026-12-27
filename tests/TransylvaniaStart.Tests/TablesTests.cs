using TransylvaniaStart.Changes;
using TransylvaniaStart.Patching;

namespace TransylvaniaStart.Tests;

public class TablesTests
{
    [Fact]
    public void Each_door_appears_once()
    {
        var doors = DoorTable.All.SelectMany(d => new[] { d.Solitude, d.Transylvania, d.Interior }).ToList();

        Assert.Equal(15, DoorTable.All.Count);
        Assert.Equal(doors.Count, doors.Distinct().Count());
    }

    [Fact]
    public void Encounters_and_leftovers_do_not_overlap()
    {
        var sources = EncounterTable.All.Select(e => e.Source).Concat(SolitudeLeftovers.All).Concat(SolitudeLeftovers.Kept.Keys).ToList();

        Assert.Equal(sources.Count, sources.Distinct().Count());
    }

    /// <summary>Saves store these IDs: a change here breaks them.</summary>
    [Fact]
    public void Encounter_ids_are_stable_and_in_esl_range()
    {
        Assert.Equal(0x820u, NewForms.Encounter(0).ID);
        Assert.Equal(22, EncounterTable.All.Count);
        Assert.True(EslRange.Contains(NewForms.Encounter(EncounterTable.All.Count - 1).ID));
        Assert.Equal(Forms.D(0x262A71), EncounterTable.All[0].Source);
        Assert.Equal(Forms.D(0x20217E), EncounterTable.All[^1].Source);
        Assert.Equal(19, EncounterTable.All.Count(e => !e.IsTrigger));
    }

    [Fact]
    public void Changes_have_unique_ids_and_declare_each_record_once()
    {
        Assert.Equal(ChangeCatalog.All.Count, ChangeCatalog.All.Select(c => c.Id).Distinct().Count());
        var records = ChangeCatalog.All.SelectMany(c => c.Expected).Select(e => (e.Record, string.Join(',', e.Fields))).ToList();
        Assert.Equal(records.Count, records.Distinct().Count());
    }
}
