using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;

namespace KickOff.Editor
{
    /// <summary>
    /// Bakes the placeholder sprites, their atlas and the IBM Plex TMP font assets described in
    /// docs/art/STYLE.md. Safe to run again: files are overwritten and keep their GUIDs.
    /// </summary>
    public static partial class ArtKitGenerator
    {
        private const string PlaceholderDir = "Assets/_Project/Art/Placeholder";
        private const string SpriteDir = PlaceholderDir + "/Resources/Placeholder";
        private const string AtlasPath = PlaceholderDir + "/PlaceholderAtlas.spriteatlasv2";
        private const string FontDir = "Assets/_Project/Art/Fonts";
        private const string FontAssetDir = FontDir + "/Resources/Fonts";
        private const int PixelsPerUnit = 100;
        private const int CellSize = 100;

        private static readonly Color32 Ink = Hex(0x1c1c1c);
        private static readonly Color32 Paper = Hex(0xfafaf8);
        private static readonly Color32 Home = Hex(0xf59e0b);
        private static readonly Color32 Away = Hex(0x38bdf8);
        private static readonly Color32 PitchA = Hex(0x0f5132);
        private static readonly Color32 PitchB = Hex(0x125b39);
        private static readonly Color32 GoalMouth = Hex(0x0a3723);
        private static readonly Color32 Valid = Hex(0xbbf7d0);
        private static readonly Color32 Invalid = Hex(0xf87171);

        [MenuItem("KickOff/Art/Generate Placeholder Kit")]
        public static void Generate()
        {
            GenerateSprites();
            GenerateAtlas();
            GenerateFont("IBMPlexSans-Regular");
            GenerateFont("IBMPlexSans-SemiBold");
            GenerateFont("IBMPlexMono-Regular");
            AssetDatabase.SaveAssets();
            Debug.Log("ArtKitGenerator: done.");
        }

        private static void GenerateSprites()
        {
            Directory.CreateDirectory(SpriteDir);
            foreach (string name in SpriteNames)
                Save(name, Build(name), SpriteBorder(name));
        }

        private static readonly string[] SpriteNames =
        {
            "spr_square", "spr_pitch_a", "spr_pitch_b", "spr_goal_home", "spr_goal_away",
            "spr_piece_home", "spr_piece_home_keeper", "spr_piece_away", "spr_piece_away_keeper",
            "spr_ball", "spr_highlight_selected", "spr_highlight_valid", "spr_highlight_invalid",
            "spr_ui_panel", "spr_ui_button", "spr_ui_button_hover", "spr_ui_button_pressed",
            "spr_ui_button_disabled", "spr_ui_button_focus"
        };

        private static Canvas Build(string name)
        {
            // Home is a circle and Away a rounded square, so the teams differ without colour.
            Func<float, Shape> circle = inset => Circle(50, 50, 42 - inset);
            Func<float, Shape> square = inset => Box(50, 50, 38 - inset, 38 - inset, Mathf.Max(13 - inset, 3));
            switch (name)
            {
                case "spr_square": return new Canvas(CellSize).Fill(Box(50, 50, 50, 50, 0), Color.white);
                case "spr_pitch_a": return PitchTile(PitchA);
                case "spr_pitch_b": return PitchTile(PitchB);
                case "spr_goal_home": return GoalCell(Home, bottom: true);
                case "spr_goal_away": return GoalCell(Away, bottom: false);
                case "spr_piece_home": return Piece(circle, Home, keeper: false);
                case "spr_piece_home_keeper": return Piece(circle, Home, keeper: true);
                case "spr_piece_away": return Piece(square, Away, keeper: false);
                case "spr_piece_away_keeper": return Piece(square, Away, keeper: true);
                case "spr_ball": return Ball();
                case "spr_highlight_selected": return Selected();
                case "spr_highlight_valid": return ValidMove();
                case "spr_highlight_invalid": return InvalidMove();
                default: return UiSprite(name);
            }
        }

        private static Canvas PitchTile(Color32 grass)
        {
            // Mowing stripes and a little grain on the flat grass colour (mean preserved), then two
            // pixels of chalk on each side make a 4 px line between neighbouring cells.
            return new Canvas(CellSize)
                .Map((x, y) => GrassPixel(grass, x, y))
                .Fill(Subtract(Box(50, 50, 50, 50, 0), Box(50, 50, 48, 48, 0)), Alpha(Paper, 0.22f));
        }

        private static Canvas GoalCell(Color32 team, bool bottom)
        {
            var canvas = new Canvas(CellSize).Fill(Box(50, 50, 50, 50, 0), GoalMouth);

            // A net: diagonal cords 20 px apart with a knot at every crossing. Dense enough to read
            // as a mesh in greyscale, which no other cell has.
            for (int offset = -100; offset <= 100; offset += NetSpacing)
            {
                canvas.Fill(Line(offset, 0, offset + 100, 100, 1.2f), Alpha(Paper, 0.38f));
                canvas.Fill(Line(offset, 100, offset + 100, 0, 1.2f), Alpha(Paper, 0.38f));
            }

            for (int i = -100; i <= 200; i += NetSpacing)
            {
                for (int j = -100; j <= 200; j += NetSpacing)
                {
                    // Crossings of x - y = i and x + y = j.
                    float kx = (i + j) / 2f, ky = (j - i) / 2f;
                    if (kx > 2 && kx < 98 && ky > 2 && ky < 98)
                        canvas.Fill(Circle(kx, ky, 2.2f), Alpha(Paper, 0.6f));
                }
            }

            // Canvas y runs upward. A paper goal line and the team bar sit on the outer edge of the pitch.
            return canvas
                .Fill(Box(50, bottom ? 8 : 92, 50, 8, 0), Ink)
                .Fill(Box(50, bottom ? 6 : 94, 50, 6, 0), team)
                .Fill(Box(50, bottom ? 13 : 87, 50, 1.5f, 0), Alpha(Paper, 0.9f))
                .Fill(Subtract(Box(50, 50, 50, 50, 0), Box(50, 50, 48, 48, 0)), Alpha(Paper, 0.22f));
        }

        private static Canvas Piece(Func<float, Shape> shape, Color32 team, bool keeper)
        {
            var canvas = new Canvas(CellSize)
                .Fill(Offset(shape(0), 0, -4), Alpha(Ink, 0.35f))
                .Fill(shape(0), Ink)
                .Fill(shape(5), team);

            // A goalkeeper is a target: team rim, broad ink ring, team core with a paper dot.
            if (keeper)
                canvas.Fill(shape(13), Ink).Fill(shape(24), team).Fill(Circle(50, 50, 7), Paper);

            return canvas;
        }

        private static Canvas Ball()
        {
            // Ink outline, paper body, a soft shaded crescent low right, and a pentagon pattern.
            var canvas = new Canvas(48)
                .Fill(Circle(24, 24, 22.5f), Ink)
                .Fill(Circle(24, 24, 19.5f), Paper)
                .Fill(Subtract(Circle(24, 24, 19.5f), Circle(21, 27, 19.5f)), Alpha(Hex(0xc9c9c4), 0.75f));

            var pentagon = new Vector2[5];
            for (int i = 0; i < 5; i++)
            {
                float angle = (90 + 72 * i) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                pentagon[i] = new Vector2(24, 24) + direction * 8.5f;
                Vector2 rim = new Vector2(24, 24) + direction * 19;
                canvas.Fill(Line(pentagon[i].x, pentagon[i].y, rim.x, rim.y, 1.3f), Ink);
                canvas.Fill(Intersect(Circle(rim.x, rim.y, 5.5f), Circle(24, 24, 20.5f)), Ink);
            }

            return canvas.Fill(Polygon(pentagon), Ink);
        }

        private static Canvas Selected()
        {
            // Corner brackets leave the middle clear for the piece.
            Shape outer = Box(50, 50, 48, 48, 6);
            Shape ring = Subtract(outer, Box(50, 50, 40, 40, 2));
            Shape gaps = Union(Box(50, 50, 20, 60, 0), Box(50, 50, 60, 20, 0));
            Shape brackets = Subtract(ring, gaps);

            return new Canvas(CellSize)
                .Fill(Grow(brackets, 2), Ink)
                .Fill(brackets, Paper);
        }

        private static Canvas ValidMove()
        {
            return new Canvas(CellSize)
                .Fill(Box(50, 50, 46, 46, 8), Alpha(Valid, 0.22f))
                .Fill(Circle(50, 50, 17), Ink)
                .Fill(Circle(50, 50, 13), Valid);
        }

        private static Canvas InvalidMove()
        {
            Shape cross = Union(Line(30, 30, 70, 70, 6), Line(30, 70, 70, 30, 6));
            return new Canvas(CellSize)
                .Fill(Box(50, 50, 46, 46, 8), Alpha(Invalid, 0.22f))
                .Fill(Grow(cross, 4), Ink)
                .Fill(cross, Invalid);
        }

        private static void Save(string name, Canvas canvas, Vector4 border)
        {
            string path = $"{SpriteDir}/{name}.png";
            File.WriteAllBytes(path, canvas.ToPng());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spritePixelsPerUnit = PixelsPerUnit;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.filterMode = FilterMode.Bilinear;
            settings.wrapMode = TextureWrapMode.Clamp;
            settings.mipmapEnabled = false;
            settings.alphaIsTransparency = true;
            settings.sRGBTexture = true;
            settings.npotScale = TextureImporterNPOTScale.None;
            settings.spriteBorder = border;
            importer.SetTextureSettings(settings);
            importer.maxTextureSize = 128;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        private static void GenerateAtlas()
        {
            // Assigned only when needed: setting it rewrites the whole of EditorSettings.asset.
            if (EditorSettings.spritePackerMode != SpritePackerMode.SpriteAtlasV2)
                EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;

            var atlas = new SpriteAtlasAsset();
            atlas.Add(new[] { AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(SpriteDir) });
            SpriteAtlasAsset.Save(atlas, AtlasPath);
            AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(AtlasPath);
            importer.includeInBuild = true;
            importer.packingSettings = new SpriteAtlasPackingSettings
            {
                padding = 4,
                blockOffset = 1,
                enableRotation = false,
                enableTightPacking = false,
                enableAlphaDilation = true
            };
            importer.textureSettings = new SpriteAtlasTextureSettings
            {
                filterMode = FilterMode.Bilinear,
                generateMipMaps = false,
                sRGB = true
            };

            TextureImporterPlatformSettings platform = importer.GetPlatformSettings("DefaultTexturePlatform");
            platform.maxTextureSize = 2048;
            platform.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SetPlatformSettings(platform);
            importer.SaveAndReimport();
        }

        private static void GenerateFont(string name)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>($"{FontDir}/{name}.ttf");
            if (source == null)
                throw new FileNotFoundException($"Missing font {name}.ttf in {FontDir}.");

            Directory.CreateDirectory(FontAssetDir);
            string path = $"{FontAssetDir}/{name} SDF.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null)
            {
                Debug.Log($"ArtKitGenerator: {path} exists, delete it to rebuild.");
                return;
            }

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                source, 44, 5, GlyphRenderMode.SDFAA, 1024, 512, AtlasPopulationMode.Dynamic, false);
            if (!font.TryAddCharacters(CharacterSet(), out string missing, includeFontFeatures: true))
                throw new InvalidOperationException($"{name}: no room or no glyph for '{missing}'.");

            PruneFontFeatures(font);

            // Static: the atlas is baked now and the .ttf stays out of the build.
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            font.name = $"{name} SDF";
            font.atlasTextures[0].name = $"{name} Atlas";
            font.material.name = $"{name} Atlas Material";

            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
        }

        // Plex ships kerning for thousands of glyphs outside our set, which makes the asset ten
        // times larger. Keep the pairs we can draw; we have no combining marks to position.
        private static void PruneFontFeatures(TMP_FontAsset font)
        {
            var glyphs = font.glyphLookupTable;
            font.fontFeatureTable.glyphPairAdjustmentRecords.RemoveAll(pair =>
                !glyphs.ContainsKey(pair.firstAdjustmentRecord.glyphIndex) ||
                !glyphs.ContainsKey(pair.secondAdjustmentRecord.glyphIndex));
            font.fontFeatureTable.MarkToBaseAdjustmentRecords.Clear();
            font.fontFeatureTable.MarkToMarkAdjustmentRecords.Clear();
        }

        // Printable ASCII, Latin-1 (accented names) and the punctuation a HUD is likely to use.
        private static string CharacterSet()
        {
            var text = new System.Text.StringBuilder();
            for (char c = ' '; c <= '~'; c++)
                text.Append(c);
            for (char c = '\u00a0'; c <= '\u00ff'; c++)
            {
                if (c != '\u00ad')
                    text.Append(c);
            }

            return text.Append("\u2013\u2014\u2018\u2019\u201c\u201d\u2022\u2026\u2190\u2191\u2192\u2193\u2212").ToString();
        }

        private static Color32 Hex(int rgb) =>
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private static Color Alpha(Color colour, float alpha) => new Color(colour.r, colour.g, colour.b, alpha);

        // Shapes are signed distance functions in pixels: negative inside.
        internal delegate float Shape(float x, float y);

        private static Shape Circle(float cx, float cy, float radius) =>
            (x, y) => new Vector2(x - cx, y - cy).magnitude - radius;

        private static Shape Box(float cx, float cy, float halfWidth, float halfHeight, float radius) =>
            (x, y) =>
            {
                float dx = Mathf.Abs(x - cx) - halfWidth + radius;
                float dy = Mathf.Abs(y - cy) - halfHeight + radius;
                var outside = new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0));
                return outside.magnitude + Mathf.Min(Mathf.Max(dx, dy), 0) - radius;
            };

        private static Shape Line(float ax, float ay, float bx, float by, float halfWidth) =>
            (x, y) =>
            {
                var from = new Vector2(x - ax, y - ay);
                var along = new Vector2(bx - ax, by - ay);
                float t = Mathf.Clamp01(Vector2.Dot(from, along) / along.sqrMagnitude);
                return (from - along * t).magnitude - halfWidth;
            };

        // Convex, with vertices anticlockwise.
        private static Shape Polygon(Vector2[] vertices) =>
            (x, y) =>
            {
                float distance = float.MinValue;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector2 a = vertices[i];
                    Vector2 edge = vertices[(i + 1) % vertices.Length] - a;
                    var normal = new Vector2(edge.y, -edge.x).normalized;
                    distance = Mathf.Max(distance, Vector2.Dot(new Vector2(x, y) - a, normal));
                }

                return distance;
            };

        private static Shape Union(Shape a, Shape b) => (x, y) => Mathf.Min(a(x, y), b(x, y));

        private static Shape Intersect(Shape a, Shape b) => (x, y) => Mathf.Max(a(x, y), b(x, y));

        private static Shape Subtract(Shape a, Shape b) => (x, y) => Mathf.Max(a(x, y), -b(x, y));

        private static Shape Grow(Shape a, float by) => (x, y) => a(x, y) - by;

        private static Shape Offset(Shape a, float dx, float dy) => (x, y) => a(x - dx, y - dy);

        /// <summary>A square RGBA image, origin bottom left, painted back to front.</summary>
        internal sealed class Canvas
        {
            private readonly int _size;
            private readonly Color[] _pixels;

            public Canvas(int size)
            {
                _size = size;
                _pixels = new Color[size * size];
            }

            public Canvas Fill(Shape shape, Color colour)
            {
                for (int y = 0; y < _size; y++)
                {
                    for (int x = 0; x < _size; x++)
                    {
                        // One pixel of anti-aliasing across the edge.
                        float alpha = colour.a * Mathf.Clamp01(0.5f - shape(x + 0.5f, y + 0.5f));
                        if (alpha <= 0)
                            continue;

                        Color under = _pixels[y * _size + x];
                        float outAlpha = alpha + under.a * (1 - alpha);
                        Color result = (colour * alpha + under * (under.a * (1 - alpha))) / outAlpha;
                        result.a = outAlpha;
                        _pixels[y * _size + x] = result;
                    }
                }

                return this;
            }

            public int Size => _size;

            /// <summary>Replaces every pixel with <c>pixel(x, y)</c>.</summary>
            public Canvas Map(Func<int, int, Color32> pixel)
            {
                for (int y = 0; y < _size; y++)
                {
                    for (int x = 0; x < _size; x++)
                        _pixels[y * _size + x] = pixel(x, y);
                }

                return this;
            }

            public Color32[] ToColors32()
            {
                var result = new Color32[_pixels.Length];
                for (int i = 0; i < result.Length; i++)
                    result[i] = _pixels[i];
                return result;
            }

            public byte[] ToPng()
            {
                var texture = new Texture2D(_size, _size, TextureFormat.RGBA32, false);
                texture.SetPixels(_pixels);
                byte[] png = texture.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(texture);
                return png;
            }
        }
    }
}
