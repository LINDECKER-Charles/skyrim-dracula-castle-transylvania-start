"""The way to the castle in three pictures."""
import kit

SIZE = (1920, 1080)
STEPS = (  # view, part of it that stays, title, line
    ("recipe", (0.5, 0.5), "Make it", "At any forge, no perk needed"),
    ("tome-made", (0.52, 0.5), "Read it", "It teaches a lesser power"),
    ("entrance", (0.53, 0.5), "Travel", "To the front door, and back again"),
)


def render(docs):
    docs.readme("the tome teaches *Passage to Transylvania*, a lesser power without cost.")
    docs.design("travels to the front door in Transylvania. From the castle, inside or outside, it travels back to that marker")
    c, centres = kit.side_by_side(SIZE, [step[:2] for step in STEPS])
    c.shade([(0, 215), (0.17, 0), (1, 0)])
    c.caption("One tome to get there", "Passage to Transylvania, a lesser power without cost")
    for x, (*_, title, line) in zip(centres, STEPS):
        c.heading(x, title, line)
    return c
