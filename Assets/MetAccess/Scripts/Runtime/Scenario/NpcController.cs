using System.Collections;
using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Personnage non joueur très simple (formes de base) utilisé par les scénarios :
    /// passage avec badge puis dépôt d'un carton, ou ouverture forcée de la porte.
    /// </summary>
    public class NpcController : MonoBehaviour
    {
        const float WalkSpeed = 1.3f;
        Coroutine m_Routine;

        public static NpcController Create(Transform parent)
        {
            var root = Shapes.Empty("PNJ", parent, Vector3.zero).transform;
            var npc = root.gameObject.AddComponent<NpcController>();
            var shirt = new Color(0.25f, 0.35f, 0.55f);
            Shapes.Primitive(PrimitiveType.Capsule, "Body", root, new Vector3(0f, 0.9f, 0f), new Vector3(0.45f, 0.65f, 0.3f), shirt, false);
            Shapes.Primitive(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 1.62f, 0f), Vector3.one * 0.22f, new Color(0.85f, 0.7f, 0.58f), false);
            Shapes.Box("Badge", root, new Vector3(0.1f, 1.2f, 0.16f), new Vector3(0.05f, 0.08f, 0.005f), Color.white, false);
            Shapes.Box("Cap", root, new Vector3(0f, 1.73f, 0.02f), new Vector3(0.24f, 0.06f, 0.26f), new Color(0.15f, 0.15f, 0.18f), false);
            npc.Carried = Shapes.Box("CarriedBox", root, new Vector3(0f, 1.0f, 0.3f), new Vector3(0.3f, 0.3f, 0.3f), Palette.Cardboard, false);
            npc.Hide();
            return npc;
        }

        public GameObject Carried;

        public void Hide()
        {
            if (m_Routine != null) StopCoroutine(m_Routine);
            m_Routine = null;
            gameObject.SetActive(false);
        }

        void Show(Vector3 pos, bool carrying)
        {
            gameObject.SetActive(true);
            transform.position = pos;
            if (Carried != null) Carried.SetActive(carrying);
        }

        IEnumerator WalkTo(Vector3 target)
        {
            target.y = 0f;
            while (true)
            {
                var p = transform.position; p.y = 0f;
                var d = target - p;
                if (d.magnitude < 0.05f) break;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized), Time.deltaTime * 8f);
                transform.position = Vector3.MoveTowards(p, target, WalkSpeed * Time.deltaTime);
                yield return null;
            }
        }

        IEnumerator Face(Vector3 dir)
        {
            dir.y = 0f;
            var target = Quaternion.LookRotation(dir.normalized);
            float t = 0f;
            while (t < 1f) { t += Time.deltaTime * 3f; transform.rotation = Quaternion.Slerp(transform.rotation, target, t); yield return null; }
        }

        /// <summary>
        /// Scénario POTL : le PNJ badge depuis le hall, ouvre la porte, la franchit,
        /// pose un carton qui bloque la fermeture puis s'éloigne et disparaît.
        /// </summary>
        public void PassAndBlock(EnvironmentRefs env, BadgeSpec badge)
        {
            if (m_Routine != null) StopCoroutine(m_Routine);
            m_Routine = StartCoroutine(PassAndBlockRoutine(env, badge));
        }

        IEnumerator PassAndBlockRoutine(EnvironmentRefs env, BadgeSpec badge)
        {
            Show(env.NpcHallStart, true);
            yield return WalkTo(env.NpcReaderSpot);
            yield return Face(Vector3.right);
            yield return new WaitForSeconds(0.6f);
            if (Sim.Reader != null) Sim.Reader.PresentBadge(badge, false);
            yield return new WaitForSeconds(0.8f);
            if (Sim.Door != null) { Sim.Door.UserOpen(false); Sim.Door.ScheduleAutoClose(60f); }
            yield return new WaitForSeconds(0.8f);
            yield return WalkTo(env.NpcDoorwayHall);
            yield return WalkTo(env.NpcSecureDrop);
            yield return new WaitForSeconds(0.5f);
            if (Carried != null) Carried.SetActive(false);
            if (Sim.Obstacle != null) Sim.Obstacle.Place();
            if (Sim.Door != null) Sim.Door.ScheduleAutoClose(1.5f);
            yield return new WaitForSeconds(0.6f);
            yield return WalkTo(env.NpcSecureExit);
            Hide();
        }

        /// <summary>
        /// Scénario ouverture inattendue : le PNJ force la porte depuis la zone sécurisée
        /// (pas de BP, pas de badge) et s'enfuit dans le hall.
        /// </summary>
        public void ForceDoor(EnvironmentRefs env, float angle)
        {
            if (m_Routine != null) StopCoroutine(m_Routine);
            m_Routine = StartCoroutine(ForceDoorRoutine(env, angle));
        }

        IEnumerator ForceDoorRoutine(EnvironmentRefs env, float angle)
        {
            Show(env.NpcSecureExit, false);
            yield return WalkTo(env.NpcSecureNearDoor);
            yield return Face(Vector3.left);
            yield return new WaitForSeconds(1.0f);
            if (Sim.Door != null) Sim.Door.ForceOpen(angle);
            yield return new WaitForSeconds(1.2f);
            yield return WalkTo(env.NpcDoorwayHall);
            yield return WalkTo(env.NpcHallExit);
            Hide();
        }
    }
}
