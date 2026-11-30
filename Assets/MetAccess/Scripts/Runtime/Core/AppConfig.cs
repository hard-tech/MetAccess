using System;
using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Configuration générale, lue dans Assets/MetAccess/Resources/MetAccessConfig.json.
    /// Toutes les valeurs ont un défaut raisonnable si le fichier est absent ou incomplet.
    /// </summary>
    [Serializable]
    public class AppConfig
    {
        public string siteName = "Site de formation Process-i";
        public string doorName = "Porte Hall / Zone sécurisée";
        public string readerName = "Lecteur Hall";

        [Tooltip("Durée de la commande de déverrouillage (relais R1) après un passage autorisé, en secondes.")]
        public float unlockSeconds = 5f;
        [Tooltip("Temporisation POTL (porte ouverte trop longtemps), en secondes. Raccourcie pour la formation.")]
        public float potlSeconds = 15f;
        [Tooltip("Délai avant que le ferme-porte ne referme la porte, en secondes.")]
        public float autoCloseDelaySeconds = 3f;
        [Tooltip("Durée d'allumage de la LED rouge sur passage interdit (3 s dans la documentation TIL).")]
        public float deniedLedSeconds = 3f;

        public string dominantHand = "right";
        public bool smoothLocomotion = true;
        public float moveSpeed = 1.4f;
        public float snapTurnDegrees = 45f;
        public bool showHintsByDefault = true;
        public string groupLabel = "VR";

        public EquipmentInfo[] equipment = new EquipmentInfo[0];
        public CallContact[] contacts = new CallContact[0];

        public static AppConfig Load()
        {
            AppConfig cfg = null;
            var asset = Resources.Load<TextAsset>("MetAccessConfig");
            if (asset != null)
            {
                try { cfg = JsonUtility.FromJson<AppConfig>(asset.text); }
                catch (Exception ex) { Debug.LogError("[MetAccess] MetAccessConfig.json invalide : " + ex.Message); }
            }
            // Surcharge optionnelle déposée sur le casque (sans recompiler l'APK) :
            // /sdcard/Android/data/<package>/files/MetAccessConfig.json
            try
            {
                var overridePath = System.IO.Path.Combine(Application.persistentDataPath, "MetAccessConfig.json");
                if (System.IO.File.Exists(overridePath))
                {
                    var text = System.IO.File.ReadAllText(overridePath);
                    if (cfg == null) cfg = new AppConfig();
                    JsonUtility.FromJsonOverwrite(text, cfg);
                    Debug.Log("[MetAccess] Configuration surchargée par " + overridePath);
                }
            }
            catch (Exception ex) { Debug.LogError("[MetAccess] Surcharge de configuration invalide : " + ex.Message); }
            if (cfg == null) cfg = new AppConfig();
            cfg.Sanitize();
            return cfg;
        }

        void Sanitize()
        {
            if (unlockSeconds <= 0f) unlockSeconds = 5f;
            if (potlSeconds <= 0f) potlSeconds = 15f;
            if (autoCloseDelaySeconds <= 0f) autoCloseDelaySeconds = 3f;
            if (deniedLedSeconds <= 0f) deniedLedSeconds = 3f;
            if (moveSpeed <= 0f) moveSpeed = 1.4f;
            if (snapTurnDegrees <= 0f) snapTurnDegrees = 45f;
            if (string.IsNullOrEmpty(dominantHand)) dominantHand = "right";
            if (string.IsNullOrEmpty(groupLabel)) groupLabel = "VR";
            if (equipment == null) equipment = new EquipmentInfo[0];
            if (contacts == null || contacts.Length == 0)
            {
                contacts = new[]
                {
                    new CallContact { id = "responsable_securite", label = "Responsable sécurité" },
                    new CallContact { id = "maintenance", label = "Mainteneur contrôle d'accès" },
                    new CallContact { id = "accueil", label = "Accueil" },
                };
            }
        }

        public bool LeftHanded => dominantHand.Trim().ToLowerInvariant().StartsWith("l") || dominantHand.Trim().ToLowerInvariant().StartsWith("g");

        public EquipmentInfo GetEquipment(string id)
        {
            foreach (var e in equipment)
                if (e != null && e.id == id) return e;
            return null;
        }

        public string EquipmentTitle(string id, string fallback)
        {
            var e = GetEquipment(id);
            return e != null && !string.IsNullOrEmpty(e.title) ? e.title : fallback;
        }

        public string EquipmentDescription(string id, string fallback)
        {
            var e = GetEquipment(id);
            return e != null && !string.IsNullOrEmpty(e.description) ? e.description : fallback;
        }
    }

    [Serializable]
    public class EquipmentInfo
    {
        public string id;
        public string title;
        public string description;
    }

    [Serializable]
    public class CallContact
    {
        public string id;
        public string label;
    }
}
