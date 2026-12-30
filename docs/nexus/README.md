# Page Nexus Mods

En ligne : mod [`205248`](https://www.nexusmods.com/skyrimspecialedition/mods/205248). Les textes à coller sont en anglais, dans
les fichiers de ce dossier. La CI envoie le fichier et son changelog (« Versions suivantes ») ; description, images et prérequis
se mettent à jour à la main.

## Champs

| Champ | Valeur |
|---|---|
| Nom | `Dracula's Castle - Transylvania Start` |
| Version | celle de la release GitHub |
| Catégorie | Patches |
| Résumé (350 caractères au plus) | [`summary.txt`](summary.txt) |
| Description (mode BBCode) | [`description.bbcode`](description.bbcode) |
| Fichier principal | `DraculasCastleTransylvaniaStart-<version>.zip` de la release GitHub |
| Description du fichier (255 caractères au plus) | [`file-description.txt`](file-description.txt) |
| Prérequis | Dracula's Castle, mod `53976`, version `2b` |
| Prérequis facultatif | Dracula's Castle Fix, mod `204680` : corrige des bugs du mod d'origine que cette extension ne touche pas |
| Non déclaré | SkyUI, mod `12604` : facultatif, seulement pour la page d'options (MCM). La description le nomme |
| Mode des prérequis | *Mod requirements (legacy)*, une note par mod : le mode *File-to-file* rend tout prérequis obligatoire |
| Contenu adulte | non |
| Langue | English |
| Tags | Locations - Dungeons, Quests |

## Images et film

Ordre et légendes de la galerie : [`screenshots.md`](screenshots.md). La description charge ses images depuis
`raw.githubusercontent.com`, branche `main` : une image modifiée n'y paraît qu'après la fusion.

Le film de présentation (50 s) se calcule avec [`tools/video/`](../../tools/video/README.md). Nexus ne l'accepte que par un
lien YouTube, dans l'onglet *Videos*. Sa musique est celle du jeu : YouTube peut y poser une réclamation. Le dossier du film
explique comment en mettre une autre.

## Permissions

L'auteur de Dracula's Castle écrit : « Feel free to make patches that require this file. For any other use of this mod,
PM me First. You MAY NOT port this to any other platform or console without permission ».

| Réglage | Valeur |
|---|---|
| Republier ailleurs | non |
| Modifier | oui, avec crédit |
| Convertir vers un autre jeu ou une console | non |
| Réutiliser les fichiers | oui, avec crédit (GPL-3.0-or-later) |
| Points de donation | désactivés |
| Contenu tiers | oui, avec permission : la phrase ci-dessus |

Crédits à saisir :

```
ayrasci (and thedarkone1047): Dracula's Castle (nexusmods.com/skyrimspecialedition/mods/53976), the mod this add-on requires. "Feel free to make patches that require this file."
Bullseye55: the idea, and the burned books of the recipe.
```

## Contrôles hors ligne

```
python -m release.nexus check --version 1.3.0     # déclaration, descriptions, changelog, texte de la page
python -m release.nexus preview --version 1.3.0   # aperçu HTML autonome (work/nexus-preview/index.html)
```

## Configuration GitHub

Le workflow `Nexus Mods` (`.github/workflows/nexus.yml`) ne part que de `main` et seulement si :

- l'environnement `nexus-mods` existe, ouvert à la seule branche `main`, sans relecteur requis. Le restreindre **avant** de
  poser `NEXUS_PUBLISH` : sinon GitHub le crée sans restriction au premier run ;
- il porte le secret `NEXUS_API_KEY`, la clé d'API personnelle du compte Nexus, tirée du coffre du mainteneur et jamais
  écrite dans une commande ;
- la **variable de dépôt** (pas d'environnement) `NEXUS_PUBLISH` vaut `true` : toute autre valeur coupe l'envoi sans
  toucher au code.

## Versions suivantes

1. Relever `PatchVersion.Current`, lancer `build`, commiter `dist/`, dater la section de la version dans
   `.github/CHANGELOG.md`, fusionner sur `main`.
2. La CI publie la release GitHub `v<version>`, puis `nexus.yml` en télécharge l'archive, contrôle son SHA-256 et l'envoie
   sur Nexus. La version précédente est archivée, la version du mod mise à jour, les lignes du changelog ajoutées et les
   prérequis de fichier reportés depuis la version précédente. Ceux de la page (mode *legacy*) ne changent pas.
3. Relire les avertissements du run : quarantaine antivirus, ou prérequis à vérifier à la main.

Une version déjà sur Nexus ne repart jamais et une version plus basse est refusée. Après un échec, le prochain push sur
`main` réessaie ; sinon : `gh workflow run nexus.yml --ref main -f version=<version>`.

## Avant de publier

1. Dérouler en jeu les neuf contrôles de [`docs/DESIGN.md`](../DESIGN.md#in-game-checks).
2. Relire l'aperçu : images, liens, prérequis.
