"""Nexus main image: the castle in Transylvania, with the title."""
import kit

SIZE = (1920, 1080)


def render(docs):
    docs.readme("The castle and its invisible walls are gone.")
    docs.readme("No SKSE needed. ESL-flagged plugin")
    c = kit.Canvas(kit.frame("cover", SIZE))
    c.title(0.98, 372, ["Solitude stays clear. A tome takes you there.", "No SKSE needed, light plugin"], mark=178)
    return c
