"""The shore of Solitude, as the original leaves it until the final boss and as this add-on does."""
import kit

SIZE = (1920, 1080)


def render(docs):
    docs.readme("**Two patrols at Solitude** roam the former castle site opposite the docks.")
    docs.readme("The castle and its invisible walls are gone.")
    c, (before, after) = kit.side_by_side(SIZE, [("solitude-before", (0.44, 0.5)), ("solitude-after", (0.44, 0.5))])
    c.shade([(0, 225), (0.18, 0), (1, 0)])
    c.caption("The shore of Solitude", "Two vampire patrols roam the shore opposite the docks")
    c.heading(before, "Dracula's Castle alone", "Off the docks until the final boss is dead")
    c.heading(after, "With this add-on", "The castle and its invisible walls are gone")
    return c
