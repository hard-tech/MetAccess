# 01 – Cahier des charges MetAccess

Simulateur de formation en réalité virtuelle au diagnostic et au traitement des alarmes d'une porte contrôlée (contrôle d'accès type MICRO-SESAME / UTL TIL Technologies), sur Meta Quest 2.

| Élément | Valeur |
|---|---|
| Projet | MetAccess v1.0.0 |
| Maître d'ouvrage | Process-i |
| Matériel cible | Meta Quest 2 (compatible Quest 3 / 3S / Pro sans modification) |
| Moteur | Unity 6.3 LTS (6000.3.29f1), OpenXR 1.19.0, Input System 1.20.1 |
| Distribution | APK installé hors store (SideQuest ou adb), aucune publication sur le Meta Horizon Store |
| Fonctionnement | 100 % local, hors ligne, aucun compte ni serveur requis |

## 1. Contexte et objectifs

Les techniciens et opérateurs de PC Sécurité doivent savoir interpréter les états d'une porte contrôlée (ouverte, verrouillée, porte ouverte trop longtemps, ouverture inattendue, issue de secours déclenchée) et appliquer la bonne procédure sans dégrader la sécurité du site (pas d'inhibition, pas de mode Libre, pas de déverrouillage à distance injustifié).

Les comportements modélisés s'appuient sur la documentation publique de TIL Technologies : propriétés de l'objet porte (Opened, Locked, ManualUnlockRequested, OpenedTooLong, UnexpectedOpening, EmergencyDoorReleasedPressed), câblage type R1 / I1 / I2 / I3 / I4, modes Libre / Contrôlé / Bloqué, LED verte et rouge du lecteur et buzzer sur alarme POTL ([TIL Technologies – Câblage de l'objet porte](https://support.til-technologies.fr/attachments/download/39453/Cablage_objet_porte_fr.pdf), [wiki MICRO-SESAME](https://support.til-technologies.fr/projects/til-technologies/wiki/MICRO-SESAME)).

Objectifs pédagogiques :

1. Identifier les équipements d'une porte contrôlée et leur rôle (lecteur, ventouse, contact, BP de sortie, déclencheur manuel, ferme-porte, coffret UTL).
2. Comprendre le cycle d'un accès autorisé et d'un accès refusé.
3. Traiter une alarme « porte ouverte trop longtemps » (POTL) : acquitter, lever le doute sur place, supprimer la cause, vérifier le retour à la normale, consigner.
4. Traiter une « ouverture inattendue » (porte forcée) : acquitter, alerter, constater, diagnostiquer le ferme-porte, demander la maintenance, consigner.
5. Acquérir les bons réflexes (ne jamais inhiber, ne pas passer en mode Libre, ne pas actionner le déclencheur d'issue de secours sans urgence).

Hors périmètre v1 : connexion à un vrai serveur MICRO-SESAME, multi-joueur, suivi des mains, LMS/SCORM, avatars animés réalistes.

## 2. Utilisateurs

| Profil | Besoin |
|---|---|
| Stagiaire (technicien, opérateur PC Sécurité, agent d'accueil) | Réaliser les exercices seul dans le casque, avec aides optionnelles |
| Formateur | Lancer la session, suivre, récupérer les résultats (CSV) pour le débriefing |
| Intégrateur Process-i | Modifier les scénarios (JSON), regénérer l'APK, déployer |

## 3. Exigences fonctionnelles

| ID | Exigence | Priorité |
|---|---|---|
| F01 | Environnement 3D : hall d'accueil, porte contrôlée, zone sécurisée avec coffret UTL, PC Sécurité sans vue directe sur la porte | Must |
| F02 | Porte simulée : ventouse, contact d'ouverture, temporisation de déverrouillage, temporisation POTL, ferme-porte, modes Libre / Contrôlé / Bloqué | Must |
| F03 | Lecteur de badge : LED verte (autorisé), LED rouge 3 s (refusé), buzzer pendant l'alarme POTL, lecteur inactif en Libre / Bloqué | Must |
| F04 | BP de sortie et déclencheur manuel d'issue de secours (avec alarme et réarmement) | Must |
| F05 | Poste de supervision : synoptique des 8 propriétés, alarmes avec code couleur, acquittement, journal d'événements, télécommandes (Unlock, modes, inhibition) | Must |
| F06 | Téléphone / main courante : appel d'un contact, consignation d'un événement | Must |
| F07 | Moteur de scénarios piloté par fichiers JSON (objectifs ordonnés, conditions, erreurs pénalisées, quiz, chronologie d'actions) | Must |
| F08 | 5 scénarios livrés : S0 Prise en main, S1 Passage autorisé, S2 Passage refusé, S3 POTL, S4 Ouverture inattendue | Must |
| F09 | Panneau de mission au poignet : objectif courant, chronomètre, aide, terminer / abandonner | Must |
| F10 | Débriefing : score, verdict, objectifs manqués, erreurs commises, corrigé du quiz | Must |
| F11 | Journalisation locale CSV (sessions.csv + un fichier d'événements par exercice) | Must |
| F12 | Info-bulles pédagogiques sur chaque équipement (inspection) | Should |
| F13 | Mode PC (clavier / souris) pour tester sans casque dans l'éditeur Unity ou en build Windows | Should |
| F14 | Surcharge de la configuration et ajout de scénarios sur le casque sans recompiler | Could |

## 4. Exigences non fonctionnelles

| ID | Exigence |
|---|---|
| NF01 | 72 Hz stables sur Quest 2 (géométrie procédurale légère, pas d'ombres temps réel, éclairage simple, MSAA 4x) |
| NF02 | Confort : téléportation + rotation par crans de 45°, déplacement continu optionnel, aucune accélération imposée |
| NF03 | Application entièrement en français, textes lisibles à 1 m (canvas monde) |
| NF04 | Aucune donnée personnelle : participants identifiés par un libellé anonyme (VR-01, VR-02, …) |
| NF05 | Fonctionnement hors ligne, aucune télémétrie, aucune dépendance réseau |
| NF06 | Projet « clé en main » : configuration automatique du projet Unity par script éditeur, génération de l'APK en un clic |
| NF07 | Maintenabilité : scénarios et textes des équipements modifiables sans toucher au code |

## 5. Choix techniques

| Sujet | Choix | Justification |
|---|---|---|
| Moteur | Unity 6.3 LTS | Version LTS supportée, cible Android/Quest native |
| Runtime XR | OpenXR + feature « Meta Quest Support » | Standard ouvert, recommandé par Unity pour Quest ([Unity OpenXR – Meta Quest Support](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.19/manual/features/metaquest.html)) |
| Entrées | Input System + profil « Oculus Touch Controller » | Actions créées par code, aucun asset à configurer |
| Interactions | Couche légère maison (rayon laser + gâchette) | Pas de dépendance à XR Interaction Toolkit, moins de configuration, comportement maîtrisé |
| Rendu | Built-in Render Pipeline, Linear, Vulkan | Simple et performant pour une scène procédurale |
| Scène | Une scène unique `Main.unity`, décor généré par code | Aucun asset binaire à maintenir, diff Git lisible, pas de références cassées |
| Données | JSON dans `Resources` | Modifiable par un non-développeur |

## 6. Contraintes et risques

| Risque | Impact | Mesure |
|---|---|---|
| Fin de vie du Quest 2 : Horizon OS v2.13 est la dernière version (déployée d'ici mars 2027), correctifs de sécurité jusqu'à fin 2027 ([Meta Horizon OS Developers](https://developers.meta.com/vr/resources/quest-2-quest-pro-legacy-support/)) | Moyen | Code OpenXR standard, l'APK fonctionne aussi sur Quest 3 / 3S ; prévoir le renouvellement du parc |
| Licence Unity : un client « Industry » dont les finances totales dépassent 1 M USD doit utiliser Unity Industry ([Unity Support](https://support.unity.com/hc/en-us/articles/28114350573460-Which-Unity-Editor-license-should-I-use-purchase)) | Élevé (juridique) | Vérifier le plan Unity de Process-i avant tout usage en production |
| Mode développeur requis pour installer un APK hors store ([Meta – Configuration de l'appareil](https://developers.meta.com/vr/documentation/native/android/mobile-device-setup/?locale=fr_FR)) | Faible | Procédure détaillée dans `04_DEPLOIEMENT_SIDEQUEST.md` |
| Projet non encore testé sur casque réel | Moyen | Recette `07_RECETTE.md` à dérouler à la première génération |

## 7. Livrables

- Projet Unity complet (scripts runtime et éditeur, données JSON, manifest de paquets).
- Menu Unity `MetAccess` : configuration automatique, génération APK, vérification.
- Scripts Windows `Tools/` : génération en ligne de commande, installation adb, récupération des journaux.
- Documentation `docs/01` à `docs/07` et `README.md`.

## 8. Critères d'acceptation

1. Le projet s'ouvre dans Unity 6000.3.29f1, se configure via `MetAccess > 1. Configurer le projet Meta Quest`, et `MetAccess > 4. Vérifier la configuration` affiche uniquement des `[OK]`.
2. `MetAccess > 3. Générer l'APK Meta Quest` produit `Builds/MetAccess-1.0.0.apk`.
3. L'APK s'installe via SideQuest et apparaît dans la bibliothèque du casque, rubrique « Sources inconnues ».
4. Les 5 scénarios sont jouables de bout en bout ; le débriefing s'affiche ; une ligne est ajoutée dans `sessions.csv`.
5. Les cas de la recette `07_RECETTE.md` sont conformes.
