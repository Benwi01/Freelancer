using System.Linq;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>
    /// The wedding cake, built from the modelled cake (Art/Props/WeddingCake.fbx, made in
    /// SourceArt/WeddingCake.blend): a gold board and three frosted tiers, each with a simple
    /// "_Collider" mesh next to it. The top and middle tiers can break off as loose debris.
    /// </summary>
    static partial class PrefabBuilder
    {
        public const string CakeModelPath = SetupUtil.Root + "/Art/Props/WeddingCake.fbx";

        /// <summary>The model is a real-size 0.6 m cake; the gig (two-person carry, the stairs, the van) wants it bigger.</summary>
        const float CakeModelScale = 1.8f;

        static readonly string[] k_TierNames = { "Tier_Bottom", "Tier_Middle", "Tier_Top" };

        /// <summary>Import settings for the model, with its Blender materials swapped for ours. Returns the model.</summary>
        static GameObject CakeModel()
        {
            if (AssetImporter.GetAtPath(CakeModelPath) is not ModelImporter importer)
            {
                AssetDatabase.ImportAsset(CakeModelPath, ImportAssetOptions.ForceSynchronousImport);
                importer = (ModelImporter)AssetImporter.GetAtPath(CakeModelPath);
            }
            importer.globalScale = CakeModelScale;
            importer.isReadable = true; // convex mesh colliders
            importer.bakeAxisConversion = true; // Blender is Z-up: bake it into the meshes, or the child "_Collider" parts land upside down under the cake
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var (name, mat) in new[]
                     {
                         ("M_Cake_Frosting", SetupUtil.Mat("CakeFrosting", new Color(0.97f, 0.93f, 0.86f), 0.5f)),
                         ("M_Cake_Trim", SetupUtil.Mat("CakeTrim", new Color(0.95f, 0.55f, 0.65f), 0.5f)),
                         ("M_Cake_Leaf", SetupUtil.Mat("CakeLeaf", new Color(0.35f, 0.65f, 0.35f), 0.4f)),
                         ("M_Cake_Board", SetupUtil.Mat("CakeBoardGold", new Color(0.85f, 0.72f, 0.35f), 0.7f)),
                     })
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mat);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(CakeModelPath);
        }

        static Transform Part(GameObject model, string name) =>
            model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)
            ?? throw new System.Exception($"WeddingCake.fbx has no '{name}'");

        /// <summary>
        /// Turn a model part's "_Collider" twin into a convex collider on <paramref name="holder"/>'s side,
        /// without a renderer.
        /// </summary>
        static void UseAsCollider(Transform collider, Transform holder)
        {
            collider.SetParent(holder, true);
            // With the axis conversion baked in, each "_Collider" mesh is Y-up and measured from its
            // part's base, but its imported transform still carries Blender's rotation and offset
            // (which put it upside down under the cake). Seat it on its holder instead.
            collider.localPosition = Vector3.zero;
            collider.localRotation = Quaternion.identity;
            collider.localScale = Vector3.one;
            var mesh = collider.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(collider.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(collider.GetComponent<MeshFilter>());
            var mc = collider.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = true;
            collider.gameObject.name = "Collider";
        }

        /// <summary>
        /// Wraps a tier: a holder at the tier's base (keeps the collider), with a "Visual" child holding
        /// the mesh, so the wobble can shake the icing without moving the collider.
        /// </summary>
        static (GameObject holder, Transform visual) WrapTier(GameObject model, string tierName, Transform parent, string holderName)
        {
            var mesh = Part(model, tierName);
            var collider = Part(model, tierName + "_Collider");
            var holder = new GameObject(holderName);
            holder.transform.SetParent(parent, false);
            holder.transform.position = mesh.position;
            var visual = SetupUtil.Empty("Visual", holder.transform, Vector3.zero).transform;
            mesh.SetParent(visual, true);
            UseAsCollider(collider, holder.transform);
            return (holder, visual);
        }

        static GameObject BuildCake(GameObject topDebris, GameObject midDebris)
        {
            var root = new GameObject("WeddingCake");
            var model = (GameObject)Object.Instantiate(CakeModel());

            // Board: the gold base everything sits on.
            var board = new GameObject("Board");
            board.transform.SetParent(root.transform, false);
            var boardCollider = Part(model, "Cake_Board_Collider"); // find it before its parent moves
            Part(model, "Cake_Board").SetParent(board.transform, true);
            UseAsCollider(boardCollider, board.transform);

            var tiers = new GameObject[k_TierNames.Length];
            var visuals = new Transform[k_TierNames.Length];
            for (int i = 0; i < k_TierNames.Length; i++)
                (tiers[i], visuals[i]) = WrapTier(model, k_TierNames[i], root.transform, "Tier" + (i + 1));
            Object.DestroyImmediate(model);

            MakeNetworkedPhysics(root, 45f, "wedding cake");
            var rb = root.GetComponent<Rigidbody>();
            rb.angularDamping = 0.8f;

            // Heavy: one player can drag it, two can carry it.
            var grab = new SerializedObject(root.GetComponent<GrabbableObject>());
            grab.FindProperty("maxForcePerHolder").floatValue = 380f;
            grab.FindProperty("maxThrowImpulse").floatValue = 60f;
            grab.ApplyModifiedPropertiesWithoutUndo();

            var knock = new SerializedObject(root.GetComponent<ImpactKnockdown>());
            knock.FindProperty("minSpeed").floatValue = 4.5f;
            knock.ApplyModifiedPropertiesWithoutUndo();

            var cond = root.AddComponent<CakeCondition>();
            var so = new SerializedObject(cond);
            SetObjects(so.FindProperty("detachableTiers"), tiers[2], tiers[1]);
            SetObjects(so.FindProperty("tierDebrisPrefabs"),
                topDebris.GetComponent<NetworkObject>(), midDebris.GetComponent<NetworkObject>());
            so.ApplyModifiedPropertiesWithoutUndo();

            var wobble = root.AddComponent<CakeWobble>();
            so = new SerializedObject(wobble);
            SetObjects(so.FindProperty("tierVisuals"), visuals[0], visuals[1], visuals[2]);
            so.ApplyModifiedPropertiesWithoutUndo();

            return Save(root, CakePath);
        }

        /// <summary>A tier that has fallen off: its own physics object, pivot at the tier's base (where it was on the cake).</summary>
        static GameObject BuildTierDebris(string path, string displayName, string tierName, float mass)
        {
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            var model = (GameObject)Object.Instantiate(CakeModel());
            var mesh = Part(model, tierName);
            var collider = Part(model, tierName + "_Collider");
            root.transform.position = mesh.position;
            mesh.SetParent(root.transform, true);
            UseAsCollider(collider, root.transform);
            Object.DestroyImmediate(model);
            root.transform.position = Vector3.zero;

            MakeNetworkedPhysics(root, mass, displayName);
            return Save(root, path);
        }
    }
}
