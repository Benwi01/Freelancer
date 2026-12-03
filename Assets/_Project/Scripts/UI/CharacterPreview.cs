using UnityEngine;

namespace Freelancer
{
    /// <summary>
    /// Renders a (non-networked) copy of the player prefab into a see-through texture for the menu,
    /// swaying round so you can see the outfit from different sides. Hops when the look changes.
    /// </summary>
    public class CharacterPreview : MonoBehaviour
    {
        static readonly Vector3 k_Stage = new(0f, -500f, 0f); // far away from the menu scene

        GameObject m_Instance;
        PlayerAppearance m_Appearance;
        Camera m_Camera;
        float m_Time, m_Pop = -1f;
        bool m_Shown;

        public RenderTexture Texture { get; private set; }

        /// <summary>
        /// Full-body framing; the feet land <see cref="FeetHeight"/> of the way up the texture.
        /// </summary>
        public const float FeetHeight = 0.07f;

        public void Init(GameObject playerPrefab, int width, int height)
        {
            Texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "CharacterPreview" };

            // A plain copy: it is never spawned on the network, so its network scripts stay idle.
            m_Instance = Instantiate(playerPrefab, k_Stage, Quaternion.Euler(0f, 180f, 0f));
            m_Instance.name = "PreviewCharacter";
            foreach (var cam in m_Instance.GetComponentsInChildren<Camera>(true)) cam.gameObject.SetActive(false);
            m_Appearance = m_Instance.GetComponent<PlayerAppearance>();

            // Framing: 2.25 m tall view at 4.2 m; feet (y 0) sit FeetHeight up from the bottom.
            const float distance = 4.2f, fov = 30f;
            float viewHeight = 2f * distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            float centreY = viewHeight * (0.5f - FeetHeight);
            var camGo = new GameObject("PreviewCamera", typeof(Camera));
            camGo.transform.SetParent(transform, false);
            camGo.transform.position = k_Stage + new Vector3(0f, centreY, -distance);
            camGo.transform.rotation = Quaternion.identity;
            m_Camera = camGo.GetComponent<Camera>();
            m_Camera.clearFlags = CameraClearFlags.SolidColor;
            m_Camera.backgroundColor = new Color(0f, 0f, 0f, 0f); // see-through: the menu shows behind
            m_Camera.allowHDR = false;
            m_Camera.fieldOfView = fov;
            m_Camera.nearClipPlane = 0.1f;
            m_Camera.farClipPlane = 20f;
            m_Camera.targetTexture = Texture;

            var lightGo = new GameObject("PreviewLight", typeof(Light));
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.9f;
            light.shadows = LightShadows.None;
        }

        public void Show(PlayerLook look)
        {
            if (m_Appearance != null) m_Appearance.Apply(look);
            if (m_Shown) m_Pop = 0f; // a little hop for every change after the first
            m_Shown = true;
        }

        void Update()
        {
            if (m_Instance == null) return;
            float dt = Time.unscaledDeltaTime;
            m_Time += dt;
            // Turn gently back and forth so the front stays mostly in view.
            float yaw = 180f + Mathf.Sin(m_Time * 0.6f) * 50f;
            m_Instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Hop: up and down over 0.35 s, squashing a bit on the landing.
            float hop = 0f, squash = 0f;
            if (m_Pop >= 0f)
            {
                m_Pop += dt;
                float k = m_Pop / 0.35f;
                if (k < 1f) hop = Mathf.Sin(k * Mathf.PI) * 0.18f;
                else if (k < 1.6f) squash = Mathf.Sin((k - 1f) / 0.6f * Mathf.PI) * 0.06f;
                else m_Pop = -1f;
            }
            m_Instance.transform.position = k_Stage + Vector3.up * hop;
            m_Instance.transform.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
        }

        void OnDestroy()
        {
            if (m_Instance != null) Destroy(m_Instance);
            if (m_Camera != null) m_Camera.targetTexture = null;
            if (Texture != null) Texture.Release();
        }
    }
}
