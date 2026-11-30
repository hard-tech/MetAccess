using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Description d'un scénario, lue depuis Assets/MetAccess/Resources/Scenarios/*.json.
    /// Voir docs/05_SCENARIOS_ET_PROCEDURES.md pour la référence complète des champs.
    /// </summary>
    [Serializable]
    public class ScenarioDefinition
    {
        public string id;
        public int order;
        public string title;
        public string summary;
        public string briefing;
        public string role;
        public bool scored = true;
        public string startPoint = "hall";          // hall | supervision | secure | door
        public BadgeSpec badge;
        public float potlSeconds;                   // 0 = valeur de MetAccessConfig.json
        public float timeLimitSeconds = 600f;
        public float targetSeconds = 240f;
        public bool endWhenObjectivesDone = true;
        public ScriptedAction[] timeline = new ScriptedAction[0];
        public Objective[] objectives = new Objective[0];
        public Mistake[] mistakes = new Mistake[0];
        public QuizQuestion[] quiz = new QuizQuestion[0];
        public string debriefNotes;

        public void Sanitize()
        {
            if (string.IsNullOrEmpty(id)) id = "SANS_ID";
            if (string.IsNullOrEmpty(title)) title = id;
            if (string.IsNullOrEmpty(startPoint)) startPoint = "hall";
            if (badge == null) badge = new BadgeSpec();
            badge.Sanitize();
            if (timeLimitSeconds <= 0f) timeLimitSeconds = 600f;
            if (targetSeconds <= 0f) targetSeconds = 240f;
            if (timeline == null) timeline = new ScriptedAction[0];
            if (objectives == null) objectives = new Objective[0];
            if (mistakes == null) mistakes = new Mistake[0];
            if (quiz == null) quiz = new QuizQuestion[0];
            foreach (var o in objectives) if (o != null && o.points <= 0) o.points = 10;
            foreach (var m in mistakes) if (m != null && m.penalty <= 0) m.penalty = 10;
            foreach (var q in quiz) if (q != null && q.points <= 0) q.points = 20;
        }

        public static List<ScenarioDefinition> LoadAll()
        {
            var list = new List<ScenarioDefinition>();
            var assets = Resources.LoadAll<TextAsset>("Scenarios");
            foreach (var a in assets)
            {
                try
                {
                    var def = JsonUtility.FromJson<ScenarioDefinition>(a.text);
                    if (def == null) continue;
                    def.Sanitize();
                    list.Add(def);
                }
                catch (Exception ex)
                {
                    Debug.LogError("[MetAccess] Scénario invalide « " + a.name + " » : " + ex.Message);
                }
            }
            // Scénarios supplémentaires ou de remplacement déposés sur le casque (sans recompiler) :
            // /sdcard/Android/data/<package>/files/MetAccessScenarios/*.json (même id = remplacement)
            try
            {
                var dir = System.IO.Path.Combine(Application.persistentDataPath, "MetAccessScenarios");
                if (System.IO.Directory.Exists(dir))
                {
                    foreach (var file in System.IO.Directory.GetFiles(dir, "*.json"))
                    {
                        try
                        {
                            var def = JsonUtility.FromJson<ScenarioDefinition>(System.IO.File.ReadAllText(file));
                            if (def == null || string.IsNullOrEmpty(def.id)) continue;
                            def.Sanitize();
                            list.RemoveAll(d => d.id == def.id);
                            list.Add(def);
                            Debug.Log("[MetAccess] Scénario externe chargé : " + file);
                        }
                        catch (Exception ex) { Debug.LogError("[MetAccess] Scénario externe invalide « " + file + " » : " + ex.Message); }
                    }
                }
            }
            catch (Exception ex) { Debug.LogError("[MetAccess] Lecture des scénarios externes impossible : " + ex.Message); }

            list.Sort((x, y) => x.order != y.order ? x.order.CompareTo(y.order) : string.CompareOrdinal(x.id, y.id));
            return list;
        }
    }

    [Serializable]
    public class BadgeSpec
    {
        public string holder = "Stagiaire";
        public string number = "000123";
        public bool authorized = true;
        [Tooltip("Motif affiché au journal en cas de passage interdit.")]
        public string denyReason = "Badge non autorisé sur ce lecteur";

        public void Sanitize()
        {
            if (string.IsNullOrEmpty(holder)) holder = "Stagiaire";
            if (string.IsNullOrEmpty(number)) number = "000123";
            if (string.IsNullOrEmpty(denyReason)) denyReason = "Badge non autorisé sur ce lecteur";
        }
    }

    [Serializable]
    public class ScriptedAction
    {
        public float time;      // secondes après le début de l'exercice
        public string action;   // NPC_PASS_AND_BLOCK | NPC_FORCE_DOOR | PLACE_OBSTACLE | SET_AUTOCLOSE | SET_MODE | MESSAGE
        public string param;
    }

    [Serializable]
    public class Objective
    {
        public string id;
        public string label;
        public string hint;
        public string eventType;
        public string eventDetail;   // optionnel : le détail de l'événement doit CONTENIR ce texte
        public string condition;     // optionnel : ALARM_ACTIVE | NO_ALARM_ACTIVE | DOOR_OPEN | DOOR_CLOSED | AFTER:<id> | BEFORE:<id>
        public int order;            // 0 = sans ordre imposé ; sinon ordre attendu dans la procédure
        public int points = 10;
        public bool required = true;
    }

    [Serializable]
    public class Mistake
    {
        public string id;
        public string label;
        public string eventType;
        public string eventDetail;
        public string condition;
        public int penalty = 10;
        public string feedback;
    }

    [Serializable]
    public class QuizQuestion
    {
        public string question;
        public string[] choices = new string[0];
        public int correctIndex;
        public string explanation;
        public int points = 20;
    }
}
