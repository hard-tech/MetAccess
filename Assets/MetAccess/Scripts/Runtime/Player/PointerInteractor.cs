using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Logique de pointage partagée par le rayon VR et la souris :
    /// raycast, survol, info-bulle, activation et contrôle de distance.
    /// </summary>
    public class PointerInteractor
    {
        public float MaxRayDistance = 12f;

        Interactable m_Hovered;
        public Interactable Hovered => m_Hovered;
        public bool HasHit { get; private set; }
        public Vector3 HitPoint { get; private set; }
        public bool HoveredInRange { get; private set; }

        /// <summary>
        /// À appeler à chaque image. Retourne true si une interaction a eu lieu.
        /// </summary>
        public bool Process(Ray ray, bool activatePressed, Vector3 playerPosition)
        {
            Interactable target = null;
            HasHit = false;
            HoveredInRange = false;

            if (Physics.Raycast(ray, out var hit, MaxRayDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                HasHit = true;
                HitPoint = hit.point;
                target = hit.collider.GetComponentInParent<Interactable>();
                if (target != null && (!target.Interactive || !target.isActiveAndEnabled)) target = null;
            }

            if (target != m_Hovered)
            {
                if (m_Hovered != null) m_Hovered.SetHover(false);
                m_Hovered = target;
                if (m_Hovered != null) m_Hovered.SetHover(true);
            }

            if (m_Hovered != null)
            {
                var flat = playerPosition; flat.y = 0f;
                var p = HitPoint; p.y = 0f;
                float dist = Vector3.Distance(flat, p);
                HoveredInRange = dist <= m_Hovered.MaxDistance;
                if (Sim.Tooltip != null && m_Hovered.ShowTooltip)
                    Sim.Tooltip.ShowHover(m_Hovered, HitPoint, HoveredInRange);
                else if (Sim.Tooltip != null)
                    Sim.Tooltip.HideHover();

                if (activatePressed)
                {
                    if (HoveredInRange)
                    {
                        m_Hovered.Activate();
                        if (Sim.Audio != null) Sim.Audio.PlayUiClick();
                        return true;
                    }
                    if (Sim.Audio != null) Sim.Audio.PlayUiError();
                }
            }
            else if (Sim.Tooltip != null)
            {
                Sim.Tooltip.HideHover();
            }
            return false;
        }

        public void Clear()
        {
            if (m_Hovered != null) m_Hovered.SetHover(false);
            m_Hovered = null;
            if (Sim.Tooltip != null) Sim.Tooltip.HideHover();
        }
    }
}
