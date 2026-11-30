using UnityEngine;
using UnityEngine.UI;

namespace ProcessI.MetAccess
{
    /// <summary>Références vers les éléments du décor utiles aux scénarios.</summary>
    public class EnvironmentRefs
    {
        public Transform Root;
        public Vector3 SpawnHall = new Vector3(-6f, 0f, 0f);
        public float SpawnHallYaw = 90f;
        public Vector3 SpawnSupervision = new Vector3(-5.5f, 0f, 5.25f);
        public float SpawnSupervisionYaw = 0f;
        public Vector3 SpawnSecure = new Vector3(3f, 0f, 0f);
        public float SpawnSecureYaw = -90f;
        public Vector3 SpawnDoor = new Vector3(-1.4f, 0f, 0.2f);
        public float SpawnDoorYaw = 90f;

        public Vector3 NpcHallStart = new Vector3(-7f, 0f, -1.8f);
        public Vector3 NpcReaderSpot = new Vector3(-0.65f, 0f, 0.75f);
        public Vector3 NpcDoorwayHall = new Vector3(-0.45f, 0f, 0.05f);
        public Vector3 NpcSecureDrop = new Vector3(0.75f, 0f, 0.55f);
        public Vector3 NpcSecureNearDoor = new Vector3(0.65f, 0f, 0.2f);
        public Vector3 NpcSecureExit = new Vector3(5.2f, 0f, -2.4f);
        public Vector3 NpcHallExit = new Vector3(-7.5f, 0f, -2.5f);
    }

    /// <summary>
    /// Construit tout le bâtiment virtuel avec des formes de base (aucun modèle 3D externe) :
    ///  - Hall d'accueil (x -8..0, z -3..3)
    ///  - Porte contrôlée dans la cloison x = 0 (lecteur côté hall, BP + BBG + ventouse côté zone sécurisée)
    ///  - Zone sécurisée (x 0..6, z -3..3) avec coffret UTL
    ///  - PC Sécurité (x -8..-3, z 3..7) avec le poste de supervision
    /// Le PC Sécurité n'a pas de vue directe sur la porte : il faut se déplacer pour constater.
    /// </summary>
    public static class EnvironmentBuilder
    {
        const float H = 3f;      // hauteur sous plafond
        const float T = 0.15f;   // épaisseur des murs

        public static EnvironmentRefs Build(Transform parent, AppConfig cfg)
        {
            var env = new EnvironmentRefs();
            var root = Shapes.Empty("Environment", parent, Vector3.zero).transform;
            env.Root = root;

            BuildLighting(root);
            BuildShell(root);
            BuildFurniture(root);
            BuildSigns(root, cfg);
            BuildDoor(root, cfg);
            BuildEquipment(root, cfg);

            // Poste de supervision
            Sim.Supervision = SupervisionStation.Create(root, cfg);

            // PNJ
            Sim.Npc = NpcController.Create(root);

            // Zones
            var zones = root.gameObject.AddComponent<ZoneTracker>();
            zones.AddZone("hall", new Vector3(-8f, 0f, -3f), new Vector3(0f, 0f, 3f));
            zones.AddZone("secure", new Vector3(0f, 0f, -3f), new Vector3(6f, 0f, 3f));
            zones.AddZone("supervision", new Vector3(-8f, 0f, 3f), new Vector3(-3f, 0f, 7f));
            zones.AddZone("door", new Vector3(-1.6f, 0f, -1.4f), new Vector3(1.6f, 0f, 1.6f));
            Sim.Zones = zones;

            return env;
        }

        // ------------------------------------------------------------------
        static void BuildLighting(Transform root)
        {
            var lightGo = Shapes.Empty("Sun", root, Vector3.zero, Quaternion.Euler(55f, -35f, 0f));
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.9f;
            light.shadows = LightShadows.None;
            light.color = new Color(1f, 0.97f, 0.92f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.64f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.50f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.30f, 0.32f);
            RenderSettings.fog = false;
        }

        static GameObject Wall(Transform root, string name, float x0, float x1, float z0, float z1, float y0, float y1, Color c)
        {
            var center = new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
            var size = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
            return Shapes.Box(name, root, center, size, c);
        }

        static void Floor(Transform root, string name, float x0, float x1, float z0, float z1, Color c)
        {
            var f = Wall(root, name, x0, x1, z0, z1, -0.1f, 0f, c);
            f.AddComponent<TeleportSurface>();
        }

        static void BuildShell(Transform root)
        {
            var shell = Shapes.Empty("Shell", root, Vector3.zero).transform;
            // Sols
            Floor(shell, "Floor_Hall", -8f, 0f, -3f, 3f, Palette.Floor);
            Floor(shell, "Floor_Secure", 0f, 6f, -3f, 3f, Palette.FloorSecure);
            Floor(shell, "Floor_PC", -8f, -3f, 3f, 7f, Palette.Floor);
            Floor(shell, "Floor_PCDoor", -5f, -4f, 2.9f, 3.1f, Palette.Floor);
            // Bande de couleur au sol devant la porte
            Wall(shell, "FloorMark", -1.2f, -0.08f, -0.6f, 0.6f, 0f, 0.005f, new Color(0.9f, 0.75f, 0.1f));

            // Plafonds
            Wall(shell, "Ceiling_Main", -8f, 6f, -3f, 3f, H, H + 0.1f, Palette.Ceiling);
            Wall(shell, "Ceiling_PC", -8f, -3f, 3f, 7f, H, H + 0.1f, Palette.Ceiling);

            // Murs extérieurs
            Wall(shell, "Wall_West", -8f - T, -8f, -3f, 7f, 0f, H, Palette.Wall);
            Wall(shell, "Wall_South", -8f, 6f, -3f - T, -3f, 0f, H, Palette.Wall);
            Wall(shell, "Wall_East", 6f, 6f + T, -3f, 3f, 0f, H, Palette.SecureWall);
            Wall(shell, "Wall_North_Secure", -3f, 6f, 3f, 3f + T, 0f, H, Palette.SecureWall);
            Wall(shell, "Wall_PC_North", -8f, -3f, 7f, 7f + T, 0f, H, Palette.Wall);
            Wall(shell, "Wall_PC_East", -3f, -3f + T, 3f, 7f, 0f, H, Palette.Wall);
            // Cloison Hall / PC Sécurité avec ouverture (x -5..-4)
            Wall(shell, "Wall_HallPC_A", -8f, -5f, 3f, 3f + T, 0f, H, Palette.Wall);
            Wall(shell, "Wall_HallPC_B", -4f, -3f, 3f, 3f + T, 0f, H, Palette.Wall);
            Wall(shell, "Wall_HallPC_Lintel", -5f, -4f, 3f, 3f + T, 2.2f, H, Palette.Wall);

            // Cloison Hall / Zone sécurisée (x = 0) avec baie de porte z -0.5..0.5, h 2.1
            Wall(shell, "Wall_Divider_S", -T / 2f, T / 2f, -3f, -0.53f, 0f, H, Palette.WallAccent);
            Wall(shell, "Wall_Divider_N", -T / 2f, T / 2f, 0.53f, 3f, 0f, H, Palette.WallAccent);
            Wall(shell, "Wall_Divider_Lintel", -T / 2f, T / 2f, -0.53f, 0.53f, 2.13f, H, Palette.WallAccent);
            // Plinthes décoratives
            Wall(shell, "Skirting_Hall", -8f, -0.08f, -2.99f, -2.97f, 0f, 0.1f, Palette.Dark);
        }

        static void BuildFurniture(Transform root)
        {
            var f = Shapes.Empty("Furniture", root, Vector3.zero).transform;
            // Banque d'accueil
            Shapes.Box("Reception_Desk", f, new Vector3(-6.6f, 0.55f, -1.9f), new Vector3(2.2f, 1.1f, 0.6f), Palette.Wood);
            Shapes.Box("Reception_Top", f, new Vector3(-6.6f, 1.12f, -1.9f), new Vector3(2.3f, 0.04f, 0.7f), new Color(0.9f, 0.9f, 0.9f));
            // Banc
            Shapes.Box("Bench", f, new Vector3(-7.5f, 0.23f, 1.5f), new Vector3(0.5f, 0.45f, 2.0f), Palette.Metal);
            // Plante
            Shapes.Primitive(PrimitiveType.Cylinder, "Pot", f, new Vector3(-1.5f, 0.25f, 2.5f), new Vector3(0.4f, 0.25f, 0.4f), new Color(0.3f, 0.3f, 0.3f));
            Shapes.Primitive(PrimitiveType.Sphere, "Plant", f, new Vector3(-1.5f, 0.85f, 2.5f), new Vector3(0.7f, 0.8f, 0.7f), Palette.Plant, false);
            // Zone sécurisée : étagères et bureaux
            for (int i = 0; i < 3; i++)
                Shapes.Box("Shelf_" + i, f, new Vector3(2f + i * 1.4f, 0.9f, -2.7f), new Vector3(1.2f, 1.8f, 0.45f), new Color(0.35f, 0.38f, 0.42f));
            Shapes.Box("Desk_Secure", f, new Vector3(4.5f, 0.375f, 1.5f), new Vector3(1.4f, 0.75f, 0.8f), Palette.Wood);
            // PC Sécurité : bureau de supervision, chaise, armoire
            Shapes.Box("Supervision_Desk", f, new Vector3(-5.5f, 0.375f, 6.35f), new Vector3(2.0f, 0.75f, 0.8f), new Color(0.3f, 0.3f, 0.33f));
            Shapes.Box("Chair_Seat", f, new Vector3(-5.5f, 0.45f, 5.6f), new Vector3(0.5f, 0.08f, 0.5f), Palette.Dark, false);
            Shapes.Box("Cabinet", f, new Vector3(-7.6f, 1.0f, 5f), new Vector3(0.6f, 2.0f, 1.2f), Palette.Metal);
        }

        static void Sign(Transform root, string text, Vector3 pos, float yaw, Vector2 size, Color bg, Color fg, int fontSize = 90)
        {
            var c = UIFactory.CreateCanvas("Sign_" + text, root, pos, Quaternion.Euler(0f, yaw, 0f), size);
            var rt = (RectTransform)c.transform;
            UIFactory.Panel(rt, "Bg", bg);
            var t = UIFactory.Label(rt, "Text", text, fontSize, fg, TextAnchor.MiddleCenter);
            t.fontStyle = FontStyle.Bold;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        static void BuildSigns(Transform root, AppConfig cfg)
        {
            var s = Shapes.Empty("Signs", root, Vector3.zero).transform;
            // Au-dessus de la porte, côté hall (regard vers +x)
            Sign(s, "ZONE SÉCURISÉE – ACCÈS CONTRÔLÉ", new Vector3(-0.085f, 2.5f, 0f), 90f, new Vector2(2.0f, 0.3f), new Color(0.75f, 0.1f, 0.1f), Color.white, 70);
            // Côté zone sécurisée (regard vers -x)
            Sign(s, "SORTIE – HALL", new Vector3(0.085f, 2.5f, 0f), -90f, new Vector2(1.2f, 0.25f), new Color(0.1f, 0.5f, 0.2f), Color.white, 70);
            // Entrée du PC Sécurité, côté hall (regard vers +z)
            Sign(s, "PC SÉCURITÉ", new Vector3(-4.5f, 2.55f, 2.92f), 0f, new Vector2(1.2f, 0.25f), Palette.WallAccent, Color.white, 80);
            // Hall
            Sign(s, cfg.siteName.ToUpperInvariant(), new Vector3(-7.92f, 2.2f, -0.5f), -90f, new Vector2(3.0f, 0.35f), new Color(1f, 1f, 1f, 0.9f), Palette.WallAccent, 70);
            Sign(s, "ACCUEIL", new Vector3(-6.6f, 1.35f, -1.56f), 180f, new Vector2(0.8f, 0.15f), Palette.WallAccent, Color.white, 80);
        }

        static void BuildDoor(Transform root, AppConfig cfg)
        {
            var doorRoot = Shapes.Empty("ControlledDoor", root, Vector3.zero).transform;
            var door = doorRoot.gameObject.AddComponent<DoorSystem>();

            // Huisserie
            Shapes.Box("Frame_Hinge", doorRoot, new Vector3(0f, 1.065f, -0.515f), new Vector3(0.17f, 2.13f, 0.04f), Palette.Frame);
            Shapes.Box("Frame_Latch", doorRoot, new Vector3(0f, 1.065f, 0.515f), new Vector3(0.17f, 2.13f, 0.04f), Palette.Frame);
            Shapes.Box("Frame_Head", doorRoot, new Vector3(0f, 2.115f, 0f), new Vector3(0.17f, 0.04f, 1.07f), Palette.Frame);

            // Vantail (pivot sur l'axe des paumelles)
            var pivot = Shapes.Empty("LeafPivot", doorRoot, new Vector3(0f, 0f, -0.47f)).transform;
            var leaf = Shapes.Box("Leaf", pivot, new Vector3(0f, 1.0f, 0.465f), new Vector3(0.045f, 1.98f, 0.92f), Palette.DoorLeaf);
            Shapes.Box("Window", pivot, new Vector3(0f, 1.45f, 0.465f), new Vector3(0.05f, 0.5f, 0.2f), new Color(0.6f, 0.75f, 0.85f), false);
            Shapes.Box("Handle_Hall", pivot, new Vector3(-0.05f, 1.0f, 0.82f), new Vector3(0.03f, 0.03f, 0.14f), Palette.Metal, false);
            Shapes.Box("Handle_Secure", pivot, new Vector3(0.05f, 1.0f, 0.82f), new Vector3(0.03f, 0.03f, 0.14f), Palette.Metal, false);
            Shapes.Box("Lock_Plate", pivot, new Vector3(0.04f, 1.97f, 0.8f), new Vector3(0.012f, 0.05f, 0.2f), Palette.Metal, false);
            Shapes.Box("Contact_Magnet", pivot, new Vector3(0.035f, 1.97f, 0.6f), new Vector3(0.012f, 0.02f, 0.06f), Color.white, false);

            var leafIt = Interactable.Add(leaf,
                cfg.EquipmentTitle("door", "Porte contrôlée"),
                cfg.EquipmentDescription("door", "Gâchette : ouvrir / fermer la porte."),
                () => door.UserToggle(true), 2.0f);
            leafIt.DynamicText = () => "État : " + door.StateSummary();

            // Ferme-porte (côté zone sécurisée, en haut du vantail)
            var closer = Shapes.Box("DoorCloser", pivot, new Vector3(0.06f, 1.9f, 0.25f), new Vector3(0.05f, 0.06f, 0.35f), Palette.Dark);
            Inspectable(closer, "closer", cfg, "Ferme-porte", "Referme automatiquement la porte après un passage.", () => door.AutoCloseEnabled ? "Fonctionnel" : "<color=#FF6060>Défaillant</color>");

            // Contact d'ouverture (I1) – côté zone sécurisée, en haut de l'huisserie
            var contact = Shapes.Box("OpeningContact", doorRoot, new Vector3(0.1f, 2.07f, 0.13f), new Vector3(0.025f, 0.03f, 0.09f), Color.white);
            var contactLed = Shapes.Led("OpeningContact_LED", doorRoot, new Vector3(0.117f, 2.07f, 0.13f), 0.014f, Palette.LedGreen);
            Inspectable(contact, "contact", cfg, "Contact d'ouverture (I1)",
                "Informe l'automate de l'état ouvert/fermé de la porte. Il lance la temporisation POTL.",
                () => "État du contact : " + (door.Opened ? "<color=#FF6060>OUVERT</color>" : "<color=#60FF80>FERMÉ</color>"));

            // Ventouse électromagnétique avec contact de verrouillage (I4)
            var maglock = Shapes.Box("Maglock", doorRoot, new Vector3(0.1f, 2.045f, 0.36f), new Vector3(0.05f, 0.06f, 0.25f), Palette.Metal);
            var lockLed = Shapes.Led("Maglock_LED", doorRoot, new Vector3(0.127f, 2.045f, 0.24f), 0.014f, Palette.LedRed);
            Inspectable(maglock, "lock", cfg, "Ventouse électromagnétique (R1 / I4)",
                "Verrouille la porte. Le relais R1 coupe son alimentation pour déverrouiller ; le contact I4 remonte l'état de verrouillage.",
                () => "Verrouillage : " + (door.Locked ? "VERROUILLÉE" : "<color=#60FF80>DÉVERROUILLÉE</color>"));

            door.Init(pivot, contactLed, lockLed, cfg);
            Sim.Door = door;

            // Lecteur de badge – côté hall
            var readerGo = Shapes.Box("BadgeReader", doorRoot, new Vector3(-0.095f, 1.2f, 0.85f), new Vector3(0.03f, 0.13f, 0.085f), Palette.Dark);
            var readerLed = Shapes.Led("Reader_LED", doorRoot, new Vector3(-0.112f, 1.255f, 0.85f), 0.016f, Palette.LedBlue);
            Shapes.Box("Reader_Logo", doorRoot, new Vector3(-0.111f, 1.18f, 0.85f), new Vector3(0.002f, 0.04f, 0.04f), new Color(0.4f, 0.4f, 0.45f), false);
            var sense = Shapes.Empty("Reader_SensePoint", doorRoot, new Vector3(-0.14f, 1.19f, 0.85f)).transform;
            var reader = readerGo.AddComponent<BadgeReader>();
            reader.Init(readerLed, sense, cfg);
            Sim.Reader = reader;
            var readerIt = Interactable.Add(readerGo, cfg.EquipmentTitle("reader", "Lecteur de badge"),
                cfg.EquipmentDescription("reader", "Approchez le badge (main gauche) à quelques centimètres, ou gâchette pour présenter le badge."),
                () => { EventBus.Publish(SimEventTypes.Inspected, "reader"); reader.PresentBadge(Sim.CurrentBadge, true); }, 1.6f);
            readerIt.DynamicText = () => "Mode de la porte : " + DoorSystem.ModeLabel(door.Mode);

            // Buzzer du lecteur (alarme POTL)
            if (Sim.Audio != null) door.SetBuzzer(Sim.Audio.CreateLoop(doorRoot, new Vector3(-0.1f, 1.2f, 0.85f), false, 0.5f));

            // BP de sortie (I2) – côté zone sécurisée
            var bp = Shapes.Box("ExitButton", doorRoot, new Vector3(0.09f, 1.1f, 0.85f), new Vector3(0.03f, 0.085f, 0.085f), Color.white);
            Shapes.Box("ExitButton_Cap", doorRoot, new Vector3(0.108f, 1.1f, 0.85f), new Vector3(0.01f, 0.05f, 0.05f), new Color(0.15f, 0.4f, 0.85f), false);
            var bpIt = Interactable.Add(bp, cfg.EquipmentTitle("exit_button", "Bouton poussoir de sortie (I2)"),
                cfg.EquipmentDescription("exit_button", "Commande d'ouverture depuis la zone sécurisée. Gâchette : appuyer."),
                () => door.PressExitButton(), 1.6f);
            bpIt.DynamicText = () => door.ManualUnlockRequested ? "Commande en cours" : "";

            // Déclencheur manuel vert (BBG, I3)
            var bbg = Shapes.Box("EmergencyRelease", doorRoot, new Vector3(0.095f, 1.3f, 1.15f), new Vector3(0.04f, 0.12f, 0.12f), Palette.GreenBox);
            Shapes.Box("EmergencyRelease_Glass", doorRoot, new Vector3(0.117f, 1.3f, 1.15f), new Vector3(0.004f, 0.07f, 0.07f), new Color(0.85f, 0.95f, 0.9f), false);
            var bbgIt = Interactable.Add(bbg, cfg.EquipmentTitle("bbg", "Déclencheur manuel d'issue de secours (I3)"),
                cfg.EquipmentDescription("bbg", "À n'utiliser qu'en cas d'urgence : déverrouille la porte. Gâchette : actionner / réarmer."),
                () => door.ToggleEmergencyRelease(), 1.6f);
            bbgIt.DynamicText = () => door.EmergencyReleasePressed ? "<color=#FF6060>ACTIONNÉ – à réarmer</color>" : "Au repos";

            // Carton (obstacle)
            var box = Shapes.Box("Obstacle_Carton", root, new Vector3(0f, -10f, 0f), new Vector3(0.26f, 0.3f, 0.3f), Palette.Cardboard);
            Shapes.Box("Tape", box.transform, new Vector3(0f, 0.505f, 0f), new Vector3(0.2f, 0.01f, 1.01f), new Color(0.85f, 0.75f, 0.55f), false);
            var obstacle = box.AddComponent<DoorObstacle>();
            obstacle.Init(new Vector3(0.2f, 0.15f, 0.22f), new Vector3(0.9f, 0.15f, -1.2f), cfg);
            Sim.Obstacle = obstacle;
        }

        static void BuildEquipment(Transform root, AppConfig cfg)
        {
            // Coffret UTL dans la zone sécurisée (mur nord)
            var utl = Shapes.Box("UTL_Cabinet", root, new Vector3(3f, 1.5f, 2.85f), new Vector3(0.45f, 0.55f, 0.15f), new Color(0.85f, 0.85f, 0.88f));
            Shapes.Led("UTL_LED", root, new Vector3(3.15f, 1.7f, 2.77f), 0.015f, Palette.LedGreen);
            var c = UIFactory.CreateCanvas("UTL_Label", root, new Vector3(3f, 1.45f, 2.77f), Quaternion.identity, new Vector2(0.4f, 0.12f));
            var rt = (RectTransform)c.transform;
            UIFactory.Label(rt, "Text", "UTL – Contrôle d'accès\nModule porte", 22, Palette.Dark, TextAnchor.MiddleCenter);
            Inspectable(utl, "utl", cfg, "Coffret UTL (automate + module porte)",
                "Câblage type d'une porte : R1 relais d'ouverture · I1 contact état de porte · I2 commande d'ouverture (BP) · I3 issue de secours (BBG) · I4 état de verrouillage.",
                null);
        }

        static void Inspectable(GameObject go, string id, AppConfig cfg, string defaultTitle, string defaultBody, System.Func<string> dynamic)
        {
            string title = cfg.EquipmentTitle(id, defaultTitle);
            string body = cfg.EquipmentDescription(id, defaultBody);
            Interactable it = null;
            it = Interactable.Add(go, title, body, () =>
            {
                EventBus.Publish(SimEventTypes.Inspected, id);
                if (Sim.Tooltip != null)
                {
                    var text = it.BuildTooltip();
                    Sim.Tooltip.Pin(title, text, go.transform.position, 6f);
                }
            }, 2.2f);
            it.DynamicText = dynamic;
        }
    }
}
