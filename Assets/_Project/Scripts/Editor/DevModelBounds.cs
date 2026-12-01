using System.Text;
using UnityEditor;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>Logs where each mesh of the imported props lands (model space), to check axes and pivots.</summary>
    static class DevModelBounds
    {
        [MenuItem("Freelancer/Setup/Dev/Log Model Bounds", priority = 113)]
        static void Log()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { SetupUtil.Root + "/Art/Props" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var sb = new StringBuilder($"[Freelancer] MODEL {System.IO.Path.GetFileName(path)}:\n");
                foreach (var f in model.GetComponentsInChildren<MeshFilter>(true))
                {
                    var b = f.sharedMesh.bounds;
                    Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
                    for (int i = 0; i < 8; i++)
                    {
                        var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                        var w = model.transform.InverseTransformPoint(f.transform.TransformPoint(c));
                        min = Vector3.Min(min, w);
                        max = Vector3.Max(max, w);
                    }
                    var t = f.transform;
                    sb.AppendLine($"  {f.name,-22} min=({min.x:0.000},{min.y:0.000},{min.z:0.000}) max=({max.x:0.000},{max.y:0.000},{max.z:0.000})" +
                                  $"  pos={t.localPosition} rot={t.localEulerAngles}");
                }
                Debug.Log(sb.ToString());
            }
        }
    }
}
