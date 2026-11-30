using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Lecteur de badge. Comportement LED/buzzer conforme au tableau « Comportement lecteurs pour porte système »
    /// de la documentation TIL : LED verte sur passage autorisé (éteinte à l'ouverture ou à la fin de la commande),
    /// LED rouge 3 s sur passage interdit, buzzer pendant l'alarme POTL.
    /// Le joueur présente son badge en approchant la main qui le tient (≈ 10 cm) ou avec la gâchette.
    /// </summary>
    public class BadgeReader : MonoBehaviour
    {
        public enum LedState { Off, Green, Red }

        public Transform SensePoint;
        Renderer m_Led;
        float m_RedUntil;
        float m_Cooldown;
        bool m_BadgeWasNear;
        float m_DeniedSeconds = 3f;

        public void Init(Renderer led, Transform sensePoint, AppConfig cfg)
        {
            m_Led = led;
            SensePoint = sensePoint;
            m_DeniedSeconds = cfg.deniedLedSeconds;
            SetLed(LedState.Off);
        }

        public void PresentBadge(BadgeSpec badge, bool byPlayer)
        {
            if (byPlayer && m_Cooldown > 0f) return;
            if (byPlayer) m_Cooldown = 1.5f;
            if (Sim.Door != null) Sim.Door.RequestAccess(badge, byPlayer);
        }

        public void ShowGranted()
        {
            m_RedUntil = 0f;
            SetLed(LedState.Green);
            if (Sim.Audio != null) Sim.Audio.PlayBeepOk(SensePoint.position);
        }

        public void ShowDenied()
        {
            SetLed(LedState.Red);
            m_RedUntil = Time.time + m_DeniedSeconds;
            if (Sim.Audio != null) Sim.Audio.PlayBeepDenied(SensePoint.position);
        }

        public void SetLed(LedState s)
        {
            if (m_Led == null) return;
            switch (s)
            {
                case LedState.Green: Shapes.SetColor(m_Led, Palette.LedGreen); break;
                case LedState.Red: Shapes.SetColor(m_Led, Palette.LedRed); break;
                default: Shapes.SetColor(m_Led, Palette.LedBlue * 0.6f); break;
            }
        }

        void Update()
        {
            if (m_Cooldown > 0f) m_Cooldown -= Time.deltaTime;
            if (m_RedUntil > 0f && Time.time > m_RedUntil)
            {
                m_RedUntil = 0f;
                SetLed(LedState.Off);
            }

            // Présentation du badge par proximité de la main (mode VR)
            var badge = Sim.Player != null ? Sim.Player.BadgeTransform : null;
            if (badge == null || SensePoint == null) return;
            bool near = Vector3.Distance(badge.position, SensePoint.position) < 0.11f;
            if (near && !m_BadgeWasNear) PresentBadge(Sim.CurrentBadge, true);
            m_BadgeWasNear = near;
        }
    }
}
