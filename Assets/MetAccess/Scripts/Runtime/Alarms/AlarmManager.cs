using System;
using System.Collections.Generic;

namespace ProcessI.MetAccess
{
    public static class AlarmTypes
    {
        public const string Potl = "POTL";               // propriété OpenedTooLong
        public const string Unexpected = "UNEXPECTED";   // propriété UnexpectedOpening
        public const string Emergency = "EMERGENCY";     // propriété EmergencyDoorReleasedPressed

        public static string Label(string type)
        {
            switch (type)
            {
                case Potl: return "Porte ouverte trop longtemps (POTL)";
                case Unexpected: return "Ouverture inattendue";
                case Emergency: return "Ouverture d'urgence actionnée";
                default: return type;
            }
        }

        public static string Property(string type)
        {
            switch (type)
            {
                case Potl: return "OpenedTooLong";
                case Unexpected: return "UnexpectedOpening";
                case Emergency: return "EmergencyDoorReleasedPressed";
                default: return type;
            }
        }
    }

    public enum AlarmVisualState
    {
        /// <summary>Alarme en cours, en attente d'acquittement : fond rouge, texte blanc.</summary>
        ActiveUnacknowledged,
        /// <summary>Alarme acquittée mais cause toujours présente : fond blanc, texte rouge.</summary>
        ActiveAcknowledged,
        /// <summary>Cause disparue, reste à acquitter.</summary>
        EndedUnacknowledged,
    }

    public class AlarmRecord
    {
        public int Id;
        public string Type;
        public string Label;
        public string Location;
        public string Clock;
        public float RaisedAt;
        public bool Active;
        public bool Acknowledged;
        public float AckAt = -1f;
        public float EndedAt = -1f;

        public AlarmVisualState VisualState =>
            Active ? (Acknowledged ? AlarmVisualState.ActiveAcknowledged : AlarmVisualState.ActiveUnacknowledged)
                   : AlarmVisualState.EndedUnacknowledged;

        public string StateText
        {
            get
            {
                switch (VisualState)
                {
                    case AlarmVisualState.ActiveUnacknowledged: return "En cours – à acquitter";
                    case AlarmVisualState.ActiveAcknowledged: return "Acquittée – toujours en cours";
                    default: return "Terminée – à acquitter";
                }
            }
        }
    }

    /// <summary>
    /// Gestion des alarmes « acquittables » : une alarme ne disparaît de la liste
    /// que lorsqu'elle est à la fois ACQUITTÉE par l'opérateur ET TERMINÉE (cause disparue).
    /// C'est la distinction pédagogique centrale de l'exercice.
    /// </summary>
    public class AlarmManager
    {
        readonly List<AlarmRecord> m_Alarms = new List<AlarmRecord>();
        int m_NextId = 1;
        public IReadOnlyList<AlarmRecord> Alarms => m_Alarms;
        public event Action Changed;
        /// <summary>Historique complet de la session (y compris alarmes disparues), pour le débriefing.</summary>
        public readonly List<AlarmRecord> History = new List<AlarmRecord>();

        public bool AnyActive
        {
            get { foreach (var a in m_Alarms) if (a.Active) return true; return false; }
        }

        public bool AnyUnacknowledged
        {
            get { foreach (var a in m_Alarms) if (!a.Acknowledged) return true; return false; }
        }

        public bool IsActive(string type)
        {
            foreach (var a in m_Alarms) if (a.Active && a.Type == type) return true;
            return false;
        }

        public AlarmRecord Raise(string type, string location)
        {
            foreach (var a in m_Alarms)
                if (a.Active && a.Type == type) return a;

            var rec = new AlarmRecord
            {
                Id = m_NextId++,
                Type = type,
                Label = AlarmTypes.Label(type),
                Location = location,
                Clock = DateTime.Now.ToString("HH:mm:ss"),
                RaisedAt = UnityEngine.Time.time,
                Active = true,
            };
            m_Alarms.Insert(0, rec);
            History.Add(rec);
            Sim.Journal?.Add("ALARME : " + rec.Label + " – " + location, JournalLevel.Alarm);
            EventBus.Publish(SimEventTypes.AlarmRaised, type);
            Changed?.Invoke();
            return rec;
        }

        public void End(string type)
        {
            bool changed = false;
            foreach (var a in m_Alarms.ToArray())
            {
                if (!a.Active || a.Type != type) continue;
                a.Active = false;
                a.EndedAt = UnityEngine.Time.time;
                changed = true;
                Sim.Journal?.Add("Fin d'alarme : " + a.Label, JournalLevel.Info);
                EventBus.Publish(SimEventTypes.AlarmEnded, type);
                TryClear(a);
            }
            if (changed) Changed?.Invoke();
        }

        public void EndAll()
        {
            foreach (var a in m_Alarms.ToArray())
                if (a.Active) End(a.Type);
        }

        public void Acknowledge(AlarmRecord a)
        {
            if (a == null || a.Acknowledged) return;
            a.Acknowledged = true;
            a.AckAt = UnityEngine.Time.time;
            Sim.Journal?.Add("Acquittement opérateur : " + a.Label + (a.Active ? " (alarme toujours en cours)" : ""), JournalLevel.Operator);
            EventBus.Publish(SimEventTypes.AlarmAcknowledged, a.Type + (a.Active ? "|ACTIVE" : "|ENDED"));
            TryClear(a);
            Changed?.Invoke();
        }

        void TryClear(AlarmRecord a)
        {
            if (a.Active || !a.Acknowledged) return;
            m_Alarms.Remove(a);
            EventBus.Publish(SimEventTypes.AlarmCleared, a.Type);
        }

        public void Reset()
        {
            m_Alarms.Clear();
            History.Clear();
            Changed?.Invoke();
        }
    }
}
