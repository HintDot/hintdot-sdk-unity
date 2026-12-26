using UnityEngine;

namespace HintDotSdk.Samples
{
    /// <summary>Keeps its rectangle inside the screen's safe area: off a phone's notch and home bar.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class HintDotFeedbackSafeArea : MonoBehaviour
    {
        private Rect applied;
        private Vector2Int screen;

        private void OnEnable()
        {
            Fit();
        }

        private void Update()
        {
            Fit();
        }

        private void Fit()
        {
            Rect safe = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if ((safe == applied && size == screen) || size.x <= 0 || size.y <= 0)
            {
                return;
            }

            applied = safe;
            screen = size;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
            rect.anchorMax = new Vector2(safe.xMax / size.x, safe.yMax / size.y);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
