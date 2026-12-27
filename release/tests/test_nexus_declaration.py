"""The declared Nexus file names the archive of a release and only carries what the upload form accepts."""

import copy
import json
import unittest

from release.nexus.declaration import DECLARATION, ROOT, read_declarations
from release.tests.fixtures import DECLARATION as FIXTURE
from release.tests.fixtures import CheckoutTestCase, write

PAGE = "https://www.nexusmods.com/skyrimspecialedition/mods/1"
# Nexus numbers a mod across games: the game id in the high 32 bits, the number of the page address in the low ones.
SKYRIM_SE_GAME_ID = 1704


class DeclarationTests(CheckoutTestCase):
    def declare(self, data):
        write(self.root, "release/nexus.json", json.dumps(data))
        return read_declarations(self.root / "release/nexus.json", self.root)["main"]

    def changed(self, **changes):
        data = copy.deepcopy(FIXTURE)
        data["files"]["main"].update(changes)
        return data

    def test_the_shipped_declaration_is_one_file_of_the_mod_page(self):
        shipped = json.loads(DECLARATION.read_text(encoding="utf-8"))
        number = int(shipped["page"].rsplit("/", 1)[1])
        self.assertEqual(int(shipped["modId"]), (SKYRIM_SE_GAME_ID << 32) + number)
        self.assertEqual(list(shipped["files"]), ["main"])
        self.assertTrue(shipped["files"]["main"]["fileId"].isdecimal())
        self.assertEqual(shipped["files"]["main"]["displayName"], "Dracula's Castle - Transylvania Start")
        self.assertEqual(shipped["files"]["main"]["archiveName"], "DraculasCastleTransylvaniaStart-{version}.zip")
        self.assertEqual(shipped["files"]["main"]["description"], "docs/nexus/file-description.txt")
        self.assertEqual(read_declarations(DECLARATION, ROOT)["main"].page, shipped["page"])

    def test_names_the_archive_and_the_file(self):
        main = self.declare(FIXTURE)
        self.assertEqual(main.archive_name_of("1.0.0"), "DraculasCastleTransylvaniaStart-1.0.0.zip")
        self.assertEqual(main.display_name_of("1.0.0"), "Dracula's Castle - Transylvania Start")
        self.assertEqual(main.description, "Patch for Dracula's Castle.")

    def test_refuses_what_nexus_would_refuse_once_the_archive_is_sent(self):
        for text in ("", "x" * 256):
            write(self.root, "docs/nexus/file-description.txt", text)
            with self.assertRaises(ValueError):
                self.declare(FIXTURE)
        write(self.root, "docs/nexus/file-description.txt", "x" * 255)
        self.declare(FIXTURE)
        with self.assertRaises(ValueError):
            self.declare(self.changed(displayName="x" * 51))
        self.declare(self.changed(displayName="x" * 50))

    def test_names_a_file_as_the_upload_form_of_nexus_allows(self):
        for name in ("Dracula's Castle - Transylvania Start — 1.0", "Dracula's Castle: Start", "Start & Co"):
            with self.assertRaises(ValueError):
                self.declare(self.changed(displayName=name))

    def test_refuses_a_page_of_another_game_or_identifiers_that_are_not_nexus_ones(self):
        for data in ({**FIXTURE, "page": "https://example.test/mods/1"},
                     {**FIXTURE, "page": "https://www.nexusmods.com/skyrim/mods/1"},
                     {**FIXTURE, "page": PAGE},
                     {**FIXTURE, "modId": "11"},
                     {**FIXTURE, "page": PAGE, "modId": "0"},
                     self.changed(fileId="12"), self.changed(fileId=22)):
            with self.assertRaises(ValueError):
                self.declare(data)

    def test_a_published_declaration_is_accepted(self):
        main = self.declare({**self.changed(fileId="22"), "page": PAGE, "modId": "11"})
        self.assertEqual((main.page, main.mod_id, main.file_id), (PAGE, "11", "22"))

    def test_refuses_unknown_fields_and_templates(self):
        for data in ({**FIXTURE, "extra": "x"}, self.changed(extra="x"),
                     self.changed(archiveName="../{version}.zip"),
                     *(self.changed(displayName=template) for template in ("{build}", "{0}", "{"))):
            with self.assertRaises(ValueError):
                self.declare(data)

    def test_refuses_a_description_outside_the_repository_or_missing(self):
        outside = self.root.parent / f"{self.root.name}-outside.txt"
        outside.write_text("outside", encoding="utf-8")
        self.addCleanup(outside.unlink)
        for path in (f"../{outside.name}", str(outside), "docs/nexus/missing.txt"):
            with self.assertRaisesRegex(ValueError, "not found"):
                self.declare(self.changed(description=path))

    def test_refuses_a_declaration_without_files_or_with_bad_keys(self):
        with self.assertRaises(ValueError):
            self.declare({**FIXTURE, "files": {}})
        with self.assertRaises(ValueError):
            self.declare({**FIXTURE, "files": {"Main": FIXTURE["files"]["main"]}})

    def test_refuses_invalid_json(self):
        write(self.root, "release/nexus.json", "{")
        with self.assertRaisesRegex(ValueError, "not valid JSON"):
            read_declarations(self.root / "release/nexus.json", self.root)


if __name__ == "__main__":
    unittest.main()
