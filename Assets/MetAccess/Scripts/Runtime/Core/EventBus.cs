using System;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Types d'événements de simulation. Ces chaînes sont utilisées dans les fichiers JSON
    /// de scénarios (champ "eventType" des objectifs et des erreurs).
    /// </summary>
    public static class SimEventTypes
    {
        // Contrôle d'accès
        public const string BadgePresented = "BADGE_PRESENTED";          // détail : player:<porteur> | npc:<porteur>
        public const string AccessGranted = "ACCESS_GRANTED";            // détail : player:<porteur> | npc:<porteur> | BP | REMOTE
        public const string AccessDenied = "ACCESS_DENIED";              // détail : player:<motif> | npc:<motif>
        public const string ManualUnlockRequested = "MANUAL_UNLOCK_REQUESTED"; // bouton poussoir (BP) de sortie
        public const string RemoteUnlock = "REMOTE_UNLOCK";              // télécommande Unlock depuis la supervision

        // Porte
        public const string DoorOpened = "DOOR_OPENED";                  // détail : AUTHORIZED | UNEXPECTED
        public const string DoorClosed = "DOOR_CLOSED";
        public const string DoorLocked = "DOOR_LOCKED";
        public const string DoorOpenedByUser = "DOOR_OPENED_BY_USER";
        public const string DoorClosedByUser = "DOOR_CLOSED_BY_USER";    // détail : OK | BLOCKED
        public const string DoorPulledWhileLocked = "DOOR_PULLED_LOCKED";
        public const string ModeChanged = "MODE_CHANGED";                // détail : Controle | Libre | Bloque
        public const string ObstacleRemoved = "OBSTACLE_REMOVED";
        public const string EmergencyReleasePressed = "EMERGENCY_RELEASE_PRESSED";
        public const string EmergencyReleaseReset = "EMERGENCY_RELEASE_RESET";

        // Alarmes / supervision
        public const string AlarmRaised = "ALARM_RAISED";                // détail : POTL | UNEXPECTED | EMERGENCY
        public const string AlarmEnded = "ALARM_ENDED";                  // détail : type
        public const string AlarmAcknowledged = "ALARM_ACKNOWLEDGED";    // détail : <type>|ACTIVE ou <type>|ENDED
        public const string AlarmCleared = "ALARM_CLEARED";              // alarme terminée ET acquittée (disparaît de la liste)
        public const string AlarmInhibited = "ALARM_INHIBITED";          // mise hors surveillance de la porte
        public const string SurveillanceRestored = "SURVEILLANCE_RESTORED";
        public const string JournalConsulted = "JOURNAL_CONSULTED";      // détail : texte de la ligne consultée
        public const string SupervisionChecked = "SUPERVISION_CHECKED";  // détail : ACTIVE_ALARM | NO_ACTIVE_ALARM
        public const string CallMade = "CALL_MADE";                      // détail : identifiant du contact appelé
        public const string ReportSubmitted = "REPORT_SUBMITTED";        // main courante

        // Joueur
        public const string Inspected = "INSPECTED";                     // détail : identifiant de l'équipement
        public const string ZoneEntered = "ZONE_ENTERED";                // détail : hall | supervision | door | secure

        // Session
        public const string ScenarioStarted = "SCENARIO_STARTED";
        public const string ScenarioEnded = "SCENARIO_ENDED";
        public const string QuizAnswered = "QUIZ_ANSWERED";
        public const string Info = "INFO";
    }

    public struct SimEvent
    {
        public string Type;
        public string Detail;
        public float Time;

        public override string ToString() => string.IsNullOrEmpty(Detail) ? Type : Type + " (" + Detail + ")";
    }

    /// <summary>
    /// Bus d'événements très simple : chaque composant publie ce qu'il se passe,
    /// le moteur de scénario écoute et évalue les objectifs.
    /// </summary>
    public static class EventBus
    {
        public static event Action<SimEvent> Published;

        public static void Publish(string type, string detail = "")
        {
            var e = new SimEvent { Type = type, Detail = detail ?? string.Empty, Time = UnityEngine.Time.time };
            Published?.Invoke(e);
        }

        /// <summary>Appelé au démarrage pour éviter les abonnés fantômes (Enter Play Mode sans rechargement de domaine).</summary>
        public static void ResetSubscribers()
        {
            Published = null;
        }
    }
}
