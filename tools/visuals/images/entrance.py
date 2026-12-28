"""The front door, where the passage arrives."""
import kit

SIZE = (1920, 1080)


def render(docs):
    docs.design("travels to the front door in Transylvania.")
    c = kit.Canvas(kit.frame("entrance", SIZE))
    c.caption("The front door", "The passage arrives here")
    return c
