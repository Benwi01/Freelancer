using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>
    /// The modelled character (Art/Props/Character.fbx, made in SourceArt/Character.blend): body
    /// pieces for every ragdoll bone plus the hats and the hi-vis vest. It's modelled standing in
    /// the player rig's rest pose (feet at 0, facing +Z), so a piece dropped onto its bone with its
    /// world position kept is exactly where it belongs.
    /// </summary>
    static class CharacterKit
    {
        public const string ModelPath = SetupUtil.Root + "/Art/Props/Character.fbx";

        /// <summary>
        /// The body itself is one smooth skinned mesh, split by colour into these renderers. Its
        /// skeleton uses the game's bone names, so <see cref="BindSkin"/> can hang each model bone
        /// under the matching ragdoll bone (or NPC pivot) and the skin follows it.
        /// </summary>
        public const string Shirt = "Body_Shirt", Skin = "Body_Skin", Pants = "Body_Pants";

        /// <summary>Small rigid extras that ride on a bone (player bones; NPCs use the same names for their pivots).</summary>
        public static readonly Dictionary<string, string> BoneOf = new()
        {
            ["Buckle"] = "hips", ["LacesL"] = "lowerLegL", ["LacesR"] = "lowerLegR",
        };

        public static readonly string[] BoneNames =
        {
            "hips", "torso", "head", "upperArmL", "lowerArmL", "upperArmR", "lowerArmR",
            "upperLegL", "lowerLegL", "upperLegR", "lowerLegR",
        };

        /// <summary>NPC-only pieces: hair styles (in NpcStyle order) and the suit and dress, with the pivot they ride on.</summary>
        public static readonly string[] HairPieces = { "Hair_Short", "Hair_Bob", "Hair_Ponytail", "Hair_Curly" };

        public static string WardrobeBone(string piece) =>
            piece == "Suit_SleeveL" ? "upperArmL" : piece == "Suit_SleeveR" ? "upperArmR" :
            piece.StartsWith("Dress_") ? "hips" : piece.StartsWith("Suit_") ? "torso" : null;

        /// <summary>Only worn with the casual outfit (it would poke through a jacket or skirt).</summary>
        public static bool CasualOnly(string piece) =>
            piece == "Buckle";

        static GameObject s_Model;

        /// <summary>The imported model, set up once per editor session (axis baked in, our materials).</summary>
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
            importer.animationType = ModelImporterAnimationType.Generic; // keeps the skin and its bones
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.optimizeGameObjects = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var (name, mat) in new[]
                     {
                         ("M_Char_Shirt", SetupUtil.Mat("PlayerShirt", Color.white)),
                         ("M_Char_Skin", SetupUtil.Mat("Skin", new Color(0.96f, 0.78f, 0.62f))),
                         ("M_Char_Pants", SetupUtil.Mat("Pants", new Color(0.26f, 0.32f, 0.45f))),
                         ("M_Char_Shoe", SetupUtil.Mat("Shoes", new Color(0.18f, 0.14f, 0.13f))),
                         ("M_Char_Sole", SetupUtil.Mat("ShoeSole", new Color(0.95f, 0.94f, 0.9f))),
                         ("M_Char_Belt", SetupUtil.Mat("Belt", new Color(0.2f, 0.15f, 0.12f))),
                         ("M_Char_Buckle", SetupUtil.Mat("Brass", Palette.Brass, 0.6f)),
                         ("M_Char_Hair", SetupUtil.Mat("Hair", new Color(0.32f, 0.2f, 0.12f), 0.3f)),
                         ("M_Char_Pompom", SetupUtil.Mat("Pompom", new Color(0.97f, 0.96f, 0.92f))),
                         ("M_Char_White", SetupUtil.Mat("CapLogo", new Color(0.98f, 0.98f, 0.97f))),
                         ("M_Char_HardHat", SetupUtil.Mat("HardHat", new Color(0.98f, 0.78f, 0.12f), 0.5f)),
                         ("M_Char_Vest", SetupUtil.Mat("HiVis", new Color(1f, 0.5f, 0.08f))),
                         ("M_Char_Reflective", SetupUtil.Mat("Reflective", new Color(0.86f, 0.9f, 0.93f), 0.85f)),
                         ("M_Char_Seam", SetupUtil.Mat("JeansSeam", new Color(0.18f, 0.22f, 0.32f))),
                         ("M_Char_ShirtWhite", SetupUtil.Mat("ShirtWhite", new Color(0.96f, 0.96f, 0.94f))),
                         ("M_Char_Tie", SetupUtil.Mat("Tie", new Color(0.75f, 0.15f, 0.2f), 0.4f)),
                     })
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), mat);
            importer.SaveAndReimport();
            s_Model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            return s_Model;
        }

        /// <summary>
        /// A fresh copy of every piece, standing in rest pose at <paramref name="root"/> (feet at its
        /// origin, facing its +Z). Move the pieces onto their bones with <see cref="Move"/>, then call
        /// <see cref="Discard"/> to drop whatever wasn't used.
        /// </summary>
        public static Dictionary<string, Transform> Spawn(Transform root, out GameObject model)
        {
            model = (GameObject)Object.Instantiate(Model(), root);
            model.name = "CharacterModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var pieces = new Dictionary<string, Transform>();
            foreach (var f in model.GetComponentsInChildren<MeshFilter>(true))
                pieces[f.name] = f.transform;
            return pieces;
        }

        /// <summary>
        /// Moves the skinned body out of the spawned model onto the given bones: each model bone is
        /// hung (rest pose kept) under the game bone of the same name, and the renderers under
        /// <paramref name="root"/>. Returns the body renderers by name (Body_Shirt, Body_Skin, ...).
        /// </summary>
        public static Dictionary<string, SkinnedMeshRenderer> BindSkin(GameObject model, Transform root,
            IReadOnlyDictionary<string, Transform> gameBones)
        {
            var modelBones = new Dictionary<string, Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                if (System.Array.IndexOf(BoneNames, t.name) >= 0 && t.GetComponent<Renderer>() == null)
                    modelBones[t.name] = t;
            foreach (var (name, bone) in modelBones)
                bone.SetParent(gameBones[name], true);

            var skins = new Dictionary<string, SkinnedMeshRenderer>();
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.transform.SetParent(root, true);
                smr.rootBone = modelBones["hips"];
                smr.updateWhenOffscreen = false;
                smr.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f); // room for a sprawled ragdoll
                skins[smr.name] = smr;
            }
            return skins;
        }

        /// <summary>Re-parent a piece, keeping where it is (the rig must be in rest pose).</summary>
        public static Renderer Move(Transform piece, Transform bone)
        {
            piece.SetParent(bone, true);
            return piece.GetComponent<Renderer>();
        }

        public static void Discard(GameObject model) => Object.DestroyImmediate(model);
    }
}
