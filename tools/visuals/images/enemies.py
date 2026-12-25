"""Two of the enemies that guard the way up."""
import kit

SIZE = (1920, 1080)


def render(docs):
    docs.design("19 outside enemies and 3 triggers are copied to the same place of the Transylvania castle.")
    c = kit.Canvas(kit.frame("witchblades", SIZE))
    c.caption("The way up is guarded", "The enemies of the bridges stand in Transylvania too")
    return c
