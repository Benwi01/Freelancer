namespace Freelancer
{
    /// <summary>
    /// Every flat upgrade on sale. The order matters: <see cref="CrewState"/> syncs ownership as
    /// one bit per entry, so add new upgrades at the end (max 32).
    /// </summary>
    public static class FlatUpgradeCatalog
    {
        public static readonly FlatUpgrade[] All =
        {
            new FlatUpgrade
            {
                Id = "live-plant",
                Title = "A Plant That Is Alive",
                Seller = "Green Fingers Garden Centre",
                Price = 60,
                Effect = "Replaces the dead plant",
                Description =
                    "Big leaves. Green ones. Very forgiving, according to the label. " +
                    "Comes with a care card that says \"water occasionally\" in large letters.",
            },
            new FlatUpgrade
            {
                Id = "neon-sign",
                Title = "Neon Pizza Sign",
                Seller = "Slice of Light",
                Price = 140,
                Effect = "Hangs between the back windows",
                Description =
                    "A glowing pink pizza slice for the wall. Says \"we have taste\" " +
                    "while the actual pizza boxes say otherwise.",
            },
            new FlatUpgrade
            {
                Id = "tv",
                Title = "Big Telly + Console",
                Seller = "Dave's Pre-Loved Electronics",
                Price = 220,
                Effect = "Goes in front of the couch",
                Description =
                    "55 inches. One dead pixel, barely noticeable. Comes with a games console " +
                    "and a stack of games, two of which are in the right boxes.",
            },
            new FlatUpgrade
            {
                Id = "fish-tank",
                Title = "Fish Tank (Fish Included)",
                Seller = "Aquarius Pets",
                Price = 300,
                Effect = "Goes against the west wall",
                Description =
                    "A proper tank on a stand, with gravel, plants, a tiny castle and three fish. " +
                    "The fish have names. You don't know them. They don't know yours.",
            },
            new FlatUpgrade
            {
                Id = "bed",
                Title = "An Actual Bed",
                Seller = "SleepWell Furniture",
                Price = 380,
                Effect = "Replaces the floor mattress",
                Description =
                    "Wooden frame, headboard, fresh duvet and two pillows. " +
                    "Get off the floor. You're a business now.",
            },
            new FlatUpgrade
            {
                Id = "comfy-couch",
                Title = "Velvet Sofa",
                Seller = "SleepWell Furniture",
                Price = 480,
                Effect = "Replaces the old couch",
                Description =
                    "Teal velvet, rolled arms, brass feet and three plump cushions. " +
                    "No patches. No mystery stains. Yet.",
            },
        };

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return i;
            return -1;
        }
    }
}
