using UnityEngine;

namespace Freelancer
{
    /// <summary>
    /// How a background person looks beyond their shirt colour: hair style, hair colour and outfit
    /// (casual, suit or dress). One number ("variant") encodes all three, so scenery people can be
    /// fixed at build time and bar guests can pick theirs from their random look byte.
    /// </summary>
    public static class NpcStyle
    {
        public const int HairStyles = 5;   // Short, Bob, Ponytail, Curly, Bald
        public const int Bald = 4;
        public const int Outfits = 3;      // Casual, Suit, Dress
        public const int Casual = 0, Suit = 1, Dress = 2;
        public const int Count = HairStyles * 5 * Outfits;

        /// <summary>Build every option into the object and let the runtime choose (bar guests).</summary>
        public const int KeepAll = -1;

        public static readonly string[] HairNames = { "Short", "Bob", "Ponytail", "Curly", "Bald" };
        public static readonly string[] HairColorNames = { "Black", "Brown", "Blond", "Ginger", "Grey" };
        public static readonly Color[] HairColors =
        {
            new(0.12f, 0.1f, 0.09f), new(0.32f, 0.2f, 0.12f), new(0.86f, 0.68f, 0.36f), new(0.76f, 0.36f, 0.15f), new(0.72f, 0.72f, 0.74f),
        };

        public static int Variant(int hair, int hairColor, int outfit) =>
            Mathf.Clamp(hair, 0, HairStyles - 1) + HairStyles * (Mathf.Clamp(hairColor, 0, 4) + 5 * Mathf.Clamp(outfit, 0, Outfits - 1));

        public static void Pick(int variant, out int hair, out int hairColor, out int outfit)
        {
            int v = ((variant % Count) + Count) % Count;
            hair = v % HairStyles;
            hairColor = v / HairStyles % 5;
            outfit = v / (HairStyles * 5);
        }

        /// <summary>A variant from a bar guest's look byte (spread out, so outfit and hair don't follow the shirt colour).</summary>
        public static int FromLook(byte look) => (look * 97 + 13) % Count;

        /// <summary>Which outfits a style-dependent part shows in (bit per outfit).</summary>
        public static bool ShowsIn(int mask, int outfit) => (mask & (1 << outfit)) != 0;
    }
}
