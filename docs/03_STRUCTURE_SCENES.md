# 03 – Structure des scènes

## Principe : une scène, un décor généré par code

Le projet contient une seule scène, `Assets/MetAccess/Scenes/Main.unity`, créée automatiquement par `MetAccess > 1. Configurer le projet Meta Quest` (ou `MetAccess > 2. Ouvrir la scène principale`). Elle ne contient qu'un objet :

```
Main.unity
└─ MetAccess Bootstrap   (composant MetAccessBootstrap)
```

Tout le reste est construit au lancement par `MetAccessBootstrap.Build()`. Avantages : aucun prefab ni modèle binaire à maintenir, aucune référence cassée possible, fichiers lisibles dans Git, et un simple Play dans n'importe quelle scène vide lance la simulation (le bootstrap est créé automatiquement s'il manque).

Les états « Menu », « Briefing », « Exercice », « Quiz », « Débriefing » ne sont pas des scènes Unity : ce sont les états du `ScenarioRunner`, qui remet le monde à zéro entre deux exercices. Le chargement est donc instantané et il n'y a jamais d'écran noir entre deux exercices.

## Hiérarchie à l'exécution

```
MetAccess Bootstrap
Environment                         (EnvironmentBuilder)
├─ Sun                              Lumière directionnelle sans ombres + ambiance
├─ Shell                            Sols, plafonds, murs, cloisons, plinthes
├─ Furniture                        Banque d'accueil, banc, étagères, bureau de supervision…
├─ Signs                            Panneaux « ZONE SÉCURISÉE – ACCÈS CONTRÔLÉ », « SORTIE – HALL », « PC SÉCURITÉ », « ACCUEIL »
├─ ControlledDoor
│  ├─ Frame_Hinge / Frame_Latch / Frame_Head   Huisserie
│  ├─ LeafPivot
│  │  ├─ Leaf                       Vantail (Interactable : ouvrir / fermer)
│  │  ├─ DoorCloser                 Ferme-porte (Interactable : inspecter)
│  │  └─ Handle_*, Window, Lock_Plate, Contact_Magnet
│  ├─ OpeningContact                Contact d'ouverture I1
│  ├─ Maglock                       Ventouse R1 / I4
│  ├─ BadgeReader + Reader_SensePoint + LED + buzzer (côté hall)
│  ├─ ExitButton                    BP de sortie I2 (côté zone sécurisée)
│  └─ EmergencyRelease              Déclencheur manuel I3 (côté zone sécurisée)
├─ UTL_Cabinet                      Coffret automate + étiquette de câblage
├─ Obstacle_Carton                  Placé par les scénarios POTL
├─ SupervisionStation               Écran de supervision + téléphone / main courante
├─ PNJ                              Personnage (livreur / intrus) piloté par NpcController
   (composant ZoneTracker sur Environment : zones hall / door / secure / supervision)
VR Player Rig  (casque)   ou   Desktop Player Rig  (mode PC)
AudioService, Tooltip, ScenarioRunner, SessionPanel, MissionPanel
```

## Plan du bâtiment (vue de dessus, mètres)

```
 z=7 ┌──────────────┐
     │ PC SÉCURITÉ  │   Poste de supervision (écran à x=-5.5, z=6.5)
     │ (-8..-3,3..7)│   Téléphone / main courante à gauche de l'écran
 z=3 ├────┐  ┌──────┴───────────────┬───────────────────────────┐
     │    entrée                    │                           │
     │        HALL D'ACCUEIL        ║ PORTE   ZONE SÉCURISÉE    │
     │        (-8..0, -3..3)     [L]║ [BP][BBG]  (0..6, -3..3)  │
     │  Banque d'accueil            │          Coffret UTL      │
 z=-3└──────────────────────────────┴───────────────────────────┘
    x=-8                          x=0                        x=6
 [L] lecteur de badge côté hall   ║ porte contrôlée (baie z -0.5..0.5)
```

Le PC Sécurité n'a pas de vue directe sur la porte : le stagiaire doit se déplacer pour « lever le doute », comme sur un site réel.

## Points de départ

| `startPoint` (JSON) | Position | Orientation |
|---|---|---|
| `hall` | (-6, 0, 0) | vers la porte |
| `supervision` | (-5.5, 0, 5.25) | face à l'écran |
| `secure` | (3, 0, 0) | vers la porte |
| `door` | (-1.4, 0, 0.2) | face à la porte, côté hall |

## Zones

| Zone | Emprise (x, z) | Événement |
|---|---|---|
| `hall` | -8..0, -3..3 | `ZONE_ENTERED hall` |
| `door` | -1.6..1.6, -1.4..1.6 (des deux côtés de la porte) | `ZONE_ENTERED door` |
| `secure` | 0..6, -3..3 | `ZONE_ENTERED secure` |
| `supervision` | -8..-3, 3..7 | `ZONE_ENTERED supervision` |

## Interfaces dans le monde

| Interface | Emplacement | Contenu |
|---|---|---|
| Panneau de session | Flottant devant le regard (repositionné à l'appel) | Menu des exercices, briefing, quiz, débriefing, pause |
| Panneau de mission | Poignet de la main non dominante (VR) / coin de l'écran (PC) | Exercice, objectif courant, chronomètre, aide, Terminer, Abandonner |
| Écran de supervision | Bureau du PC Sécurité | Synoptique des 8 propriétés, télécommandes, alarmes, journal |
| Téléphone / main courante | À gauche de l'écran | Contacts à appeler, bouton « Consigner l'événement » |
| Info-bulle | Au-dessus de l'objet visé | Nom et rôle de l'équipement |

## Rigs joueurs

VR (`VRPlayerRig`) :

```
VR Player Rig            déplacé par la téléportation / locomotion
└─ CameraOffset          +1,65 m si le suivi « sol » n'est pas disponible
   ├─ Head               Camera + TrackedPoseDriver (centerEye)
   ├─ LeftHand/RightHand TrackedPoseDriver (pose grip) + modèle de manette
   │   └─ Badge + MissionAnchor sur la main non dominante
   ├─ LeftAim/RightAim   TrackedPoseDriver (pose aim) → origine du rayon
   ├─ Laser + Reticle
   └─ VRLocomotion       arc de téléportation + marqueur
```

PC (`DesktopPlayerRig`) : capsule à hauteur d'yeux (1,65 m), caméra pilotée à la souris, rayon depuis le centre de l'écran, aide clavier affichée avec H.

## Commandes

| Action | Meta Quest 2 (droitier par défaut) | Mode PC |
|---|---|---|
| Viser / cliquer | Rayon de la manette droite + gâchette | Souris (clic gauche) ou E |
| Téléportation | Joystick droit vers l'avant, viser, relâcher | – |
| Rotation par crans (45°) | Joystick droit gauche / droite | Clic droit maintenu + souris |
| Déplacement continu | Joystick gauche | ZQSD (AZERTY) / WASD / flèches |
| Présenter le badge | Approcher la main gauche (badge) du lecteur, ou gâchette gauche à proximité | B à moins de 1,6 m du lecteur |
| Panneau de session (pause / aide) | Bouton Menu (gauche) ou B / Y (main dominante) | M |
| Verrouiller la souris | – | Tab (Échap pour libérer) |
| Aide clavier | – | H |

La main dominante, la vitesse, l'angle de rotation et le déplacement continu se règlent dans `MetAccessConfig.json` (`dominantHand`, `moveSpeed`, `snapTurnDegrees`, `smoothLocomotion`).
