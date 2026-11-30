using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Mode PC (sans casque) : utile pour tester les scénarios dans l'éditeur Unity
    /// ou faire une démonstration sur écran. Activé automatiquement si aucun casque XR n'est détecté.
    /// </summary>
    public class DesktopPlayerRig : MonoBehaviour, IPlayerRig
    {
        public bool IsVR => false;
        public Transform Head { get; private set; }
        public Transform BadgeTransform => null;
        public Transform MissionPanelAnchor { get; private set; }

        CharacterController m_Controller;
        float m_Yaw, m_Pitch;
        bool m_Locked;
        readonly PointerInteractor m_Pointer = new PointerInteractor();
        AppConfig m_Cfg;
        bool m_ShowHelp = true;
        GUIStyle m_Style;

        public static DesktopPlayerRig Create(AppConfig cfg)
        {
            var go = new GameObject("Desktop Player Rig");
            var rig = go.AddComponent<DesktopPlayerRig>();
            rig.m_Cfg = cfg;
            rig.Build();
            return rig;
        }

        void Build()
        {
            m_Controller = gameObject.AddComponent<CharacterController>();
            m_Controller.height = 1.75f;
            m_Controller.radius = 0.25f;
            m_Controller.center = new Vector3(0f, 0.875f, 0f);
            m_Controller.skinWidth = 0.02f;

            var headGo = new GameObject("Head");
            headGo.transform.SetParent(transform, false);
            headGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            headGo.tag = "MainCamera";
            var cam = headGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.fieldOfView = 70f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.65f, 0.75f);
            headGo.AddComponent<AudioListener>();
            Head = headGo.transform;

            MissionPanelAnchor = Shapes.Empty("MissionAnchor", Head, new Vector3(-0.36f, -0.2f, 0.6f), Quaternion.Euler(8f, -18f, 0f)).transform;
        }

        void Update()
        {
            // Regard
            if (DesktopInput.KeyDown('\t')) SetLocked(!m_Locked);
            if (DesktopInput.KeyDown('e') && m_Locked) SetLocked(false);
            if (m_Locked || DesktopInput.LookHeld())
            {
                var d = DesktopInput.LookDelta();
                m_Yaw += d.x * 2f;
                m_Pitch = Mathf.Clamp(m_Pitch - d.y * 2f, -80f, 80f);
            }
            transform.rotation = Quaternion.Euler(0f, m_Yaw, 0f);
            Head.localRotation = Quaternion.Euler(m_Pitch, 0f, 0f);

            // Déplacement
            var mv = DesktopInput.Move();
            var dir = transform.forward * mv.y + transform.right * mv.x;
            m_Controller.SimpleMove(dir * m_Cfg.moveSpeed * 1.4f);

            // Pointage
            var cam = Head.GetComponent<Camera>();
            Ray ray = m_Locked
                ? new Ray(Head.position, Head.forward)
                : cam.ScreenPointToRay(DesktopInput.MousePosition());
            m_Pointer.Process(ray, DesktopInput.ActivatePressed(), Head.position);

            // Raccourcis
            if (DesktopInput.KeyDown('b') && Sim.Reader != null)
            {
                var flat = Head.position; flat.y = 0f;
                var r = Sim.Reader.SensePoint.position; r.y = 0f;
                if (Vector3.Distance(flat, r) < 1.6f) Sim.Reader.PresentBadge(Sim.CurrentBadge, true);
                else if (Sim.Audio != null) Sim.Audio.PlayUiError();
            }
            if (DesktopInput.KeyDown('m') && Sim.Runner != null) Sim.Runner.RecallPanel();
            if (DesktopInput.KeyDown('h')) m_ShowHelp = !m_ShowHelp;
        }

        void SetLocked(bool locked)
        {
            m_Locked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void TeleportTo(Vector3 floorPosition, float yawDegrees)
        {
            m_Controller.enabled = false;
            transform.position = floorPosition;
            m_Yaw = yawDegrees;
            m_Pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, m_Yaw, 0f);
            m_Controller.enabled = true;
        }

        public void SetBadgeLabel(string holder, string number) { }

        void OnGUI()
        {
            if (m_Style == null)
            {
                m_Style = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
                m_Style.normal.textColor = Color.white;
            }
            if (m_Locked)
            {
                var c = new Vector2(Screen.width / 2f, Screen.height / 2f);
                GUI.Label(new Rect(c.x - 6, c.y - 12, 20, 24), "+", m_Style);
            }
            if (!m_ShowHelp) return;
            const string help =
                "<b>MetAccess – mode PC</b>  (H : masquer l'aide)\n" +
                "Déplacement : Z Q S D (AZERTY) / W A S D (QWERTY) ou flèches\n" +
                "Regarder : clic droit maintenu, ou Tab pour verrouiller la souris (Échap pour libérer)\n" +
                "Interagir : clic gauche ou E   ·   Présenter le badge près du lecteur : B\n" +
                "Rappeler le panneau de session : M";
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.Box(new Rect(8, Screen.height - 112, 640, 104), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(16, Screen.height - 108, 630, 100), help, m_Style);
        }
    }
}
