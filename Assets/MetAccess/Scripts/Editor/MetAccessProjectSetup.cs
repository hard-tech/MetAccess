using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace ProcessI.MetAccess.EditorTools
{
    /// <summary>
    /// Configuration automatique du projet pour Meta Quest 2 (Android + OpenXR).
    /// Exécutée une première fois à l'ouverture du projet, puis disponible dans le menu « MetAccess ».
    /// </summary>
    [InitializeOnLoad]
    public static class MetAccessProjectSetup
    {
        public const string CompanyName = "Process-i";
        public const string ProductName = "MetAccess";
        public const string PackageId = "fr.processi.metaccess";
        public const string Version = "1.0.0";
        public const int VersionCode = 1;
        public const string ScenePath = "Assets/MetAccess/Scenes/Main.unity";
        const string MarkerPath = "ProjectSettings/MetAccess.setup.json";
        const string OpenXRLoaderType = "UnityEngine.XR.OpenXR.OpenXRLoader";

        static readonly string[] RequiredFeatureTypes =
        {
            "MetaQuestFeature",
            "OculusTouchControllerProfile",
            "MetaQuestTouchPlusControllerProfile",
            "MetaQuestTouchProControllerProfile",
        };

        static MetAccessProjectSetup()
        {
            if (Application.isBatchMode) return;
            if (File.Exists(MarkerPath)) return;
            // Attendre la fin de l'import initial des packages
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                {
                    EditorApplication.delayCall += FirstRun;
                    return;
                }
                FirstRun();
            };
        }

        static void FirstRun()
        {
            if (File.Exists(MarkerPath)) return;
            bool ok = EditorUtility.DisplayDialog("MetAccess – première ouverture",
                "Configurer automatiquement le projet pour Meta Quest 2 ?\n\n" +
                "• Plateforme Android (si le module est installé)\n" +
                "• OpenXR + profil Meta Quest + manettes Touch\n" +
                "• IL2CPP / ARM64 / Vulkan / Linear\n" +
                "• Création de la scène principale\n\n" +
                "Vous pourrez relancer cette étape via le menu MetAccess.",
                "Configurer maintenant", "Plus tard");
            if (ok) ConfigureAll(true);
            else File.WriteAllText(MarkerPath, "{\"configured\":false}");
        }

        // =====================================================================
        // Menus
        // =====================================================================

        [MenuItem("MetAccess/1. Configurer le projet Meta Quest", priority = 1)]
        public static void MenuConfigure() { ConfigureAll(true); }

        [MenuItem("MetAccess/2. Ouvrir la scène principale", priority = 2)]
        public static void MenuOpenScene()
        {
            EnsureScene();
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("MetAccess/4. Vérifier la configuration", priority = 20)]
        public static void MenuCheck()
        {
            var report = CheckReport(out bool allOk);
            EditorUtility.DisplayDialog("MetAccess – vérification", report, "OK");
            Debug.Log("[MetAccess] Vérification de la configuration :\n" + report);
            _ = allOk;
        }

        // =====================================================================
        // Configuration complète
        // =====================================================================

        /// <summary>Configure tout le projet. Retourne false si un élément bloquant manque (module Android, etc.).</summary>
        public static bool ConfigureAll(bool interactive)
        {
            var log = new StringBuilder();
            bool androidOk = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);

            ConfigurePlayerSettings(log);
            bool inputRestart = ConfigureInputHandling(log);
            ConfigureAlwaysIncludedShaders(log);
            ConfigureXR(BuildTargetGroup.Android, log);
            ConfigureXR(BuildTargetGroup.Standalone, log);
            EnsureScene();
            log.AppendLine("Scène principale : " + ScenePath);

            if (androidOk)
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                {
                    log.AppendLine("Passage à la plateforme Android (peut prendre plusieurs minutes)...");
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                }
                EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                EditorUserBuildSettings.buildAppBundle = false;
            }
            else
            {
                log.AppendLine("ATTENTION : module « Android Build Support » absent. Installez-le via Unity Hub > Installs > (version) > Add modules (avec OpenJDK et Android SDK & NDK Tools), puis relancez « MetAccess > 1. Configurer ».");
            }

            AssetDatabase.SaveAssets();
            File.WriteAllText(MarkerPath, "{\"configured\":true,\"date\":\"" + DateTime.Now.ToString("s") + "\",\"android\":" + (androidOk ? "true" : "false") + "}");
            Debug.Log("[MetAccess] Configuration terminée :\n" + log);

            if (interactive)
            {
                EditorUtility.DisplayDialog("MetAccess – configuration", log.ToString(), "OK");
                if (inputRestart && EditorUtility.DisplayDialog("MetAccess", "Le système d'entrées (Input System) a été activé. Unity doit redémarrer pour l'appliquer.", "Redémarrer maintenant", "Plus tard"))
                    EditorApplication.OpenProject(Directory.GetCurrentDirectory());
            }
            return androidOk;
        }

        static void ConfigurePlayerSettings(StringBuilder log)
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.stripEngineCode = false; // GameObject.CreatePrimitive est utilisé à l'exécution
            PlayerSettings.SplashScreen.showUnityLogo = false;

            var android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, PackageId);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Minimal);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetMobileMTRendering(android, true);

            var standalone = NamedBuildTarget.Standalone;
            PlayerSettings.SetApplicationIdentifier(standalone, PackageId);

            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // Qualité : pas d'ombres temps réel, MSAA 4x (recommandé sur Quest)
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.antiAliasing = 4;
            QualitySettings.vSyncCount = 0;
            log.AppendLine("Player Settings : " + CompanyName + " / " + ProductName + " / " + PackageId + " v" + Version + " (IL2CPP, ARM64, API 32+, Vulkan, Linear, paysage gauche)");
        }

        /// <summary>Active l'Input System (requis pour le suivi casque/manettes). Retourne true si un redémarrage est nécessaire.</summary>
        static bool ConfigureInputHandling(StringBuilder log)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return false;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null) return false;
            if (prop.intValue == 0)
            {
                prop.intValue = 1; // 0 = ancien Input Manager, 1 = Input System, 2 = les deux
                so.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine("Gestion des entrées : Input System activé (redémarrage de Unity requis).");
                return true;
            }
            log.AppendLine("Gestion des entrées : Input System déjà actif.");
            return false;
        }

        static void ConfigureAlwaysIncludedShaders(StringBuilder log)
        {
            var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (gs == null || gs.Length == 0) return;
            var so = new SerializedObject(gs[0]);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;
            foreach (var name in new[] { "Sprites/Default", "UI/Default", "Standard" })
            {
                var shader = Shader.Find(name);
                if (shader == null) continue;
                bool found = false;
                for (int i = 0; i < arr.arraySize; i++)
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) { found = true; break; }
                if (found) continue;
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine("Shaders toujours inclus : Sprites/Default, UI/Default, Standard.");
        }

        // =====================================================================
        // XR Plug-in Management + OpenXR
        // =====================================================================

        static XRGeneralSettingsPerBuildTarget GetOrCreatePerBuildTarget()
        {
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            if (perTarget == null)
            {
                var guids = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
                if (guids.Length > 0)
                    perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
            if (perTarget == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/XR")) AssetDatabase.CreateFolder("Assets", "XR");
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                AssetDatabase.SaveAssets();
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            return perTarget;
        }

        static void ConfigureXR(BuildTargetGroup group, StringBuilder log)
        {
            try
            {
                var perTarget = GetOrCreatePerBuildTarget();
                if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
                if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
                var settings = perTarget.SettingsForBuildTarget(group);
                settings.InitManagerOnStart = true;

                bool hasLoader = settings.Manager.activeLoaders.Any(l => l != null && l.GetType().FullName == OpenXRLoaderType);
                if (!hasLoader)
                {
                    if (!XRPackageMetadataStore.AssignLoader(settings.Manager, OpenXRLoaderType, group))
                        log.AppendLine("ATTENTION : impossible d'assigner le loader OpenXR pour " + group + ".");
                }
                EditorUtility.SetDirty(settings);
                EditorUtility.SetDirty(settings.Manager);

                FeatureHelpers.RefreshFeatures(group);
                var oxr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (oxr != null)
                {
                    oxr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
                    if (group == BuildTargetGroup.Android)
                        oxr.latencyOptimization = OpenXRSettings.LatencyOptimization.PrioritizeInputPolling;
                    var enabled = new List<string>();
                    foreach (var f in oxr.GetFeatures())
                    {
                        if (f == null) continue;
                        string typeName = f.GetType().Name;
                        bool wanted = RequiredFeatureTypes.Contains(typeName) && (group == BuildTargetGroup.Android || typeName != "MetaQuestFeature");
                        if (wanted && !f.enabled) f.enabled = true;
                        if (wanted) enabled.Add(typeName);
                        if (typeName == "MetaQuestFeature") EnableQuest2Target(f);
                        EditorUtility.SetDirty(f);
                    }
                    EditorUtility.SetDirty(oxr);
                    log.AppendLine("OpenXR (" + group + ") : " + (enabled.Count > 0 ? string.Join(", ", enabled) : "aucune fonctionnalité trouvée"));
                }
                else log.AppendLine("ATTENTION : paramètres OpenXR introuvables pour " + group + ".");
            }
            catch (Exception ex)
            {
                log.AppendLine("ERREUR configuration XR (" + group + ") : " + ex.Message + " – configurez manuellement : Project Settings > XR Plug-in Management > OpenXR.");
                Debug.LogException(ex);
            }
        }

        /// <summary>S'assure que « Quest 2 » est coché dans les appareils cibles du manifeste Android.</summary>
        static void EnableQuest2Target(OpenXRFeature feature)
        {
            var so = new SerializedObject(feature);
            var list = so.FindProperty("targetDevices");
            if (list == null || !list.isArray) return;
            for (int i = 0; i < list.arraySize; i++)
            {
                var el = list.GetArrayElementAtIndex(i);
                var name = el.FindPropertyRelative("manifestName");
                var en = el.FindPropertyRelative("enabled");
                if (name != null && en != null && name.stringValue == "quest2") en.boolValue = true;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // =====================================================================
        // Scène
        // =====================================================================

        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                var dir = Path.GetDirectoryName(ScenePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var previous = SceneManager.GetActiveScene().path;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var go = new GameObject("MetAccess Bootstrap");
                go.AddComponent<MetAccessBootstrap>();
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
                if (!string.IsNullOrEmpty(previous) && File.Exists(previous)) EditorSceneManager.OpenScene(previous);
            }
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // =====================================================================
        // Vérification
        // =====================================================================

        public static string CheckReport(out bool allOk)
        {
            var sb = new StringBuilder();
            bool ok_all = true;
            void Line(bool ok, string text) { sb.AppendLine((ok ? "[OK]  " : "[!!]  ") + text); if (!ok) ok_all = false; }

            Line(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android), "Module Android Build Support installé");
            Line(EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android, "Plateforme active : Android");
            Line(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) == PackageId, "Identifiant : " + PackageId);
            Line(PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP, "IL2CPP");
            Line(PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64, "ARM64 uniquement");
            Line(PlayerSettings.colorSpace == ColorSpace.Linear, "Espace colorimétrique Linear");
            Line(File.Exists(ScenePath), "Scène " + ScenePath);
#if ENABLE_INPUT_SYSTEM
            Line(true, "Input System actif");
#else
            Line(false, "Input System actif (menu MetAccess > 1. Configurer, puis redémarrer Unity)");
#endif
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            var android = perTarget != null ? perTarget.SettingsForBuildTarget(BuildTargetGroup.Android) : null;
            bool loader = android != null && android.Manager != null && android.Manager.activeLoaders.Any(l => l != null && l.GetType().FullName == OpenXRLoaderType);
            Line(loader, "Loader OpenXR actif pour Android");
            var oxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (oxr != null)
            {
                foreach (var t in new[] { "MetaQuestFeature", "OculusTouchControllerProfile" })
                {
                    var f = oxr.GetFeatures().FirstOrDefault(x => x != null && x.GetType().Name == t);
                    Line(f != null && f.enabled, "OpenXR : " + t);
                }
            }
            else Line(false, "Paramètres OpenXR Android");
            allOk = ok_all;
            return sb.ToString();
        }
    }
}
