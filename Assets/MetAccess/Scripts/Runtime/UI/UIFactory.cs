using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Fabrique de panneaux d'interface « world space » (uGUI), sans prefab.
    /// Unités : 1000 pixels de canevas = 1 mètre. Les positions sont données
    /// depuis le coin supérieur gauche du parent (x vers la droite, y vers le bas).
    /// </summary>
    public static class UIFactory
    {
        public const float PixelsPerMeter = 1000f;
        static Font s_Font;

        public static Font DefaultFont
        {
            get
            {
                if (s_Font == null)
                {
                    try { s_Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                    if (s_Font == null) { try { s_Font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
                }
                return s_Font;
            }
        }

        public static Canvas CreateCanvas(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector2 sizeMeters)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = sizeMeters * PixelsPerMeter;
            rt.localScale = Vector3.one / PixelsPerMeter;
            rt.localPosition = localPos;
            rt.localRotation = localRot;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2f;
            return canvas;
        }

        static RectTransform NewRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Positionne un élément depuis le coin supérieur gauche du parent.</summary>
        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        /// <summary>Étire un élément sur tout son parent avec une marge.</summary>
        public static void Stretch(RectTransform rt, float margin = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(margin, margin);
            rt.offsetMax = new Vector2(-margin, -margin);
        }

        public static Image Panel(RectTransform parent, string name, Color color)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            Stretch(rt);
            return img;
        }

        public static Image Panel(RectTransform parent, string name, Color color, float x, float y, float w, float h)
        {
            var img = Panel(parent, name, color);
            Place(img.rectTransform, x, y, w, h);
            return img;
        }

        public static Text Label(RectTransform parent, string name, string text, int fontSize, Color color, TextAnchor anchor)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = true;
            t.raycastTarget = false;
            Stretch(rt);
            return t;
        }

        public static Text Label(RectTransform parent, string name, string text, int fontSize, Color color, TextAnchor anchor, float x, float y, float w, float h)
        {
            var t = Label(parent, name, text, fontSize, color, anchor);
            Place(t.rectTransform, x, y, w, h);
            return t;
        }

        public static UIButton Button(RectTransform parent, string name, string label, float x, float y, float w, float h, Action onClick, int fontSize = 26)
        {
            var rt = NewRect(name, parent);
            Place(rt, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            var text = Label(rt, "Label", label, fontSize, Palette.TextMain, TextAnchor.MiddleCenter);
            UIFactory.Stretch(text.rectTransform, 6f);

            var col = rt.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(w, h, 12f);
            col.center = new Vector3(w / 2f, -h / 2f, -2f);

            var it = rt.gameObject.AddComponent<Interactable>();
            it.ShowTooltip = false;
            var btn = rt.gameObject.AddComponent<UIButton>();
            btn.Init(img, text, it, onClick);
            return btn;
        }

        /// <summary>Rend une zone rectangulaire cliquable (ligne de tableau, etc.).</summary>
        public static Interactable MakeClickable(RectTransform rt, float w, float h, Action onClick)
        {
            var col = rt.gameObject.GetComponent<BoxCollider>();
            if (col == null) col = rt.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(w, h, 12f);
            col.center = new Vector3(w / 2f, -h / 2f, -2f);
            var it = rt.gameObject.GetComponent<Interactable>();
            if (it == null) it = rt.gameObject.AddComponent<Interactable>();
            it.ShowTooltip = false;
            if (onClick != null) it.Activated += onClick;
            return it;
        }

        /// <summary>Fait face à la caméra (sans inclinaison verticale).</summary>
        public static Quaternion FacingRotation(Vector3 from, Vector3 toViewer)
        {
            var dir = from - toViewer;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
            return Quaternion.LookRotation(dir.normalized, Vector3.up);
        }
    }

    /// <summary>Bouton 3D/uGUI activable par le rayon ou la souris.</summary>
    public class UIButton : MonoBehaviour
    {
        Image m_Image;
        Text m_Text;
        Interactable m_Interactable;
        Action m_OnClick;
        Color m_Normal = Palette.Button;
        Color m_Hover = Palette.ButtonHover;
        bool m_Enabled = true;
        bool m_Selected;

        public Text Text => m_Text;
        public Interactable Interactable => m_Interactable;

        public void Init(Image img, Text text, Interactable it, Action onClick)
        {
            m_Image = img; m_Text = text; m_Interactable = it; m_OnClick = onClick;
            it.Activated += () => { if (m_Enabled) m_OnClick?.Invoke(); };
            it.HoverChanged += h => Refresh();
            Refresh();
        }

        public UIButton SetColors(Color normal, Color hover)
        {
            m_Normal = normal; m_Hover = hover; Refresh();
            return this;
        }

        public void SetLabel(string label) { if (m_Text != null) m_Text.text = label; }

        public void SetOnClick(Action onClick) { m_OnClick = onClick; }

        public void SetEnabled(bool enabled)
        {
            m_Enabled = enabled;
            if (m_Interactable != null) m_Interactable.Interactive = enabled;
            Refresh();
        }

        public void SetSelected(bool selected) { m_Selected = selected; Refresh(); }

        void Refresh()
        {
            if (m_Image == null) return;
            if (!m_Enabled) { m_Image.color = Palette.ButtonDisabled; if (m_Text) m_Text.color = Palette.TextDim; return; }
            if (m_Text) m_Text.color = Palette.TextMain;
            bool hover = m_Interactable != null && m_Interactable.IsHovered;
            m_Image.color = m_Selected ? Palette.Accent : (hover ? m_Hover : m_Normal);
        }
    }
}
