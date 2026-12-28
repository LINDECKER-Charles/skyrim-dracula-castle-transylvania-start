"""README header: the title beside the castle in Transylvania."""
import kit

SIZE = (1280, 400)


def render(docs):
    docs.readme("The castle and its invisible walls are gone.")
    c = kit.Canvas(kit.frame("castle-wide", SIZE))
    c.title(0.66, 98, ["Solitude stays clear. A tome takes you there."])
    return c
