using System.Collections;
using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Carton déposé dans l'embrasure : il empêche le ferme-porte de refermer la porte,
    /// ce qui déclenche l'alarme POTL. Le joueur doit le trouver et le retirer.
    /// </summary>
    public class DoorObstacle : MonoBehaviour
    {
        public bool InDoorway { get; private set; }
        Vector3 m_DoorwayPos;
        Vector3 m_AsidePos;
        Vector3 m_HiddenPos = new Vector3(0f, -10f, 0f);
        Interactable m_Interactable;
        Coroutine m_Move;

        public void Init(Vector3 doorwayPos, Vector3 asidePos, AppConfig cfg)
        {
            m_DoorwayPos = doorwayPos;
            m_AsidePos = asidePos;
            m_Interactable = Interactable.Add(gameObject,
                cfg.EquipmentTitle("obstacle", "Carton"),
                cfg.EquipmentDescription("obstacle", "Un carton posé au sol."),
                OnActivated, 2.2f);
            m_Interactable.DynamicText = () => InDoorway ? "<color=#FFB040>Il bloque la fermeture de la porte.</color>\nGâchette : retirer le carton." : "";
            Hide();
        }

        public void Hide()
        {
            if (m_Move != null) StopCoroutine(m_Move);
            InDoorway = false;
            transform.localPosition = m_HiddenPos;
            gameObject.SetActive(false);
        }

        /// <summary>Place le carton dans l'embrasure (porte supposée ouverte).</summary>
        public void Place()
        {
            if (m_Move != null) StopCoroutine(m_Move);
            gameObject.SetActive(true);
            transform.localPosition = m_DoorwayPos;
            transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            InDoorway = true;
        }

        void OnActivated()
        {
            if (!InDoorway) return;
            InDoorway = false;
            EventBus.Publish(SimEventTypes.ObstacleRemoved, "");
            if (m_Move != null) StopCoroutine(m_Move);
            m_Move = StartCoroutine(MoveAside());
            if (Sim.Door != null) Sim.Door.OnObstacleRemoved();
        }

        IEnumerator MoveAside()
        {
            var start = transform.localPosition;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.6f;
                var p = Vector3.Lerp(start, m_AsidePos, Mathf.SmoothStep(0f, 1f, t));
                p.y += Mathf.Sin(t * Mathf.PI) * 0.35f;
                transform.localPosition = p;
                yield return null;
            }
            transform.localPosition = m_AsidePos;
            m_Move = null;
        }
    }
}
