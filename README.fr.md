<p align="center"><img src="docs/images/banner.jpg" alt="Dracula's Castle - Transylvania Start : le château de nuit dans les montagnes de Transylvanie" width="100%"></p>

# Dracula's Castle - Transylvania Start

[English](README.md) | **Français**

Une extension de [Dracula's Castle](https://www.nexusmods.com/skyrimspecialedition/mods/53976) d'ayrasci (v2b), pour
Skyrim Special Edition et Anniversary Edition. Le château se dresse en Transylvanie dès le début, au lieu de rester au
large des quais de Solitude jusqu'à la mort du boss final. Un tome de sort, fabriqué à n'importe quelle forge, y conduit
et en ramène.

Téléchargement : `DraculasCastleTransylvaniaStart-<version>.zip`, dans les
[releases](https://github.com/LINDECKER-Charles/skyrim-dracula-castle-transylvania-start/releases).

## Ce que fait le mod

- **Plus rien du château à Solitude** : ni bâtiment, ni ennemi, ni déclencheur, ni mur invisible, avant comme après le
  boss final.
- **Tout le château est installé en Transylvanie** : l'original y laisse 12 des 15 portes extérieures sans destination.
  Les ponts, leurs ennemis, Leo Belmont et les gardes du château sont en place.
- **Un aller-retour** : le tome enseigne *Passage to Transylvania*, un pouvoir mineur gratuit.
- **Jamais coincé en Transylvanie** : une pierre devant le château, et le sort de téléportation donné après le boss final,
  ramènent sur la rive de Solitude. Aucun des deux n'a besoin du tome.
- Sans SKSE. Plugin flaggé ESL, quelques petits scripts, aucun asset ni script du mod d'origine.
- Fonctionne avec ou sans [Dracula's Castle Fix](https://www.nexusmods.com/skyrimspecialedition/mods/204680), dans
  n'importe quel ordre.

![Illustration : la côte de Solitude, avec Dracula's Castle seul puis avec cette extension.](docs/images/solitude.jpg)
*Illustration : la côte de Solitude, avec Dracula's Castle seul puis avec cette extension.*

![Illustration : les six ponts jusqu'au Comte, et ceux qui s'y tiennent.](docs/images/bridges.jpg)
*Illustration : les six ponts jusqu'au Comte, et ceux qui s'y tiennent.*

## S'y rendre

![Illustration : le tome et ses ingrédients.](docs/images/tome.jpg)
*Illustration : le tome et ses ingrédients.*

1. Ramassez un livre brûlé (*Burned Book*) : la recette apparaît à toutes les forges tant que vous en portez un.
2. Fabriquez *Spell Tome: Passage to Transylvania* : 1 cœur de Daedra, 1 lingot d'ébonite, 2 livres brûlés. Aucun
   talent requis.
3. Lisez-le, puis utilisez le pouvoir : vous arrivez à la porte d'entrée. Au château, il vous ramène là d'où vous
   veniez.

Le pouvoir est refusé en combat.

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

## Installation

1. Installez [Dracula's Castle](https://www.nexusmods.com/skyrimspecialedition/mods/53976) v2b.
2. Installez l'archive comme un nouveau mod et activez `DraculasCastleTransylvaniaStart.esp`, après
   `DraculasCastle.esp`.
3. Avec une refonte de Solitude, chargez la refonte **après les deux plugins**, voir ci-dessous.

MO2 et Vortex ouvrent un petit installeur avec la bannière du mod et une seule option *Thanks*, cochée et verrouillée :
rien à choisir, il suffit de valider.

Commencez une nouvelle partie, ou ajoutez le mod à une sauvegarde en cours. Le mieux : avant votre première visite du
château, ou une fois le boss final mort. Entre les deux, les ennemis des ponts sont de retour.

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

- La quête de Leo et deux entrées du journal parlent encore du marais près de Solitude.
- Les portes de tours nouvellement reliées n'ont pas de lien sur les navmeshes : un personnage ne trouve pas seul son
  chemin au travers.
- Prévu pour Dracula's Castle **v2b** uniquement. La génération échoue si les données diffèrent.

Chaque modification, sa raison et son contrôle en jeu : [docs/DESIGN.md](docs/DESIGN.md) (en anglais).

## Images

Les images sont des rendus, pas des captures en jeu : des lieux du jeu et du château, assemblés dans Blender à partir des fichiers du jeu et de
Dracula's Castle. Sources et crédits : [docs/images/CREDITS.md](docs/images/CREDITS.md).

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
