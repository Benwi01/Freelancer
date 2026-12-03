using UnityEngine;
using UnityEngine.UI;

namespace Freelancer
{
    /// <summary>
    /// Main menu: wobbly logo, Host, Join by code, Quit, the player's character turning centre stage
    /// and the customizer card. Builds its own UI at startup, with a little ambient motion throughout.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Tooltip("Shown in the customizer preview.")]
        [SerializeField] GameObject playerPrefab;

        InputField m_CodeField;
        Text m_Status;
        Button m_HostButton;
        Button m_JoinButton;

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Build();

            if (SessionManager.Instance != null)
            {
                SessionManager.Instance.StatusChanged += RefreshStatus;
                RefreshStatus();
            }
            else
            {
                m_Status.text = "No SessionManager in scene. Run Freelancer/Setup/Build All.";
            }
        }

        void OnDestroy()
        {
            if (SessionManager.Instance != null)
                SessionManager.Instance.StatusChanged -= RefreshStatus;
        }

        // The game's own palette: sunny sky, warm cream, navy trim, GigGrabber orange.
        public static readonly Color SkyTop = Hex("3A8BF2");
        public static readonly Color SkyHorizon = Hex("FDEDD8");
        public static readonly Color Navy = Hex("2E3A5F");
        public static readonly Color Cream = Hex("FBF7F0");
        public static readonly Color Stone = Hex("EDE6DA");
        public static readonly Color Orange = Hex("FF8A2B");

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        void Build()
        {
            var canvas = UiFactory.CreateCanvas("MainMenuCanvas", 0);
            canvas.transform.SetParent(transform, false);
            var root = canvas.transform;

            // Background: the level sky, with big soft colour washes slowly drifting about.
            var bg = UiFactory.CreateGradient("Background", root, SkyHorizon, SkyTop);
            UiFactory.Stretch(bg.rectTransform);
            Wash(root, new Color(1f, 0.62f, 0.35f, 0.55f), new Vector2(0f, 0f), 1500, new Vector2(-200, -300));
            Wash(root, new Color(1f, 0.55f, 0.7f, 0.3f), new Vector2(1f, 0f), 1300, new Vector2(200, -350));
            Wash(root, new Color(1f, 0.95f, 0.8f, 0.7f), new Vector2(1f, 1f), 1100, new Vector2(300, 350));

            // Clouds drifting by at different depths (smaller is further and slower).
            Cloud(root, 0.88f, 0.55f, 140f, 9f);
            Cloud(root, 0.72f, 1.1f, 1350f, 18f);
            Cloud(root, 0.3f, 0.75f, 980f, 12f);
            Cloud(root, 0.12f, 1.3f, 300f, 24f);

            // Centre stage: the player's freelancer, on a slowly turning sunburst.
            var stage = UiFactory.CreateRect("Stage", root);
            UiFactory.Place(stage, new Vector2(0.54f, 0.5f), new Vector2(580, 840), new Vector2(0, -80));
            var burst = UiFactory.CreateSunburst("Sunburst", stage, new Color(1f, 1f, 1f, 0.22f));
            UiFactory.Place(burst.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1500, 1500), new Vector2(0, 40));
            MenuDrift.Add(burst, spin: 4f);
            var halo = UiFactory.CreateGlow("Halo", stage, new Color(1f, 0.97f, 0.88f, 0.55f));
            UiFactory.Place(halo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(900, 900), new Vector2(0, 60));
            var floor = UiFactory.CreateGlow("FloorShadow", stage, new Color(Navy.r, Navy.g, Navy.b, 0.35f));
            UiFactory.Place(floor.rectTransform, new Vector2(0.5f, 0f), new Vector2(360, 64), new Vector2(0, 840 * CharacterPreview.FeetHeight - 32));
            var character = UiFactory.CreateRect("Character", stage).gameObject.AddComponent<RawImage>();
            character.raycastTarget = false;
            UiFactory.Place(character.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(580, 840), Vector2.zero);
            MenuIntro.Add(stage, new Vector2(0f, -120f), 0.25f, 0.9f);

            // Logo, top left: a little tag, the wobbly name, and a strapline.
            const float left = 120f;
            var tag = UiFactory.CreatePanel("Tag", root, Orange);
            UiFactory.Round(tag, 20f);
            UiFactory.Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(250, 40), new Vector2(left, -110));
            var tagText = UiFactory.CreateText("Text", tag.transform, "CO-OP ODD JOBS", 20);
            tagText.fontStyle = FontStyle.Bold;
            UiFactory.Stretch(tagText.rectTransform);
            MenuIntro.Add(tag.rectTransform, new Vector2(-80f, 0f), 0.05f, 0.5f);

            MenuTitle.Build(root, "FREELANCER", 132, Color.white, Navy, new Vector2(0f, 1f), new Vector2(left - 6, -158));

            var strap = UiFactory.CreateText("Strapline", root, "Take the gig. Break the furniture. Split the pay.", 30, TextAnchor.UpperLeft);
            strap.color = new Color(1f, 1f, 1f, 0.95f);
            strap.horizontalOverflow = HorizontalWrapMode.Overflow;
            var strapShadow = strap.gameObject.AddComponent<Shadow>();
            strapShadow.effectColor = new Color(Navy.r, Navy.g, Navy.b, 0.4f);
            strapShadow.effectDistance = new Vector2(2, -2);
            UiFactory.Place(strap.rectTransform, new Vector2(0f, 1f), new Vector2(800, 40), new Vector2(left + 4, -338));
            MenuIntro.Add(strap.rectTransform, new Vector2(-60f, 0f), 0.8f, 0.6f);

            // Main actions, left column: big pill buttons that pop in one by one.
            var column = UiFactory.CreateColumn("Buttons", root, 18);
            UiFactory.Place(column, new Vector2(0f, 0.5f), new Vector2(540, 300), new Vector2(left, -60));

            m_HostButton = UiFactory.Solid(UiFactory.CreateButton("Host", column, "HOST A GIG", OnHost), Orange, Color.white);
            UiFactory.Round(m_HostButton.GetComponent<Image>(), 48f);
            var hostLabel = m_HostButton.GetComponentInChildren<Text>();
            hostLabel.fontStyle = FontStyle.Bold;
            hostLabel.fontSize = 40;
            var hostInk = hostLabel.gameObject.AddComponent<Shadow>();
            hostInk.effectColor = new Color(0.6f, 0.25f, 0f, 0.6f);
            hostInk.effectDistance = new Vector2(0, -3);
            var hostDrop = m_HostButton.gameObject.AddComponent<Shadow>();
            hostDrop.effectColor = new Color(0.75f, 0.35f, 0.05f, 1f);
            hostDrop.effectDistance = new Vector2(0, -8);
            UiFactory.SetPreferredHeight(m_HostButton, 96);
            MenuHover.Add(m_HostButton, 0.9f);

            var joinRow = UiFactory.CreatePanel("JoinRow", column, new Color(1f, 1f, 1f, 0.92f));
            UiFactory.Round(joinRow, 40f);
            UiFactory.SetPreferredHeight(joinRow, 80);
            var rowLayout = joinRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.padding = new RectOffset(10, 8, 8, 8);
            rowLayout.spacing = 8;
            rowLayout.childControlWidth = rowLayout.childControlHeight = true;
            rowLayout.childForceExpandHeight = true;
            rowLayout.childForceExpandWidth = false;
            m_CodeField = UiFactory.CreateInputField("JoinCode", joinRow.transform, "Got a join code?");
            m_CodeField.characterLimit = 12;
            m_CodeField.onValidateInput += (_, _, c) => char.ToUpperInvariant(c);
            m_CodeField.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            m_CodeField.textComponent.color = Navy;
            m_CodeField.textComponent.fontStyle = FontStyle.Bold;
            m_CodeField.placeholder.color = new Color(Navy.r, Navy.g, Navy.b, 0.4f);
            Flex(m_CodeField, 0, 1);
            m_JoinButton = UiFactory.Solid(UiFactory.CreateButton("Join", joinRow.transform, "JOIN", OnJoin), Navy, Color.white);
            UiFactory.Round(m_JoinButton.GetComponent<Image>(), 32f);
            m_JoinButton.GetComponentInChildren<Text>().fontStyle = FontStyle.Bold;
            Flex(m_JoinButton, 150, 0);
            MenuHover.Add(joinRow, 1.0f, 1.02f);

            var quit = UiFactory.Solid(UiFactory.CreateButton("Quit", column, "Quit", OnQuit), new Color(1f, 1f, 1f, 0.5f), Navy);
            UiFactory.Round(quit.GetComponent<Image>(), 30f);
            UiFactory.SetPreferredHeight(quit, 60);
            quit.GetComponentInChildren<Text>().fontSize = 28;
            MenuHover.Add(quit, 1.1f);

            m_Status = UiFactory.CreateText("Status", root, "", 26, TextAnchor.UpperLeft);
            m_Status.color = Navy;
            UiFactory.Place(m_Status.rectTransform, new Vector2(0f, 0.5f), new Vector2(540, 120), new Vector2(left + 8, -235));

            // Dev shortcuts (no Relay, same machine): small and out of the way.
            var dev = UiFactory.CreateRect("DevButtons", root);
            UiFactory.Place(dev, new Vector2(0f, 0f), new Vector2(300, 40), new Vector2(left, 40));
            var row = dev.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 10;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = true;
            foreach (var b in new[]
                     {
                         UiFactory.CreateButton("LocalHost", dev, "Local host", () => SessionManager.Instance?.HostLocal()),
                         UiFactory.CreateButton("LocalJoin", dev, "Local join", () => SessionManager.Instance?.JoinLocal()),
                     })
            {
                UiFactory.Solid(b, new Color(1f, 1f, 1f, 0.35f), new Color(Navy.r, Navy.g, Navy.b, 0.75f));
                UiFactory.Round(b.GetComponent<Image>(), 20f);
                b.GetComponentInChildren<Text>().fontSize = 18;
            }

            var version = UiFactory.CreateText("Version", root, "pre-alpha", 20, TextAnchor.LowerRight);
            version.color = new Color(Navy.r, Navy.g, Navy.b, 0.5f);
            UiFactory.Place(version.rectTransform, new Vector2(1f, 0f), new Vector2(300, 30), new Vector2(-40, 30));

            gameObject.AddComponent<CustomizePanel>().Build(root, playerPrefab, character, new Vector2(1f, 0.5f), new Vector2(-100, -10));
        }

        /// <summary>A huge soft colour glow in a corner, swaying slowly.</summary>
        static void Wash(Transform parent, Color color, Vector2 anchor, float size, Vector2 offset)
        {
            var glow = UiFactory.CreateGlow("Wash", parent, color);
            UiFactory.Place(glow.rectTransform, anchor, new Vector2(size, size), offset);
            MenuDrift.Add(glow, sway: new Vector2(120f, 80f), swayPeriod: 14f);
        }

        /// <summary>A flat cartoon cloud (a few overlapping rounded blobs) drifting to the right.</summary>
        static void Cloud(Transform parent, float height, float scale, float x, float speed)
        {
            var cloud = UiFactory.CreateRect("Cloud", parent);
            UiFactory.Place(cloud, new Vector2(0f, height), new Vector2(360, 150) * scale, new Vector2(x, 0f));
            var white = new Color(0.97f, 0.98f, 1f, Mathf.Lerp(0.75f, 1f, scale - 0.5f));
            foreach (var (pos, size) in new[]
                     {
                         (new Vector2(0f, -30f), new Vector2(360f, 70f)),
                         (new Vector2(-60f, 5f), new Vector2(150f, 120f)),
                         (new Vector2(50f, 15f), new Vector2(170f, 150f)),
                     })
            {
                var blob = UiFactory.CreatePanel("Blob", cloud, white);
                UiFactory.Round(blob, 60f * scale);
                blob.raycastTarget = false;
                UiFactory.Place(blob.rectTransform, new Vector2(0.5f, 0.5f), size * scale, pos * scale);
            }
            MenuDrift.Add(cloud, speed, new Vector2(0f, 6f), 7f);
        }

        static void Flex(Component c, float width, float flexible)
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.flexibleWidth = flexible;
        }

        void RefreshStatus()
        {
            if (m_Status == null) return;
            var sm = SessionManager.Instance;
            m_Status.text = sm.Status;
            m_HostButton.interactable = !sm.IsBusy;
            m_JoinButton.interactable = !sm.IsBusy;
        }

        void OnHost() => _ = SessionManager.Instance?.HostAsync();

        void OnJoin() => _ = SessionManager.Instance?.JoinAsync(m_CodeField.text);

        void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
