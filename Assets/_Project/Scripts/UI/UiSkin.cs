using UnityEngine;
using UnityEngine.UI;

namespace KickOff.UI
{
    /// <summary>
    /// The 9-sliced panel and button sprites (docs/art/STYLE.md "UI skin"), loaded from Resources.
    /// Sprites are pre-coloured, so images using them stay white. Falls back to the flat colours the
    /// views already had when a sprite is missing, so a bad import never blanks the UI.
    /// </summary>
    internal static class UiSkin
    {
        // The sprites have 24 px corners at 100 PPU; halving the multiplier doubles them on the
        // 1920 x 1080 reference canvas so the corners read at button size.
        private const float CornerScale = 0.5f;

        internal static bool ApplyPanel(Image image, float cornerScale = CornerScale)
        {
            Sprite panel = Load("spr_ui_panel");
            if (panel == null)
                return false;

            Slice(image, panel, cornerScale);
            return true;
        }

        /// <summary>Sets how big the 24 px corners draw; larger is smaller and squarer (see HudLayout.CornerMultiplier).</summary>
        internal static void SetCornerScale(Image image, float cornerScale)
        {
            if (image != null && image.sprite != null)
                image.pixelsPerUnitMultiplier = cornerScale;
        }

        /// <summary>
        /// Swaps sprites per state instead of tinting, so hover, pressed, disabled and focus differ
        /// by shape (double edge, sunk frame, dashed hatch, outer ring) as well as colour.
        /// </summary>
        internal static bool ApplyButton(Button button, Image image, float cornerScale = CornerScale)
        {
            Sprite normal = Load("spr_ui_button");
            if (normal == null)
                return false;

            Slice(image, normal, cornerScale);
            image.color = Color.white;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = Load("spr_ui_button_hover") ?? normal,
                pressedSprite = Load("spr_ui_button_pressed") ?? normal,
                selectedSprite = Load("spr_ui_button_focus") ?? normal,
                disabledSprite = Load("spr_ui_button_disabled") ?? normal
            };
            return true;
        }

        private static void Slice(Image image, Sprite sprite, float cornerScale)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = cornerScale;
            image.color = Color.white;
        }

        private static Sprite Load(string name) => Resources.Load<Sprite>("Placeholder/" + name);
    }
}
