using System.IO;
using UnityEditor;
using UnityEngine;

namespace Freelancer.EditorTools
{
    /// <summary>
    /// Painted-in floorboards for the flat: a tiling texture of four boards (each 18 cm wide) with
    /// staggered joints, a little colour variation from board to board, faint grain and dark gaps.
    /// Generated once into Art/Textures; the material tiles it so a board stays 18 cm wide.
    /// </summary>
    static class FloorboardTexture
    {
        const string TexturePath = SetupUtil.Root + "/Art/Textures/T_Floorboards.png";
        const int W = 1024, H = 256, Boards = 4;
        /// <summary>One tile of the texture covers this much floor (along the boards, across them).</summary>
        public static readonly Vector2 TileSize = new(2.4f, Boards * 0.18f);

        /// <summary>The floorboard material, tiled for a floor <paramref name="size"/> metres across (x, z).</summary>
        public static Material Material(Vector2 size)
        {
            var mat = SetupUtil.Mat("Floorboards", Color.white, 0.22f);
            mat.SetTexture("_BaseMap", Texture());
            var tiling = new Vector2(size.x / TileSize.x, size.y / TileSize.y);
            mat.SetTextureScale("_BaseMap", tiling);
            mat.mainTextureScale = tiling;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Texture2D Texture()
        {
            if (!File.Exists(TexturePath))
            {
                SetupUtil.EnsureFolder(Path.GetDirectoryName(TexturePath).Replace('\\', '/'));
                File.WriteAllBytes(TexturePath, Paint().EncodeToPNG());
                AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.anisoLevel = 4;
                importer.sRGBTexture = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }

        static Texture2D Paint()
        {
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var px = new Color[W * H];
            var baseColour = Color.Lerp(Palette.Floor, new Color(0.62f, 0.5f, 0.4f), 0.25f); // a touch less orange
            var rng = new System.Random(7);
            int boardH = H / Boards;
            for (int b = 0; b < Boards; b++)
            {
                // Each board row has two joints, staggered against its neighbours.
                float j1 = (0.13f + b * 0.29f) % 1f, j2 = (j1 + 0.5f + (float)rng.NextDouble() * 0.1f) % 1f;
                var shades = new float[2];
                for (int i = 0; i < shades.Length; i++) shades[i] = 0.93f + (float)rng.NextDouble() * 0.11f;
                float warm = (float)rng.NextDouble() * 0.02f;
                for (int y = b * boardH; y < (b + 1) * boardH; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W;
                    // Two boards per row: the one past the last joint carries on into the next tile.
                    int segment = Between(u, j1, j2) ? 1 : 0;
                    float shade = shades[segment];
                    // Grain: long soft streaks along the board.
                    float v = (y - b * boardH) / (float)boardH;
                    float grain = Mathf.Sin(v * 40f + Mathf.Sin(u * 12.566f + b * 3f) * 2.5f + segment * 5f) * 0.035f
                                  + Mathf.Sin(v * 97f + u * 6.283f) * 0.015f;
                    var c = baseColour * (shade + grain);
                    c.r += warm;
                    // Gaps: between boards, and at the joints.
                    bool gapY = y - b * boardH < 2;
                    bool gapX = Near(u, j1) || Near(u, j2);
                    if (gapY || gapX) c *= 0.62f;
                    else if (y - b * boardH < 4 || y - b * boardH > boardH - 3) c *= 0.93f; // worn edges
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static bool Between(float u, float a, float b) => a < b ? u >= a && u < b : u >= a || u < b;
        static bool Near(float u, float j) => Mathf.Abs(Mathf.DeltaAngle(u * 360f, j * 360f)) < 360f * 1.5f / W;
    }
}
