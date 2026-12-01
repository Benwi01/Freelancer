using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>
    /// The crew's GigGrabber van, from the modelled van (Art/Props/GigVan.fbx, made in
    /// SourceArt/GigVan.blend): box body with the rear doors open, rounded cab with grille, lights and
    /// wipers, wheels with rims and flared arches, roof rails and light bar, the orange stripe, and a
    /// ramp down from the cargo floor. Its "_Collider" boxes become the colliders.
    ///
    /// Placed by its rear: the origin is the back edge of the cargo floor at ground level, and the
    /// van faces +Z from there. The cargo bay is 3 m long (z 0..3), 2 m wide inside, floor at y 0.6;
    /// the ramp runs back to z -2.2.
    /// </summary>
    static class VanKit
    {
        public const string ModelPath = SetupUtil.Root + "/Art/Props/GigVan.fbx";

        /// <summary>Where the side panels are (local x, either side) and the cargo bay's middle (local z).</summary>
        public const float SideX = 1.105f, CargoMidZ = 1.5f;

        static GameObject Model()
        {
            if (AssetImporter.GetAtPath(ModelPath) is not ModelImporter importer)
            {
                AssetDatabase.ImportAsset(ModelPath, ImportAssetOptions.ForceSynchronousImport);
                importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            }
            importer.globalScale = 1f;
            importer.bakeAxisConversion = true;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var (name, mat) in new[]
                     {
                         ("M_Van_White", SetupUtil.Mat("VanWhite", Palette.VanWhite)),
                         ("M_Van_Orange", SetupUtil.Mat("GigOrange", Palette.GigOrange)),
                         ("M_Van_Glass", SetupUtil.Mat("VanGlass", Palette.Glass, 0.8f)),
                         ("M_Van_Tyre", SetupUtil.Mat("Tyre", Palette.Tyre)),
                         ("M_Van_Trim", SetupUtil.Mat("Bumper", Palette.Bumper)),
                         ("M_Van_Chrome", SetupUtil.Mat("Chrome", new Color(0.78f, 0.8f, 0.84f), 0.75f)),
                         ("M_Van_Headlight", SetupUtil.Emissive("Headlight", Palette.WarmLight, 2.5f)),
                         ("M_Van_Taillight", SetupUtil.Emissive("Taillight", Palette.Taillight, 1.6f)),
                         ("M_Van_Ramp", SetupUtil.Mat("VanRamp", new Color(0.6f, 0.62f, 0.66f), 0.55f)),
                         ("M_Van_CargoFloor", SetupUtil.Mat("VanCargoFloor", new Color(0.45f, 0.4f, 0.35f))),
                         ("M_Van_Rubber", SetupUtil.Mat("VanRubber", new Color(0.09f, 0.09f, 0.1f), 0.2f)),
                         ("M_Van_Amber", SetupUtil.Emissive("VanAmber", new Color(1f, 0.55f, 0.1f), 1.4f)),
                         ("M_Van_InteriorLight", SetupUtil.Emissive("VanInteriorLight", new Color(1f, 0.96f, 0.86f), 1.5f)),
                     })
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mat);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        }

        /// <summary>
        /// Put a van in the scene with its rear (the back edge of the cargo floor, at ground level)
        /// at <paramref name="rear"/>, facing <paramref name="yaw"/> (0 = toward +Z). Returns the van,
        /// whose local space is the van's own: +Z forward, +X its right side.
        /// </summary>
        public static Transform Place(Transform parent, string name, Vector3 rear, float yaw)
        {
            var van = new GameObject(name).transform;
            van.SetParent(parent, false);

            var model = (GameObject)Object.Instantiate(Model(), van);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            // Point the cab along +Z, whatever way the axes came through the export.
            var cab = model.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name == "Cab");
            if (cab != null)
            {
                Vector3 c = van.InverseTransformPoint(cab.transform.TransformPoint(cab.sharedMesh.bounds.center));
                var forward = new Vector3(c.x, 0f, c.z);
                if (forward.sqrMagnitude > 0.01f)
                    model.transform.localRotation = Quaternion.FromToRotation(forward.normalized, Vector3.forward);
            }

            // "_Collider" parts: invisible, solid.
            foreach (var f in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!f.name.EndsWith("_Collider")) continue;
                var mesh = f.sharedMesh;
                var go = f.gameObject;
                Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(f);
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            foreach (var t in van.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            van.SetPositionAndRotation(rear, Quaternion.Euler(0f, yaw, 0f));
            return van;
        }

        /// <summary>A sign on both sides of the van (local position on the +X side; mirrored to -X).</summary>
        public static void SideLabel(Transform van, string text, float y, float z, float letterHeight, Color color)
        {
            foreach (float s in new[] { 1f, -1f })
            {
                var pos = van.TransformPoint(new Vector3(s * (SideX + 0.015f), y, z));
                var rot = van.rotation * Quaternion.Euler(0f, s > 0 ? -90f : 90f, 0f); // read from outside
                SceneKit.Label(text, van, pos, rot, letterHeight, color);
            }
        }
    }
}
