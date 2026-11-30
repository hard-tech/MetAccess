using System;
using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>Modes de fonctionnement de l'objet porte système (propriété SetMode).</summary>
    public enum DoorMode { Controle, Libre, Bloque }

    /// <summary>
    /// Simulation d'une porte contrôlée, calquée sur l'objet de supervision « porte système » MICRO-SESAME :
    /// propriétés Opened, Locked, ManualUnlockRequested, OpenedTooLong, UnexpectedOpening,
    /// EmergencyDoorReleasedPressed, Mode et télécommandes Unlock / SetMode.
    ///
    /// Câblage simulé (porte standard d'un module MLD/P) :
    ///   R1 relais d'ouverture · I1 contact état de porte · I2 commande d'ouverture (BP)
    ///   I3 commande manuelle d'issue de secours (BBG) · I4 état de verrouillage
    ///
    /// Ce n'est pas le microcode TILLYS : c'est un modèle pédagogique simplifié.
    /// </summary>
    public class DoorSystem : MonoBehaviour
    {
        public const float OpenAngle = 95f;
        public const float BlockedAngle = 32f;
        const float ContactThreshold = 2.5f;

        // --- Propriétés de supervision -------------------------------------
        public bool Opened { get; private set; }
        public bool Locked { get; private set; } = true;
        public bool UnlockCommand { get; private set; }            // relais R1 piloté
        public bool ManualUnlockRequested { get; private set; }    // BP (I2)
        public bool EmergencyReleasePressed { get; private set; }  // BBG (I3)
        public bool OpenedTooLong { get; private set; }
        public bool UnexpectedOpening { get; private set; }
        public DoorMode Mode { get; private set; } = DoorMode.Controle;
        public bool Inhibited { get; private set; }
        public bool AutoCloseEnabled { get; set; } = true;
        public float CurrentAngle => m_Angle;
        public bool Blocked => Sim.Obstacle != null && Sim.Obstacle.InDoorway;
        public float PotlRemaining => Opened && !OpenedTooLong ? Mathf.Max(0f, m_PotlSeconds - m_OpenTimer) : 0f;

        public string DoorName = "Porte";
        public event Action Changed;

        Transform m_Leaf;
        float m_Angle, m_TargetAngle;
        float m_UnlockTimer, m_OpenTimer, m_CloseTimer, m_RelockTimer, m_BpTimer;
        bool m_PassageAuthorized;
        bool m_CloseScheduled;
        float m_UnlockSeconds = 5f, m_PotlSeconds = 15f, m_AutoCloseDelay = 3f;
        Renderer m_ContactLed, m_LockLed;
        AudioSource m_Buzzer;

        public void Init(Transform leafPivot, Renderer contactLed, Renderer lockLed, AppConfig cfg)
        {
            m_Leaf = leafPivot;
            m_ContactLed = contactLed;
            m_LockLed = lockLed;
            DoorName = cfg.doorName;
            ApplyConfig(cfg, 0f);
        }

        public void SetBuzzer(AudioSource buzzer) { m_Buzzer = buzzer; }

        public void ApplyConfig(AppConfig cfg, float potlOverride)
        {
            m_UnlockSeconds = cfg.unlockSeconds;
            m_AutoCloseDelay = cfg.autoCloseDelaySeconds;
            m_PotlSeconds = potlOverride > 0f ? potlOverride : cfg.potlSeconds;
        }

        /// <summary>Remet la porte à l'état initial (fermée, verrouillée, mode contrôlé).</summary>
        public void ResetState()
        {
            m_Angle = m_TargetAngle = 0f;
            ApplyLeaf();
            Opened = false; Locked = true; UnlockCommand = false; ManualUnlockRequested = false;
            EmergencyReleasePressed = false; OpenedTooLong = false; UnexpectedOpening = false;
            Mode = DoorMode.Controle; Inhibited = false; AutoCloseEnabled = true;
            m_PassageAuthorized = false; m_CloseScheduled = false;
            m_UnlockTimer = m_OpenTimer = m_CloseTimer = m_RelockTimer = m_BpTimer = 0f;
            if (m_Buzzer != null) m_Buzzer.Stop();
            if (Sim.Reader != null) Sim.Reader.SetLed(BadgeReader.LedState.Off);
            RefreshLeds();
            Changed?.Invoke();
        }

        // =================================================================
        // Entrées
        // =================================================================

        /// <summary>Badge présenté au lecteur (par le joueur ou un PNJ).</summary>
        public void RequestAccess(BadgeSpec badge, bool byPlayer)
        {
            string who = (byPlayer ? "player:" : "npc:") + badge.holder;
            EventBus.Publish(SimEventTypes.BadgePresented, who);

            // Documentation TIL : en mode Libre ou Bloqué, le lecteur est désactivé (aucune réponse).
            if (Mode != DoorMode.Controle)
            {
                Sim.Journal?.Add("Badge " + badge.number + " présenté – lecteur inactif (mode " + ModeLabel(Mode) + ")", JournalLevel.Info);
                return;
            }

            if (badge.authorized)
            {
                Sim.Journal?.Add("Passage autorisé – " + badge.holder + " (badge " + badge.number + ") – " + Sim.Config.readerName, JournalLevel.Access);
                EventBus.Publish(SimEventTypes.AccessGranted, who);
                Unlock();
                if (Sim.Reader != null) Sim.Reader.ShowGranted();
            }
            else
            {
                Sim.Journal?.Add("Passage interdit – " + badge.holder + " (badge " + badge.number + ") – " + badge.denyReason, JournalLevel.Warning);
                EventBus.Publish(SimEventTypes.AccessDenied, (byPlayer ? "player:" : "npc:") + badge.denyReason);
                if (Sim.Reader != null) Sim.Reader.ShowDenied();
            }
        }

        /// <summary>Bouton poussoir de sortie (entrée I2, propriété ManualUnlockRequested).</summary>
        public void PressExitButton()
        {
            ManualUnlockRequested = true;
            m_BpTimer = 1f;
            EventBus.Publish(SimEventTypes.ManualUnlockRequested, "BP");
            if (Mode == DoorMode.Bloque)
            {
                Sim.Journal?.Add("Commande d'ouverture (BP) ignorée – porte en mode bloqué", JournalLevel.Warning);
            }
            else
            {
                Sim.Journal?.Add("Commande d'ouverture manuelle (BP de sortie)", JournalLevel.Access);
                EventBus.Publish(SimEventTypes.AccessGranted, "BP");
                Unlock();
            }
            Changed?.Invoke();
        }

        /// <summary>Télécommande « Unlock » envoyée depuis la supervision.</summary>
        public void RemoteUnlock()
        {
            Sim.Journal?.Add("Télécommande Unlock (déverrouillage à distance) par l'opérateur", JournalLevel.Operator);
            EventBus.Publish(SimEventTypes.RemoteUnlock, "");
            if (Mode == DoorMode.Bloque) return;
            Unlock();
        }

        /// <summary>Télécommande « SetMode ».</summary>
        public void SetMode(DoorMode mode)
        {
            if (Mode == mode) return;
            Mode = mode;
            Sim.Journal?.Add("Changement de mode de la porte : " + ModeLabel(mode), JournalLevel.Operator);
            EventBus.Publish(SimEventTypes.ModeChanged, mode.ToString());
            switch (mode)
            {
                case DoorMode.Libre:
                    Locked = false; UnlockCommand = true; m_PassageAuthorized = true;
                    if (OpenedTooLong) { OpenedTooLong = false; Sim.Alarms?.End(AlarmTypes.Potl); StopBuzzer(); }
                    break;
                case DoorMode.Bloque:
                    UnlockCommand = false; m_PassageAuthorized = false; m_UnlockTimer = 0f;
                    if (!Opened) Locked = true;
                    break;
                default:
                    UnlockCommand = false; m_PassageAuthorized = Opened; m_UnlockTimer = 0f;
                    if (!Opened && !EmergencyReleasePressed) Locked = true;
                    break;
            }
            RefreshLeds();
            Changed?.Invoke();
        }

        /// <summary>Mise hors surveillance (raccourci volontairement présent : c'est une erreur dans la plupart des procédures).</summary>
        public void SetInhibited(bool inhibited)
        {
            if (Inhibited == inhibited) return;
            Inhibited = inhibited;
            if (inhibited)
            {
                Sim.Journal?.Add("Surveillance de la porte INHIBÉE par l'opérateur", JournalLevel.Operator);
                EventBus.Publish(SimEventTypes.AlarmInhibited, "");
                Sim.Alarms?.End(AlarmTypes.Potl);
                Sim.Alarms?.End(AlarmTypes.Unexpected);
                StopBuzzer();
            }
            else
            {
                Sim.Journal?.Add("Porte remise en surveillance", JournalLevel.Operator);
                EventBus.Publish(SimEventTypes.SurveillanceRestored, "");
                m_OpenTimer = 0f;
            }
            Changed?.Invoke();
        }

        /// <summary>Déclencheur manuel vert (BBG) : déverrouille la porte tant qu'il n'est pas réarmé.</summary>
        public void ToggleEmergencyRelease()
        {
            EmergencyReleasePressed = !EmergencyReleasePressed;
            if (EmergencyReleasePressed)
            {
                Locked = false;
                Sim.Journal?.Add("Commande manuelle d'issue de secours actionnée (BBG)", JournalLevel.Alarm);
                EventBus.Publish(SimEventTypes.EmergencyReleasePressed, "");
                if (!Inhibited) Sim.Alarms?.Raise(AlarmTypes.Emergency, DoorName);
            }
            else
            {
                Sim.Journal?.Add("Déclencheur manuel réarmé", JournalLevel.Info);
                EventBus.Publish(SimEventTypes.EmergencyReleaseReset, "");
                Sim.Alarms?.End(AlarmTypes.Emergency);
                if (!Opened && Mode != DoorMode.Libre) m_RelockTimer = 0.4f;
            }
            RefreshLeds();
            Changed?.Invoke();
        }

        /// <summary>Le joueur (ou un PNJ) actionne la poignée.</summary>
        public void UserToggle(bool byPlayer)
        {
            // Porte retenue entrouverte par un obstacle : on peut l'ouvrir en grand pour passer.
            if (Opened && Blocked && m_TargetAngle <= BlockedAngle + 1f) { UserOpen(byPlayer); return; }
            if (m_TargetAngle > ContactThreshold || m_Angle > 10f) UserClose(byPlayer);
            else UserOpen(byPlayer);
        }

        public void UserOpen(bool byPlayer)
        {
            bool canOpen = !Locked || Opened || Mode == DoorMode.Libre || EmergencyReleasePressed;
            if (!canOpen)
            {
                if (byPlayer)
                {
                    EventBus.Publish(SimEventTypes.DoorPulledWhileLocked, "");
                    if (Sim.Audio != null) Sim.Audio.PlayRattle(m_Leaf.position + Vector3.up);
                    m_RattleTime = 0.3f;
                }
                return;
            }
            m_TargetAngle = OpenAngle;
            ScheduleAutoClose(m_AutoCloseDelay + 1f);
            if (byPlayer) EventBus.Publish(SimEventTypes.DoorOpenedByUser, "");
        }

        public void UserClose(bool byPlayer)
        {
            bool blocked = Blocked;
            m_TargetAngle = blocked ? BlockedAngle : 0f;
            m_CloseScheduled = false;
            if (byPlayer)
            {
                EventBus.Publish(SimEventTypes.DoorClosedByUser, blocked ? "BLOCKED" : "OK");
                if (blocked && Sim.Audio != null) Sim.Audio.PlayDoorClunk(m_Leaf.position + Vector3.up);
            }
        }

        /// <summary>Ouverture sans autorisation (effraction simulée par le scénario).</summary>
        public void ForceOpen(float angle)
        {
            m_TargetAngle = Mathf.Clamp(angle, 10f, OpenAngle);
            m_CloseScheduled = false;
        }

        /// <summary>Appelé quand le carton est retiré : le ferme-porte peut refermer.</summary>
        public void OnObstacleRemoved()
        {
            if (m_TargetAngle > 0f && AutoCloseEnabled) ScheduleAutoClose(1.2f);
        }

        /// <summary>Utilisé par les scénarios pour placer la porte bloquée en position ouverte.</summary>
        public void SetOpenTarget(float angle)
        {
            m_TargetAngle = angle;
        }

        public void ScheduleAutoClose(float delay)
        {
            m_CloseTimer = delay;
            m_CloseScheduled = true;
        }

        // =================================================================
        // Logique interne
        // =================================================================
        float m_RattleTime;

        void Unlock()
        {
            UnlockCommand = true;
            Locked = false;
            m_PassageAuthorized = true;
            m_UnlockTimer = m_UnlockSeconds;
            RefreshLeds();
            Changed?.Invoke();
        }

        void Update()
        {
            if (m_Leaf == null) return;
            float dt = Time.deltaTime;

            // BP : impulsion courte
            if (m_BpTimer > 0f) { m_BpTimer -= dt; if (m_BpTimer <= 0f) { ManualUnlockRequested = false; Changed?.Invoke(); } }

            // Ferme-porte
            if (m_CloseScheduled && AutoCloseEnabled)
            {
                m_CloseTimer -= dt;
                if (m_CloseTimer <= 0f)
                {
                    m_CloseScheduled = false;
                    m_TargetAngle = Blocked ? BlockedAngle : 0f;
                }
            }
            if (Blocked && m_TargetAngle < BlockedAngle && m_Angle >= BlockedAngle - 0.5f) m_TargetAngle = BlockedAngle;

            // Animation du vantail
            float speed = m_TargetAngle > m_Angle ? 110f : 70f;
            m_Angle = Mathf.MoveTowards(m_Angle, m_TargetAngle, speed * dt);
            ApplyLeaf();

            // Contact d'ouverture (I1)
            bool nowOpen = m_Angle > ContactThreshold;
            if (nowOpen != Opened) OnContactChanged(nowOpen);

            // Fin de la commande de déverrouillage si la porte n'a pas été ouverte
            if (UnlockCommand && !Opened && Mode == DoorMode.Controle)
            {
                m_UnlockTimer -= dt;
                if (m_UnlockTimer <= 0f)
                {
                    UnlockCommand = false;
                    m_PassageAuthorized = false;
                    if (!EmergencyReleasePressed) Locked = true;
                    if (Sim.Reader != null) Sim.Reader.SetLed(BadgeReader.LedState.Off);
                    RefreshLeds();
                    Changed?.Invoke();
                }
            }

            // Reverrouillage après fermeture
            if (m_RelockTimer > 0f)
            {
                m_RelockTimer -= dt;
                if (m_RelockTimer <= 0f && !Opened && Mode != DoorMode.Libre && !EmergencyReleasePressed)
                {
                    Locked = true;
                    Sim.Journal?.Add("Porte verrouillée", JournalLevel.Info);
                    EventBus.Publish(SimEventTypes.DoorLocked, "");
                    RefreshLeds();
                    Changed?.Invoke();
                }
            }

            // Temporisation POTL
            if (Opened && Mode == DoorMode.Controle && !Inhibited && !EmergencyReleasePressed)
            {
                m_OpenTimer += dt;
                if (!OpenedTooLong && m_OpenTimer >= m_PotlSeconds)
                {
                    OpenedTooLong = true;
                    Sim.Alarms?.Raise(AlarmTypes.Potl, DoorName);
                    // Documentation TIL : activation du buzzer du lecteur sur alarme POTL.
                    if (m_Buzzer != null && !m_Buzzer.isPlaying) m_Buzzer.Play();
                    Changed?.Invoke();
                }
            }

            if (m_RattleTime > 0f) m_RattleTime -= dt;
        }

        void ApplyLeaf()
        {
            if (m_Leaf == null) return;
            float rattle = m_RattleTime > 0f ? Mathf.Sin(Time.time * 80f) * 0.8f : 0f;
            m_Leaf.localRotation = Quaternion.Euler(0f, m_Angle + rattle, 0f);
        }

        void OnContactChanged(bool open)
        {
            Opened = open;
            if (open)
            {
                m_OpenTimer = 0f;
                m_RelockTimer = 0f;
                bool authorized = m_PassageAuthorized || Mode == DoorMode.Libre || EmergencyReleasePressed;
                if (authorized)
                {
                    Sim.Journal?.Add("Porte ouverte", JournalLevel.Info);
                    // Documentation TIL : la LED verte s'éteint à l'ouverture de la porte.
                    if (Sim.Reader != null) Sim.Reader.SetLed(BadgeReader.LedState.Off);
                    if (Mode == DoorMode.Controle) UnlockCommand = false;
                    EventBus.Publish(SimEventTypes.DoorOpened, "AUTHORIZED");
                }
                else
                {
                    UnexpectedOpening = true;
                    Sim.Journal?.Add("Porte ouverte sans autorisation", JournalLevel.Warning);
                    EventBus.Publish(SimEventTypes.DoorOpened, "UNEXPECTED");
                    if (!Inhibited) Sim.Alarms?.Raise(AlarmTypes.Unexpected, DoorName);
                }
                if (Sim.Audio != null) Sim.Audio.PlayDoorClunk(m_Leaf.position + Vector3.up);
            }
            else
            {
                Sim.Journal?.Add("Porte fermée", JournalLevel.Info);
                EventBus.Publish(SimEventTypes.DoorClosed, "");
                if (OpenedTooLong) { OpenedTooLong = false; Sim.Alarms?.End(AlarmTypes.Potl); }
                if (UnexpectedOpening) { UnexpectedOpening = false; Sim.Alarms?.End(AlarmTypes.Unexpected); }
                StopBuzzer();
                m_PassageAuthorized = Mode == DoorMode.Libre;
                m_OpenTimer = 0f;
                if (Mode != DoorMode.Libre && !EmergencyReleasePressed) m_RelockTimer = 0.5f;
                if (Sim.Audio != null) Sim.Audio.PlayDoorClunk(m_Leaf.position + Vector3.up);
            }
            RefreshLeds();
            Changed?.Invoke();
        }

        void StopBuzzer()
        {
            if (m_Buzzer != null && m_Buzzer.isPlaying) m_Buzzer.Stop();
        }

        void RefreshLeds()
        {
            Shapes.SetColor(m_ContactLed, Opened ? Palette.LedRed : Palette.LedGreen);
            Shapes.SetColor(m_LockLed, Locked ? Palette.LedRed : Palette.LedGreen);
        }

        public static string ModeLabel(DoorMode m)
        {
            switch (m)
            {
                case DoorMode.Libre: return "Libre";
                case DoorMode.Bloque: return "Bloqué";
                default: return "Contrôlé";
            }
        }

        public string StateSummary()
        {
            if (UnexpectedOpening) return "Ouverture inattendue";
            if (OpenedTooLong) return "Ouverte trop longtemps (POTL)";
            if (Opened) return Blocked ? "Ouverte – bloquée par un obstacle" : "Ouverte";
            return Locked ? "Fermée, verrouillée" : "Fermée, déverrouillée";
        }
    }
}
