using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Poste de supervision pédagogique (inspiré de l'exploitation MICRO-SESAME, sans prétendre le reproduire) :
    ///  - synoptique des propriétés de l'objet porte ;
    ///  - liste des alarmes acquittables avec code couleur ;
    ///  - journal des événements (lignes consultables) ;
    ///  - télécommandes Unlock / SetMode et mise hors surveillance ;
    ///  - téléphone et main courante.
    /// </summary>
    public class SupervisionStation : MonoBehaviour
    {
        const int AlarmRows = 4;
        const int JournalRows = 7;

        class PropRow { public Image Dot; public Text Value; public Func<int> State; public Func<string> Text; }
        class AlarmRow { public Image Bg; public Text Clock, Label, Location, State; public Image Outline; public Interactable Click; }
        class JournalRow { public Image Bg; public Text Text; public Interactable Click; }

        readonly List<PropRow> m_Props = new List<PropRow>();
        readonly List<AlarmRow> m_AlarmRows = new List<AlarmRow>();
        readonly List<JournalRow> m_JournalRows = new List<JournalRow>();
        AlarmRecord m_Selected;
        Text m_Clock, m_AlarmCount, m_PhoneFeedback, m_DoorTitle;
        UIButton m_AckButton, m_InhibitButton, m_ModeControle, m_ModeLibre, m_ModeBloque;
        AudioSource m_AlarmLoop;
        bool m_Dirty = true;
        AppConfig m_Cfg;

        public static SupervisionStation Create(Transform parent, AppConfig cfg)
        {
            var go = Shapes.Empty("SupervisionStation", parent, Vector3.zero);
            var s = go.AddComponent<SupervisionStation>();
            s.m_Cfg = cfg;
            s.Build();
            return s;
        }

        void Build()
        {
            // Écran
            Shapes.Box("Monitor_Bezel", transform, new Vector3(-5.5f, 1.25f, 6.535f), new Vector3(1.28f, 0.76f, 0.04f), Palette.Dark);
            Shapes.Box("Monitor_Stand", transform, new Vector3(-5.5f, 0.8f, 6.56f), new Vector3(0.08f, 0.12f, 0.06f), Palette.Dark, false);
            var canvas = UIFactory.CreateCanvas("SupervisionScreen", transform, new Vector3(-5.5f, 1.25f, 6.51f), Quaternion.identity, new Vector2(1.2f, 0.68f));
            var rt = (RectTransform)canvas.transform;
            UIFactory.Panel(rt, "Bg", new Color(0.93f, 0.94f, 0.96f));

            // En-tête
            UIFactory.Panel(rt, "Header", new Color(0.12f, 0.2f, 0.32f), 0, 0, 1200, 44);
            UIFactory.Label(rt, "HeaderText", "SUPERVISION – Contrôle d'accès   <size=16>(simulation pédagogique)</size>", 24, Color.white, TextAnchor.MiddleLeft, 14, 0, 900, 44).fontStyle = FontStyle.Bold;
            m_Clock = UIFactory.Label(rt, "Clock", "", 22, Color.white, TextAnchor.MiddleRight, 900, 0, 286, 44);

            BuildSynoptic(rt);
            BuildAlarms(rt);
            BuildJournal(rt);

            // Panneau téléphone / main courante (sur le bureau, à gauche)
            BuildPhonePanel();

            // Sonnerie tant qu'une alarme n'est pas acquittée
            if (Sim.Audio != null) m_AlarmLoop = Sim.Audio.CreateLoop(transform, new Vector3(-5.5f, 1.2f, 6.4f), true, 0.6f);

            var area = Interactable.Add(Shapes.Box("Monitor_Back", transform, new Vector3(-5.5f, 1.25f, 6.56f), new Vector3(1.2f, 0.7f, 0.01f), Palette.Dark), "Poste de supervision", "", null);
            area.ShowTooltip = false;
        }

        // ------------------------------------------------------------------
        void BuildSynoptic(RectTransform rt)
        {
            UIFactory.Panel(rt, "SynBg", Color.white, 10, 54, 425, 616);
            m_DoorTitle = UIFactory.Label(rt, "SynTitle", "Synoptique – " + m_Cfg.doorName, 20, Palette.Dark, TextAnchor.MiddleLeft, 20, 56, 410, 34);
            m_DoorTitle.fontStyle = FontStyle.Bold;

            AddProp(rt, "Mode", () => 0, () => DoorSystem.ModeLabel(Sim.Door.Mode));
            AddProp(rt, "Opened (état d'ouverture)", () => Sim.Door.Opened ? 1 : 0, () => Sim.Door.Opened ? "Ouverte" : "Fermée");
            AddProp(rt, "Locked (verrouillage)", () => Sim.Door.Locked ? 0 : 1, () => Sim.Door.Locked ? "Verrouillée" : "Déverrouillée");
            AddProp(rt, "ManualUnlockRequested (BP)", () => Sim.Door.ManualUnlockRequested ? 1 : 0, () => Sim.Door.ManualUnlockRequested ? "Actionné" : "Repos");
            AddProp(rt, "OpenedTooLong (POTL)", () => AlarmState(AlarmTypes.Potl), () => AlarmValue(AlarmTypes.Potl, Sim.Door.OpenedTooLong));
            AddProp(rt, "UnexpectedOpening", () => AlarmState(AlarmTypes.Unexpected), () => AlarmValue(AlarmTypes.Unexpected, Sim.Door.UnexpectedOpening));
            AddProp(rt, "EmergencyDoorReleasedPressed", () => AlarmState(AlarmTypes.Emergency), () => AlarmValue(AlarmTypes.Emergency, Sim.Door.EmergencyReleasePressed));
            AddProp(rt, "Surveillance", () => Sim.Door.Inhibited ? 4 : 0, () => Sim.Door.Inhibited ? "INHIBÉE" : "Active");

            UIFactory.Label(rt, "CmdTitle", "Télécommandes", 18, Palette.Dark, TextAnchor.MiddleLeft, 20, 452, 410, 28).fontStyle = FontStyle.Bold;
            UIFactory.Button(rt, "BtnUnlock", "Unlock (déverrouiller)", 20, 484, 405, 44, () => Op(() => Sim.Door.RemoteUnlock()), 20);
            m_ModeControle = UIFactory.Button(rt, "BtnModeC", "Contrôlé", 20, 536, 131, 44, () => Op(() => Sim.Door.SetMode(DoorMode.Controle)), 18);
            m_ModeLibre = UIFactory.Button(rt, "BtnModeL", "Libre", 157, 536, 131, 44, () => Op(() => Sim.Door.SetMode(DoorMode.Libre)), 18);
            m_ModeBloque = UIFactory.Button(rt, "BtnModeB", "Bloqué", 294, 536, 131, 44, () => Op(() => Sim.Door.SetMode(DoorMode.Bloque)), 18);
            m_InhibitButton = UIFactory.Button(rt, "BtnInhibit", "Inhiber la surveillance de la porte", 20, 594, 405, 44, () => Op(() => Sim.Door.SetInhibited(!Sim.Door.Inhibited)), 18);
            m_InhibitButton.SetColors(new Color(0.45f, 0.3f, 0.2f), new Color(0.6f, 0.4f, 0.25f));
        }

        static int AlarmState(string type)
        {
            if (Sim.Alarms == null) return 0;
            foreach (var a in Sim.Alarms.Alarms)
            {
                if (a.Type != type) continue;
                switch (a.VisualState)
                {
                    case AlarmVisualState.ActiveUnacknowledged: return 2;
                    case AlarmVisualState.ActiveAcknowledged: return 3;
                    default: return 5;
                }
            }
            return 0;
        }

        static string AlarmValue(string type, bool raw)
        {
            int s = AlarmState(type);
            switch (s)
            {
                case 2: return "ALARME – à acquitter";
                case 3: return "ALARME – acquittée";
                case 5: return "Terminée – à acquitter";
                default: return raw ? "Actif" : "Normal";
            }
        }

        void AddProp(RectTransform rt, string name, Func<int> state, Func<string> text)
        {
            int i = m_Props.Count;
            float y = 96 + i * 44;
            UIFactory.Panel(rt, "PropBg" + i, i % 2 == 0 ? new Color(0.96f, 0.97f, 0.98f) : Color.white, 14, y, 417, 42);
            var dot = UIFactory.Panel(rt, "PropDot" + i, Palette.NormalState, 22, y + 11, 20, 20);
            UIFactory.Label(rt, "PropName" + i, name, 15, Palette.Dark, TextAnchor.MiddleLeft, 50, y, 230, 42);
            var val = UIFactory.Label(rt, "PropVal" + i, "", 15, Palette.Dark, TextAnchor.MiddleRight, 270, y, 155, 42);
            val.fontStyle = FontStyle.Bold;
            m_Props.Add(new PropRow { Dot = dot, Value = val, State = state, Text = text });
        }

        // ------------------------------------------------------------------
        void BuildAlarms(RectTransform rt)
        {
            UIFactory.Panel(rt, "AlarmBg", Color.white, 445, 54, 745, 310);
            UIFactory.Label(rt, "AlarmTitle", "Alarmes", 20, Palette.Dark, TextAnchor.MiddleLeft, 455, 56, 300, 34).fontStyle = FontStyle.Bold;
            m_AlarmCount = UIFactory.Label(rt, "AlarmCount", "", 16, Palette.Dark, TextAnchor.MiddleRight, 760, 56, 420, 34);

            UIFactory.Panel(rt, "AlarmHeader", new Color(0.82f, 0.85f, 0.9f), 450, 92, 735, 28);
            UIFactory.Label(rt, "H1", "Heure", 14, Palette.Dark, TextAnchor.MiddleLeft, 458, 92, 90, 28);
            UIFactory.Label(rt, "H2", "Alarme", 14, Palette.Dark, TextAnchor.MiddleLeft, 548, 92, 300, 28);
            UIFactory.Label(rt, "H3", "Lieu", 14, Palette.Dark, TextAnchor.MiddleLeft, 848, 92, 150, 28);
            UIFactory.Label(rt, "H4", "État", 14, Palette.Dark, TextAnchor.MiddleLeft, 1000, 92, 185, 28);

            for (int i = 0; i < AlarmRows; i++)
            {
                float y = 122 + i * 44;
                var row = new AlarmRow();
                row.Outline = UIFactory.Panel(rt, "AlarmSel" + i, Palette.Accent, 448, y - 2, 739, 44);
                row.Bg = UIFactory.Panel(rt, "AlarmRow" + i, Color.white, 452, y + 2, 731, 36);
                row.Clock = UIFactory.Label(rt, "AClock" + i, "", 15, Palette.Dark, TextAnchor.MiddleLeft, 458, y, 90, 40);
                row.Label = UIFactory.Label(rt, "ALabel" + i, "", 15, Palette.Dark, TextAnchor.MiddleLeft, 548, y, 300, 40);
                row.Location = UIFactory.Label(rt, "ALoc" + i, "", 13, Palette.Dark, TextAnchor.MiddleLeft, 848, y, 150, 40);
                row.State = UIFactory.Label(rt, "AState" + i, "", 13, Palette.Dark, TextAnchor.MiddleLeft, 1000, y, 185, 40);
                int idx = i;
                row.Click = UIFactory.MakeClickable(row.Bg.rectTransform, 731, 36, () => Op(() => SelectRow(idx)));
                m_AlarmRows.Add(row);
            }

            m_AckButton = UIFactory.Button(rt, "BtnAck", "Acquitter l'alarme sélectionnée", 452, 304, 340, 50, () => Op(AcknowledgeSelected), 18);
            m_AckButton.SetColors(new Color(0.15f, 0.45f, 0.75f), new Color(0.25f, 0.58f, 0.9f));
            UIFactory.Label(rt, "Legend",
                "<color=#D01414>■</color> rouge : en cours, à acquitter\n" +
                "<color=#888888>□</color> blanc / texte rouge : acquittée, cause toujours présente\n" +
                "<color=#E8A020>■</color> orange : terminée, reste à acquitter",
                12, Palette.Dark, TextAnchor.MiddleLeft, 805, 300, 380, 60);
        }

        void SelectRow(int idx)
        {
            var list = Sim.Alarms.Alarms;
            m_Selected = idx < list.Count ? list[idx] : null;
            m_Dirty = true;
        }

        void AcknowledgeSelected()
        {
            var list = Sim.Alarms.Alarms;
            if (m_Selected == null || !Contains(list, m_Selected))
                m_Selected = list.Count > 0 ? list[0] : null;
            if (m_Selected != null) Sim.Alarms.Acknowledge(m_Selected);
            m_Dirty = true;
        }

        static bool Contains(IReadOnlyList<AlarmRecord> list, AlarmRecord a)
        {
            foreach (var x in list) if (x == a) return true;
            return false;
        }

        // ------------------------------------------------------------------
        void BuildJournal(RectTransform rt)
        {
            UIFactory.Panel(rt, "JournalBg", Color.white, 445, 372, 745, 298);
            UIFactory.Label(rt, "JournalTitle", "Journal des événements  <size=13>(pointez une ligne pour la consulter)</size>", 18, Palette.Dark, TextAnchor.MiddleLeft, 455, 374, 720, 30).fontStyle = FontStyle.Bold;
            for (int i = 0; i < JournalRows; i++)
            {
                float y = 406 + i * 37;
                var row = new JournalRow();
                row.Bg = UIFactory.Panel(rt, "JRow" + i, i % 2 == 0 ? new Color(0.96f, 0.97f, 0.98f) : Color.white, 450, y, 735, 35);
                row.Text = UIFactory.Label(rt, "JText" + i, "", 15, Palette.Dark, TextAnchor.MiddleLeft, 458, y, 722, 35);
                int idx = i;
                row.Click = UIFactory.MakeClickable(row.Bg.rectTransform, 735, 35, () => Op(() => ConsultJournal(idx)));
                row.Click.HoverChanged += h => m_Dirty = true;
                m_JournalRows.Add(row);
            }
        }

        void ConsultJournal(int idx)
        {
            var entries = Sim.Journal.Entries;
            if (idx >= entries.Count) return;
            var e = entries[idx];
            EventBus.Publish(SimEventTypes.JournalConsulted, e.Text);
            if (Sim.Tooltip != null)
                Sim.Tooltip.Pin("Événement " + e.Clock, e.Text, m_JournalRows[idx].Bg.transform.position, 5f);
        }

        // ------------------------------------------------------------------
        void BuildPhonePanel()
        {
            // Téléphone (décor)
            Shapes.Box("Phone_Base", transform, new Vector3(-6.3f, 0.79f, 6.35f), new Vector3(0.2f, 0.06f, 0.22f), Palette.Dark);
            Shapes.Box("Phone_Handset", transform, new Vector3(-6.3f, 0.835f, 6.35f), new Vector3(0.06f, 0.04f, 0.22f), new Color(0.2f, 0.2f, 0.22f), false);

            var canvas = UIFactory.CreateCanvas("PhonePanel", transform, new Vector3(-6.45f, 0.98f, 5.98f), Quaternion.Euler(35f, -20f, 0f), new Vector2(0.5f, 0.42f));
            var rt = (RectTransform)canvas.transform;
            UIFactory.Panel(rt, "Bg", Palette.PanelBg);
            UIFactory.Label(rt, "Title", "Téléphone & main courante", 22, Palette.TextMain, TextAnchor.MiddleLeft, 14, 6, 470, 36).fontStyle = FontStyle.Bold;
            float y = 46;
            foreach (var c in m_Cfg.contacts)
            {
                if (c == null || string.IsNullOrEmpty(c.id)) continue;
                var contact = c;
                UIFactory.Button(rt, "Call_" + c.id, "Appeler : " + c.label, 14, y, 472, 46, () => Op(() => Call(contact)), 18);
                y += 52;
                if (y > 260) break;
            }
            var report = UIFactory.Button(rt, "BtnReport", "Consigner l'événement (main courante)", 14, 318, 472, 46, () => Op(SubmitReport), 18);
            report.SetColors(new Color(0.2f, 0.45f, 0.3f), new Color(0.28f, 0.6f, 0.4f));
            m_PhoneFeedback = UIFactory.Label(rt, "Feedback", "", 15, Palette.TextDim, TextAnchor.MiddleLeft, 14, 370, 472, 44);
        }

        void Call(CallContact c)
        {
            Sim.Journal.Add("Appel opérateur → " + c.label, JournalLevel.Operator);
            EventBus.Publish(SimEventTypes.CallMade, c.id);
            m_PhoneFeedback.text = "Appel passé : " + c.label + " (simulé)";
        }

        void SubmitReport()
        {
            Sim.Journal.Add("Événement consigné dans la main courante", JournalLevel.Operator);
            EventBus.Publish(SimEventTypes.ReportSubmitted, Sim.Door.StateSummary());
            m_PhoneFeedback.text = "Main courante : événement consigné.";
        }

        // ------------------------------------------------------------------
        /// <summary>Toute action au poste signale aussi que l'opérateur a consulté la supervision.</summary>
        void Op(Action a)
        {
            a?.Invoke();
            PublishChecked();
            m_Dirty = true;
        }

        public void PublishChecked()
        {
            if (Sim.Alarms == null) return;
            EventBus.Publish(SimEventTypes.SupervisionChecked, Sim.Alarms.AnyActive ? "ACTIVE_ALARM" : "NO_ACTIVE_ALARM");
        }

        void OnEnable()
        {
            EventBus.Published += OnEvent;
        }

        void OnDisable()
        {
            EventBus.Published -= OnEvent;
        }

        void OnEvent(SimEvent e)
        {
            m_Dirty = true;
            if (e.Type == SimEventTypes.ZoneEntered && e.Detail == "supervision") PublishChecked();
        }

        public void ResetState()
        {
            m_Selected = null;
            if (m_PhoneFeedback != null) m_PhoneFeedback.text = "";
            m_Dirty = true;
        }

        // ------------------------------------------------------------------
        void Update()
        {
            if (Sim.Door == null || Sim.Alarms == null || Sim.Journal == null) return;
            m_Clock.text = DateTime.Now.ToString("dd/MM/yyyy  HH:mm:ss");

            // Sonnerie
            bool ring = Sim.Alarms.AnyUnacknowledged;
            if (m_AlarmLoop != null)
            {
                if (ring && !m_AlarmLoop.isPlaying) m_AlarmLoop.Play();
                else if (!ring && m_AlarmLoop.isPlaying) m_AlarmLoop.Stop();
            }

            bool blinkOn = Mathf.Repeat(Time.time, 1f) < 0.6f;

            // Synoptique
            foreach (var p in m_Props)
            {
                int s = p.State();
                p.Value.text = p.Text();
                Color c;
                switch (s)
                {
                    case 1: c = Palette.LedBlue; break;                                       // état logique à 1
                    case 2: c = blinkOn ? Palette.AlarmUnackBg : Color.white; break;          // alarme en attente d'acquittement
                    case 3: c = Palette.AlarmAckText; break;                                  // alarme en cours acquittée
                    case 4: c = Palette.Warn; break;                                          // inhibée
                    case 5: c = Palette.AlarmEndedBg; break;                                  // terminée, à acquitter
                    default: c = Palette.NormalState; break;
                }
                p.Dot.color = c;
            }
            m_ModeControle.SetSelected(Sim.Door.Mode == DoorMode.Controle);
            m_ModeLibre.SetSelected(Sim.Door.Mode == DoorMode.Libre);
            m_ModeBloque.SetSelected(Sim.Door.Mode == DoorMode.Bloque);
            m_InhibitButton.SetLabel(Sim.Door.Inhibited ? "Remettre la porte en surveillance" : "Inhiber la surveillance de la porte");

            // Alarmes
            var alarms = Sim.Alarms.Alarms;
            if (m_Selected != null && !Contains(alarms, m_Selected)) m_Selected = null;
            m_AlarmCount.text = alarms.Count == 0 ? "Aucune alarme" : alarms.Count + " alarme(s)";
            for (int i = 0; i < m_AlarmRows.Count; i++)
            {
                var row = m_AlarmRows[i];
                if (i < alarms.Count)
                {
                    var a = alarms[i];
                    Color bg, fg;
                    switch (a.VisualState)
                    {
                        case AlarmVisualState.ActiveUnacknowledged:
                            bg = blinkOn ? Palette.AlarmUnackBg : new Color(0.65f, 0.05f, 0.05f); fg = Palette.AlarmUnackText; break;
                        case AlarmVisualState.ActiveAcknowledged:
                            bg = Palette.AlarmAckBg; fg = Palette.AlarmAckText; break;
                        default:
                            bg = Palette.AlarmEndedBg; fg = Palette.AlarmEndedText; break;
                    }
                    row.Bg.color = bg;
                    row.Clock.text = a.Clock; row.Label.text = a.Label; row.Location.text = a.Location; row.State.text = a.StateText;
                    row.Clock.color = row.Label.color = row.Location.color = row.State.color = fg;
                    row.Outline.enabled = a == m_Selected;
                    row.Click.Interactive = true;
                    row.Bg.enabled = true;
                }
                else
                {
                    row.Bg.enabled = false;
                    row.Outline.enabled = false;
                    row.Clock.text = row.Label.text = row.Location.text = row.State.text = "";
                    row.Click.Interactive = false;
                }
            }
            m_AckButton.SetEnabled(alarms.Count > 0 && HasUnacked(alarms));

            // Journal
            if (m_Dirty)
            {
                var entries = Sim.Journal.Entries;
                for (int i = 0; i < m_JournalRows.Count; i++)
                {
                    var row = m_JournalRows[i];
                    if (i < entries.Count)
                    {
                        var e = entries[i];
                        string color;
                        switch (e.Level)
                        {
                            case JournalLevel.Alarm: color = "#C01010"; break;
                            case JournalLevel.Warning: color = "#B06000"; break;
                            case JournalLevel.Access: color = "#106020"; break;
                            case JournalLevel.Operator: color = "#1040A0"; break;
                            default: color = "#202020"; break;
                        }
                        row.Text.text = "<b>" + e.Clock + "</b>   <color=" + color + ">" + e.Text + "</color>";
                        row.Click.Interactive = true;
                        row.Bg.color = row.Click.IsHovered ? new Color(0.85f, 0.92f, 1f) : (i % 2 == 0 ? new Color(0.96f, 0.97f, 0.98f) : Color.white);
                    }
                    else
                    {
                        row.Text.text = "";
                        row.Click.Interactive = false;
                    }
                }
                m_Dirty = false;
            }
        }

        static bool HasUnacked(IReadOnlyList<AlarmRecord> list)
        {
            foreach (var a in list) if (!a.Acknowledged) return true;
            return false;
        }
    }
}
