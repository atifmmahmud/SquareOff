using NUnit.Framework;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace KickOff.Tests.EditMode
{
    /// <summary>The runtime paths that docs/art/STYLE.md promises to views and UI.</summary>
    public class ArtKitTests
    {
        [TestCase("spr_square", 100)]
        [TestCase("spr_pitch_a", 100)]
        [TestCase("spr_pitch_b", 100)]
        [TestCase("spr_goal_home", 100)]
        [TestCase("spr_goal_away", 100)]
        [TestCase("spr_piece_home", 100)]
        [TestCase("spr_piece_home_keeper", 100)]
        [TestCase("spr_piece_away", 100)]
        [TestCase("spr_piece_away_keeper", 100)]
        [TestCase("spr_ball", 48)]
        [TestCase("spr_highlight_selected", 100)]
        [TestCase("spr_highlight_valid", 100)]
        [TestCase("spr_highlight_invalid", 100)]
        public void PlaceholderSpriteLoadsAt100PixelsPerUnit(string name, int size)
        {
            var sprite = Resources.Load<Sprite>("Placeholder/" + name);

            Assert.That(sprite, Is.Not.Null);
            Assert.That(sprite.pixelsPerUnit, Is.EqualTo(100f));
            Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(size, size)));
            Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Bilinear));
        }

        [Test]
        public void AtlasHoldsEveryPlaceholderSprite()
        {
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(
                "Assets/_Project/Art/Placeholder/PlaceholderAtlas.spriteatlasv2");
            SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);

            Assert.That(atlas.spriteCount, Is.EqualTo(Resources.LoadAll<Sprite>("Placeholder").Length));
        }

        [TestCase("IBMPlexSans-Regular SDF")]
        [TestCase("IBMPlexSans-SemiBold SDF")]
        [TestCase("IBMPlexMono-Regular SDF")]
        public void BrandFontLoadsWithItsAtlasAndMaterial(string name)
        {
            // Loaded as Object so the test assembly needs no TextMeshPro reference.
            Object font = Resources.Load("Fonts/" + name);

            Assert.That(font, Is.Not.Null);
            Assert.That(font.GetType().Name, Is.EqualTo("TMP_FontAsset"));
            Assert.That(Resources.LoadAll<Texture2D>("Fonts/" + name), Is.Not.Empty);
            Assert.That(Resources.LoadAll<Material>("Fonts/" + name), Is.Not.Empty);
        }
    }
}
