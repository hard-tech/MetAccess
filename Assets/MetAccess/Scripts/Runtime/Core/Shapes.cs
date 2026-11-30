using System.Collections.Generic;
using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Matériaux créés à l'exécution. On clone le matériau par défaut des primitives Unity,
    /// ce qui fonctionne avec le pipeline Built-in comme avec URP, sans aucun fichier de matériau.
    /// </summary>
    public static class Mat
    {
        static Material s_LitBase;
        static Material s_UnlitBase;
        static readonly Dictionary<Color, Material> s_Lit = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> s_Unlit = new Dictionary<Color, Material>();

        public static void ResetCache()
        {
            s_Lit.Clear();
            s_Unlit.Clear();
            s_LitBase = null;
            s_UnlitBase = null;
        }

        static Material LitBase
        {
            get
            {
                if (s_LitBase == null)
                {
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    s_LitBase = tmp.GetComponent<Renderer>().sharedMaterial;
                    Object.Destroy(tmp);
                    if (s_LitBase == null) s_LitBase = new Material(Shader.Find("Standard"));
                }
                return s_LitBase;
            }
        }

        static Material UnlitBase
        {
            get
            {
                if (s_UnlitBase == null)
                {
                    // "Sprites/Default" fait partie des shaders toujours inclus dans les builds.
                    var shader = Shader.Find("Sprites/Default");
                    s_UnlitBase = shader != null ? new Material(shader) : new Material(LitBase);
                }
                return s_UnlitBase;
            }
        }

        /// <summary>Matériau éclairé (murs, mobilier...).</summary>
        public static Material Lit(Color c)
        {
            if (s_Lit.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(LitBase) { color = c };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            s_Lit[c] = m;
            return m;
        }

        /// <summary>Matériau non éclairé, couleur pure (LED, rayon laser, repères).</summary>
        public static Material Unlit(Color c)
        {
            if (s_Unlit.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(UnlitBase) { color = c };
            s_Unlit[c] = m;
            return m;
        }

        /// <summary>Matériau unique (non partagé) dont on change la couleur au cours du temps.</summary>
        public static Material UniqueUnlit(Color c)
        {
            return new Material(UnlitBase) { color = c };
        }
    }

    public static class Shapes
    {
        public static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Color color, bool collider = true)
        {
            return Primitive(PrimitiveType.Cube, name, parent, localPos, size, color, collider);
        }

        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Color color, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Mat.Lit(color);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (!collider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.Destroy(col);
            }
            return go;
        }

        /// <summary>Petite pastille lumineuse (LED) non éclairée.</summary>
        public static Renderer Led(string name, Transform parent, Vector3 localPos, float diameter, Color color)
        {
            var go = Primitive(PrimitiveType.Sphere, name, parent, localPos, Vector3.one * diameter, color, false);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Mat.UniqueUnlit(color);
            return r;
        }

        public static void SetColor(Renderer r, Color c)
        {
            if (r == null) return;
            r.material.color = c;
        }

        public static GameObject Empty(string name, Transform parent, Vector3 localPos, Quaternion? localRot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            return go;
        }
    }

    public static class Palette
    {
        public static readonly Color Wall = new Color(0.86f, 0.86f, 0.83f);
        public static readonly Color WallAccent = new Color(0.18f, 0.32f, 0.52f);
        public static readonly Color SecureWall = new Color(0.80f, 0.84f, 0.88f);
        public static readonly Color Floor = new Color(0.42f, 0.44f, 0.47f);
        public static readonly Color FloorSecure = new Color(0.36f, 0.40f, 0.44f);
        public static readonly Color Ceiling = new Color(0.95f, 0.95f, 0.95f);
        public static readonly Color Wood = new Color(0.55f, 0.40f, 0.26f);
        public static readonly Color DoorLeaf = new Color(0.62f, 0.66f, 0.70f);
        public static readonly Color Frame = new Color(0.30f, 0.32f, 0.35f);
        public static readonly Color Metal = new Color(0.55f, 0.57f, 0.60f);
        public static readonly Color Dark = new Color(0.12f, 0.13f, 0.15f);
        public static readonly Color Cardboard = new Color(0.72f, 0.55f, 0.33f);
        public static readonly Color GreenBox = new Color(0.10f, 0.55f, 0.25f);
        public static readonly Color Plant = new Color(0.20f, 0.50f, 0.22f);

        public static readonly Color LedOff = new Color(0.15f, 0.15f, 0.15f);
        public static readonly Color LedGreen = new Color(0.1f, 1f, 0.2f);
        public static readonly Color LedRed = new Color(1f, 0.1f, 0.1f);
        public static readonly Color LedBlue = new Color(0.2f, 0.5f, 1f);
        public static readonly Color LedOrange = new Color(1f, 0.6f, 0.1f);

        // Couleurs d'interface
        public static readonly Color PanelBg = new Color(0.08f, 0.10f, 0.14f, 0.96f);
        public static readonly Color PanelBgLight = new Color(0.14f, 0.17f, 0.22f, 1f);
        public static readonly Color Accent = new Color(0.16f, 0.50f, 0.85f, 1f);
        public static readonly Color AccentHover = new Color(0.30f, 0.65f, 1f, 1f);
        public static readonly Color Button = new Color(0.22f, 0.27f, 0.34f, 1f);
        public static readonly Color ButtonHover = new Color(0.32f, 0.40f, 0.50f, 1f);
        public static readonly Color ButtonDisabled = new Color(0.18f, 0.18f, 0.18f, 1f);
        public static readonly Color TextMain = new Color(0.95f, 0.96f, 0.98f, 1f);
        public static readonly Color TextDim = new Color(0.70f, 0.74f, 0.80f, 1f);
        public static readonly Color Good = new Color(0.20f, 0.75f, 0.35f, 1f);
        public static readonly Color Bad = new Color(0.90f, 0.25f, 0.25f, 1f);
        public static readonly Color Warn = new Color(0.95f, 0.65f, 0.15f, 1f);

        // Code couleur pédagogique des alarmes (inspiré de la supervision MICRO-SESAME)
        public static readonly Color AlarmUnackBg = new Color(0.85f, 0.08f, 0.08f, 1f);  // en attente d'acquittement : fond rouge
        public static readonly Color AlarmUnackText = Color.white;                       // texte blanc
        public static readonly Color AlarmAckBg = Color.white;                           // acquittée mais toujours en cours : fond blanc
        public static readonly Color AlarmAckText = new Color(0.85f, 0.08f, 0.08f, 1f);  // texte rouge
        public static readonly Color AlarmEndedBg = new Color(0.98f, 0.75f, 0.20f, 1f);  // terminée, reste à acquitter : fond orange
        public static readonly Color AlarmEndedText = new Color(0.10f, 0.10f, 0.10f, 1f);
        public static readonly Color NormalState = new Color(0.20f, 0.70f, 0.30f, 1f);   // état normal : vert
    }
}
