using UnityEngine;

namespace Freelancer
{
    /// <summary>Slides and fades a (non-layout) rect into place once, after a delay.</summary>
    public class MenuIntro : MonoBehaviour
    {
        RectTransform m_Rect;
        CanvasGroup m_Group;
        Vector2 m_Home, m_From;
        float m_Delay, m_Duration, m_Time;

        public static MenuIntro Add(RectTransform rect, Vector2 from, float delay, float duration = 0.7f)
        {
            var fx = rect.gameObject.AddComponent<MenuIntro>();
            fx.m_Rect = rect;
            fx.m_Home = rect.anchoredPosition;
            fx.m_From = from;
            fx.m_Delay = delay;
            fx.m_Duration = duration;
            fx.m_Group = rect.TryGetComponent<CanvasGroup>(out var g) ? g : rect.gameObject.AddComponent<CanvasGroup>();
            fx.Apply(0f);
            return fx;
        }

        void Update()
        {
            m_Time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float k = Mathf.Clamp01((m_Time - m_Delay) / m_Duration);
            Apply(k);
            if (k >= 1f) enabled = false;
        }

        void Apply(float k)
        {
            // Ease out with a small overshoot.
            const float c = 1.4f;
            float x = k - 1f;
            float e = 1f + (c + 1f) * x * x * x + c * x * x;
            m_Rect.anchoredPosition = m_Home + m_From * (1f - e);
            m_Group.alpha = Mathf.Clamp01(k * 2.5f);
        }
    }
}
