"""The text of the Nexus page is checked offline, and rendered as an escaped, standalone preview."""

import unittest

from release.nexus.page import (RAW_PREFIX, PageError, Renderer, check_bbcode, check_page, check_summary, page_files,
                                parse_bbcode, render_preview)
from release.tests.fixtures import CheckoutTestCase, write


class BBCodeTests(CheckoutTestCase):
    def fault(self, source, expected):
        with self.assertRaises(PageError) as raised:
            check_bbcode(source, self.root)
        self.assertIn(expected, raised.exception.message)
        return raised.exception

    def test_well_formed_text_is_accepted(self):
        check_bbcode("[center][b]a[/b] [url=https://example.org/x]b[/url][/center]\n[line]\n"
                     "[list=1]\n[*]one\n[*]two [i]x[/i]\n[/list]\n[spoiler=More]\n[list][*]a[/list]\n[/spoiler]",
                     self.root)

    def test_unknown_tag(self):
        self.assertEqual(self.fault("a\n[blink]x[/blink]", "unknown").line, 2)

    def test_unclosed_tag(self):
        self.assertEqual(self.fault("[b]a\nb", "unclosed").line, 1)

    def test_misnested_tags(self):
        self.fault("[b][i]a[/b][/i]", "badly nested")

    def test_closing_without_opening(self):
        self.fault("a[/b]", "without an opening [b]")

    def test_item_outside_list(self):
        self.fault("[b][*]a[/b]", "outside a list")
        self.fault("[*]a", "outside a list")

    def test_line_is_empty(self):
        self.fault("[line]a[/line]", "no [/line]")
        self.fault("[line=3]", "takes no argument")

    def test_required_argument(self):
        self.fault("[size]a[/size]", "expects an argument")

    def test_placeholder(self):
        self.assertEqual(self.fault("ok\n{{AUTHOR_NEXUS_NAME}}", "placeholder").line, 2)

    def test_links_are_http_only(self):
        self.fault("[url=javascript:alert(1)]x[/url]", "address refused")
        self.fault("[url]ftp://example.org/a[/url]", "address refused")
        check_bbcode("[url]http://example.org/a[/url]", self.root)

    def test_images_are_https_only(self):
        self.fault("[img]http://example.org/a.png[/img]", "address refused")

    def test_repository_image_must_exist(self):
        check_bbcode(f"[img]{RAW_PREFIX}docs/images/cover.png[/img]", self.root)
        self.fault(f"[img]{RAW_PREFIX}docs/images/absent.png[/img]", "does not exist in the repository")
        self.fault(f"[url]{RAW_PREFIX}../etc/passwd[/url]", "does not exist in the repository")

    def test_other_repositories_are_not_checked(self):
        check_bbcode("[img]https://raw.githubusercontent.com/someone/else/main/a.png[/img]", self.root)


class SummaryTests(unittest.TestCase):
    def test_valid(self):
        check_summary("x" * 350 + "\n")

    def test_too_long(self):
        with self.assertRaises(PageError):
            check_summary("x" * 351)

    def test_empty_or_multiline(self):
        for text in ("  \n", "a\nb"):
            with self.assertRaises(PageError):
                check_summary(text)

    def test_placeholder(self):
        with self.assertRaises(PageError):
            check_summary("Fixes {{WHAT}}")


class RenderTests(CheckoutTestCase):
    def render(self, source):
        return Renderer(self.root, self.root / "work/nexus-preview").render(parse_bbcode(source))

    def test_text_is_escaped(self):
        rendered = self.render("<script>alert(1)</script> & <Hold>")
        self.assertNotIn("<script>", rendered)
        self.assertIn("&lt;script&gt;", rendered)
        self.assertIn("&amp; &lt;Hold&gt;", rendered)

    def test_link_target_is_escaped(self):
        self.assertIn('href="https://example.org/?a=1&amp;b=&quot;"',
                      self.render('[url=https://example.org/?a=1&b="]x[/url]'))

    def test_spoiler_becomes_details(self):
        rendered = self.render("[spoiler=How it <works>]hidden[/spoiler]")
        self.assertIn("<details><summary>How it &lt;works&gt;</summary>hidden</details>", rendered)

    def test_list_items(self):
        self.assertIn("<ol><li>a</li><li>b</li></ol>", self.render("[list=1]\n[*]a\n[*]b\n[/list]"))

    def test_repository_image_is_rewritten_to_the_checkout(self):
        rendered = self.render(f"[img]{RAW_PREFIX}docs/images/cover.png[/img]")
        self.assertIn('src="../../docs/images/cover.png"', rendered)
        self.assertNotIn("githubusercontent", rendered)

    def test_other_image_is_kept(self):
        self.assertIn('src="https://example.org/a.png"', self.render("[img]https://example.org/a.png[/img]"))

    def test_bad_color_is_dropped(self):
        self.assertNotIn("style", self.render("[color=red;background:url(x)]a[/color]"))


class PageTests(CheckoutTestCase):
    def test_valid_page(self):
        check_page(self.root)

    def test_missing_file_is_named(self):
        page_files(self.root)["summary"].unlink()
        with self.assertRaisesRegex(ValueError, "summary.txt"):
            check_page(self.root)

    def test_error_names_file_and_line(self):
        write(self.root, "docs/nexus/description.bbcode", "a\n[b]x")
        with self.assertRaisesRegex(ValueError, r"description\.bbcode:2 : unclosed"):
            check_page(self.root)

    def test_preview_is_standalone(self):
        out = render_preview("1.0.0", self.root / "work/nexus-preview/index.html", self.root)
        page = out.read_text(encoding="utf-8")
        for expected in ("Dracula&#x27;s Castle - Transylvania Start", "DraculasCastleTransylvaniaStart-1.0.0.zip",
                         "<details>", "docs/images/cover.png", "The castle in Transylvania"):
            self.assertIn(expected, page)
        for forbidden in ("<script", "githubusercontent.com"):
            self.assertNotIn(forbidden, page)
        self.assertLess(page.index("<h1>"), page.index("Files</h2>"))
        self.assertLess(page.index("Description</h2>"), page.index("Files</h2>"))

    def test_preview_refuses_an_invalid_page(self):
        write(self.root, "docs/nexus/description.bbcode", "[b]open")
        with self.assertRaises(ValueError):
            render_preview("1.0.0", self.root / "index.html", self.root)


if __name__ == "__main__":
    unittest.main()
