namespace TransylvaniaStart.Changes;

/// <summary>Ties what the original forgets near Solitude to the Solitude castle, so that it goes away with it.</summary>
internal sealed class SolitudeCleanupChange : IChange
{
    public string Id => "solitude-cleanup";

    public string Title => "références oubliées près de Solitude éteintes avec le château";

    public IReadOnlyList<ExpectedChange> Expected { get; } = [.. SolitudeLeftovers.All.Append(Forms.FirstChainSolitude).Select(k => new ExpectedChange(k, "EnableParent"))];

    public void Apply(PatchContext context)
    {
        foreach (var key in SolitudeLeftovers.All)
        {
            Overrides.FollowSolitudeCastle(context, key);
        }

        // The lever unlocks the front door and shows the second chain, as the first one does once pulled.
        Overrides.SwitchOff(context, Forms.FirstChainSolitude);
    }
}
