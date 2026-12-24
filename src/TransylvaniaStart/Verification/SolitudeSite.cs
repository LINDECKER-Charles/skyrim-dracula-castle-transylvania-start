using Noggog;

namespace TransylvaniaStart.Verification;

/// <summary>Bounds of the castle site in Tamriel: the shore facing the Solitude docks and the sea around the bridges.</summary>
internal static class SolitudeSite
{
    private const float MinX = -65000;
    private const float MaxX = -50000;
    private const float MinY = 83000;
    private const float MaxY = 99000;

    public static bool Contains(P3Float position) => position.X is >= MinX and <= MaxX && position.Y is >= MinY and <= MaxY;
}
