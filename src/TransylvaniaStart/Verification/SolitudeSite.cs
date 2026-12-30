using Noggog;

namespace TransylvaniaStart.Verification;

/// <summary>
/// Bounds of the castle site in Tamriel: the shore facing the Solitude docks and the sea around the bridges.
/// <c>DCT_CastleLever.IsOnCastleSite</c> has the same ones.
/// </summary>
internal static class SolitudeSite
{
    public const float MinX = -65000;
    public const float MaxX = -50000;
    public const float MinY = 83000;
    public const float MaxY = 99000;

    public static bool Contains(P3Float position) => position.X is >= MinX and <= MaxX && position.Y is >= MinY and <= MaxY;
}
