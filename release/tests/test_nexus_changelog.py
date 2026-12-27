"""Nexus Mods lists, under a version, one line per change of the changelog."""

import unittest

from release.nexus.changelog import changes_of, parse_changelog, read_changelog, unreleased_versions
from release.nexus.versions import release_version

CHANGELOG = """# Changelog

Intro paragraph, not a change.

## [1.2.0] - 2026-12-20

Release summary, not a change.

### Added

- Markers on the `HO20_Organ` objectives, see
  [the details](docs/DESIGN.md).
- **Bold** start, *Named: Thing* and 2 * 3,
lazy continuation.

### Fixed

* Starred bullet.
  - Nested bullet.

## [1.1.0] - Unreleased

- Pending.

## [1.0.0] - 2026-12-02

- First.

[1.2.0]: https://example.test/compare/v1.1.0...v1.2.0
"""


class ParseTests(unittest.TestCase):
    def test_one_plain_line_per_bullet_without_headings_nor_paragraphs(self):
        changes = parse_changelog(CHANGELOG)
        self.assertEqual(changes["1.2.0"], (
            "Markers on the HO20_Organ objectives, see the details.",
            "Bold start, Named: Thing and 2 * 3, lazy continuation.",
            "Starred bullet.",
            "Nested bullet."))
        self.assertEqual(changes["1.0.0"], ("First.",))
        self.assertEqual(list(changes), ["1.2.0", "1.1.0", "1.0.0"])

    def test_refuses_a_version_declared_twice(self):
        with self.assertRaises(ValueError):
            parse_changelog("## [1.0.0]\n\n- a\n\n## [1.0.0]\n\n- b\n")

    def test_a_heading_without_version_closes_the_previous_section(self):
        self.assertEqual(parse_changelog("## [1.0.0]\n\n- a\n\n## Notes\n\n- b\n"), {"1.0.0": ("a",)})

    def test_unreleased_sections_are_told_apart(self):
        self.assertEqual(unreleased_versions(CHANGELOG), {"1.1.0"})
        self.assertEqual(unreleased_versions("## [2.0.0] - unreleased\r\n## [1.0.0] - 2026-01-01\r\n"), {"2.0.0"})


class ChangesTests(unittest.TestCase):
    def test_an_unreleased_section_still_lists_its_changes(self):
        self.assertEqual(changes_of(parse_changelog(CHANGELOG), "1.1.0"), ("Pending.",))

    def test_refuses_a_version_without_changes(self):
        with self.assertRaises(ValueError):
            changes_of(parse_changelog(CHANGELOG), "2.0.0")
        with self.assertRaises(ValueError):
            changes_of(parse_changelog("## [1.0.0]\n\nOnly a paragraph.\n"), "1.0.0")

    def test_the_shipped_changelog_lists_changes_for_each_version(self):
        changes, unreleased = read_changelog()
        self.assertTrue(changes["1.0.0"])
        self.assertTrue(unreleased <= set(changes))
        self.assertTrue(all(line and "\n" not in line for lines in changes.values() for line in lines))


class VersionTests(unittest.TestCase):
    def test_accepts_the_versions_of_the_patch_only(self):
        self.assertEqual(release_version("1.1.0-beta.1"), "1.1.0-beta.1")
        for refused in ("1.0", "01.0.0", "1.0.0+build", "../1.0.0", None):
            with self.assertRaises(ValueError):
                release_version(refused)


if __name__ == "__main__":
    unittest.main()
