using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;

namespace TransylvaniaStart.Changes;

/// <summary>
/// The way in and out: a tome made at any forge, without perk, teaching a power that opens a passage to the castle, or
/// back to where the player came from. The teleport spell of the original, given after the Count's death, is untouched.
/// </summary>
internal sealed class PassageSpellChange : IChange
{
    private const string Name = "Passage to Transylvania";
    private const string TomeModel = @"Clutter\Books\SpellTomeConjurationLowPoly.nif";

    private static readonly (FormKey Item, int Count)[] Ingredients = [(Forms.DaedraHeart, 1), (Forms.EbonyIngot, 1), (Forms.BurnedBook, 2)];

    public string Id => "passage-spell";

    public string Title => "tome de sort à fabriquer : passage vers le château et retour";

    public IReadOnlyList<ExpectedChange> Expected => [];

    public void Apply(PatchContext context)
    {
        var front = PlacedReferences.Object(context, Forms.TransylvaniaFrontMarker).Placement();
        PlacedReferences.AddPersistent(context, PlacedReferences.Marker(NewForms.ReturnMarker, "DCT_ReturnMarker", front.Position, front.Rotation.Z));

        context.Patch.Messages.Add(new Message(NewForms.CombatMessage, SkyrimRelease.SkyrimSE)
        {
            EditorID = "DCT_CombatMessage",
            Description = "You cannot open a passage while enemies are near.",
            DisplayTime = 3,
            INAM = new byte[4],
        });
        context.Patch.MagicEffects.Add(Effect());
        context.Patch.Spells.Add(Spell());
        context.Patch.Books.Add(Tome());
        context.Patch.ConstructibleObjects.Add(Recipe());
    }

    private static MagicEffect Effect() => new(NewForms.PassageEffect, SkyrimRelease.SkyrimSE)
    {
        EditorID = "DCT_PassageEffect",
        Name = Name,
        Description = "Opens a passage to Castle Dracula or, from there, back to where you came from.",
        Archetype = new MagicEffectArchetype(MagicEffectArchetype.TypeEnum.Script),
        Flags = MagicEffect.Flag.NoDuration | MagicEffect.Flag.NoMagnitude | MagicEffect.Flag.NoArea,
        CastType = CastType.FireAndForget,
        TargetType = TargetType.Self,
        VirtualMachineAdapter = Scripts.Attach(Scripts.Entry(
            "DCT_PassageEffectScript",
            ("Transylvania", Forms.Transylvania),
            ("CastleLocation", Forms.CastleLocation),
            ("CastleMarker", Forms.TransylvaniaFrontMarker),
            ("ReturnMarker", NewForms.ReturnMarker),
            ("FallbackMarker", Forms.SolitudeTravelMarker),
            ("CombatMessage", NewForms.CombatMessage),
            ("PortalSound", Forms.PortalSound),
            ("TeleportOutEffect", Forms.TeleportOutEffect),
            ("TeleportInEffect", Forms.TeleportInEffect),
            ("TeleportIdle", Forms.TeleportIdle))),
    };

    private static Spell Spell()
    {
        var spell = new Spell(NewForms.PassageSpell, SkyrimRelease.SkyrimSE)
        {
            EditorID = "DCT_PassageSpell",
            Name = Name,
            Type = SpellType.LesserPower,
            CastType = CastType.FireAndForget,
            TargetType = TargetType.Self,
            EquipmentType = Forms.VoiceEquipSlot.ToNullableLink<IEquipTypeGetter>(),
        };
        spell.Effects.Add(new Effect { BaseEffect = NewForms.PassageEffect.ToNullableLink<IMagicEffectGetter>(), Data = new EffectData() });
        return spell;
    }

    private static Book Tome() => new(NewForms.PassageTome, SkyrimRelease.SkyrimSE)
    {
        EditorID = "DCT_PassageTome",
        Name = $"Spell Tome: {Name}",
        BookText = "<font face='$HandwrittenFont'><font size='30'><p align='center'>\nPassage to Transylvania</p></font></font>",
        ObjectBounds = new ObjectBounds { First = new(-9, -13, -2), Second = new(9, 13, 2) },
        Model = new Model { File = TomeModel },
        Teaches = new BookSpell { Spell = NewForms.PassageSpell.ToLink<ISpellGetter>() },
        Keywords = [Forms.VendorItemBook.ToLink<IKeywordGetter>(), Forms.VendorItemSpellTome.ToLink<IKeywordGetter>()],
        Weight = 1,
        Value = 100,
    };

    private static ConstructibleObject Recipe()
    {
        var recipe = new ConstructibleObject(NewForms.PassageRecipe, SkyrimRelease.SkyrimSE)
        {
            EditorID = "DCT_RecipePassageTome",
            CreatedObject = NewForms.PassageTome.ToNullableLink<IConstructibleGetter>(),
            CreatedObjectCount = 1,
            WorkbenchKeyword = Forms.ForgeKeyword.ToNullableLink<IKeywordGetter>(),
            Items = [],
        };
        foreach (var (item, count) in Ingredients)
        {
            recipe.Items.Add(new ContainerEntry { Item = new ContainerItem { Item = item.ToLink<IItemGetter>(), Count = count } });
        }

        // Listed once the player holds a burned book, until they hold the tome or know the power.
        recipe.Conditions.Add(ItemCount(Forms.BurnedBook, CompareOperator.GreaterThanOrEqualTo, 1));
        recipe.Conditions.Add(ItemCount(NewForms.PassageTome, CompareOperator.EqualTo, 0));
        var knowsSpell = new HasSpellConditionData();
        knowsSpell.Spell.Link.SetTo(NewForms.PassageSpell);
        recipe.Conditions.Add(new ConditionFloat { Data = knowsSpell, CompareOperator = CompareOperator.EqualTo, ComparisonValue = 0 });
        return recipe;
    }

    private static ConditionFloat ItemCount(FormKey item, CompareOperator comparison, float value)
    {
        var data = new GetItemCountConditionData();
        data.ItemOrList.Link.SetTo(item);
        return new ConditionFloat { Data = data, CompareOperator = comparison, ComparisonValue = value };
    }
}
