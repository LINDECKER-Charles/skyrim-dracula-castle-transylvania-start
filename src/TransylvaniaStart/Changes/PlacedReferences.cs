using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using TransylvaniaStart.Geometry;

namespace TransylvaniaStart.Changes;

/// <summary>Reads and copies placed references.</summary>
internal static class PlacedReferences
{
    private const int CellSize = 4096;
    private const int PersistentFlag = 0x400;

    public static IPlacementGetter Placement(this IPlacedGetter placed) =>
        (placed switch
        {
            IPlacedNpcGetter npc => npc.Placement,
            IPlacedObjectGetter obj => obj.Placement,
            _ => null,
        }) ?? throw new PatcherException($"{placed.FormKey} : référence sans position.");

    public static IEnableParentGetter? EnableParent(this IPlacedGetter placed) => placed switch
    {
        IPlacedNpcGetter npc => npc.EnableParent,
        IPlacedObjectGetter obj => obj.EnableParent,
        _ => null,
    };

    public static IPlacedObjectGetter Object(PatchContext context, FormKey key) => context.LinkCache.Resolve<IPlacedObjectGetter>(key);

    /// <summary>Position in Transylvania of a point of the Solitude castle, from a door of the same section.</summary>
    public static P3Float ToTransylvania(PatchContext context, P3Float point, CastleDoor anchor) =>
        Vectors.Carry(
            point,
            Object(context, anchor.Solitude).Placement().Position,
            Object(context, anchor.Transylvania).Placement().Position);

    /// <summary>Copies a reference under a new FormKey, at another place. Everything else is kept.</summary>
    public static T Copy<T>(PatchContext context, FormKey source, FormKey key, P3Float position)
        where T : class, IPlaced
    {
        var copy = (T)(object)context.LinkCache.Resolve<IPlacedGetter>(source).Duplicate(key);
        var placement = copy switch
        {
            IPlacedNpc npc => npc.Placement,
            IPlacedObject obj => obj.Placement,
            _ => null,
        };
        placement!.Position = position;
        return copy;
    }

    public static PlacedObject Marker(FormKey key, string editorId, P3Float position, float heading) =>
        new(key, SkyrimRelease.SkyrimSE)
        {
            EditorID = editorId,
            Base = Forms.XMarkerHeading.ToNullableLink<IPlaceableObjectGetter>(),
            Placement = new Placement { Position = position, Rotation = new P3Float(0, 0, heading) },
        };

    /// <summary>Adds to the persistent cell of Transylvania: for references a script or another record points to.</summary>
    public static void AddPersistent(PatchContext context, IPlaced placed) => AddPersistent(context, Forms.Transylvania, placed);

    /// <summary>Adds to the persistent cell of a worldspace.</summary>
    public static void AddPersistent(PatchContext context, FormKey worldspace, IPlaced placed) =>
        AddPersistentToCell(context, context.LinkCache.Resolve<IWorldspaceGetter>(worldspace).TopCell!.FormKey, placed);

    public static void AddPersistentToCell(PatchContext context, FormKey cell, IPlaced placed)
    {
        placed.MajorRecordFlagsRaw |= PersistentFlag;
        Cell(context, cell).Persistent.Add(placed);
    }

    /// <summary>
    /// For a reference whose enable parent may have changed before the plugin was added. The game creates it with its
    /// cell, in the current state of the parent; a persistent one is created at startup, before the save is read.
    /// </summary>
    public static void AddTemporaryToCell(PatchContext context, FormKey cell, IPlaced placed)
    {
        placed.MajorRecordFlagsRaw &= ~PersistentFlag;
        Cell(context, cell).Temporary.Add(placed);
    }

    /// <summary>Adds to the Transylvania cell that contains the position.</summary>
    public static void AddTemporary(PatchContext context, IPlaced placed)
    {
        var position = placed.Placement().Position;
        var grid = new P2Int((int)MathF.Floor(position.X / CellSize), (int)MathF.Floor(position.Y / CellSize));
        var cell = TransylvaniaWorld(context).SubCells.SelectMany(b => b.Items).SelectMany(s => s.Items).FirstOrDefault(c => c.Grid?.Point == grid)
            ?? throw new PatcherException($"Transylvanie : aucune cellule en {grid.X}, {grid.Y}.");
        Cell(context, cell.FormKey).Temporary.Add(placed);
    }

    /// <summary>Cell of a reference, in the masters.</summary>
    public static FormKey CellOf(PatchContext context, FormKey key) =>
        context.LinkCache.ResolveContext<IPlaced, IPlacedGetter>(key).TryGetParent<ICellGetter>(out var cell)
            ? cell.FormKey
            : throw new PatcherException($"{key} : cellule introuvable.");

    public static IWorldspaceGetter TransylvaniaWorld(PatchContext context) =>
        context.LinkCache.Resolve<IWorldspaceGetter>(Forms.Transylvania);

    private static ICell Cell(PatchContext context, FormKey key) =>
        context.LinkCache.ResolveContext<ICell, ICellGetter>(key).GetOrAddAsOverride(context.Patch);
}
