"""The Count's door, at the top of the climb."""
import kit

SIZE = (1920, 1080)


def render(docs):
    docs.design("so the climb goes through the same towers in the same order as at Solitude.")
    c = kit.Canvas(kit.frame("count", SIZE))
    c.caption("The Count is waiting", "At the top of the climb, behind his guards")
    return c
