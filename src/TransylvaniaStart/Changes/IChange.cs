using Mutagen.Bethesda.Plugins;

namespace TransylvaniaStart.Changes;

/// <summary>
/// One change of the plugin. Implementations are registered, in application order, in <see cref="ChangeCatalog"/>.
/// <see cref="Apply"/> overrides (or adds) records on <see cref="PatchContext.Patch"/>; it must be deterministic and
/// must not leave an override identical to its master (<c>verify</c> rejects those).
/// </summary>
internal interface IChange
{
    /// <summary>Stable short identifier, used in logs and reports (e.g. <c>tower-doors</c>).</summary>
    string Id { get; }

    /// <summary>One-line human description of the change.</summary>
    string Title { get; }

    /// <summary>
    /// Every record this change overrides, with the top-level fields it may change: <c>verify</c> rejects an override
    /// that changes anything else, and an expected override that changes nothing.
    /// </summary>
    IReadOnlyList<ExpectedChange> Expected { get; }

    void Apply(PatchContext context);
}

/// <summary>A record a change overrides and the top-level fields (Mutagen property names) it is allowed to change.</summary>
internal sealed record ExpectedChange(FormKey Record, params string[] Fields);
