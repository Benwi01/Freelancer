using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Freelancer
{
    /// <summary>
    /// Main menu character customizer: a card with colour swatches and "‹ option ›" pickers for
    /// hat, eyes, mouth and outfit, driving the big 3D preview on the menu. Choices are saved on
    /// this PC and used when you join a gig.
    /// </summary>
    public class CustomizePanel : MonoBehaviour
    {
        static Color Faded(float a) => new(MainMenuUI.Navy.r, MainMenuUI.Navy.g, MainMenuUI.Navy.b, a);

        PlayerLook m_Look;
        CharacterPreview m_Preview;
        readonly List<Action> m_Refreshers = new();

        /// <summary>Builds the card; the preview (if any) is shown in <paramref name="previewImage"/>.</summary>
        public void Build(Transform canvas, GameObject playerPrefab, RawImage previewImage, Vector2 anchor, Vector2 offset)
        {
            m_Look = PlayerLook.LoadLocal();
            m_Look.SaveLocal(); // keep the random first-time colour stable

            if (playerPrefab != null && previewImage != null)
            {
                var size = previewImage.rectTransform.sizeDelta;
                m_Preview = new GameObject("CharacterPreview").AddComponent<CharacterPreview>();
                m_Preview.transform.SetParent(transform, false);
                m_Preview.Init(playerPrefab, Mathf.RoundToInt(size.x * 1.25f), Mathf.RoundToInt(size.y * 1.25f));
                previewImage.texture = m_Preview.Texture;
            }
            else if (previewImage != null) previewImage.enabled = false;

            var panel = UiFactory.CreatePanel("CustomizePanel", canvas, new Color(MainMenuUI.Cream.r, MainMenuUI.Cream.g, MainMenuUI.Cream.b, 0.94f));
            UiFactory.Round(panel, 36f);
            UiFactory.Place(panel.rectTransform, anchor, new Vector2(460, 800), offset);
            var shade = panel.gameObject.AddComponent<Shadow>();
            shade.effectColor = Faded(0.18f);
            shade.effectDistance = new Vector2(0, -10);
            MenuIntro.Add(panel.rectTransform, new Vector2(220f, 0f), 0.35f, 0.8f);

            var column = UiFactory.CreateColumn("Rows", panel.transform, 6);
            UiFactory.Stretch(column);
            var pad = column.GetComponent<VerticalLayoutGroup>();
            pad.padding = new RectOffset(36, 36, 34, 34);
            pad.childAlignment = TextAnchor.UpperCenter;

            var kicker = UiFactory.CreateText("Kicker", column, "YOUR FREELANCER", 20, TextAnchor.MiddleLeft);
            kicker.fontStyle = FontStyle.Bold;
            kicker.color = MainMenuUI.Orange;
            UiFactory.SetPreferredHeight(kicker, 24);
            var header = UiFactory.CreateText("Header", column, "Dress for the job", 38, TextAnchor.MiddleLeft);
            header.fontStyle = FontStyle.Bold;
            header.color = MainMenuUI.Navy;
            UiFactory.SetPreferredHeight(header, 50);
            Gap(column, 10);

            Caption(column, "Colour");
            AddSwatches(column);
            Gap(column, 8);
            AddPicker(column, "Hat", PlayerLook.HatNames, () => m_Look.Hat, v => m_Look.Hat = v);
            AddPicker(column, "Eyes", PlayerLook.EyeNames, () => m_Look.Eyes, v => m_Look.Eyes = v);
            AddPicker(column, "Mouth", PlayerLook.MouthNames, () => m_Look.Mouth, v => m_Look.Mouth = v);
            AddPicker(column, "Outfit", PlayerLook.OutfitNames, () => m_Look.Outfit, v => m_Look.Outfit = v);
            Gap(column, 14);

            var random = UiFactory.Solid(UiFactory.CreateButton("Randomize", column, "SURPRISE ME", Randomize), MainMenuUI.Navy, Color.white);
            UiFactory.Round(random.GetComponent<Image>(), 31f);
            var label = random.GetComponentInChildren<Text>();
            label.fontSize = 26;
            label.fontStyle = FontStyle.Bold;
            UiFactory.SetPreferredHeight(random, 62);
            MenuHover.Add(random, 1.0f);

            Changed();
        }

        static void Gap(Transform parent, float height) => UiFactory.SetPreferredHeight(UiFactory.CreateRect("Gap", parent), height);

        static void Caption(Transform parent, string text)
        {
            var caption = UiFactory.CreateText(text + "Caption", parent, text.ToUpperInvariant(), 17, TextAnchor.LowerLeft);
            caption.fontStyle = FontStyle.Bold;
            caption.color = Faded(0.45f);
            UiFactory.SetPreferredHeight(caption, 26);
        }

        /// <summary>One round swatch per shirt colour; the chosen one gets a navy ring.</summary>
        void AddSwatches(Transform parent)
        {
            var row = UiFactory.CreateRect("Swatches", parent);
            UiFactory.SetPreferredHeight(row, 50);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 0;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            for (int i = 0; i < PlayerLook.Colors.Length; i++)
            {
                byte index = (byte)i;
                var cell = UiFactory.CreateRect("Swatch_" + PlayerLook.ColorNames[i], row);
                cell.sizeDelta = new Vector2(46, 46);
                var ring = UiFactory.CreatePanel("Ring", cell, MainMenuUI.Navy);
                UiFactory.Round(ring, 23f);
                UiFactory.Stretch(ring.rectTransform);
                ring.raycastTarget = false;
                var gap = UiFactory.CreatePanel("Gap", cell, MainMenuUI.Cream);
                UiFactory.Round(gap, 19f);
                UiFactory.Place(gap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(38, 38), Vector2.zero);
                gap.raycastTarget = false;
                var dot = UiFactory.CreatePanel("Dot", cell, PlayerLook.Colors[i]);
                UiFactory.Round(dot, 17f);
                UiFactory.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(34, 34), Vector2.zero);
                var button = dot.gameObject.AddComponent<Button>();
                button.targetGraphic = dot;
                button.onClick.AddListener(() => { m_Look.Color = index; Changed(); });
                MenuHover.Add(dot, 0.55f + i * 0.04f, 1.15f);

                m_Refreshers.Add(() =>
                {
                    bool on = m_Look.Color % PlayerLook.Colors.Length == index;
                    ring.enabled = on;
                    gap.enabled = on;
                });
            }
        }

        /// <summary>A caption over a pill with round ‹ › buttons either side of the value.</summary>
        void AddPicker(Transform parent, string label, string[] names, Func<byte> get, Action<byte> set)
        {
            Caption(parent, label);
            var pill = UiFactory.CreatePanel(label + "Picker", parent, MainMenuUI.Stone);
            UiFactory.Round(pill, 28f);
            UiFactory.SetPreferredHeight(pill, 56);
            var layout = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 6, 6);
            layout.spacing = 6;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandHeight = true;
            layout.childForceExpandWidth = false;

            void Step(int dir)
            {
                set((byte)((get() + dir + names.Length) % names.Length));
                Changed();
            }

            var prev = Arrow(pill.transform, "Prev", "‹", () => Step(-1));
            var text = UiFactory.CreateText("Value", pill.transform, "", 26);
            text.fontStyle = FontStyle.Bold;
            text.color = MainMenuUI.Navy;
            Width(text, 0, flexible: true);
            Arrow(pill.transform, "Next", "›", () => Step(1));
            MenuHover.Add(pill, 0.6f, 1.0f);

            m_Refreshers.Add(() => text.text = names[get() % names.Length]);
        }

        static Button Arrow(Transform parent, string name, string glyph, UnityEngine.Events.UnityAction onClick)
        {
            var b = UiFactory.Solid(UiFactory.CreateButton(name, parent, glyph, onClick), Color.white, MainMenuUI.Navy);
            UiFactory.Round(b.GetComponent<Image>(), 22f);
            var t = b.GetComponentInChildren<Text>();
            t.fontSize = 40;
            t.fontStyle = FontStyle.Bold;
            t.rectTransform.offsetMin = new Vector2(0, 4); // the guillemets sit low in this font
            Width(b, 44);
            return b;
        }

        static void Width(Component c, float width, bool flexible = false)
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.flexibleWidth = flexible ? 1f : 0f;
        }

        void Randomize()
        {
            m_Look.Color = (byte)UnityEngine.Random.Range(0, PlayerLook.Colors.Length);
            m_Look.Hat = (byte)UnityEngine.Random.Range(0, PlayerLook.HatNames.Length);
            m_Look.Eyes = (byte)UnityEngine.Random.Range(0, PlayerLook.EyeNames.Length);
            m_Look.Mouth = (byte)UnityEngine.Random.Range(0, PlayerLook.MouthNames.Length);
            m_Look.Outfit = (byte)UnityEngine.Random.Range(0, PlayerLook.OutfitNames.Length);
            Changed();
        }

        void Changed()
        {
            m_Look.SaveLocal();
            foreach (var refresh in m_Refreshers) refresh();
            if (m_Preview != null) m_Preview.Show(m_Look);
        }
    }
}
