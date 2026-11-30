using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>Résultat d'une session d'exercice (une ligne de sessions.csv).</summary>
    public class ScenarioResult
    {
        public string Participant;
        public string Group;
        public string ScenarioId;
        public string ScenarioTitle;
        public bool Scored;
        public bool VR;
        public bool HintsEnabled;
        public float DurationSeconds;
        public float TargetSeconds;
        public int ScorePercent;
        public string Verdict;
        public string EndReason;
        public int ObjectivesDone, ObjectivesTotal, RequiredMissing;
        public int MistakeCount, OrderErrors;
        public int QuizCorrect, QuizTotal;
        public int PointsEarned, PointsMax;
        public readonly List<string> ObjectiveLines = new List<string>();
        public readonly List<string> MistakeLines = new List<string>();
        public DateTime StartedAt;
    }

    /// <summary>
    /// Journalisation locale des sessions dans Application.persistentDataPath/MetAccessLogs :
    ///  - sessions.csv : une ligne par exercice (séparateur « ; », UTF-8 avec BOM pour Excel FR) ;
    ///  - events_AAAAMMJJ_HHMMSS_participant_scenario.csv : chronologie détaillée.
    /// Sur Quest : /sdcard/Android/data/fr.processi.metaccess/files/MetAccessLogs (récupérable par adb pull / SideQuest).
    /// </summary>
    public class SessionLogger
    {
        public const string ParticipantKey = "MetAccess.Participant";
        static readonly UTF8Encoding Utf8Bom = new UTF8Encoding(true);

        readonly List<string> m_Events = new List<string>();
        float m_StartTime;
        DateTime m_StartedAt;
        string m_Participant, m_ScenarioId;
        bool m_Active;

        public static string LogFolder => Path.Combine(Application.persistentDataPath, "MetAccessLogs");
        public static string SessionsFile => Path.Combine(LogFolder, "sessions.csv");

        public static int ParticipantNumber
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(ParticipantKey, 1), 1, 999);
            set { PlayerPrefs.SetInt(ParticipantKey, Mathf.Clamp(value, 1, 999)); PlayerPrefs.Save(); }
        }

        public static string ParticipantName(AppConfig cfg)
        {
            string g = string.IsNullOrEmpty(cfg.groupLabel) ? "P" : cfg.groupLabel.Trim();
            return g + "-" + ParticipantNumber.ToString("00");
        }

        public void Begin(string participant, ScenarioDefinition def)
        {
            m_Events.Clear();
            m_StartTime = Time.time;
            m_StartedAt = DateTime.Now;
            m_Participant = participant;
            m_ScenarioId = def.id;
            m_Active = true;
        }

        public void Log(SimEvent e)
        {
            if (!m_Active) return;
            float t = Time.time - m_StartTime;
            m_Events.Add(t.ToString("0.0", CultureInfo.InvariantCulture) + ";" + DateTime.Now.ToString("HH:mm:ss") + ";" + Clean(e.Type) + ";" + Clean(e.Detail));
        }

        public void Note(string type, string detail)
        {
            Log(new SimEvent { Type = type, Detail = detail, Time = Time.time });
        }

        /// <summary>Écrit les fichiers. Ne lève jamais d'exception (un problème de stockage ne doit pas bloquer la formation).</summary>
        public void End(ScenarioResult r)
        {
            if (!m_Active) return;
            m_Active = false;
            try
            {
                Directory.CreateDirectory(LogFolder);
                string stamp = m_StartedAt.ToString("yyyyMMdd_HHmmss");
                string evFile = Path.Combine(LogFolder, "events_" + stamp + "_" + Safe(m_Participant) + "_" + Safe(m_ScenarioId) + ".csv");
                var sb = new StringBuilder();
                sb.AppendLine("t_s;heure;evenement;detail");
                foreach (var l in m_Events) sb.AppendLine(l);
                File.WriteAllText(evFile, sb.ToString(), Utf8Bom);

                bool newFile = !File.Exists(SessionsFile);
                var line = new StringBuilder();
                if (newFile)
                    line.AppendLine("date;heure;participant;groupe;scenario_id;scenario;mode;aides;duree_s;duree_cible_s;score_pct;verdict;fin;objectifs_ok;objectifs_total;obligatoires_manquants;erreurs;erreurs_ordre;quiz_ok;quiz_total;points;points_max;fichier_evenements");
                line.AppendLine(string.Join(";", new[]
                {
                    m_StartedAt.ToString("yyyy-MM-dd"),
                    m_StartedAt.ToString("HH:mm:ss"),
                    Clean(r.Participant),
                    Clean(r.Group),
                    Clean(r.ScenarioId),
                    Clean(r.ScenarioTitle),
                    r.VR ? "VR" : "PC",
                    r.HintsEnabled ? "oui" : "non",
                    Mathf.RoundToInt(r.DurationSeconds).ToString(CultureInfo.InvariantCulture),
                    Mathf.RoundToInt(r.TargetSeconds).ToString(CultureInfo.InvariantCulture),
                    r.Scored ? r.ScorePercent.ToString(CultureInfo.InvariantCulture) : "",
                    Clean(r.Verdict),
                    Clean(r.EndReason),
                    r.ObjectivesDone.ToString(CultureInfo.InvariantCulture),
                    r.ObjectivesTotal.ToString(CultureInfo.InvariantCulture),
                    r.RequiredMissing.ToString(CultureInfo.InvariantCulture),
                    r.MistakeCount.ToString(CultureInfo.InvariantCulture),
                    r.OrderErrors.ToString(CultureInfo.InvariantCulture),
                    r.QuizCorrect.ToString(CultureInfo.InvariantCulture),
                    r.QuizTotal.ToString(CultureInfo.InvariantCulture),
                    r.PointsEarned.ToString(CultureInfo.InvariantCulture),
                    r.PointsMax.ToString(CultureInfo.InvariantCulture),
                    Path.GetFileName(evFile),
                }));
                if (newFile) File.WriteAllText(SessionsFile, line.ToString(), Utf8Bom);
                else File.AppendAllText(SessionsFile, line.ToString(), new UTF8Encoding(false));
                Debug.Log("[MetAccess] Session enregistrée : " + SessionsFile);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[MetAccess] Impossible d'écrire les journaux : " + ex.Message);
            }
        }

        public void Cancel() { m_Active = false; }

        static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace(';', ',').Replace('\n', ' ').Replace('\r', ' ').Replace('"', '\'');
        }

        static string Safe(string s)
        {
            if (string.IsNullOrEmpty(s)) return "x";
            var sb = new StringBuilder();
            foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            return sb.ToString();
        }
    }
}
