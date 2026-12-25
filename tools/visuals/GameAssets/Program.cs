using TransylvaniaStart;
using GameAssets;

// Reads the installed Skyrim Special Edition and the plugins of the castle, read-only, for the visuals of tools/visuals/.
//   list    [--game DIR] [REGEX]              archive and path of every matching file of the vanilla archives
//   extract [--game DIR] --out DIR REGEX...   copies the matching archive files under DIR, keeping their archive paths
//   copy    [--game DIR] --out DIR PATH...    copies these files under DIR: the mod's loose file, else the archives' one
//   scene   [--game DIR] --out DIR --place EDITORID [--area X,Y,RADIUS] [--props FILE] [MARKER...]
//                                             a cell, or cells of a worldspace, as the engine assembles them: references,
//                                             lights, actors, landscape, with their meshes and textures; the enable
//                                             markers given (object IDs of DraculasCastle.esp) count as enabled;
//                                             FILE lists items laid out for the picture
// Without --game, the game folder is the one the patcher detects (its `env` command). --plugin FILE and --patch FILE
// override DraculasCastle.esp (default: work/original/, else the MO2 mod folder) and DraculasCastleTransylvaniaStart.esp (dist/).

try
{
    if (args.Length == 0)
    {
        throw new UsageException("missing command");
    }
    var options = Options.Parse(args.Skip(1));
    var at = new Locations(options);
    return args[0] switch
    {
        "list" => Archives.List(at.Data, options.Patterns),
        "extract" => Archives.Extract(at.Data, options.RequireOut("extract"), options.Patterns),
        "copy" => Copy(new AssetFiles(at.Data, at.ModFolder, options.RequireOut("copy")), options.Patterns),
        "scene" => Scene.Export(at.Data, at.OriginalPlugin, at.Patch, at.ModFolder, options.RequireOut("scene"),
            options.RequirePlace(), options.ParseArea(), options.Props, options.Patterns),
        _ => throw new UsageException($"unknown command: {args[0]}"),
    };
}
catch (UsageException e)
{
    Console.Error.WriteLine(e.Message);
    Console.Error.WriteLine("usage: GameAssets list [REGEX] | extract --out DIR REGEX... | copy --out DIR PATH..."
        + " | scene --out DIR --place EDITORID [--area X,Y,RADIUS] [--props FILE] [MARKER...]"
        + "  [--game DIR] [--plugin DraculasCastle.esp] [--patch DraculasCastleTransylvaniaStart.esp]");
    return 2;
}
catch (PatcherException e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

static int Copy(AssetFiles files, IReadOnlyList<string> paths)
{
    var missing = paths.Where(path => files.Copy(path) is null).ToList();
    return missing.Count == 0 ? 0 : throw new UsageException($"file not found: {string.Join(", ", missing)}");
}
