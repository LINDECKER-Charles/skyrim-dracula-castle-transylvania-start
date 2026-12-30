# Dracula's Castle - Transylvania Start — brief projet

Extension du mod Skyrim SE **Dracula's Castle** (ayrasci, Nexus SE **53976**, v2b, préfixe `HO20_`) : le château est en
Transylvanie dès le début, et un tome fabriqué à la forge y conduit. Un `DraculasCastleTransylvaniaStart.esp` flaggé ESL
qui exige `DraculasCastle.esp`, plus des scripts Papyrus (`DCT_*`), livrés comme un dossier de mod MO2.

## Règles

- **Permission de l'auteur** : « Feel free to make patches that require this file. » Le plugin exige donc
  `DraculasCastle.esp` et ne redistribue **aucun** asset, plugin ou script du mod d'origine.
- **Lecture seule** hors de ce dépôt (jeu, instance MO2, mod d'origine). Seule écriture autorisée : le dossier
  `Dracula's Castle - Transylvania Start` de `mods/`, jamais activé d'office.
- `work/` (gitignoré) contient les copies locales : plugin d'origine, sources vanilla, scènes des rendus.
- Aucun enregistrement `LAND`, `NAVM` ou `NAVI`, aucun script `HO20_*` modifié, pas de SKSE, pas de dépendance à
  Dracula's Castle Fix. SkyUI reste facultatif : seul `DCT_Menu` l'étend, sur sa propre quête, compilé contre
  `src/Papyrus/Stubs/`, jamais livré.
- Une modification = un `IChange` enregistré dans `ChangeCatalog`, qui déclare les champs qu'il touche, et sa ligne dans
  `docs/DESIGN.md`. `verify` refuse tout le reste, ITM compris.
- `EncounterTable` est en ajout seul : ses FormIDs vivent dans les sauvegardes. Même règle pour `NewForms`.
- Docs et sources publiques en anglais, `README.fr.md` en français.

## Commandes

```
dotnet run --project src/TransylvaniaStart -- env      # environnement détecté
dotnet run --project src/TransylvaniaStart -- stage    # plugin d'origine + sources vanilla dans work/
dotnet run --project src/TransylvaniaStart -- build    # plugin et scripts compilés dans dist/, puis verify
dotnet run --project src/TransylvaniaStart -- verify   # contrôles du plugin généré
dotnet run --project src/TransylvaniaStart -- deploy   # copie dans le dossier mods de MO2 (non activé)
dotnet run --project src/TransylvaniaStart -- package  # archive de publication
dotnet test --solution TransylvaniaStart.slnx
```

## commit

Carte `chemin → scope` (Conventional Commits en français).

| Chemin | Scope |
|---|---|
| `src/TransylvaniaStart/Changes/`, `Geometry/` | `(chateau)` |
| `src/Papyrus/` | `(scripts)` |
| `src/TransylvaniaStart/Patching/`, `Papyrus/` | `(patch)` |
| `src/TransylvaniaStart/Verification/` | `(verify)` |
| `src/TransylvaniaStart/Mo2/`, `Game/`, `Setup/`, `Cli/` et racine du projet | `(env)` |
| `src/TransylvaniaStart/Deployment/`, `Packaging/`, `release/` | `(release)` |
| `tests/` | scope du code testé |
| `dist/` | `build(dist)` |
| `README.md`, `README.fr.md` | `docs(readme)` |
| `tools/visuals/`, `docs/images/` | `(images)` |
| `tools/video/` | `(video)` |
| `docs/nexus/` | `docs(nexus)` |
| `docs/`, `SECURITY.md`, `.github/*.md`, modèles d'issue | `docs`, sans scope |
| `.github/workflows/`, `.github/dependabot.yml` | `ci`, sans scope |
| fichiers de build racine, `CLAUDE.md`, `.gitignore`, `.gitattributes` | `build` / `chore`, sans scope |
