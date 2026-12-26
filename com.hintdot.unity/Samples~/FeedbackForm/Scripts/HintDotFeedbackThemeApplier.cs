using TMPro;
using UnityEngine;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// Paints every <see cref="HintDotFeedbackThemed"/> under it with one theme, in the Editor too: open the prefab,
    /// change the theme asset and see the result at once.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class HintDotFeedbackThemeApplier : MonoBehaviour
    {
        private const float SelectionAlpha = 0.4f;

        [SerializeField]
        private HintDotFeedbackTheme theme = null;

        private HintDotFeedbackTheme listenedTo;

        /// <summary>The theme in use. A new one is painted at once. <c>null</c> leaves the form as it is.</summary>
        public HintDotFeedbackTheme Theme
        {
            get => theme;
            set
            {
                theme = value;
                Listen(isActiveAndEnabled ? theme : null);
                Apply();
            }
        }

        /// <summary>Paints the form with the theme.</summary>
        public void Apply()
        {
            if (theme == null)
            {
                return;
            }

            foreach (HintDotFeedbackThemed themed in GetComponentsInChildren<HintDotFeedbackThemed>(true))
            {
                themed.Apply(theme);
            }

            Color selection = theme.Accent;
            selection.a = SelectionAlpha;
            foreach (TMP_InputField field in GetComponentsInChildren<TMP_InputField>(true))
            {
                if (field.selectionColor != selection)
                {
                    field.selectionColor = selection;
                }
            }
        }

        /// <summary>Moves one element to another role, as a chosen category takes the accent. Null is ignored.</summary>
        public void Recolor(HintDotFeedbackThemed themed, HintDotFeedbackColor color)
        {
            if (themed == null)
            {
                return;
            }

            themed.Color = color;
            if (theme != null)
            {
                themed.Apply(theme);
            }
        }

        private void OnEnable()
        {
            Listen(theme);
            Apply();
        }

        private void OnDisable()
        {
            Listen(null);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            /* Another theme set in the Inspector. */
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null && isActiveAndEnabled)
                {
                    Listen(theme);
                    Apply();
                }
            };
        }
#endif

        private void Listen(HintDotFeedbackTheme to)
        {
            if (listenedTo == to)
            {
                return;
            }

            if (listenedTo != null)
            {
                listenedTo.Changed -= Apply;
            }

            listenedTo = to;
            if (listenedTo != null)
            {
                listenedTo.Changed += Apply;
            }
        }
    }
}
