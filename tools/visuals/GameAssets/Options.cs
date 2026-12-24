namespace GameAssets;

/// <summary>Command-line options shared by every command; positional arguments are archive path patterns, or for `scene` the
/// object IDs of the markers taken as enabled.</summary>
internal sealed record Options(string? Game, string? Out, string? Plugin, string? Patch, string? Place, string? Area, string? Props, IReadOnlyList<string> Patterns)
{
    public static Options Parse(IEnumerable<string> args)
    {
        string? game = null, output = null, plugin = null, patch = null, place = null, area = null, props = null;
        var patterns = new List<string>();
        using var it = args.GetEnumerator();
        while (it.MoveNext())
        {
            switch (it.Current)
            {
                case "--game":
                    game = Next(it, "--game");
                    break;
                case "--out":
                    output = Next(it, "--out");
                    break;
                case "--plugin":
                    plugin = Next(it, "--plugin");
                    break;
                case "--patch":
                    patch = Next(it, "--patch");
                    break;
                case "--place":
                    place = Next(it, "--place");
                    break;
                case "--area":
                    area = Next(it, "--area");
                    break;
                case "--props":
                    props = Next(it, "--props");
                    break;
                default:
                    patterns.Add(it.Current);
                    break;
            }
        }
        return new Options(game, output, plugin, patch, place, area, props, patterns);
    }

    public string RequireOut(string command) => Out ?? throw new UsageException($"{command} needs --out DIR");

    public string RequirePlace() => Place ?? throw new UsageException("scene needs --place EDITORID");

    /// <summary>--area X,Y,RADIUS in cells: the part of a worldspace; absent, --place is an interior cell.</summary>
    public (int X, int Y, int Radius)? ParseArea()
    {
        if (Area is null)
        {
            return null;
        }
        var parts = Area.Split(',');
        return parts.Length == 3 && int.TryParse(parts[0], out var x) && int.TryParse(parts[1], out var y) && int.TryParse(parts[2], out var r)
            ? (x, y, r)
            : throw new UsageException("--area needs X,Y,RADIUS");
    }

    private static string Next(IEnumerator<string> it, string name) =>
        it.MoveNext() ? it.Current : throw new UsageException($"{name} needs a value");
}

internal sealed class UsageException(string message) : Exception(message);
