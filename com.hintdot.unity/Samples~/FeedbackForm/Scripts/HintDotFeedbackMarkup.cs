using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// The screenshot over the whole screen, where the player saw it, to draw on: a pen, a box that hides a part, Undo,
    /// Clear and Done. The form opens it. It needs a mouse or a finger: a gamepad reaches the buttons only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HintDotFeedbackMarkup : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler,
        IDragHandler, IPointerUpHandler
    {
        [SerializeField]
        private RawImage picture = null;
        [SerializeField]
        private AspectRatioFitter pictureFitter = null;
        [SerializeField]
        [Tooltip("Shows the box while it is dragged. A child of the picture.")]
        private RectTransform draggedBox = null;
        [SerializeField]
        private Toggle pen = null;
        [SerializeField]
        private Toggle hide = null;
        [SerializeField]
        private Button undo = null;
        [SerializeField]
        private Button clear = null;
        [SerializeField]
        private Button done = null;

        [Header("Marks")]
        [SerializeField]
        private Color32 penColor = new Color32(230, 40, 40, 255);
        [SerializeField]
        private Color32 hideColor = new Color32(0, 0, 0, 255);
        [SerializeField]
        [Tooltip("The pen's width on the canvas.")]
        private float penWidth = 4f;
        [SerializeField]
        [Tooltip("Its width on a phone or a tablet, for a finger.")]
        private float penWidthMobile = 8f;

        private const int NoPointer = int.MinValue;

        private HintDotScreenshotMarkup markup;
        private int pointer = NoPointer;
        private bool hiding;
        private Vector2 dragStart;

        internal event Action Finished;

        /* The picture with the player's marks, null before the editor was opened for this picture. */
        internal Texture2D Picture => markup?.Texture;

        internal bool HasMarks => markup != null && markup.MarkCount > 0;

        internal Component FirstControl => pen != null ? (Component)pen : done;

        /* Shows the editor over a copy of `preview`, with the marks made before. False when it cannot be read. */
        internal bool Open(Texture2D preview)
        {
            markup = markup ?? HintDotScreenshotMarkup.Create(preview);
            if (markup == null || picture == null)
            {
                return false;
            }

            picture.texture = markup.Texture;
            if (pictureFitter != null)
            {
                pictureFitter.aspectRatio = (float)markup.Texture.width / markup.Texture.height;
            }

            gameObject.SetActive(true);
            ShowButtons();
            return true;
        }

        /* Drops the picture and its marks. */
        internal void Discard()
        {
            EndDrag();
            if (picture != null)
            {
                picture.texture = null;
            }

            markup?.Dispose();
            markup = null;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (markup == null || pointer != NoPointer || e.button != PointerEventData.InputButton.Left
                || !ToLocal(e, out Vector2 at) || !picture.rectTransform.rect.Contains(at))
            {
                return;
            }

            pointer = e.pointerId;
            hiding = hide != null && hide.isOn;
            dragStart = at;
            if (hiding)
            {
                ShowDraggedBox(at);
            }
            else if (ToPicture(at, out Vector2 start))
            {
                float width = Application.isMobilePlatform ? penWidthMobile : penWidth;
                markup.StartLine(start, HintDotScreenshotMarkup.ToPictureLength(width, ShownAt, markup.Texture), penColor);
            }
        }

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            /* A short stroke counts too. */
            e.useDragThreshold = false;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer || !ToLocal(e, out Vector2 at))
            {
                return;
            }

            if (hiding)
            {
                ShowDraggedBox(at);
            }
            else if (ToPicture(at, out Vector2 to))
            {
                markup.ContinueLine(to);
            }
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointer)
            {
                return;
            }

            if (hiding && ToLocal(e, out Vector2 at) && ToPicture(dragStart, out Vector2 corner)
                && ToPicture(at, out Vector2 opposite))
            {
                markup.AddBox(corner, opposite, hideColor);
            }

            EndDrag();
            ShowButtons();
        }

        private void Awake()
        {
            Listen(undo, () =>
            {
                markup?.Undo();
                ShowButtons();
            });
            Listen(clear, () =>
            {
                markup?.Clear();
                ShowButtons();
            });
            Listen(done, () => Finished?.Invoke());
        }

        private static void Listen(Button button, UnityEngine.Events.UnityAction pressed)
        {
            if (button != null)
            {
                button.onClick.AddListener(pressed);
            }
        }

        private void LateUpdate()
        {
            /* Once a frame, however many points came. */
            markup?.Apply();
        }

        private void OnDisable()
        {
            markup?.Apply();
            EndDrag();
        }

        private void EndDrag()
        {
            pointer = NoPointer;
            if (draggedBox != null)
            {
                draggedBox.gameObject.SetActive(false);
            }
        }

        private void ShowButtons()
        {
            if (undo != null)
            {
                undo.interactable = HasMarks;
            }

            if (clear != null)
            {
                clear.interactable = HasMarks;
            }
        }

        private void ShowDraggedBox(Vector2 to)
        {
            if (draggedBox == null)
            {
                return;
            }

            to = Clamp(to);
            draggedBox.gameObject.SetActive(true);
            draggedBox.localPosition = (dragStart + to) / 2f;
            draggedBox.sizeDelta = new Vector2(Mathf.Abs(to.x - dragStart.x), Mathf.Abs(to.y - dragStart.y));
        }

        private Rect ShownAt => new Rect(Vector2.zero, picture.rectTransform.rect.size);

        private bool ToLocal(PointerEventData e, out Vector2 at)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(picture.rectTransform, e.position,
                e.pressEventCamera, out at);
        }

        /* Points past the picture's edge are held to it: a stroke that leaves the picture runs along its edge. */
        private Vector2 Clamp(Vector2 at)
        {
            Rect rect = picture.rectTransform.rect;
            return new Vector2(Mathf.Clamp(at.x, rect.xMin, rect.xMax), Mathf.Clamp(at.y, rect.yMin, rect.yMax));
        }

        /* The SDK takes points with y running down from the picture's top left. A rectangle's y runs up. */
        private bool ToPicture(Vector2 local, out Vector2 point)
        {
            Rect rect = picture.rectTransform.rect;
            Vector2 at = Clamp(local);
            var gui = new Vector2(Mathf.Clamp(at.x - rect.xMin, 0f, rect.width), Mathf.Clamp(rect.yMax - at.y, 0f, rect.height));
            return HintDotScreenshotMarkup.ToPicture(gui, ShownAt, markup.Texture, out point);
        }
    }
}
