using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>
/// Leo waits at the Transylvania front door. His reference stays the original one, which the quest needs:
/// <see cref="SetupQuestChange"/> moves it, his waiting package now holds him at the new marker, and
/// <c>DCT_LeoScript</c> covers the trips that no path links to Transylvania.
/// </summary>
internal sealed class LeoChange : IChange
{
    private const string StartScript = "DCT_LeoScript";
    private const uint HoldRadius = 128;

    public string Id => "leo";

    public string Title => "Leo Belmont devant la porte du château de Transylvanie";

    public IReadOnlyList<ExpectedChange> Expected { get; } =
        [new(Forms.LeoRef, "VirtualMachineAdapter"), new(Forms.LeoStartPackage, "Data", "Conditions")];

    public void Apply(PatchContext context)
    {
        var placement = context.LinkCache.Resolve<IPlacedGetter>(Forms.LeoRef).Placement();
        PlacedReferences.AddPersistent(context, PlacedReferences.Marker(
            NewForms.LeoStartMarker,
            "DCT_LeoStartMarker",
            PlacedReferences.ToTransylvania(context, placement.Position, DoorTable.Front),
            placement.Rotation.Z));

        ((IPlacedNpc)Overrides.Placed(context, Forms.LeoRef)).VirtualMachineAdapter!.Scripts.Add(Scripts.Entry(
            StartScript,
            ("LeoQuest", Forms.LeoQuest),
            ("RefusePackage", Forms.LeoRefusePackage),
            ("InnMarker", Forms.WinkingSkeeverMarker),
            ("Transylvania", Forms.Transylvania),
            ("PortalSound", Forms.PortalSound),
            ("TeleportOutEffect", Forms.TeleportOutEffect)));

        var package = context.Patch.Packages.GetOrAddAsOverride(context.LinkCache.Resolve<IPackageGetter>(Forms.LeoStartPackage));
        // Stage 1 can now last for days before the player reaches the door.
        HoldUntilMet(package);
        var locations = package.Data.Values.OfType<PackageDataLocation>().ToList();
        Overrides.Require(locations.Count == 1, Id, "le package d'attente de Leo a un seul lieu");
        locations[0].Location = new LocationTargetRadius
        {
            Target = new LocationTarget { Link = NewForms.LeoStartMarker.ToLink<IPlacedGetter>() },
            Radius = HoldRadius,
        };
    }

    internal static void HoldUntilMet(Package package)
    {
        if (package.Conditions is not [ConditionFloat { CompareOperator: CompareOperator.EqualTo, ComparisonValue: 0,
            Data: GetStageConditionData stage } condition] || stage.Quest.Link.FormKey != Forms.LeoQuest)
        {
            throw new PatcherException("Condition d'attente de Leo inattendue (étape 0 requise).");
        }

        condition.CompareOperator = CompareOperator.LessThanOrEqualTo;
        condition.ComparisonValue = 1;
    }
}
