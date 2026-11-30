using System.Collections.Generic;
using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Détecte l'entrée du joueur dans des zones nommées (hall, supervision, door, secure)
    /// en testant la position de la tête : aucun collider ni Rigidbody nécessaire.
    /// </summary>
    public class ZoneTracker : MonoBehaviour
    {
        class Zone
        {
            public string Id;
            public Bounds Bounds;
            public bool Inside;
        }

        readonly List<Zone> m_Zones = new List<Zone>();

        public void AddZone(string id, Vector3 min, Vector3 max)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(min.x, -1f, min.z), new Vector3(max.x, 4f, max.z));
            m_Zones.Add(new Zone { Id = id, Bounds = b });
        }

        public bool IsInside(string id)
        {
            foreach (var z in m_Zones) if (z.Id == id) return z.Inside;
            return false;
        }

        /// <summary>Réinitialise l'état pour qu'une nouvelle entrée soit à nouveau signalée.</summary>
        public void ResetState()
        {
            foreach (var z in m_Zones) z.Inside = false;
        }

        void Update()
        {
            var head = Sim.HeadOrNull;
            if (head == null) return;
            var p = head.position;
            foreach (var z in m_Zones)
            {
                bool inside = z.Bounds.Contains(p);
                if (inside && !z.Inside) EventBus.Publish(SimEventTypes.ZoneEntered, z.Id);
                z.Inside = inside;
            }
        }
    }
}
