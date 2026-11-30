using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Surface sur laquelle on peut se téléporter (sols).
    /// </summary>
    public class TeleportSurface : MonoBehaviour { }

    /// <summary>
    /// Déplacements en VR :
    ///  - joystick main dominante vers l'avant : viser puis relâcher pour se téléporter ;
    ///  - joystick main dominante gauche/droite : rotation par crans ;
    ///  - joystick main non dominante : déplacement continu (désactivable dans la config).
    /// La marche réelle dans l'espace de jeu (Guardian) fonctionne aussi.
    /// </summary>
    public class VRLocomotion : MonoBehaviour
    {
        Transform m_Rig, m_Head, m_Aim;
        XRHandInput m_Dominant, m_Other;
        AppConfig m_Cfg;

        bool m_TurnReady = true;
        public bool IsAimingTeleport { get; private set; }
        bool m_TargetValid;
        Vector3 m_Target;
        LineRenderer m_Arc;
        Transform m_Marker;
        readonly Vector3[] m_Points = new Vector3[40];

        public void Init(Transform rig, Transform head, Transform aim, XRHandInput dominant, XRHandInput other, AppConfig cfg)
        {
            m_Rig = rig; m_Head = head; m_Aim = aim; m_Dominant = dominant; m_Other = other; m_Cfg = cfg;

            var arcGo = new GameObject("TeleportArc");
            arcGo.transform.SetParent(rig, false);
            m_Arc = arcGo.AddComponent<LineRenderer>();
            m_Arc.widthMultiplier = 0.01f;
            m_Arc.useWorldSpace = true;
            m_Arc.sharedMaterial = Mat.UniqueUnlit(new Color(0.3f, 0.9f, 1f, 0.8f));
            m_Arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_Arc.enabled = false;

            m_Marker = Shapes.Primitive(PrimitiveType.Cylinder, "TeleportMarker", rig, Vector3.zero, new Vector3(0.5f, 0.005f, 0.5f), Color.cyan, false).transform;
            m_Marker.GetComponent<Renderer>().sharedMaterial = Mat.UniqueUnlit(new Color(0.3f, 0.9f, 1f, 0.5f));
            m_Marker.gameObject.SetActive(false);
        }

        void Update()
        {
            if (m_Rig == null) return;
            var stick = m_Dominant.Stick;

            // --- Rotation par crans
            if (!IsAimingTeleport)
            {
                if (Mathf.Abs(stick.x) > 0.75f && Mathf.Abs(stick.y) < 0.5f && m_TurnReady)
                {
                    m_Rig.RotateAround(m_Head.position, Vector3.up, Mathf.Sign(stick.x) * m_Cfg.snapTurnDegrees);
                    m_TurnReady = false;
                }
                if (Mathf.Abs(stick.x) < 0.3f) m_TurnReady = true;
            }

            // --- Téléportation
            if (!IsAimingTeleport && stick.y > 0.7f)
                IsAimingTeleport = true;

            if (IsAimingTeleport)
            {
                UpdateArc();
                if (stick.magnitude < 0.25f)
                {
                    if (m_TargetValid) TeleportHeadTo(m_Target);
                    IsAimingTeleport = false;
                    m_Arc.enabled = false;
                    m_Marker.gameObject.SetActive(false);
                }
            }

            // --- Déplacement continu
            if (m_Cfg.smoothLocomotion)
            {
                var move = m_Other.Stick;
                if (move.sqrMagnitude > 0.04f)
                {
                    var fwd = m_Head.forward; fwd.y = 0f; fwd.Normalize();
                    var right = m_Head.right; right.y = 0f; right.Normalize();
                    var dir = (fwd * move.y + right * move.x);
                    float step = m_Cfg.moveSpeed * Time.deltaTime * Mathf.Clamp01(dir.magnitude);
                    dir.Normalize();
                    var probe = new Vector3(m_Head.position.x, m_Rig.position.y + 0.9f, m_Head.position.z);
                    if (!Physics.SphereCast(probe, 0.2f, dir, out _, step + 0.25f, ~0, QueryTriggerInteraction.Ignore))
                        m_Rig.position += dir * step;
                }
            }
        }

        void UpdateArc()
        {
            m_TargetValid = false;
            var pos = m_Aim.position;
            var vel = m_Aim.forward * 7f;
            const float dt = 0.04f;
            int count = 1;
            m_Points[0] = pos;
            for (int i = 1; i < m_Points.Length; i++)
            {
                var next = pos + vel * dt;
                vel += Physics.gravity * dt;
                if (Physics.Linecast(pos, next, out var hit, ~0, QueryTriggerInteraction.Ignore))
                {
                    m_Points[i] = hit.point;
                    count = i + 1;
                    if (hit.collider.GetComponentInParent<TeleportSurface>() != null && hit.normal.y > 0.7f)
                    {
                        m_TargetValid = true;
                        m_Target = hit.point;
                    }
                    break;
                }
                m_Points[i] = next;
                pos = next;
                count = i + 1;
            }
            m_Arc.enabled = true;
            m_Arc.positionCount = count;
            for (int i = 0; i < count; i++) m_Arc.SetPosition(i, m_Points[i]);
            m_Arc.sharedMaterial.color = m_TargetValid ? new Color(0.3f, 0.9f, 1f, 0.8f) : new Color(1f, 0.3f, 0.3f, 0.6f);
            m_Marker.gameObject.SetActive(m_TargetValid);
            if (m_TargetValid) m_Marker.position = m_Target + Vector3.up * 0.01f;
        }

        void TeleportHeadTo(Vector3 target)
        {
            var headFlat = m_Head.position; headFlat.y = m_Rig.position.y;
            var delta = target - headFlat;
            m_Rig.position += new Vector3(delta.x, target.y - m_Rig.position.y, delta.z);
        }
    }
}
