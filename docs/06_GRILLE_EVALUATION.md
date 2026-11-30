# 06 – Grille d'évaluation

## Calcul du score

Pour chaque exercice noté :

\[
\text{score} = \frac{\text{points objectifs obtenus} + \text{points quiz} - \text{pénalités}}{\text{points objectifs max} + \text{points quiz max}} \times 100
\]

borné entre 0 et 100 %, avec :

- Objectifs : points définis par objectif (10 à 15 dans les scénarios livrés).
- Quiz : 20 points par question (après l'exercice).
- Pénalités :
  - erreur de procédure surveillée (`mistakes`) : pénalité propre à l'erreur (5 ou 10), comptée une seule fois par exercice ;
  - erreur d'ordre : -5 chaque fois qu'un objectif est validé alors qu'un objectif obligatoire de rang inférieur n'est pas encore fait (l'objectif est marqué « hors ordre »).

## Verdict

| Verdict | Règle |
|---|---|
| Maîtrisé | Score ≥ 80 % et tous les objectifs obligatoires réalisés |
| À consolider | Score ≥ 50 % (ou ≥ 80 % avec un objectif obligatoire manquant) |
| Non acquis | Score < 50 % |
| Prise en main réussie / incomplète | Exercice S0 (non noté) : selon que tous les objectifs obligatoires sont faits |

Fin d'exercice : objectifs terminés, temps limite atteint, bouton « Terminer » (le score porte sur ce qui a été fait), ou « Abandonner » (confirmation dans les 3 s ; fin enregistrée « Abandon »).

## Débriefing affiché dans le casque

- Score, verdict, durée comparée au temps cible.
- Liste des objectifs : `[OK]` avec l'heure de réalisation (et « hors ordre » le cas échéant) ou `[--]` manquant.
- Erreurs commises avec explication.
- Corrigé du quiz.
- Boutons : Menu, Recommencer, Exercice suivant.

## Fichier sessions.csv

Une ligne par exercice, séparateur `;`, encodage UTF-8 avec BOM (ouverture directe dans Excel).

| Colonne | Contenu |
|---|---|
| `date`, `heure` | Horodatage du début de l'exercice |
| `participant` | Libellé anonyme `<groupLabel>-NN` (ex. `VR-07`), choisi avec les boutons – / + du menu (mémorisé entre les lancements) |
| `groupe` | `groupLabel` de la configuration |
| `scenario_id`, `scenario` | Identifiant et titre |
| `mode` | `VR` ou `PC` |
| `aides` | Aides activées (`oui` / `non`) |
| `duree_s`, `duree_cible_s` | Durée réelle et cible |
| `score_pct`, `verdict`, `fin` | Résultat et motif de fin |
| `objectifs_ok`, `objectifs_total`, `obligatoires_manquants` | Bilan des objectifs |
| `erreurs`, `erreurs_ordre` | Nombre d'erreurs de procédure et d'ordre |
| `quiz_ok`, `quiz_total` | Bonnes réponses au quiz |
| `points`, `points_max` | Points bruts |
| `fichier_evenements` | Nom du CSV détaillé associé |

Le fichier `events_<date>_<participant>_<scenario>.csv` contient la chronologie horodatée (temps depuis le début, type, détail) : utile pour rejouer le raisonnement du stagiaire lors du débriefing.

## Grille formateur (observation complémentaire)

| Critère | Acquis | En cours | Non acquis |
|---|---|---|---|
| Identifie les équipements de la porte et leur câblage (R1, I1 à I4) | | | |
| Interprète les voyants du lecteur (vert, rouge, buzzer) | | | |
| Lit correctement le synoptique (8 propriétés) | | | |
| Acquitte sans confondre acquittement et fin d'alarme | | | |
| Lève le doute sur place avant toute action à distance | | | |
| Ne contourne jamais la sécurité (inhibition, mode Libre, issue de secours, Unlock) | | | |
| Alerte les bons interlocuteurs | | | |
| Consigne systématiquement l'événement | | | |

Seuils indicatifs de validation du parcours : S1 à S4 au verdict « Maîtrisé », dont S3 et S4 sans aucune erreur de procédure.
