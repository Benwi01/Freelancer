using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static Freelancer.EditorTools.SceneKit;

namespace Freelancer.EditorTools
{
    /// <summary>
    /// Builds the Hub scene: the crew's small, slightly run-down ground-floor flat with the
    /// GigGrabber computer, and the town block outside its front door (see HubSceneBuilder.Town).
    /// Room interior is x -5..5, z -4..4, floor at 0, ceiling at 2.9; the front door is in the
    /// south wall at x 2.7..3.7 and opens onto Main Street.
    /// Computer on the north wall, couch on the south wall, kitchenette east, mattress west.
    /// </summary>
    static partial class HubSceneBuilder
    {
        const float Height = 2.9f;
        static Transform s_Root;

        [MenuItem("Freelancer/Setup/Build Hub Scene", priority = 21)]
        public static void BuildHubScene()
        {
            SetupUtil.EnsureFolders();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            LookSetup.ApplyToOpenScene();

            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(12f, 6f, -26f);
                cam.transform.LookAt(new Vector3(0f, 1.5f, -8f));
            }

            s_Root = new GameObject("Apartment").transform;
            BuildShell();
            BuildComputerCorner();
            BuildLounge();
            BuildKitchenette();
            BuildBedCorner();
            BuildWallDecor();
            BuildClutter();
            BuildLights();
            PlaceGameplay();
            BuildTown();

            new GameObject("SessionHud").AddComponent<SessionHud>();
            new GameObject("HubHud").AddComponent<HubHud>();
            new GameObject("GigComputerUI").AddComponent<GigComputerUI>();
            new GameObject("LandlordLetterUI").AddComponent<LandlordLetterUI>();
            new GameObject("RouletteHud").AddComponent<RouletteHud>();

            EditorSceneManager.SaveScene(scene, SetupUtil.HubScenePath);
            Debug.Log("[Freelancer] Built " + SetupUtil.HubScenePath);
        }

        static Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(s_Root, false);
            return t;
        }

        static Material M(string name, Color c, float smooth = 0.1f) => SetupUtil.Mat(name, c, smooth);

        // ---------- Room ----------

        static void BuildShell()
        {
            var g = Group("Shell");
            var wall = M("HubWall", Palette.HubWall);
            SetupUtil.Block("Floor", g, new Vector3(0f, -0.1f, 0f), new Vector3(10.4f, 0.2f, 8.4f), FloorboardTexture.Material(new Vector2(10.4f, 8.4f)));
            SetupUtil.Block("Ceiling", g, new Vector3(0f, Height + 0.1f, 0f), new Vector3(10.4f, 0.2f, 8.4f), M("Ceiling", Palette.Ceiling));
            NorthWall(g, wall);
            const float doorW = 2.7f, doorE = 3.7f, doorTop = 2.3f;
            SetupUtil.Block("WallS_W", g, new Vector3((-5.2f + doorW) / 2f, Height / 2f, -4.1f), new Vector3(doorW + 5.2f, Height, 0.2f), wall);
            SetupUtil.Block("WallS_E", g, new Vector3((doorE + 5.2f) / 2f, Height / 2f, -4.1f), new Vector3(5.2f - doorE, Height, 0.2f), wall);
            SetupUtil.Block("WallS_Lintel", g, new Vector3((doorW + doorE) / 2f, (doorTop + Height) / 2f, -4.1f), new Vector3(doorE - doorW, Height - doorTop, 0.2f), wall);
            SetupUtil.Block("WallE", g, new Vector3(5.1f, Height / 2f, 0f), new Vector3(0.2f, Height, 8.4f), wall);
            SetupUtil.Block("WallW", g, new Vector3(-5.1f, Height / 2f, 0f), new Vector3(0.2f, Height, 8.4f), wall);

            // Cream panelling on the lower part of the walls, with a rail on top.
            var panel = M("Wainscot", Palette.Wainscot);
            Box("PanelN", g, new Vector3(0f, 0.5f, 3.985f), new Vector3(10f, 1f, 0.03f), panel);
            Box("PanelS_W", g, new Vector3((-5f + doorW) / 2f, 0.5f, -3.985f), new Vector3(doorW + 5f, 1f, 0.03f), panel);
            Box("PanelS_E", g, new Vector3((doorE + 5f) / 2f, 0.5f, -3.985f), new Vector3(5f - doorE, 1f, 0.03f), panel);
            Box("PanelE", g, new Vector3(4.985f, 0.5f, 0f), new Vector3(0.03f, 1f, 8f), panel);
            Box("PanelW", g, new Vector3(-4.985f, 0.5f, 0f), new Vector3(0.03f, 1f, 8f), panel);
            Box("RailN", g, new Vector3(0f, 1.02f, 3.97f), new Vector3(10f, 0.05f, 0.06f), Stone);
            Box("RailS_W", g, new Vector3((-5f + doorW) / 2f, 1.02f, -3.97f), new Vector3(doorW + 5f, 0.05f, 0.06f), Stone);
            Box("RailS_E", g, new Vector3((doorE + 5f) / 2f, 1.02f, -3.97f), new Vector3(5f - doorE, 0.05f, 0.06f), Stone);
            Box("RailE", g, new Vector3(4.97f, 1.02f, 0f), new Vector3(0.06f, 0.05f, 8f), Stone);
            Box("RailW", g, new Vector3(-4.97f, 1.02f, 0f), new Vector3(0.06f, 0.05f, 8f), Stone);

            // Skirting boards all round, plus a water stain for that lived-in feel.
            Box("SkirtN", g, new Vector3(0f, 0.06f, 3.98f), new Vector3(10f, 0.12f, 0.04f), Stone);
            Box("SkirtS_W", g, new Vector3((-5f + doorW) / 2f, 0.06f, -3.98f), new Vector3(doorW + 5f, 0.12f, 0.04f), Stone);
            Box("SkirtS_E", g, new Vector3((doorE + 5f) / 2f, 0.06f, -3.98f), new Vector3(5f - doorE, 0.12f, 0.04f), Stone);
            Box("SkirtE", g, new Vector3(4.98f, 0.06f, 0f), new Vector3(0.04f, 0.12f, 8f), Stone);
            Box("SkirtW", g, new Vector3(-4.98f, 0.06f, 0f), new Vector3(0.04f, 0.12f, 8f), Stone);
            Box("Stain", g, new Vector3(-3.6f, 2.55f, 3.995f), new Vector3(0.9f, 0.45f, 0.004f), M("Stain", Palette.Stain));
            Box("StainDrip", g, new Vector3(-3.75f, 2.2f, 3.995f), new Vector3(0.18f, 0.4f, 0.004f), M("Stain", Palette.Stain));

            // Windows onto the back yard (see BuildBackYard), and the front door, propped open onto the street.
            foreach (float x in WindowXs) BackWindow(g, x);
            Box("DoorFrameL", g, new Vector3(doorW - 0.05f, doorTop / 2f, -3.97f), new Vector3(0.1f, doorTop, 0.06f), Stone);
            Box("DoorFrameR", g, new Vector3(doorE + 0.05f, doorTop / 2f, -3.97f), new Vector3(0.1f, doorTop, 0.06f), Stone);
            Box("DoorFrameTop", g, new Vector3((doorW + doorE) / 2f, doorTop + 0.05f, -3.97f), new Vector3(doorE - doorW + 0.2f, 0.1f, 0.06f), Stone);
            var door = SetupUtil.Empty("FrontDoor", g, new Vector3(doorE - 0.03f, 0f, -3.95f)).transform;
            door.localRotation = Quaternion.Euler(0f, 100f, 0f); // swung open into the flat, hinged on the east side
            Box("Panel", door, new Vector3(-0.48f, 1.12f, 0.03f), new Vector3(0.96f, 2.22f, 0.05f), M("Door0", Palette.Doors[0]));
            Vis(LowPolyMeshes.Sphere, "Handle", door, new Vector3(-0.85f, 1f, 0.08f), Vector3.one * 0.07f, M("Brass", Palette.Brass, 0.6f));
            Label("4C", g, door.TransformPoint(new Vector3(-0.48f, 1.95f, 0.065f)), door.rotation * Quaternion.Euler(0f, 180f, 0f), 0.08f, Palette.Trim, Palette.Brass);

            FurnitureKit.Place(g, "Rug", new Vector3(-0.6f, 0f, -0.6f), 0f, solid: false);
        }

        // Two real windows in the north wall, looking out over the back yard.
        static readonly float[] WindowXs = { -2.4f, 0.2f };
        const float WindowW = 1.2f, WindowBottom = 1.05f, WindowTop = 2.35f;

        /// <summary>The north wall (z 4..4.2), built round the two window openings.</summary>
        static void NorthWall(Transform g, Material wall)
        {
            float x = -5.2f;
            foreach (float wx in WindowXs)
            {
                float a = wx - WindowW / 2f, b = wx + WindowW / 2f;
                SetupUtil.Block("WallN", g, new Vector3((x + a) / 2f, Height / 2f, 4.1f), new Vector3(a - x, Height, 0.2f), wall);
                SetupUtil.Block("WallN_Below", g, new Vector3(wx, WindowBottom / 2f, 4.1f), new Vector3(WindowW, WindowBottom, 0.2f), wall);
                SetupUtil.Block("WallN_Above", g, new Vector3(wx, (WindowTop + Height) / 2f, 4.1f), new Vector3(WindowW, Height - WindowTop, 0.2f), wall);
                x = b;
            }
            SetupUtil.Block("WallN", g, new Vector3((x + 5.2f) / 2f, Height / 2f, 4.1f), new Vector3(5.2f - x, Height, 0.2f), wall);
        }

        /// <summary>A window in an opening of the north wall: frame lining the reveal, glazing bars, glass and a sill.</summary>
        static void BackWindow(Transform g, float x)
        {
            var w = SetupUtil.Empty("BackWindow", g, new Vector3(x, (WindowBottom + WindowTop) / 2f, 4.1f)).transform;
            float h = WindowTop - WindowBottom;
            const float t = 0.07f;
            Box("FrameL", w, new Vector3(-WindowW / 2f + t / 2f, 0f, 0f), new Vector3(t, h, 0.22f), Frame);
            Box("FrameR", w, new Vector3(WindowW / 2f - t / 2f, 0f, 0f), new Vector3(t, h, 0.22f), Frame);
            Box("FrameTop", w, new Vector3(0f, h / 2f - t / 2f, 0f), new Vector3(WindowW, t, 0.22f), Frame);
            Box("FrameBottom", w, new Vector3(0f, -h / 2f + t / 2f, 0f), new Vector3(WindowW, t, 0.22f), Frame);
            Box("BarV", w, new Vector3(0f, 0f, 0.02f), new Vector3(0.045f, h, 0.05f), Frame);
            Box("BarH", w, new Vector3(0f, 0.12f, 0.02f), new Vector3(WindowW, 0.045f, 0.05f), Frame);
            Box("Glass", w, new Vector3(0f, 0f, 0.02f), new Vector3(WindowW - 2f * t, h - 2f * t, 0.01f),
                SetupUtil.Transparent("BackWindowGlass", new Color(0.8f, 0.9f, 0.97f, 0.12f), 0.2f));
            Box("Sill", w, new Vector3(0f, -h / 2f - 0.02f, -0.13f), new Vector3(WindowW + 0.2f, 0.05f, 0.16f), Stone);
            // A cool bit of daylight spilling in.
            var day = SetupUtil.Empty("Daylight", w, new Vector3(0f, 0f, -0.9f)).AddComponent<Light>();
            day.type = LightType.Point;
            day.color = new Color(0.82f, 0.9f, 1f);
            day.range = 3.5f;
            day.intensity = 0.7f;
            day.shadows = LightShadows.None;
        }

        // ---------- The GigGrabber computer ----------

        static void BuildComputerCorner()
        {
            var g = Group("ComputerCorner");
            var desk = new Vector3(3.3f, 0f, 3.5f);
            FurnitureKit.Place(g, "Desk", desk, 180f);
            var top = desk + new Vector3(0f, 0.79f, 0f);

            // Monitor facing the room (-z), showing the app (its screen face is at desk z + 0.188).
            FurnitureKit.Place(g, "Monitor", top + new Vector3(0f, 0f, 0.2f), 180f, solid: false);
            Box("ScreenBar", g, desk + new Vector3(0f, 1.545f, 0.186f), new Vector3(0.94f, 0.09f, 0.008f),
                SetupUtil.Emissive("ScreenBar", Palette.GigOrange, 0.55f));
            Label("GigGrabber", g, desk + new Vector3(-0.3f, 1.545f, 0.18f), Quaternion.identity, 0.045f, Palette.PartyWhite);
            Label("1 new gig near you!", g, desk + new Vector3(0f, 1.36f, 0.18f), Quaternion.identity, 0.05f, Palette.Trim);
            Label("Wedding Cake Delivery  -  $120", g, desk + new Vector3(0f, 1.22f, 0.18f), Quaternion.identity, 0.032f, Palette.Trim);

            FurnitureKit.Place(g, "Keyboard", top + new Vector3(0f, 0f, -0.15f), 182f, solid: false);
            FurnitureKit.Place(g, "Mouse", top + new Vector3(0.42f, 0f, -0.16f), 170f, solid: false);
            FurnitureKit.Place(g, "Mug", top + new Vector3(-0.6f, 0f, -0.1f), 210f, solid: false);
            FurnitureKit.Place(g, "DeskLamp", top + new Vector3(0.62f, 0f, 0.2f), 200f, solid: false);

            // Office chair, pushed back and turned a little, as if someone just got up.
            FurnitureKit.Place(g, "OfficeChair", desk + new Vector3(0.1f, 0f, -0.82f), 15f);

            // What the E key talks to: a trigger around the desk and monitor.
            var computer = new GameObject("GigComputer");
            computer.transform.SetParent(g, false);
            computer.transform.position = desk + new Vector3(0f, 1.05f, 0.05f);
            var trigger = computer.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.7f, 0.75f, 0.9f);
            computer.AddComponent<GigComputer>();
        }

        // ---------- Couch and coffee table ----------

        static void BuildLounge()
        {
            var g = Group("Lounge");
            FurnitureKit.Place(g, "Couch", new Vector3(-2f, 0f, -3.5f), 0f);
            var t = new Vector3(-2f, 0f, -2.2f);
            FurnitureKit.Place(g, "CoffeeTable", t, 0f);
            // Tonight's dinner, and the evidence.
            FurnitureKit.Place(g, "PizzaBox", t + new Vector3(-0.22f, 0.43f, 0f), 12f, solid: false);
            Label("PIZZA", g, t + new Vector3(-0.22f, 0.483f, 0f), Quaternion.Euler(90f, 12f, 0f), 0.045f, Palette.PartyWhite);
            FurnitureKit.Place(g, "Can", t + new Vector3(0.3f, 0.43f, 0.1f), 0f, solid: false);
            FurnitureKit.Place(g, "Can", t + new Vector3(0.38f, 0.463f, -0.14f), Quaternion.Euler(0f, 30f, 0f) * Quaternion.Euler(0f, 0f, 90f), solid: false);
            FurnitureKit.Place(g, "Can", new Vector3(-0.75f, 0.033f, -2.9f), Quaternion.Euler(0f, 110f, 0f) * Quaternion.Euler(0f, 0f, 90f), solid: false); // one that rolled off
        }

        // ---------- Kitchenette ----------

        static void BuildKitchenette()
        {
            var g = Group("Kitchenette");
            // Along the east wall (x = 5), fronts facing west; the sink is at z -1.5.
            FurnitureKit.Place(g, "KitchenCounter", new Vector3(4.69f, 0f, -1.8f), -90f);
            FurnitureKit.Place(g, "KitchenWallUnit", new Vector3(4.825f, 1.75f, -1.8f), -90f);
            FurnitureKit.Place(g, "Microwave", new Vector3(4.75f, 0.92f, -2.6f), -90f);
            FurnitureKit.Place(g, "Fridge", new Vector3(4.62f, 0f, 0.25f), -90f);   // door at x 4.27
            Box("StickyNote", g, new Vector3(4.262f, 1.55f, 0.15f), new Vector3(0.006f, 0.22f, 0.22f), M("StickyNote", Palette.StickyNote));
            Label("RENT DUE\nFRIDAY!!", g, new Vector3(4.257f, 1.55f, 0.15f), Quaternion.Euler(0f, 90f, 0f), 0.028f, Palette.Trim);
        }

        // ---------- Mattress corner ----------

        static void BuildBedCorner()
        {
            var g = Group("BedCorner");
            FurnitureKit.Place(g, "Mattress", new Vector3(-4.15f, 0f, 1.6f), 0f);   // pillow end at -z
            FurnitureKit.Place(g, "DeadPlant", new Vector3(-4.5f, 0f, -3.5f), 30f);  // a plant that has given up
        }

        // ---------- Clutter ----------

        static void BuildClutter()
        {
            var g = Group("Clutter");
            // Laundry pile next to the mattress.
            FurnitureKit.Place(g, "LaundryPile", new Vector3(-3.05f, 0f, 3.3f), 20f, solid: false);

            // Stack of pizza boxes at the end of the couch.
            FurnitureKit.Place(g, "PizzaStack", new Vector3(-0.4f, 0f, -3.55f), 0f);

            // Sneakers kicked off by the door.
            FurnitureKit.Place(g, "Sneaker", new Vector3(1.9f, 0f, -3.55f), 165f, solid: false);
            FurnitureKit.Place(g, "Sneaker", new Vector3(2.15f, 0f, -3.45f), 215f, solid: false);

            // Floor lamp by the couch.
            FurnitureKit.Place(g, "FloorLamp", new Vector3(-3.75f, 0f, -3.5f), 0f);
            Lamp(g, new Vector3(-3.75f, 1.3f, -3.2f), 3.5f, 0.9f);

            // Wall clock (always late), on the north wall.
            FurnitureKit.Place(g, "WallClock", new Vector3(1.6f, 1.99f, 4f), 180f, solid: false);

            // Corkboard over the desk end of the east wall: the crew's "business plan".
            FurnitureKit.Place(g, "Corkboard", new Vector3(5f, 1f, 2.5f), -90f, solid: false);
            var read = Quaternion.Euler(0f, 90f, 0f); // read from the room, looking east
            Label("CALL\nLANDLORD", g, new Vector3(4.962f, 1.55f, 2.25f), read, 0.022f, Palette.Trim);
            Label("GIG LIST\ncake: done\nbar: ???", g, new Vector3(4.962f, 1.53f, 2.55f), read, 0.018f, Palette.Trim);
            Label("$$$", g, new Vector3(4.962f, 1.27f, 2.72f), read, 0.035f, Palette.Trim);
        }

        // ---------- Posters ----------

        static void BuildWallDecor()
        {
            var g = Group("WallDecor");
            // GigGrabber "motivational" poster on the west wall (inside face x = -5).
            var face = Quaternion.Euler(0f, -90f, 0f); // readable from the room
            Box("HustlePoster", g, new Vector3(-4.99f, 1.7f, -1.4f), new Vector3(0.01f, 1.05f, 0.75f), M("GigOrange", Palette.GigOrange));
            Label("HUSTLE.", g, new Vector3(-4.98f, 1.85f, -1.4f), face, 0.13f, Palette.PartyWhite);
            Label("GigGrabber\nbe your own boss*", g, new Vector3(-4.98f, 1.45f, -1.4f), face, 0.04f, Palette.PartyWhite);

            // Pins in the poster's corners.
            foreach (float dy in new[] { -0.47f, 0.47f })
            foreach (float dz in new[] { -0.32f, 0.32f })
                Vis(LowPolyMeshes.Sphere, "Pin", g, new Vector3(-4.98f, 1.7f + dy, -1.4f + dz), Vector3.one * 0.03f, M("Hydrant", Palette.Hydrant));

            // A wonky framed photo above the mattress: a holiday nobody can afford any more.
            var photo = SetupUtil.Empty("Photo", g, new Vector3(-4.985f, 1.6f, 1.6f)).transform;
            photo.localRotation = Quaternion.Euler(4f, 0f, 0f);
            Box("Frame", photo, Vector3.zero, new Vector3(0.03f, 0.5f, 0.65f), M("TableWood", Palette.Wood));
            Box("Sky", photo, new Vector3(0.017f, 0.05f, 0f), new Vector3(0.005f, 0.32f, 0.55f), M("PhotoSky", new Color(0.55f, 0.78f, 0.95f)));
            Box("Sea", photo, new Vector3(0.018f, -0.13f, 0f), new Vector3(0.005f, 0.1f, 0.55f), M("PhotoSea", new Color(0.2f, 0.5f, 0.75f)));
            Box("Sand", photo, new Vector3(0.019f, -0.17f, 0f), new Vector3(0.005f, 0.06f, 0.55f), M("PhotoSand", new Color(0.95f, 0.85f, 0.6f)));
            Vis(LowPolyMeshes.Sphere, "Sun", photo, new Vector3(0.019f, 0.12f, -0.15f), new Vector3(0.006f, 0.09f, 0.09f), M("StickyNote", Palette.StickyNote));

            // Band poster over the couch, framed: someone's very real music career.
            var faceSouth = Quaternion.Euler(0f, 180f, 0f); // readable from the room, looking south
            Box("BandFrame", g, new Vector3(-2f, 1.85f, -3.985f), new Vector3(1.25f, 0.8f, 0.03f), M("Plastic", new Color(0.13f, 0.14f, 0.17f), 0.35f));
            Box("BandPoster", g, new Vector3(-2f, 1.85f, -3.968f), new Vector3(1.15f, 0.7f, 0.005f), M("BandPoster", new Color(0.36f, 0.22f, 0.5f)));
            Box("BandStripe", g, new Vector3(-2f, 1.72f, -3.964f), new Vector3(1.15f, 0.12f, 0.004f), M("GigOrange", Palette.GigOrange));
            Label("DISCO LLAMAS", g, new Vector3(-2f, 1.97f, -3.962f), faceSouth, 0.12f, Palette.StickyNote);
            Label("LIVE  -  ONE NIGHT ONLY  -  1998", g, new Vector3(-2f, 1.72f, -3.96f), faceSouth, 0.035f, Palette.PartyWhite);
        }

        // ---------- Lights ----------

        static void BuildLights()
        {
            var g = Group("Lights");
            // Fabric pendant in the middle; its light sits just under the shade, softer than before.
            FurnitureKit.Place(g, "PendantLamp", new Vector3(0f, Height, 0f), 0f, solid: false);
            Lamp(g, new Vector3(0f, 2.05f, 0f), 9f, 1.25f);
            Lamp(g, new Vector3(3.9f, 1.3f, 3.3f), 3.5f, 1.2f);   // desk lamp
            Lamp(g, new Vector3(3.9f, 2.3f, -1.8f), 4.5f, 1f);    // kitchen
        }

        // ---------- Spawns and props ----------

        static void PlaceGameplay()
        {
            var g = Group("Gameplay");
            var players = new GameObject("PlayerSpawner");
            players.transform.SetParent(g, false);
            players.transform.position = new Vector3(0f, 0.1f, -0.8f);
            players.transform.rotation = Quaternion.Euler(0f, 35f, 0f); // turned toward the computer
            for (int i = 0; i < SessionManager.MaxPlayers; i++)
                SetupUtil.Empty("Spawn" + (i + 1), players.transform, new Vector3(-1.5f + i * 1f, 0f, 0f));
            var spawner = players.AddComponent<PlayerSpawner>();
            var so = new SerializedObject(spawner);
            so.FindProperty("playerPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<NetworkObject>(PrefabBuilder.PlayerPath);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Moving boxes nobody unpacked: something to throw while you wait.
            Spawner(g, PrefabBuilder.BoxPath, new Vector3(0.6f, 0.4f, 2.6f), 15f);
            Spawner(g, PrefabBuilder.BoxPath, new Vector3(1.2f, 0.4f, 3.1f), -10f);
            Spawner(g, PrefabBuilder.BoxPath, new Vector3(0.9f, 0.95f, 2.85f), 40f);
            Spawner(g, PrefabBuilder.BucketPath, new Vector3(2.4f, 0.4f, -2.6f), 0f);
            // Clutter that begs to be thrown.
            Spawner(g, PrefabBuilder.FootballPath, new Vector3(0.4f, 0.2f, 0.6f), 0f);
            Spawner(g, PrefabBuilder.TrafficConePath, new Vector3(4.45f, 0.05f, -3.6f), 20f);
            Spawner(g, PrefabBuilder.PizzaBoxPath, new Vector3(0.2f, 0.05f, -2.4f), -25f);
        }
    }
}
