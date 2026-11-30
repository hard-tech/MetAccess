using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Petit panneau de mission : au poignet de la main non dominante en VR, en bas à gauche de l'écran en mode PC.
    /// Affiche le titre, le chrono, l'objectif courant (et l'aide si activée), le dernier message.
    /// </summary>
    public class MissionPanel : MonoBehaviour
    {
        Text m_Title, m_Timer, m_Objective, m_Message;
        UIButton m_Finish, m_Menu;
        float m_MessageUntil;
        float m_ConfirmUntil;
        Action m_OnFinish, m_OnAbandon;

        public static MissionPanel Create(Transform anchor, Action onFinish, Action onAbandon)
        {
            var go = new GameObject("MissionPanel");
            go.transform.SetParent(anchor, false);
            var p = go.AddComponent<MissionPanel>();
            p.m_OnFinish = onFinish;
            p.m_OnAbandon = onAbandon;
            p.Build();
            p.gameObject.SetActive(false);
            return p;
        }

        void Build()
        {
            // 260 x 180 mm
            var canvas = UIFactory.CreateCanvas("MissionCanvas", transform, new Vector3(0f, 0.09f, 0f), Quaternion.identity, new Vector2(0.26f, 0.18f));
            canvas.sortingOrder = 6;
            var rt = (RectTransform)canvas.transform;
            UIFactory.Panel(rt, "Bg", Palette.PanelBg);
            UIFactory.Panel(rt, "Accent", Palette.Accent, 0, 0, 260, 4);
            m_Title = UIFactory.Label(rt, "Title", "", 14, Palette.TextMain, TextAnchor.MiddleLeft, 8, 6, 180, 22);
            m_Title.fontStyle = FontStyle.Bold;
            m_Timer = UIFactory.Label(rt, "Timer", "", 14, Palette.TextMain, TextAnchor.MiddleRight, 180, 6, 72, 22);
            m_Objective = UIFactory.Label(rt, "Objective", "", 12, Palette.TextMain, TextAnchor.UpperLeft, 8, 30, 244, 70);
            m_Message = UIFactory.Label(rt, "Message", "", 11, Palette.Warn, TextAnchor.UpperLeft, 8, 100, 244, 44);
            m_Finish = UIFactory.Button(rt, "Finish", "Terminer", 8, 148, 118, 26, OnFinish, 12);
            m_Menu = UIFactory.Button(rt, "Menu", "Abandonner", 134, 148, 118, 26, OnMenu, 12);
        }

        void OnFinish() { m_OnFinish?.Invoke(); }

        void OnMenu()
        {
            if (Time.time < m_ConfirmUntil) { m_ConfirmUntil = 0f; m_OnAbandon?.Invoke(); return; }
            m_ConfirmUntil = Time.time + 3f;
            m_Menu.SetLabel("Confirmer ?");
            m_Menu.SetColors(new Color(0.6f, 0.15f, 0.15f), new Color(0.8f, 0.2f, 0.2f));
        }

        public void Show(bool show)
        {
            gameObject.SetActive(show);
            m_ConfirmUntil = 0f;
            if (m_Menu != null) { m_Menu.SetLabel("Abandonner"); m_Menu.SetColors(Palette.Button, Palette.ButtonHover); }
        }

        public void SetTitle(string title) { m_Title.text = title; }

        public void SetObjective(string text) { m_Objective.text = text; }

        public void SetTimer(float elapsed, float limit)
        {
            m_Timer.text = Format(elapsed) + " / " + Format(limit);
            m_Timer.color = limit - elapsed < 60f ? Palette.Warn : Palette.TextMain;
        }

        public void ShowMessage(string text, Color color, float seconds = 7f)
        {
            m_Message.text = text;
            m_Message.color = color;
            m_MessageUntil = Time.time + seconds;
        }

        public static string Format(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        void Update()
        {
            if (m_MessageUntil > 0f && Time.time > m_MessageUntil) { m_Message.text = ""; m_MessageUntil = 0f; }
            if (m_ConfirmUntil > 0f && Time.time > m_ConfirmUntil)
            {
                m_ConfirmUntil = 0f;
                m_Menu.SetLabel("Abandonner");
                m_Menu.SetColors(Palette.Button, Palette.ButtonHover);
            }
        }
    }
}
