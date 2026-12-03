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
        /// The shirt (and the suit jacket) are one skinned low-poly mesh each, so the sleeves grow
        /// out of the body with no seam. Their skeleton uses the game's bone names; <see cref="BindSkin"/>
        /// hangs each model bone under the matching ragdoll bone (or NPC pivot).
        /// </summary>
        public const string Shirt = "Body_Shirt", Jacket = "Body_Jacket";
        public static readonly string[] BoneNames = { "hips", "torso", "upperArmL", "upperArmR" };

        /// <summary>Which bone each body piece rides on (player bones; NPCs use the same names for their pivots).</summary>
        public static readonly Dictionary<string, string> BoneOf = new()
        {
            ["Pelvis"] = "hips",
            ["Collar"] = "torso", ["Neck"] = "torso", ["Hem"] = "torso", ["Pocket"] = "torso",
            ["Head"] = "head", ["Nose"] = "head", ["EarL"] = "head", ["EarR"] = "head",
            ["ForearmL"] = "lowerArmL", ["ForearmR"] = "lowerArmR",  // forearm and hand in one piece
            ["ThighL"] = "upperLegL", ["ThighR"] = "upperLegR",
            ["ShinL"] = "lowerLegL", ["TrouserCuffL"] = "lowerLegL", ["ShoeL"] = "lowerLegL", ["SoleL"] = "lowerLegL",
            ["ShinR"] = "lowerLegR", ["TrouserCuffR"] = "lowerLegR", ["ShoeR"] = "lowerLegR", ["SoleR"] = "lowerLegR",
        };

        /// <summary>Pieces painted in the wearer's colour (the shirt).</summary>
        public static bool IsShirt(string piece) =>
            piece == "Collar" || piece == "Hem" || piece == "Pocket";

        public static bool IsSkin(string piece) =>
            piece == "Head" || piece == "Nose" || piece.StartsWith("Ear") || piece == "Neck" ||
            piece.StartsWith("Forearm");

        public static bool IsTrousers(string piece) =>
            piece == "Pelvis" || piece.StartsWith("Thigh") || piece.StartsWith("Shin") || piece.StartsWith("TrouserCuff");

        /// <summary>NPC-only pieces: hair styles (in NpcStyle order) and the suit and dress, with the pivot they ride on.</summary>
        public static readonly string[] HairPieces = { "Hair_Short", "Hair_Bob", "Hair_Ponytail", "Hair_Curly" };

        public static string WardrobeBone(string piece) =>
            piece.StartsWith("Dress_") ? "hips" : piece.StartsWith("Suit_") ? "torso" : null;

        /// <summary>Hidden under a dress (they'd poke through the skirt).</summary>
        public static bool HiddenByDress(string piece) =>
            piece == "Hem";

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
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            foreach (var (name, mat) in new[]
                     {
                         ("M_Char_Shirt", SetupUtil.Mat("PlayerShirt", Color.white)),
                         ("M_Char_Skin", SetupUtil.Mat("Skin", new Color(0.96f, 0.78f, 0.62f))),
                         ("M_Char_Pants", SetupUtil.Mat("Pants", new Color(0.26f, 0.32f, 0.45f))),
                         ("M_Char_Shoe", SetupUtil.Mat("Boots", new Color(0.45f, 0.26f, 0.14f))),
                         ("M_Char_Sole", SetupUtil.Mat("BootSole", new Color(0.2f, 0.13f, 0.09f))),
                         ("M_Char_Ink", SetupUtil.Mat("FaceInk", new Color(0.04f, 0.035f, 0.04f), 0.3f)),
                         ("M_Char_Mouth", SetupUtil.Mat("Mouth", new Color(0.16f, 0.04f, 0.05f))),
                         ("M_Char_Belt", SetupUtil.Mat("Belt", new Color(0.2f, 0.15f, 0.12f))),
                         ("M_Char_Hair", SetupUtil.Mat("Hair", new Color(0.32f, 0.2f, 0.12f), 0.3f)),
                         ("M_Char_Pompom", SetupUtil.Mat("Pompom", new Color(0.97f, 0.96f, 0.92f))),
                         ("M_Char_White", SetupUtil.Mat("CapLogo", new Color(0.98f, 0.98f, 0.97f))),
                         ("M_Char_HardHat", SetupUtil.Mat("HardHat", new Color(0.98f, 0.78f, 0.12f), 0.5f)),
                         ("M_Char_Vest", SetupUtil.Mat("HiVis", new Color(1f, 0.5f, 0.08f))),
                         ("M_Char_Reflective", SetupUtil.Mat("Reflective", new Color(0.86f, 0.9f, 0.93f), 0.85f)),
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
            // Ink outline: a second material on every piece but the face (dots and mouths stay crisp).
            // Setting sharedMaterial later only swaps the first one, so the outline survives recolouring.
            var outline = OutlineMaterial();
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                if (!r.name.StartsWith("Face") && !r.name.StartsWith("Mouth"))
                    r.sharedMaterials = new[] { r.sharedMaterial, outline };
            return pieces;
        }

        const string OutlinePath = SetupUtil.Root + "/Art/Materials/M_CharacterOutline.mat";

        /// <summary>The shared ink-outline material (see CharacterOutline.shader).</summary>
        public static Material OutlineMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(OutlinePath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Freelancer/CharacterOutline")) { name = "M_CharacterOutline" };
                AssetDatabase.CreateAsset(mat, OutlinePath);
            }
            mat.SetColor("_OutlineColor", new Color(0.08f, 0.06f, 0.07f));
            mat.SetFloat("_OutlineWidth", 4.5f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Moves the skinned shirt and jacket out of the spawned model: each model bone is hung (rest
        /// pose kept) under the game bone of the same name, and the renderers under <paramref name="root"/>.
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
                smr.rootBone = modelBones["torso"];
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
