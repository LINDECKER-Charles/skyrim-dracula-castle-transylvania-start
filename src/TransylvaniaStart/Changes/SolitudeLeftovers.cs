using Mutagen.Bethesda.Plugins;

namespace TransylvaniaStart.Changes;

/// <summary>References near Solitude that the original leaves in place when the castle moves, besides the encounters.</summary>
internal static class SolitudeLeftovers
{
    public static IReadOnlyList<FormKey> All { get; } =
    [
        // Invisible walls along the bridges
        .. Ids(0x28B344, 0x28B345, 0x28B346, 0x28B347, 0x2EB42B, 0x2EB42C, 0x2EB42E, 0x2EB42F, 0x2EB430),
        .. Ids(0x2F05D0, 0x2F05D1, 0x2F05D2, 0x2F05D3, 0x2F05D4),

        // Spiders, snow drift, rock, entrance chain
        .. Ids(0x206557, 0x2A90E1, 0x2B85AE, 0x2B85B0, 0x2B85C1),
        .. Ids(0x06BCF9, 0x2DC8BD, 0x187595),

        // Enabled by the Count's death
        Forms.TerraceStairs, Forms.FriendlyGiant1, Forms.FriendlyGiant2,
    ];

    /// <summary>Left active on purpose, with the reason.</summary>
    public static IReadOnlyDictionary<FormKey, string> Kept { get; } = new Dictionary<FormKey, string>
    {
        [Forms.CastleTransportMarker] = "marqueur d'état du château",
        [Forms.FriendlyGuardMarker] = "marqueur d'état des gardes",
        [Forms.D(0x1E3A49)] = "marqueur invisible : destination du sort d'origine quand le château est à Solitude",
        [Forms.D(0x21AA87)] = "marqueur invisible des quartiers du Comte, que rien n'utilise",
        [Forms.D(0x1E8B69)] = "marqueur invisible : destination aléatoire du tableau-portail",
        [Forms.D(0x1FD050)] = "plateforme invisible du tableau-portail, à 16 000 unités d'altitude",
    };

    private static IEnumerable<FormKey> Ids(params uint[] ids) => ids.Select(Forms.D);
}
