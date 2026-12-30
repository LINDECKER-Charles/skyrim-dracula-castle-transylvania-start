using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using TransylvaniaStart.Verification;

namespace TransylvaniaStart.Tests;

public class WorldStateTests
{
    private readonly SkyrimMod _mod = new(Synthetic.OriginalKey, SkyrimRelease.SkyrimSE);
    private readonly Cell _cell;

    public WorldStateTests()
    {
        _cell = new Cell(_mod.GetNextFormKey(), SkyrimRelease.SkyrimSE);
        var subBlock = new CellSubBlock();
        subBlock.Cells.Add(_cell);
        var block = new CellBlock();
        block.SubBlocks.Add(subBlock);
        _mod.Cells.Add(block);
    }

    [Fact]
    public void Reference_without_parent_follows_its_own_flag()
    {
        Assert.True(IsEnabled(Add()));
        Assert.False(IsEnabled(Add(disabled: true)));
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public void Child_follows_its_parent_or_the_opposite(bool parentDisabled, bool opposite, bool expected) =>
        Assert.Equal(expected, IsEnabled(Add(Add(disabled: parentDisabled), opposite)));

    [Fact]
    public void Script_enables_a_marker_and_its_children_but_not_a_child_directly()
    {
        var marker = Add(disabled: true);
        var child = Add(marker);

        Assert.True(IsEnabled(child, marker.FormKey));
        Assert.False(IsEnabled(child, child.FormKey));
    }

    [Fact]
    public void Script_disables_a_reference_but_not_a_child_of_an_enabled_marker()
    {
        var door = Add();
        var marker = Add();
        var child = Add(marker);
        var state = State([], [door.FormKey, child.FormKey]);

        Assert.False(state.IsEnabled(door));
        Assert.True(state.IsEnabled(child));
    }

    private bool IsEnabled(PlacedObject placed, params FormKey[] enabledByScripts) => State(enabledByScripts, []).IsEnabled(placed);

    private WorldState State(IEnumerable<FormKey> enabledByScripts, IEnumerable<FormKey> disabledByScripts) => new(
        new ISkyrimModGetter[] { _mod }.ToImmutableLinkCache<ISkyrimMod, ISkyrimModGetter>(),
        enabledByScripts.ToHashSet(),
        disabledByScripts.ToHashSet());

    private PlacedObject Add(PlacedObject? parent = null, bool opposite = false, bool disabled = false)
    {
        var placed = new PlacedObject(_mod.GetNextFormKey(), SkyrimRelease.SkyrimSE) { MajorRecordFlagsRaw = disabled ? 0x800 : 0 };
        if (parent is not null)
        {
            placed.EnableParent = new EnableParent
            {
                Reference = parent.FormKey.ToLink<IPlacedGetter>(),
                Flags = opposite ? EnableParent.Flag.SetEnableStateToOppositeOfParent : default,
            };
        }

        _cell.Temporary.Add(placed);
        return placed;
    }
}
