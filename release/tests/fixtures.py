"""A throwaway checkout holding a complete, valid Nexus page: tests never read the real docs/nexus files."""

import json
import tempfile
import unittest
from pathlib import Path

from release.nexus.page import RAW_PREFIX

DESCRIPTION = f"""[center][img]{RAW_PREFIX}docs/images/cover.png[/img][/center]
[b]Fixes[/b]
[list]
[*]One
[*]Two
[/list]
[spoiler=Details]More[/spoiler]
"""
CHANGELOG = """# Changelog

## [1.0.0] - Unreleased

### Fixed

- A fix, see [the details](docs/DESIGN.md).

## [0.9.0] - 2026-01-01

- Older.
"""
DECLARATION = {
    "page": None,
    "modId": None,
    "files": {"main": {"fileId": None, "displayName": "Dracula's Castle - Transylvania Start",
                       "archiveName": "DraculasCastleTransylvaniaStart-{version}.zip",
                       "description": "docs/nexus/file-description.txt"}},
}


def write(root, relative, text):
    path = root / relative
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8")


def populate(root):
    write(root, "docs/nexus/summary.txt", "The castle in Transylvania from the start.\n")
    write(root, "docs/nexus/description.bbcode", DESCRIPTION)
    write(root, "docs/nexus/file-description.txt", "Patch for Dracula's Castle.")
    write(root, "docs/images/cover.png", "png")
    write(root, "release/nexus.json", json.dumps(DECLARATION))
    write(root, ".github/CHANGELOG.md", CHANGELOG)


class CheckoutTestCase(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        populate(self.root)
