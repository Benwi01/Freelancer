using UnityEditor;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>
    /// The flat upgrades sold on GigGrabber (<see cref="FlatUpgradeCatalog"/>). Each gets a
    /// <see cref="FlatUpgradeSlot"/>: the bought version is built into the scene hidden, and the
    /// slot shows it (and hides what it replaces) once the crew owns it.
    /// </summary>
    static partial class HubSceneBuilder
    {
        static void BuildFlatUpgrades()
        {
            var g = Group("FlatUpgrades");

            // Live plant, for the one that has given up in the corner by the couch.
            var plantSpot = new Vector3(-4.5f, 0f, -3.5f);
            UpgradeSlot(g, "live-plant",
                Piece(g, "LivePlant", plantSpot, 30f),
                FurnitureKit.Place(g, "DeadPlant", plantSpot, 30f));

            // Neon pizza on the back wall, between the windows.
            var neon = Holder(g, "NeonSign");
            FurnitureKit.Place(neon.transform, "NeonSign", new Vector3(-1.1f, 1.38f, 3.97f), 180f, solid: false); // board stands just off the wall
            Glow(neon, new Vector3(-1.1f, 1.7f, 3.6f), new Color(1f, 0.35f, 0.7f), 2.6f, 1.1f);
            UpgradeSlot(g, "neon-sign", neon);

            // The telly, facing the couch across the coffee table.
            var tv = Holder(g, "TV");
            FurnitureKit.Place(tv.transform, "TV", new Vector3(-2f, 0f, -0.95f), 180f);
            Glow(tv, new Vector3(-2f, 1f, -1.4f), new Color(0.55f, 0.7f, 1f), 2.4f, 0.7f);
            UpgradeSlot(g, "tv", tv);

            // Fish tank against the west wall, between the bed and the HUSTLE poster.
            var tank = Holder(g, "FishTank");
            var tankSpot = new Vector3(-4.77f, 0f, -0.3f);
            FurnitureKit.Place(tank.transform, "FishTank", tankSpot, 90f);
            var water = SetupUtil.Empty("Water", tank.transform, tankSpot + new Vector3(0f, 1f, 0f));
            water.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // local x runs along the tank
            for (int i = 0; i < 3; i++)
            {
                var pivot = SetupUtil.Empty("Fish" + (i + 1), water.transform, new Vector3((i - 1) * 0.2f, (i - 1) * 0.07f, (i % 2) * 0.05f - 0.02f));
                FurnitureKit.Place(pivot.transform, "Fish", pivot.transform.position, Quaternion.Euler(0f, 90f, 0f), solid: false);
                var swim = pivot.AddComponent<FishSwim>();
                var so = new SerializedObject(swim);
                so.FindProperty("halfWidth").floatValue = 0.3f - Mathf.Abs(i - 1) * 0.08f;
                so.FindProperty("depth").floatValue = 0.07f;
                so.FindProperty("speed").floatValue = 0.08f + i * 0.025f;
                so.FindProperty("phase").floatValue = i * 2.1f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Glow(tank, tankSpot + new Vector3(0.7f, 1.2f, 0f), new Color(0.5f, 0.85f, 1f), 1.8f, 0.45f); // out in front, not inside the water
            UpgradeSlot(g, "fish-tank", tank);

            // An actual bed, for the mattress on the floor.
            var bedSpot = new Vector3(-4.15f, 0f, 1.6f); // pillow end at -z
            UpgradeSlot(g, "bed",
                Piece(g, "Bed", bedSpot, 0f),
                FurnitureKit.Place(g, "Mattress", bedSpot, 0f));

            // Velvet sofa, for the old couch.
            var couchSpot = new Vector3(-2f, 0f, -3.5f);
            UpgradeSlot(g, "comfy-couch",
                Piece(g, "ComfyCouch", couchSpot, 0f),
                FurnitureKit.Place(g, "Couch", couchSpot, 0f));
        }

        /// <summary>An empty at the origin to hold a bought thing's pieces (it scales from there when it pops in).</summary>
        static GameObject Holder(Transform parent, string name) => SetupUtil.Empty(name, parent, Vector3.zero);

        /// <summary>A single furniture piece wrapped in a holder at its own spot, so it pops in from the floor.</summary>
        static GameObject Piece(Transform parent, string piece, Vector3 spot, float yaw)
        {
            var holder = SetupUtil.Empty(piece, parent, spot);
            FurnitureKit.Place(holder.transform, piece, spot, yaw);
            return holder;
        }

        static void Glow(GameObject holder, Vector3 position, Color color, float range, float intensity)
        {
            var light = SetupUtil.Empty("Glow", holder.transform, position - holder.transform.position).AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        static void UpgradeSlot(Transform parent, string id, GameObject bought, GameObject replaces = null)
        {
            if (FlatUpgradeCatalog.IndexOf(id) < 0) throw new System.Exception($"No flat upgrade '{id}'");
            // These come and go (and pop in), so they mustn't be static-batched.
            foreach (var t in bought.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            if (replaces != null)
                foreach (var t in replaces.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;

            var slot = new GameObject("Upgrade_" + id);
            slot.transform.SetParent(parent, false);
            var c = slot.AddComponent<FlatUpgradeSlot>();
            var so = new SerializedObject(c);
            so.FindProperty("upgradeId").stringValue = id;
            so.FindProperty("bought").objectReferenceValue = bought;
            so.FindProperty("replaces").objectReferenceValue = replaces;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
