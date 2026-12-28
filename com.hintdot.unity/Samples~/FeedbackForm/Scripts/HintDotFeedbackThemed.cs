using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// Gives the image or text beside it its place in the theme. Put it on anything you add to the form, or remove it
    /// from what should keep a look of its own.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Graphic))]
    public sealed class HintDotFeedbackThemed : MonoBehaviour
    {
        [SerializeField]
        private HintDotFeedbackColor color = HintDotFeedbackColor.Text;

        [SerializeField]
        private HintDotFeedbackShape shape = HintDotFeedbackShape.Own;

        /// <summary>The role whose colour it wears. Set it through <see cref="HintDotFeedbackThemeApplier.Recolor"/>.</summary>
        public HintDotFeedbackColor Color
        {
            get => color;
            internal set => color = value;
        }

        /// <summary>Takes the theme's colour, sprite and font.</summary>
        public void Apply(HintDotFeedbackTheme theme)
        {
            /* Only what differs: in the Editor a write marks the scene's copy as changed. */
            Graphic graphic = GetComponent<Graphic>();
            Color wanted = theme.ColorOf(color);
            if (graphic.color != wanted)
            {
                graphic.color = wanted;
            }

            Sprite sprite = theme.SpriteOf(shape);
            if (sprite != null && graphic is Image image && image.sprite != sprite)
            {
                image.sprite = sprite;
            }

            if (theme.Font != null && graphic is TMP_Text text && text.font != theme.Font)
            {
                text.font = theme.Font;
            }
        }
    }
}
