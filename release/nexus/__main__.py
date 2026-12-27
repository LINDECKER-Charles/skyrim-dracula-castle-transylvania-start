"""Offline checks and local preview of the Nexus Mods page, and publication of a released archive.

`check` reads the declaration (`release/nexus.json`), the text of the page (`docs/nexus/`) and the changes of a version,
without any network access: CI runs it on every build, so a page or a version that Nexus would refuse fails on its
pull request. A version whose changelog section is still `Unreleased` is reported as a warning (exit code 0, or 1 with
`--strict`), since nothing is released yet. `preview` writes a standalone HTML page of the page text, to read it before
pasting it into Nexus. `publish` sends the archive of a release to a declared file, once per version
(`publisher.publish`): the workflow `nexus.yml` runs it. Its API key only comes from the environment variable
`NEXUS_API_KEY`, never from an argument, and is never printed."""

import argparse
import os
import sys
from pathlib import Path

from .api import NexusApi
from .changelog import changes_of, read_changelog
from .declaration import ROOT, declared, read_declarations
from .page import DEFAULT_PREVIEW, check_page, render_preview
from .publisher import NexusPlan, publish
from .transport import Session, Storage
from .versions import release_version

API_KEY = "NEXUS_API_KEY"
VERSION_HELP = "mod version (PatchVersion.Current)"


def parse_arguments(argv):
    parser = argparse.ArgumentParser(prog="python -m release.nexus",
                                     description="Checks, preview and publication on Nexus Mods.")
    commands = parser.add_subparsers(dest="command", required=True)
    check = commands.add_parser("check", help="check the Nexus page, its file declaration and the version's changes")
    check.add_argument("--version", required=True, help=VERSION_HELP)
    check.add_argument("--file", help="file of release/nexus.json (default: all)")
    check.add_argument("--strict", action="store_true", help="fail on warnings too (a version still Unreleased)")
    preview = commands.add_parser("preview", help="write an offline HTML preview of the Nexus page text")
    preview.add_argument("--version", required=True, help=VERSION_HELP)
    preview.add_argument("--out", type=Path, default=DEFAULT_PREVIEW, help=f"output file (default: {DEFAULT_PREVIEW})")
    send = commands.add_parser("publish", help=f"send the archive of a release to Nexus Mods (key: {API_KEY})")
    send.add_argument("--version", required=True, help=VERSION_HELP)
    send.add_argument("--file", required=True, help="file of release/nexus.json")
    send.add_argument("--archive", type=Path, required=True, help="archive downloaded from the GitHub release")
    return parser.parse_args(argv)


def warn(message, stream):
    # GitHub Actions turns this prefix into an annotation of the run.
    prefix = "::warning::" if os.environ.get("GITHUB_ACTIONS") == "true" else "warning: "
    print(f"{prefix}{message}", file=stream)


def check(options, root, stdout, stderr):
    """Prints one line per declared file; returns the warnings found."""
    version = release_version(options.version)
    declarations = read_declarations(root / "release/nexus.json", root)
    files = [declared(declarations, options.file)] if options.file is not None else list(declarations.values())
    changes, unreleased = read_changelog(root / ".github/CHANGELOG.md")
    lines = changes_of(changes, version)
    check_page(root)
    warnings = []
    if version in unreleased:
        warnings.append(f"CHANGELOG.md section [{version}] is Unreleased: nothing is released yet.")
    for declaration in files:
        print(f"Nexus Mods file {declaration.key}: '{declaration.display_name_of(version)}' "
              f"({declaration.archive_name_of(version)}), {len(lines)} change(s), "
              f"page {declaration.page or 'not created yet'}.", file=stdout)
    for message in warnings:
        warn(message, stderr)
    return warnings


def connect_to_nexus(key):
    return NexusApi(Session(key), Storage())


def send(options, root, stdout, environ, connect):
    """Everything that can be refused offline is, before the first call to Nexus Mods."""
    version = release_version(options.version)
    declaration = declared(read_declarations(root / "release/nexus.json", root), options.file)
    changes, unreleased = read_changelog(root / ".github/CHANGELOG.md")
    changes_of(changes, version)
    if version in unreleased:
        raise ValueError(f"CHANGELOG.md section [{version}] is Unreleased: nothing to publish.")
    if declaration.mod_id is None or declaration.file_id is None:
        raise ValueError(f"release/nexus.json has no modId or fileId for '{declaration.key}': create the page and "
                         "upload its first version by hand.")
    archive = verified_archive(options.archive, declaration.archive_name_of(version))
    api = connect(environ.get(API_KEY))
    publish(api, NexusPlan(declaration, version, archive, changes), lambda line: print(line, file=stdout, flush=True))


def verified_archive(path, expected):
    if path.name != expected or not path.is_file() or path.stat().st_size == 0:
        raise ValueError(f"Expected the archive {expected}, got {path}.")
    return path


def main(argv=None, stdout=None, stderr=None, root=ROOT, environ=os.environ, connect=connect_to_nexus):
    options = parse_arguments(argv)
    stdout, stderr = stdout or sys.stdout, stderr or sys.stderr
    try:
        if options.command == "preview":
            print(f"Nexus Mods page preview: {render_preview(release_version(options.version), options.out, root)}",
                  file=stdout)
            return 0
        if options.command == "publish":
            send(options, root, stdout, environ, connect)
            return 0
        warnings = check(options, root, stdout, stderr)
    except (OSError, ValueError, TypeError, KeyError) as error:
        print(f"Nexus Mods {options.command} refused: {error}", file=stderr)
        return 1
    if warnings and options.strict:
        print("Nexus Mods check refused: warnings are errors with --strict.", file=stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
