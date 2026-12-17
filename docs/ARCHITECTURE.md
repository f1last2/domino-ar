# Architecture de Domino AR

Ce document explique comment le jeu est construit et pourquoi. Pour l'installer ou y jouer, voir le [README](../README.md).

## Vue d'ensemble

```mermaid
flowchart TD
    Mode["DominoMode<br/>choisit RA ou 3D"] --> Game["DominoGame<br/>gestes et boutons"]
    Mode --> Orbit["OrbitCamera<br/>caméra du mode 3D"]
    Game --> Board["DominoBoard<br/>tous les dominos"]
    Level["DominoLevel<br/>données d'un niveau"] --> Game
    Path["DominoPath<br/>calcul des positions"] --> Level
    Board --> Domino["Domino<br/>un domino"]
```

Chaque classe a un seul rôle :

| Classe | Rôle | Ne s'occupe pas de |
|---|---|---|
| `DominoMode` | Allume la RA ou la pièce 3D | Des dominos |
| `DominoGame` | Transforme les gestes en actions | De la physique |
| `DominoBoard` | Crée, lance, relève et compte les dominos | De savoir si on est en RA ou en 3D |
| `Domino` | Physique et détection de sa propre chute | Du score |
| `DominoLevel` | Contient un tracé, un espacement et des couleurs | De l'affichage |
| `DominoPath` | Calcule des positions régulières sur un tracé | De la scène ni de la physique : c'est un simple calcul |
| `OrbitCamera` | Tourne autour de la table | Du mode RA |
| `SimulatedScan` | Balaie la pièce simulée au démarrage | De l'application finale : il n'existe que dans l'éditeur |

`DominoBoard` prévient les autres par **événements** : `Changed` à chaque changement et `Finished` à la fin. Il n'a donc pas besoin de connaître l'interface.

## Déroulement d'une partie

```mermaid
sequenceDiagram
    actor Joueur
    participant Game as DominoGame
    participant Board as DominoBoard
    participant Domino
    Joueur->>Game: fait glisser son doigt
    Game->>Board: Add(position, couleur)
    Joueur->>Game: appuie sur « Lancer »
    Game->>Board: Launch()
    Board->>Domino: EnablePhysics() puis Push()
    Domino-->>Board: Fell (je suis tombé)
    Board-->>Game: Changed (nouveau score)
    Note over Board: 1,5 s sans nouvelle chute
    Board-->>Game: Finished (tout est tombé ?)
```

## Placer les dominos à distance égale

C'est l'idée centrale du projet, dans `DominoPath.Resample`. Un doigt rapide donne des points très écartés, un doigt lent des points serrés. Poser un domino sur chaque point donnerait une ligne irrégulière, et la chaîne s'arrêterait.

1. **Marcher le long du tracé.** On avance de segment en segment et on pose un domino tous les 3,5 cm. Ce qui reste à la fin d'un segment est reporté sur le suivant.
2. **Orienter chaque domino.** Il regarde dans la direction qui va de son voisin précédent à son voisin suivant, ce qui donne des virages réguliers.

**Exemple** avec un espacement de 3 cm et deux segments de 5 cm puis 4 cm :

| Domino | Distance parcourue | Segment |
|---|---|---|
| 1 | 0 cm | 1 |
| 2 | 3 cm | 1 |
| 3 | 6 cm | 2, à 1 cm de son début |
| 4 | 9 cm | 2, à sa fin |

Le coût est proportionnel au nombre de points et de dominos.

`DominoLevel` et l'éditeur utilisent cette fonction. Pendant un tracé au doigt, `DominoGame.Drag` applique la même idée petit à petit : il pose les dominos nécessaires pour rattraper le doigt.

## Physique

Un domino mesure 4 × 8 × 1,2 cm. Or les réglages par défaut d'Unity visent des objets d'environ un mètre. Ceux-ci ont été adaptés :

| Réglage | Par défaut | Ici | Raison |
|---|---|---|---|
| Pas de simulation | 20 ms | 10 ms | Les chocs entre petits objets sont très rapides |
| `contactOffset` | 1 cm | 1 mm | 1 cm, c'est presque l'épaisseur d'un domino |
| `solverIterations` | 6 | 12 | Contacts plus stables dans une longue chaîne |
| `sleepThreshold` | 0,005 | 0,0005 | Un domino lent ne doit pas s'endormir en pleine chute |

Avant le lancement, les dominos sont **cinématiques** : la physique ne les fait pas bouger. Un domino compte comme tombé quand il penche de plus de 25°.

## Réalité augmentée ou 3D

```mermaid
flowchart TD
    A[Démarrage en 3D] --> B{RA prête ?}
    B -- Oui --> C[Passage en RA]
    B -- Non --> D[Le jeu reste en 3D]
    D --> E[Bouton RA]
    E --> F{Composant Google à installer ?}
    F -- Oui --> G[Demande d'installation]
    F -- Non --> H{RA prête ?}
    G --> H
    H -- Oui --> C
    H -- Non --> I[Message, puis suite en 3D]
```

- Le jeu commence toujours en 3D. Il n'y a donc jamais d'écran noir, même sur un téléphone incompatible.
- Une installation n'est proposée que si le joueur appuie sur **RA**.
- Seule la fonction `TryGetTablePoint` diffère entre les modes. En RA, elle cherche une surface détectée. En 3D, elle calcule où le regard touche la table virtuelle.

En RA, les surfaces détectées changent de taille en permanence, ce qui secouerait les dominos. La physique utilise donc une **table invisible et fixe**, posée à la hauteur du premier domino.

## Outils de l'éditeur

| Classe | Rôle |
|---|---|
| `DominoLevelWindow` | Fenêtre de dessin des niveaux |
| `DominoValidator` | Simule un niveau et compte les chutes |
| `DominoProjectBuilder` | Crée la scène, le prefab et les niveaux de départ |
| `DominoTestRoom` | Crée la pièce simulée pour la RA |
| `DominoAndroidBuild` | Fabrique l'APK |

`DominoValidator` crée une **scène temporaire** avec sa propre physique, y place les dominos et avance le temps par pas de 10 ms, sans affichage. Le résultat arrive en quelques instants, et la scène ouverte n'est pas modifiée.

L'éditeur lisse les tracés avec l'**algorithme de Chaikin** : chaque angle est remplacé par deux points, situés au quart et aux trois quarts de chaque segment.

## Problèmes rencontrés et solutions

| Problème | Cause | Solution |
|---|---|---|
| Le niveau du cœur se bloquait (0 chute) | Le début et la fin du tracé se chevauchaient | Cœur ouvert en haut et pointe arrondie |
| Les dominos posés s'affichaient au mauvais endroit | L'interpolation du `Rigidbody` les ramenait à leur ancienne position | Interpolation activée seulement au lancement |
| Le prefab et les niveaux disparaissaient de la scène créée | Ouvrir une nouvelle scène décharge les assets inutilisés | Chargement des assets après la création de la scène |
| Le dessin s'interrompait dans l'éditeur | L'apparition d'un message décalait la grille | Zone de message toujours visible |
| Écran bloqué sur un Galaxy A17 | Téléphone non compatible avec la RA de Google | RA facultative et ajout du mode 3D |

## Vérifications

Résultats obtenus avec **Vérifier tous les niveaux** :

| Niveau | Dominos tombés | Durée |
|---|---|---|
| La vague | 36 / 36 | environ 2,5 s |
| La spirale | 112 / 112 | environ 6 s |
| Le cœur | 50 / 50 | environ 3 s |

Après un changement dans la physique ou dans un niveau, il faut relancer cette commande.

## Pistes d'amélioration

- Tester la RA sur un téléphone compatible
- Permettre au joueur de sauvegarder ses propres tracés
- Ajouter des éléments spéciaux : rampe, balle, cloche d'arrivée
- Cacher les dominos derrière les vrais objets (occlusion)
