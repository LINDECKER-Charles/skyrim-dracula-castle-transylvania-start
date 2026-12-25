"""The castle in its mountains."""
import kit

SIZE = (1920, 1080)


def render(docs):
    docs.readme("The castle stands in Transylvania from the start")
    c = kit.Canvas(kit.frame("castle", SIZE))
    c.caption("Transylvania from the start", "The castle stands here on the first day")
    return c
