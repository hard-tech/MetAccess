using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Machine à états d'une session de formation :
    /// Menu → Briefing → Exercice (Running) → Quiz → Débriefing.
    /// Évalue les objectifs et erreurs à partir des événements publiés sur l'EventBus.
    /// </summary>
    public class ScenarioRunner : MonoBehaviour
    {
        public enum RunState { Menu, Briefing, Running, Quiz, Debrief }

        class ObjectiveState { public Objective Def; public bool Done; public float DoneAt; public bool OutOfOrder; }

        public RunState State { get; private set; } = RunState.Menu;
        public ScenarioDefinition Current { get; private set; }
        public float Elapsed => State == RunState.Running ? Time.time - m_StartTime : m_FinalElapsed;

        List<ScenarioDefinition> m_Scenarios = new List<ScenarioDefinition>();
        readonly List<ObjectiveState> m_Objectives = new List<ObjectiveState>();
        readonly HashSet<string> m_MistakesDone = new HashSet<string>();
        readonly List<Mistake> m_MistakeList = new List<Mistake>();
        readonly List<ScriptedAction> m_Timeline = new List<ScriptedAction>();
        int m_TimelineIndex;
        int m_OrderErrors;
        float m_StartTime, m_FinalElapsed;
        float m_EndAt = -1f;
        string m_EndReason;
        bool m_Hints;
        int m_QuizIndex, m_QuizCorrect, m_QuizPoints;
        bool m_QuizAnswered;
        ScenarioResult m_LastResult;
        bool m_PauseView;
        UnityEngine.UI.Text m_PauseTitle;

        SessionPanel m_Panel;
        MissionPanel m_Mission;
        readonly SessionLogger m_Logger = new SessionLogger();
        AppConfig m_Cfg;

        public static ScenarioRunner Create(AppConfig cfg)
        {
            var go = new GameObject("ScenarioRunner");
            var r = go.AddComponent<ScenarioRunner>();
            r.m_Cfg = cfg;
            r.m_Hints = cfg.showHintsByDefault;
            r.m_Scenarios = ScenarioDefinition.LoadAll();
            r.m_Panel = SessionPanel.Create();
            var anchor = Sim.Player != null ? Sim.Player.MissionPanelAnchor : go.transform;
            r.m_Mission = MissionPanel.Create(anchor, r.FinishByUser, r.Abandon);
            if (r.m_Scenarios.Count == 0) Debug.LogError("[MetAccess] Aucun scénario trouvé dans Resources/Scenarios.");
            return r;
        }

        void OnEnable() { EventBus.Published += OnEvent; }
        void OnDisable() { EventBus.Published -= OnEvent; }

        // =====================================================================
        // Navigation
        // =====================================================================

        /// <summary>Bouton Menu (VR) / touche M (PC) : rappelle le panneau devant le joueur.</summary>
        public void RecallPanel()
        {
            if (State == RunState.Running)
            {
                if (m_Panel.Visible && m_PauseView) { m_Panel.Show(false); m_PauseView = false; return; }
                ShowPause();
                return;
            }
            m_Panel.Show(true);
            m_Panel.PlaceInFront(Sim.HeadOrNull);
        }

        public void ShowMenu()
        {
            if (State == RunState.Running) { m_Logger.Cancel(); }
            State = RunState.Menu;
            m_Mission.Show(false);
            ResetWorld();
            if (Sim.Env != null && Sim.Player != null) Sim.Player.TeleportTo(Sim.Env.SpawnHall, Sim.Env.SpawnHallYaw);
            BuildMenu();
            Present();
        }

        void Present()
        {
            m_PauseView = false;
            m_Panel.Show(true);
            // Laisse le temps au rig de se positionner (téléportation, suivi de tête) avant de placer le panneau.
            CancelInvoke(nameof(PlacePanelDelayed));
            Invoke(nameof(PlacePanelDelayed), 0.05f);
            m_Panel.PlaceInFront(Sim.HeadOrNull);
        }

        void PlacePanelDelayed() { m_Panel.PlaceInFront(Sim.HeadOrNull); }

        void BuildMenu()
        {
            var p = m_Panel;
            p.Clear();
            p.Title("MetAccess – Diagnostic d'alarme de porte");
            p.Text("Simulateur de formation au contrôle d'accès : lecteur, ventouse, contact, BP, supervision et procédures.", 36, 72, 930, 30, 18, TextAnchor.UpperLeft, Palette.TextDim);

            // Participant
            p.Box(36, 112, 928, 64, Palette.PanelBgLight);
            p.Text("Participant :", 52, 112, 200, 64, 22, TextAnchor.MiddleLeft);
            p.Text("<b>" + SessionLogger.ParticipantName(m_Cfg) + "</b>", 220, 112, 200, 64, 28, TextAnchor.MiddleLeft);
            p.Button("–", 430, 122, 64, 44, () => { SessionLogger.ParticipantNumber--; BuildMenu(); }, 30);
            p.Button("+", 504, 122, 64, 44, () => { SessionLogger.ParticipantNumber++; BuildMenu(); }, 30);
            p.Text("Mode : " + (Sim.Player != null && Sim.Player.IsVR ? "casque VR" : "PC (clavier/souris)"), 600, 112, 350, 64, 18, TextAnchor.MiddleRight, Palette.TextDim);

            // Scénarios
            p.Text("Choisissez un exercice :", 36, 190, 600, 30, 20, TextAnchor.MiddleLeft, Palette.TextDim);
            float y = 226;
            int n = 0;
            foreach (var def in m_Scenarios)
            {
                if (n >= 6) break;
                var d = def;
                var b = p.Button("", 36, y, 928, 58, () => ShowBriefing(d), 22);
                b.Text.alignment = TextAnchor.MiddleLeft;
                b.SetLabel("  <b>" + d.title + "</b>   <size=16>" + (d.summary ?? "") + "</size>");
                y += 64;
                n++;
            }
            if (m_Scenarios.Count == 0)
                p.Text("<color=#FF8080>Aucun scénario trouvé (Assets/MetAccess/Resources/Scenarios).</color>", 36, 230, 928, 60, 22);

            p.Text("Gâchette : valider   •   Menu / B : rappeler ce panneau   •   Journaux : " + SessionLogger.LogFolder, 36, 616, 928, 36, 13, TextAnchor.MiddleLeft, Palette.TextDim);
        }

        void ShowBriefing(ScenarioDefinition def)
        {
            Current = def;
            State = RunState.Briefing;
            BuildBriefing();
            Present();
        }

        void BuildBriefing()
        {
            var def = Current;
            var p = m_Panel;
            p.Clear();
            p.Title(def.title);
            if (!string.IsNullOrEmpty(def.role))
                p.Text("Votre rôle : <b>" + def.role + "</b>", 36, 74, 928, 32, 20, TextAnchor.MiddleLeft, Palette.Accent);
            p.Box(36, 112, 928, 330, Palette.PanelBgLight);
            p.Text(def.briefing ?? def.summary ?? "", 56, 124, 888, 310, 21);

            var badge = def.badge;
            p.Text("Badge remis : " + badge.holder + " – N° " + badge.number + "     Durée max : " + MissionPanel.Format(def.timeLimitSeconds), 36, 452, 928, 30, 18, TextAnchor.MiddleLeft, Palette.TextDim);

            p.Text("Aides à l'écran :", 36, 494, 220, 50, 22, TextAnchor.MiddleLeft);
            var hb = p.Button(m_Hints ? "Activées" : "Désactivées", 240, 498, 200, 44, null, 22);
            hb.SetSelected(m_Hints);
            hb.SetOnClick(() => { m_Hints = !m_Hints; hb.SetLabel(m_Hints ? "Activées" : "Désactivées"); hb.SetSelected(m_Hints); });
            p.Text(def.scored ? "Exercice noté" : "Exercice non noté (prise en main)", 460, 494, 504, 50, 18, TextAnchor.MiddleRight, Palette.TextDim);

            p.Button("Retour", 36, 572, 260, 64, ShowMenu, 24);
            p.PrimaryButton("Commencer l'exercice", 584, 572, 380, 64, StartCurrent, 26);
        }

        // =====================================================================
        // Exercice
        // =====================================================================

        void ResetWorld()
        {
            if (Sim.Npc != null) Sim.Npc.Hide();
            if (Sim.Obstacle != null) Sim.Obstacle.Hide();
            if (Sim.Door != null) Sim.Door.ResetState();
            if (Sim.Alarms != null) Sim.Alarms.Reset();
            if (Sim.Journal != null) Sim.Journal.Clear();
            if (Sim.Supervision != null) Sim.Supervision.ResetState();
            if (Sim.Reader != null) Sim.Reader.SetLed(BadgeReader.LedState.Off);
        }

        void StartCurrent()
        {
            var def = Current;
            if (def == null) { ShowMenu(); return; }

            ResetWorld();
            if (Sim.Door != null) Sim.Door.ApplyConfig(m_Cfg, def.potlSeconds);
            Sim.CurrentBadge = def.badge;
            if (Sim.Player != null) Sim.Player.SetBadgeLabel(def.badge.holder, def.badge.number);

            m_Objectives.Clear();
            foreach (var o in def.objectives) if (o != null) m_Objectives.Add(new ObjectiveState { Def = o });
            m_MistakesDone.Clear();
            m_MistakeList.Clear();
            m_Timeline.Clear();
            foreach (var a in def.timeline) if (a != null) m_Timeline.Add(a);
            m_Timeline.Sort((a, b) => a.time.CompareTo(b.time));
            m_TimelineIndex = 0;
            m_OrderErrors = 0;
            m_EndAt = -1f;
            m_EndReason = null;
            m_QuizIndex = 0; m_QuizCorrect = 0; m_QuizPoints = 0;

            Teleport(def.startPoint);
            if (Sim.Zones != null) Sim.Zones.ResetState();

            m_Panel.Show(false);
            m_Mission.Show(true);
            m_Mission.SetTitle(def.title);
            m_Mission.ShowMessage("", Palette.TextMain, 0.1f);

            m_Logger.Begin(SessionLogger.ParticipantName(m_Cfg), def);
            m_StartTime = Time.time;
            State = RunState.Running;
            Sim.Journal?.Add("Début de poste – exercice « " + def.title + " »", JournalLevel.Info);
            EventBus.Publish(SimEventTypes.ScenarioStarted, def.id);
            RefreshMission();
        }

        void Teleport(string point)
        {
            var env = Sim.Env;
            if (env == null || Sim.Player == null) return;
            switch ((point ?? "hall").ToLowerInvariant())
            {
                case "supervision": Sim.Player.TeleportTo(env.SpawnSupervision, env.SpawnSupervisionYaw); break;
                case "secure": Sim.Player.TeleportTo(env.SpawnSecure, env.SpawnSecureYaw); break;
                case "door": Sim.Player.TeleportTo(env.SpawnDoor, env.SpawnDoorYaw); break;
                default: Sim.Player.TeleportTo(env.SpawnHall, env.SpawnHallYaw); break;
            }
        }

        void Update()
        {
            if (State != RunState.Running || Current == null) return;
            float t = Time.time - m_StartTime;

            while (m_TimelineIndex < m_Timeline.Count && m_Timeline[m_TimelineIndex].time <= t)
            {
                Execute(m_Timeline[m_TimelineIndex]);
                m_TimelineIndex++;
            }

            m_Mission.SetTimer(t, Current.timeLimitSeconds);

            if (t >= Current.timeLimitSeconds) { EndScenario("temps écoulé"); return; }
            if (m_EndAt > 0f && Time.time >= m_EndAt) { EndScenario("objectifs atteints"); return; }

            if (m_Panel.Visible && m_PauseView && m_PauseTitle != null)
                m_PauseTitle.text = Current.title + "  <size=22>(" + MissionPanel.Format(t) + ")</size>";
        }

        void Execute(ScriptedAction a)
        {
            string action = (a.action ?? "").Trim().ToUpperInvariant();
            string param = a.param ?? "";
            m_Logger.Note("ACTION", action + (param.Length > 0 ? ":" + param : ""));
            switch (action)
            {
                case "NPC_PASS_AND_BLOCK":
                    if (Sim.Npc != null && Sim.Env != null)
                        Sim.Npc.PassAndBlock(Sim.Env, new BadgeSpec { holder = string.IsNullOrEmpty(param) ? "Livreur" : param, number = "004512", authorized = true });
                    break;
                case "NPC_FORCE_DOOR":
                    if (Sim.Npc != null && Sim.Env != null) Sim.Npc.ForceDoor(Sim.Env, ParseFloat(param, 70f));
                    break;
                case "PLACE_OBSTACLE":
                    if (Sim.Obstacle != null) Sim.Obstacle.Place();
                    if (Sim.Door != null) Sim.Door.SetOpenTarget(DoorSystem.BlockedAngle);
                    break;
                case "SET_AUTOCLOSE":
                    if (Sim.Door != null) Sim.Door.AutoCloseEnabled = !(param.Trim().ToLowerInvariant() == "false" || param.Trim() == "0");
                    break;
                case "SET_MODE":
                    if (Sim.Door != null)
                    {
                        var m = param.Trim().ToLowerInvariant();
                        Sim.Door.SetMode(m.StartsWith("lib") ? DoorMode.Libre : m.StartsWith("blo") ? DoorMode.Bloque : DoorMode.Controle);
                    }
                    break;
                case "MESSAGE":
                    m_Mission.ShowMessage(param, Palette.LedBlue, 9f);
                    if (Sim.Audio != null) Sim.Audio.PlayUiClick();
                    break;
                default:
                    Debug.LogWarning("[MetAccess] Action de scénario inconnue : " + a.action);
                    break;
            }
        }

        static float ParseFloat(string s, float fallback)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;
        }

        // =====================================================================
        // Évaluation
        // =====================================================================

        void OnEvent(SimEvent e)
        {
            if (State != RunState.Running || Current == null) return;
            m_Logger.Log(e);

            bool changed = false;
            foreach (var os in m_Objectives)
            {
                if (os.Done) continue;
                var o = os.Def;
                if (!Matches(e, o.eventType, o.eventDetail, o.condition)) continue;
                os.Done = true;
                os.DoneAt = Time.time - m_StartTime;
                changed = true;
                if (o.order > 0)
                {
                    foreach (var other in m_Objectives)
                    {
                        if (other.Done || other.Def.order <= 0 || other.Def.order >= o.order || !other.Def.required) continue;
                        os.OutOfOrder = true;
                    }
                    if (os.OutOfOrder)
                    {
                        m_OrderErrors++;
                        m_Logger.Note("ORDER_ERROR", o.id);
                        if (m_Hints) m_Mission.ShowMessage("Étape réalisée, mais pas dans l'ordre de la procédure.", Palette.Warn);
                    }
                }
                m_Logger.Note("OBJECTIVE_DONE", o.id);
                if (Sim.Audio != null) Sim.Audio.PlaySuccess();
                if (m_Hints && !os.OutOfOrder) m_Mission.ShowMessage("Étape validée : " + o.label, Palette.Good, 4f);
            }

            foreach (var m in Current.mistakes)
            {
                if (m == null || string.IsNullOrEmpty(m.id) || m_MistakesDone.Contains(m.id)) continue;
                if (!Matches(e, m.eventType, m.eventDetail, m.condition)) continue;
                m_MistakesDone.Add(m.id);
                m_MistakeList.Add(m);
                m_Logger.Note("MISTAKE", m.id);
                if (Sim.Audio != null) Sim.Audio.PlayUiError();
                m_Mission.ShowMessage("Attention : " + (string.IsNullOrEmpty(m.feedback) ? m.label : m.feedback), Palette.Bad, 9f);
            }

            if (changed)
            {
                if (Current.endWhenObjectivesDone && AllRequiredDone() && m_EndAt < 0f) m_EndAt = Time.time + 2.5f;
                RefreshMission();
                if (m_Panel.Visible && m_PauseView) BuildPause();
            }
        }

        bool Matches(SimEvent e, string type, string detail, string condition)
        {
            if (string.IsNullOrEmpty(type) || e.Type != type) return false;
            if (!string.IsNullOrEmpty(detail))
            {
                if (e.Detail == null || e.Detail.IndexOf(detail, StringComparison.OrdinalIgnoreCase) < 0) return false;
            }
            return CheckCondition(condition);
        }

        /// <summary>Conditions combinables avec « & » : ALARM_ACTIVE, NO_ALARM_ACTIVE, NO_ALARM_LISTED, ALARM_UNACK, DOOR_OPEN, DOOR_CLOSED, DOOR_BLOCKED, AFTER:id, BEFORE:id.</summary>
        bool CheckCondition(string condition)
        {
            if (string.IsNullOrEmpty(condition)) return true;
            foreach (var raw in condition.Split('&'))
            {
                var c = raw.Trim();
                if (c.Length == 0) continue;
                var up = c.ToUpperInvariant();
                bool ok;
                if (up.StartsWith("AFTER:")) ok = IsDone(c.Substring(6).Trim());
                else if (up.StartsWith("BEFORE:")) ok = !IsDone(c.Substring(7).Trim());
                else switch (up)
                {
                    case "ALARM_ACTIVE": ok = Sim.Alarms != null && Sim.Alarms.AnyActive; break;
                    case "NO_ALARM_ACTIVE": ok = Sim.Alarms == null || !Sim.Alarms.AnyActive; break;
                    case "NO_ALARM_LISTED": ok = Sim.Alarms == null || Sim.Alarms.Alarms.Count == 0; break;
                    case "ALARM_UNACK": ok = Sim.Alarms != null && Sim.Alarms.AnyUnacknowledged; break;
                    case "DOOR_OPEN": ok = Sim.Door != null && Sim.Door.Opened; break;
                    case "DOOR_CLOSED": ok = Sim.Door != null && !Sim.Door.Opened; break;
                    case "DOOR_BLOCKED": ok = Sim.Door != null && Sim.Door.Blocked; break;
                    default:
                        Debug.LogWarning("[MetAccess] Condition inconnue : " + c);
                        ok = true; break;
                }
                if (!ok) return false;
            }
            return true;
        }

        bool IsDone(string id)
        {
            foreach (var o in m_Objectives) if (o.Def.id == id) return o.Done;
            return false;
        }

        bool AllRequiredDone()
        {
            foreach (var o in m_Objectives) if (o.Def.required && !o.Done) return false;
            return true;
        }

        ObjectiveState NextObjective()
        {
            ObjectiveState best = null;
            foreach (var o in m_Objectives)
            {
                if (o.Done || !o.Def.required) continue;
                if (best == null) { best = o; continue; }
                int a = o.Def.order <= 0 ? int.MaxValue : o.Def.order;
                int b = best.Def.order <= 0 ? int.MaxValue : best.Def.order;
                if (a < b) best = o;
            }
            return best;
        }

        void RefreshMission()
        {
            int done = 0;
            foreach (var o in m_Objectives) if (o.Done) done++;
            var next = NextObjective();
            var sb = new StringBuilder();
            sb.Append("<b>Étapes : ").Append(done).Append(" / ").Append(m_Objectives.Count).Append("</b>\n");
            if (next == null) sb.Append("Toutes les étapes obligatoires sont réalisées.");
            else if (m_Hints)
            {
                sb.Append(next.Def.label);
                if (!string.IsNullOrEmpty(next.Def.hint)) sb.Append("\n<color=#A8C8FF>").Append(next.Def.hint).Append("</color>");
            }
            else sb.Append("<color=#B0B8C0>Aides désactivées : appliquez la procédure.</color>");
            m_Mission.SetObjective(sb.ToString());
        }

        // =====================================================================
        // Pause / fin
        // =====================================================================

        void ShowPause()
        {
            m_PauseView = true;
            BuildPause();
            m_Panel.Show(true);
            m_Panel.PlaceInFront(Sim.HeadOrNull);
        }

        void BuildPause()
        {
            var p = m_Panel;
            p.Clear();
            m_PauseTitle = p.Title(Current.title + "  <size=22>(" + MissionPanel.Format(Elapsed) + ")</size>");
            p.Text(Current.briefing ?? "", 36, 76, 928, 150, 18, TextAnchor.UpperLeft, Palette.TextDim);
            var sb = new StringBuilder();
            foreach (var o in m_Objectives)
            {
                if (o.Done) sb.Append("<color=#50D070>[fait]</color>  ").Append(o.Def.label).Append('\n');
                else if (m_Hints) sb.Append("<color=#B0B8C0>[ à faire ]</color>  ").Append(o.Def.label).Append(o.Def.required ? "" : " (facultatif)").Append('\n');
            }
            if (!m_Hints) sb.Append("<color=#B0B8C0>Les étapes restantes sont masquées (aides désactivées).</color>");
            p.Box(36, 232, 928, 320, Palette.PanelBgLight);
            p.Text(sb.ToString(), 52, 242, 896, 300, 19);
            p.PrimaryButton("Reprendre", 36, 572, 300, 64, () => { m_Panel.Show(false); m_PauseView = false; }, 24);
            p.Button("Terminer l'exercice", 350, 572, 300, 64, FinishByUser, 22);
            p.Button("Abandonner (menu)", 664, 572, 300, 64, Abandon, 22);
        }

        void FinishByUser() { if (State == RunState.Running) EndScenario("terminé par l'apprenant"); }

        void Abandon()
        {
            if (State != RunState.Running) { ShowMenu(); return; }
            m_EndReason = "abandon";
            m_FinalElapsed = Time.time - m_StartTime;
            var r = ComputeResult();
            r.Verdict = "Abandon";
            m_Logger.End(r);
            State = RunState.Menu;
            ShowMenu();
        }

        void EndScenario(string reason)
        {
            if (State != RunState.Running) return;
            m_EndReason = reason;
            m_FinalElapsed = Time.time - m_StartTime;
            EventBus.Publish(SimEventTypes.ScenarioEnded, reason);
            m_Mission.Show(false);
            if (Sim.Npc != null) Sim.Npc.Hide();

            if (Current.quiz != null && Current.quiz.Length > 0)
            {
                State = RunState.Quiz;
                m_QuizIndex = 0; m_QuizCorrect = 0; m_QuizPoints = 0; m_QuizAnswered = false;
                BuildQuiz();
                Present();
            }
            else FinishSession();
        }

        void BuildQuiz()
        {
            var q = Current.quiz[m_QuizIndex];
            var p = m_Panel;
            p.Clear();
            p.Title("Question " + (m_QuizIndex + 1) + " / " + Current.quiz.Length);
            p.Text(q.question, 36, 80, 928, 110, 24);
            float y = 196;
            var choices = q.choices ?? new string[0];
            for (int i = 0; i < choices.Length && i < 4; i++)
            {
                int idx = i;
                var b = p.Button(choices[i], 36, y, 928, 62, () => AnswerQuiz(idx), 21);
                b.Text.alignment = TextAnchor.MiddleLeft;
                b.SetLabel("  " + (char)('A' + i) + ".  " + choices[i]);
                y += 70;
            }
        }

        void AnswerQuiz(int idx)
        {
            if (m_QuizAnswered) return;
            m_QuizAnswered = true;
            var q = Current.quiz[m_QuizIndex];
            bool ok = idx == q.correctIndex;
            if (ok) { m_QuizCorrect++; m_QuizPoints += q.points; }
            EventBus.Publish(SimEventTypes.QuizAnswered, (m_QuizIndex + 1) + ":" + (ok ? "OK" : "KO"));
            m_Logger.Note(SimEventTypes.QuizAnswered, (m_QuizIndex + 1) + ":" + idx + ":" + (ok ? "OK" : "KO"));
            if (Sim.Audio != null) { if (ok) Sim.Audio.PlaySuccess(); else Sim.Audio.PlayUiError(); }

            var p = m_Panel;
            p.Clear();
            p.Title("Question " + (m_QuizIndex + 1) + " / " + Current.quiz.Length);
            p.Text(q.question, 36, 80, 928, 100, 22, TextAnchor.UpperLeft, Palette.TextDim);
            var choices = q.choices ?? new string[0];
            string good = q.correctIndex >= 0 && q.correctIndex < choices.Length ? choices[q.correctIndex] : "";
            p.Box(36, 190, 928, 360, Palette.PanelBgLight);
            p.Text((ok ? "<color=#50D070><b>Bonne réponse.</b></color>" : "<color=#FF7070><b>Réponse incorrecte.</b></color>") +
                   "\n\nRéponse attendue : <b>" + good + "</b>\n\n" + (q.explanation ?? ""), 56, 204, 888, 336, 22);
            bool last = m_QuizIndex >= Current.quiz.Length - 1;
            p.PrimaryButton(last ? "Voir le bilan" : "Question suivante", 584, 572, 380, 64, () =>
            {
                if (last) FinishSession();
                else { m_QuizIndex++; m_QuizAnswered = false; BuildQuiz(); }
            }, 24);
        }

        void FinishSession()
        {
            var r = ComputeResult();
            m_LastResult = r;
            m_Logger.End(r);
            State = RunState.Debrief;
            BuildDebrief(r);
            Present();
        }

        ScenarioResult ComputeResult()
        {
            var def = Current;
            var r = new ScenarioResult
            {
                Participant = SessionLogger.ParticipantName(m_Cfg),
                Group = m_Cfg.groupLabel,
                ScenarioId = def.id,
                ScenarioTitle = def.title,
                Scored = def.scored,
                VR = Sim.Player != null && Sim.Player.IsVR,
                HintsEnabled = m_Hints,
                DurationSeconds = m_FinalElapsed,
                TargetSeconds = def.targetSeconds,
                EndReason = m_EndReason,
                OrderErrors = m_OrderErrors,
                MistakeCount = m_MistakeList.Count,
                QuizCorrect = m_QuizCorrect,
                QuizTotal = def.quiz.Length,
            };

            int earned = 0, max = 0;
            foreach (var o in m_Objectives)
            {
                max += o.Def.points;
                r.ObjectivesTotal++;
                if (o.Done)
                {
                    earned += o.Def.points;
                    r.ObjectivesDone++;
                    r.ObjectiveLines.Add("<color=#50D070>[OK]</color> " + o.Def.label + (o.OutOfOrder ? " <color=#FFB040>(hors ordre)</color>" : "") + "  <size=14>" + MissionPanel.Format(o.DoneAt) + "</size>");
                }
                else
                {
                    if (o.Def.required) r.RequiredMissing++;
                    r.ObjectiveLines.Add("<color=#FF7070>[--]</color> " + o.Def.label + (o.Def.required ? "" : " (facultatif)"));
                }
            }
            int penalties = m_OrderErrors * 5;
            foreach (var m in m_MistakeList)
            {
                penalties += m.penalty;
                r.MistakeLines.Add("<color=#FF7070>" + m.label + "</color>" + (string.IsNullOrEmpty(m.feedback) ? "" : " – " + m.feedback));
            }
            int quizMax = 0;
            foreach (var q in def.quiz) if (q != null) quizMax += q.points;
            earned += m_QuizPoints;
            max += quizMax;

            r.PointsEarned = Mathf.Max(0, earned - penalties);
            r.PointsMax = max;
            r.ScorePercent = max > 0 ? Mathf.Clamp(Mathf.RoundToInt(100f * (earned - penalties) / max), 0, 100) : 100;

            if (!def.scored) r.Verdict = r.RequiredMissing == 0 ? "Prise en main réussie" : "Prise en main incomplète";
            else if (r.ScorePercent >= 80 && r.RequiredMissing == 0) r.Verdict = "Maîtrisé";
            else if (r.ScorePercent >= 50) r.Verdict = "À consolider";
            else r.Verdict = "Non acquis";
            return r;
        }

        void BuildDebrief(ScenarioResult r)
        {
            var p = m_Panel;
            p.Clear();
            p.Title("Bilan – " + Current.title);
            Color vc = r.Verdict == "Maîtrisé" || r.Verdict == "Prise en main réussie" ? Palette.Good : r.Verdict == "À consolider" ? Palette.Warn : Palette.Bad;
            p.Box(36, 76, 290, 120, Palette.PanelBgLight);
            p.Text(Current.scored ? r.ScorePercent + " %" : "–", 36, 80, 290, 70, 52, TextAnchor.MiddleCenter, vc).fontStyle = FontStyle.Bold;
            p.Text(r.Verdict, 36, 148, 290, 40, 22, TextAnchor.MiddleCenter, vc);

            string time = MissionPanel.Format(r.DurationSeconds) + " (cible " + MissionPanel.Format(r.TargetSeconds) + ")";
            p.Text("Durée : " + time + "\nÉtapes : " + r.ObjectivesDone + " / " + r.ObjectivesTotal +
                   "   •   Erreurs : " + r.MistakeCount + "   •   Hors ordre : " + r.OrderErrors +
                   (r.QuizTotal > 0 ? "\nQuiz : " + r.QuizCorrect + " / " + r.QuizTotal : "") +
                   "\nFin : " + r.EndReason + (r.HintsEnabled ? "   •   aides activées" : ""),
                   344, 80, 620, 116, 19);

            var sb = new StringBuilder();
            int lines = 0;
            foreach (var l in r.ObjectiveLines) { if (lines++ < 9) sb.Append(l).Append('\n'); }
            if (r.MistakeLines.Count > 0)
            {
                sb.Append("\n<b>Erreurs :</b>\n");
                int k = 0;
                foreach (var l in r.MistakeLines) { if (k++ < 3) sb.Append(l).Append('\n'); }
            }
            if (!string.IsNullOrEmpty(Current.debriefNotes)) sb.Append("\n<color=#A8C8FF>").Append(Current.debriefNotes).Append("</color>");
            p.Box(36, 206, 928, 352, Palette.PanelBgLight);
            p.Text(sb.ToString(), 52, 214, 896, 338, 16);

            p.Button("Menu", 36, 572, 220, 64, ShowMenu, 24);
            p.Button("Recommencer", 270, 572, 300, 64, () => ShowBriefing(Current), 24);
            var next = NextScenario();
            if (next != null) p.PrimaryButton("Exercice suivant", 584, 572, 380, 64, () => ShowBriefing(next), 24);
        }

        ScenarioDefinition NextScenario()
        {
            int i = m_Scenarios.IndexOf(Current);
            return i >= 0 && i + 1 < m_Scenarios.Count ? m_Scenarios[i + 1] : null;
        }
    }
}
