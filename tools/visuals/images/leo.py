"""Leo Belmont, who waits by the front door."""
import kit

SIZE = (1920, 1080)


def render(docs):
    docs.design("Leo waits at the front door in Transylvania.")
    c = kit.Canvas(kit.frame("leo", SIZE))
    c.caption("Leo Belmont is waiting", "By the front door in Transylvania, no longer at Solitude")
    return c
