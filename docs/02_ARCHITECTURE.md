# 02 – Architecture Unity / OpenXR

## Vue d'ensemble

```
┌───────────────────────────── Meta Quest 2 (Android, ARM64) ─────────────────────────────┐
│  Runtime OpenXR de Meta (Horizon OS)                                                    │
│      ▲  OpenXR Loader (com.unity.xr.openxr 1.19.0) + feature « Meta Quest Support »     │
│      │  Profil d'interaction « Oculus Touch Controller »                                │
│  ┌───┴──────────────── Unity 6.3 LTS – Built-in RP – Vulkan – IL2CPP ───────────────┐  │
│  │ Input System 1.20.1        XR Plug-in Management 4.6.1        uGUI 2.0.0          │  │
│  │      ▲                                                                            │  │
│  │  ┌───┴──────────── Assembly-CSharp (namespace ProcessI.MetAccess) ─────────────┐  │  │
│  │  │ Player   : VRPlayerRig / DesktopPlayerRig, XRHandInput, PointerInteractor,   │  │  │
│  │  │            VRLocomotion                                                      │  │  │
│  │  │ Core     : MetAccessBootstrap, Sim (registre), EventBus, AppConfig,          │  │  │
│  │  │            Interactable, Shapes                                              │  │  │
│  │  │ Door     : DoorSystem, BadgeReader, DoorObstacle                             │  │  │
│  │  │ Alarms   : AlarmManager, EventJournal                                        │  │  │
│  │  │ UI       : SupervisionStation, MissionPanel, SessionPanel, TooltipDisplay,   │  │  │
│  │  │            UIFactory                                                         │  │  │
│  │  │ Scenario : ScenarioRunner, ScenarioDefinition (JSON), NpcController          │  │  │
│  │  │ Env      : EnvironmentBuilder, ZoneTracker   Audio : AudioService            │  │  │
│  │  │ Logging  : SessionLogger (CSV)                                               │  │  │
│  │  └──────────────────────────────────────────────────────────────────────────────┘  │  │
│  └───────────────────────────────────────────────────────────────────────────────────┘  │
│  Données : Resources/MetAccessConfig.json, Resources/Scenarios/*.json                    │
│  Sorties : /sdcard/Android/data/fr.processi.metaccess/files/MetAccessLogs/*.csv          │
└──────────────────────────────────────────────────────────────────────────────────────────┘
```

## Paquets Unity

| Paquet | Version | Rôle |
|---|---|---|
| `com.unity.xr.openxr` | 1.19.0 | Loader OpenXR, feature Meta Quest Support, profils de manettes |
| `com.unity.xr.management` | 4.6.1 | Initialisation XR au démarrage |
| `com.unity.inputsystem` | 1.20.1 | Lecture des manettes, clavier, souris |
| `com.unity.ugui` | 2.0.0 | Canvas monde (supervision, panneaux) |
| Modules intégrés | 1.0.0 | audio, physics, ui, uielements, imgui, jsonserialize, androidjni, xr, vr, subsystems… |

Le projet n'utilise volontairement ni XR Interaction Toolkit, ni Meta XR SDK, ni URP : moins de dépendances, configuration entièrement automatisable, et un APK OpenXR standard. Unity indique que le runtime Meta Quest cible Android arm64 avec Vulkan comme API graphique préférée ([Unity OpenXR Plugin 1.19](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.19/manual/index.html)).

## Paramètres appliqués automatiquement

Le script éditeur `Assets/MetAccess/Scripts/Editor/MetAccessProjectSetup.cs` (menu `MetAccess > 1. Configurer le projet Meta Quest`, proposé automatiquement à la première ouverture) applique :

| Domaine | Valeur |
|---|---|
| Identité | Société `Process-i`, produit `MetAccess`, package `fr.processi.metaccess`, version 1.0.0 (code 1) |
| Android | IL2CPP, ARM64 uniquement, minSdk 32 (Android 12L), targetSdk automatique, GameActivity, orientation LandscapeLeft |
| Graphismes | Vulkan puis OpenGL ES 3, espace Linear, compression ASTC, ombres désactivées, MSAA 4x |
| Entrées | Active Input Handling = « Input System Package (New) » si l'ancien gestionnaire seul était actif ; redémarrage de Unity demandé |
| XR | XR Plug-in Management : loader OpenXR pour Android et Windows, initialisation au démarrage |
| OpenXR | Render mode Single Pass Instanced ; Latency Optimization « Prioritize Input Polling » (Android) ; features Meta Quest Support (Android), Oculus Touch, Meta Quest Touch Plus et Touch Pro ; Quest 2 coché dans les appareils cibles |
| Scène | Création de `Assets/MetAccess/Scenes/Main.unity` et ajout aux Build Settings |
| Shaders | `Sprites/Default`, `UI/Default`, `Standard` ajoutés aux shaders toujours inclus (matériaux créés par code) |

Ces réglages suivent la procédure Unity d'activation de Meta Quest Support sur la cible Android ([Unity – Meta Quest Support](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.19/manual/features/metaquest.html)).

## Démarrage

1. `MetAccessBootstrap` (ordre d'exécution -1000) est le seul composant de la scène. S'il manque, il est créé automatiquement après le chargement de n'importe quelle scène.
2. `Build()` : désactive les caméras éventuelles de la scène, charge `AppConfig`, crée `EventJournal`, `AlarmManager`, `AudioService`, `TooltipDisplay`, puis le décor (`EnvironmentBuilder.Build`) qui crée la porte, le lecteur, la supervision, le PNJ et les zones.
3. Détection du casque : si un `XRDisplaySubsystem` est actif, création du `VRPlayerRig`, sinon du `DesktopPlayerRig` (mode PC). Le champ `forceDesktop` du bootstrap force le mode PC.
4. `ScenarioRunner` affiche le menu des exercices.

## Principes de conception

- Registre central `Sim` : références statiques vers les services (Door, Reader, Alarms, Journal, Player, Runner…). Remis à zéro à chaque lancement (`SubsystemRegistration`), compatible avec « Enter Play Mode » sans rechargement de domaine.
- Bus d'événements `EventBus` : tous les faits métier sont publiés sous forme `(type, détail)` ; le journal, les alarmes, la supervision, le moteur de scénarios et le journal CSV s'y abonnent. Aucun couplage direct entre la porte et la notation.
- Interactions : tout objet cliquable porte un composant `Interactable` (titre, description, action, distance maximale). `PointerInteractor` gère survol, info-bulle et activation, que le rayon vienne d'une manette (VR) ou de la souris (PC).
- Décor procédural : `Shapes` crée cubes, cylindres et matériaux (couleurs via `Palette`), `UIFactory` crée les canvas monde. Aucun modèle 3D importé.

## Événements métier

| Type | Détail | Émetteur |
|---|---|---|
| `BADGE_PRESENTED` | `player:<porteur>` / `npc:<porteur>` | BadgeReader |
| `ACCESS_GRANTED` | `player:…` / `npc:…` / `BP` / `REMOTE` | BadgeReader, DoorSystem |
| `ACCESS_DENIED` | `player:<motif>` / `npc:<motif>` | BadgeReader |
| `MANUAL_UNLOCK_REQUESTED` | – | BP de sortie |
| `REMOTE_UNLOCK` | – | Supervision (télécommande Unlock) |
| `DOOR_OPENED` | `AUTHORIZED` / `UNEXPECTED` | DoorSystem |
| `DOOR_CLOSED`, `DOOR_LOCKED` | – | DoorSystem |
| `DOOR_OPENED_BY_USER`, `DOOR_CLOSED_BY_USER` (`OK`/`BLOCKED`), `DOOR_PULLED_LOCKED` | – | DoorSystem |
| `MODE_CHANGED` | `Controle` / `Libre` / `Bloque` | Supervision |
| `OBSTACLE_REMOVED` | – | DoorObstacle |
| `EMERGENCY_RELEASE_PRESSED` / `_RESET` | – | Déclencheur manuel |
| `ALARM_RAISED`, `ALARM_ENDED`, `ALARM_CLEARED` | `POTL` / `UNEXPECTED` / `EMERGENCY` | AlarmManager |
| `ALARM_ACKNOWLEDGED` | `<type>\|ACTIVE` ou `<type>\|ENDED` | AlarmManager |
| `ALARM_INHIBITED`, `SURVEILLANCE_RESTORED` | – | Supervision |
| `JOURNAL_CONSULTED` | texte de la ligne | Supervision |
| `SUPERVISION_CHECKED` | `ACTIVE_ALARM` / `NO_ACTIVE_ALARM` | Supervision |
| `CALL_MADE` | id du contact | Téléphone |
| `REPORT_SUBMITTED` | – | Main courante |
| `INSPECTED` | id de l'équipement | Info-bulle |
| `ZONE_ENTERED` | `hall` / `door` / `secure` / `supervision` | ZoneTracker |
| `SCENARIO_STARTED`, `SCENARIO_ENDED`, `QUIZ_ANSWERED` | – | ScenarioRunner |

## Modèle de la porte (DoorSystem)

Inspiré des propriétés de l'objet porte TIL ([Câblage de l'objet porte](https://support.til-technologies.fr/attachments/download/39453/Cablage_objet_porte_fr.pdf)) :

| Propriété | Signification | Source simulée |
|---|---|---|
| Mode | Contrôlé / Libre / Bloqué | Supervision |
| Opened | Porte ouverte | Contact I1 |
| Locked | Ventouse verrouillée | Retour I4 |
| ManualUnlockRequested | Demande de sortie | BP I2 |
| OpenedTooLong | Porte ouverte au-delà de la temporisation | Temporisation POTL |
| UnexpectedOpening | Ouverture sans autorisation préalable | Contact I1 sans droit |
| EmergencyDoorReleasedPressed | Issue de secours déclenchée | Déclencheur I3 |
| Surveillance | Porte surveillée / inhibée | Supervision |

Cycle nominal : badge autorisé → relais R1 déverrouille pendant `unlockSeconds` (LED verte) → ouverture → fermeture par ferme-porte après `autoCloseDelaySeconds` → reverrouillage. Une porte maintenue ouverte au-delà de `potlSeconds` déclenche l'alarme POTL (buzzer du lecteur). En mode Libre ou Bloqué, le lecteur est inactif.

## Moteur de scénarios

`ScenarioRunner` est une machine à états : `Menu → Briefing → Running → Quiz → Debrief`.

- Au démarrage d'un exercice : remise à zéro du monde (porte, alarmes, journal, obstacle, PNJ), application des paramètres du scénario (temporisation POTL, badge), téléportation au point de départ.
- Chronologie : actions horodatées (`NPC_PASS_AND_BLOCK`, `NPC_FORCE_DOOR`, `PLACE_OBSTACLE`, `SET_AUTOCLOSE`, `SET_MODE`, `MESSAGE`).
- Objectifs : validés par un événement (type + détail contenu) et des conditions combinables avec `&` : `ALARM_ACTIVE`, `NO_ALARM_ACTIVE`, `NO_ALARM_LISTED`, `ALARM_UNACK`, `DOOR_OPEN`, `DOOR_CLOSED`, `DOOR_BLOCKED`, `AFTER:<id>`, `BEFORE:<id>`.
- Erreurs : comptées une fois chacune, avec pénalité et message pédagogique.
- Fin : tous les objectifs atteints, temps limite, bouton Terminer ou Abandon.

Détails et grille de notation : `05_SCENARIOS_ET_PROCEDURES.md` et `06_GRILLE_EVALUATION.md`.

## Arborescence du dépôt

```
MetAccess/
├─ Assets/MetAccess/
│  ├─ Resources/MetAccessConfig.json        Configuration (temporisations, textes, contacts)
│  ├─ Resources/Scenarios/S0..S4.json       Scénarios
│  ├─ Scenes/Main.unity                      Créée par le script de configuration
│  └─ Scripts/
│     ├─ Runtime/{Core,Player,Door,Alarms,UI,Scenario,Environment,Audio,Logging}
│     └─ Editor/{MetAccessProjectSetup,MetAccessBuild}.cs
├─ Packages/manifest.json
├─ ProjectSettings/ProjectVersion.txt        Unity 6000.3.29f1
├─ Tools/                                    build_apk.bat, install_apk.bat, pull_logs.bat
└─ docs/
```

## Extensibilité

- Nouvelle procédure : ajouter un fichier JSON dans `Resources/Scenarios` (ou sur le casque, voir `05_SCENARIOS_ET_PROCEDURES.md`).
- Nouvel équipement interactif : créer l'objet dans `EnvironmentBuilder`, y ajouter un `Interactable` et publier un événement via `EventBus.Publish`.
- Nouvelle alarme : ajouter un type dans `AlarmTypes` et la logique de levée dans `AlarmManager`.
- Passage à Quest 3 / 3S : aucun changement de code ; l'APK OpenXR est compatible.
