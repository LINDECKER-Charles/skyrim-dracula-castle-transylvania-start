"""Adds the archive of a release to the declared Nexus file, once per version.

A version the file already carries is never sent again: a rerun, a later push or a version uploaded by hand leaves its
archive as it is. The changelog is only added to a version that has none yet, as the API only appends. The version sent
archives the previous one and becomes the version of the mod; installation through mod managers follows the choice of
the latest version uploaded.

Two things are reported without failing, since the version is already online by then: a quarantine by the antivirus
scan, which only the support of Nexus lifts, and the requirements. Nexus attaches those to a version, not to the file:
the ones of the previous version are carried over to a version that has none, or a warning asks to set them by hand."""

import time
from collections.abc import Mapping
from dataclasses import dataclass
from decimal import Decimal, InvalidOperation
from pathlib import Path

from .changelog import changelog_since
from .declaration import NexusDeclaration
from .upload import upload_archive
from .versions import version_key

MAIN_CATEGORY = "main"
SCAN_REPORTS = {
    "cleared": "Nexus Mods antivirus scan: version {version} cleared.",
    "pending": "::notice::Nexus Mods antivirus scan in progress for version {version}.",
    "unverified": "::notice::Version {version} awaits the Nexus Mods antivirus scan.",
    "quarantined": "::warning::Nexus Mods put version {version} in quarantine: it cannot be downloaded until its "
                   "support lifts it.",
}
CHECK_REQUIREMENTS = "Check by hand on Nexus Mods that version {version} requires Dracula's Castle."
UNKNOWN_SCAN = "::notice::Unknown state of the antivirus scan of version {version}."


@dataclass(frozen=True)
class NexusPlan:
    declaration: NexusDeclaration
    version: str
    archive: Path
    changes: Mapping[str, tuple[str, ...]]


def publish(api, plan, report, wait=time.sleep):
    declaration, version = plan.declaration, plan.version
    if version_key(version) is None:
        raise ValueError(f"Version {version} is a pre-release: it would replace the main version of Nexus Mods, so it "
                         "is not published there.")
    versions = api.versions(declaration.file_id)
    published = find_version(versions, version)
    if published is None:
        refuse_downgrade(versions, version)
        upload = upload_archive(api, plan.archive, wait)
        api.create_version(declaration.file_id, version_request(plan, versions, upload))
        report(f"Version {version} added to the Nexus Mods file {declaration.file_id} ({declaration.page}).")
        published = confirmed_version(api, plan)
    else:
        report(f"::notice::Version {version} is already on Nexus Mods: nothing to send.")
    previous = previous_version(versions, version)
    publish_changelog(api, plan, previous, report)
    try:
        carry_requirements(api, version, published, find_version(versions, previous), report)
    except (OSError, ValueError) as error:
        report(f"::warning::{CHECK_REQUIREMENTS.format(version=version)} ({error})")
    report(SCAN_REPORTS.get(published.get("security_scan_status"), UNKNOWN_SCAN).format(version=version))


def refuse_downgrade(versions, version):
    """A version below one the file already carries would archive it and bring the page back down."""
    current = version_key(version)
    later = [entry["version"] for entry in versions
             if (key := version_key(entry.get("version"))) is not None and key > current]
    if later:
        raise ValueError(f"The Nexus Mods file already carries version {max(later, key=version_key)}, above {version}: "
                         "no downgrade.")


def find_version(versions, version):
    if version is None:
        return None
    return next((entry for entry in versions if entry.get("version") == version), None)


def latest_version(versions):
    """The latest version uploaded, according to its position in the file."""
    def position(entry):
        try:
            return Decimal(str(entry.get("position")))
        except InvalidOperation:
            return Decimal("-Infinity")
    return max(versions, key=position, default=None)


def previous_version(versions, version):
    """The highest X.Y.Z version of the file below the one sent; `None` without it."""
    current = version_key(version)
    earlier = [entry["version"] for entry in versions
               if (key := version_key(entry.get("version"))) is not None and key < current]
    return max(earlier, key=version_key, default=None)


def version_request(plan, versions, upload):
    declaration, version = plan.declaration, plan.version
    request = {"upload_id": upload, "name": declaration.display_name_of(version),
               "description": declaration.description, "version": version, "file_category": MAIN_CATEGORY,
               "archive_existing_file": True, "update_mod_version": True}
    latest = latest_version(versions)
    if latest is not None and isinstance(latest.get("supports_mod_managers"), bool):
        request["allow_mod_manager_download"] = latest["supports_mod_managers"]
    return request


def confirmed_version(api, plan):
    """The created version, read again: it must carry exactly the archive sent."""
    created = find_version(api.versions(plan.declaration.file_id), plan.version)
    if created is None:
        raise ValueError(f"Nexus Mods does not list version {plan.version} once created.")
    if created.get("size_in_bytes") != plan.archive.stat().st_size:
        raise ValueError(f"Version {plan.version} of Nexus Mods does not have the size of the archive sent.")
    return created


def carry_requirements(api, version, published, previous, report):
    own = api.requirements(published.get("id"))
    if own:
        report(f"Version {version} declares {len(own)} requirement(s) on Nexus Mods.")
        return
    inherited = api.requirements(previous.get("id")) if previous is not None else []
    if not inherited:
        report(f"::warning::{CHECK_REQUIREMENTS.format(version=version)}")
        return
    api.set_requirements(published.get("id"), inherited)
    report(f"{len(inherited)} requirement(s) of version {previous['version']} carried over to {version}.")


def publish_changelog(api, plan, previous, report):
    declaration, version = plan.declaration, plan.version
    if any(entry.get("version") == version for entry in api.changelogs(declaration.mod_id)):
        report(f"::notice::The changes of {version} are already on Nexus Mods.")
        return
    changelog = changelog_since(plan.changes, previous, version)
    api.add_changelog(declaration.mod_id, version, changelog)
    report(f"Changes of {version} added to Nexus Mods ({len(changelog.splitlines())} line(s)).")
