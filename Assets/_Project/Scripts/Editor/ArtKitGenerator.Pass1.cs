using System;
using System.Collections.Generic;
using UnityEngine;

namespace KickOff.Editor
{
    // KO-030 first art pass: grass texture, the goal net, and the 9-sliced UI skin. Everything here
    // is pixels from code. The public members are the seam the EditMode tests use, so they check
    // the same buffers that get written to the PNGs.
    public static partial class ArtKitGenerator
    {
        private const int NetSpacing = 20;
        private const int UiSize = 64;

        /// <summary>Corner size of the skin sprites in source pixels, equal on all four sides.</summary>
        public const int UiBorder = 24;

        /// <summary>Every sprite this generator writes, in a stable order.</summary>
        public static IReadOnlyList<string> SpriteNameList => SpriteNames;

        /// <summary>The RGBA pixels of a sprite, origin bottom left, row by row.</summary>
        public static Color32[] BuildPixels(string spriteName) => Build(spriteName).ToColors32();

        /// <summary>Width and height in pixels of a sprite (all are square).</summary>
        public static int PixelSize(string spriteName) => Build(spriteName).Size;

        /// <summary>9-slice border (left, bottom, right, top) in pixels; zero for sprites that are not sliced.</summary>
        public static Vector4 SpriteBorder(string spriteName) =>
            spriteName.StartsWith("spr_ui_") ? new Vector4(UiBorder, UiBorder, UiBorder, UiBorder) : Vector4.zero;

        /// <summary>
        /// Grass: horizontal mowing bands 25 px tall (+/- 2, 4, 2 on R, G, B) and one level of grain.
        /// The bands and grain average to zero, so a cell's mean colour stays the palette colour.
        /// </summary>
        public static Color32 GrassPixel(Color32 grass, int x, int y)
        {
            int band = (y / 25) % 2 == 0 ? 1 : -1;
            int grain = (int)(Hash(x, y) % 3u) - 1;
            return new Color32(
                Clamp(grass.r + band * 2 + grain),
                Clamp(grass.g + band * 4 + grain),
                Clamp(grass.b + band * 2 + grain),
                255);
        }

        private static byte Clamp(int value) => (byte)Mathf.Clamp(value, 0, 255);

        private static uint Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
                return h;
            }
        }

        private static Canvas UiSprite(string name)
        {
            Shape outer = Box(32, 32, 32, 32, 14);
            Shape face = Box(32, 32, 29, 29, 11);
            var canvas = new Canvas(UiSize);

            switch (name)
            {
                case "spr_ui_panel":
                    return canvas
                        .Fill(outer, Alpha(Ink, 0.92f))
                        .Fill(Subtract(outer, Box(32, 32, 30, 30, 12)), Alpha(Paper, 0.4f))
                        .Fill(Subtract(Box(32, 32, 26, 26, 9), Box(32, 32, 25, 25, 8)), Alpha(Paper, 0.12f));

                case "spr_ui_button":
                    // Gold with a lit top edge and a shaded bottom edge.
                    return canvas
                        .Fill(outer, Ink)
                        .Fill(face, Home)
                        .Fill(Subtract(face, Offset(face, 0, 3)), Alpha(Ink, 0.28f))
                        .Fill(Subtract(face, Offset(face, 0, -3)), Alpha(Paper, 0.5f));

                case "spr_ui_button_hover":
                    // Paper with an inner gold ring: a double edge, not just a lighter fill.
                    return canvas
                        .Fill(outer, Ink)
                        .Fill(face, Paper)
                        .Fill(Subtract(Box(32, 32, 25, 25, 8), Box(32, 32, 21, 21, 4)), Home);

                case "spr_ui_button_pressed":
                    // Gold sunk behind a thick ink frame with a shadow on the top edge.
                    Shape well = Box(32, 32, 22, 22, 6);
                    return canvas
                        .Fill(outer, Ink)
                        .Fill(well, Home)
                        .Fill(Subtract(well, Offset(well, 0, -4)), Alpha(Ink, 0.4f));

                case "spr_ui_button_disabled":
                    // Grey with a diagonal hatch and a dashed paper edge.
                    Shape dashes = (x, y) => (int)((x + y) / 6f) % 2 == 0 ? -1f : 1f;
                    return canvas
                        .Fill(outer, Ink)
                        .Fill(face, Hex(0x6b6b66))
                        .Fill(Intersect(face, (x, y) => (int)((x + y) / 5f) % 2 == 0 ? -1f : 1f), Alpha(Ink, 0.18f))
                        .Fill(Intersect(Subtract(outer, Box(32, 32, 30, 30, 12)), dashes), Alpha(Paper, 0.85f));

                case "spr_ui_button_focus":
                    // Focus ring: paper outside, ink, then the gold face. Visible against any background.
                    return canvas
                        .Fill(outer, Paper)
                        .Fill(Box(32, 32, 29, 29, 11), Ink)
                        .Fill(Box(32, 32, 26, 26, 8), Home)
                        .Fill(Subtract(Box(32, 32, 26, 26, 8), Offset(Box(32, 32, 26, 26, 8), 0, 3)), Alpha(Ink, 0.28f));

                default:
                    throw new ArgumentException($"Unknown sprite {name}.", nameof(name));
            }
        }
    }
}
