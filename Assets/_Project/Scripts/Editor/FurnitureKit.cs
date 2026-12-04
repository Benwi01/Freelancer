using UnityEditor;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>
    /// Furniture for the crew's flat, from the modelled pieces (Art/Props/Furniture.fbx, made by
    /// SourceArt/furniture.py into SourceArt/Furniture.blend): desk, monitor, keyboard, mouse, mug,
    /// desk lamp, office chair, couch, coffee table, kitchen counter (with sink), wall cupboards,
    /// microwave, fridge, mattress, floor lamp, the dead plant and the ceiling pendant; and the clutter:
    /// rug, pizza boxes, cans, sneakers, laundry pile, wall clock, corkboard, traffic cone and football;
    /// and the flat upgrades sold on GigGrabber: comfy couch, bed, live plant, TV, fish tank (and fish), neon sign.
    ///
    /// Every piece faces +Z with its origin in the middle of its footprint, on the floor (or the
    /// surface it stands on), so <see cref="Place"/> only needs a spot and a yaw.
    /// </summary>
    static class FurnitureKit
    {
        public const string ModelPath = SetupUtil.Root + "/Art/Props/Furniture.fbx";

        static GameObject s_Model;

        static GameObject Model()
        {
            if (s_Model != null) return s_Model;
            if (AssetImporter.GetAtPath(ModelPath) is not ModelImporter importer)
            {
                AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
                importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            }
            importer.globalScale = 1f;
            importer.bakeAxisConversion = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var (name, mat) in new[]
                     {
                         ("Wood", SetupUtil.Mat("TableWood", Palette.Wood)),
                         ("WoodLight", SetupUtil.Mat("WoodLight", new Color(0.7f, 0.47f, 0.28f))),
                         ("Dark", SetupUtil.Mat("Plastic", new Color(0.13f, 0.14f, 0.17f), 0.35f)),
                         ("Metal", SceneKit.Metal),
                         ("Chrome", SetupUtil.Mat("Chrome", new Color(0.78f, 0.8f, 0.84f), 0.75f)),
                         ("Screen", SetupUtil.Emissive("Screen", Palette.Screen, 1.1f)),
                         ("KeyCap", SetupUtil.Mat("KeyCap", new Color(0.86f, 0.87f, 0.9f))),
                         ("Orange", SetupUtil.Mat("GigOrange", Palette.GigOrange)),
                         ("Coffee", SetupUtil.Mat("Coffee", new Color(0.25f, 0.14f, 0.08f), 0.6f)),
                         ("Bulb", SceneKit.WarmLight),
                         ("Fabric", SetupUtil.Mat("Blanket", Palette.Blanket)),
                         ("Couch", SetupUtil.Mat("Couch", Palette.Couch)),
                         ("Cushion", SetupUtil.Mat("Cushion", Palette.Cushion)),
                         ("Patch", SetupUtil.Mat("CouchPatch", Palette.CouchPatch)),
                         ("Counter", SceneKit.Stone),
                         ("Cabinet", SetupUtil.Mat("KitchenCabinet", new Color(0.91f, 0.85f, 0.72f))),
                         ("White", SetupUtil.Mat("PartyWhite", Palette.PartyWhite)),
                         ("Glass", SetupUtil.Mat("ApplianceGlass", new Color(0.1f, 0.13f, 0.17f), 0.8f)),
                         ("Mattress", SetupUtil.Mat("Mattress", new Color(0.95f, 0.94f, 0.9f))),
                         ("Blanket", SetupUtil.Mat("Blanket", Palette.Blanket)),
                         ("Shade", SetupUtil.Mat("LampShade", new Color(0.98f, 0.95f, 0.88f))),
                         ("Diffuser", SetupUtil.Emissive("LampDiffuser", new Color(1f, 0.93f, 0.78f), 1.4f)),
                         ("Terracotta", SetupUtil.Mat("Terracotta", Palette.Terracotta)),
                         ("Soil", SetupUtil.Mat("Soil", new Color(0.24f, 0.16f, 0.11f))),
                         ("DeadLeaf", SetupUtil.Mat("DeadLeaf", Palette.DeadLeaf)),
                         ("RugBase", SetupUtil.Mat("RugBase", new Color(0.27f, 0.36f, 0.55f))),
                         ("RugBorder", SetupUtil.Mat("RugBorder", new Color(0.93f, 0.86f, 0.7f))),
                         ("RugAccent", SetupUtil.Mat("RugAccent", new Color(0.85f, 0.45f, 0.3f))),
                         ("Cardboard", SetupUtil.Mat("Cardboard", Palette.Cardboard)),
                         ("Grease", SetupUtil.Mat("Grease", new Color(0.6f, 0.42f, 0.24f), 0.4f)),
                         ("ClothBlue", SetupUtil.Mat("Blanket", Palette.Blanket)),
                         ("ClothPink", SetupUtil.Mat("ClothPink", Palette.PartyPink)),
                         ("ClothWhite", SetupUtil.Mat("PartyWhite", Palette.PartyWhite)),
                         ("ClothGreen", SetupUtil.Mat("ClothGreen", Palette.Leaf)),
                         ("Sole", SetupUtil.Mat("SneakerSole", new Color(0.95f, 0.95f, 0.93f))),
                         ("CanRed", SetupUtil.Mat("Hydrant", Palette.Hydrant)),
                         ("ConeOrange", SetupUtil.Mat("ConeOrange", new Color(1f, 0.45f, 0.1f), 0.3f)),
                         ("Cork", SetupUtil.Mat("Cork", new Color(0.76f, 0.58f, 0.38f))),
                         ("NoteYellow", SetupUtil.Mat("StickyNote", Palette.StickyNote)),
                         ("NoteBlue", SetupUtil.Mat("NoteBlue", new Color(0.6f, 0.8f, 0.95f))),
                         ("PinRed", SetupUtil.Mat("Hydrant", Palette.Hydrant)),
                         // Flat upgrades
                         ("Velvet", SetupUtil.Mat("Velvet", new Color(0.15f, 0.42f, 0.4f))),
                         ("VelvetLight", SetupUtil.Mat("VelvetLight", new Color(0.22f, 0.52f, 0.49f))),
                         ("Mustard", SetupUtil.Mat("Mustard", new Color(0.93f, 0.7f, 0.2f))),
                         ("Leaf", SetupUtil.Mat("ClothGreen", Palette.Leaf)),
                         ("LeafDark", SetupUtil.Mat("LeafDark", new Color(0.16f, 0.42f, 0.2f))),
                         ("Water", SetupUtil.Transparent("TankWater", new Color(0.45f, 0.78f, 0.92f, 0.35f), 0.3f)),
                         ("Gravel", SetupUtil.Mat("Gravel", new Color(0.85f, 0.78f, 0.62f))),
                         ("FishOrange", SetupUtil.Mat("FishOrange", new Color(1f, 0.5f, 0.12f), 0.5f)),
                         ("Neon", SetupUtil.Emissive("NeonPink", new Color(1f, 0.3f, 0.7f), 2.2f)),
                         ("NeonYellow", SetupUtil.Emissive("NeonYellow", new Color(1f, 0.85f, 0.3f), 2f)),
                         ("TvScreen", SetupUtil.Emissive("TvScreen", new Color(0.16f, 0.32f, 0.62f), 0.55f)),
                         ("Duvet", SetupUtil.Mat("Duvet", new Color(0.96f, 0.88f, 0.72f))),
                         ("Brass", SetupUtil.Mat("Brass", new Color(0.8f, 0.64f, 0.3f), 0.6f)),
                     })
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_Fur_" + name), mat);
            importer.SaveAndReimport();
            s_Model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            return s_Model;
        }

        /// <summary>
        /// Put a copy of <paramref name="piece"/> at <paramref name="position"/>, its front turned to
        /// <paramref name="yaw"/> (0 = facing +Z). Solid pieces get a box collider round the mesh.
        /// </summary>
        public static GameObject Place(Transform parent, string piece, Vector3 position, float yaw, bool solid = true) =>
            Place(parent, piece, position, Quaternion.Euler(0f, yaw, 0f), solid);

        /// <summary>As above, with any rotation (a can on its side, say).</summary>
        public static GameObject Place(Transform parent, string piece, Vector3 position, Quaternion rotation, bool solid = true)
        {
            var source = Model().transform.Find(piece)
                         ?? throw new System.Exception($"Furniture.fbx has no '{piece}'");
            var go = Object.Instantiate(source.gameObject, parent);
            go.name = piece;
            // Keep the piece's own import rotation and scale (the FBX's Z-up to Y-up turn lives
            // there); only its layout spot in the .blend is dropped.
            go.transform.SetPositionAndRotation(position, rotation * source.localRotation);
            go.transform.localScale = source.localScale;
            if (solid) go.AddComponent<BoxCollider>(); // sized to the mesh
            go.isStatic = true;
            return go;
        }
    }
}
