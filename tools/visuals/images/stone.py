"""The return stone, left of the bridge."""
import kit

SIZE = (1920, 1080)


def render(docs):
    docs.readme("a stone in front of the castle")
    c = kit.Canvas(kit.frame("stone", SIZE))
    c.caption("The return stone", "Back to the shore of Solitude")
    return c
