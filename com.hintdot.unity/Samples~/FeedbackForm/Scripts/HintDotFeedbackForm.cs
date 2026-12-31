using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using HintDotSdk.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// The feedback window: put the prefab into a scene and call <see cref="Open()"/>, or wire it to a button's OnClick.
    /// It takes the screenshot and the save before it shows, and sends with <see cref="HintDot.SendFeedback"/>. The SDK
    /// must be started. A control or a label your layout does not have may be left empty, but not a part or the message.
    /// </summary>
    /// <remarks>
    /// Stop your game's own controls between <see cref="Opened"/> and <see cref="Closed"/>, or typing moves the
    /// character. It works with <c>Time.timeScale</c> at 0.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed class HintDotFeedbackForm : MonoBehaviour
    {
        /* The picture takes a few frames. A device that never answers does not keep the player waiting longer. */
        private const float CaptureTimeoutSec = 1f;

        /* What CaptureFeedbackSave has said so far, beside a size. */
        private const long SaveMissing = -1;
        private const long SaveTaking = -2;

        [Header("Behaviour")]
        [SerializeField]
        private HintDotFeedbackTexts texts = null;
        [SerializeField]
        [Tooltip("Shows and unlocks the cursor while the window is open, then puts it back.")]
        private bool freeCursor = true;
        [SerializeField]
        [Tooltip("How long the thank-you stays, in seconds. 0: until the player closes it.")]
        private float thanksSeconds = 3f;
        [SerializeField]
        [Tooltip("The window is on screen: stop the game's controls, pause if you like.")]
        private UnityEvent opened = new UnityEvent();
        [SerializeField]
        [Tooltip("The window is gone: give the controls back.")]
        private UnityEvent closed = new UnityEvent();

        [Header("Parts, all needed")]
        [SerializeField]
        private HintDotFeedbackThemeApplier themeApplier = null;
        [SerializeField]
        private GameObject window = null;
        [SerializeField]
        private GameObject thanks = null;
        [SerializeField]
        private HintDotFeedbackMarkup markup = null;

        [Header("Controls")]
        [SerializeField]
        private Toggle bug = null;
        [SerializeField]
        private Toggle idea = null;
        [SerializeField]
        private Toggle other = null;
        [SerializeField]
        private TMP_InputField message = null;
        [SerializeField]
        private GameObject screenshotRow = null;
        [SerializeField]
        private Toggle attachScreenshot = null;
        [SerializeField]
        private RawImage thumbnail = null;
        [SerializeField]
        private Button thumbnailButton = null;
        [SerializeField]
        private Button markUp = null;
        [SerializeField]
        private GameObject saveRow = null;
        [SerializeField]
        private Toggle attachSave = null;
        [SerializeField]
        private Toggle attachDetails = null;
        [SerializeField]
        private Button send = null;
        [SerializeField]
        private Button cancel = null;
        [SerializeField]
        private Button closeThanks = null;

        [Header("Labels")]
        [SerializeField]
        private Labels labels = new Labels();

        private HintDotFeedbackInput input;
        private IDictionary<string, object> props;
        private Texture2D preview;
        private long saveSize = SaveMissing;
        private bool captured;

        /* Counts the openings: a picture or a save that arrives after its window closed is dropped. */
        private int opening;

        /// <summary>From <see cref="Open()"/> until the window, or its thank-you, is gone.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Raised when the window shows.</summary>
        public UnityEvent Opened => opened;

        /// <summary>Raised when the window is gone, sent or not.</summary>
        public UnityEvent Closed => closed;

        /// <summary>The window's texts, for the player's language. Read each time it opens.</summary>
        public HintDotFeedbackTexts Texts
        {
            get => texts;
            set => texts = value;
        }

        /// <summary>The window's look. A new theme is painted at once.</summary>
        public HintDotFeedbackTheme Theme
        {
            get => themeApplier != null ? themeApplier.Theme : null;
            set
            {
                if (themeApplier != null)
                {
                    themeApplier.Theme = value;
                    ShowCategory();
                }
            }
        }

        /// <summary>Takes the screenshot and the save, then shows the window. Ignored while it is open.</summary>
        public void Open()
        {
            Open(null);
        }

        /// <summary>
        /// <see cref="Open()"/> with the game's own properties for the message, such as the level. The dictionary is
        /// read when the player sends. May be <c>null</c>.
        /// </summary>
        public void Open(IDictionary<string, object> props)
        {
            if (IsOpen)
            {
                return;
            }

            gameObject.SetActive(true);
            if (!isActiveAndEnabled)
            {
                Debug.LogWarning("[HintDot sample] The feedback form is under an inactive object or disabled: it cannot open.", this);
                return;
            }

            IsOpen = true;
            this.props = props;
            StartCoroutine(CaptureThenShow());
        }

        /// <summary>Closes the window without sending.</summary>
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            bool wasShown = window.activeSelf || thanks.activeSelf || markup.gameObject.activeSelf;
            StopAllCoroutines();
            opening++;
            IsOpen = false;
            window.SetActive(false);
            thanks.SetActive(false);
            markup.gameObject.SetActive(false);
            DropPicture();
            /* What the SDK took when the window opened goes too. A sent message has its files already. */
            HintDot.DiscardFeedback();
            props = null;
            if (wasShown)
            {
                input.End();
                closed.Invoke();
            }
        }

        private void Awake()
        {
            input = new HintDotFeedbackInput(transform);
            window.SetActive(false);
            thanks.SetActive(false);
            markup.gameObject.SetActive(false);

            Listen(bug, _ => ShowCategory());
            Listen(idea, _ => ShowCategory());
            Listen(other, _ => ShowCategory());
            Listen(thumbnailButton, OpenMarkup);
            Listen(markUp, OpenMarkup);
            Listen(send, Send);
            Listen(cancel, Close);
            Listen(closeThanks, Close);
            markup.Finished += CloseMarkup;
            message.characterLimit = FeedbackRules.MaxTextLength;
            /* Escape leaves the field. By default it would also take back what the player wrote. */
            message.restoreOriginalTextOnEscape = false;
            message.onValueChanged.AddListener(_ => ShowMessageLength());
            ListenToCancel(window, Close);
            ListenToCancel(thanks, Close);
            ListenToCancel(markup.gameObject, CloseMarkup);
        }

        private void OnDisable()
        {
            /* The game switched the form off, or left the scene, with the window open. */
            Close();
        }

        private void LateUpdate()
        {
            if (window.activeSelf)
            {
                input.KeepInside(ChosenCategory());
            }
            else if (markup.gameObject.activeSelf)
            {
                input.KeepInside(markup.FirstControl);
            }
            else if (thanks.activeSelf)
            {
                input.KeepInside(closeThanks);
            }
        }

        /* The frame and the save are of the moment the player asked, before the window covers the game. */
        private IEnumerator CaptureThenShow()
        {
            int mine = ++opening;
            captured = false;
            HintDot.CaptureFeedbackScreenshot(picture =>
            {
                if (mine != opening || captured)
                {
                    if (picture != null)
                    {
                        Destroy(picture);
                    }

                    return;
                }

                preview = picture;
                captured = true;
            });
            saveSize = SaveTaking;
            HintDot.CaptureFeedbackSave(size =>
            {
                if (mine == opening)
                {
                    saveSize = size;
                    ShowSave();
                }
            });

            float startedAt = Time.realtimeSinceStartup;
            do
            {
                yield return null;
            }
            while (!captured && Time.realtimeSinceStartup - startedAt < CaptureTimeoutSec);

            captured = true;
            Show();
        }

        private void Show()
        {
            WriteTexts();
            message.text = string.Empty;
            Tick(bug, true);
            /* On: the player sees the picture beside the check. The others go only when the player ticks them. */
            Tick(attachScreenshot, preview != null);
            Tick(attachSave, false);
            Tick(attachDetails, false);
            SetActive(screenshotRow, preview != null);
            /* A game without a save has answered by now, so its window has no such row. */
            SetActive(saveRow, saveSize != SaveMissing);
            if (preview != null)
            {
                ShowThumbnail(preview);
            }

            ShowSave();
            ShowCategory();
            ShowMessageLength();
            ShowError(null);

            input.Begin(freeCursor);
            window.SetActive(true);
            /* On a phone a selected field opens the keyboard over the window at once. */
            input.Select(Application.isMobilePlatform ? (Component)ChosenCategory() : message);
            opened.Invoke();
        }

        private void Send()
        {
            if (message.text.Trim().Length == 0)
            {
                return;
            }

            if (!HintDot.IsInitialized || HintDot.OptedOut)
            {
                /* Nothing would go. The window stays, with what the player wrote. */
                Debug.LogWarning("[HintDot sample] The feedback is not sent: HintDot is not started, or the player opted out.", this);
                ShowError(texts.NotSent);
                return;
            }

            bool withPicture = preview != null && IsOn(attachScreenshot);
            if (withPicture && markup.HasMarks)
            {
                /* The marks are burned into the picture that goes, and the original is dropped. */
                HintDot.SetFeedbackScreenshot(markup.Picture);
            }

            HintDot.SendFeedback(message.text, Category(), props, IsOn(attachDetails), withPicture,
                saveSize != SaveMissing && IsOn(attachSave));
            DropPicture();
            window.SetActive(false);
            thanks.SetActive(true);
            input.Select(closeThanks);
            if (thanksSeconds > 0)
            {
                StartCoroutine(CloseAfterThanks());
            }
        }

        private IEnumerator CloseAfterThanks()
        {
            /* Real time: the game may be paused. */
            yield return new WaitForSecondsRealtime(thanksSeconds);
            Close();
        }

        private void OpenMarkup()
        {
            if (preview != null && markup.Open(preview))
            {
                window.SetActive(false);
                input.Select(markup.FirstControl);
            }
        }

        private void CloseMarkup()
        {
            markup.gameObject.SetActive(false);
            window.SetActive(true);
            ShowThumbnail(markup.Picture);
            /* Who drew on the picture means to send it. */
            if (markup.HasMarks)
            {
                Tick(attachScreenshot, true);
            }

            input.Select(markUp);
        }

        private string Category()
        {
            return IsOn(idea) ? HintDot.FeedbackIdea : IsOn(other) ? HintDot.FeedbackOther : IsOn(bug) ? HintDot.FeedbackBug : null;
        }

        private Toggle ChosenCategory()
        {
            return IsOn(idea) ? idea : IsOn(other) ? other : bug;
        }

        /* The chosen category wears the accent. */
        private void ShowCategory()
        {
            ShowChoice(bug, labels.Bug);
            ShowChoice(idea, labels.Idea);
            ShowChoice(other, labels.Other);
        }

        private void ShowChoice(Toggle toggle, TMP_Text label)
        {
            if (toggle == null || themeApplier == null)
            {
                return;
            }

            themeApplier.Recolor(toggle.GetComponent<HintDotFeedbackThemed>(),
                toggle.isOn ? HintDotFeedbackColor.Accent : HintDotFeedbackColor.Field);
            if (label != null)
            {
                themeApplier.Recolor(label.GetComponent<HintDotFeedbackThemed>(),
                    toggle.isOn ? HintDotFeedbackColor.OnAccent : HintDotFeedbackColor.Text);
            }
        }

        private void ShowMessageLength()
        {
            Write(labels.Counter, message.text.Length + " / " + FeedbackRules.MaxTextLength);
            if (send != null)
            {
                send.interactable = message.text.Trim().Length > 0;
                /* The theme's colours stay as they are: a disabled button is the same one, dimmed. */
                if (send.TryGetComponent(out CanvasGroup group))
                {
                    group.alpha = send.interactable ? 1f : 0.45f;
                }
            }
        }

        private void ShowSave()
        {
            if (attachSave != null)
            {
                /* The player may ask for a save the game is still making: it follows the message. */
                attachSave.interactable = saveSize != SaveMissing;
                attachSave.isOn &= attachSave.interactable;
            }

            Write(labels.AttachSave, saveSize >= 0 ? texts.AttachSave + " (" + Size(saveSize) + ")" : texts.AttachSave);
            Write(labels.AttachSaveHint,
                saveSize == SaveTaking ? texts.TakingSave : saveSize >= 0 ? texts.AttachSaveHint : texts.NoSave);
        }

        /* The line keeps its place while empty, so the window does not jump. */
        private void ShowError(string error)
        {
            Write(labels.Error, error ?? string.Empty);
        }

        private void ShowThumbnail(Texture2D picture)
        {
            if (thumbnail == null || picture == null)
            {
                return;
            }

            thumbnail.texture = picture;
            if (thumbnail.TryGetComponent(out AspectRatioFitter fitter))
            {
                fitter.aspectRatio = (float)picture.width / picture.height;
            }
        }

        private void DropPicture()
        {
            markup.Discard();
            if (thumbnail != null)
            {
                thumbnail.texture = null;
            }

            if (preview != null)
            {
                Destroy(preview);
                preview = null;
            }
        }

        private void WriteTexts()
        {
            Write(labels.Title, texts.Title);
            Write(labels.Bug, texts.Bug);
            Write(labels.Idea, texts.Idea);
            Write(labels.Other, texts.Other);
            Write(labels.Placeholder, texts.Placeholder);
            Write(labels.AttachScreenshot, texts.AttachScreenshot);
            Write(labels.MarkUp, texts.MarkUp);
            Write(labels.AttachDetails, texts.AttachDetails);
            Write(labels.AttachDetailsHint, texts.AttachDetailsHint);
            Write(labels.Send, texts.Send);
            Write(labels.Cancel, texts.Cancel);
            Write(labels.ThanksTitle, texts.ThanksTitle);
            Write(labels.ThanksText, texts.ThanksText);
            Write(labels.Close, texts.Close);
            Write(labels.Pen, texts.Pen);
            Write(labels.Hide, texts.Hide);
            Write(labels.Undo, texts.Undo);
            Write(labels.Clear, texts.Clear);
            Write(labels.Done, texts.Done);
        }

        private static string Size(long bytes)
        {
            return bytes >= 1024 * 1024
                ? (bytes / (1024f * 1024f)).ToString("0.0", CultureInfo.InvariantCulture) + " MB"
                : Math.Max(1, bytes / 1024) + " KB";
        }

        private static void Write(TMP_Text label, string text)
        {
            if (label != null)
            {
                label.text = text;
            }
        }

        private static bool IsOn(Toggle toggle)
        {
            return toggle != null && toggle.isOn;
        }

        private static void Tick(Toggle toggle, bool on)
        {
            if (toggle != null)
            {
                toggle.isOn = on;
            }
        }

        private static void SetActive(GameObject part, bool active)
        {
            if (part != null)
            {
                part.SetActive(active);
            }
        }

        private static void Listen(Button button, UnityAction pressed)
        {
            if (button != null)
            {
                button.onClick.AddListener(pressed);
            }
        }

        private static void Listen(Toggle toggle, UnityAction<bool> changed)
        {
            if (toggle != null)
            {
                toggle.onValueChanged.AddListener(changed);
            }
        }

        private static void ListenToCancel(GameObject part, Action cancelled)
        {
            foreach (Selectable control in part.GetComponentsInChildren<Selectable>(true))
            {
                if (control is TMP_InputField)
                {
                    control.gameObject.AddComponent<HintDotFeedbackFieldCancel>().Cancelled = cancelled;
                }
                else
                {
                    control.gameObject.AddComponent<HintDotFeedbackCancel>().Cancelled = cancelled;
                }
            }
        }

        /* Where each text of HintDotFeedbackTexts goes. */
        [Serializable]
        private sealed class Labels
        {
            public TMP_Text Title = null;
            public TMP_Text Bug = null;
            public TMP_Text Idea = null;
            public TMP_Text Other = null;
            public TMP_Text Placeholder = null;
            public TMP_Text Counter = null;
            public TMP_Text AttachScreenshot = null;
            public TMP_Text MarkUp = null;
            public TMP_Text AttachSave = null;
            public TMP_Text AttachSaveHint = null;
            public TMP_Text AttachDetails = null;
            public TMP_Text AttachDetailsHint = null;
            public TMP_Text Error = null;
            public TMP_Text Send = null;
            public TMP_Text Cancel = null;
            public TMP_Text ThanksTitle = null;
            public TMP_Text ThanksText = null;
            public TMP_Text Close = null;
            public TMP_Text Pen = null;
            public TMP_Text Hide = null;
            public TMP_Text Undo = null;
            public TMP_Text Clear = null;
            public TMP_Text Done = null;
        }
    }
}
