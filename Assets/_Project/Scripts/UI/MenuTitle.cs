using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Freelancer
{
    /// <summary>
    /// The big wobbly logo: one Text per letter, each dropping in on its own and then bobbing and
    /// tilting a little out of step with its neighbours, like a sign that isn't screwed on right.
    /// </summary>
    public class MenuTitle : MonoBehaviour
    {
        readonly List<RectTransform> m_Letters = new();
        readonly List<Vector2> m_Homes = new();
        float m_Time;

        public static MenuTitle Build(Transform parent, string word, int size, Color face, Color ink, Vector2 anchor, Vector2 offset)
        {
            var root = UiFactory.CreateRect("Title", parent);
            var title = root.gameObject.AddComponent<MenuTitle>();

            float x = 0f, height = size * 1.2f;
            foreach (char ch in word)
            {
                var t = UiFactory.CreateText("Letter_" + ch, root, ch.ToString(), size, TextAnchor.MiddleCenter);
                t.fontStyle = FontStyle.Bold;
                t.color = face;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                var outline = t.gameObject.AddComponent<Outline>();
                outline.effectColor = ink;
                outline.effectDistance = new Vector2(4, -4);
                var drop = t.gameObject.AddComponent<Shadow>();
                drop.effectColor = ink;
                drop.effectDistance = new Vector2(3, -12);
                float w = t.preferredWidth * 0.93f; // a touch tighter than the font's own spacing
                var rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.35f);   // tilt about a point low in the letter
                rt.sizeDelta = new Vector2(w + 20f, height);
                var home = new Vector2(x + w * 0.5f, -height * 0.15f);
                rt.anchoredPosition = home;
                title.m_Letters.Add(rt);
                title.m_Homes.Add(home);
                x += w;
            }

            UiFactory.Place(root, anchor, new Vector2(x, height), offset);
            title.Apply();
            return title;
        }

        void Update()
        {
            m_Time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Apply();
        }

        void Apply()
        {
            for (int i = 0; i < m_Letters.Count; i++)
            {
                // Drop in one after another, landing with a little bounce.
                float k = Mathf.Clamp01((m_Time - 0.15f - i * 0.06f) / 0.55f);
                float land = k < 1f ? (1f - Bounce(k)) * 260f : 0f;
                float bob = Mathf.Sin(m_Time * 2.1f + i * 0.65f) * 5f;
                float tilt = Mathf.Sin(m_Time * 1.5f + i * 1.1f) * 3.5f;
                var rt = m_Letters[i];
                rt.anchoredPosition = m_Homes[i] + new Vector2(0f, bob + land);
                rt.localEulerAngles = new Vector3(0f, 0f, tilt);
                var g = rt.GetComponent<Text>();
                var c = g.color;
                c.a = Mathf.Clamp01(k * 4f);
                g.color = c;
            }
        }

        static float Bounce(float t)
        {
            // Standard ease-out bounce.
            const float n = 7.5625f, d = 2.75f;
            if (t < 1f / d) return n * t * t;
            if (t < 2f / d) return n * (t -= 1.5f / d) * t + 0.75f;
            if (t < 2.5f / d) return n * (t -= 2.25f / d) * t + 0.9375f;
            return n * (t -= 2.625f / d) * t + 0.984375f;
        }
    }
}
