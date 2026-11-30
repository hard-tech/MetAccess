# 05 – Scénarios et procédures

Les scénarios sont des fichiers JSON dans `Assets/MetAccess/Resources/Scenarios/`. Ils sont chargés au démarrage et triés par `order`. Les procédures modélisées reprennent le fonctionnement de l'objet porte décrit par TIL Technologies : modes Libre / Contrôlé / Bloqué, LED verte à l'autorisation, LED rouge 3 s au refus, buzzer et alarme sur porte ouverte trop longtemps, alarmes d'ouverture inattendue et d'issue de secours ([TIL Technologies – Câblage de l'objet porte](https://support.til-technologies.fr/attachments/download/39453/Cablage_objet_porte_fr.pdf)).

## Procédures de référence enseignées

### Alarme « porte ouverte trop longtemps » (POTL)

1. Acquitter l'alarme sur la supervision (on prend en compte, on ne la supprime pas).
2. Se rendre sur place pour lever le doute (le PC Sécurité ne voit pas la porte).
3. Identifier et supprimer la cause (objet bloquant, ferme-porte, porte mal refermée).
4. Constater la fermeture et le reverrouillage.
5. Vérifier sur la supervision que l'alarme est terminée et a disparu de la liste.
6. Consigner l'événement dans la main courante.

À ne pas faire : inhiber la porte, la passer en mode Libre, actionner le déclencheur d'issue de secours, envoyer une télécommande Unlock « pour voir ».

### Ouverture inattendue (porte forcée)

1. Acquitter l'alarme.
2. Alerter immédiatement le responsable sécurité.
3. Se rendre à la porte, la refermer.
4. Inspecter le ferme-porte et l'état de la porte.
5. Demander l'intervention de la maintenance si un équipement est défaillant.
6. Vérifier le retour à la normale sur la supervision.
7. Consigner l'événement.

### Passage refusé

1. Tester le badge sur le lecteur (LED rouge).
2. Lire le motif du refus dans le journal de supervision (« Passage interdit »).
3. Orienter vers l'accueil / la gestion des badges ; ne jamais ouvrir à distance ni contourner (mode Libre, inhibition, issue de secours).
4. Consigner l'intervention.

## Scénarios livrés

### S0 – Prise en main

Fichier : `S0_TUTORIEL.json` · id `S0_TUTORIEL` · rôle : Stagiaire · départ : `hall` · temps limite 900 s · temps cible 360 s · non noté (prise en main)

Se déplacer, présenter son badge, inspecter les équipements.

Badge : Stagiaire n° 000123 – autorisé

Chronologie :

- t = 1 s : `MESSAGE` (Avancez jusqu'à la porte au fond du hall.)

| # | Objectif | Événement attendu | Condition | Points | Obligatoire |
|---|---|---|---|---|---|
| 1 | Aller jusqu'à la porte contrôlée | `ZONE_ENTERED contenant « door »` | – | 10 | oui |
| 2 | Présenter votre badge au lecteur | `ACCESS_GRANTED contenant « player »` | – | 10 | oui |
| 3 | Entrer dans la zone sécurisée | `ZONE_ENTERED contenant « secure »` | – | 10 | oui |
| 4 | Inspecter le contact d'ouverture | `INSPECTED contenant « contact »` | – | 10 | oui |
| 5 | Inspecter le coffret UTL | `INSPECTED contenant « utl »` | – | 10 | oui |
| 6 | Ressortir avec le bouton poussoir de sortie | `MANUAL_UNLOCK_REQUESTED` | – | 10 | oui |
| 7 | Rejoindre le PC Sécurité | `ZONE_ENTERED contenant « supervision »` | `AFTER:bp` | 10 | oui |
| 8 | Consulter une ligne du journal de supervision | `JOURNAL_CONSULTED` | – | 10 | oui |

Point clé du débriefing : Vous savez maintenant vous déplacer, présenter un badge, inspecter un équipement et lire la supervision.

### S1 – Passage autorisé

Fichier : `S1_ACCES_NORMAL.json` · id `S1_ACCES_NORMAL` · rôle : Technicien contrôle d'accès · départ : `hall` · temps limite 480 s · temps cible 180 s · noté

Cycle complet d'un accès autorisé et lecture des voyants.

Badge : Technicien n° 104578 – autorisé

| # | Objectif | Événement attendu | Condition | Points | Obligatoire |
|---|---|---|---|---|---|
| 1 | Présenter un badge autorisé | `ACCESS_GRANTED contenant « player »` | – | 10 | oui |
| 2 | Ouvrir la porte pendant la temporisation de déverrouillage | `DOOR_OPENED_BY_USER` | `AFTER:badge` | 10 | oui |
| 3 | Entrer dans la zone sécurisée | `ZONE_ENTERED contenant « secure »` | `AFTER:open` | 10 | oui |
| 4 | Laisser la porte se refermer | `DOOR_CLOSED` | `AFTER:enter` | 10 | oui |
| 5 | Constater le reverrouillage | `DOOR_LOCKED` | `AFTER:closed` | 10 | oui |
| 6 | Sortir avec le bouton poussoir (BP) | `MANUAL_UNLOCK_REQUESTED` | `AFTER:locked` | 10 | oui |
| 7 | Revenir dans le hall | `ZONE_ENTERED contenant « hall »` | `AFTER:bp` | 10 | oui |

| Erreur surveillée | Pénalité | Message au stagiaire |
|---|---|---|
| Déclencheur manuel d'issue de secours actionné sans urgence | -10 | Le boîtier vert est réservé aux situations d'urgence : il déverrouille la porte et génère une alarme. |
| Porte tirée alors qu'elle était verrouillée | -5 | Présentez d'abord votre badge : la ventouse maintient la porte verrouillée. |

Quiz (2 questions) :

- Quand la LED verte du lecteur s'éteint-elle après un passage autorisé ? → réponse : « À l'ouverture de la porte, ou à la fin de la temporisation si la porte n'est pas ouverte » (20 pts)
- Quel équipement informe l'automate que la porte est ouverte ? → réponse : « Le contact d'ouverture (I1) » (20 pts)

Point clé du débriefing : Cycle nominal : badge → LED verte → déverrouillage (R1) → ouverture (I1) → fermeture → reverrouillage (I4).

### S2 – Passage refusé

Fichier : `S2_ACCES_REFUSE.json` · id `S2_ACCES_REFUSE` · rôle : Agent de sécurité · départ : `hall` · temps limite 480 s · temps cible 200 s · noté

Diagnostiquer un badge refusé sans contourner le contrôle d'accès.

Badge : M. Martin (visiteur) n° 208311 – refusé (Badge hors plage horaire)

| # | Objectif | Événement attendu | Condition | Points | Obligatoire |
|---|---|---|---|---|---|
| 1 | Tester le badge sur le lecteur | `ACCESS_DENIED contenant « player »` | – | 10 | oui |
| 2 | Rejoindre le PC Sécurité | `ZONE_ENTERED contenant « supervision »` | `AFTER:test` | 10 | oui |
| 3 | Lire le motif du refus dans le journal | `JOURNAL_CONSULTED contenant « Passage interdit »` | – | 10 | oui |
| 4 | Orienter vers la gestion des badges | `CALL_MADE contenant « accueil »` | `AFTER:journal` | 10 | oui |
| 5 | Consigner l'intervention dans la main courante | `REPORT_SUBMITTED` | `AFTER:journal` | 10 | oui |

| Erreur surveillée | Pénalité | Message au stagiaire |
|---|---|---|
| Déclencheur manuel d'issue de secours actionné sans urgence | -10 | Le boîtier vert est réservé aux situations d'urgence : il déverrouille la porte et génère une alarme. |
| Surveillance de la porte inhibée | -10 | Inhiber la porte masque le problème au lieu de le traiter : la cause doit être levée sur place. |
| Porte passée en mode Libre | -10 | Le mode Libre supprime le contrôle d'accès de la porte : ce n'est pas une réponse à une alarme. |
| Porte déverrouillée à distance pour un badge refusé | -10 | Déverrouiller à distance contourne le contrôle d'accès : les droits doivent être corrigés par le gestionnaire. |

Quiz (3 questions) :

- Que signifie la LED rouge du lecteur allumée environ 3 secondes ? → réponse : « Passage interdit » (20 pts)
- La porte est en mode Libre. Que fait le lecteur quand on présente un badge ? → réponse : « Il est inactif » (20 pts)
- Où trouver le motif d'un refus d'accès ? → réponse : « Dans le journal des événements de la supervision » (20 pts)

Point clé du débriefing : Un refus d'accès se diagnostique dans le journal (motif) et se corrige dans la gestion des droits, jamais en ouvrant la porte à distance.

### S3 – Porte ouverte trop longtemps

Fichier : `S3_POTL.json` · id `S3_POTL` · rôle : Opérateur PC Sécurité · départ : `supervision` · temps limite 600 s · temps cible 240 s · noté · POTL 12 s

Traiter une alarme POTL : acquitter, lever le doute, supprimer la cause.

Badge : Opérateur PC n° 300045 – autorisé

Chronologie :

- t = 0.5 s : `MESSAGE` (Surveillez l'écran de supervision.)
- t = 4 s : `NPC_PASS_AND_BLOCK` (Livreur)

| # | Objectif | Événement attendu | Condition | Points | Obligatoire |
|---|---|---|---|---|---|
| 1 | Acquitter l'alarme « porte ouverte trop longtemps » | `ALARM_ACKNOWLEDGED contenant « POTL »` | – | 15 | oui |
| 2 | Se rendre à la porte pour lever le doute | `ZONE_ENTERED contenant « door »` | `AFTER:ack` | 10 | oui |
| 3 | Supprimer la cause de l'alarme | `OBSTACLE_REMOVED` | – | 15 | oui |
| 4 | Constater la fermeture de la porte | `DOOR_CLOSED` | `AFTER:remove` | 10 | oui |
| 5 | Vérifier le retour à la normale sur la supervision | `SUPERVISION_CHECKED` | `AFTER:closed & NO_ALARM_LISTED` | 10 | oui |
| 6 | Consigner l'événement dans la main courante | `REPORT_SUBMITTED` | `AFTER:closed` | 10 | oui |

| Erreur surveillée | Pénalité | Message au stagiaire |
|---|---|---|
| Déclencheur manuel d'issue de secours actionné sans urgence | -10 | Le boîtier vert est réservé aux situations d'urgence : il déverrouille la porte et génère une alarme. |
| Surveillance de la porte inhibée | -10 | Inhiber la porte masque le problème au lieu de le traiter : la cause doit être levée sur place. |
| Porte passée en mode Libre | -10 | Le mode Libre supprime le contrôle d'accès de la porte : ce n'est pas une réponse à une alarme. |
| Tentative de fermer la porte sans retirer l'obstacle | -5 | La porte ne peut pas se fermer : cherchez ce qui la bloque. |
| Télécommande Unlock envoyée sans raison | -5 | Déverrouiller la porte n'a aucun intérêt pour traiter une porte restée ouverte. |

Quiz (3 questions) :

- Une alarme acquittée mais dont la cause est toujours présente s'affiche… → réponse : « En blanc, texte rouge » (20 pts)
- Quand une alarme disparaît-elle de la liste ? → réponse : « Quand elle est à la fois terminée et acquittée » (20 pts)
- Quel signal sonore accompagne une alarme POTL sur la porte ? → réponse : « Le buzzer du lecteur » (20 pts)

Point clé du débriefing : Procédure POTL : acquitter → lever le doute sur place → supprimer la cause → contrôler le retour à la normale → consigner.

### S4 – Ouverture inattendue

Fichier : `S4_OUVERTURE_INATTENDUE.json` · id `S4_OUVERTURE_INATTENDUE` · rôle : Opérateur PC Sécurité · départ : `supervision` · temps limite 600 s · temps cible 300 s · noté · POTL 40 s

Réagir à une ouverture sans autorisation (porte forcée) et alerter.

Badge : Opérateur PC n° 300045 – autorisé

Chronologie :

- t = 0 s : `SET_AUTOCLOSE` (false)
- t = 0.5 s : `MESSAGE` (Surveillez l'écran de supervision.)
- t = 3 s : `NPC_FORCE_DOOR` (70)

| # | Objectif | Événement attendu | Condition | Points | Obligatoire |
|---|---|---|---|---|---|
| 1 | Acquitter l'alarme « ouverture inattendue » | `ALARM_ACKNOWLEDGED contenant « UNEXPECTED »` | – | 15 | oui |
| 2 | Alerter le responsable sécurité | `CALL_MADE contenant « responsable_securite »` | – | 15 | oui |
| 3 | Se rendre à la porte | `ZONE_ENTERED contenant « door »` | `AFTER:ack` | 10 | oui |
| 4 | Refermer la porte | `DOOR_CLOSED` | `AFTER:goto` | 10 | oui |
| 5 | Inspecter le ferme-porte | `INSPECTED contenant « closer »` | `AFTER:goto` | 10 | oui |
| 6 | Demander l'intervention de la maintenance | `CALL_MADE contenant « maintenance »` | `AFTER:closer` | 10 | oui |
| 7 | Vérifier le retour à la normale sur la supervision | `SUPERVISION_CHECKED` | `AFTER:close & NO_ALARM_LISTED` | 10 | oui |
| 8 | Consigner l'événement dans la main courante | `REPORT_SUBMITTED` | `AFTER:close` | 10 | oui |

| Erreur surveillée | Pénalité | Message au stagiaire |
|---|---|---|
| Déclencheur manuel d'issue de secours actionné sans urgence | -10 | Le boîtier vert est réservé aux situations d'urgence : il déverrouille la porte et génère une alarme. |
| Surveillance de la porte inhibée | -10 | Inhiber la porte masque le problème au lieu de le traiter : la cause doit être levée sur place. |
| Porte passée en mode Libre | -10 | Le mode Libre supprime le contrôle d'accès de la porte : ce n'est pas une réponse à une alarme. |
| Télécommande Unlock envoyée pendant l'incident | -10 | Déverrouiller la porte pendant une suspicion d'intrusion aggrave la situation. |

Quiz (2 questions) :

- Quelle propriété de l'objet porte signale une ouverture sans autorisation préalable ? → réponse : « UnexpectedOpening » (20 pts)
- Après une ouverture inattendue, quelle est la priorité ? → réponse : « Alerter et lever le doute sur place » (20 pts)

Point clé du débriefing : Ouverture inattendue : acquitter, alerter, lever le doute, sécuriser, faire réparer la cause matérielle (ferme-porte), contrôler et consigner.

## Référence du format JSON

```json
{
  "id": "S5_MON_SCENARIO",
  "order": 5,
  "title": "S5 – Titre affiché",
  "summary": "Résumé affiché dans le menu",
  "role": "Opérateur PC Sécurité",
  "scored": true,
  "startPoint": "supervision",
  "potlSeconds": 12,
  "badge": { "holder": "Opérateur PC", "number": "300045", "authorized": true, "denyReason": "" },
  "briefing": "Texte du briefing (\n pour un retour à la ligne)",
  "timeLimitSeconds": 600,
  "targetSeconds": 240,
  "endWhenObjectivesDone": true,
  "timeline": [
    { "time": 4, "action": "NPC_PASS_AND_BLOCK", "param": "Livreur" }
  ],
  "objectives": [
    { "id": "ack", "order": 1, "label": "Acquitter l'alarme", "hint": "Aide affichée si les aides sont activées",
      "eventType": "ALARM_ACKNOWLEDGED", "eventDetail": "POTL", "condition": "", "points": 15, "required": true }
  ],
  "mistakes": [
    { "id": "inhibit", "label": "Surveillance inhibée", "eventType": "ALARM_INHIBITED", "eventDetail": "",
      "condition": "", "penalty": 10, "feedback": "Explication affichée au débriefing" }
  ],
  "quiz": [
    { "question": "…", "choices": ["A", "B", "C"], "correctIndex": 1, "explanation": "…", "points": 20 }
  ],
  "debriefNotes": "Message clé affiché au débriefing"
}
```

| Champ | Description |
|---|---|
| `id` | Identifiant unique (utilisé dans les CSV et pour remplacer un scénario embarqué) |
| `order` | Ordre dans le menu |
| `scored` | `false` = exercice de prise en main sans note |
| `startPoint` | `hall`, `supervision`, `secure` ou `door` |
| `potlSeconds` | Temporisation POTL propre au scénario (0 = valeur de `MetAccessConfig.json`) |
| `badge` | Badge remis au stagiaire ; `authorized: false` + `denyReason` pour un refus |
| `timeLimitSeconds` | Fin automatique de l'exercice |
| `targetSeconds` | Durée de référence affichée au débriefing et dans le CSV |
| `endWhenObjectivesDone` | Fin automatique 2,5 s après le dernier objectif obligatoire |

Actions de chronologie :

| Action | Paramètre | Effet |
|---|---|---|
| `MESSAGE` | texte | Affiche un message sur le panneau de mission |
| `NPC_PASS_AND_BLOCK` | nom du PNJ | Le PNJ badge, passe et pose un carton qui bloque la porte ouverte (→ POTL) |
| `NPC_FORCE_DOOR` | angle d'ouverture (°) | Le PNJ force la porte sans badge (→ ouverture inattendue) |
| `PLACE_OBSTACLE` | – | Pose le carton dans l'embrasure et laisse la porte entrouverte |
| `SET_AUTOCLOSE` | `true` / `false` | Active / désactive le ferme-porte (simule une panne) |
| `SET_MODE` | `Controle` / `Libre` / `Bloque` | Change le mode de la porte |

Conditions (combinables avec `&`, par exemple `AFTER:closed & NO_ALARM_LISTED`) :

| Condition | Vraie si |
|---|---|
| `ALARM_ACTIVE` / `NO_ALARM_ACTIVE` | Au moins une / aucune alarme en cours |
| `NO_ALARM_LISTED` | La liste d'alarmes de la supervision est vide |
| `ALARM_UNACK` | Au moins une alarme non acquittée |
| `DOOR_OPEN` / `DOOR_CLOSED` / `DOOR_BLOCKED` | État de la porte (bloquée = obstacle présent) |
| `AFTER:<id>` / `BEFORE:<id>` | L'objectif `<id>` est déjà / pas encore validé |

Types d'événements utilisables : voir le tableau « Événements métier » de `02_ARCHITECTURE.md`. `eventDetail` est une recherche « contient », insensible à la casse.

## Ajouter un scénario

1. Copier un fichier existant, changer `id`, `order`, `title`.
2. Option A (embarqué) : le placer dans `Assets/MetAccess/Resources/Scenarios/`, régénérer l'APK.
3. Option B (sans recompiler) : le pousser sur le casque dans `/sdcard/Android/data/fr.processi.metaccess/files/MetAccessScenarios/` (voir `04_DEPLOIEMENT_SIDEQUEST.md`, section 7).
4. Valider la syntaxe JSON (par exemple avec un éditeur comme VS Code) : un fichier invalide est ignoré et signalé dans `adb logcat -s Unity`.
