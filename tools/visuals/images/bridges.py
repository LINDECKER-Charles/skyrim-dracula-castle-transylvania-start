"""The climb: the six bridges between the towers, then the Count's door, and who stands there."""
import kit

SIZE = (1920, 1080)
VIEW = "towers"
# Middle of each bridge (DoorTable, game units) and its enemies (EncounterTable), from top to bottom of each side.
LEFT = (
    ((797, 8588, -10392), 250, "Fourth bridge", "To the portal"),
    ((3294, 7400, -14277), 430, "Third bridge", "Five mummies"),
    ((5678, 5766, -15767), 610, "Second bridge", "Four mummies"),
    ((6722, 2197, -18470), 790, "First bridge", "Four mummies"),
)
RIGHT = (
    ((5998, -3181, -11805), 200, "Fifth bridge", "From the portal"),
    ((9457, -265, -13896), 450, "The Count's door", "Two giant skeletons"),
    ((7409, -1370, -16275), 680, "Sixth bridge", "Two undead witchblades"),
)


def render(docs):
    docs.design("13 outside doors get their destination, both ways")
    docs.design("19 outside enemies and 3 triggers are copied to the same place of the Transylvania castle.")
    c = kit.Canvas(kit.frame(VIEW, SIZE))
    c.shade([(0, 200), (0.16, 130), (0.26, 0), (0.77, 0), (0.86, 130), (1, 200)], horizontal=True)
    c.caption("Six bridges to the Count", "Every tower door now leads to the next bridge, and its enemies are there")
    for notes, x, right in ((LEFT, kit.MARGIN, False), (RIGHT, 1590, True)):
        for point, y, title, line in notes:
            c.note((x, y), kit.locate(VIEW, point), title, line, width=280, right=right)
    return c
