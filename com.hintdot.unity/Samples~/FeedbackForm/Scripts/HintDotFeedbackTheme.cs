using System;
using TMPro;
using UnityEngine;

namespace HintDotSdk.Samples
{
    /// <summary>What a colour of <see cref="HintDotFeedbackTheme"/> is for.</summary>
    public enum HintDotFeedbackColor
    {
        Backdrop,
        Panel,
        Field,
        Text,
        MutedText,
        Accent,
        OnAccent,
        Border,
        Error
    }

    /// <summary>Which sprite of <see cref="HintDotFeedbackTheme"/> an image wears.</summary>
    public enum HintDotFeedbackShape
    {
        /// <summary>The image keeps its own sprite.</summary>
        Own,
        Panel,
        PanelBorder,
        Control,
        ControlBorder
    }

    /// <summary>
    /// The look of the feedback form in one asset: a colour per role, the font and the sprites. Change it, or duplicate
    /// it and set the copy on the form's <see cref="HintDotFeedbackThemeApplier"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "HintDot/Feedback Theme", fileName = "HintDotFeedbackTheme")]
    public sealed class HintDotFeedbackTheme : ScriptableObject
    {
        [Header("Colours")]
        [Tooltip("Over the game, behind the window.")]
        public Color Backdrop = new Color32(0, 0, 0, 160);
        [Tooltip("The window.")]
        public Color Panel = new Color32(32, 33, 36, 255);
        [Tooltip("The text field, the checks and the quiet buttons.")]
        public Color Field = new Color32(46, 48, 52, 255);
        public Color Text = new Color32(238, 238, 240, 255);
        [Tooltip("Hints, the counter and the field's placeholder.")]
        public Color MutedText = new Color32(166, 169, 176, 255);
        [Tooltip("The Send button, the chosen category, the ticks and the focus ring.")]
        public Color Accent = new Color32(214, 217, 222, 255);
        [Tooltip("Text on the accent colour.")]
        public Color OnAccent = new Color32(24, 25, 28, 255);
        public Color Border = new Color32(78, 81, 88, 255);
        public Color Error = new Color32(255, 128, 120, 255);

        [Header("Font")]
        [Tooltip("Empty: the font set in the prefab. Give it fallback fonts for the languages your players write in.")]
        public TMP_FontAsset Font;

        [Header("Sprites, white and 9-sliced")]
        public Sprite PanelSprite;
        public Sprite PanelBorderSprite;
        public Sprite ControlSprite;
        public Sprite ControlBorderSprite;

        /// <summary>Raised in the Editor when the asset is changed in the Inspector.</summary>
        public event Action Changed;

        /// <summary>The colour of a role.</summary>
        public Color ColorOf(HintDotFeedbackColor role)
        {
            switch (role)
            {
                case HintDotFeedbackColor.Backdrop: return Backdrop;
                case HintDotFeedbackColor.Panel: return Panel;
                case HintDotFeedbackColor.Field: return Field;
                case HintDotFeedbackColor.MutedText: return MutedText;
                case HintDotFeedbackColor.Accent: return Accent;
                case HintDotFeedbackColor.OnAccent: return OnAccent;
                case HintDotFeedbackColor.Border: return Border;
                case HintDotFeedbackColor.Error: return Error;
                default: return Text;
            }
        }

        /// <summary>The sprite of a shape, <c>null</c> for <see cref="HintDotFeedbackShape.Own"/>.</summary>
        public Sprite SpriteOf(HintDotFeedbackShape shape)
        {
            switch (shape)
            {
                case HintDotFeedbackShape.Panel: return PanelSprite;
                case HintDotFeedbackShape.PanelBorder: return PanelBorderSprite;
                case HintDotFeedbackShape.Control: return ControlSprite;
                case HintDotFeedbackShape.ControlBorder: return ControlBorderSprite;
                default: return null;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            /* Not at once: a sprite cannot be swapped on an image inside OnValidate. */
            UnityEditor.EditorApplication.delayCall += () => Changed?.Invoke();
        }
#endif
    }
}
