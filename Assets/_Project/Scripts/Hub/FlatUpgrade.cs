namespace Freelancer
{
    /// <summary>Something the crew can buy for the flat on GigGrabber. Bought once and kept (even through an eviction) unless the crew sells it back for half price.</summary>
    public class FlatUpgrade
    {
        /// <summary>Saved id; never rename one that has shipped.</summary>
        public string Id;
        public string Title;
        public string Seller;
        public int Price;
        public string Description;
        /// <summary>Short line on what it does to the flat ("Replaces the dead plant").</summary>
        public string Effect;

        /// <summary>What the crew gets back for selling it: half price, it's second-hand now.</summary>
        public int SellPrice => Price / 2;
    }
}
