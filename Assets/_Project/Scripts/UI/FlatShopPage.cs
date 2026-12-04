using UnityEngine;
using UnityEngine.UI;

namespace Freelancer
{
    /// <summary>
    /// The "Flat shop" tab of the GigGrabber app: upgrades for the flat on the left, the selected
    /// one on the right with a Buy button (or Sell, once it's in the flat). Anyone in the crew can
    /// buy, out of crew funds, and sell things back for half price; selling asks "Sure?" first.
    /// Built and driven by <see cref="GigComputerUI"/>.
    /// </summary>
    public class FlatShopPage
    {
        static readonly Color Owned = new(0.86f, 0.94f, 0.84f);
        static readonly Color PriceGreen = new(0.27f, 0.62f, 0.36f);
        static readonly Color Warn = new(0.8f, 0.36f, 0.2f);
        static readonly Color SellBlue = new(0.3f, 0.5f, 0.78f);

        public readonly GameObject Root;

        readonly Image[] m_CardImages;
        readonly Text[] m_CardLabels;
        readonly Text m_Title, m_Seller, m_Price, m_Effect, m_Description, m_Status;
        readonly Button m_Buy;
        readonly Text m_BuyLabel;
        FlatUpgrade m_Selected;
        FlatUpgrade m_Pending;     // asked the host to buy it, waiting to hear back
        FlatUpgrade m_PendingSell; // asked the host to sell it, waiting to hear back
        FlatUpgrade m_SellArmed;   // clicked Sell once; a second click within a few seconds sells
        float m_SellArmedUntil;
        Image m_ButtonImage;
        public FlatShopPage(Transform window)
        {
            var page = UiFactory.CreateRect("ShopPage", window);
            UiFactory.Stretch(page);
            Root = page.gameObject;

            var header = UiFactory.CreateText("ListHeader", page, "UPGRADE THE FLAT", 24, TextAnchor.MiddleLeft);
            header.color = GigComputerUI.Muted;
            header.fontStyle = FontStyle.Bold;
            UiFactory.Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(400, 40), new Vector2(32, -104));

            var list = UiFactory.CreateColumn("List", page, 10);
            list.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            UiFactory.Place(list, new Vector2(0f, 1f), new Vector2(400, 560), new Vector2(32, -150));

            var all = FlatUpgradeCatalog.All;
            m_CardImages = new Image[all.Length];
            m_CardLabels = new Text[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                var upgrade = all[i];
                var card = UiFactory.CreateButton("Upgrade_" + upgrade.Id, list, "", () => Select(upgrade));
                GigComputerUI.StyleCard(card, GigComputerUI.Card, 82, 26);
                m_CardImages[i] = card.GetComponent<Image>();
                m_CardLabels[i] = card.GetComponentInChildren<Text>();
            }

            var fine = UiFactory.CreateText("FinePrint", page,
                "*Delivered straight to the flat. We buy it back at half price. No questions.", 16, TextAnchor.LowerLeft);
            fine.color = GigComputerUI.Muted;
            UiFactory.Place(fine.rectTransform, new Vector2(0f, 0f), new Vector2(420, 50), new Vector2(32, 22));

            // Details
            var details = UiFactory.CreatePanel("Details", page, GigComputerUI.Card);
            UiFactory.Place(details.rectTransform, new Vector2(1f, 1f), new Vector2(760, 630), new Vector2(-32, -104));

            m_Title = Detail("Title", details.transform, 42, new Vector2(700, 60), new Vector2(30, -24));
            m_Title.fontStyle = FontStyle.Bold;
            m_Seller = Detail("Seller", details.transform, 24, new Vector2(700, 36), new Vector2(30, -88));
            m_Seller.color = GigComputerUI.Muted;

            var chip = UiFactory.CreatePanel("PriceChip", details.transform, PriceGreen);
            UiFactory.Place(chip.rectTransform, new Vector2(0f, 1f), new Vector2(140, 44), new Vector2(30, -136));
            m_Price = UiFactory.CreateText("Price", chip.transform, "", 28);
            m_Price.fontStyle = FontStyle.Bold;
            UiFactory.Stretch(m_Price.rectTransform);

            m_Effect = Detail("Effect", details.transform, 24, new Vector2(520, 44), new Vector2(190, -136));
            m_Effect.color = GigComputerUI.Muted;

            m_Description = Detail("Description", details.transform, 26, new Vector2(700, 260), new Vector2(30, -206));
            m_Description.alignment = TextAnchor.UpperLeft;

            m_Status = UiFactory.CreateText("Status", details.transform, "", 22, TextAnchor.MiddleLeft);
            UiFactory.Place(m_Status.rectTransform, new Vector2(0f, 0f), new Vector2(390, 84), new Vector2(30, 26));

            m_Buy = UiFactory.CreateButton("Buy", details.transform, "Buy", OnButton);
            UiFactory.Place((RectTransform)m_Buy.transform, new Vector2(1f, 0f), new Vector2(300, 84), new Vector2(-30, 26));
            m_BuyLabel = m_Buy.GetComponentInChildren<Text>();
            m_ButtonImage = m_Buy.GetComponent<Image>();

            Select(all[0]);
        }

        static Text Detail(string name, Transform parent, int size, Vector2 boxSize, Vector2 offset)
        {
            var t = UiFactory.CreateText(name, parent, "", size, TextAnchor.MiddleLeft);
            t.color = GigComputerUI.Ink;
            UiFactory.Place(t.rectTransform, new Vector2(0f, 1f), boxSize, offset);
            return t;
        }

        void Select(FlatUpgrade upgrade)
        {
            m_Selected = upgrade;
            m_Title.text = upgrade.Title;
            m_Seller.text = "Sold by " + upgrade.Seller;
            m_Price.text = "$" + upgrade.Price;
            m_Effect.text = upgrade.Effect;
            m_Description.text = upgrade.Description;
            m_SellArmed = null;
            Refresh();
        }

        void OnButton()
        {
            var crew = CrewState.Current;
            if (crew == null || m_Selected == null) return;
            if (!crew.Owns(m_Selected))
            {
                m_Pending = m_Selected;
                crew.RequestBuy(m_Selected);
            }
            else if (m_SellArmed == m_Selected && Time.unscaledTime < m_SellArmedUntil)
            {
                m_SellArmed = null;
                m_PendingSell = m_Selected;
                crew.RequestSell(m_Selected);
            }
            else
            {
                // First click only asks: no selling the sofa by accident.
                m_SellArmed = m_Selected;
                m_SellArmedUntil = Time.unscaledTime + 3f;
            }
            Refresh();
        }

        /// <summary>Update owned/affordable state. Called every frame while the page is showing.</summary>
        public void Refresh()
        {
            var crew = CrewState.Current;
            var all = FlatUpgradeCatalog.All;
            for (int i = 0; i < all.Length; i++)
            {
                var u = all[i];
                bool owned = crew != null && crew.Owns(u);
                string line = owned ? $"In the flat  ·  sells for ${u.SellPrice}" : $"${u.Price}  ·  {u.Effect}";
                m_CardLabels[i].text = $"<b>{u.Title}</b>\n<size=20>{line}</size>";
                m_CardImages[i].color = u == m_Selected ? GigComputerUI.Selected
                    : owned ? Owned : GigComputerUI.Card;
            }

            if (m_Selected == null) return;
            bool have = crew != null && crew.Owns(m_Selected);
            if (have && m_Pending == m_Selected) m_Pending = null;
            if (!have && m_PendingSell == m_Selected) m_PendingSell = null;
            int money = crew != null ? crew.Money : 0;
            bool afford = money >= m_Selected.Price;
            bool waiting = m_Pending == m_Selected;
            // A buy that never went through (someone else spent the money first) frees the button again.
            if (waiting && !afford) m_Pending = null;

            bool selling = m_PendingSell == m_Selected;
            bool armed = have && m_SellArmed == m_Selected && Time.unscaledTime < m_SellArmedUntil;

            m_Buy.interactable = crew != null && (have ? !selling : afford && !waiting);
            m_ButtonImage.color = have ? (armed ? Warn : SellBlue) : UiFactory.ButtonColor;
            m_BuyLabel.color = have ? Color.white : Color.black;
            m_BuyLabel.text = have
                ? selling ? "Selling..." : armed ? $"Sure? Sell ${m_Selected.SellPrice}" : $"Sell  ${m_Selected.SellPrice}"
                : waiting ? "Buying..." : "Buy  $" + m_Selected.Price;

            if (crew == null)
            {
                m_Status.text = "";
            }
            else if (have)
            {
                m_Status.color = armed ? Warn : PriceGreen;
                m_Status.text = armed
                    ? $"Click again to sell it for <b>${m_Selected.SellPrice}</b>.\nIt's second-hand now: half price."
                    : "<b>It's in the flat.</b> Go have a look.";
            }
            else if (!afford)
            {
                m_Status.color = GigComputerUI.Muted;
                m_Status.text = $"The crew needs <b>${m_Selected.Price - money}</b> more.\nTake a gig.";
            }
            else if (money - m_Selected.Price < crew.RentDue)
            {
                m_Status.color = Warn;
                m_Status.text = $"Heads up: leaves <b>${money - m_Selected.Price}</b>.\n" +
                                $"Rent of ${crew.RentDue} is due in {HubHud.Gigs(crew.GigsUntilRent)}.";
            }
            else
            {
                m_Status.color = GigComputerUI.Muted;
                m_Status.text = $"Leaves ${money - m_Selected.Price} in crew funds.";
            }
        }
    }
}
