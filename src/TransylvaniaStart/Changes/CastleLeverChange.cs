using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>
/// The lever of the entrance hall, for a player who wants the castle back at Solitude once the Count is dead. It stands in
/// the place of the original one, whose script knows neither the setting nor the guards of Transylvania. Until then, the
/// original shows a lever that does nothing.
/// </summary>
internal sealed class CastleLeverChange : IChange
{
    public const string SettingEditorId = "DCT_LeverEnabled";
    public const string LeverScript = "DCT_CastleLever";

    private const string OriginalScript = "HO20_CastleTransportScript";
    private const string AnimationScript = "NorLever01SCRIPT";

    public string Id => "castle-lever";

    public string Title => "levier du hall : renvoyer le château à Solitude après la mort du Comte";

    public IReadOnlyList<ExpectedChange> Expected => [];

    public void Apply(PatchContext context)
    {
        context.Patch.Globals.Add(new GlobalShort(NewForms.LeverEnabled, SkyrimRelease.SkyrimSE) { EditorID = SettingEditorId, Data = 1 });
        Notifications.Add(context, NewForms.ToSolitudeMessage, "DCT_ToSolitudeMessage", "The castle now stands on the shore of Solitude.");
        Notifications.Add(context, NewForms.ToTransylvaniaMessage, "DCT_ToTransylvaniaMessage", "The castle is back in Transylvania.");
        Notifications.Add(context, NewForms.LeverOffMessage, "DCT_LeverOffMessage", "Nothing happens: the castle lever is off in the settings.");
        context.Patch.Activators.Add(Lever(context));
        AddReference(context);
    }

    /// <summary>The activator of the original with our script. Ours plays the sound, only when the castle does move.</summary>
    private Mutagen.Bethesda.Skyrim.Activator Lever(PatchContext context)
    {
        var lever = (Mutagen.Bethesda.Skyrim.Activator)context.LinkCache.Resolve<IActivatorGetter>(Forms.TransportLeverBase).Duplicate(NewForms.CastleLever);
        Overrides.Require(
            lever.VirtualMachineAdapter?.Scripts is [{ Name: AnimationScript }, { Name: OriginalScript }],
            Id,
            $"{Forms.TransportLeverBase} porte {AnimationScript} et {OriginalScript}");
        lever.EditorID = "DCT_CastleLever";
        lever.ActivationSound.Clear();
        lever.VirtualMachineAdapter!.Scripts[1] = Scripts.Entry(
            LeverScript,
            ("LeverEnabled", NewForms.LeverEnabled),
            ("SetupQuest", NewForms.SetupQuest),
            ("SolitudeFrontDoor", Forms.FrontDoorSolitude),
            ("ReturnMarker", NewForms.ReturnMarker),
            ("ShoreMarker", NewForms.ShoreMarker),
            ("SolitudeFrontMarker", NewForms.SolitudeFrontMarker),
            ("MoveSound", Forms.CastleMoveSound),
            ("ToSolitudeMessage", NewForms.ToSolitudeMessage),
            ("ToTransylvaniaMessage", NewForms.ToTransylvaniaMessage),
            ("LeverOffMessage", NewForms.LeverOffMessage));
        return lever;
    }

    private void AddReference(PatchContext context)
    {
        var original = PlacedReferences.Object(context, Forms.RealTransportLever);
        Overrides.Require(
            original.Base.FormKey == Forms.TransportLeverBase && original.EnableParent is { Flags: 0 } parent && parent.Reference.FormKey == Forms.CountDeathMarker,
            Id,
            $"{Forms.RealTransportLever} apparaît à la mort du Comte");

        var lever = PlacedReferences.Copy<PlacedObject>(context, Forms.RealTransportLever, NewForms.CastleLeverRef, original.Placement().Position);
        lever.EditorID = "DCT_CastleLeverRef";
        lever.Base = NewForms.CastleLever.ToNullableLink<IPlaceableObjectGetter>();
        PlacedReferences.AddTemporaryToCell(context, PlacedReferences.CellOf(context, Forms.RealTransportLever), lever);
    }
}
