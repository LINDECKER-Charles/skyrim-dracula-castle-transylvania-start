<p align="center"><img src="docs/images/banner.jpg" alt="Dracula's Castle - Transylvania Start : le château de nuit dans les montagnes de Transylvanie" width="100%"></p>

# Dracula's Castle - Transylvania Start

[English](README.md) | **Français**

Une extension de [Dracula's Castle](https://www.nexusmods.com/skyrimspecialedition/mods/53976) d'ayrasci (v2b), pour
Skyrim Special Edition et Anniversary Edition. Le château se dresse en Transylvanie dès le début, au lieu de rester au
large des quais de Solitude jusqu'à la mort du boss final. Le tome qui permet l'aller-retour se récupère sur une
vampire près des quais ou se fabrique à la forge.

Téléchargement : `DraculasCastleTransylvaniaStart-<version>.zip`, dans les
[releases](https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases).

## Ce que fait le mod

- **Deux patrouilles à Solitude** parcourent la rive face aux quais, à l'ancien emplacement du château.
  Chacune se compose d'une vampire et de deux chiens de mort. Le château et ses murs invisibles ont disparu.
- **Tout le château est installé en Transylvanie** : l'original y laisse 12 des 15 portes extérieures sans destination.
  Les ponts, leurs ennemis, Leo Belmont et les gardes du château sont en place.
- **Un aller-retour** : le tome enseigne *Passage to Transylvania*, un pouvoir mineur gratuit.
- **Jamais coincé en Transylvanie** : une pierre devant le château, et le sort de téléportation donné après le boss final,
  ramènent sur la rive de Solitude. Aucun des deux n'a besoin du tome.
- **Renvoyer le château, si vous le souhaitez** : une fois le boss final mort, le levier du hall d'entrée l'envoie sur la
  rive de Solitude, sans ses ennemis extérieurs. Actionnez-le à nouveau pour le ramener. Avec SkyUI, une option (MCM)
  désactive ce choix.
- Sans SKSE. Plugin flaggé ESL, quelques petits scripts, aucun asset ni script du mod d'origine.
- Fonctionne avec ou sans [Dracula's Castle Fix](https://www.nexusmods.com/skyrimspecialedition/mods/204680), dans
  n'importe quel ordre.

![Illustration : la côte de Solitude, avec Dracula's Castle seul puis avec cette extension.](docs/images/solitude.jpg)
*Illustration : la côte de Solitude, avec Dracula's Castle seul puis avec cette extension.*

![Illustration : les six ponts jusqu'au Comte, et ceux qui s'y tiennent.](docs/images/bridges.jpg)
*Illustration : les six ponts jusqu'au Comte, et ceux qui s'y tiennent.*

## S'y rendre

![Une vampire et ses deux chiens de la mort face aux quais de Solitude.](docs/images/patrol.jpg)
*L’une des deux patrouilles ajoutées en 1.3.0. La vampire porte le tome.*

Deux façons d'obtenir *Spell Tome: Passage to Transylvania* sont disponibles.

- **Sur la rive de Solitude**, fouillez la vampire de l'une des deux patrouilles. Chacune porte un exemplaire.
- **À n'importe quelle forge**, combinez 1 cœur de Daedra, 1 lingot d'ébonite et 2 livres brûlés, sans talent requis.
  La recette apparaît dès le premier livre brûlé si vous n'avez ni le tome ni son pouvoir.

![Illustration : le tome et ses ingrédients.](docs/images/tome.jpg)
*Illustration : le tome et ses ingrédients.*

Dès que le tome rejoint votre inventaire, la quête *A Horrible Night to Have a Curse* vous invite à aller en
Transylvanie rencontrer Leo Belmont. Lisez le tome, utilisez le pouvoir et parlez à Leo à la porte du château.
Accepter ou refuser de l'aider valide cette étape. Si vous avez déjà répondu à Leo, la quête conserve votre progression.

Le pouvoir est refusé en combat.

![Aller en Transylvanie et rencontrer Leo Belmont à la porte du château.](docs/images/journal.jpg)
*Reconstitution du journal de quête avec le nouvel objectif. SkyUI reste facultatif.*

## En revenir

![Illustration : la pierre de retour, à gauche du pont.](docs/images/stone.jpg)
*Illustration : la pierre de retour, à gauche du pont.*

| Depuis le château | Vous ramène |
|---|---|
| La pierre à gauche du pont, devant la porte : *Return to the Shore of Solitude* | sur la rive de Solitude |
| *Teleport: Castle Dracula*, le sort que l'original donne après le boss final | sur la rive de Solitude |
| *Passage to Transylvania*, le pouvoir du tome | là où vous l'avez utilisé, sinon sur la rive de Solitude |

Le sort d'origine ne menait qu'au château : utilisé en Transylvanie, il vous y laissait. Partout ailleurs, il conduit
toujours au château.

![Illustration : Leo Belmont attend près de la porte d'entrée.](docs/images/leo.jpg)
*Illustration : Leo Belmont attend près de la porte d'entrée.*

## Déplacer le château

Une fois le Comte mort, actionnez le levier du hall d'entrée : le château part sur la rive de Solitude, et toutes les
portes des tours suivent. Le tome et le sort y conduisent. Actionnez-le à nouveau pour le ramener en Transylvanie.

*Castle lever*, dans la page *Transylvania Start* du menu de SkyUI (MCM), est cochée par défaut. Décochez-la si vous
utilisez une refonte de Solitude et ne voulez jamais y voir le château : le levier ne sert alors plus qu'à le ramener.
SkyUI est facultatif : sans lui, entrez `set DCT_LeverEnabled to 0` dans la console.

## Installation

1. Installez [Dracula's Castle](https://www.nexusmods.com/skyrimspecialedition/mods/53976) v2b.
2. Installez l'archive comme un nouveau mod et activez `DraculasCastleTransylvaniaStart.esp`, après
   `DraculasCastle.esp`.
3. Avec une refonte de Solitude, chargez la refonte **après les deux plugins**, voir ci-dessous.

MO2 et Vortex ouvrent un petit installeur avec la bannière du mod et une seule option *Thanks*, cochée et verrouillée :
rien à choisir, il suffit de valider.

Commencez une nouvelle partie, ou ajoutez le mod à une sauvegarde en cours. Le mieux : avant votre première visite du
château, ou une fois le boss final mort. Entre les deux, les ennemis des ponts sont de retour.

**Mise à jour depuis la 1.2.0** — Remplacez la version précédente et conservez l’ordre de chargement.
Au chargement de la sauvegarde, la quête vérifie si vous possédez le tome ou connaissez déjà le pouvoir.
Si vous avez déjà répondu à Leo, vous conservez votre progression.

### Recommandé : Dracula's Castle Fix

[Dracula's Castle Fix](https://www.nexusmods.com/skyrimspecialedition/mods/204680) est facultatif, et fonctionne avec ce mod dans n'importe quel ordre. Le mod d'origine a des
bugs qui n'ont rien à voir avec l'endroit où se dresse le château, et auxquels cette extension ne touche pas :

- des ennemis qui reviennent dans un château terminé, et ceux de la Transylvanie qui ne partent jamais ;
- des familiers et des gardes impossibles à renvoyer ou à faire attendre ;
- la musique du château dans tous les donjons.

Vous les auriez aussi sans cette extension. Le Fix s'en occupe.

## Refontes de Solitude

Ce plugin retire de Solitude tous les objets du château. Il ne peut pas reprendre ce que `DraculasCastle.esp` change au
sol lui-même : environ 25 navmeshes vanilla et 6 enregistrements de terrain sur la rive. Chargée après les deux plugins,
une refonte apporte son propre sol et ses propres navmeshes. Une refonte flaggée master (ESM) se charge toujours avant :
elle peut demander son propre patch.

## Limites

- Les portes de tours nouvellement reliées n'ont pas de lien sur les navmeshes : un personnage ne trouve pas seul son
  chemin au travers. De même pour celles du château une fois renvoyé à Solitude.
- Prévu pour Dracula's Castle **v2b** uniquement. La génération échoue si les données diffèrent.

Chaque modification, sa raison et son contrôle en jeu : [docs/DESIGN.md](docs/DESIGN.md) (en anglais).

## Images

Les illustrations associent des rendus Blender de Skyrim et de Dracula's Castle à une reconstitution du journal de quête.
Consultez les [sources et crédits](docs/images/CREDITS.md).

## Générer depuis les sources

Le plugin est généré, jamais modifié à la main. Prérequis, commandes et organisation du dépôt :
[README anglais](README.md#building-from-source) et [guide de contribution](.github/CONTRIBUTING.md).

## Crédits et licence

- **ayrasci** (et thedarkone1047) : [Dracula's Castle](https://www.nexusmods.com/skyrimspecialedition/mods/53976).
  Permission de l'auteur : « Feel free to make patches that require this file. » Ce mod exige `DraculasCastle.esp` et
  n'en livre aucun fichier.
- **Bullseye55** : l'idée, et les livres brûlés de la recette.

Le générateur et les scripts `DCT_*` sont des logiciels libres sous [GNU GPL v3.0 ou ultérieure](LICENSE). Les images
non : voir leurs [crédits](docs/images/CREDITS.md).
