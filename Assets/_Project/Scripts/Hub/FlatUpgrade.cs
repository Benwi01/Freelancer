namespace Freelancer
{
    /// <summary>Something the crew can buy for the flat on GigGrabber. Bought once, kept for good.</summary>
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
    }
}
