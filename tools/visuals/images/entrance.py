"""The front door, where the passage arrives."""
import kit

SIZE = (1920, 1080)


def render(docs):
    docs.readme("you arrive at the front door.")
    c = kit.Canvas(kit.frame("entrance", SIZE))
    c.caption("The front door", "The passage arrives here")
    return c
