# Contributing

Issues and pull requests are welcome. Report a bug with the
[issue template](https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/issues/new/choose). Every
change of the plugin, its reason and its in-game check are in [`docs/DESIGN.md`](../docs/DESIGN.md).

## Ground rules

- **No asset, plugin or script of the original mod, ever.** The author allows patches that require
  `DraculasCastle.esp`, not its redistribution. Do not commit, attach or paste a file of the mod or of the game; the
  generator works on copies in the git-ignored `work/`.
- No `LAND`, `NAVM` or `NAVI` record, no edited `HO20_*` script, no SKSE.
- No change outside the fields declared by an `IChange`, no ITM (`verify` checks both).
- Unit tests use synthetic plugins: CI needs no game data.
- **Security issues are reported privately**: see [SECURITY.md](../SECURITY.md).

## Pipeline

```
dotnet build TransylvaniaStart.slnx   # warnings are errors
dotnet test --solution TransylvaniaStart.slnx
dotnet run --project src/TransylvaniaStart -- <verb> [options]
```

| Verb | Effect |
|---|---|
| `env` | Detect MO2, the profile, the game, Dracula's Castle and the Papyrus toolchain. Read-only. |
| `stage` | Copy `DraculasCastle.esp` and extract the vanilla Papyrus sources into `work/`. |
| `build` | Generate the plugin, compile `src/Papyrus`, write `dist/`, then verify. |
| `verify` | Check the generated plugin and scripts. Writes nothing. |
| `deploy` | Verify, then copy the mod folder into the MO2 mods folder. Never enables it. |
| `package` | Archive the committed `dist/` into `artifacts/`, with `SHA256SUMS.txt`. No MO2 and no game: this is the CI path. |
| `version` | Print `PatchVersion.Current` alone (used by CI). |

Tests need the .NET SDK of `global.json` only. The other verbs, except `package` and `version`, need Windows, Skyrim
Special Edition and a Mod Organizer 2 instance with Dracula's Castle (`--mo2-ini` and `--profile` override the
detection), and `build` needs the Creation Kit's Papyrus compiler.

## Adding a change

1. Create an `IChange` in `src/TransylvaniaStart/Changes/` and register it in `ChangeCatalog`. Declare in `Expected`
   every field it changes. New records take the next free FormID of `NewForms`; a published FormID never moves, because
   saves refer to it.
2. Describe it in `docs/DESIGN.md`, and add a test when it holds logic.
3. Run `build`, commit `dist/` as `build(dist)`, and add a line to `.github/CHANGELOG.md`.

## Commits and branches

[Conventional Commits](https://www.conventionalcommits.org/): `type(scope): description`, one coherent change per
commit. The history is written in French, in the infinitive, lower case, without final period, 72 characters at most.
| Path | Scope |
|---|---|
| `src/TransylvaniaStart/Changes/`, `Geometry/` | `(chateau)` |
| `src/Papyrus/` | `(scripts)` |
| `src/TransylvaniaStart/Patching/`, `Papyrus/` | `(patch)` |
| `src/TransylvaniaStart/Verification/` | `(verify)` |
| `src/TransylvaniaStart/Mo2/`, `Game/`, `Setup/`, `Cli/` and the project root | `(env)` |
| `src/TransylvaniaStart/Deployment/`, `Packaging/`, `release/` | `(release)` |
| `tests/` | scope of the code tested |
| `dist/` | `build(dist)` |
| `README.md`, `README.fr.md` | `docs(readme)` |
| `tools/visuals/`, `docs/images/` | `(images)` |
| `tools/video/` | `(video)` |
| `docs/nexus/` | `docs(nexus)` |
| `docs/`, `SECURITY.md`, `.github/*.md`, issue templates | `docs`, no scope |
| `.github/workflows/`, `.github/dependabot.yml` | `ci`, no scope |
| build files at the root, `.gitignore`, `.gitattributes` | `build` / `chore`, no scope |

Branches: `type/short-kebab-description`, created from `main`, one subject per branch, merged by pull request.
Dependabot's English subjects are an accepted exception.

## Releases

The version has a single source: `PatchVersion.Current` in `src/TransylvaniaStart/Packaging/PatchVersion.cs`.

1. Locally: change the version, run `build`, and commit `dist/`.
2. In `.github/CHANGELOG.md`, add the section `## [X.Y.Z] - YYYY-MM-DD`, or `- Unreleased` while it is not ready: only a
   dated section is released.
3. Merge to `main`. CI builds, tests and packages, then creates the GitHub release `v<version>` with the archive, its
   checksums and the notes. If the tag already exists, CI fails when `dist/` no longer has the content of the release.

4. Once the release exists, the `nexus` job calls `.github/workflows/nexus.yml` (environment `nexus-mods`, secret
   `NEXUS_API_KEY`), which downloads the archive of the release, checks its SHA-256 and adds it to the file declared in
   `release/nexus.json`, with the changes of the version. A version already on Nexus is never sent twice, a lower one is
   refused and a pre-release is never sent. A version that did not make it is retried by the next push to `main`, or by
   hand: `gh workflow run nexus.yml --ref main -f version=<version>`. The repository variable `NEXUS_PUBLISH` turns this
   off when it is not `true`.

The text, the images and the requirements of the page stay manual: see [`docs/nexus/`](../docs/nexus/). Its texts are
checked offline by `python -m release.nexus check --version <version>`, on every pull request too.
