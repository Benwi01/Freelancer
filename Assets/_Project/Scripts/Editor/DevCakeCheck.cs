using System.Text;
using UnityEditor;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>Logs where the cake prefab's colliders sit compared to what you see, part by part.</summary>
    static class DevCakeCheck
    {
        [MenuItem("Freelancer/Setup/Dev/Check Cake Colliders", priority = 111)]
        static void Check()
        {
            foreach (var path in new[] { PrefabBuilder.CakePath, PrefabBuilder.TopTierPath, PrefabBuilder.MidTierPath })
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                var sb = new StringBuilder($"[Freelancer] CAKE CHECK {System.IO.Path.GetFileName(path)}:\n");
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
                    sb.AppendLine($"  visual   {mf.name,-14} {Bounds(mf.transform, mf.sharedMesh.bounds)}");
                foreach (var mc in root.GetComponentsInChildren<MeshCollider>())
                    sb.AppendLine($"  collider {mc.transform.parent.name + "/" + mc.name,-14} {Bounds(mc.transform, mc.sharedMesh.bounds)}");
                Debug.Log(sb.ToString());
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>A local-space box as a world (prefab-root) space min..max.</summary>
        static string Bounds(Transform t, Bounds b)
        {
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var w = t.TransformPoint(c);
                min = Vector3.Min(min, w);
                max = Vector3.Max(max, w);
            }
            return $"min=({min.x:0.00},{min.y:0.00},{min.z:0.00}) max=({max.x:0.00},{max.y:0.00},{max.z:0.00})";
        }
    }
}
