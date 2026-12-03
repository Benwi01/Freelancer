using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Freelancer
{
    /// <summary>
    /// Springy menu button: pops in after a delay, grows a little on hover and squashes on press.
    /// Only touches localScale and a CanvasGroup's alpha, so it works inside layout groups.
    /// </summary>
    public class MenuHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        float m_Delay, m_HoverScale = 1.045f, m_Time, m_Scale, m_Velocity;
        bool m_Over, m_Down;
        CanvasGroup m_Group;
        Selectable m_Selectable;

        public static MenuHover Add(Component target, float delay, float hoverScale = 1.045f)
        {
            var fx = target.gameObject.AddComponent<MenuHover>();
            fx.m_Delay = delay;
            fx.m_HoverScale = hoverScale;
            fx.m_Group = target.TryGetComponent<CanvasGroup>(out var g) ? g : target.gameObject.AddComponent<CanvasGroup>();
            fx.m_Group.alpha = 0f;
            fx.m_Scale = 0.7f;
            target.transform.localScale = Vector3.one * fx.m_Scale;
            return fx;
        }

        void Awake() => m_Selectable = GetComponent<Selectable>();

        public void OnPointerEnter(PointerEventData e) => m_Over = true;
        public void OnPointerExit(PointerEventData e) { m_Over = false; m_Down = false; }
        public void OnPointerDown(PointerEventData e) => m_Down = true;
        public void OnPointerUp(PointerEventData e) => m_Down = false;

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            m_Time += dt;
            if (m_Time < m_Delay) return;
            if (m_Group != null) m_Group.alpha = Mathf.Clamp01((m_Time - m_Delay) / 0.2f);

            bool live = m_Selectable == null || m_Selectable.IsInteractable();
            float target = !live ? 1f : m_Down ? 0.96f : m_Over ? m_HoverScale : 1f;
            // A damped spring, so the intro and hover both overshoot a touch.
            m_Velocity += (target - m_Scale) * 420f * dt;
            m_Velocity *= Mathf.Exp(-22f * dt);
            m_Scale += m_Velocity * dt;
            transform.localScale = Vector3.one * m_Scale;
        }
    }
}
