using Noggog;

namespace TransylvaniaStart.Geometry;

internal static class Vectors
{
    public static P3Float Add(P3Float a, P3Float b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static P3Float Subtract(P3Float a, P3Float b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    /// <summary>Where <paramref name="point"/> stands around <paramref name="to"/> as it does around <paramref name="from"/>.</summary>
    public static P3Float Carry(P3Float point, P3Float from, P3Float to) => Add(to, Subtract(point, from));

    public static float HorizontalDistance(P3Float a, P3Float b) => MathF.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));
}
