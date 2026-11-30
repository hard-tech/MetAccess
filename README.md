# MetAccess – Simulateur VR de diagnostic de porte contrôlée (Meta Quest 2)

MetAccess est une application de formation en réalité virtuelle pour Meta Quest 2 : le stagiaire évolue dans un bâtiment virtuel (hall, porte contrôlée, zone sécurisée, PC Sécurité) et apprend à interpréter les états d'une porte de contrôle d'accès (type MICRO-SESAME / UTL de TIL Technologies) et à traiter les alarmes selon la bonne procédure.

- Unity 6.3 LTS (6000.3.29f1) + OpenXR 1.19.0 + Input System 1.20.1, Built-in Render Pipeline
- APK Android installé directement par SideQuest ou adb, sans publication sur un store
- 100 % hors ligne, résultats enregistrés en CSV sur le casque
- Décor, interfaces et interactions entièrement générés par code : pas d'asset binaire, pas de prefab
- Mode PC (clavier / souris) pour tester sans casque

## Démarrage rapide

1. Installer Unity Hub, puis Unity 6000.3.29f1 avec les modules Android Build Support, OpenJDK et Android SDK & NDK Tools.
2. Unity Hub > Add project from disk > dossier `MetAccess`. Ouvrir le projet (premier import : quelques minutes).
3. À la fenêtre « MetAccess – première ouverture », cliquer sur « Configurer maintenant », puis accepter le redémarrage de Unity.
4. Menu `MetAccess > 4. Vérifier la configuration` : tout doit être `[OK]`.
5. Menu `MetAccess > 3. Générer l'APK Meta Quest` → `Builds/MetAccess-1.0.0.apk`.
6. Activer le mode développeur du casque (application Meta Horizon > casque > Paramètres du casque > Mode développeur), brancher le casque en USB-C, accepter le débogage USB.
7. SideQuest > « Install APK file from folder » > choisir l'APK (ou `Tools\install_apk.bat`).
8. Dans le casque : Bibliothèque > filtre « Sources inconnues » > MetAccess.

Le guide détaillé, avec dépannage, est dans [docs/04_DEPLOIEMENT_SIDEQUEST.md](docs/04_DEPLOIEMENT_SIDEQUEST.md).

## Menu Unity « MetAccess »

| Menu | Rôle |
|---|---|
| 1. Configurer le projet Meta Quest | Applique tous les réglages Android / OpenXR / Meta Quest, crée la scène, passe en Android |
| 2. Ouvrir la scène principale | Ouvre `Assets/MetAccess/Scenes/Main.unity` |
| 3. Générer l'APK Meta Quest | Produit `Builds/MetAccess-1.0.0.apk` |
| 3b. Générer l'APK (Development Build) | Produit `Builds/MetAccess-1.0.0-dev.apk` (débogage) |
| 4. Vérifier la configuration | Liste de contrôle `[OK]` / `[!!]` |
| 5. Ouvrir le dossier Builds | Ouvre le dossier de sortie |

## Scripts Windows (dossier Tools)

| Script | Rôle |
|---|---|
| `build_apk.bat [dev]` | Génère l'APK en ligne de commande (adapter `UNITY_EXE` si besoin) |
| `install_apk.bat [fichier.apk]` | Installe l'APK via adb (`adb install -r`) |
| `pull_logs.bat` | Copie les CSV du casque dans `Logs_Quest\<date>` |

## Exercices livrés

| Exercice | Contenu |
|---|---|
| S0 – Prise en main | Déplacement, badge, inspection des équipements, supervision (non noté) |
| S1 – Passage autorisé | Cycle complet badge → déverrouillage → ouverture → reverrouillage → sortie par BP |
| S2 – Passage refusé | Badge hors plage horaire : diagnostic par le journal, orientation, sans contournement |
| S3 – Porte ouverte trop longtemps | Un livreur bloque la porte : acquitter, lever le doute, supprimer la cause, vérifier, consigner |
| S4 – Ouverture inattendue | Porte forcée, ferme-porte en panne : acquitter, alerter, refermer, diagnostiquer, maintenance, consigner |

Chaque exercice : briefing (aides activables), panneau de mission au poignet, chronomètre, quiz, débriefing avec score et verdict (Maîtrisé / À consolider / Non acquis). Détails dans [docs/05_SCENARIOS_ET_PROCEDURES.md](docs/05_SCENARIOS_ET_PROCEDURES.md) et [docs/06_GRILLE_EVALUATION.md](docs/06_GRILLE_EVALUATION.md).

## Commandes

| Action | Meta Quest 2 (droitier) | Mode PC |
|---|---|---|
| Viser / valider | Rayon manette droite + gâchette | Souris + clic gauche ou E |
| Se téléporter | Joystick droit vers l'avant, viser, relâcher | – |
| Tourner (45°) | Joystick droit gauche / droite | Clic droit maintenu + souris |
| Se déplacer | Joystick gauche | ZQSD (AZERTY) / WASD / flèches |
| Présenter le badge | Approcher la main gauche du lecteur (ou gâchette gauche à proximité) | B près du lecteur |
| Pause / panneau de session | Bouton Menu gauche, ou B | M |
| Verrouiller la souris / aide | – | Tab / H |

Gaucher : mettre `"dominantHand": "left"` dans `MetAccessConfig.json`.

## Résultats

Fichiers sur le casque : `/sdcard/Android/data/fr.processi.metaccess/files/MetAccessLogs/`

- `sessions.csv` : une ligne par exercice (participant anonyme VR-NN, scénario, durée, score, verdict, erreurs…), prêt pour Excel.
- `events_<date>_<participant>_<scenario>.csv` : chronologie détaillée.

Le numéro de participant se règle dans le menu principal (boutons – / +).

## Personnalisation

- Temporisations, textes des équipements, contacts, main dominante, vitesse : `Assets/MetAccess/Resources/MetAccessConfig.json`.
- Scénarios : `Assets/MetAccess/Resources/Scenarios/*.json` (format documenté dans `docs/05`).
- Sans recompiler : déposer `MetAccessConfig.json` ou des scénarios dans `/sdcard/Android/data/fr.processi.metaccess/files/` (voir `docs/04`, section 7).

## Documentation

| Document | Contenu |
|---|---|
| [01_CAHIER_DES_CHARGES.md](docs/01_CAHIER_DES_CHARGES.md) | Contexte, objectifs, exigences, risques, critères d'acceptation |
| [02_ARCHITECTURE.md](docs/02_ARCHITECTURE.md) | Architecture Unity / OpenXR, paquets, réglages, événements, moteur de scénarios |
| [03_STRUCTURE_SCENES.md](docs/03_STRUCTURE_SCENES.md) | Scène, hiérarchie, plan, zones, interfaces, commandes |
| [04_DEPLOIEMENT_SIDEQUEST.md](docs/04_DEPLOIEMENT_SIDEQUEST.md) | Installation des outils, build APK, SideQuest, adb, journaux, dépannage |
| [05_SCENARIOS_ET_PROCEDURES.md](docs/05_SCENARIOS_ET_PROCEDURES.md) | Procédures, scénarios livrés, format JSON |
| [06_GRILLE_EVALUATION.md](docs/06_GRILLE_EVALUATION.md) | Calcul du score, verdicts, colonnes CSV, grille formateur |
| [07_RECETTE.md](docs/07_RECETTE.md) | Cahier de recette à dérouler sur casque |

## Arborescence

```
Assets/MetAccess/
  Resources/            MetAccessConfig.json, Scenarios/*.json
  Scripts/Runtime/      Core, Player, Door, Alarms, UI, Scenario, Environment, Audio, Logging
  Scripts/Editor/       MetAccessProjectSetup.cs (configuration), MetAccessBuild.cs (APK)
Packages/manifest.json  OpenXR, XR Management, Input System, uGUI
ProjectSettings/        ProjectVersion.txt (les autres réglages sont générés par le menu MetAccess)
Tools/                  Scripts Windows build / install / journaux
docs/                   Documentation complète
```

## Points d'attention

- Licence Unity : un client industriel dont les finances totales dépassent 1 M USD doit utiliser Unity Industry ([Unity Support](https://support.unity.com/hc/en-us/articles/28114350573460-Which-Unity-Editor-license-should-I-use-purchase)).
- Cycle de vie du Quest 2 : Horizon OS v2.13 est la dernière version (déployée d'ici mars 2027), correctifs de sécurité jusqu'à fin 2027 ([Meta Horizon OS Developers](https://developers.meta.com/vr/resources/quest-2-quest-pro-legacy-support/)). L'APK OpenXR fonctionne aussi sur Quest 3 / 3S.
- La version 1.0.0 a été vérifiée par compilation des scripts contre les assemblies Unity 6000.3, mais pas encore exécutée sur un casque réel : dérouler `docs/07_RECETTE.md` lors de la première installation.

## Références

- [TIL Technologies – Câblage de l'objet porte](https://support.til-technologies.fr/attachments/download/39453/Cablage_objet_porte_fr.pdf)
- [Wiki MICRO-SESAME](https://support.til-technologies.fr/projects/til-technologies/wiki/MICRO-SESAME)
- [Unity OpenXR 1.19 – Meta Quest Support](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.19/manual/features/metaquest.html)
- [Meta – Configuration de l'appareil (mode développeur)](https://developers.meta.com/vr/documentation/native/android/mobile-device-setup/?locale=fr_FR)
- [SideQuest – installation](https://sidequestvr.com/setup)

## Licence

Apache-2.0 (voir `LICENSE`).
