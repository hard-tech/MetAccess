using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using TrackedPoseDriver = UnityEngine.InputSystem.XR.TrackedPoseDriver;
#endif

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Rig VR construit par code (aucun prefab) :
    ///  Rig (déplacé par la locomotion)
    ///   └ CameraOffset (hauteur si le suivi « sol » n'est pas disponible)
    ///       ├ Head (Camera + TrackedPoseDriver casque)
    ///       ├ LeftHand / RightHand (TrackedPoseDriver « grip »)
    ///       └ LeftAim / RightAim (TrackedPoseDriver « aim » pour le rayon)
    /// La main dominante porte le rayon, l'autre main tient le badge et le panneau de mission.
    /// </summary>
    public class VRPlayerRig : MonoBehaviour, IPlayerRig
    {
        public bool IsVR => true;
        public Transform Head { get; private set; }
        public Transform BadgeTransform { get; private set; }
        public Transform MissionPanelAnchor { get; private set; }

        Transform m_Offset;
        Transform m_LeftHand, m_RightHand, m_LeftAim, m_RightAim;
        XRHandInput m_Left, m_Right;
        XRHandInput m_Dominant, m_Other;
        Transform m_DominantGrip, m_DominantAim;
        bool m_AimValid;
        LineRenderer m_Laser;
        Transform m_Reticle;
        readonly PointerInteractor m_Pointer = new PointerInteractor();
        VRLocomotion m_Locomotion;
        UnityEngine.UI.Text m_BadgeText;

#if ENABLE_INPUT_SYSTEM
        InputAction m_DominantAimPosition;
#endif

        public static VRPlayerRig Create(AppConfig cfg)
        {
            var root = new GameObject("VR Player Rig");
            var rig = root.AddComponent<VRPlayerRig>();
            rig.Build(cfg);
            return rig;
        }

        void Build(AppConfig cfg)
        {
            m_Offset = Shapes.Empty("CameraOffset", transform, Vector3.zero).transform;

            // --- Tête / caméra
            var headGo = new GameObject("Head");
            headGo.SetActive(false);
            headGo.transform.SetParent(m_Offset, false);
            headGo.tag = "MainCamera";
            var cam = headGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 60f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.65f, 0.75f);
            headGo.AddComponent<AudioListener>();
#if ENABLE_INPUT_SYSTEM
            AddPoseDriver(headGo, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation", "<XRHMD>/devicePosition", "<XRHMD>/deviceRotation");
#endif
            headGo.SetActive(true);
            Head = headGo.transform;

            // --- Mains
            m_LeftHand = CreateTracked("LeftHand", "{LeftHand}", "devicePosition", "deviceRotation");
            m_RightHand = CreateTracked("RightHand", "{RightHand}", "devicePosition", "deviceRotation");
            m_LeftAim = CreateTracked("LeftAim", "{LeftHand}", "pointerPosition", "pointerRotation");
            m_RightAim = CreateTracked("RightAim", "{RightHand}", "pointerPosition", "pointerRotation");
            BuildControllerVisual(m_LeftHand);
            BuildControllerVisual(m_RightHand);

            m_Left = new XRHandInput(HandSide.Left);
            m_Right = new XRHandInput(HandSide.Right);

            bool leftHanded = cfg.LeftHanded;
            m_Dominant = leftHanded ? m_Left : m_Right;
            m_Other = leftHanded ? m_Right : m_Left;
            m_DominantGrip = leftHanded ? m_LeftHand : m_RightHand;
            m_DominantAim = leftHanded ? m_LeftAim : m_RightAim;
            var otherHand = leftHanded ? m_RightHand : m_LeftHand;

#if ENABLE_INPUT_SYSTEM
            m_DominantAimPosition = new InputAction("DominantAimCheck", InputActionType.Value, "<XRController>" + (leftHanded ? "{LeftHand}" : "{RightHand}") + "/pointerPosition", expectedControlType: "Vector3");
            m_DominantAimPosition.Enable();
#endif

            // --- Badge tenu par la main non dominante
            var badge = Shapes.Box("Badge", otherHand, new Vector3(0f, -0.02f, 0.09f), new Vector3(0.054f, 0.004f, 0.086f), new Color(0.95f, 0.95f, 0.97f), false);
            Shapes.Box("BadgeStripe", badge.transform, new Vector3(0f, 0.6f, 0.35f), new Vector3(1f, 0.2f, 0.18f), Palette.WallAccent, false);
            BadgeTransform = badge.transform;
            var badgeCanvas = UIFactory.CreateCanvas("BadgeLabel", otherHand, new Vector3(0f, -0.0175f, 0.085f), Quaternion.Euler(90f, 0f, 0f), new Vector2(0.05f, 0.05f));
            m_BadgeText = UIFactory.Label((RectTransform)badgeCanvas.transform, "Text", "", 7, Palette.Dark, TextAnchor.MiddleCenter);
            UIFactory.Stretch(m_BadgeText.rectTransform, 2f);

            // --- Ancre du panneau de mission (au-dessus du poignet non dominant)
            MissionPanelAnchor = Shapes.Empty("MissionAnchor", otherHand, new Vector3(0f, 0.06f, -0.02f), Quaternion.Euler(45f, 0f, 0f)).transform;

            // --- Rayon laser de la main dominante
            var laserGo = new GameObject("Laser");
            laserGo.transform.SetParent(transform, false);
            m_Laser = laserGo.AddComponent<LineRenderer>();
            m_Laser.positionCount = 2;
            m_Laser.useWorldSpace = true;
            m_Laser.widthMultiplier = 0.004f;
            m_Laser.sharedMaterial = Mat.UniqueUnlit(new Color(0.4f, 0.8f, 1f, 0.8f));
            m_Laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_Laser.receiveShadows = false;
            m_Reticle = Shapes.Primitive(PrimitiveType.Sphere, "Reticle", transform, Vector3.zero, Vector3.one * 0.015f, Color.white, false).transform;
            m_Reticle.GetComponent<Renderer>().sharedMaterial = Mat.Unlit(new Color(0.6f, 0.9f, 1f, 1f));

            // --- Locomotion
            m_Locomotion = gameObject.AddComponent<VRLocomotion>();
            m_Locomotion.Init(transform, Head, m_DominantAim, m_Dominant, m_Other, cfg);

            StartCoroutine(SetupTrackingOrigin());
        }

        Transform CreateTracked(string name, string hand, string posControl, string rotControl)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(m_Offset, false);
#if ENABLE_INPUT_SYSTEM
            AddPoseDriver(go, "<XRController>" + hand + "/" + posControl, "<XRController>" + hand + "/" + rotControl, null, null);
#endif
            go.SetActive(true);
            return go.transform;
        }

#if ENABLE_INPUT_SYSTEM
        static void AddPoseDriver(GameObject go, string pos, string rot, string posFallback, string rotFallback)
        {
            var tpd = go.AddComponent<TrackedPoseDriver>();
            var posAction = new InputAction(go.name + "Position", InputActionType.Value, pos, expectedControlType: "Vector3");
            if (!string.IsNullOrEmpty(posFallback)) posAction.AddBinding(posFallback);
            var rotAction = new InputAction(go.name + "Rotation", InputActionType.Value, rot, expectedControlType: "Quaternion");
            if (!string.IsNullOrEmpty(rotFallback)) rotAction.AddBinding(rotFallback);
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            tpd.ignoreTrackingState = true;
            tpd.positionInput = new InputActionProperty(posAction);
            tpd.rotationInput = new InputActionProperty(rotAction);
        }
#endif

        static void BuildControllerVisual(Transform hand)
        {
            var body = Shapes.Primitive(PrimitiveType.Cylinder, "Body", hand, new Vector3(0f, -0.01f, -0.02f), new Vector3(0.035f, 0.05f, 0.035f), Palette.Dark, false);
            body.transform.localRotation = Quaternion.Euler(60f, 0f, 0f);
            Shapes.Primitive(PrimitiveType.Sphere, "Ring", hand, new Vector3(0f, 0.015f, 0.02f), new Vector3(0.07f, 0.03f, 0.07f), new Color(0.2f, 0.2f, 0.22f), false);
        }

        IEnumerator SetupTrackingOrigin()
        {
            // On attend que le sous-système d'entrée XR soit démarré.
            var subsystems = new List<XRInputSubsystem>();
            bool floor = false;
            for (int i = 0; i < 60 && !floor; i++)
            {
                SubsystemManager.GetSubsystems(subsystems);
                foreach (var s in subsystems)
                {
                    if (!s.running) continue;
                    if ((s.GetSupportedTrackingOriginModes() & TrackingOriginModeFlags.Floor) != 0)
                        floor = s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
                }
                if (!floor) yield return null;
            }
            // Si le mode « sol » est indisponible, on ajoute une hauteur moyenne d'yeux.
            m_Offset.localPosition = floor ? Vector3.zero : new Vector3(0f, 1.65f, 0f);
            Debug.Log("[MetAccess] Origine de suivi : " + (floor ? "Floor" : "Device (+1,65 m)"));
        }

        void Update()
        {
            // Rayon : pose « aim » si disponible, sinon pose « grip ».
            var origin = m_DominantGrip;
#if ENABLE_INPUT_SYSTEM
            m_AimValid = m_DominantAimPosition != null && m_DominantAimPosition.controls.Count > 0;
#endif
            if (m_AimValid) origin = m_DominantAim;

            bool menuMode = m_Locomotion != null && m_Locomotion.IsAimingTeleport;
            var ray = new Ray(origin.position, origin.forward);

            if (!menuMode)
            {
                bool activate = m_Dominant.TriggerDown;
                m_Pointer.Process(ray, activate, Head.position);
                var end = m_Pointer.HasHit ? m_Pointer.HitPoint : ray.origin + ray.direction * 3f;
                m_Laser.enabled = true;
                m_Laser.SetPosition(0, ray.origin);
                m_Laser.SetPosition(1, end);
                m_Laser.sharedMaterial.color = m_Pointer.Hovered != null
                    ? (m_Pointer.HoveredInRange ? new Color(0.3f, 1f, 0.5f, 0.9f) : new Color(1f, 0.6f, 0.2f, 0.9f))
                    : new Color(0.4f, 0.8f, 1f, 0.6f);
                m_Reticle.gameObject.SetActive(m_Pointer.HasHit);
                if (m_Pointer.HasHit) m_Reticle.position = m_Pointer.HitPoint;
            }
            else
            {
                m_Pointer.Clear();
                m_Laser.enabled = false;
                m_Reticle.gameObject.SetActive(false);
            }

            // Boutons secondaires
            if (m_Other.MenuDown || m_Dominant.SecondaryDown)
            {
                if (Sim.Runner != null) Sim.Runner.RecallPanel();
            }
            // Gâchette de la main non dominante : présenter le badge si on pointe/est proche du lecteur
            if (m_Other.TriggerDown && Sim.Reader != null && BadgeTransform != null)
            {
                if (Vector3.Distance(BadgeTransform.position, Sim.Reader.SensePoint.position) < 0.35f)
                    Sim.Reader.PresentBadge(Sim.CurrentBadge, true);
            }
        }

        public void TeleportTo(Vector3 floorPosition, float yawDegrees)
        {
            // Oriente le rig pour que le regard actuel corresponde au yaw demandé
            float headYaw = Head.eulerAngles.y;
            transform.Rotate(0f, yawDegrees - headYaw, 0f, Space.World);
            var headFlat = Head.position; headFlat.y = transform.position.y;
            var delta = floorPosition - headFlat;
            transform.position += new Vector3(delta.x, floorPosition.y - transform.position.y, delta.z);
        }

        public void SetBadgeLabel(string holder, string number)
        {
            if (m_BadgeText != null) m_BadgeText.text = holder + "\nN° " + number;
        }

        void OnDestroy()
        {
            m_Left?.Dispose();
            m_Right?.Dispose();
#if ENABLE_INPUT_SYSTEM
            if (m_DominantAimPosition != null) { m_DominantAimPosition.Disable(); m_DominantAimPosition.Dispose(); }
#endif
        }
    }
}
