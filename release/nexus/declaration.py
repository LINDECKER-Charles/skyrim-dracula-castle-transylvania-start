"""The Nexus Mods file that releases are added to, declared in `release/nexus.json`.

Until the mod page is created, `page`, `modId` and every `fileId` are `null`: everything else is checked, nothing is
published. `modId` and `fileId` are the numeric identifiers the *Advanced* tab of the file shows, not the number in the
page address. The templates only know `{version}`. `description` names, relative to the repository, the text of the
file's manual upload, so that both never drift apart."""

import json
import re
from dataclasses import dataclass
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DECLARATION = ROOT / "release/nexus.json"
# Nexus game domain of Skyrim Special Edition, the only game the add-on targets.
GAME_DOMAIN = "skyrimspecialedition"
FIELDS = frozenset({"page", "modId", "files"})
FILE_FIELDS = frozenset({"fileId", "displayName", "archiveName", "description"})
FILE_KEY = re.compile(r"[a-z][a-z0-9-]*")
NEXUS_ID = re.compile(r"[1-9][0-9]{0,19}")
PAGE = re.compile(rf"https://www\.nexusmods\.com/{GAME_DOMAIN}/mods/[1-9][0-9]*")
ARCHIVE_NAME = re.compile(r"[A-Za-z0-9][A-Za-z0-9._+-]*\.zip")
# Nexus limits of the upload form: beyond them, the file would be refused. The name holds letters, digits, spaces and
# _ ' ( ) . - only.
MAX_DESCRIPTION_LENGTH = 255
MAX_DISPLAY_NAME_LENGTH = 50
DISPLAY_NAME = re.compile(r"[A-Za-z0-9 _'().-]+")
# A version of the usual shape, to try the templates as soon as they are read.
SAMPLE_VERSION = "1.0.0"


@dataclass(frozen=True)
class NexusDeclaration:
    key: str
    page: str | None
    mod_id: str | None
    file_id: str | None
    display_name: str
    archive_name: str
    description: str

    def display_name_of(self, version):
        name = bounded(self.display_name.format(version=version), MAX_DISPLAY_NAME_LENGTH, "The file name")
        if not DISPLAY_NAME.fullmatch(name):
            raise ValueError(f"Nexus file name refused: {name} (letters, digits, spaces and _ ' ( ) . - only).")
        return name

    def archive_name_of(self, version):
        name = self.archive_name.format(version=version)
        if not ARCHIVE_NAME.fullmatch(name):
            raise ValueError(f"Archive name refused: {name}")
        return name


def bounded(text, limit, label):
    if not text.strip() or len(text) > limit:
        raise ValueError(f"{label} must hold 1 to {limit} characters.")
    return text


def read_declarations(path=DECLARATION, root=ROOT):
    """Every declared file, by key, once all of them are valid: a broken one fails whichever is asked."""
    try:
        data = json.loads(Path(path).read_text(encoding="utf-8"))
    except json.JSONDecodeError as error:
        raise ValueError(f"{path} is not valid JSON: {error}") from None
    if not isinstance(data, dict) or set(data) != FIELDS:
        raise ValueError(f"The Nexus declaration holds exactly: {', '.join(sorted(FIELDS))}.")
    files, page, mod_id = data["files"], data["page"], data["modId"]
    named = isinstance(page, str) and isinstance(mod_id, str)
    if not (named or (page is None and mod_id is None)) or not isinstance(files, dict):
        raise ValueError("The Nexus declaration holds a page and a modId (both null until the page exists), and its "
                         "files.")
    if not files or not all(FILE_KEY.fullmatch(key) for key in files):
        raise ValueError("The Nexus declaration holds at least one file, under lowercase keys.")
    declarations = {key: file_declaration(page, mod_id, key, entry, Path(root)) for key, entry in files.items()}
    distinct(declarations)
    return declarations


def declared(declarations, file):
    if file not in declarations:
        raise ValueError(f"Unknown Nexus file: {file} (declared: {', '.join(sorted(declarations))}).")
    return declarations[file]


def file_declaration(page, mod_id, key, entry, root):
    if not isinstance(entry, dict) or set(entry) != FILE_FIELDS:
        raise ValueError(f"The Nexus file '{key}' holds exactly: {', '.join(sorted(FILE_FIELDS))}.")
    if (entry["fileId"] is not None and not isinstance(entry["fileId"], str)) \
            or not all(isinstance(entry[field], str) for field in FILE_FIELDS - {"fileId"}):
        raise ValueError(f"The Nexus file '{key}' only holds strings (fileId: null before its first upload).")
    text = bounded(description_file(root, entry["description"]).read_text(encoding="utf-8").strip(),
                   MAX_DESCRIPTION_LENGTH, "The file description")
    return validated(NexusDeclaration(key, page, mod_id, entry["fileId"], entry["displayName"],
                                      entry["archiveName"], text))


def description_file(root, relative):
    """A file of the repository, never one outside it."""
    base = root.resolve()
    path = (base / relative).resolve()
    if Path(relative).is_absolute() or not path.is_relative_to(base) or not path.is_file():
        raise ValueError(f"File description not found in the repository: {relative}")
    return path


def validated(declaration):
    if declaration.page is None:
        if declaration.file_id is not None:
            raise ValueError("A Nexus file has no fileId while the mod page does not exist.")
    elif not PAGE.fullmatch(declaration.page):
        raise ValueError(f"The mod page must be an address of www.nexusmods.com/{GAME_DOMAIN}/mods/.")
    if (declaration.mod_id is not None and not NEXUS_ID.fullmatch(declaration.mod_id)) \
            or (declaration.file_id is not None and not NEXUS_ID.fullmatch(declaration.file_id)):
        raise ValueError("modId and fileId are the numeric identifiers of the Advanced tab of the file.")
    try:
        declaration.display_name_of(SAMPLE_VERSION)
        declaration.archive_name_of(SAMPLE_VERSION)
    except (KeyError, IndexError, ValueError) as error:
        raise ValueError(f"Nexus declaration template refused: {error}") from None
    return declaration


def distinct(declarations):
    """Two files never share a Nexus file nor an archive: one would overwrite the other's versions."""
    file_ids = [d.file_id for d in declarations.values() if d.file_id is not None]
    archives = [d.archive_name for d in declarations.values()]
    if len(set(file_ids)) != len(file_ids) or len(set(archives)) != len(archives):
        raise ValueError("Two Nexus files declare the same fileId or the same archive name.")
