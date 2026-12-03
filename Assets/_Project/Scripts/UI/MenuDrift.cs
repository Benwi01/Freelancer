using UnityEngine;

namespace Freelancer
{
    /// <summary>
    /// Ambient menu motion for decorations: drift sideways (wrapping round the screen), sway
    /// gently about the start position, and/or spin.
    /// </summary>
    public class MenuDrift : MonoBehaviour
    {
        public float Speed;          // pixels per second to the right; wraps round the parent
        public Vector2 Sway;         // pixels each way
        public float SwayPeriod = 8f;
        public float Spin;           // degrees per second

        RectTransform m_Rect;
        Vector2 m_Home;
        float m_Phase, m_Time;

        public static MenuDrift Add(Component target, float speed = 0f, Vector2 sway = default, float swayPeriod = 8f, float spin = 0f)
        {
            var d = target.gameObject.AddComponent<MenuDrift>();
            d.Speed = speed;
            d.Sway = sway;
            d.SwayPeriod = swayPeriod;
            d.Spin = spin;
            return d;
        }

        void Start()
        {
            m_Rect = (RectTransform)transform;
            m_Home = m_Rect.anchoredPosition;
            m_Phase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            m_Time += dt;
            if (Speed != 0f && m_Rect.parent is RectTransform parent)
            {
                float width = parent.rect.width, size = m_Rect.rect.width;
                m_Home.x += Speed * dt;
                // Anchored at the parent's left edge: wrap once fully off the right.
                if (m_Home.x > width) m_Home.x = -size;
            }
            float w = Mathf.PI * 2f / Mathf.Max(0.1f, SwayPeriod);
            var sway = new Vector2(Mathf.Sin(m_Time * w + m_Phase) * Sway.x, Mathf.Sin(m_Time * w * 0.77f + m_Phase * 1.3f) * Sway.y);
            m_Rect.anchoredPosition = m_Home + sway;
            if (Spin != 0f) m_Rect.Rotate(0f, 0f, Spin * dt);
        }
    }
}
