"""A version goes to Nexus Mods once, with the archive of its release and its requirements, and the API key never leaves
the API for the storage."""

import io
import json
import tempfile
import unittest
import urllib.error
from email.message import Message
from pathlib import Path

from release.nexus.__main__ import main
from release.nexus.api import NexusApi, completion_document
from release.nexus.changelog import parse_changelog
from release.nexus.declaration import NexusDeclaration
from release.nexus.publisher import NexusPlan, publish
from release.nexus.transport import NexusApiError, Session, Storage
from release.tests.fixtures import CHANGELOG, DECLARATION, CheckoutTestCase, write

UPLOAD = "0b8f2c4e-1d2a-4c3b-9e8f-7a6b5c4d3e2f"
STORAGE = "https://storage.example.test/part"
SECRET = "nexus-key-123"
PAGE = "https://www.nexusmods.com/skyrimspecialedition/mods/1"
FILE = NexusDeclaration("main", PAGE, "11", "22", "Dracula's Castle - Transylvania Start",
                        "DraculasCastleTransylvaniaStart-{version}.zip", "An add-on.")
CHANGES = parse_changelog("## [1.2.0] - 2026-12-20\n\n- familiars\n- guards\n\n## [1.1.0] - 2026-12-10\n\n- organ\n\n"
                          "## [1.0.0] - 2026-12-01\n\n- first\n")
CASTLE = [{"ranges": [{"min_version_id": "70", "max_version_id": "70"}]}]


def listed(version, position, **fields):
    return {"id": f"v{version}", "version": version, "position": position, "size_in_bytes": 1,
            "security_scan_status": "cleared", "supports_mod_managers": False, **fields}


class FakeApi:
    def __init__(self, versions, changelogs=(), states=("created", "available"), requirements=None):
        self.listed, self.changelog_entries = list(versions), list(changelogs)
        self.states, self.declared = list(states), dict(requirements or {})
        self.calls, self.parts, self.scan, self.changelog = [], [], "cleared", None

    def versions(self, file_id):
        self.calls.append(f"versions {file_id}")
        return list(self.listed)

    def requirements(self, version):
        return self.declared.get(version, [])

    def set_requirements(self, version, requirements):
        self.calls.append(f"require {version}")
        self.declared[version] = requirements

    def changelogs(self, mod_id):
        self.calls.append(f"changelogs {mod_id}")
        return self.changelog_entries

    def start_upload(self, filename, size):
        self.calls.append(f"start {filename}")
        self.size = size
        return {"id": UPLOAD, "part_size_bytes": 4, "complete_presigned_url": f"{STORAGE}/complete",
                "part_presigned_urls": [f"{STORAGE}/{n}" for n in range(-(-size // 4))]}

    def put_part(self, url, data):
        self.parts.append(data)
        return f"etag-{len(self.parts)}"

    def complete_upload(self, url, etags):
        self.calls.append(f"complete {len(etags)}")

    def finalise(self, upload):
        self.calls.append(f"finalise {upload}")

    def upload_state(self, upload):
        return self.states.pop(0) if self.states else "created"

    def create_version(self, file_id, request):
        self.calls.append(f"create {file_id}")
        self.request = request
        self.listed.append(listed(request["version"], "3", size_in_bytes=self.size, security_scan_status=self.scan))

    def add_changelog(self, mod_id, version, changelog):
        self.calls.append(f"changelog {mod_id} {version}")
        self.changelog = changelog


class PublishTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.archive = Path(temporary.name) / "DraculasCastleTransylvaniaStart-1.2.0.zip"
        self.archive.write_bytes(b"0123456789")
        self.reports, self.waits = [], []

    def publish(self, api, version="1.2.0"):
        publish(api, NexusPlan(FILE, version, self.archive, CHANGES), self.reports.append, self.waits.append)

    def warnings(self):
        return [line for line in self.reports if line.startswith("::warning::")]

    def test_sends_the_archive_in_parts_then_adds_the_version_its_changes_and_its_requirements(self):
        api = FakeApi([listed("1.0.0", "1"), listed("1.1.0", "2", supports_mod_managers=True)],
                      requirements={"v1.1.0": CASTLE})
        self.publish(api)
        self.assertEqual(api.calls, [
            "versions 22", f"start {self.archive.name}", "complete 3", f"finalise {UPLOAD}", "create 22",
            "versions 22", "changelogs 11", "changelog 11 1.2.0", "require v1.2.0"])
        self.assertEqual(api.parts, [b"0123", b"4567", b"89"])
        self.assertEqual(self.waits, [5])
        self.assertEqual(api.request, {
            "upload_id": UPLOAD, "name": "Dracula's Castle - Transylvania Start", "description": "An add-on.",
            "version": "1.2.0", "file_category": "main", "archive_existing_file": True, "update_mod_version": True,
            "allow_mod_manager_download": True})
        self.assertEqual(api.changelog, "familiars\nguards")
        self.assertEqual(api.declared["v1.2.0"], CASTLE)
        self.assertEqual(self.warnings(), [])

    def test_a_quarantine_is_a_warning(self):
        api = FakeApi([listed("1.1.0", "2")], requirements={"v1.1.0": CASTLE})
        api.scan = "quarantined"
        self.publish(api)
        self.assertEqual(len(self.warnings()), 1)
        self.assertIn("quarantine", self.warnings()[0])

    def test_requirements_already_declared_are_left_as_they_are(self):
        own = [{"ranges": [{"min_version_id": "71", "max_version_id": None}]}]
        api = FakeApi([listed("1.1.0", "2"), listed("1.2.0", "3")],
                      requirements={"v1.1.0": CASTLE, "v1.2.0": own})
        self.publish(api)
        self.assertNotIn("require v1.2.0", api.calls)
        self.assertEqual(api.declared["v1.2.0"], own)

    def test_a_version_without_any_requirement_to_inherit_is_a_warning(self):
        self.publish(FakeApi([listed("1.1.0", "2")]))
        self.assertIn("requires Dracula's Castle", self.warnings()[0])

    def test_a_first_version_inherits_nothing_from_an_entry_without_version(self):
        api = FakeApi([{"id": "stray", "position": "1"}], requirements={"stray": CASTLE})
        self.publish(api)
        self.assertNotIn("require v1.2.0", api.calls)

    def test_a_refused_requirement_never_costs_the_changelog(self):
        for method in ("requirements", "set_requirements"):
            with self.subTest(method):
                self.reports.clear()
                api = FakeApi([listed("1.1.0", "2")], requirements={"v1.1.0": CASTLE})

                def refuse(*_):
                    raise NexusApiError(403, "forbidden")
                setattr(api, method, refuse)
                self.publish(api)
                self.assertEqual(api.changelog, "familiars\nguards")
                self.assertIn("HTTP 403", self.warnings()[0])

    def test_refuses_to_send_a_version_below_the_one_the_file_carries(self):
        api = FakeApi([listed("1.0.0", "1"), listed("1.3.0", "2"), listed("1.3.0-beta.1", "3")])
        with self.assertRaisesRegex(ValueError, "1.3.0.*no downgrade"):
            self.publish(api)
        self.assertEqual(api.calls, ["versions 22"])

    def test_refuses_a_pre_release_before_any_call(self):
        api = FakeApi([listed("1.0.0", "1")])
        with self.assertRaisesRegex(ValueError, "pre-release"):
            self.publish(api, "1.2.0-beta.1")
        self.assertEqual(api.calls, [])

    def test_a_version_already_on_the_file_is_never_sent_again(self):
        api = FakeApi([listed("1.1.0", "2"), listed("1.2.0", "3")], requirements={"v1.2.0": CASTLE},
                      changelogs=[{"version": "1.2.0", "entries": ["familiars"]}])
        self.publish(api)
        self.assertEqual(api.calls, ["versions 22", "changelogs 11"])
        self.assertIn("already", self.reports[0])

    def test_a_rerun_adds_the_missing_changelog_since_the_previous_version(self):
        api = FakeApi([listed("1.0.0", "1"), listed("1.2.0", "2")])
        self.publish(api)
        self.assertEqual(api.changelog, "familiars\nguards\norgan")

    def test_refuses_a_created_version_that_does_not_carry_the_archive(self):
        api = FakeApi([])
        api.create_version = lambda file_id, request: api.listed.append(listed(request["version"], "1"))
        with self.assertRaisesRegex(ValueError, "size"):
            self.publish(api)

    def test_gives_up_when_the_upload_never_becomes_available(self):
        api = FakeApi([], states=())
        with self.assertRaisesRegex(ValueError, "never became available"):
            self.publish(api)
        self.assertNotIn("create 22", api.calls)

    def test_refuses_a_session_whose_parts_do_not_cover_the_archive(self):
        api = FakeApi([])
        start = api.start_upload
        api.start_upload = lambda name, size: {**start(name, size), "part_presigned_urls": []}
        with self.assertRaisesRegex(ValueError, "0 part"):
            self.publish(api)


class FakeResponse:
    def __init__(self, body=b"{}", headers=None):
        self.body, self.headers = body, Message()
        for key, value in (headers or {}).items():
            self.headers[key] = value

    def __enter__(self):
        return self

    def __exit__(self, *_):
        return False

    def read(self):
        return self.body


class FakeOpener:
    def __init__(self, *responses):
        self.responses, self.requests = list(responses), []

    def open(self, request, timeout):
        self.requests.append(request)
        response = self.responses.pop(0)
        if isinstance(response, Exception):
            raise response
        return response


class TransportTests(unittest.TestCase):
    def test_the_api_key_goes_to_the_api_only(self):
        api_opener = FakeOpener(FakeResponse(b'{"data": {"versions": []}}'))
        storage_opener = FakeOpener(FakeResponse(headers={"ETag": '"abc"'}),
                                    FakeResponse(b"<CompleteMultipartUploadResult/>"))
        api = NexusApi(Session(SECRET, api_opener), Storage(storage_opener))
        self.assertEqual(api.versions("22"), [])
        self.assertEqual(api.put_part(f"{STORAGE}/1", b"data"), "abc")
        api.complete_upload(f"{STORAGE}/complete", ["abc"])
        request = api_opener.requests[0]
        self.assertEqual(request.full_url, "https://api.nexusmods.com/v3/mod-files/22/versions")
        self.assertEqual(request.get_header("Apikey"), SECRET)
        for sent in storage_opener.requests:
            self.assertNotIn(SECRET, str(sent.header_items()))
        self.assertNotIn(SECRET, repr(api._session))

    def test_requirements_are_sent_back_in_the_shape_the_api_takes(self):
        answer = {"dependency_definitions": [{"id": "1", "ranges": [
            {"id": "2", "target_mod_file": {}, "min_version": {"id": "70"}, "max_version": {"id": "71"}},
            {"id": "3", "target_mod_file": {}, "min_version": {"id": "72"}, "max_version": None}]}]}
        for body in (answer, {"data": answer}):
            with self.subTest(enveloped="data" in body):
                # 204: the update answers without a body.
                opener = FakeOpener(FakeResponse(json.dumps(body).encode()), FakeResponse(b""))
                api = NexusApi(Session(SECRET, opener), Storage(FakeOpener()))
                requirements = api.requirements("9")
                api.set_requirements("10", requirements)
                sent = opener.requests[1]
                self.assertEqual((sent.get_method(), sent.full_url),
                                 ("PUT", "https://api.nexusmods.com/v3/mod-file-versions/10/dependencies/ranges"))
                self.assertEqual(json.loads(sent.data), {"dependency_definitions": [{"ranges": [
                    {"min_version_id": "70", "max_version_id": "71"},
                    {"min_version_id": "72", "max_version_id": None}]}]})

    def test_refuses_unreadable_requirements_and_a_version_identifier_that_leaves_its_path(self):
        for body in (b"{}", b'{"dependency_definitions": [{"ranges": [{}]}]}'):
            api = NexusApi(Session(SECRET, FakeOpener(FakeResponse(body))), Storage(FakeOpener()))
            with self.assertRaises(ValueError):
                api.requirements("9")
        opener = FakeOpener()
        with self.assertRaises(ValueError):
            NexusApi(Session(SECRET, opener), Storage(FakeOpener())).requirements("9/../10")
        self.assertEqual(opener.requests, [])

    def test_refuses_a_storage_address_that_is_not_https_and_a_failed_assembly(self):
        storage = Storage(FakeOpener(FakeResponse(b"<Error><Code>InvalidPart</Code></Error>")))
        with self.assertRaises(ValueError):
            storage.put_part("http://storage.example.test/part", b"data")
        with self.assertRaises(ValueError):
            storage.complete(f"{STORAGE}/complete", completion_document(["a"]))

    def test_a_refusal_carries_its_problem_detail(self):
        body = io.BytesIO(b'{"title": "Unprocessable", "detail": "invalid",'
                          b' "errors": [{"pointer": "/version", "detail": "taken"}]}')
        refusal = urllib.error.HTTPError("https://api", 422, "Unprocessable", Message(), body)
        with self.assertRaises(NexusApiError) as raised:
            Session(SECRET, FakeOpener(refusal)).call("GET", "/mod-files/1/versions")
        self.assertEqual(raised.exception.status, 422)
        self.assertIn("/version: taken", str(raised.exception))

    def test_the_completion_document_numbers_the_parts_in_order(self):
        self.assertEqual(completion_document(["a", "b&"]),
                         "<CompleteMultipartUpload><Part><PartNumber>1</PartNumber><ETag>a</ETag></Part>"
                         "<Part><PartNumber>2</PartNumber><ETag>b&amp;</ETag></Part></CompleteMultipartUpload>")


class PublishCommandTests(CheckoutTestCase):
    """What the command refuses offline, on a checkout whose page is online."""

    def setUp(self):
        super().setUp()
        self.declare(page=PAGE, modId="11", file_id="22")
        write(self.root, ".github/CHANGELOG.md", CHANGELOG.replace("- Unreleased", "- 2026-12-20"))

    def declare(self, page, modId, file_id):
        entry = {**DECLARATION["files"]["main"], "fileId": file_id}
        write(self.root, "release/nexus.json", json.dumps({"page": page, "modId": modId, "files": {"main": entry}}))

    def run_publish(self, archive="DraculasCastleTransylvaniaStart-1.0.0.zip", environ=None, connect=None):
        write(self.root, f"work/{archive}", "zip")
        stdout, stderr, connected = io.StringIO(), io.StringIO(), []
        code = main(["publish", "--version", "1.0.0", "--file", "main", "--archive", str(self.root / "work" / archive)],
                    stdout, stderr, self.root, {"NEXUS_API_KEY": SECRET} if environ is None else environ,
                    connect or (lambda key: connected.append(key) or Session(key)))
        self.assertNotIn(SECRET, stdout.getvalue() + stderr.getvalue())
        return code, stdout.getvalue(), stderr.getvalue(), connected

    def assert_refused(self, expected, **options):
        code, _, err, connected = self.run_publish(**options)
        self.assertEqual((code, connected), (1, []))
        self.assertIn(expected, err)

    def test_a_version_already_online_ends_well(self):
        api = FakeApi([listed("1.0.0", "1")], changelogs=[{"version": "1.0.0"}], requirements={"v1.0.0": CASTLE})
        code, out, err, _ = self.run_publish(connect=lambda key: api)
        self.assertEqual((code, err), (0, ""))
        self.assertIn("nothing to send", out)

    def test_refuses_while_the_page_or_the_file_does_not_exist(self):
        self.declare(page=None, modId=None, file_id=None)
        self.assert_refused("modId")
        self.declare(page=PAGE, modId="11", file_id=None)
        self.assert_refused("fileId")

    def test_refuses_an_unreleased_version(self):
        write(self.root, ".github/CHANGELOG.md", CHANGELOG)
        self.assert_refused("Unreleased")

    def test_refuses_another_archive_than_the_one_of_the_release(self):
        self.assert_refused("DraculasCastleTransylvaniaStart-1.0.0.zip",
                            archive="DraculasCastleTransylvaniaStart-0.9.0.zip")

    def test_refuses_to_start_without_its_key(self):
        code, _, err, _ = self.run_publish(environ={})
        self.assertEqual(code, 1)
        self.assertIn("NEXUS_API_KEY", err)


if __name__ == "__main__":
    unittest.main()
