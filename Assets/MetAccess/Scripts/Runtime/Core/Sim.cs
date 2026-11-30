using UnityEngine;

namespace ProcessI.MetAccess
{
    /// <summary>
    /// Interface commune aux deux modes de jeu : casque VR (Meta Quest) et PC (clavier/souris).
    /// </summary>
    public interface IPlayerRig
    {
        bool IsVR { get; }
        Transform Head { get; }
        /// <summary>Objet représentant le badge tenu par le joueur (null en mode PC).</summary>
        Transform BadgeTransform { get; }
        /// <summary>Téléporte le joueur pour que sa tête se retrouve au-dessus de la position donnée, regard orienté selon yaw.</summary>
        void TeleportTo(Vector3 floorPosition, float yawDegrees);
        /// <summary>Transform auquel attacher le panneau de mission (poignet en VR, caméra en PC).</summary>
        Transform MissionPanelAnchor { get; }
        void SetBadgeLabel(string holder, string number);
    }

    /// <summary>
    /// Point d'accès central aux services de la simulation (rempli par MetAccessBootstrap).
    /// </summary>
    public static class Sim
    {
        public static AppConfig Config;
        public static DoorSystem Door;
        public static BadgeReader Reader;
        public static DoorObstacle Obstacle;
        public static AlarmManager Alarms;
        public static EventJournal Journal;
        public static AudioService Audio;
        public static IPlayerRig Player;
        public static TooltipDisplay Tooltip;
        public static ScenarioRunner Runner;
        public static SupervisionStation Supervision;
        public static NpcController Npc;
        public static ZoneTracker Zones;
        public static EnvironmentRefs Env;

        /// <summary>Badge actuellement tenu par le joueur (défini par le scénario).</summary>
        public static BadgeSpec CurrentBadge = new BadgeSpec { holder = "Stagiaire", number = "000123", authorized = true };

        public static Transform HeadOrNull => Player != null ? Player.Head : null;

        public static void Clear()
        {
            Config = null; Door = null; Reader = null; Obstacle = null; Alarms = null; Journal = null;
            Audio = null; Player = null; Tooltip = null; Runner = null; Supervision = null; Npc = null;
            Zones = null; Env = null;
        }
    }
}
