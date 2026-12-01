using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>Builds the networked prefabs (player, props, cake) from primitives.</summary>
    static partial class PrefabBuilder
    {
        public const string PlayerPath = SetupUtil.PrefabsDir + "/Player.prefab";
        public const string BoxPath = SetupUtil.PrefabsDir + "/Prop_Box.prefab";
        public const string BucketPath = SetupUtil.PrefabsDir + "/Prop_PaintBucket.prefab";

        [MenuItem("Freelancer/Setup/Build Prefabs", priority = 21)]
        public static void BuildAllPrefabs()
        {
            SetupUtil.EnsureFolders();
            var list = SetupMenu.GetOrCreatePrefabList();

            Register(BuildPlayer());
            Register(BuildProp(BoxPath, "box", PrimitiveType.Cube, new Vector3(0.6f, 0.5f, 0.6f), 4f,
                SetupUtil.Mat("Cardboard", Palette.Cardboard)));
            Register(BuildProp(BucketPath, "paint bucket", PrimitiveType.Cylinder, new Vector3(0.35f, 0.22f, 0.35f), 3f,
                SetupUtil.Mat("PaintBucket", Palette.PaintBucket)));

            var topDebris = BuildTierDebris(TopTierPath, "cake tier (top)", "Tier_Top", 4f);
            var midDebris = BuildTierDebris(MidTierPath, "cake tier (middle)", "Tier_Middle", 8f);
            Register(topDebris);
            Register(midDebris);
            Register(BuildCake(topDebris, midDebris));
            Register(BuildGigDirector());
            Register(BuildCrewState());
            BuildBarPrefabs();
            BuildCasinoPrefabs();

            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
            Debug.Log("[Freelancer] Prefabs built.");
        }

        // ---------- Cake ----------

        public const string CakePath = SetupUtil.PrefabsDir + "/WeddingCake.prefab";
        public const string TopTierPath = SetupUtil.PrefabsDir + "/CakeTier_Top.prefab";
        public const string MidTierPath = SetupUtil.PrefabsDir + "/CakeTier_Middle.prefab";
        public const string GigDirectorPath = SetupUtil.PrefabsDir + "/GigDirector.prefab";
        public const string CrewStatePath = SetupUtil.PrefabsDir + "/CrewState.prefab";

        // Built from the model: see PrefabBuilder.Cake.cs.

        static void AddCylinderCollider(GameObject go, float r, float h)
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);

            // Cylinder primitive is 2 units tall and 1 wide; use a scaled child to fit.
            var col = new GameObject("Collider");
            col.transform.SetParent(go.transform, false);
            col.transform.localScale = new Vector3(r * 2f, h / 2f, r * 2f);
            var mc = col.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.convex = true;
        }

        static void SetObjects(SerializedProperty array, params Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        // ---------- Gig ----------

        static GameObject BuildGigDirector()
        {
            var root = new GameObject("GigDirector");
            root.AddComponent<NetworkObject>();
            root.AddComponent<CakeObjective>();
            root.AddComponent<GigDirector>();
            return Save(root, GigDirectorPath);
        }

        static GameObject BuildCrewState()
        {
            var root = new GameObject("CrewState");
            root.AddComponent<NetworkObject>();
            root.AddComponent<CrewState>();
            return Save(root, CrewStatePath);
        }

        static void Register(GameObject prefab) => SetupMenu.RegisterNetworkPrefab(prefab);

        // ---------- Player ----------

        static GameObject BuildPlayer()
        {
            var root = new GameObject("Player");
            root.AddComponent<NetworkObject>();

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.04f;

            // Kinematic body so the server copy shoves physics props around properly.
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var nt = root.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            nt.SyncRotAngleX = false;
            nt.SyncRotAngleZ = false;
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
            nt.Interpolate = true;

            var rig = BuildPlayerBody(root.transform);

            var cameraPivot = SetupUtil.Empty("CameraPivot", root.transform, new Vector3(0, PlayerMotor.EyeHeight, 0)).transform;
            var camGo = new GameObject("PlayerCamera", typeof(Camera), typeof(AudioListener));
            camGo.transform.SetParent(cameraPivot, false);
            camGo.transform.localPosition = new Vector3(0, 0, 0.1f);
            var cam = camGo.GetComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 75f;
            cam.enabled = false;
            LookSetup.ConfigureCamera(cam);
            camGo.GetComponent<AudioListener>().enabled = false;

            var motor = root.AddComponent<PlayerMotor>();
            var knock = root.AddComponent<PlayerKnockdown>();
            root.AddComponent<PlayerGrabber>();
            root.AddComponent<PlayerInteractor>();
            var bodyAnim = root.AddComponent<PlayerBody>();
            var ragdoll = root.AddComponent<PlayerRagdoll>();

            var so = new SerializedObject(motor);
            so.FindProperty("cameraPivot").objectReferenceValue = cameraPivot;
            so.FindProperty("playerCamera").objectReferenceValue = cam;
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(root.AddComponent<PlayerAppearance>());
            SetObjects(so.FindProperty("hats"), rig.Hats.ToArray());
            SetObjects(so.FindProperty("eyes"), rig.EyeSets.ToArray());
            SetObjects(so.FindProperty("mouths"), rig.Mouths.ToArray());
            SetObjects(so.FindProperty("outfits"), rig.Outfits.ToArray());
            SetObjects(so.FindProperty("tintRenderers"), rig.Tinted.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            // Show the default look in the prefab itself.
            root.GetComponent<PlayerAppearance>().Apply(PlayerLook.Default);

            so = new SerializedObject(knock);
            so.FindProperty("cameraPivot").objectReferenceValue = cameraPivot;
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(bodyAnim);
            foreach (var (field, bone) in rig.Bones)
                so.FindProperty(field).objectReferenceValue = bone;
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(root.AddComponent<PlayerEyes>());
            SetObjects(so.FindProperty("pupilPivots"), rig.Pupils.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();

            so = new SerializedObject(ragdoll);
            so.FindProperty("bodyRoot").objectReferenceValue = rig.Root;
            SetObjects(so.FindProperty("parts"), rig.Parts.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();

            return Save(root, PlayerPath);
        }

        class PlayerRig
        {
            public Transform Root;
            public readonly List<(string field, Transform bone)> Bones = new();
            public readonly List<Rigidbody> Parts = new();
            public readonly List<Renderer> Tinted = new();
            public readonly List<Transform> Pupils = new();
            public readonly List<GameObject> Hats = new();
            public readonly List<GameObject> EyeSets = new();
            public readonly List<GameObject> Mouths = new();
            public readonly List<GameObject> Outfits = new();
        }

        /// <summary>
        /// Jointed body. Each bone is a ragdoll part (kinematic until knocked down); its visuals are
        /// the modelled pieces from Character.fbx (see CharacterKit) dropped onto it. Feet at 0, eyes
        /// at 1.6, top of the head about 1.8.
        /// </summary>
        static PlayerRig BuildPlayerBody(Transform parent)
        {
            var rig = new PlayerRig { Root = SetupUtil.Empty("Body", parent, Vector3.zero).transform };

            Transform Bone(string name, string field, Transform boneParent, Vector3 localPos)
            {
                var t = SetupUtil.Empty(name, boneParent, localPos).transform;
                rig.Bones.Add((field, t));
                return t;
            }

            Rigidbody Last() => rig.Parts[rig.Parts.Count - 1];

            // Core
            var hips = Bone("Hips", "hips", rig.Root, new Vector3(0, 0.82f, 0));
            Part(rig, hips, 7f, null, Box(hips, new Vector3(0, -0.02f, 0), new Vector3(0.4f, 0.24f, 0.28f)),
                Vector3.up, 0, 0, 0);
            var hipsPart = Last();

            var torso = Bone("Torso", "torso", hips, new Vector3(0, 0.06f, 0));
            Part(rig, torso, 9f, hipsPart, Capsule(torso, new Vector3(0, 0.25f, 0), 0.22f, 0.58f),
                Vector3.up, -15, 15, 25);
            var torsoPart = Last();

            var head = Bone("Head", "head", torso, new Vector3(0, 0.5f, 0));
            Part(rig, head, 3.5f, torsoPart, Sphere(head, new Vector3(0, 0.2f, 0), 0.23f),
                Vector3.up, -30, 30, 35);

            // Arms (left first, then right; PlayerRagdoll expects parent-first order)
            foreach (var side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "L" : "R";
                var upper = Bone("UpperArm" + s, "upperArm" + s, torso, new Vector3(0.34f * side, 0.44f, 0));
                Part(rig, upper, 1.6f, torsoPart, Capsule(upper, new Vector3(0, -0.15f, 0), 0.07f, 0.34f),
                    Vector3.up, -40, 40, 75);

                var lower = Bone("LowerArm" + s, "lowerArm" + s, upper, new Vector3(0, -0.29f, 0));
                Part(rig, lower, 1.1f, Last(), Capsule(lower, new Vector3(0, -0.17f, 0), 0.07f, 0.4f),
                    Vector3.right, -70, 70, 8);
            }

            // Legs
            foreach (var side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "L" : "R";
                var upper = Bone("UpperLeg" + s, "upperLeg" + s, hips, new Vector3(0.12f * side, -0.05f, 0));
                Part(rig, upper, 3f, hipsPart, Capsule(upper, new Vector3(0, -0.18f, 0), 0.085f, 0.4f),
                    Vector3.up, -20, 20, 50);

                var lower = Bone("LowerLeg" + s, "lowerLeg" + s, upper, new Vector3(0, -0.37f, 0));
                Part(rig, lower, 2.5f, Last(), Capsule(lower, new Vector3(0, -0.2f, 0), 0.08f, 0.44f),
                    Vector3.right, -70, 70, 8);
            }

            // Visuals: the modelled body, each piece onto its bone (the rig is still in rest pose here).
            var pieces = CharacterKit.Spawn(rig.Root, out var model);
            var bones = new Dictionary<string, Transform>();
            foreach (var (field, bone) in rig.Bones) bones[field] = bone;
            foreach (var (piece, boneName) in CharacterKit.BoneOf)
            {
                if (!pieces.TryGetValue(piece, out var t)) continue;
                var r = CharacterKit.Move(t, bones[boneName]);
                if (CharacterKit.IsShirt(piece)) rig.Tinted.Add(r);
            }

            BuildCosmetics(rig, head, torso, pieces);
            CharacterKit.Discard(model);
            return rig;
        }

        /// <summary>
        /// Every cosmetic option as a variant object (PlayerAppearance switches one on per slot).
        /// The order must match the option names in PlayerLook. Hats and the vest are modelled (from
        /// <paramref name="pieces"/>); the googly eyes and mouths are built here.
        /// </summary>
        static void BuildCosmetics(PlayerRig rig, Transform head, Transform torso, Dictionary<string, Transform> pieces)
        {
            var eyeWhite = SetupUtil.Mat("EyeWhite", new Color(0.97f, 0.97f, 0.95f), 0.55f);
            var pupil = SetupUtil.Mat("Eyes", new Color(0.08f, 0.08f, 0.1f), 0.6f);
            var lid = SetupUtil.Mat("Eyelid", new Color(0.9f, 0.7f, 0.56f));
            var mouth = SetupUtil.Mat("Mouth", new Color(0.3f, 0.08f, 0.1f));
            var brow = SetupUtil.Mat("Hair", new Color(0.32f, 0.2f, 0.12f), 0.3f);
            Mesh sphere = LowPolyMeshes.Sphere, dome = LowPolyMeshes.Hemisphere, capsule = LowPolyMeshes.Capsule;

            Transform Group(string name, Transform parent) => SetupUtil.Empty(name, parent, Vector3.zero).transform;

            void Vis(Mesh mesh, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null) =>
                LowPolyMeshes.Visual(mesh, name, parent, pos, scale, mat, Quaternion.Euler(euler ?? Vector3.zero));

            // A modelled variant: every piece starting with prefix, grouped under the bone.
            GameObject Modelled(string group, string prefix, Transform bone, params string[] tinted)
            {
                var g = Group(group, bone);
                foreach (var kv in pieces)
                {
                    if (!kv.Key.StartsWith(prefix)) continue;
                    var r = CharacterKit.Move(kv.Value, g);
                    foreach (var t in tinted)
                        if (kv.Key.StartsWith(t)) { rig.Tinted.Add(r); break; }
                }
                return g.gameObject;
            }

            // ----- Hats: Beanie, GigGrabber cap, Hard hat, No hat -----
            // Each hat keeps the hair that shows below it (back and sides); no hat shows the full
            // short hair with its fringe. So hair never pokes through a hat.
            GameObject WithHair(GameObject hat)
            {
                var hair = Object.Instantiate(pieces["Hair_UnderHat"].gameObject, hat.transform, true);
                hair.name = "Hair";
                return hat;
            }
            rig.Hats.Add(WithHair(Modelled("Hat_Beanie", "Beanie_", head, "Beanie_Dome", "Beanie_Cuff", "Beanie_Rib")));
            rig.Hats.Add(WithHair(Modelled("Hat_Cap", "Cap_", head, "Cap_Crown", "Cap_Brim")));
            rig.Hats.Add(WithHair(Modelled("Hat_HardHat", "HardHat_", head)));
            var noHat = Group("Hat_None", head);
            CharacterKit.Move(pieces["Hair_Short"], noHat);
            rig.Hats.Add(noHat.gameObject);

            // ----- Eyes: Derpy, Googly, Grumpy, Tired -----
            // (name, centre L, size L, centre R, size R, lid: forward tilt, outer-corner droop; 0 size = no lids)
            // Eyebrows per style (left/right: lift above the eye, tilt; positive tilt raises the outer end).
            var brows = new System.Collections.Generic.Dictionary<string, (float liftL, float tiltL, float liftR, float tiltR)>
            {
                ["Derpy"] = (0.015f, 12f, -0.01f, -6f),    // one up, one down
                ["Googly"] = (0.04f, 4f, 0.04f, 4f),       // surprised
                ["Grumpy"] = (0.0f, 22f, 0.0f, 22f),       // inner ends down: cross
                ["Tired"] = (-0.01f, -14f, -0.01f, -14f),  // outer ends drooping
            };
            var eyeSets = new[]
            {
                ("Derpy", new Vector3(-0.1f, 0.175f, 0.162f), 0.2f, new Vector3(0.088f, 0.15f, 0.172f), 0.155f, float.NaN, 0f),
                ("Googly", new Vector3(-0.098f, 0.17f, 0.165f), 0.19f, new Vector3(0.098f, 0.17f, 0.165f), 0.19f, float.NaN, 0f),
                ("Grumpy", new Vector3(-0.095f, 0.165f, 0.165f), 0.18f, new Vector3(0.095f, 0.165f, 0.165f), 0.18f, 12f, -20f),
                ("Tired", new Vector3(-0.1f, 0.17f, 0.162f), 0.2f, new Vector3(0.088f, 0.158f, 0.17f), 0.165f, 6f, 14f),
            };
            foreach (var (name, centerL, sizeL, centerR, sizeR, lidForward, lidDroop) in eyeSets)
            {
                var set = Group("Eyes_" + name, head);
                foreach (var (s, center, size, side) in new[] { ("L", centerL, sizeL, -1f), ("R", centerR, sizeR, 1f) })
                {
                    Vis(sphere, "Eyeball" + s, set, center, Vector3.one * size, eyeWhite);
                    var (lift, tilt) = s == "L" ? (brows[name].liftL, brows[name].tiltL) : (brows[name].liftR, brows[name].tiltR);
                    Vis(capsule, "Brow" + s, set, center + new Vector3(0f, size * 0.62f + lift, 0.035f), new Vector3(0.022f, 0.05f, 0.022f), brow,
                        euler: new Vector3(0f, 0f, 90f + side * tilt));
                    var pivot = SetupUtil.Empty("PupilPivot" + s, set, center).transform;
                    rig.Pupils.Add(pivot);
                    Vis(sphere, "Pupil", pivot, new Vector3(0, 0, size * 0.465f), new Vector3(0.058f, 0.058f, 0.03f), pupil);
                    if (!float.IsNaN(lidForward))
                    {
                        // A dome over the top of the eyeball. Positive droop lowers the outer corner
                        // (tired); negative lowers the inner corner (grumpy).
                        Vis(dome, "Eyelid" + s, set, center + Vector3.up * size * 0.12f, Vector3.one * size * 1.06f, lid,
                            euler: new Vector3(lidForward, 0f, -side * lidDroop));
                    }
                }
                rig.EyeSets.Add(set.gameObject);
            }

            // ----- Mouths: Grin, Ooh, None -----  (under the nose, tilted to follow the face)
            var grin = Group("Mouth_Grin", head);
            Vis(capsule, "Grin", grin, new Vector3(0.015f, 0.045f, 0.172f), new Vector3(0.026f, 0.05f, 0.03f), mouth,
                euler: new Vector3(40f, 0f, 98f));
            rig.Mouths.Add(grin.gameObject);

            var ooh = Group("Mouth_Ooh", head);
            Vis(sphere, "Ooh", ooh, new Vector3(0.02f, 0.04f, 0.175f), new Vector3(0.05f, 0.064f, 0.03f), mouth,
                euler: new Vector3(40f, 0f, 0f));
            rig.Mouths.Add(ooh.gameObject);

            rig.Mouths.Add(null); // none

            // ----- Outfits: Sweater (the plain shirt), Hi-vis vest -----
            rig.Outfits.Add(null);
            rig.Outfits.Add(Modelled("Outfit_Vest", "Vest_", torso));
        }

        /// <summary>Make a bone a ragdoll part: kinematic rigidbody, disabled collider, joint to its parent part.</summary>
        static void Part(PlayerRig rig, Transform bone, float mass, Rigidbody parentPart, Collider col,
            Vector3 twistAxis, float lowTwist, float highTwist, float swing)
        {
            var rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.isKinematic = true;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.8f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            col.enabled = false;

            if (parentPart != null)
            {
                var joint = bone.gameObject.AddComponent<CharacterJoint>();
                joint.connectedBody = parentPart;
                joint.axis = twistAxis;
                joint.swingAxis = twistAxis == Vector3.up ? Vector3.right : Vector3.up;
                joint.lowTwistLimit = new SoftJointLimit { limit = lowTwist };
                joint.highTwistLimit = new SoftJointLimit { limit = highTwist };
                joint.swing1Limit = new SoftJointLimit { limit = swing };
                joint.swing2Limit = new SoftJointLimit { limit = swing };
                joint.enableProjection = true;
            }
            rig.Parts.Add(rb);
        }

        static Collider Box(Transform t, Vector3 center, Vector3 size)
        {
            var c = t.gameObject.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
            return c;
        }

        static Collider Capsule(Transform t, Vector3 center, float radius, float height)
        {
            var c = t.gameObject.AddComponent<CapsuleCollider>();
            c.center = center;
            c.radius = radius;
            c.height = height;
            c.direction = 1;
            return c;
        }

        static Collider Sphere(Transform t, Vector3 center, float radius)
        {
            var c = t.gameObject.AddComponent<SphereCollider>();
            c.center = center;
            c.radius = radius;
            return c;
        }

        // ---------- Props ----------

        public static GameObject BuildProp(string path, string displayName, PrimitiveType shape, Vector3 scale,
            float mass, Material mat)
        {
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            var visual = GameObject.CreatePrimitive(shape);
            visual.name = "Mesh";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = scale;
            visual.GetComponent<Renderer>().sharedMaterial = mat;
            // Cylinders come with a capsule collider; swap for a mesh-ish box that matches.
            if (shape == PrimitiveType.Cylinder)
            {
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                var box = root.AddComponent<BoxCollider>();
                box.size = new Vector3(scale.x, scale.y * 2f, scale.z);
            }

            MakeNetworkedPhysics(root, mass, displayName);
            return Save(root, path);
        }

        /// <summary>Adds the standard server-owned physics + grab components.</summary>
        public static void MakeNetworkedPhysics(GameObject root, float mass, string displayName)
        {
            root.AddComponent<NetworkObject>();
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.angularDamping = 0.3f;

            var nt = root.AddComponent<NetworkTransform>();
            nt.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
            nt.Interpolate = true;
            root.AddComponent<NetworkRigidbody>();

            var grab = root.AddComponent<GrabbableObject>();
            var so = new SerializedObject(grab);
            so.FindProperty("displayName").stringValue = displayName;
            so.ApplyModifiedPropertiesWithoutUndo();

            var beams = root.AddComponent<GrabBeams>();
            so = new SerializedObject(beams);
            so.FindProperty("lineMaterial").objectReferenceValue = BeamMaterial();
            so.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<ImpactKnockdown>();
        }

        static Material BeamMaterial()
        {
            string path = SetupUtil.MaterialsDir + "/M_GrabBeam.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        public static GameObject Save(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            // NetworkObject computes its GlobalObjectIdHash in OnValidate. When saved from a temporary
            // scene object it keeps the scene-object hash (and prefabs can collide), so re-validate
            // the saved asset to get the asset-based hash.
            var netObj = prefab.GetComponent<NetworkObject>();
            if (netObj != null)
            {
                typeof(NetworkObject).GetMethod("OnValidate",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic |
                        System.Reflection.BindingFlags.Public)
                    ?.Invoke(netObj, null);
                EditorUtility.SetDirty(prefab);
                AssetDatabase.SaveAssetIfDirty(prefab);
            }
            return prefab;
        }
    }
}
