# Security policy

## Reporting a vulnerability

Report it privately through GitHub:
**[Report a vulnerability](https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/security/advisories/new)**
(Security tab of the repository). Do not open a public issue, pull request or Nexus Mods post.

Include the version of the patch, what happened and how to reproduce it. **Never attach `DraculasCastle.esp` or other
mod or game files**: they belong to their authors. Describe them instead (file name, size, SHA-256).

You will get an answer within 7 days. Please keep the issue private until a fixed version is published, or for 90
days after that answer, whichever comes first. You will be credited in the advisory unless you prefer otherwise.

## Scope

The patch runs no binary: it is a plugin (`.esp`) and Papyrus scripts, executed by the game's own script engine. Its
script sources ship in the archive.

In scope:

- The shipped scripts (`src/Papyrus/`) and plugin: for instance a script that does something other than what
  `docs/DESIGN.md` documents, or a plugin that changes records outside the fields its changes declare.
- The patcher (`src/TransylvaniaStart/`): for instance a file written or deleted outside the repository (only
  `deploy`, in its own MO2 mod folder, may write there), or a crash, hang or runaway allocation on a crafted plugin.
- The archive and the pipeline that builds it (`.github/workflows/`): anything that could ship a tampered
  file.

Out of scope: Skyrim, Dracula's Castle and other mods (report to their authors), and
bugs that are not security issues (use the
[issue template](https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/issues/new/choose)).

## Supported versions

Only the [latest release](https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases/latest) gets fixes.
There are no backports.

## Verify a release

Each release comes with `SHA256SUMS.txt`. Download the archive and `SHA256SUMS.txt` into one folder, then:

```sh
sha256sum -c SHA256SUMS.txt
```

## How the repository protects itself

- **Dependencies**: Dependabot weekly updates for NuGet packages and GitHub Actions (`.github/dependabot.yml`).
- **Code**: CodeQL analyses the C# code and the workflows, weekly and on changes.
- **Pipeline**: workflows run with a read-only token; only the `release` job holds a write token, and it runs no code
  of the repository (no checkout, only the archive the build job produced). Actions are pinned by commit.
- **Secrets**: none. Neither the tool nor the pipeline needs one.
- **Reproducible archive**: the archive is built from the committed `dist/` with sorted entries and fixed timestamps,
  so the same files give the same archive.
