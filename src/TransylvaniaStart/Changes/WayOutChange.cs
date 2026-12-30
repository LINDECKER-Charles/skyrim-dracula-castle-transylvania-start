using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using Noggog;
using TransylvaniaStart.Geometry;

namespace TransylvaniaStart.Changes;

/// <summary>
/// Two ways out of Transylvania that do not depend on the tome: the teleport spell of the original, which only led to the
/// castle, and a stone in front of it. Both lead to the shore of Solitude. Neither relies on the setup quest, so they
/// work whenever the plugin is added.
/// </summary>
internal sealed class WayOutChange : IChange
{
    public const string ShoreMarkerEditorId = "DCT_SolitudeShoreMarker";
    public const string StoneEditorId = "DCT_ReturnStone";

    /// <summary>
    /// The shore, where the map marker of the castle stood. That marker is on a platform that leaves with the castle: this
    /// one is on the ground below, above the sea.
    /// </summary>
    private static readonly P3Float ShoreHint = new(-61312, 87488, -13870);
    private const float ShoreHeading = 0.1f;

    /// <summary>On the raised edge of the arrival platform, left of the bridge: in sight on arrival, off every path.</summary>
    private static readonly P3Float StonePosition = new(1305, -422, -26452);
    private static readonly P3Float LightPosition = new(1287, -458, -26290);
    private const float StoneHeading = 1.095f;
    private const float StoneScale = 0.8f;

    private const string StoneModel = @"Clutter\Tombstones\Tombstone01.nif";
    private const string OriginalScript = "HO20_TeleportSpellScript";
    private const float MaxShift = 64;
    private const float MaxHeight = 32;

    public string Id => "way-out";

    public string Title => "sortir de Transylvanie : sort de téléportation d'origine et pierre devant le château";

    public IReadOnlyList<ExpectedChange> Expected { get; } = [new(Forms.TeleportEffect, "VirtualMachineAdapter", "Description")];

    public void Apply(PatchContext context)
    {
        AddShoreMarker(context);
        RedirectSpell(context);
        AddStone(context);
    }

    private void AddShoreMarker(PatchContext context)
    {
        var ground = NavmeshSurface.Of(context.LinkCache.Resolve<IWorldspaceGetter>(Forms.Tamriel)).Closest(ShoreHint, MaxHeight);
        Overrides.Require(ground is not null && Vectors.HorizontalDistance(ground.Value, ShoreHint) <= MaxShift, Id, "un sol praticable existe sur la rive de Solitude");
        PlacedReferences.AddPersistent(context, Forms.Tamriel, PlacedReferences.Marker(NewForms.ShoreMarker, ShoreMarkerEditorId, ground!.Value, ShoreHeading));
    }

    private void RedirectSpell(PatchContext context)
    {
        var effect = context.Patch.MagicEffects.GetOrAddAsOverride(context.LinkCache.Resolve<IMagicEffectGetter>(Forms.TeleportEffect));
        Overrides.Require(
            effect.VirtualMachineAdapter?.Scripts is [{ Name: OriginalScript }],
            Id,
            $"{Forms.TeleportEffect} porte {OriginalScript} et lui seul");
        effect.VirtualMachineAdapter = Scripts.Attach(Scripts.Entry(
            "DCT_TeleportEffectScript",
            ("CastleMarker", Forms.TransylvaniaFrontMarker),
            ("ShoreMarker", NewForms.ShoreMarker),
            ("SolitudeCastleMarker", Forms.SolitudeCastleMarker),
            ("SolitudeFrontMarker", NewForms.SolitudeFrontMarker)));
        effect.Description = "Teleports you to Castle Dracula or, from there, to the shore of Solitude.";
    }

    private static void AddStone(PatchContext context)
    {
        context.Patch.Activators.Add(new Mutagen.Bethesda.Skyrim.Activator(NewForms.ReturnStone, SkyrimRelease.SkyrimSE)
        {
            EditorID = StoneEditorId,
            Name = "the Shore of Solitude",
            ActivateTextOverride = "Return to",
            ObjectBounds = new ObjectBounds { First = new(-42, -28, -45), Second = new(28, 28, 161) },
            Model = new Model { File = StoneModel },
            VirtualMachineAdapter = Scripts.Attach(Scripts.Entry("DCT_ReturnStoneScript", ("ShoreMarker", NewForms.ShoreMarker))),
        });
        PlacedReferences.AddPersistent(context, Placed(NewForms.ReturnStoneRef, "DCT_ReturnStoneRef", NewForms.ReturnStone, StonePosition, StoneScale));
        PlacedReferences.AddTemporary(context, Placed(NewForms.ReturnStoneLight, "DCT_ReturnStoneLight", Forms.BlueLight, LightPosition, null));
    }

    private static PlacedObject Placed(FormKey key, string editorId, FormKey @base, P3Float position, float? scale) => new(key, SkyrimRelease.SkyrimSE)
    {
        EditorID = editorId,
        Base = @base.ToNullableLink<IPlaceableObjectGetter>(),
        Placement = new Placement { Position = position, Rotation = new P3Float(0, 0, StoneHeading) },
        Scale = scale,
    };
}
