using UnityEngine;

namespace Freelancer
{
    /// <summary>
    /// A fish pottering back and forth in its tank. Goes on an empty pivot with the fish model under
    /// it (facing the pivot's +Z). Cosmetic, local only.
    /// </summary>
    public class FishSwim : MonoBehaviour
    {
        [SerializeField] float halfWidth = 0.36f;
        [SerializeField] float depth = 0.1f;
        [SerializeField] float speed = 0.12f;
        [SerializeField] float phase;

        Vector3 m_Home;

        void Awake() => m_Home = transform.localPosition;

        void Update()
        {
            // A lazy loop along the tank with a bit of bob; turns to face where it's going.
            float t = Time.time * speed / halfWidth + phase;
            var pos = m_Home + new Vector3(Mathf.Sin(t) * halfWidth, Mathf.Sin(t * 2.3f) * 0.04f, Mathf.Sin(t * 0.7f) * depth);
            var dir = pos - transform.localPosition;
            transform.localPosition = pos;
            if (dir.sqrMagnitude > 1e-8f)
                transform.localRotation = Quaternion.Slerp(transform.localRotation,
                    Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z).normalized),
                    Mathf.Min(1f, Time.deltaTime * 6f));
        }
    }
}
