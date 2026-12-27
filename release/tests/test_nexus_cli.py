"""The command line: a clear refusal for what is missing, a warning only for an Unreleased version."""

import io
import unittest
from unittest import mock

from release.nexus.__main__ import main
from release.tests.fixtures import CHANGELOG, CheckoutTestCase, write


class CliTests(CheckoutTestCase):
    def run_cli(self, *argv, env=None):
        stdout, stderr = io.StringIO(), io.StringIO()
        with mock.patch.dict("os.environ", env or {"GITHUB_ACTIONS": ""}):
            code = main(list(argv), stdout, stderr, self.root)
        return code, stdout.getvalue(), stderr.getvalue()

    def test_an_unreleased_version_passes_with_a_warning(self):
        code, out, err = self.run_cli("check", "--version", "1.0.0")
        self.assertEqual(code, 0)
        self.assertIn("DraculasCastleTransylvaniaStart-1.0.0.zip", out)
        self.assertIn("1 change(s)", out)
        self.assertIn("warning: ", err)
        self.assertIn("Unreleased", err)

    def test_the_warning_is_an_annotation_on_github_actions(self):
        _, _, err = self.run_cli("check", "--version", "1.0.0", env={"GITHUB_ACTIONS": "true"})
        self.assertTrue(err.startswith("::warning::"))

    def test_strict_turns_the_warning_into_a_failure(self):
        code, _, err = self.run_cli("check", "--version", "1.0.0", "--strict")
        self.assertEqual(code, 1)
        self.assertIn("--strict", err)

    def test_a_dated_version_passes_without_warning(self):
        write(self.root, ".github/CHANGELOG.md", CHANGELOG.replace("- Unreleased", "- 2026-12-20"))
        code, _, err = self.run_cli("check", "--version", "1.0.0", "--strict")
        self.assertEqual((code, err), (0, ""))

    def test_a_version_without_changelog_section_fails(self):
        code, _, err = self.run_cli("check", "--version", "2.0.0")
        self.assertEqual(code, 1)
        self.assertIn("[2.0.0]", err)

    def test_a_missing_page_file_is_named(self):
        (self.root / "docs/nexus/description.bbcode").unlink()
        code, _, err = self.run_cli("check", "--version", "1.0.0")
        self.assertEqual(code, 1)
        self.assertIn("description.bbcode", err)

    def test_a_missing_file_description_is_named(self):
        (self.root / "docs/nexus/file-description.txt").unlink()
        code, _, err = self.run_cli("check", "--version", "1.0.0")
        self.assertEqual(code, 1)
        self.assertIn("file-description.txt", err)

    def test_a_malformed_version_fails(self):
        self.assertEqual(self.run_cli("check", "--version", "1.0")[0], 1)

    def test_an_unknown_file_fails(self):
        code, _, err = self.run_cli("check", "--version", "1.0.0", "--file", "other")
        self.assertEqual(code, 1)
        self.assertIn("Unknown Nexus file", err)

    def test_preview_writes_the_page(self):
        out = self.root / "work/nexus-preview/index.html"
        code, stdout, _ = self.run_cli("preview", "--version", "1.0.0", "--out", str(out))
        self.assertEqual(code, 0)
        self.assertTrue(out.is_file())
        self.assertIn("preview", stdout)


if __name__ == "__main__":
    unittest.main()
