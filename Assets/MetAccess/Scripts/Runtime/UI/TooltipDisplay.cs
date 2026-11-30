using UnityEngine;
using UnityEngine.UI;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Info-bulle flottante : nom de l'équipement survolé, rôle et état en direct.
    /// Peut aussi être « épinglée » quelques secondes (après inspection).
    /// </summary>
    public class TooltipDisplay : MonoBehaviour
    {
        Canvas m_Canvas;
        Text m_Title, m_Body;
        Image m_Bg;
        Interactable m_Current;
        float m_PinnedUntil;
        Vector3 m_PinnedPos;

        public static TooltipDisplay Create()
        {
            var go = new GameObject("Tooltip");
            var t = go.AddComponent<TooltipDisplay>();
            t.Build();
            return t;
        }

        void Build()
        {
            m_Canvas = UIFactory.CreateCanvas("TooltipCanvas", transform, Vector3.zero, Quaternion.identity, new Vector2(0.42f, 0.2f));
            var rt = (RectTransform)m_Canvas.transform;
            m_Canvas.sortingOrder = 10;
            m_Bg = UIFactory.Panel(rt, "Bg", new Color(0.05f, 0.07f, 0.1f, 0.92f));
            UIFactory.Panel(rt, "Accent", Palette.Accent, 0, 0, 420, 6);
            m_Title = UIFactory.Label(rt, "Title", "", 24, Palette.TextMain, TextAnchor.UpperLeft, 14, 12, 392, 34);
            m_Title.fontStyle = FontStyle.Bold;
            m_Body = UIFactory.Label(rt, "Body", "", 18, Palette.TextDim, TextAnchor.UpperLeft, 14, 48, 392, 148);
            gameObject.SetActive(false);
        }

        public void ShowHover(Interactable it, Vector3 point, bool inRange)
        {
            if (Time.time < m_PinnedUntil && it != m_Current) return;
            m_Current = it;
            m_Title.text = it.TooltipTitle;
            var body = it.BuildTooltip();
            if (!inRange) body = "<color=#FFB040>Rapprochez-vous pour interagir.</color>\n" + body;
            m_Body.text = body;
            Position(point);
            gameObject.SetActive(!string.IsNullOrEmpty(it.TooltipTitle) || !string.IsNullOrEmpty(body));
        }

        public void HideHover()
        {
            if (Time.time < m_PinnedUntil) return;
            m_Current = null;
            gameObject.SetActive(false);
        }

        /// <summary>Affiche un texte fixe pendant quelques secondes (fiche d'équipement après inspection).</summary>
        public void Pin(string title, string body, Vector3 point, float seconds = 6f)
        {
            m_Current = null;
            m_Title.text = title;
            m_Body.text = body;
            m_PinnedUntil = Time.time + seconds;
            m_PinnedPos = point;
            Position(point);
            gameObject.SetActive(true);
        }

        void Position(Vector3 point)
        {
            var head = Sim.HeadOrNull;
            if (head == null) { transform.position = point; return; }
            var toHead = (head.position - point);
            float d = toHead.magnitude;
            var dir = toHead.normalized;
            // Légèrement devant l'objet, vers le joueur, et un peu au-dessus
            var pos = point + dir * Mathf.Min(0.25f, d * 0.3f) + Vector3.up * 0.14f;
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(pos - head.position, Vector3.up);
            float scale = Mathf.Clamp(d / 1.2f, 0.6f, 2.2f);
            transform.localScale = Vector3.one * scale;
        }

        void LateUpdate()
        {
            if (Time.time < m_PinnedUntil)
                Position(m_PinnedPos);
        }
    }
}
