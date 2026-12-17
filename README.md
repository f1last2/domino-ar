# Domino AR

Jeu mobile de dominos en **réalité augmentée**, réalisé avec Unity. On trace une ligne avec le doigt sur une vraie table, on pousse le premier domino, et tout s'écroule en chaîne.

Sur les téléphones qui ne prennent pas en charge la RA, le jeu passe en **mode 3D**, avec une table virtuelle.

| Mode 3D : le cœur | Mode 3D : la spirale | Mode RA : surface détectée |
|:---:|:---:|:---:|
| ![Niveau du cœur en 3D](docs/images/mode-3d-coeur.jpg) | ![Niveau de la spirale en 3D](docs/images/mode-3d-spirale.jpg) | ![Points blancs sur la table détectée](docs/images/mode-ra-detection.jpg) |

*Captures faites dans l'éditeur Unity. La vue RA utilise une pièce simulée.*

## Fonctionnalités

- Détection des tables et du sol, puis placement des dominos au doigt
- Réaction en chaîne physique, avec score et sons
- Trois niveaux : la vague (36 dominos), la spirale (112) et le cœur (50)
- Bascule entre RA et 3D, y compris pendant l'utilisation
- **Éditeur de niveaux** intégré à Unity, qui simule la chute sans lancer le jeu

## Technologies

| Outil | Version | Utilisation |
|---|---|---|
| Unity | 6000.0.32f1 (Unity 6) | Moteur de jeu |
| C# | | Jeu et outils |
| AR Foundation, ARCore | 6.5.0 | Réalité augmentée |
| Universal Render Pipeline | 17.0.3 | Rendu |
| Input System | 1.19.0 | Écran tactile et souris |

## Installer et lancer

### Dans Unity

1. Installer **Unity 6000.0.32f1** avec le module **Android Build Support**.
2. Cloner le dépôt, puis l'ajouter dans Unity Hub avec **Add**.
3. Ouvrir `Assets/DominoAR/Scenes/DominoAR.unity` et appuyer sur **Play**.

Aucun téléphone n'est nécessaire : une pièce avec une table est simulée, et scannée automatiquement pendant les premières secondes.

### Sur Android

1. Dans Unity, choisir **Domino AR > Exporter l'APK Android**. Le fichier est créé dans `Builds/DominoAR.apk`.
2. Copier ce fichier sur le téléphone et l'ouvrir pour l'installer.

Il faut **Android 8 ou plus** et un processeur ARM 64 bits. Le mode RA demande en plus un téléphone de la [liste de Google](https://developers.google.com/ar/devices).

## Commandes

| Action | Téléphone | Souris dans l'éditeur |
|---|---|---|
| Tracer une ligne | Glisser un doigt | Glisser avec le clic gauche |
| Poser un seul domino | Toucher la table | Cliquer sur la table |
| Pousser un domino | Toucher le domino | Cliquer sur le domino |
| Tourner autour de la table (3D) | Glisser deux doigts | Glisser avec le clic droit |
| Zoomer (3D) | Pincer | Molette |
| Se déplacer (RA) | Bouger le téléphone | Clic droit maintenu + ZQSD |

| Bouton | Effet |
|---|---|
| **Niveau** | Pose le niveau suivant |
| **Lancer** | Pousse le premier domino |
| **Relever** | Remet tous les dominos debout |
| **Effacer** | Vide la table |
| **RA / 3D** | Change de mode et vide la table |

## Créer un niveau

![Éditeur de niveaux](docs/images/editeur-niveaux.jpg)

1. Ouvrir **Domino AR > Éditeur de niveaux** et cliquer sur **Nouveau**.
2. Dessiner le parcours dans la grille, où un carreau représente 10 cm. Un nouveau trait prolonge le précédent.
3. Cliquer sur **Lisser** pour adoucir les angles, et régler l'espacement et les couleurs.
4. Cliquer sur **Tester la chaîne** : l'outil simule la chute et indique combien de dominos tombent.
5. Pour l'ajouter au jeu, glisser le niveau dans la liste **Levels** de l'objet `Jeu`, dans la scène.

## Menu « Domino AR »

| Commande | Rôle |
|---|---|
| **Éditeur de niveaux** | Dessine et teste un parcours |
| **Construire la scène** | Recrée la scène et le prefab. Attention : les changements faits à la main dans la scène sont perdus |
| **Vérifier tous les niveaux** | Simule chaque niveau et écrit le résultat dans la console |
| **Créer la pièce de test** | Recrée la pièce simulée pour la RA |
| **Exporter l'APK Android** | Règle le projet pour Android et fabrique l'APK |

## Organisation des fichiers

```text
Assets/DominoAR/
├── Scripts/     Code du jeu
├── Editor/      Outils Unity (absents de l'application finale)
├── Levels/      Niveaux
├── Scenes/      Scène principale
├── Prefabs/     Domino
├── Materials/   Matériaux, texture et forme de la table 3D
└── TestRoom/    Pièce simulée pour tester la RA
```

Le fonctionnement interne est expliqué dans **[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)**.

## Limites connues

- Le mode RA a été testé dans la simulation d'Unity, pas encore sur un téléphone compatible.
- La version iPhone n'a pas été compilée : il faut un Mac.
- Avec Unity réglé sur Android, de petits points peuvent apparaître dans les ombres de la vue **Game**.

## Crédits

Le projet part du modèle **AR Mobile** d'Unity. Les dossiers `MobileARTemplateAssets`, `Samples`, `XR`, `XRI` et `TextMesh Pro` viennent d'Unity.
