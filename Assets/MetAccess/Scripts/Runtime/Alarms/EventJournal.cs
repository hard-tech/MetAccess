using System;
using System.Collections.Generic;

namespace ProcessI.MetAccess
{
    public enum JournalLevel { Info, Access, Warning, Alarm, Operator }

    public class JournalEntry
    {
        public string Clock;
        public string Text;
        public JournalLevel Level;
        public float SimTime;
    }

    /// <summary>
    /// Journal des événements affiché sur le poste de supervision
    /// (passages autorisés/interdits, ouverture/fermeture de porte, alarmes, actions opérateur).
    /// </summary>
    public class EventJournal
    {
        public const int MaxEntries = 60;
        readonly List<JournalEntry> m_Entries = new List<JournalEntry>();
        public IReadOnlyList<JournalEntry> Entries => m_Entries;
        public event Action Changed;

        public void Add(string text, JournalLevel level = JournalLevel.Info)
        {
            m_Entries.Insert(0, new JournalEntry
            {
                Clock = DateTime.Now.ToString("HH:mm:ss"),
                Text = text,
                Level = level,
                SimTime = UnityEngine.Time.time,
            });
            if (m_Entries.Count > MaxEntries) m_Entries.RemoveAt(m_Entries.Count - 1);
            Changed?.Invoke();
        }

        public void Clear()
        {
            m_Entries.Clear();
            Changed?.Invoke();
        }
    }
}
