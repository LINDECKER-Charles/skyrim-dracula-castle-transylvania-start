"""What the power says, read from the class that writes it in the plugin."""
import re

import kit

SIZE = (1920, 1080)
SOURCE = kit.ROOT / "src" / "TransylvaniaStart" / "Changes" / "PassageSpellChange.cs"


def render(docs):
    docs.readme("The power is refused in combat.")
    source = SOURCE.read_text(encoding="utf-8")
    name = re.search(r'const string Name = "(.+?)"', source)[1]
    refusal, effect = re.findall(r'Description = "(.+?)"', source)
    c = kit.Canvas(kit.frame("power", SIZE))
    c.shade([(0, 150), (0.5, 0), (1, 0)], horizontal=True)
    c.caption("There and back", "The same power takes you home")
    left, top, right, middle = 72, 270, 972, 522
    effect, refusal = (kit.wrap(words, kit.font(36), 780) for words in (effect, f"In combat: {refusal}"))
    lines = [(202 + 46 * i, words) for i, words in enumerate(effect)]
    lines += [(lines[-1][0] + 86 + 46 * i, words) for i, words in enumerate(refusal)]
    c.panel((left, top, right, top + lines[-1][0] + 58))
    c.text((middle, top + 84), name, 46, style=kit.BOLD, anchor="m")
    c.text((middle, top + 128), "Lesser power, without cost", 30, kit.ROSE, anchor="m")
    for y, words in lines:
        c.text((middle, top + y), words, 36, anchor="m")
    return c
