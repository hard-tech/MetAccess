# 07 – Cahier de recette

À dérouler lors de la première génération, puis à chaque nouvelle version. Cocher Conforme (C) / Non conforme (NC) et noter les remarques.

Version testée : ________  Date : ________  Casque / version Horizon OS : ________  Testeur : ________

## A. Projet et build

| ID | Étape | Résultat attendu | C / NC |
|---|---|---|---|
| A1 | Ouvrir le projet dans Unity 6000.3.29f1 | Import sans erreur de compilation dans la Console | |
| A2 | Accepter « Configurer maintenant » à la première ouverture | Rapport de configuration affiché, plateforme Android active | |
| A3 | Redémarrer Unity si demandé | Plus d'avertissement Input System | |
| A4 | `MetAccess > 4. Vérifier la configuration` | Tous les points `[OK]` | |
| A5 | Play dans l'éditeur (mode PC) | Hall affiché, menu des exercices visible, déplacement ZQSD/WASD | |
| A6 | `MetAccess > 3. Générer l'APK Meta Quest` | `Builds/MetAccess-1.0.0.apk` créé, message de succès | |
| A7 | `Tools\build_apk.bat` | APK créé, `Builds/build.log` sans erreur | |

## B. Installation

| ID | Étape | Résultat attendu | C / NC |
|---|---|---|---|
| B1 | Brancher le casque, accepter le débogage USB | SideQuest au vert | |
| B2 | Installer l'APK via « Install APK file from folder » | Succès dans SideQuest | |
| B3 | Bibliothèque > Sources inconnues | MetAccess présent | |
| B4 | Lancer l'application | Démarrage en immersion (pas de fenêtre 2D), menu devant soi | |
| B5 | Réinstaller avec `adb install -r` | Les journaux précédents sont conservés | |

## C. Interactions VR

| ID | Étape | Résultat attendu | C / NC |
|---|---|---|---|
| C1 | Bouger la tête et les manettes | Suivi fluide, manettes visibles aux bonnes positions | |
| C2 | Viser un bouton du menu et appuyer sur la gâchette droite | Rayon vert au survol, action exécutée | |
| C3 | Joystick droit vers l'avant puis relâcher | Arc de téléportation, déplacement à l'endroit visé (sols uniquement) | |
| C4 | Joystick droit gauche / droite | Rotation de 45° par cran | |
| C5 | Joystick gauche | Déplacement continu, bloqué par les murs | |
| C6 | Approcher le badge (main gauche) du lecteur | Présentation du badge, LED verte ou rouge | |
| C7 | Bouton Menu gauche ou B | Panneau de session (pause / reprise) | |
| C8 | Viser un équipement | Info-bulle avec le nom et le rôle | |
| C9 | Lire l'écran de supervision à 1 m | Textes nets et lisibles | |
| C10 | Fréquence d'affichage (`adb logcat` / OVR Metrics Tool) | 72 images/s stables | |

## D. Simulation de la porte

| ID | Étape | Résultat attendu | C / NC |
|---|---|---|---|
| D1 | Badge autorisé | LED verte, porte déverrouillée pendant `unlockSeconds`, journal « Passage autorisé » | |
| D2 | Ouvrir puis laisser la porte | Fermeture par le ferme-porte, reverrouillage, propriété Locked à 1 | |
| D3 | Badge refusé (S2) | LED rouge 3 s, journal « Passage interdit » avec motif | |
| D4 | Porte maintenue ouverte au-delà de la temporisation | Alarme POTL, buzzer du lecteur, ligne d'alarme sur la supervision | |
| D5 | Ouvrir sans badge (PNJ en S4) | Alarme « ouverture inattendue » | |
| D6 | Déclencheur manuel | Déverrouillage + alarme issue de secours ; réarmement possible | |
| D7 | Modes Libre / Bloqué | Lecteur inactif, synoptique mis à jour | |
| D8 | Acquitter une alarme active | État « acquittée », reste listée tant que la cause persiste | |
| D9 | Supprimer la cause | Alarme terminée puis retirée de la liste | |

## E. Scénarios

| ID | Scénario | Résultat attendu | C / NC |
|---|---|---|---|
| E1 | S0 Prise en main | 8 objectifs validables, verdict « Prise en main réussie » | |
| E2 | S1 Passage autorisé | Parcours sans erreur → « Maîtrisé » | |
| E3 | S2 Passage refusé | Mode Libre déclenche l'erreur « Porte passée en mode Libre » au débriefing | |
| E4 | S3 POTL | Le livreur bloque la porte vers t = 4 s, alarme vers t = 16 s, procédure complète → « Maîtrisé » | |
| E5 | S4 Ouverture inattendue | Porte forcée vers t = 3 s, ferme-porte inactif, procédure complète → « Maîtrisé » | |
| E6 | Objectif réalisé dans le désordre | Mention « hors ordre », -5 points | |
| E7 | Abandon | Double appui requis en moins de 3 s ; fin « Abandon » dans le CSV | |
| E8 | Temps limite | Fin automatique, débriefing affiché | |
| E9 | Recommencer / Exercice suivant | Monde remis à zéro (porte, alarmes, journal, PNJ, carton) | |

## F. Données

| ID | Étape | Résultat attendu | C / NC |
|---|---|---|---|
| F1 | `Tools\pull_logs.bat` | `sessions.csv` et `events_*.csv` copiés | |
| F2 | Ouvrir `sessions.csv` dans Excel | Colonnes séparées, accents corrects | |
| F3 | Pousser un `MetAccessConfig.json` modifié (ex. `potlSeconds: 8`) | Valeur prise en compte après relance | |
| F4 | Pousser un scénario dans `MetAccessScenarios/` | Scénario visible dans le menu | |
| F5 | Mode avion, aucune connexion | Application pleinement fonctionnelle | |

## Réserves / remarques

_____________________________________________________________________________

Décision : ☐ Recette prononcée  ☐ Recette avec réserves  ☐ Refusée      Signature : __________
