using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>
    /// Bakes a smoothed normal into the tangents of every mesh in Character.fbx, for the ink
    /// outline shader: the meshes are flat shaded, so their real normals split at every edge and
    /// would tear the outline apart. Tangents are skinned with the mesh, so the outline follows
    /// the sleeves. Nothing else on the characters uses tangents (no normal maps).
    /// </summary>
    public class CharacterOutlineNormals : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        void OnPostprocessModel(GameObject root)
        {
            if (assetPath.Replace('\\', '/') != CharacterKit.ModelPath) return;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) Bake(f.sharedMesh);
            foreach (var s in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Bake(s.sharedMesh);
        }

        static void Bake(Mesh mesh)
        {
            if (mesh == null) return;
            var verts = mesh.vertices;
            var normals = mesh.normals;
            if (normals.Length != verts.Length) return;

            // Sum the normals of all the split copies of each corner (same position).
            var sum = new Dictionary<Vector3Int, Vector3>();
            var keys = new Vector3Int[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                var v = verts[i] * 10000f;
                keys[i] = new Vector3Int(Mathf.RoundToInt(v.x), Mathf.RoundToInt(v.y), Mathf.RoundToInt(v.z));
                sum.TryGetValue(keys[i], out var n);
                sum[keys[i]] = n + normals[i];
            }

            var tangents = new Vector4[verts.Length];
            for (int i = 0; i < verts.Length; i++)
            {
                var n = sum[keys[i]];
                n = n.sqrMagnitude > 1e-8f ? n.normalized : normals[i];
                tangents[i] = new Vector4(n.x, n.y, n.z, 1f);
            }
            mesh.tangents = tangents;
        }
    }
}
