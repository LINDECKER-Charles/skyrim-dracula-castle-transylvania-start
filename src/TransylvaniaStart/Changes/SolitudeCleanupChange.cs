namespace TransylvaniaStart.Changes;

/// <summary>Ties what the original forgets near Solitude to the Solitude castle, so that it goes away with it.</summary>
internal sealed class SolitudeCleanupChange : IChange
{
    public string Id => "solitude-cleanup";

    public string Title => "références oubliées près de Solitude éteintes avec le château";

    public IReadOnlyList<ExpectedChange> Expected { get; } = [.. SolitudeLeftovers.All.Select(k => new ExpectedChange(k, "EnableParent"))];

    public void Apply(PatchContext context)
    {
        foreach (var key in SolitudeLeftovers.All)
        {
            Overrides.SwitchOff(context, key);
        }
    }
}
