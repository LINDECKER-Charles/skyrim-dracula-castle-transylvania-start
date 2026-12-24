using Mutagen.Bethesda.Skyrim;
using Noggog;

namespace TransylvaniaStart.Geometry;

/// <summary>A navmesh triangle.</summary>
internal readonly record struct NavTriangle(P3Float A, P3Float B, P3Float C)
{
    /// <summary>Point of the triangle closest to <paramref name="point"/> seen from above, at the height of the surface.</summary>
    public P3Float Closest(P3Float point)
    {
        if (TryHeight(point, out var height))
        {
            return new P3Float(point.X, point.Y, height);
        }

        var candidates = new[] { OnSegment(point, A, B), OnSegment(point, B, C), OnSegment(point, C, A) };
        return candidates.MinBy(c => Vectors.HorizontalDistance(c, point));
    }

    private bool TryHeight(P3Float p, out float height)
    {
        height = 0;
        var determinant = ((B.Y - C.Y) * (A.X - C.X)) + ((C.X - B.X) * (A.Y - C.Y));
        if (MathF.Abs(determinant) < 1e-3f)
        {
            return false;
        }

        var u = (((B.Y - C.Y) * (p.X - C.X)) + ((C.X - B.X) * (p.Y - C.Y))) / determinant;
        var v = (((C.Y - A.Y) * (p.X - C.X)) + ((A.X - C.X) * (p.Y - C.Y))) / determinant;
        var w = 1 - u - v;
        height = (u * A.Z) + (v * B.Z) + (w * C.Z);
        return u >= 0 && v >= 0 && w >= 0;
    }

    private static P3Float OnSegment(P3Float p, P3Float from, P3Float to)
    {
        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var lengthSquared = (dx * dx) + (dy * dy);
        var t = lengthSquared < 1e-3f ? 0 : Math.Clamp((((p.X - from.X) * dx) + ((p.Y - from.Y) * dy)) / lengthSquared, 0, 1);
        return new P3Float(from.X + (t * dx), from.Y + (t * dy), from.Z + (t * (to.Z - from.Z)));
    }
}

/// <summary>Walkable surface of a worldspace, from its navmeshes.</summary>
internal sealed class NavmeshSurface(IReadOnlyList<NavTriangle> triangles)
{
    public static NavmeshSurface Of(IWorldspaceGetter worldspace) =>
        new([.. worldspace.SubCells.SelectMany(b => b.Items).SelectMany(s => s.Items).SelectMany(c => c.NavigationMeshes).SelectMany(Triangles)]);

    /// <summary>Closest walkable point no more than <paramref name="maxHeight"/> above or below, or null.</summary>
    public P3Float? Closest(P3Float point, float maxHeight)
    {
        P3Float? best = null;
        foreach (var candidate in triangles.Select(t => t.Closest(point)).Where(c => MathF.Abs(c.Z - point.Z) <= maxHeight))
        {
            if (best is null || Vectors.HorizontalDistance(candidate, point) < Vectors.HorizontalDistance(best.Value, point))
            {
                best = candidate;
            }
        }

        return best;
    }

    private static IEnumerable<NavTriangle> Triangles(INavigationMeshGetter navmesh)
    {
        if (navmesh.Data is not { } data)
        {
            return [];
        }

        var vertices = data.Vertices;
        return data.Triangles.Select(t => new NavTriangle(vertices[t.Vertices.X], vertices[t.Vertices.Y], vertices[t.Vertices.Z])).ToList();
    }
}
