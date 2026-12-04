using UnityEngine;

namespace Freelancer
{
    /// <summary>
    /// A spot in the flat that changes when the crew buys (or sells back) a <see cref="FlatUpgrade"/>:
    /// the bought thing appears and whatever it replaces goes away, or the other way round. A change
    /// made while you're in the flat animates: the outgoing thing shrinks away, then the incoming one
    /// pops in. Reads the synced ownership from <see cref="CrewState"/>, so it looks the same on
    /// every machine.
    /// </summary>
    public class FlatUpgradeSlot : MonoBehaviour
    {
        const float ShrinkTime = 0.22f, PopTime = 0.45f;

        [SerializeField] string upgradeId;
        [Tooltip("Shown while the upgrade is owned.")]
        [SerializeField] GameObject bought;
        [Tooltip("Optional: what the upgrade replaces (the old couch...). Shown while it isn't owned.")]
        [SerializeField] GameObject replaces;

        FlatUpgrade m_Upgrade;
        bool m_Shown, m_Known;
        Vector3 m_BoughtScale, m_ReplacesScale;

        GameObject m_Out, m_In;
        float m_Time = -1f; // < 0: not animating

        void Awake()
        {
            int i = FlatUpgradeCatalog.IndexOf(upgradeId);
            m_Upgrade = i >= 0 ? FlatUpgradeCatalog.All[i] : null;
            if (bought != null) m_BoughtScale = bought.transform.localScale;
            if (replaces != null) m_ReplacesScale = replaces.transform.localScale;
            Snap(false);
        }

        void Update()
        {
            var crew = CrewState.Current;
            bool owned = crew != null && m_Upgrade != null && crew.Owns(m_Upgrade);
            if (owned != m_Shown || !m_Known)
            {
                // Animate only changes made while we're here, not what the save already had.
                if (m_Known) Swap(owned);
                else Snap(owned);
                m_Known = crew != null;
            }
            if (m_Time >= 0f) Animate();
        }

        /// <summary>Show the right things straight away.</summary>
        void Snap(bool owned)
        {
            m_Shown = owned;
            m_Time = -1f;
            Set(bought, owned, 1f);
            Set(replaces, !owned, 1f);
        }

        void Swap(bool owned)
        {
            // Finish any animation still running before starting the next one.
            if (m_Time >= 0f) Snap(m_Shown);
            m_Shown = owned;
            m_Out = owned ? replaces : bought;
            m_In = owned ? bought : replaces;
            m_Time = 0f;
            if (m_Out == null) m_Time = ShrinkTime;
            if (m_In != null) m_In.SetActive(false);
        }

        void Animate()
        {
            m_Time += Time.deltaTime;
            if (m_Time < ShrinkTime)
            {
                // Shrink away, quickening.
                float t = m_Time / ShrinkTime;
                Set(m_Out, true, 1f - t * t);
                return;
            }
            if (m_Out != null) Set(m_Out, false, 1f);

            float p = Mathf.Min(1f, (m_Time - ShrinkTime) / PopTime);
            // Grow from nothing, overshoot a little, then settle.
            float k = 1f - p;
            Set(m_In, true, Mathf.Max(0.02f, 1f - k * k * k * Mathf.Cos(p * Mathf.PI * 3f)));
            if (p >= 1f) m_Time = -1f;
        }

        void Set(GameObject go, bool active, float scale)
        {
            if (go == null) return;
            go.SetActive(active);
            go.transform.localScale = (go == bought ? m_BoughtScale : m_ReplacesScale) * scale;
        }
    }
}
