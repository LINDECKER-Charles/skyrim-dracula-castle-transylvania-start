using Mutagen.Bethesda.Skyrim;

namespace GameAssets;

/// <summary>Exterior cells: size and landscape heights.</summary>
internal static class World
{
    public const int CellUnits = 4096;

    // VHGT: an offset, then 33x33 signed deltas; the first delta of a row continues the previous row's first height.
    // Heights are in units of 8 game units. Index [x, y], y = 0 on the south edge.
    public static float[,] Decode(ILandscapeVertexHeightMapGetter vhgt)
    {
        var map = vhgt.HeightMap;
        var result = new float[33, 33];
        var rowStart = vhgt.Offset;
        for (var y = 0; y < 33; y++)
        {
            rowStart += unchecked((sbyte)map[0, y]);
            var h = rowStart;
            result[0, y] = h * 8;
            for (var x = 1; x < 33; x++)
            {
                h += unchecked((sbyte)map[x, y]);
                result[x, y] = h * 8;
            }
        }
        return result;
    }
}
