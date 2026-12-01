using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>Drops rays onto the cake gig's van (ramp, cargo floor, roof, cab) and logs what they hit.</summary>
    static class DevVanCheck
    {
        [MenuItem("Freelancer/Setup/Dev/Check Van Colliders", priority = 112)]
        static void Check()
        {
            EditorSceneManager.OpenScene(SetupUtil.GigScenePath);
            Physics.SyncTransforms();
            // The van's rear is at z -6.5, facing -z: ramp at z -6.5..-4.3, cargo bay z -9.5..-6.5, cab beyond.
            var probes = new (string what, Vector3 from, float expect)[]
            {
                ("ramp, bottom", new Vector3(0f, 5f, -4.6f), 0.08f),
                ("ramp, middle", new Vector3(0f, 5f, -5.4f), 0.3f),
                ("ramp, top", new Vector3(0f, 5f, -6.3f), 0.55f),
                ("cargo floor", new Vector3(0f, 2.2f, -8.4f), 0.6f),
                ("cargo roof", new Vector3(0f, 5f, -8f), 2.5f),
                ("cab roof", new Vector3(0f, 5f, -10.5f), 2.12f),
                ("hood", new Vector3(0f, 5f, -11.5f), 1.15f),
                ("beside the van", new Vector3(2f, 5f, -8f), 0f),
            };
            var sb = new StringBuilder("[Freelancer] VAN CHECK:\n");
            foreach (var (what, from, expect) in probes)
            {
                bool hit = Physics.Raycast(from, Vector3.down, out var h, 10f, ~0, QueryTriggerInteraction.Ignore);
                string got = hit ? $"y={h.point.y:0.00} on {h.collider.name}" : "nothing";
                bool ok = hit && Mathf.Abs(h.point.y - expect) < 0.12f;
                sb.AppendLine($"  {(ok ? "OK  " : "OFF ")} {what,-15} expect ~{expect:0.00}, got {got}");
            }
            Debug.Log(sb.ToString());
        }
    }
}
