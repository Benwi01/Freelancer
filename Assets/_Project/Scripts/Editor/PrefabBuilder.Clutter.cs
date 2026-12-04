using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>
    /// Throwable clutter for the flat, from the modelled pieces in <see cref="FurnitureKit"/>:
    /// an empty pizza box, a traffic cone someone brought home, and a football.
    /// </summary>
    static partial class PrefabBuilder
    {
        public const string PizzaBoxPath = SetupUtil.PrefabsDir + "/Prop_PizzaBox.prefab";
        public const string TrafficConePath = SetupUtil.PrefabsDir + "/Prop_TrafficCone.prefab";
        public const string FootballPath = SetupUtil.PrefabsDir + "/Prop_Football.prefab";

        static void BuildClutterPrefabs()
        {
            Register(BuildModelProp(PizzaBoxPath, "PizzaBox", "pizza box", 0.6f));
            Register(BuildModelProp(TrafficConePath, "TrafficCone", "traffic cone", 2f));
            Register(BuildFootball());
        }

        /// <summary>A modelled piece with a box collider round it, as a grabbable physics prop.</summary>
        static GameObject BuildModelProp(string path, string piece, string displayName, float mass)
        {
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            var visual = Visual(root, piece);
            var bounds = visual.GetComponent<Renderer>().bounds; // root sits at the origin, unrotated
            var box = root.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            MakeNetworkedPhysics(root, mass, displayName);
            return Save(root, path);
        }

        static GameObject BuildFootball()
        {
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(FootballPath));
            Visual(root, "Football");
            var sphere = root.AddComponent<SphereCollider>();
            sphere.radius = 0.11f;
            sphere.sharedMaterial = PhysicsMat("Football", 0.75f, 0.5f);
            MakeNetworkedPhysics(root, 0.45f, "football");
            var rb = root.GetComponent<Rigidbody>();
            rb.angularDamping = 0.6f; // rolls, but comes to rest eventually
            return Save(root, FootballPath);
        }

        static GameObject Visual(GameObject root, string piece)
        {
            var visual = FurnitureKit.Place(root.transform, piece, Vector3.zero, 0f, solid: false);
            visual.isStatic = false; // it moves with the rigidbody
            return visual;
        }
    }
}
