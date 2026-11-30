using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Point d'entrée unique : construit toute la simulation par code au lancement.
    /// La scène Main.unity ne contient que cet objet ; s'il est absent, il est créé automatiquement
    /// (il suffit donc d'appuyer sur Play dans n'importe quelle scène vide pour tester).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class MetAccessBootstrap : MonoBehaviour
    {
        [Tooltip("Forcer le mode PC (clavier/souris) même si un casque est détecté.")]
        public bool forceDesktop;

        static bool s_Built;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Built = false;
            EventBus.ResetSubscribers();
            Mat.ResetCache();
            Sim.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (FindAnyObjectByType<MetAccessBootstrap>() != null) return;
            new GameObject("MetAccess Bootstrap").AddComponent<MetAccessBootstrap>();
        }

        void Start()
        {
            if (s_Built) { Destroy(gameObject); return; }
            s_Built = true;
            Build();
        }

        void Build()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.shadows = ShadowQuality.Disable;

            // Désactive les caméras/écouteurs éventuellement présents dans la scène.
            foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None)) cam.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) l.enabled = false;

            var cfg = AppConfig.Load();
            Sim.Config = cfg;
            Sim.Journal = new EventJournal();
            Sim.Alarms = new AlarmManager();
            Sim.Audio = AudioService.Create();
            Sim.Tooltip = TooltipDisplay.Create();

            Sim.Env = EnvironmentBuilder.Build(null, cfg);

            bool vr = !forceDesktop && IsXRRunning();
            if (vr) Sim.Player = VRPlayerRig.Create(cfg);
            else Sim.Player = DesktopPlayerRig.Create(cfg);
            Debug.Log("[MetAccess] Démarrage en mode " + (vr ? "VR (OpenXR)" : "PC (clavier/souris)") + " – version " + Application.version);

            Sim.Runner = ScenarioRunner.Create(cfg);
            Sim.Runner.ShowMenu();
        }

        /// <summary>Vrai si un casque OpenXR est actif (Quest en autonome ou via Link).</summary>
        public static bool IsXRRunning()
        {
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            foreach (var d in displays) if (d.running) return true;
            return XRSettings.isDeviceActive;
        }
    }
}
