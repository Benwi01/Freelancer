using UnityEngine;

namespace Freelancer
{
    /// <summary>
    /// A spot in the flat that changes once the crew buys a <see cref="FlatUpgrade"/>: the bought
    /// thing appears (with a little pop) and whatever it replaces goes away. Reads the synced
    /// ownership from <see cref="CrewState"/>, so it looks the same on every machine.
    /// </summary>
    public class FlatUpgradeSlot : MonoBehaviour
    {
        [SerializeField] string upgradeId;
        [Tooltip("Shown once the upgrade is owned.")]
        [SerializeField] GameObject bought;
        [Tooltip("Optional: what the upgrade replaces (the old couch...). Hidden once owned.")]
        [SerializeField] GameObject replaces;

        FlatUpgrade m_Upgrade;
        bool m_Shown, m_Known;
        float m_Pop = 1f;
        Vector3 m_Scale;

        void Awake()
        {
            int i = FlatUpgradeCatalog.IndexOf(upgradeId);
            m_Upgrade = i >= 0 ? FlatUpgradeCatalog.All[i] : null;
            if (bought != null) m_Scale = bought.transform.localScale;
            Apply(false);
        }

        void Update()
        {
            var crew = CrewState.Current;
            bool owned = crew != null && m_Upgrade != null && crew.Owns(m_Upgrade);
            if (owned != m_Shown || !m_Known)
            {
                // Pop only for a purchase made while we're here, not for what the save already had.
                if (owned && m_Known) m_Pop = 0f;
                m_Known = crew != null;
                Apply(owned);
            }

            if (m_Pop < 1f && bought != null)
            {
                m_Pop = Mathf.Min(1f, m_Pop + Time.deltaTime / 0.45f);
                // Grow from nothing, overshoot a little, then settle.
                float k = 1f - m_Pop;
                float s = 1f - k * k * k * Mathf.Cos(m_Pop * Mathf.PI * 3f);
                bought.transform.localScale = m_Scale * Mathf.Max(0.05f, s);
            }
        }

        void Apply(bool owned)
        {
            m_Shown = owned;
            if (bought != null)
            {
                bought.SetActive(owned);
                bought.transform.localScale = m_Scale;
            }
            if (replaces != null) replaces.SetActive(!owned);
        }
    }
}
