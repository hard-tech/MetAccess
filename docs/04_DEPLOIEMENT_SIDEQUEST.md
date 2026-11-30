# 04 – Guide de génération de l'APK et de déploiement SideQuest

Objectif : produire `MetAccess-1.0.0.apk` et l'installer directement sur un Meta Quest 2 avec SideQuest (ou adb), sans aucune publication sur un store.

## 1. Prérequis

### Poste de développement (Windows 10/11 recommandé, macOS possible)

1. Installer [Unity Hub](https://unity.com/download).
2. Installer l'éditeur Unity 6000.3.29f1 (Unity 6.3 LTS) avec les modules :
   - Android Build Support
   - OpenJDK
   - Android SDK & NDK Tools
   - (optionnel) Windows Build Support (IL2CPP) pour un build PC de démonstration
   Depuis Unity Hub : Installs > Install Editor > Archive, ou lien direct `unityhub://6000.3.29f1/96d2fe17529c`. Une version 6000.3.x plus récente fonctionne aussi : Unity proposera de mettre à jour le projet.
3. Vérifier la licence Unity : un client industriel dont les finances totales dépassent 1 M USD doit utiliser Unity Industry ([Unity Support](https://support.unity.com/hc/en-us/articles/28114350573460-Which-Unity-Editor-license-should-I-use-purchase), [Unity – Conformité des licences](https://unity.com/fr/pages/license-compliance)).
4. Installer [SideQuest](https://sidequestvr.com/setup) (version « Advanced Installer » pour PC).
5. Windows uniquement : installer les [pilotes ADB Meta](https://developers.meta.com/horizon/downloads/package/oculus-adb-drivers/) si le casque n'est pas reconnu.
6. Un câble USB-C capable de transférer des données (pas seulement de charger).

### Casque Meta Quest 2

1. Créer (une seule fois) une organisation développeur sur le compte Meta associé au casque, sur [developers.meta.com](https://developers.meta.com/horizon/).
2. Activer le mode développeur depuis l'application mobile Meta Horizon : icône du casque > sélectionner le casque > Paramètres du casque > Mode développeur > activer ([Meta – Configuration de l'appareil](https://developers.meta.com/vr/documentation/native/android/mobile-device-setup/?locale=fr_FR)).
3. Redémarrer le casque.

## 2. Ouvrir et configurer le projet (une seule fois)

1. Récupérer le projet (clone Git ou archive ZIP décompressée) dans un chemin court sans accents, par exemple `C:\Dev\MetAccess`.
2. Unity Hub > Projects > Add > Add project from disk > sélectionner le dossier `MetAccess`.
3. Ouvrir le projet avec 6000.3.29f1. Le premier import télécharge les paquets (OpenXR, Input System, XR Management) : compter quelques minutes.
4. Si Unity demande « Enable the new input backends? » ou propose un redémarrage pour l'Input System : accepter.
5. La fenêtre « MetAccess – première ouverture » s'affiche : cliquer sur « Configurer maintenant ». Sinon : menu `MetAccess > 1. Configurer le projet Meta Quest`.
6. Le script configure Android, OpenXR, Meta Quest Support, la scène, et bascule la plateforme sur Android. S'il demande de redémarrer Unity (activation de l'Input System), accepter.
7. Après redémarrage : `MetAccess > 4. Vérifier la configuration`. Tous les points doivent être `[OK]`.
8. (Facultatif) Edit > Project Settings > XR Plug-in Management > OpenXR > onglet Android : vérifier qu'aucune icône d'avertissement rouge n'apparaît dans « Project Validation » ; cliquer sur « Fix All » si besoin.

Test rapide sans casque : ouvrir `Assets/MetAccess/Scenes/Main.unity` et appuyer sur Play. Le mode PC démarre (ZQSD/WASD, clic droit maintenu pour regarder, clic gauche ou E pour interagir, H pour l'aide).

## 3. Générer l'APK

Méthode 1 – depuis Unity :

- `MetAccess > 3. Générer l'APK Meta Quest` → `Builds/MetAccess-1.0.0.apk`
- `MetAccess > 3b. Générer l'APK (Development Build)` → `Builds/MetAccess-1.0.0-dev.apk` (journaux détaillés, profiler)
- `MetAccess > 5. Ouvrir le dossier Builds`

Le premier build IL2CPP prend 10 à 20 minutes ; les suivants sont beaucoup plus rapides.

Méthode 2 – en ligne de commande (Windows) : `Tools\build_apk.bat` (modifier la variable `UNITY_EXE` en tête de fichier si Unity n'est pas installé à l'emplacement par défaut). Équivalent :

```
"C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe" -batchmode -quit -projectPath "C:\Dev\MetAccess" -buildTarget Android -executeMethod ProcessI.MetAccess.EditorTools.MetAccessBuild.BuildFromCommandLine -logFile Builds\build.log
```

Ajouter `-metaccessDev` pour un Development Build. Si le projet n'a jamais été ouvert, ouvrir d'abord Unity une fois en mode graphique pour exécuter la configuration et le redémarrage.

## 4. Installer l'APK avec SideQuest

1. Allumer le casque, le brancher au PC en USB-C.
2. Dans le casque, accepter « Autoriser le débogage USB ? » en cochant « Toujours autoriser depuis cet ordinateur ».
3. Lancer SideQuest : le voyant en haut à gauche doit être vert. S'il est orange, remettre le casque et accepter l'invite de débogage USB.
4. Cliquer sur l'icône « Install APK file from folder » (boîte avec une flèche, en haut à droite) et choisir `Builds/MetAccess-1.0.0.apk`, ou glisser-déposer l'APK dans la fenêtre SideQuest ([Virtualware – installer un APK sur Meta Quest](https://support.virtualwareco.com/help/en-us/71-devices/230-headsets-meta-quest-how-to-install-custom-apk)).
5. Attendre le message de succès dans la file des tâches de SideQuest.

Alternative sans SideQuest : `Tools\install_apk.bat` ou directement :

```
adb devices
adb install -r Builds\MetAccess-1.0.0.apk
```

L'option `-r` réinstalle par-dessus une version existante en conservant les données (journaux CSV).

## 5. Lancer l'application dans le casque

1. Ouvrir la Bibliothèque d'applications.
2. Dans le filtre en haut à droite, choisir « Sources inconnues » (Unknown Sources) ([Brown University – SideQuest](https://www.vrwiki.cs.brown.edu/vr-development-software/sidequest/sideloading-apks-using-sidequest)).
3. Lancer « MetAccess ».
4. Recommandé : définir la limite de la zone de jeu en mode « Stationnaire » ou une petite zone « Roomscale » ; tout se fait par téléportation.

## 6. Récupérer les résultats

Les fichiers sont écrits dans `/sdcard/Android/data/fr.processi.metaccess/files/MetAccessLogs/` :

- `sessions.csv` : une ligne par exercice (séparateur `;`, UTF-8 avec BOM, ouvrable directement dans Excel).
- `events_<date>_<participant>_<scenario>.csv` : chronologie détaillée de chaque exercice.

Récupération :

- SideQuest : icône « Manage files on the headset » > `Android/data/fr.processi.metaccess/files/MetAccessLogs` > télécharger.
- Script : `Tools\pull_logs.bat` (copie dans `Logs_Quest\<date>`).
- adb : `adb pull /sdcard/Android/data/fr.processi.metaccess/files/MetAccessLogs .`

## 7. Modifier la configuration ou les scénarios sans recompiler

L'application lit au démarrage, s'ils existent :

- `/sdcard/Android/data/fr.processi.metaccess/files/MetAccessConfig.json` : remplace les valeurs de la configuration embarquée (champs absents = valeur embarquée).
- `/sdcard/Android/data/fr.processi.metaccess/files/MetAccessScenarios/*.json` : scénarios supplémentaires ; un fichier avec le même `id` qu'un scénario embarqué le remplace.

```
adb push MetAccessConfig.json /sdcard/Android/data/fr.processi.metaccess/files/
adb shell mkdir -p /sdcard/Android/data/fr.processi.metaccess/files/MetAccessScenarios
adb push S5_MON_SCENARIO.json /sdcard/Android/data/fr.processi.metaccess/files/MetAccessScenarios/
```

Relancer l'application pour prendre en compte les fichiers.

## 8. Mise à jour, désinstallation, numéro de version

- Nouvelle version : augmenter `bundleVersion` et `Bundle Version Code` (Edit > Project Settings > Player > Android) ou modifier les constantes `Version` / `VersionCode` en tête de `MetAccessProjectSetup.cs` puis relancer la configuration ; régénérer et réinstaller avec `adb install -r`.
- Désinstallation : SideQuest > « Currently Installed Apps » > MetAccess > Uninstall, ou `adb uninstall fr.processi.metaccess` (supprime aussi les journaux : les récupérer avant).

## 9. Dépannage

| Symptôme | Cause probable | Solution |
|---|---|---|
| SideQuest reste orange / « unauthorized » | Débogage USB non accepté | Remettre le casque, accepter l'invite ; débrancher / rebrancher |
| Casque non détecté (Windows) | Pilote ADB absent ou câble de charge seule | Installer les pilotes ADB Meta, changer de câble |
| `INSTALL_FAILED_UPDATE_INCOMPATIBLE` | APK signé avec une autre clé (autre PC) | `adb uninstall fr.processi.metaccess` puis réinstaller |
| `INSTALL_FAILED_OLDER_SDK` | Casque pas à jour | Mettre à jour Horizon OS |
| L'application s'affiche en écran plat 2D | OpenXR / Meta Quest Support non activés pour Android | `MetAccess > 4. Vérifier la configuration`, puis `1. Configurer` |
| Manettes sans effet | Profil Oculus Touch non activé ou Input System inactif | Relancer la configuration et redémarrer Unity |
| « Input System inactif » au build | Unity pas redémarré après configuration | Redémarrer Unity puis relancer le build |
| Textes roses ou invisibles | Shaders retirés du build | Relancer la configuration (shaders toujours inclus) |
| Build Gradle en échec | SDK/NDK/JDK absents | Réinstaller les modules Android depuis Unity Hub ; Edit > Preferences > External Tools : cocher les chemins recommandés |
| Image saccadée | Development Build ou autre application en arrière-plan | Utiliser l'APK non-dev, redémarrer le casque |

Journaux Unity du casque : `adb logcat -s Unity` (les messages de l'application commencent par `[MetAccess]`).

## 10. Note sur le cycle de vie du Quest 2

Meta indique qu'Horizon OS v2.13 sera la dernière version pour Quest 2 et Quest Pro (déploiement complet d'ici mars 2027), avec des correctifs de sécurité jusqu'à fin 2027, et que les applications compatibles continuent de fonctionner ([Meta Horizon OS Developers](https://developers.meta.com/vr/resources/quest-2-quest-pro-legacy-support/)). L'APK MetAccess, basé sur OpenXR standard, s'installe de la même façon sur Quest 3 et Quest 3S.
