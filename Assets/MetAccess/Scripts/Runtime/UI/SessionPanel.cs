using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Grand panneau flottant (menu, briefing, pause, quiz, débriefing).
    /// Son contenu est reconstruit à chaque changement d'écran par ScenarioRunner.
    /// </summary>
    public class SessionPanel : MonoBehaviour
    {
        public const float Width = 1000f;
        public const float Height = 660f;

        Canvas m_Canvas;
        RectTransform m_Content;
        public RectTransform Content => m_Content;
        public bool Visible => gameObject.activeSelf;

        public static SessionPanel Create()
        {
            var go = new GameObject("SessionPanel");
            var p = go.AddComponent<SessionPanel>();
            p.Build();
            return p;
        }

        void Build()
        {
            m_Canvas = UIFactory.CreateCanvas("SessionCanvas", transform, Vector3.zero, Quaternion.identity, new Vector2(Width / 1000f, Height / 1000f));
            m_Canvas.sortingOrder = 5;
            var rt = (RectTransform)m_Canvas.transform;
            UIFactory.Panel(rt, "Bg", Palette.PanelBg);
            UIFactory.Panel(rt, "TopBar", Palette.Accent, 0, 0, Width, 8);
            var go = new GameObject("Content", typeof(RectTransform));
            m_Content = (RectTransform)go.transform;
            m_Content.SetParent(rt, false);
            UIFactory.Stretch(m_Content);
        }

        public void Clear()
        {
            for (int i = m_Content.childCount - 1; i >= 0; i--)
            {
                var c = m_Content.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }
        }

        public void Show(bool show) { gameObject.SetActive(show); }

        /// <summary>Place le panneau devant le regard du joueur, en évitant de le noyer dans un mur.</summary>
        public void PlaceInFront(Transform head)
        {
            if (head == null) return;
            var fwd = head.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            float dist = 1.25f;
            var hits = Physics.RaycastAll(head.position, fwd, dist + 0.3f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<CharacterController>() != null) continue;
                dist = Mathf.Min(dist, Mathf.Max(0.55f, h.distance - 0.15f));
            }
            var pos = head.position + fwd * dist;
            pos.y = head.position.y - 0.08f;
            transform.position = pos;
            transform.rotation = UIFactory.FacingRotation(pos, head.position);
            float s = Mathf.Clamp(dist / 1.25f, 0.5f, 1f);
            transform.localScale = Vector3.one * s;
        }

        // ---------------------------------------------------------------
        // Raccourcis de mise en page
        // ---------------------------------------------------------------
        public Text Title(string text, float y = 20f)
        {
            var t = UIFactory.Label(m_Content, "Title", text, 34, Palette.TextMain, TextAnchor.MiddleLeft, 36, y, Width - 72, 50);
            t.fontStyle = FontStyle.Bold;
            return t;
        }

        public Text Text(string text, float x, float y, float w, float h, int size = 22, TextAnchor anchor = TextAnchor.UpperLeft, Color? color = null)
        {
            return UIFactory.Label(m_Content, "Text", text, size, color ?? Palette.TextMain, anchor, x, y, w, h);
        }

        public UIButton Button(string label, float x, float y, float w, float h, Action onClick, int size = 24)
        {
            return UIFactory.Button(m_Content, "Btn_" + label, label, x, y, w, h, onClick, size);
        }

        public UIButton PrimaryButton(string label, float x, float y, float w, float h, Action onClick, int size = 26)
        {
            return Button(label, x, y, w, h, onClick, size).SetColors(Palette.Accent, Palette.AccentHover);
        }

        public Image Box(float x, float y, float w, float h, Color c)
        {
            return UIFactory.Panel(m_Content, "Box", c, x, y, w, h);
        }
    }
}
