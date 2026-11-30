using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProcessI.MetAccess.EditorTools
{
    /// <summary>
    /// Génération de l'APK pour installation directe (SideQuest / adb), sans publication sur le Store.
    /// Utilisable depuis le menu « MetAccess » ou en ligne de commande :
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod ProcessI.MetAccess.EditorTools.MetAccessBuild.BuildFromCommandLine
    /// </summary>
    public static class MetAccessBuild
    {
        public const string OutputFolder = "Builds";

        public static string ApkPath => Path.Combine(OutputFolder, "MetAccess-" + MetAccessProjectSetup.Version + ".apk");

        [MenuItem("MetAccess/3. Générer l'APK Meta Quest", priority = 3)]
        public static void MenuBuild()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("MetAccess", "Le module « Android Build Support » (avec OpenJDK et Android SDK & NDK Tools) n'est pas installé.\n\nUnity Hub > Installs > roue crantée > Add modules.", "OK");
                return;
            }
            bool ok = Build(false, out string message);
            if (ok)
            {
                if (EditorUtility.DisplayDialog("MetAccess – APK généré", message + "\n\nInstallez-le avec SideQuest (« Install APK file from folder ») ou Tools/install_apk.bat.", "Ouvrir le dossier", "Fermer"))
                    EditorUtility.RevealInFinder(Path.GetFullPath(ApkPath));
            }
            else EditorUtility.DisplayDialog("MetAccess – échec du build", message, "OK");
        }

        [MenuItem("MetAccess/3b. Générer l'APK (Development Build, logs)", priority = 4)]
        public static void MenuBuildDev()
        {
            bool ok = Build(true, out string message);
            EditorUtility.DisplayDialog(ok ? "MetAccess – APK (dev) généré" : "MetAccess – échec du build", message, "OK");
        }

        [MenuItem("MetAccess/5. Ouvrir le dossier Builds", priority = 21)]
        public static void MenuOpenBuilds()
        {
            Directory.CreateDirectory(OutputFolder);
            EditorUtility.RevealInFinder(Path.GetFullPath(OutputFolder) + Path.DirectorySeparatorChar);
        }

        public static bool Build(bool development, out string message)
        {
            MetAccessProjectSetup.ConfigureAll(false);
#if !ENABLE_INPUT_SYSTEM
            message = "L'Input System n'est pas encore actif dans l'éditeur (suivi du casque et des manettes impossible).\n" +
                      "Redémarrez Unity (File > Exit puis rouvrir le projet) et relancez « MetAccess > 3. Générer l'APK ».\n" +
                      "En ligne de commande : relancez simplement Tools/build_apk.bat (le réglage vient d'être enregistré).";
            Debug.LogError("[MetAccess] " + message);
            return false;
#else
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            Directory.CreateDirectory(OutputFolder);
            string path = development ? Path.Combine(OutputFolder, "MetAccess-" + MetAccessProjectSetup.Version + "-dev.apk") : ApkPath;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { MetAccessProjectSetup.ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? (BuildOptions.Development | BuildOptions.AllowDebugging) : BuildOptions.None,
            };
            EditorUserBuildSettings.buildAppBundle = false;

            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            if (s.result == BuildResult.Succeeded)
            {
                message = "APK : " + Path.GetFullPath(path) + "\nTaille : " + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " Mo\nDurée : " + s.totalTime.ToString(@"mm\:ss");
                Debug.Log("[MetAccess] " + message);
                return true;
            }
            message = "Résultat : " + s.result + " – " + s.totalErrors + " erreur(s). Consultez la Console Unity (et Editor.log).";
            Debug.LogError("[MetAccess] " + message);
            return false;
#endif
        }

        /// <summary>Point d'entrée pour -executeMethod (intégration continue ou Tools/build_apk.bat).</summary>
        public static void BuildFromCommandLine()
        {
            bool dev = Array.IndexOf(Environment.GetCommandLineArgs(), "-metaccessDev") >= 0;
            bool ok = Build(dev, out string message);
            Console.WriteLine("[MetAccess] " + message);
            EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
