using Noggog;
using TransylvaniaStart.Geometry;

namespace TransylvaniaStart.Tests;

public class NavmeshSurfaceTests
{
    /// <summary>A slope: height equals X.</summary>
    private static readonly NavmeshSurface Slope = new([new(new P3Float(0, 0, 0), new P3Float(100, 0, 100), new P3Float(0, 100, 0))]);

    [Fact]
    public void Point_above_the_surface_lands_at_its_height()
    {
        var ground = Slope.Closest(new P3Float(20, 20, 30), maxHeight: 32);

        Assert.NotNull(ground);
        Assert.Equal(20, ground.Value.X, 0.01f);
        Assert.Equal(20, ground.Value.Y, 0.01f);
        Assert.Equal(20, ground.Value.Z, 0.01f);
    }

    [Fact]
    public void Point_past_the_edge_is_brought_back_to_it()
    {
        var ground = Slope.Closest(new P3Float(20, -10, 20), maxHeight: 32);

        Assert.NotNull(ground);
        Assert.Equal(0, ground.Value.Y, 0.01f);
        Assert.Equal(10, Vectors.HorizontalDistance(ground.Value, new P3Float(20, -10, 20)), 0.01f);
    }

    [Fact]
    public void Surface_too_far_above_or_below_is_ignored() =>
        Assert.Null(Slope.Closest(new P3Float(20, 20, 500), maxHeight: 32));

    [Fact]
    public void Carry_keeps_the_place_relative_to_the_anchor() =>
        Assert.Equal(new P3Float(1010, 1020, 1030), Vectors.Carry(new P3Float(20, 40, 60), new P3Float(10, 20, 30), new P3Float(1000, 1000, 1000)));
}
