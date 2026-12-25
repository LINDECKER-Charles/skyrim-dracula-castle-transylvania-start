"""The shore of Solitude, as the original leaves it until the final boss and as this add-on does."""
import kit

SIZE = (1920, 1080)


def render(docs):
    docs.readme("**Nothing of the castle at Solitude**: no building, enemy, trigger or invisible wall, before or after the final boss.")
    c, (before, after) = kit.side_by_side(SIZE, [("solitude-before", (0.44, 0.5)), ("solitude-after", (0.44, 0.5))])
    c.shade([(0, 225), (0.18, 0), (1, 0)])
    c.caption("Solitude stays clear", "No building, enemy, trigger or invisible wall")
    c.heading(before, "Dracula's Castle alone", "Off the docks until the final boss is dead")
    c.heading(after, "With this add-on", "Nothing of the castle, before or after the boss")
    return c
